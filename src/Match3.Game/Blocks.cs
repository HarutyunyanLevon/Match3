using Microsoft.Xna.Framework;
using static Match3.Game.Shapes;
using static System.MathF;

namespace Match3.Game;

// The drawings of pieces that are no candies, by piece id, and the cracks of damaged ones. Same shape space as Shapes; a cell ends at about 1.18.
static class Blocks
{
    public static readonly Dictionary<string, Func<Vector2, Vector4>> Looks = new() { ["ice"] = Ice, ["box"] = Box, ["jelly"] = Jelly, ["stone"] = Stone };

    // Clear in the middle, so the candy under it stays readable; frosted towards the rim.
    private static Vector4 Ice(Vector2 p)
    {
        const float half = 1.11f, radius = 0.3f, clear = 0.2f, frosted = 0.92f, frostFrom = -0.55f, rim = 0.05f, shine = 0.5f;
        float d = RoundedBox(p, new(half), radius);
        float frost = Smooth(frostFrom, 0, d + 0.16f * (Noise(p * 5) - 0.5f)), corner = Smooth(-0.5f, 1.6f, (p.X + p.Y) / 2); // deeper blue at the bottom right
        var color = Vector3.Lerp(Layout.IceDeep.ToVector3(), Layout.IceFrost.ToVector3(), Math.Clamp(0.35f + 0.75f * frost - 0.45f * corner, 0, 1));
        var c = Over(Vector4.Zero, color, MathHelper.Lerp(clear, frosted, frost) * Body(d));
        float slant = p.X + p.Y * 0.8f, glare = Math.Max(Band(slant, -0.72f, 0.13f), Band(slant, -0.4f, 0.04f));
        c = Over(c, Vector3.One, shine * glare * Body(d + 0.14f));
        return Over(c, Vector3.One, 0.9f * (1 - corner) * Body(Abs(d + rim) - rim / 2));
    }

    // A crate: planks behind a diagonal brace in a nailed frame.
    private static Vector4 Box(Vector2 p)
    {
        const float half = 1.04f, radius = 0.16f, inner = 0.64f, plank = inner * 2 / 3, brace = 0.17f, nail = 0.07f;
        float d = RoundedBox(p, new(half), radius), middle = (half + inner) / 2, beam = (half - inner) / 2;
        var c = Shadow(p, half, radius);
        Vector3 wood;
        if (Abs(p.Y) > inner) wood = Plank(p.X, Abs(p.Y) - middle, beam, 1, p.Y < 0 ? 3 : 8);
        else if (Abs(p.X) > inner) wood = Plank(p.Y, Abs(p.X) - middle, beam, 0.94f, p.X < 0 ? 5 : 13);
        else if (Abs(p.X + p.Y) / Sqrt(2) < brace) wood = Plank(p.X - p.Y, (p.X + p.Y) / Sqrt(2), brace, 1.04f, 21);
        else
        {
            float cast = Math.Min(Smooth(0, 0.16f, inner + p.Y), Smooth(0, 0.1f, Abs(p.X + p.Y) / Sqrt(2) - brace)); // shadow of the frame and the brace
            float column = Round(p.X / plank);
            wood = Plank(p.Y, p.X - column * plank, plank / 2, 0.78f, 30 + (int)column) * (0.6f + 0.4f * cast);
        }
        var corner = new Vector2(Abs(p.X), Abs(p.Y)) - new Vector2(middle);
        wood = Vector3.Lerp(wood, Layout.WoodDark.ToVector3(), 0.7f * (1 - Smooth(nail, nail * 1.6f, corner.Length())));
        wood = Vector3.Lerp(wood, Layout.Nail.ToVector3(), 1 - Smooth(nail * 0.7f, nail, corner.Length()));
        wood *= 1.12f - 0.16f * Smooth(-half, half, p.Y);
        return Over(c, wood, Body(d));
    }

    // One board: grain along it, a light upper and a dark lower edge, a dark gap to the next. across = -half..half.
    private static Vector3 Plank(float along, float across, float half, float light, int seed)
    {
        const float gap = 0.035f, bevel = 0.09f;
        float grain = Noise(new Vector2(along * 1.6f + seed * 7, across * 15 + seed * 3)) - 0.5f;
        float edge = half - Abs(across);
        float shade = light * (1 + 0.28f * grain) + 0.18f * -Sign(across) * (1 - Smooth(0, bevel, edge));
        return Vector3.Lerp(Layout.WoodDark.ToVector3(), Layout.Wood.ToVector3() * shade, Smooth(0, gap, edge));
    }

    // Lies under a candy, so it is brightest around it.
    private static Vector4 Jelly(Vector2 p)
    {
        const float half = 1.13f, radius = 0.36f, alpha = 0.88f, lip = 0.1f, rimAt = 0.13f, rimWidth = 0.06f;
        float d = RoundedBox(p, new(half), radius), up = RoundedBox(p + new Vector2(0, lip), new(half), radius);
        var color = Vector3.Lerp(Layout.JellyTop.ToVector3(), Layout.JellyBottom.ToVector3(), Smooth(-half, half, p.Y));
        color *= 1 - 0.35f * Smooth(-0.04f, 0.04f, up); // the thick lower edge
        color += Vector3.One * (0.35f * Exp(-Pow((up + rimAt) / rimWidth, 2)));
        var c = Over(Vector4.Zero, color, alpha * Body(d));
        float gloss = RoundedBox(p - new Vector2(-0.5f, -0.93f), new(0.36f, 0.055f), 0.055f), dot = (p - new Vector2(0.02f, -0.93f)).Length() - 0.055f;
        return Over(c, Vector3.One, 0.9f * Body(Math.Min(gloss, dot)));
    }

    private static readonly Vector2[] Facets = [new(0.05f, -0.08f), new(-0.5f, -0.62f), new(0.42f, -0.72f), new(0.82f, -0.12f), new(0.55f, 0.6f), new(-0.12f, 0.75f), new(-0.76f, 0.38f), new(-0.85f, -0.2f)];

    // A lump with flat faces, each with its own tilt to the light.
    private static Vector4 Stone(Vector2 p)
    {
        const float tilt = 0.85f, edge = 0.05f, outline = 0.09f;
        float d = Lump(p), shadow = Lump(p - new Vector2(0, Layout.CandyShadowDrop));
        var c = Over(Vector4.Zero, Layout.Shadow.ToVector3(), Layout.CandyShadowAlpha * (1 - Smooth(-0.12f, 0.2f, shadow)));
        var (near, second, at) = (float.MaxValue, float.MaxValue, Vector2.Zero);
        foreach (var f in Facets)
        {
            float l = Vector2.Distance(p, f);
            if (l < near) (near, second, at) = (l, near, f);
            else second = Min(second, l);
        }
        float lit = Math.Clamp(Vector3.Dot(Vector3.Normalize(new(at * tilt, 1)), Light), 0, 1);
        float light = 0.12f + 0.85f * lit + 0.16f * (Noise(p * 7) - 0.5f) + 0.18f * (1 - Smooth(0, edge, second - near)); // bright edges between the faces
        light = (light + 0.25f * Sugar(p)) * (1 - 0.5f * Smooth(-outline, 0, d));
        return Over(c, Vector3.Lerp(Layout.StoneDark.ToVector3(), Layout.StoneLight.ToVector3(), light), Body(d));

        static float Lump(Vector2 p)
        {
            float turn = Atan2(p.Y, p.X), length = Pow(Pow(Abs(p.X), 2.6f) + Pow(Abs(p.Y), 2.6f), 1 / 2.6f);
            return length - 0.95f - 0.05f * Sin(3 * turn + 1) - 0.035f * Sin(5 * turn + 2);
        }
    }

    // Jagged lines from one point of impact, in the order they appear.
    private static readonly Vector2 Impact = new(-0.08f, -0.06f);
    private static readonly (int Stage, Vector2[] Line)[] CrackLines =
    [
        (1, [Impact, new(0.2f, 0.18f), new(0.16f, 0.46f), new(0.5f, 0.72f), new(0.52f, 1.1f)]),
        (1, [Impact, new(-0.34f, -0.22f), new(-0.36f, -0.5f), new(-0.66f, -0.66f)]),
        (2, [Impact, new(0.2f, -0.28f), new(0.5f, -0.3f), new(0.62f, -0.66f), new(0.96f, -0.82f)]),
        (2, [Impact, new(-0.36f, 0.14f), new(-0.46f, 0.44f), new(-0.8f, 0.56f), new(-1.1f, 0.86f)]),
        (2, [new(-0.66f, -0.66f), new(-0.7f, -1.1f)]),
        (2, [new(0.16f, 0.46f), new(-0.08f, 0.7f), new(-0.06f, 0.92f)]),
        (3, [new(0.5f, -0.3f), new(0.74f, -0.08f), new(1.1f, -0.04f)]),
        (3, [new(-0.36f, -0.5f), new(-0.08f, -0.7f), new(0.02f, -1.1f)]),
        (3, [new(-0.34f, -0.22f), new(-0.72f, -0.16f), new(-1.1f, -0.3f)]),
        (3, [new(0.5f, 0.72f), new(0.78f, 0.5f), new(1.1f, 0.56f)]),
        (3, [new(-0.46f, 0.44f), new(-0.4f, 0.8f), new(-0.56f, 1.1f)]),
    ];

    // Dark lines with a light lower edge, so they show on any piece.
    public static Vector4 Cracks(Vector2 p, int stage)
    {
        const float fadeFrom = 0.75f, fadeTo = 1.02f, light = 0.035f; // the lines end before the corners, inside rounder pieces too
        float inside = 1 - Smooth(fadeFrom, fadeTo, p.Length());
        var c = Over(Vector4.Zero, Vector3.One, 0.85f * inside * Line(p - new Vector2(light)));
        return Over(c, Layout.Shadow.ToVector3(), 0.85f * inside * Line(p));

        float Line(Vector2 p)
        {
            const float widest = 0.05f, thinnest = 0.018f, soft = 0.02f;
            float d = float.MaxValue;
            foreach (var (from, line) in CrackLines)
                for (int i = 1; i < line.Length && from <= stage; i++) d = Min(d, Segment(p, line[i - 1], line[i]));
            float width = MathHelper.Lerp(widest, thinnest, Math.Clamp(Vector2.Distance(p, Impact), 0, 1));
            return 1 - Smooth(width - soft, width + soft, d);
        }
    }

    // Distance from a point to a line between two others.
    internal static float Segment(Vector2 p, Vector2 a, Vector2 b)
    {
        var way = b - a;
        return Vector2.Distance(p, a + way * Math.Clamp(Vector2.Dot(p - a, way) / way.LengthSquared(), 0, 1));
    }

    private static Vector4 Shadow(Vector2 p, float half, float radius) => Over(Vector4.Zero, Layout.Shadow.ToVector3(),
        Layout.CandyShadowAlpha * (1 - Smooth(-0.12f, 0.2f, RoundedBox(p - new Vector2(0, Layout.CandyShadowDrop), new(half), radius))));

    private static float Band(float x, float at, float half) => 1 - Smooth(half - 0.02f, half + 0.02f, Abs(x - at));

    // Smooth pseudo-random 0..1.
    private static float Noise(Vector2 p)
    {
        int x = (int)Floor(p.X), y = (int)Floor(p.Y);
        float u = Smooth(0, 1, p.X - x), v = Smooth(0, 1, p.Y - y);
        return MathHelper.Lerp(MathHelper.Lerp(Hash(x, y), Hash(x + 1, y), u), MathHelper.Lerp(Hash(x, y + 1), Hash(x + 1, y + 1), u), v);
    }
}
