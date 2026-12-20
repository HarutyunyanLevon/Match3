using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Match3.Game.Shapes;
using static System.MathF;

namespace Match3.Game;

// The window behind everything else: dusk gradient, soft lights that drift over it, and the board's panel.
public class Backdrop(GraphicsDevice gd, Rectangle board)
{
    private const int LightSize = 2 * Layout.BokehMax;
    private readonly Texture2D _dusk = Texture(gd, 1, Layout.WindowHeight, p =>
        new(Vector3.Lerp(Layout.BackgroundTop.ToVector3(), Layout.Background.ToVector3(), p.Y / Layout.WindowHeight + 0.5f), 1));
    private readonly Texture2D _light = Texture(gd, LightSize, LightSize, p => Vector4.One * (1 - Smooth(1 - Layout.BokehSoftness, 1, p.Length() / Layout.BokehMax)));
    private readonly Texture2D _board = Texture(gd, board.Width + 2 * Layout.BoardMargin, board.Height + 2 * Layout.BoardMargin, p => Board(p, board.Size.ToVector2() / 2));

    // time = seconds since the start of the program, so the lights drift on through a change of screens.
    public void Draw(SpriteBatch sb, float time)
    {
        sb.Draw(_dusk, Layout.GameView, Color.White);
        var rng = new Random(Layout.BokehSeed);
        for (int i = 0; i < Layout.BokehCount; i++)
        {
            var at = new Vector2(rng.Next(Layout.WindowWidth), rng.Next(Layout.WindowHeight));
            float size = 2 * rng.Next(Layout.BokehMin, Layout.BokehMax), turn = time * Layout.BokehSpeed;
            at += new Vector2(Sin(turn + i), Cos(turn * 0.7f + 2 * i)) * Layout.BokehDrift;
            Sprites.DrawCentered(sb, _light, at, size, Color.White * Layout.BokehAlpha);
        }
    }

    public void DrawBoard(SpriteBatch sb) => sb.Draw(_board, board.Location.ToVector2() - new Vector2(Layout.BoardMargin), Color.White);

    // The panel with its cells; p from its centre.
    private static Vector4 Board(Vector2 p, Vector2 half)
    {
        var c = Panel(Vector4.Zero, p, half + new Vector2(Layout.PanelMargin));
        return Abs(p.X) < half.X && Abs(p.Y) < half.Y ? BoardCell(c, p + half) : c;
    }

    // Rounded panel with a soft shadow and a bright rim; p from its centre.
    internal static Vector4 Panel(Vector4 under, Vector2 p, Vector2 half)
    {
        float d = RoundedBox(p, half, Layout.PanelRadius), shadow = RoundedBox(p - new Vector2(0, Layout.ShadowDrop), half, Layout.PanelRadius);
        var c = Over(under, Layout.Shadow.ToVector3(), SoftShadow(shadow));
        c = Over(c, Layout.Panel.ToVector3(), Inside(d));
        return Over(c, Layout.PanelRim.ToVector3(), Layout.PanelRimAlpha * Inside(Abs(d) - Layout.PanelRimWidth / 2));
    }

    private static Vector4 BoardCell(Vector4 under, Vector2 p)
    {
        const int size = Layout.CellSize;
        int col = (int)p.X / size, row = (int)p.Y / size;
        float d = RoundedBox(p - new Vector2(col + 0.5f, row + 0.5f) * size, new Vector2(size / 2f - Layout.CellGap), Layout.CellRadius);
        return Over(under, ((row + col) % 2 == 0 ? Layout.CellLight : Layout.CellDark).ToVector3(), Inside(d));
    }
}
