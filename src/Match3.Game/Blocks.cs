using Microsoft.Xna.Framework;
using static Match3.Game.Shapes;
using static System.MathF;

namespace Match3.Game;

// The drawings of pieces that are no candies, by piece id, and the cracks of damaged ones. Same shape space as Shapes; a cell ends at about 1.18.
static class Blocks
{
    public static readonly Dictionary<string, Func<Vector2, Vector4>> Looks = new() { ["ice"] = Ice, ["box"] = Box, ["jelly"] = Jelly, ["stone"] = Stone, ["slime"] = Slime, ["cherry"] = Cherry, ["color_ball"] = ColorBall };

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

    // A blob of goo that fills the cell, with drips along its lower edge, bubbles and two eyes.
    private static Vector4 Slime(Vector2 p)
    {
        const float thick = 0.42f;
        float d = Blob(p);
        var c = Over(Vector4.Zero, Layout.Shadow.ToVector3(), Layout.CandyShadowAlpha * (1 - Smooth(-0.12f, 0.2f, Blob(p - new Vector2(0, Layout.CandyShadowDrop)))));
        float edge = Smooth(-thick, 0, d), lower = Smooth(-0.6f, 1.1f, p.Y);
        var goo = Vector3.Lerp(Layout.SlimeLight.ToVector3(), Layout.SlimeDark.ToVector3(), Math.Clamp(0.75f * edge * (0.35f + lower) + 0.35f * lower, 0, 1));
        foreach (var (x, y, r) in new[] { (-0.62f, 0.4f, 0.13f), (0.5f, 0.62f, 0.1f), (0.74f, 0.2f, 0.07f), (-0.3f, 0.72f, 0.07f) })
        {
            float b = (p - new Vector2(x, y)).Length() - r;
            goo = Vector3.Lerp(goo, Layout.SlimeDark.ToVector3(), 0.45f * Body(Abs(b) - 0.015f));
            goo = Vector3.Lerp(goo, Vector3.One, 0.8f * Body((p - new Vector2(x - r * 0.35f, y - r * 0.35f)).Length() - r * 0.3f));
        }
        c = Over(c, goo, Body(d));
        c = Over(c, Vector3.One, 0.75f * Body(RoundedBox(p - new Vector2(-0.3f, -0.83f), new(0.3f, 0.05f), 0.05f))); // gloss
        foreach (var (eye, r) in new[] { (new Vector2(-0.34f, -0.22f), 0.33f), (new Vector2(0.38f, -0.2f), 0.27f) })
        {
            c = Over(c, Layout.SlimeDark.ToVector3(), 0.7f * Body((p - eye - new Vector2(0, 0.04f)).Length() - r - 0.03f));
            c = Over(c, Vector3.One, Body((p - eye).Length() - r));
            var pupil = eye + new Vector2(0.06f, 0.07f);
            c = Over(c, Layout.Shadow.ToVector3(), Body((p - pupil).Length() - r * 0.52f));
            c = Over(c, Vector3.One, Body((p - pupil + new Vector2(r * 0.2f)).Length() - r * 0.17f));
        }
        return c;

        static float Blob(Vector2 p)
        {
            float drip = p.Y > 0 ? 0.09f * Cos(p.X * 7.5f + 0.6f) : 0.03f * Cos(p.X * 6);
            return RoundedBox(p with { Y = p.Y - Sign(p.Y) * drip * Smooth(0, 0.7f, Abs(p.Y)) }, new(1.08f, 0.99f), 0.52f);
        }
    }

    // Two cherries on one forked stem, with a leaf.
    private static Vector4 Cherry(Vector2 p)
    {
        const float stem = 0.05f, radius = 0.5f;
        var (top, left, right) = (new Vector2(0.14f, -0.92f), new Vector2(-0.46f, 0.42f), new Vector2(0.5f, 0.5f));
        var c = Vector4.Zero;
        foreach (var at in new[] { left, right })
            c = Over(c, Layout.Shadow.ToVector3(), Layout.CandyShadowAlpha * (1 - Smooth(-0.12f, 0.2f, (p - at - new Vector2(0, Layout.CandyShadowDrop)).Length() - radius)));
        foreach (var (at, bend) in new[] { (left, new Vector2(-0.34f, -0.4f)), (right, new Vector2(0.44f, -0.35f)) })
        {
            float d = float.MaxValue;
            var last = top;
            for (int i = 1; i <= 8; i++)
            {
                float t = i / 8f;
                var next = Vector2.Lerp(Vector2.Lerp(top, bend, t), Vector2.Lerp(bend, at - new Vector2(0, radius * 0.75f), t), t);
                d = Min(d, Segment(p, last, next));
                last = next;
            }
            c = Over(c, Layout.LeafDark.ToVector3(), Body(d - stem - 0.03f));
            c = Over(c, Layout.Leaf.ToVector3(), Body(d - stem + 0.01f));
        }
        // The leaf: where two circles meet.
        var q = p - new Vector2(0.56f, -0.8f);
        var (along, across) = (0.95f * q.X + 0.3f * q.Y, 0.95f * q.Y - 0.3f * q.X);
        float leaf = Max(new Vector2(along, across - 0.34f).Length(), new Vector2(along, across + 0.34f).Length()) - 0.56f;
        var green = Vector3.Lerp(Layout.Leaf.ToVector3(), Layout.LeafDark.ToVector3(), Math.Clamp(Smooth(-0.25f, 0.25f, across) + Body(Abs(across) - 0.015f), 0, 1));
        c = Over(Over(c, Layout.LeafDark.ToVector3(), Body(leaf)), green, Body(leaf + 0.04f));
        foreach (var at in new[] { right, left })
        {
            var s = (p - at) / radius;
            float d = (s.Length() - 1) * radius, up = Sqrt(Math.Max(0, 1 - s.LengthSquared()));
            float lit = Math.Max(0, Vector3.Dot(new(s, up), Light)), dimple = Smooth(0.05f, 0.3f, ((s - new Vector2(0, -0.78f)) * new Vector2(0.6f, 1.4f)).Length());
            var red = Vector3.Lerp(Layout.CherryDark.ToVector3(), Layout.CherryLight.ToVector3(), lit * (0.5f + 0.5f * dimple));
            c = Over(c, red, Body(d));
            c = Over(c, Vector3.One, 0.95f * (1 - Smooth(0.1f, 0.2f, ((s - new Vector2(-0.36f, -0.36f)) * new Vector2(1, 1.3f)).Length())));
            c = Over(c, Layout.CherryLight.ToVector3(), 0.6f * Body(Abs(d + 0.07f) - 0.02f) * Smooth(0.3f, 0.9f, s.X + s.Y)); // light along the lower edge
        }
        return c;
    }

    // A dark pearl with sprinkles of all candy colours on it.
    private static Vector4 ColorBall(Vector2 p)
    {
        const float radius = 0.96f, density = 2.1f, length = 0.2f, width = 0.085f, pole = 0.35f;
        float d = p.Length() - radius, up = Sqrt(Math.Max(0, 1 - p.LengthSquared() / (radius * radius)));
        var c = Over(Vector4.Zero, Layout.Shadow.ToVector3(), Layout.CandyShadowAlpha * (1 - Smooth(-0.12f, 0.2f, (p - new Vector2(0, Layout.CandyShadowDrop)).Length() - radius)));
        c = Over(c, Vector3.One, 0.5f * Exp(-Math.Max(0, d) * Math.Max(0, d) / 0.012f)); // a pale halo, or it sinks into the dark board
        float lit = Math.Max(0, Vector3.Dot(new(p / radius, up), Light));
        var ball = Vector3.Lerp(Layout.BallDark.ToVector3(), Layout.BallLight.ToVector3(), lit * lit);
        // One sprinkle per square of a grid that is wrapped around the ball, each turned its own way.
        var round = p * (1 + pole * (1 - up)) * density + new Vector2(20);
        for (int i = 0; i < 9; i++)
        {
            int x = (int)Floor(round.X) + i % 3 - 1, y = (int)Floor(round.Y) + i / 3 - 1;
            var (sin, cos) = SinCos(Hash(x, y) * Tau);
            var at = round - new Vector2(x + 0.3f + 0.4f * Hash(y, x), y + 0.3f + 0.4f * Hash(x + 5, y));
            var way = new Vector2(cos, sin) * length * density / 2;
            float s = Segment(at, -way, way) - width * density;
            var color = Layout.Rainbow[((x + 2 * y) % Layout.Rainbow.Length + Layout.Rainbow.Length) % Layout.Rainbow.Length].ToVector3(); // never the same side by side
            ball = Vector3.Lerp(ball, Vector3.Lerp(color, Vector3.One, 0.15f) * (0.65f + 0.5f * lit), 1 - Smooth(-0.04f, 0.04f, s));
        }
        c = Over(c, ball, Body(d));
        c = Over(c, Vector3.One, 0.45f * Body(Abs(d + 0.05f) - 0.015f) * Smooth(-0.2f, 1, (p.X + p.Y) / radius)); // light along the lower edge
        return Over(c, Vector3.One, 0.85f * (1 - Smooth(0.08f, 0.2f, ((p - new Vector2(-0.36f, -0.46f)) * new Vector2(0.8f, 1.3f)).Length())));
    }

    // A birthday cake on a plate, seen from above the front, with a candle on every slice that is left. Slices go from the front, around to its right.
    internal static Vector4 Cake(Vector2 p, int slices)
    {
        const float fine = 0.75f * Layout.CandyTextureReach / Layout.CakeTextureSize; // a quarter of a pixel and more
        var sum = Vector4.Zero;
        foreach (var (x, y) in new[] { (-fine, -fine), (fine, -fine), (-fine, fine), (fine, fine) }) sum += CakeAt(p + new Vector2(x, y), slices); // smooth edges
        return sum / 4;
    }

    private static Vector4 CakeAt(Vector2 p, int slices)
    {
        const float flat = 0.66f, floor = 0.24f, radius = 0.9f, plate = 1.06f, height = 0.46f, candleAt = 0.58f; // flat = how much the tilt shortens what lies; floor = the plate's middle
        const int steps = 48;
        const float start = Tau / 4 - Tau / Layout.CakeSlices / 2; // the first slice to go is the one in front
        float Place(Vector2 g) => ((Atan2(g.Y, g.X) - start) / Tau + 1) % 1 * Layout.CakeSlices; // which slice, and where in it
        bool Cut(Vector2 g) => g.Length() > radius || Place(g) < Layout.CakeSlices - slices;

        var ground = new Vector2(p.X, (p.Y - floor) / flat);
        var c = Over(Vector4.Zero, Layout.Shadow.ToVector3(), Layout.CandyShadowAlpha * (1 - Smooth(-0.1f, 0.12f, new Vector2(p.X, (p.Y - floor - 0.1f) / flat).Length() - plate)));
        c = Over(c, Layout.Plate.ToVector3() * 0.6f, Body(new Vector2(p.X, (p.Y - floor - 0.05f) / flat).Length() - plate));
        float rim = ground.Length() - plate;
        var dish = Layout.Plate.ToVector3() * (0.92f + 0.12f * Smooth(-0.12f, -0.1f, rim));
        dish = Vector3.Lerp(dish, Layout.Sponge.ToVector3() * 0.9f, Smooth(0.8f, 0.86f, Noise(ground * 13)) * Body(ground.Length() - radius)); // crumbs
        bool Shaded(Vector2 g) => !Cut(g) || !Cut(g + new Vector2(-0.12f, -0.1f)); // beside the rest of the cake
        c = Over(c, dish * (Shaded(ground) ? 0.72f : 1), Body(rim));

        // Down from the top of the cake to the first point of it that lies under this pixel.
        for (int i = 0; i <= steps; i++)
        {
            float up = 1 - i / (float)steps;
            var g = new Vector2(p.X, (p.Y - floor + up * height) / flat);
            if (Cut(g)) continue;
            c = new(i == 0 ? CakeTop(g, Place(g)) : g.Length() > radius - 0.03f ? CakeSide(g, up) : CakeInside(g, up, Place(g)), 1);
            break;
        }

        for (int n = 0; n < Layout.CakeSlices; n++) // from the back to the front
        {
            int slice = (Layout.CakeSlices / 2 + (n % 2 == 0 ? n / 2 : -(n + 1) / 2) + Layout.CakeSlices) % Layout.CakeSlices;
            if (slice < Layout.CakeSlices - slices) continue;
            var (sin, cos) = SinCos(start + (slice + 0.5f) * Tau / Layout.CakeSlices);
            c = Candle(c, p - new Vector2(cos * candleAt, sin * candleAt * flat + floor - height), Layout.Rainbow[slice % Layout.Rainbow.Length].ToVector3());
        }
        return c;
    }

    // Icing with sprinkles, a thick edge, and lines where the slices will be cut.
    private static Vector3 CakeTop(Vector2 g, float place)
    {
        float r = g.Length(), line = Abs(place - Round(place)) * r * Tau / Layout.CakeSlices;
        var c = Layout.Icing.ToVector3() * (0.97f - 0.1f * Smooth(-0.9f, 0.9f, g.X + g.Y));
        c = Vector3.Lerp(c, Layout.IcingPink.ToVector3(), Smooth(0.79f, 0.81f, r));
        c *= 1 - 0.28f * (1 - Smooth(0.008f, 0.03f, line));
        var spot = g * 6.5f + new Vector2(20);
        int x = (int)Floor(spot.X), y = (int)Floor(spot.Y);
        var (sin, cos) = SinCos(Hash(x, y) * Tau);
        float sprinkle = Segment(spot - new Vector2(x + 0.5f, y + 0.5f), new Vector2(cos, sin) * -0.2f, new Vector2(cos, sin) * 0.2f) - 0.11f;
        return Vector3.Lerp(c, Layout.Rainbow[(x + 2 * y) % Layout.Rainbow.Length].ToVector3(), r < 0.76f ? Body(sprinkle) : 0);
    }

    // Pink icing that runs down over a white wall, with a row of cream at the foot.
    private static Vector3 CakeSide(Vector2 g, float up)
    {
        float turn = Atan2(g.Y, g.X), run = 0.6f + 0.17f * Sin(turn * 11) + 0.07f * Sin(turn * 17 + 1);
        var c = Vector3.Lerp(Layout.Icing.ToVector3(), Layout.IcingPink.ToVector3(), Smooth(run - 0.03f, run + 0.03f, up));
        c *= 1 - 0.25f * (1 - Smooth(0, 0.12f, Abs(up - run + 0.06f))) * (up < run ? 1 : 0); // shadow under the drips
        float bead = new Vector2((turn * 5 / PI * 2 + 100) % 1 - 0.5f, (up - 0.1f) * 3.4f).Length();
        c = Vector3.Lerp(c, Vector3.One * (1.02f - 0.5f * bead), Smooth(0.5f, 0.44f, bead));
        return c * (0.94f - 0.26f * g.X);
    }

    // The cut: sponge and jam in layers under the icing. The side that looks to the left is lighter.
    private static Vector3 CakeInside(Vector2 g, float up, float place)
    {
        float wave = up + 0.02f * Sin(g.Length() * 14);
        var c = Layout.Sponge.ToVector3() * (0.86f + 0.3f * Noise(g * 9 + new Vector2(up * 24, up * 31)));
        foreach (float jam in new[] { 0.3f, 0.6f })
        {
            c = Vector3.Lerp(c, Layout.Icing.ToVector3(), 1 - Smooth(0.065f, 0.08f, Abs(wave - jam)));
            c = Vector3.Lerp(c, Layout.Jam.ToVector3(), 1 - Smooth(0.025f, 0.04f, Abs(wave - jam)));
        }
        c = Vector3.Lerp(c, Layout.IcingPink.ToVector3(), Smooth(0.87f, 0.9f, up));
        return c * (place % 1 < 0.5f ? 0.8f : 1);
    }

    // p = 0 at its foot.
    private static Vector4 Candle(Vector4 c, Vector2 p, Vector3 color)
    {
        const float tall = 0.27f, half = 0.042f, cream = 0.1f;
        float foot = (p * new Vector2(1, 1.5f)).Length() - cream;
        c = Over(c, Vector3.Lerp(Layout.Icing.ToVector3(), Layout.IcingPink.ToVector3(), Smooth(-0.04f, 0.09f, p.Y + p.X * 0.5f)), Body(foot));
        float stick = RoundedBox(p + new Vector2(0, tall / 2), new(half, tall / 2), 0.015f);
        var wax = Vector3.Lerp(color, Vector3.One, Smooth(-0.2f, 0.2f, Sin((p.Y + p.X * 0.8f) * 60)) * 0.85f) * (0.95f - 3.5f * Math.Max(0, p.X));
        c = Over(Over(c, Layout.Shadow.ToVector3(), 0.5f * Body(stick - 0.012f)), wax, Body(stick));
        var flame = p + new Vector2(0, tall + 0.065f);
        c = Over(c, Layout.Ember.ToVector3(), 0.45f * Exp(-flame.LengthSquared() / 0.008f));
        float drop = (flame * new Vector2(flame.Y < 0 ? 2.2f + 8 * -flame.Y : 2.2f, 1)).Length() - 0.075f;
        c = Over(c, Layout.BlastGlow.ToVector3(), Body(drop));
        return Over(c, Layout.Core.ToVector3(), Body(drop + 0.03f));
    }

    // A long biscuit from the front: its top with a waffle pattern, below it three sheets with pink cream between them. Damaged, it has lost a bite.
    internal static Vector4 Wafer(Vector2 p, bool whole)
    {
        const float half = Layout.WaferLong * 0.97f, high = 0.82f, radius = 0.12f, fold = -0.12f; // fold = where the top ends and the front begins
        const float square = 0.4f, flat = 0.62f, groove = 0.06f, sheets = 2.5f;
        p.X *= Layout.WaferLong; // the texture is as high as it is wide
        float d = Outline(p);
        var c = Over(Vector4.Zero, Layout.Shadow.ToVector3(), Layout.CandyShadowAlpha * (1 - Smooth(-0.12f, 0.2f, Outline(p - new Vector2(0, Layout.CandyShadowDrop)))));
        float crumb = 1 + 0.16f * (Noise(p * 14) - 0.5f);
        Vector3 Biscuit(float light) => Vector3.Lerp(Layout.WaferDark.ToVector3(), Layout.WaferLight.ToVector3(), Math.Clamp(light, 0, 1)) * crumb;

        Vector3 color;
        if (p.Y < fold)
        {
            // Pits between raised lines: lit from the top left, so dark at their top left and light at their bottom right.
            var at = new Vector2(p.X + (p.Y - fold) * 0.3f, (p.Y - fold) / flat) / square;
            var pit = new Vector2(at.X - Floor(at.X), at.Y - Floor(at.Y)) - new Vector2(0.5f);
            float edge = (0.5f - Max(Abs(pit.X), Abs(pit.Y))) * square;
            float deep = Smooth(groove * 0.6f, groove * 1.4f, edge);
            color = Biscuit(1 - deep * (0.42f - 0.42f * (pit.X + pit.Y)));
        }
        else
        {
            float t = (p.Y - fold) / (high - fold) * sheets + 0.03f * Sin(p.X * 9), part = t % 1; // a sheet is the first half of each part
            color = part < 0.5f ? Biscuit(0.86f - 0.5f * Smooth(0.3f, 0.5f, part) - 0.06f * Sin(p.X * 26))
                : Vector3.Lerp(Layout.IcingPink.ToVector3(), Vector3.One, 0.45f * (1 - Smooth(0, 0.16f, Abs(part - 0.68f)))) * (0.8f + 0.2f * Smooth(0.5f, 0.62f, part));
            color *= 1 - 0.2f * Smooth(0, 1, (p.Y - fold) / (high - fold));
        }
        if (!whole) color = Vector3.Lerp(color, Layout.Sponge.ToVector3() * crumb, 0.85f * Smooth(-0.13f, -0.09f, -Bite(p))); // the broken edge is pale
        color = Vector3.Lerp(color, Layout.WaferDark.ToVector3() * 0.6f, 0.75f * Smooth(-0.06f, 0, d)); // outline
        c = Over(c, color, Body(d));
        return Over(c, Vector3.One, 0.5f * Body(RoundedBox(p - new Vector2(-half * 0.45f, -high + 0.1f), new(half * 0.4f, 0.025f), 0.025f)) * Body(d)); // gloss on the back edge

        float Outline(Vector2 q)
        {
            float box = RoundedBox(q, new(half, high), radius);
            return whole ? box : Max(box, -Bite(q));
        }

        // Teeth marks at the top right.
        static float Bite(Vector2 q)
        {
            float bite = float.MaxValue;
            foreach (var (x, y, r) in new[] { (half, -high, 0.62f), (half - 0.62f, -high - 0.05f, 0.42f), (half + 0.1f, -0.05f, 0.42f) }) bite = Min(bite, (q - new Vector2(x, y)).Length() - r);
            return bite;
        }
    }

    // Two pairs of sugar wings, each upper one with the candy's own shape on it (emblem = distance to it), and a striped body.
    internal static Vector4 Butterfly(Vector2 p, Vector3 color, Func<Vector2, float> emblem)
    {
        const float edge = 0.055f, body = 0.09f, feeler = 0.035f, emblemSize = 0.23f;
        float d = Wings(p);
        var c = Over(Vector4.Zero, Layout.Shadow.ToVector3(), Layout.CandyShadowAlpha * (1 - Smooth(-0.12f, 0.2f, Wings(p - new Vector2(0, Layout.CandyShadowDrop)))));
        if (d > 0) c = Over(c, Vector3.Lerp(color, Vector3.One, Layout.HaloWhiteness), Layout.HaloAlpha * Exp(-d * d / (Layout.HaloWidth * Layout.HaloWidth)));
        var q = p with { X = Abs(p.X) };
        float near = Smooth(0, 0.95f, q.X); // the wings are deep at the body and light at the tips
        var wing = Vector3.Lerp(color * color * 0.7f + color * 0.1f, Vector3.Lerp(color, Vector3.One, 0.28f), near);
        wing = Vector3.Lerp(wing, Vector3.One, 0.8f * Sugar(p));
        float vein = Min(Segment(q, new(0.05f, 0), new(0.9f, 0.06f)), Segment(q, new(0.05f, 0.05f), new(0.55f, 0.85f)));
        wing = Vector3.Lerp(wing, color * color * 0.5f, 0.55f * (1 - Smooth(0.01f, 0.05f, vein)));
        wing = Vector3.Lerp(wing, Layout.Stripe.ToVector3(), 0.92f * Body(Abs(d + edge) - edge * 0.4f)); // a white rim inside the outline
        wing = Vector3.Lerp(wing, Layout.Stripe.ToVector3(), Body(emblem((q - new Vector2(0.56f, -0.42f)) / emblemSize) * emblemSize));
        wing = Vector3.Lerp(wing, Layout.Stripe.ToVector3(), Body((q - new Vector2(0.42f, 0.5f)).Length() - 0.09f));
        c = Over(c, wing, Body(d));
        float feelers = Min(Segment(q, new(0.03f, -0.5f), new(0.12f, -0.82f)), Segment(q, new(0.12f, -0.82f), new(0.25f, -0.95f))) - feeler;
        float trunk = Min(Segment(p, new(0, -0.42f), new(0, 0.62f)) - body, (p - new Vector2(0, -0.5f)).Length() - body * 1.35f);
        c = Over(c, Layout.Shadow.ToVector3(), Body(Min(Min(feelers, trunk - 0.035f), (q - new Vector2(0.26f, -0.96f)).Length() - 0.065f)));
        var fur = Vector3.Lerp(Layout.BugDark.ToVector3(), Layout.BugLight.ToVector3(), Smooth(-0.2f, 0.2f, Sin(p.Y * 16)));
        return Over(c, fur * (1.05f - 2.2f * Math.Max(0, p.X)), Body(trunk));

        static float Wings(Vector2 p)
        {
            p.X = Abs(p.X);
            float upper = Oval(p - new Vector2(0.55f, -0.4f), 0.56f, 0.46f, -0.6f), lower = Oval(p - new Vector2(0.42f, 0.46f), 0.42f, 0.36f, 0.85f);
            return Min(upper, lower);
        }

        // The long half axis is turned by angle from the X axis.
        static float Oval(Vector2 p, float a, float b, float angle)
        {
            var (sin, cos) = SinCos(angle);
            p = new(cos * p.X + sin * p.Y, cos * p.Y - sin * p.X);
            return ((p / new Vector2(a, b)).Length() - 1) * b;
        }
    }

    // A white bucket full of paint that runs down over its rim, with the candy's own shape on the front.
    internal static Vector4 Paint(Vector2 p, Vector3 color, Func<Vector2, float> emblem)
    {
        const float top = -0.36f, bottom = 0.98f, wide = 0.84f, narrow = 0.62f, flat = 0.3f, emblemSize = 0.3f, handle = 0.055f;
        float d = Bucket(p);
        var c = Over(Vector4.Zero, Layout.Shadow.ToVector3(), Layout.CandyShadowAlpha * (1 - Smooth(-0.12f, 0.2f, Bucket(p - new Vector2(0, Layout.CandyShadowDrop)))));
        float around = Math.Max(0, RoundedBox(p - new Vector2(0, 0.24f), new(0.84f, 0.76f), 0.35f)); // rounder than the bucket, or its corners would shine
        c = Over(c, Vector3.Lerp(color, Vector3.One, Layout.HaloWhiteness), Layout.HaloAlpha * Exp(-around * around / (Layout.HaloWidth * Layout.HaloWidth)));
        float bow = p.Y < top ? Abs(((p - new Vector2(0, top)) / new Vector2(0.76f, 0.64f)).Length() - 1) * 0.64f : float.MaxValue;
        c = Over(c, Layout.Shadow.ToVector3(), Body(bow - handle - 0.03f));
        c = Over(c, Layout.BucketLight.ToVector3(), Body(bow - handle));
        float across = p.X / wide, lit = 1 - Smooth(-0.5f, 1.1f, across) - 0.35f * Smooth(0.4f, 1.1f, -across);
        c = Over(c, Vector3.Lerp(Vector3.Lerp(Layout.BucketDark.ToVector3(), Layout.BucketLight.ToVector3(), lit), color, 0.25f), Body(d));
        c = Over(c, color * 0.9f, Body(emblem((p - new Vector2(0, 0.52f)) / emblemSize) * emblemSize));
        // The paint: the open top, and drips of their own length each.
        float rim = ((p - new Vector2(0, top)) / new Vector2(wide + 0.04f, flat)).Length() - 1, drips = float.MaxValue;
        foreach (var (x, y, r) in new[] { (-0.66f, 0.3f, 0.13f), (-0.36f, 0.02f, 0.13f), (0.38f, 0.1f, 0.12f), (0.66f, 0.5f, 0.12f) })
            drips = Min(drips, Segment(p, new(x, top), new(x, y)) - r);
        var deep = color * color * 0.75f + color * 0.12f;
        c = Over(c, Vector3.Lerp(deep, color, 0.75f), Body(Min(rim * flat, drips)));
        c = Over(c, Vector3.One, 0.5f * Body(Min(Segment(p, new(-0.7f, top + 0.2f), new(-0.7f, 0.22f)), Segment(p, new(0.62f, top + 0.2f), new(0.62f, 0.4f))) - 0.025f)); // gloss on two drips
        c = Over(c, deep, 0.85f * Body((((p - new Vector2(0, top)) / new Vector2(wide - 0.08f, flat - 0.08f)).Length() - 1) * flat));
        c = Over(c, Vector3.Lerp(color, Vector3.One, 0.2f), Body((((p - new Vector2(0, top + 0.03f)) / new Vector2(wide - 0.13f, flat - 0.12f)).Length() - 1) * flat));
        return Over(c, Vector3.One, 0.75f * Body((((p - new Vector2(-0.3f, top - 0.04f)) / new Vector2(0.24f, 0.05f)).Length() - 1) * 0.05f));

        static float Bucket(Vector2 p)
        {
            float t = (p.Y - top) / (bottom - top), half = MathHelper.Lerp(wide, narrow, Math.Clamp(t, 0, 1));
            float sag = flat * 0.5f * Sqrt(Math.Max(0, 1 - p.X * p.X / (half * half))); // the bottom is round too
            return Max(Max(Abs(p.X) - half, top - p.Y), p.Y - bottom + flat * 0.5f - sag);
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
