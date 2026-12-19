using Match3.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Effect = Match3.Core.Effect;

namespace Match3.Game;

public class GameScreen(Match3Game game, int seed) : IScreen
{
    private static readonly Rectangle OkButton = Layout.OkButton;
    private static readonly RasterizerState Scissor = new() { ScissorTestEnable = true };

    public static readonly GameConfig Cfg = GameConfig.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "config.json"));
    public static readonly Dictionary<string, PieceType> Types = PieceTypes.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "pieces.csv"));
    public int Seed { get; } = seed;
    public GameSession Session { get; } = new(Cfg, new Random(seed), Types);
    private readonly List<(Cell At, float Age)> _blasts = []; // bomb flashes, spec 27
    private const int CellSize = Layout.CellSize;
    private int N => Session.Sim.Board.Size;
    private int Left => (Layout.WindowWidth - N * CellSize) / 2;
    private int Top => Layout.HudHeight + (Layout.WindowHeight - Layout.HudHeight - N * CellSize) / 2;
    private Rectangle BoardRect => new(Left, Top, N * CellSize, N * CellSize);
    private Cell? _sel;
    private Piece? _selPiece;
    private float _time;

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
            if (game.ButtonClicked(OkButton))
            {
                game.Debug.Close();
                game.Screen = new MenuScreen(game);
            }
            return;
        }
        Cell? hovered = BoardRect.Contains(game.Mouse)
            ? new Cell((game.Mouse.Y - Top) / CellSize, (game.Mouse.X - Left) / CellSize) : null;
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
                if (!Session.IsOver) UpdateBlasts(dt);
            }
        }
        catch (Exception e) when (game.Debug.IsOpen)
        {
            game.Log.Error($"{e.GetType().Name}: {e.Message}");
            game.Debug.SetPaused(true);
        }
    }

    private void UpdateBlasts(float dt)
    {
        for (int i = _blasts.Count - 1; i >= 0; i--)
            if ((_blasts[i] = (_blasts[i].At, _blasts[i].Age + dt)).Age > Cfg.BombDelay + Layout.BlastFlashTime) _blasts.RemoveAt(i);
        foreach (var e in Session.Sim.Events)
            if (e is Fired { Effect: Effect.Bomb } f) _blasts.Add((f.Cell, 0));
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
        for (int r = 0; r < N; r++)
        for (int c = 0; c < N; c++)
            sb.Draw(game.Pixel, new Rectangle(Left + c * CellSize, Top + r * CellSize, CellSize, CellSize),
                (r + c) % 2 == 0 ? Layout.CellLight : Layout.CellDark);
        if (_sel is { } s)
            sb.Draw(game.Pixel, new Rectangle(Left + s.Col * CellSize, Top + s.Row * CellSize, CellSize, CellSize), Layout.CellSelected);

        // Clip to the board so pieces spawning above it don't overlap the HUD.
        sb.End();
        game.GraphicsDevice.ScissorRectangle = BoardRect;
        sb.Begin(rasterizerState: Scissor);
        var board = Session.Sim.Board;
        foreach (var layer in Enum.GetValues<Layer>()) // Bottom -> Main -> Cover
        for (int r = 0; r < N; r++)
        for (int c = 0; c < N; c++)
        {
            if (board[r, c, layer] is not { } p) continue;
            var offset = p.Offset;
            float size = CellSize - 2 * Layout.PiecePadding, alpha = 1, t = p.Progress;
            // Core moves swaps linearly; redraw them with ease-in-out (smoothstep) on the same remaining path.
            if (p.State == PieceState.Swapping && t < 1) offset *= (1 - t * t * (3 - 2 * t)) / (1 - t);
            if (p.State == PieceState.Dying)
            {
                const float pop = Layout.DeathPopPart;
                if (t < pop) size *= MathHelper.Lerp(1, Layout.DeathPopScale, t / pop);
                else (size, alpha) = (size * Layout.DeathPopScale * (1 - (t - pop) / (1 - pop)), 1 - (t - pop) / (1 - pop));
            }
            if (_sel == new Cell(r, c) && layer == Layer.Main) size *= 1 + Layout.PulseAmount * MathF.Sin(_time * Layout.PulseSpeed);
            var center = new Vector2(Left + (c + offset.X + 0.5f) * CellSize, Top + (r + offset.Y + 0.5f) * CellSize);
            DrawPiece(sb, p.Type, p.Color, center, size, alpha);
        }
        // Spec 19-21: destroyers fly as bright bars with a trail.
        foreach (var d in Session.Sim.Destroyers)
        {
            var dir = new Vector2(d.Dir.X, d.Dir.Y);
            var head = new Vector2(Left + (d.Pos.X + 0.5f) * CellSize, Top + (d.Pos.Y + 0.5f) * CellSize);
            float rot = MathF.Atan2(dir.Y, dir.X);
            DrawBar(sb, head - dir * Layout.TrailLength / 2, Layout.TrailLength, Layout.DestroyerWidth, rot, Layout.Trail);
            DrawBar(sb, head, Layout.DestroyerLength, Layout.DestroyerWidth, rot, Layout.Destroyer);
        }
        // Spec 27: the 3x3 blast flashes and expands once BombDelay has passed.
        foreach (var (at, age) in _blasts)
        {
            float t = (age - Cfg.BombDelay) / Layout.BlastFlashTime;
            if (t < 0) continue;
            float side = CellSize * MathHelper.Lerp(1, 2 * Cfg.BombRadius + 1, MathF.Sqrt(t));
            DrawBar(sb, new Vector2(Left + (at.Col + 0.5f) * CellSize, Top + (at.Row + 0.5f) * CellSize), side, side, 0, Layout.BlastFlash * (1 - t));
        }
        sb.End();
        sb.Begin();

        // Spec 12-13: score and time left.
        game.DrawTextCentered($"Score: {Session.Score}", Layout.HudFont, Layout.ScorePos, Layout.Text);
        game.DrawTextCentered($"Time: {MathF.Ceiling(Session.TimeLeft)}", Layout.HudFont, Layout.TimePos, Layout.Text);
        game.DrawTextCentered("F1: debug mode", Layout.HintFont, Layout.HintPos, Layout.Hint);
        if (!Session.IsOver) return;
        sb.Draw(game.Pixel, new Rectangle(0, 0, Layout.WindowWidth, Layout.WindowHeight), Color.Black * Layout.OverlayAlpha);
        game.DrawTextCentered("Game Over", Layout.GameOverFont, Layout.GameOverPos, Layout.Text);
        game.DrawTextCentered($"Score: {Session.Score}", Layout.FinalScoreFont, Layout.FinalScorePos, Layout.Text);
        game.DrawButton(OkButton, "Ok");
    }

    // Shape + tint + bonus marker; the debug palette draws its pictures with it too.
    public void DrawPiece(SpriteBatch sb, PieceType type, PieceColor? color, Vector2 center, float size, float alpha = 1)
    {
        var tex = game.ShapeTextures[color is { } col ? (int)col : Layout.NeutralShape];
        var tint = color is { } k ? Layout.PieceColors[(int)k] : Layout.Neutral;
        sb.Draw(tex, center, null, tint * alpha, 0, new Vector2(tex.Width / 2f), size / tex.Width, SpriteEffects.None, 0);
        DrawMarker(sb, type.Effect, center, size, alpha);
    }

    // Line = stripe along its direction, Bomb = ring.
    private void DrawMarker(SpriteBatch sb, Effect e, Vector2 center, float size, float alpha)
    {
        if (e is Effect.LineH or Effect.LineV)
            DrawBar(sb, center, size * Layout.StripeLength, size * Layout.StripeWidth, e == Effect.LineV ? MathHelper.PiOver2 : 0, Layout.Marker * alpha);
        if (e != Effect.Bomb) return;
        var circle = game.ShapeTextures[Layout.CircleShape];
        var origin = new Vector2(circle.Width / 2f);
        sb.Draw(circle, center, null, Layout.Marker * alpha, 0, origin, size * Layout.RingOuter / circle.Width, SpriteEffects.None, 0);
        sb.Draw(circle, center, null, Layout.RingInner * alpha, 0, origin, size * Layout.RingInnerSize / circle.Width, SpriteEffects.None, 0);
    }

    // A rotated filled rectangle centred on `center`.
    private void DrawBar(SpriteBatch sb, Vector2 center, float length, float width, float rot, Color color) =>
        sb.Draw(game.Pixel, center, null, color, rot, new Vector2(0.5f), new Vector2(length, width), SpriteEffects.None, 0);
}
