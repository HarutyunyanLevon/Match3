using Match3.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Match3.Game;

// Where the board is on screen and how it looks: cells, selection, pieces, destroyers and blast flashes.
public class BoardView(Match3Game game, Simulation sim)
{
    private static readonly RasterizerState Scissor = new() { ScissorTestEnable = true };
    private const int CellSize = Layout.CellSize;
    private readonly List<(Cell At, float Age)> _blasts = []; // bomb flashes, spec 27
    private readonly Squish _squish = new(GameScreen.Cfg.FallMaxSpeed);
    private int N => sim.Board.Size;
    private Rectangle BoardRect => Layout.BoardRect(N);
    private int Left => BoardRect.X;
    private int Top => BoardRect.Y;

    public Cell? CellAt(Point p) => BoardRect.Contains(p) ? new Cell((p.Y - Top) / CellSize, (p.X - Left) / CellSize) : null;

    // Call after each simulation step: squish and flashes run in game time, flashes start from that step's events.
    public void Step(float dt)
    {
        _squish.Step(sim, dt);
        for (int i = _blasts.Count - 1; i >= 0; i--)
            if ((_blasts[i] = (_blasts[i].At, _blasts[i].Age + dt)).Age > Layout.BlastFlashTime) _blasts.RemoveAt(i);
        foreach (var e in sim.Events)
            if (e is Exploded x) _blasts.Add((x.Cell, 0));
    }

    // time = seconds the screen is open, for the pulse of the selected piece.
    public void Draw(SpriteBatch sb, Cell? selected, float time)
    {
        sb.Draw(game.BoardBackdrop, Vector2.Zero, Color.White);
        if (selected is { } s)
            game.Sprites.DrawSelection(sb, new Rectangle(Left + s.Col * CellSize, Top + s.Row * CellSize, CellSize, CellSize));

        // Clip to the inside of the panel: pieces spawning above the board stay off the HUD, halos at its edge stay whole.
        sb.End();
        var clip = BoardRect;
        clip.Inflate(Layout.PanelMargin - Layout.PanelRimWidth, Layout.PanelMargin - Layout.PanelRimWidth);
        game.GraphicsDevice.ScissorRectangle = clip;
        sb.Begin(rasterizerState: Scissor);
        var board = sim.Board;
        foreach (var layer in Enum.GetValues<Layer>()) // Bottom -> Main -> Cover
        for (int r = 0; r < N; r++)
        for (int c = 0; c < N; c++)
        {
            if (board[r, c, layer] is not { } p) continue;
            var offset = p.Offset;
            float size = CellSize - 2 * Layout.PiecePadding, alpha = 1, t = p.Progress;
            // Core moves swaps and reshuffles linearly; redraw them with ease-in-out (smoothstep) on the same remaining path.
            if (p.State is PieceState.Swapping or PieceState.Shuffling && t < 1) offset *= (1 - t * t * (3 - 2 * t)) / (1 - t);
            if (p.State == PieceState.Dying)
            {
                const float pop = Layout.DeathPopPart;
                if (t < pop) size *= MathHelper.Lerp(1, Layout.DeathPopScale, t / pop);
                else (size, alpha) = (size * Layout.DeathPopScale * (1 - (t - pop) / (1 - pop)), 1 - (t - pop) / (1 - pop));
            }
            if (selected == new Cell(r, c) && layer == Layer.Main) size *= 1 + Layout.PulseAmount * MathF.Sin(time * Layout.PulseSpeed);
            var center = new Vector2(Left + (c + offset.X + 0.5f) * CellSize, Top + (r + offset.Y + 0.5f) * CellSize);
            var (scale, drop) = _squish.Of(p);
            center.Y += drop * size;
            game.Shapes.DrawPiece(sb, p.Type, p.Color, center, size, alpha, scale);
        }
        // Spec 19-21: destroyers fly as beams.
        foreach (var d in sim.Destroyers)
            game.Sprites.DrawBeam(sb, new Vector2(Left + (d.Pos.X + 0.5f) * CellSize, Top + (d.Pos.Y + 0.5f) * CellSize), new Vector2(d.Dir.X, d.Dir.Y));
        // Spec 27: the 3x3 blast flashes and expands when a bomb explodes.
        foreach (var (at, age) in _blasts)
            game.Sprites.DrawBlast(sb, new Vector2(Left + (at.Col + 0.5f) * CellSize, Top + (at.Row + 0.5f) * CellSize),
                CellSize * (2 * GameScreen.Cfg.BombRadius + 1), age / Layout.BlastFlashTime);
        sb.End();
        sb.Begin();
    }

    public void DrawReshuffleText(SpriteBatch sb)
    {
        if (!sim.Reshuffling) return;
        var center = BoardRect.Center;
        sb.Draw(game.Pixel, new Rectangle(Left, center.Y - Layout.ReshuffleBandHeight / 2, BoardRect.Width, Layout.ReshuffleBandHeight), Layout.ReshuffleBand);
        game.DrawTextCentered("No moves, reshuffling", Layout.ReshuffleFont, center.ToVector2(), Layout.Text);
    }
}
