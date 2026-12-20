using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Match3.Game.Shapes;
using static System.MathF;

namespace Match3.Game;

// The whole window behind everything that moves, baked once at startup: dusk gradient, soft lights and, if given, the board.
public static class Backdrop
{
    public static Texture2D Bake(GraphicsDevice gd, Rectangle? board = null)
    {
        var size = new Vector2(Layout.WindowWidth, Layout.WindowHeight);
        var rng = new Random(Layout.BokehSeed);
        var lights = Enumerable.Range(0, Layout.BokehCount).Select(_ =>
            (At: new Vector2(rng.Next(Layout.WindowWidth), rng.Next(Layout.WindowHeight)), Radius: (float)rng.Next(Layout.BokehMin, Layout.BokehMax))).ToArray();
        return Texture(gd, Layout.WindowWidth, Layout.WindowHeight, p =>
        {
            p += size / 2;
            var c = new Vector4(Vector3.Lerp(Layout.BackgroundTop.ToVector3(), Layout.Background.ToVector3(), p.Y / size.Y), 1);
            foreach (var (at, radius) in lights) c = Over(c, Vector3.One, Layout.BokehAlpha * Inside(Vector2.Distance(p, at) - radius));
            if (board is not { } b) return c;
            c = Panel(c, p - b.Center.ToVector2(), b.Size.ToVector2() / 2 + new Vector2(Layout.PanelMargin));
            return b.Contains(p) ? BoardCell(c, p - b.Location.ToVector2()) : c;
        });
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
