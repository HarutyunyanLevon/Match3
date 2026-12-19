using Match3.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Effect = Match3.Core.Effect;

namespace Match3.Game;

// Where the board is on screen and how it looks: cells, selection, pieces, destroyers and blast flashes.
public class BoardView(Match3Game game, Simulation sim)
{
    private static readonly RasterizerState Scissor = new() { ScissorTestEnable = true };
    private const int CellSize = Layout.CellSize;
    private readonly List<(Cell At, float Age)> _blasts = []; // bomb flashes, spec 27
    private int N => sim.Board.Size;
    private int Left => (Layout.WindowWidth - N * CellSize) / 2;
    private int Top => Layout.HudHeight + (Layout.WindowHeight - Layout.HudHeight - N * CellSize) / 2;
    private Rectangle BoardRect => new(Left, Top, N * CellSize, N * CellSize);

    public Cell? CellAt(Point p) => BoardRect.Contains(p) ? new Cell((p.Y - Top) / CellSize, (p.X - Left) / CellSize) : null;

    // Call after each simulation step: flashes run in game time and start from that step's events.
    public void Step(float dt)
    {
        for (int i = _blasts.Count - 1; i >= 0; i--)
            if ((_blasts[i] = (_blasts[i].At, _blasts[i].Age + dt)).Age > Layout.BlastFlashTime) _blasts.RemoveAt(i);
        foreach (var e in sim.Events)
            if (e is Exploded x) _blasts.Add((x.Cell, 0));
    }

    // time = seconds the screen is open, for the pulse of the selected piece.
    public void Draw(SpriteBatch sb, Cell? selected, float time)
    {
        for (int r = 0; r < N; r++)
        for (int c = 0; c < N; c++)
            sb.Draw(game.Pixel, new Rectangle(Left + c * CellSize, Top + r * CellSize, CellSize, CellSize),
                (r + c) % 2 == 0 ? Layout.CellLight : Layout.CellDark);
        if (selected is { } s)
            sb.Draw(game.Pixel, new Rectangle(Left + s.Col * CellSize, Top + s.Row * CellSize, CellSize, CellSize), Layout.CellSelected);

        // Clip to the board so pieces spawning above it don't overlap the HUD.
        sb.End();
        game.GraphicsDevice.ScissorRectangle = BoardRect;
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
            DrawPiece(sb, p.Type, p.Color, center, size, alpha);
        }
        // Spec 19-21: destroyers fly as bright bars with a trail.
        foreach (var d in sim.Destroyers)
        {
            var dir = new Vector2(d.Dir.X, d.Dir.Y);
            var head = new Vector2(Left + (d.Pos.X + 0.5f) * CellSize, Top + (d.Pos.Y + 0.5f) * CellSize);
            float rot = MathF.Atan2(dir.Y, dir.X);
            DrawBar(sb, head - dir * Layout.TrailLength / 2, Layout.TrailLength, Layout.DestroyerWidth, rot, Layout.Trail);
            DrawBar(sb, head, Layout.DestroyerLength, Layout.DestroyerWidth, rot, Layout.Destroyer);
        }
        // Spec 27: the 3x3 blast flashes and expands when a bomb explodes.
        foreach (var (at, age) in _blasts)
        {
            float t = age / Layout.BlastFlashTime;
            float side = CellSize * MathHelper.Lerp(1, 2 * GameScreen.Cfg.BombRadius + 1, MathF.Sqrt(t));
            DrawBar(sb, new Vector2(Left + (at.Col + 0.5f) * CellSize, Top + (at.Row + 0.5f) * CellSize), side, side, 0, Layout.BlastFlash * (1 - t));
        }
        sb.End();
        sb.Begin();
    }

    public void DrawReshuffleText(SpriteBatch sb)
    {
        if (!sim.Reshuffling) return;
        var center = BoardRect.Center.ToVector2();
        DrawBar(sb, center, BoardRect.Width, Layout.ReshuffleBandHeight, 0, Layout.ReshuffleBand);
        game.DrawTextCentered("No moves, reshuffling", Layout.ReshuffleFont, center, Layout.Text);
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
