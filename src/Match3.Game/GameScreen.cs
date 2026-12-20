using Match3.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Effect = Match3.Core.Effect;

namespace Match3.Game;

public class GameScreen(Match3Game game) : IScreen
{
    private static readonly Rectangle OkButton = Layout.OkButton;
    private static readonly RasterizerState Scissor = new() { ScissorTestEnable = true };

    public static readonly GameConfig Cfg = GameConfig.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "config.json"));
    public GameSession Session { get; } = new(Cfg, Random.Shared, PieceTypes.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "pieces.csv")));
    private readonly List<(Cell At, float Age)> _blasts = []; // bomb flashes, spec 27
    private readonly Squish _squish = new(Cfg.FallMaxSpeed);
    private const int CellSize = Layout.CellSize;
    private int N => Session.Sim.Board.Size;
    private Rectangle BoardRect => Layout.BoardRect(N);
    private int Left => BoardRect.X;
    private int Top => BoardRect.Y;
    private Cell? _sel;
    private Piece? _selPiece;
    private float _time;

    public void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _time += dt;
        Session.Tick(dt);
        // Spec 14: Game Over overlay, board input stops.
        if (Session.IsOver)
        {
            _sel = null; // the frozen board must not keep a bouncing candy
            if (game.ButtonClicked(OkButton)) game.Screen = new MenuScreen(game);
            return;
        }
        _squish.Step(Session.Sim, dt);
        for (int i = _blasts.Count - 1; i >= 0; i--)
            if ((_blasts[i] = (_blasts[i].At, _blasts[i].Age + dt)).Age > Cfg.BombDelay + Layout.BlastFlashTime) _blasts.RemoveAt(i);
        foreach (var e in Session.Sim.Events)
            if (e is Fired { Effect: Effect.Bomb } f) _blasts.Add((f.Cell, 0));
        var board = Session.Sim.Board;
        // Selection dies if the piece moved away or started animating.
        if (_sel is { } s && (board[s] != _selPiece || _selPiece?.State != PieceState.Idle)) _sel = null;
        if (game.Clicked && BoardRect.Contains(game.Mouse.Position)) Click(new Cell((game.Mouse.Y - Top) / CellSize, (game.Mouse.X - Left) / CellSize));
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
        sb.Draw(game.BoardBackdrop, Vector2.Zero, Color.White);
        if (_sel is { } s)
            game.Sprites.DrawSelection(sb, new Rectangle(Left + s.Col * CellSize, Top + s.Row * CellSize, CellSize, CellSize));

        // Clip to the inside of the panel: pieces spawning above the board stay off the HUD, halos at its edge stay whole.
        sb.End();
        var clip = BoardRect;
        clip.Inflate(Layout.PanelMargin - Layout.PanelRimWidth, Layout.PanelMargin - Layout.PanelRimWidth);
        game.GraphicsDevice.ScissorRectangle = clip;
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
            var (scale, drop) = _squish.Of(p);
            center.Y += drop * size;
            game.Shapes.DrawPiece(sb, p.Type, p.Color, center, size, alpha, scale);
        }
        // Spec 19-21: destroyers fly as beams.
        foreach (var d in Session.Sim.Destroyers)
            game.Sprites.DrawBeam(sb, new Vector2(Left + (d.Pos.X + 0.5f) * CellSize, Top + (d.Pos.Y + 0.5f) * CellSize), new Vector2(d.Dir.X, d.Dir.Y));
        // Spec 27: the 3x3 blast flashes and expands once BombDelay has passed.
        foreach (var (at, age) in _blasts)
        {
            float t = (age - Cfg.BombDelay) / Layout.BlastFlashTime;
            if (t >= 0) game.Sprites.DrawBlast(sb, new Vector2(Left + (at.Col + 0.5f) * CellSize, Top + (at.Row + 0.5f) * CellSize), CellSize * (2 * Cfg.BombRadius + 1), t);
        }
        sb.End();
        sb.Begin();

        // Spec 12-13: score and time left.
        DrawStat("SCORE", Session.Score, Layout.ScorePos);
        DrawStat("TIME", (int)MathF.Ceiling(Session.TimeLeft), Layout.TimePos);
        if (!Session.IsOver) return;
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
