using Match3.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Match3.Game;

public class GameScreen(Match3Game game, int seed, GameSession session) : IScreen
{
    public static readonly GameConfig Cfg = GameConfig.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "config.json"));
    public static readonly PieceTable Table = new(PieceTypes.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "pieces.csv")));
    public static Dictionary<string, PieceType> Types => Table.Types; // the edited ones; a running game keeps its own layers and sizes
    public static readonly LevelFiles LevelFiles = new(Cfg, Types, Path.Combine(AppContext.BaseDirectory, "Assets", "Levels"));
    public static Level[] Levels => LevelFiles.Levels;
    public int Seed { get; } = seed;
    public GameSession Session { get; } = session;
    public BoardView View { get; } = new(game, session.Sim);
    private readonly Hud _hud = new(game, session);
    private readonly CandyButton _ok = new(game, Layout.OkButton, "Ok");
    private readonly CountUp _finalScore = new();
    private readonly Particles _fireworks = new();
    private readonly Random _rng = new(Layout.EffectSeed);
    private Cell? _sel;
    private Piece? _selPiece;
    private float _time, _overTime; // seconds open, seconds since Game Over

    public GameScreen(Match3Game game, Level level, int seed) : this(game, seed, LevelFiles.NewGame(level, seed, game.Time, game.Moves)) => Session.Limit = game.Limit;

    public void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _time += dt;
        if (game.KeyPressed(Keys.F1)) game.Debug.Toggle(Seed);
        if (game.Debug.IsOpen) game.Debug.Update();
        float simTime = game.Fading ? 0 : game.Debug.SimTime(dt); // spec 13: the whole time is played in full view
        if (simTime > 0) Run(simTime);
        // Spec 14: Game Over overlay, board input stops.
        if (Session.IsOver)
        {
            _sel = null; // the frozen board must not keep a bouncing candy
            View.StepEffects(simTime); // the board is frozen, its last effects still finish
            _hud.Step(simTime);
            if (_overTime == 0)
            {
                game.Log.End(Session);
                game.Sounds.Play(Session.Result == Result.Won ? Sound.Win : Sound.GameOver);
            }
            _overTime += dt;
            if (Session.Result == Result.Won) StepFireworks(dt);
            if (_overTime < Layout.DialogTime) return; // a late click meant for the board must not hit Ok
            _finalScore.Step(Session.Score, dt);
            if (_ok.Update(dt))
            {
                game.Debug.Close();
                game.GoTo(() => game.Screen = new MenuScreen(game, Session.Level));
            }
            return;
        }
        var hovered = View.CellAt(game.Mouse);
        if (game.Debug.IsOpen && game.RightClicked && hovered is { } h && Session.Sim.Board.Top(h) is { } piece)
            game.Debug.Pick(piece.Type.Id, piece.Color);
        var clicked = game.Clicked ? hovered : null;
        if (game.Debug.Picked is { } pick)
        {
            _sel = null;
            if (clicked is { } at) Place(at, Session.Sim.Types[pick.Id], pick.Color);
            clicked = null; // a placing click never selects or swaps
        }
        var board = Session.Sim.Board;
        // Selection dies if the piece moved away or started animating, or no swap can come any more.
        if (_sel is { } s && (!Session.TakesInput || board[s] != _selPiece || _selPiece?.State != PieceState.Idle)) _sel = null;
        if (clicked is { } cell && !game.Debug.Paused && Session.TakesInput) Click(cell);
    }

    private void StepFireworks(float dt)
    {
        _fireworks.Step(dt);
        if (_overTime > Layout.FireworkTime || (int)(_overTime / Layout.FireworkEvery) == (int)((_overTime - dt) / Layout.FireworkEvery)) return;
        // To the left and right of the dialog and above it, where it does not hide them.
        var at = new Vector2(_rng.Next(Layout.WindowWidth), _rng.Next(Layout.HudHeight, Layout.Dialog.Bottom));
        if (Layout.Dialog.Contains(at)) at.Y = Layout.Dialog.Top - at.Y / 4;
        var color = Layout.PieceColors[_rng.Next(Layout.PieceColors.Length)];
        _fireworks.Burst(at, Layout.BlastCount, Layout.BlastSpeed, color, color, Color.White, Sprites.Additive(color, 1));
    }

    // Runs the fixed steps that are due. Events only hold the last step, so each step is read at once.
    // With the debug window open an error is logged and pauses the game instead of crashing it.
    private void Run(float time)
    {
        float dt = 1f / Cfg.StepsPerSecond;
        try
        {
            for (int n = Session.Steps(time); n > 0 && !Session.IsOver; n--)
            {
                Session.Tick(dt);
                game.Log.Read(Session);
                game.Sounds.Read(Session);
                View.Step(dt);
                _hud.Step(dt);
            }
        }
        catch (Exception e) when (game.Debug.IsOpen)
        {
            game.Log.Error($"{e.GetType().Name}: {e.Message}");
            game.Debug.SetPaused(true);
        }
    }

    private void Place(Cell cell, PieceType type, PieceColor color)
    {
        string piece = type.HasColor ? $"{color} {type.Id}" : type.Id, at = $"({cell.Row + 1},{cell.Col + 1})";
        if (!Session.Sim.Place(cell, type, color))
        {
            string why = !Session.Sim.Board.Fits(cell, type) ? $"its {type.Width}x{type.Height} cells do not fit there" : "a piece there is moving or dying";
            game.Log.Warning($"Cannot place {piece} at {at}: {why}");
            return;
        }
        game.Log.Info($"Placed {piece} at {at}");
    }

    // Spec 8-10: select, swap with adjacent, otherwise reset.
    // A click hits only the top-most layer; only an idle, swappable Main piece can be selected.
    private void Click(Cell cell)
    {
        var board = Session.Sim.Board;
        if (_sel is { } s)
        {
            if (s.IsAdjacent(cell) && Session.TrySwap(s, cell)) game.Sounds.Play(Sound.Swap);
            _sel = null;
        }
        else if (board.Top(cell) is { State: PieceState.Idle } p && p == board[cell] && board.CanSwap(cell))
        {
            (_sel, _selPiece) = (cell, p);
            game.Sounds.Play(Sound.Select);
        }
    }

    // 0 to 1 for t = 0..1, going a little past 1 on the way (ease-out-back).
    public static float PopIn(float t)
    {
        float rest = Math.Min(t, 1) - 1;
        return 1 + rest * rest * ((Layout.DialogOvershoot + 1) * rest + Layout.DialogOvershoot);
    }

    public void Draw(SpriteBatch sb)
    {
        View.Draw(sb, _sel, _time);
        _hud.Draw(sb);
        game.DrawTextCentered($"F1: debug mode   {game.Sounds.Hint}", Layout.HintFont, Layout.HintPos, Layout.Hint);
        if (!Session.IsOver)
        {
            View.DrawReshuffleText(sb); // not under the Game Over texts
            return;
        }
        float t = Math.Min(1, _overTime / Layout.DialogTime), pop = PopIn(t);
        sb.Draw(game.Pixel, Layout.GameView, Color.Black * (Layout.OverlayAlpha * t));
        _fireworks.Draw(sb, game.Sprites.Grain);
        sb.End();
        var center = Layout.Dialog.Center.ToVector2();
        sb.Begin(transformMatrix: Matrix.CreateTranslation(-center.X, -center.Y, 0) * Matrix.CreateScale(pop, pop, 1)
            * Matrix.CreateTranslation(center.X, center.Y - Layout.DialogDrop * (1 - pop), 0));
        game.Sprites.DrawDialog(sb);
        bool won = Session.Result == Result.Won;
        if (won) DrawCrown(sb);
        var (title, font) = won ? ("Level complete", Layout.GameOverLongFont)
            : Session.Sim.IsStuck ? ("No moves left", Layout.GameOverLongFont) : ("Game Over", Layout.GameOverFont);
        game.DrawTextCentered(title, font, Layout.GameOverPos, won ? Layout.WonText : Layout.Text);
        game.DrawTextCentered($"Score: {_finalScore.Value}", Layout.FinalScoreFont, Layout.FinalScorePos, Layout.Text, _finalScore.Scale);
        _ok.Draw(sb);
        sb.End();
        sb.Begin();
    }

    // Bonus candies that pop up one after another.
    private void DrawCrown(SpriteBatch sb)
    {
        var edge = new Vector2(Layout.Dialog.Center.X, Layout.Dialog.Top);
        for (int i = 0; i < Layout.Crown.Length; i++)
        {
            var (type, color, at, size) = Layout.Crown[i];
            float t = Math.Clamp((_overTime - (i + 1) * Layout.CrownDelay) / Layout.DialogTime, 0, 1);
            game.Shapes.DrawPiece(sb, Types[type], color, edge + at, size * PopIn(t));
        }
    }
}
