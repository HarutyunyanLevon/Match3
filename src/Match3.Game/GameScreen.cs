using Match3.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Match3.Game;

public class GameScreen(Match3Game game, int seed, GameSession session) : IScreen
{
    private static readonly Rectangle OkButton = Layout.OkButton;

    public static readonly GameConfig Cfg = GameConfig.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "config.json"));
    public static readonly Dictionary<string, PieceType> Types = PieceTypes.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "pieces.csv"));
    public int Seed { get; } = seed;
    public GameSession Session { get; } = session;
    public BoardView View { get; } = new(game, session.Sim);
    private Cell? _sel;
    private Piece? _selPiece;
    private float _time;

    public GameScreen(Match3Game game, int seed) : this(game, seed, new(Cfg, new Random(seed), Types)) { }

    public void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _time += dt;
        if (game.KeyPressed(Keys.F1)) game.Debug.Toggle(Seed);
        if (game.Debug.IsOpen) game.Debug.Update();
        float simTime = game.Debug.SimTime(dt);
        if (simTime > 0) Run(simTime);
        // Spec 14: Game Over overlay, board input stops.
        if (Session.IsOver)
        {
            View.StepEffects(simTime); // the board is frozen, its last effects still finish
            if (game.ButtonClicked(OkButton))
            {
                game.Debug.Close();
                game.Screen = new MenuScreen(game);
            }
            return;
        }
        var hovered = View.CellAt(game.Mouse);
        if (game.Debug.IsOpen && game.RightClicked && hovered is { } h && Session.Sim.Board.Top(h) is { } piece)
            game.Debug.Pick(piece.Type, piece.Color);
        var clicked = game.Clicked ? hovered : null;
        if (game.Debug.Picked is { } pick)
        {
            _sel = null;
            if (clicked is { } at) Place(at, pick.Type, pick.Type.Colored ? pick.Color : null);
            clicked = null; // a placing click never selects or swaps
        }
        var board = Session.Sim.Board;
        // Selection dies if the piece moved away or started animating.
        if (_sel is { } s && (board[s] != _selPiece || _selPiece?.State != PieceState.Idle)) _sel = null;
        if (clicked is { } cell && !game.Debug.Paused) Click(cell);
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
                View.Step(dt);
            }
        }
        catch (Exception e) when (game.Debug.IsOpen)
        {
            game.Log.Error($"{e.GetType().Name}: {e.Message}");
            game.Debug.SetPaused(true);
        }
    }

    private void Place(Cell cell, PieceType type, PieceColor? color)
    {
        string piece = color is { } c ? $"{c} {type.Id}" : type.Id, at = $"({cell.Row + 1},{cell.Col + 1})";
        if (!Session.Sim.Place(cell, type, color))
        {
            game.Log.Warning($"Cannot place {piece} at {at}: the piece there is moving or dying");
            return;
        }
        game.Log.Info($"Placed {piece} at {at}");
    }

    // Spec 8-10: select, swap with adjacent, otherwise reset.
    // A click hits only the top-most layer; only an idle, clickable, swappable Main piece can be selected.
    private void Click(Cell cell)
    {
        var board = Session.Sim.Board;
        if (_sel is { } s)
        {
            if (s.IsAdjacent(cell)) Session.TrySwap(s, cell);
            _sel = null;
        }
        else if (board.Top(cell) is { State: PieceState.Idle, Type: { Clickable: true, Swappable: true } } p && p == board[cell])
            (_sel, _selPiece) = (cell, p);
    }

    public void Draw(SpriteBatch sb)
    {
        View.Draw(sb, _sel, _time);

        // Spec 12-13: score and time left.
        DrawStat("SCORE", Session.Score, Layout.ScorePos);
        DrawStat("TIME", (int)MathF.Ceiling(Session.TimeLeft), Layout.TimePos);
        game.DrawTextCentered("F1: debug mode", Layout.HintFont, Layout.HintPos, Layout.Hint);
        if (!Session.IsOver)
        {
            View.DrawReshuffleText(sb); // not under the Game Over texts
            return;
        }
        sb.Draw(game.Pixel, new Rectangle(0, 0, Layout.WindowWidth, Layout.WindowHeight), Color.Black * Layout.OverlayAlpha);
        game.Sprites.DrawDialog(sb);
        game.DrawTextCentered("Game Over", Layout.GameOverFont, Layout.GameOverPos, Layout.Text);
        game.DrawTextCentered($"Score: {Session.Score}", Layout.FinalScoreFont, Layout.FinalScorePos, Layout.Text);
        game.DrawButton(OkButton, "Ok");
    }

    // A small label with a big number under it.
    private void DrawStat(string label, int value, Vector2 at)
    {
        game.DrawTextCentered(label, Layout.HudLabelFont, at, Layout.LabelText);
        game.DrawTextCentered($"{value}", Layout.HudFont, at + new Vector2(0, Layout.HudValueDrop), Layout.Text);
    }
}
