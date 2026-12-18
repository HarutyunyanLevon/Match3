using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Match3.Game;

// White shape textures indexed by (int)PieceColor; tint with Colors[i] at draw time.
public static class Shapes
{
    public static readonly Color[] Colors =
        [new(235, 70, 70), new(80, 200, 90), new(70, 140, 240), new(245, 210, 60), new(170, 90, 220)];

    // Inside tests in [-1, 1] space, y down. Order matches PieceColor: circle, square, triangle, diamond, hexagon.
    private static readonly Func<float, float, bool>[] Inside =
    [
        (x, y) => x * x + y * y <= 0.81f,
        (x, y) => Math.Abs(x) <= 0.75f && Math.Abs(y) <= 0.75f,
        (x, y) => y <= 0.75f && Math.Abs(x) <= (y + 0.85f) / 1.6f * 0.9f,
        (x, y) => Math.Abs(x) + Math.Abs(y) <= 0.9f,
        (x, y) => Math.Abs(y) <= 0.78f && 0.866f * Math.Abs(x) + 0.5f * Math.Abs(y) <= 0.78f,
    ];

    public static Texture2D[] Create(GraphicsDevice gd, int size = 64)
    {
        const int ss = 4; // 4x4 supersampling for anti-aliased edges
        return Inside.Select(inside =>
        {
            var data = new Color[size * size];
            for (int py = 0; py < size; py++)
            for (int px = 0; px < size; px++)
            {
                int hits = 0;
                for (int sy = 0; sy < ss; sy++)
                for (int sx = 0; sx < ss; sx++)
                    if (inside((px + (sx + 0.5f) / ss) / size * 2 - 1, (py + (sy + 0.5f) / ss) / size * 2 - 1)) hits++;
                data[py * size + px] = Color.White * (hits / (float)(ss * ss)); // premultiplied alpha
            }
            var tex = new Texture2D(gd, size, size);
            tex.SetData(data);
            return tex;
        }).ToArray();
    }
}
