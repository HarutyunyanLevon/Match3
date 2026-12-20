using Match3.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static System.MathF;
using Effect = Match3.Core.Effect;

namespace Match3.Game;

// Sugar candies, baked once at startup from distance fields: every colour x every look.
// Shape space: the candy fills about [-1, 1], y down; the texture reaches Layout.CandyTextureReach for the shadow and halo.
public class Shapes
{
    // A soft maximum of the polygon's edges gives plump rounded corners; higher Sharpness = tighter corners.
    private record Form(Vector2[] Normals, float Radius, float Sharpness, float Drop = 0, float Narrow = 1);

    private static Form Polygon(int sides, float turn, float radius, float sharpness, float drop = 0, float narrow = 1) =>
        new([.. Enumerable.Range(0, sides).Select(i => Direction(turn + i * Tau / sides))], radius, sharpness, drop, narrow);

    // Order matches PieceColor: circle, square, triangle, diamond, hexagon.
    private static readonly Form[] Forms =
    [
        new([], 0.88f, 0),
        Polygon(4, 0, 0.84f, 9),
        Polygon(3, PI / 2, 0.58f, 9, drop: 0.2f),
        Polygon(4, PI / 4, 0.74f, 11, narrow: 1.1f),
        Polygon(6, PI / 2, 0.9f, 11),
    ];

    internal static readonly Vector3 Light = Vector3.Normalize(new(-0.45f, -0.75f, 0.8f)); // from the top left
    private static readonly Vector3 Shine = Vector3.Normalize(Light + Vector3.UnitZ);

    // Bomb: sugar plates are the Voronoi cells of these points; the first is the hot core, the rest an uneven ring around it.
    private static readonly Vector2[] Plates =
        [new(0.02f, 0.04f), .. Enumerable.Range(1, 7).Select(i => Direction(i * Tau / 7 + 0.35f * Sin(i * 5)) * (0.62f + 0.1f * Sin(i * 9)))];

    private readonly Texture2D[][] _textures; // [PieceColor, then neutral][Look]
    private readonly Texture2D[][] _lights; // same indexes: the part of a bonus or chameleon that lights up, additive

    private enum Look { Plain, LineH, LineV, Bomb, Chameleon, Butterfly, Paint } // the first ones are the effects, in their order
    private static readonly string[] Candies = ["gem", "line_h", "line_v", "bomb", "chameleon", "butterfly", "paint"]; // by Look; the rest is in Blocks, or a tile
    private readonly Dictionary<string, Texture2D[]> _blocks; // the last one for a whole piece, those before it for what is left of a damaged one
    private readonly Texture2D[] _cracks; // by stage, from 1
    private readonly Match3Game _game;
    private readonly Texture2D _tile;

    public Shapes(Match3Game game)
    {
        const int size = Layout.CandyTextureSize, tile = Layout.CellSize - 2 * Layout.PiecePadding;
        _game = game;
        var gd = game.GraphicsDevice;
        _tile = Texture(gd, tile, tile, p => Vector4.One * Inside(RoundedBox(p, new Vector2(tile / 2f), Layout.TileRadius)));
        Look[] all = Enum.GetValues<Look>();
        _textures = BakeAll((form, color, look, p) => Sample(form, color, look, p));
        _lights = BakeAll((form, _, look, p) => look is Look.Plain or Look.Butterfly or Look.Paint ? Vector4.Zero : Lights(form, look, p));
        _blocks = Blocks.Looks.ToDictionary(look => look.Key, look => new[] { BakeBlock(look.Value) });
        _blocks["cake"] = [.. Enumerable.Range(1, Layout.CakeSlices).Select(slices => BakeBlock(p => Blocks.Cake(p, slices), Layout.CakeTextureSize))];
        _blocks["wafer"] = [.. new[] { false, true }.Select(whole => BakeBlock(p => Blocks.Wafer(p, whole), Layout.CakeTextureSize))];
        _cracks = [.. Enumerable.Range(1, Layout.CrackStages).Select(stage => BakeBlock(p => Blocks.Cracks(p, stage)))];

        Texture2D BakeBlock(Func<Vector2, Vector4> sample, int size = size) => Texture(gd, size, size, p => sample(p * (2 * Layout.CandyTextureReach / size)));

        Texture2D[][] BakeAll(Func<Form, Vector3, Look, Vector2, Vector4> sample)
        {
            var baked = new Color[(Layout.PieceColors.Length + 1) * all.Length][];
            Parallel.For(0, baked.Length, i =>
            {
                var (color, look) = (i / all.Length, all[i % all.Length]);
                var (form, rgb) = color < Layout.PieceColors.Length
                    ? (Forms[color], Layout.PieceColors[color].ToVector3())
                    : (Forms[Layout.NeutralShape], Layout.Neutral.ToVector3());
                baked[i] = Bake(p => sample(form, rgb, look, p));
            });
            return [.. baked.Select(data =>
            {
                var tex = new Texture2D(gd, size, size);
                tex.SetData(data);
                return tex;
            }).Chunk(all.Length)];
        }
    }

    // size = the candy without its shadow and halo; scale = its squish, and its cells if it is large; angle in radians; hp = the part left.
    public void DrawPiece(SpriteBatch sb, PieceType type, PieceColor? color, Vector2 center, float size, float alpha = 1, Vector2? scale = null, float angle = 0, float hp = 1)
    {
        if (Candies.Contains(type.Id)) Draw(sb, _textures, type, color, center, null, Color.White * alpha, (scale ?? Vector2.One) * size, angle);
        else if (_blocks.TryGetValue(type.Id, out var tex)) Draw(sb, tex[Math.Clamp((int)Ceiling(hp * tex.Length), 1, tex.Length) - 1], center, null, Color.White * alpha, (scale ?? Vector2.One) * size, angle);
        else DrawTile(sb, type, color, center, size, type.Layer == Layer.Cover ? alpha * Layout.CoverTileAlpha : alpha, scale ?? Vector2.One);
    }

    // How a piece is announced: one from another layer comes with a candy, as on the board.
    public void DrawIcon(SpriteBatch sb, PieceType type, PieceColor color, Vector2 center, float size, Vector2 scale)
    {
        var gem = GameScreen.Types["gem"];
        scale *= Fit(type);
        if (type.Layer == Layer.Cover) DrawPiece(sb, gem, color, center, size, scale: scale);
        DrawPiece(sb, type, type.HasColor ? color : null, center, size, scale: scale);
        if (type.Layer == Layer.Bottom) DrawPiece(sb, gem, color, center, size, scale: scale);
    }

    // Shrinks the shorter side of a large piece, so that the longer one fills an icon.
    public static Vector2 Fit(PieceType type) => new Vector2(type.Width, type.Height) / Math.Max(type.Width, type.Height);

    // Over a damaged piece of any type, from its first lost hp to the last, unless it has drawings of its own for that.
    public void DrawCracks(SpriteBatch sb, PieceType type, int stage, Vector2 center, float size, float alpha, Vector2 scale)
    {
        if (stage > 0 && _blocks.GetValueOrDefault(type.Id) is not { Length: > 1 }) Draw(sb, _cracks[stage - 1], center, null, Color.White * alpha, scale * size);
    }

    // 0 = whole; the last stage once less than 1 / CrackStages is left.
    public static int CrackStage(int hp, int full) => full <= 1 ? 0 : Math.Clamp(((full - hp) * Layout.CrackStages + full - 1) / full, 0, Layout.CrackStages);

    private void DrawTile(SpriteBatch sb, PieceType type, PieceColor? color, Vector2 center, float size, float alpha, Vector2 scale)
    {
        float zoom = size / _tile.Width;
        sb.Draw(_tile, center, null, Layout.ColorOf(color) * alpha, 0, _tile.Bounds.Size.ToVector2() / 2, scale * zoom, SpriteEffects.None, 0);
        _game.DrawTextCentered($"{type.Symbol}", Layout.TileFont, center, Layout.Text, zoom, alpha);
    }

    // Over a bomb its core and cracks, over a chameleon its rim and tail: they glow by heat = 0..1.
    public void DrawHeat(SpriteBatch sb, PieceType type, PieceColor? color, Vector2 center, float size, float heat, Vector2 scale) =>
        Draw(sb, _lights, type, color, center, null, Sprites.Additive(Color.White, heat), scale * size);

    // Over a Line: a band of light at t = 0..1 of its way along the stripes, made of thin slices of the light texture.
    public void DrawGlint(SpriteBatch sb, PieceType type, PieceColor? color, Vector2 center, float size, float t, Vector2 scale)
    {
        const int tex = Layout.CandyTextureSize, slice = Layout.GlintSlice, half = Layout.GlintWidth / 2;
        int middle = (int)MathHelper.Lerp(-half, tex + half, t);
        for (int x = Math.Max(0, middle - half); x < Math.Min(tex, middle + half); x += slice)
        {
            float light = Layout.GlintAlpha * (1 - Smooth(0, half, Abs(x + slice / 2f - middle)));
            var part = type.Effect == Effect.LineH ? new Rectangle(x, 0, slice, tex) : new Rectangle(0, x, tex, slice);
            Draw(sb, _lights, type, color, center, part, Sprites.Additive(Color.White, light), scale * size);
        }
    }

    private static void Draw(SpriteBatch sb, Texture2D[][] textures, PieceType type, PieceColor? color, Vector2 center, Rectangle? part, Color tint, Vector2 size, float angle = 0) =>
        Draw(sb, textures[color is { } c ? (int)c : Layout.PieceColors.Length][(int)LookOf(type)], center, part, tint, size, angle);

    private static Look LookOf(PieceType type) =>
        (Look)Array.IndexOf(Candies, type.Id) is >= Look.Chameleon and var look ? look : (Look)type.Effect < Look.Chameleon ? (Look)type.Effect : Look.Plain; // the table can give a candy an effect without a look

    private static void Draw(SpriteBatch sb, Texture2D tex, Vector2 center, Rectangle? part, Color tint, Vector2 size, float angle = 0)
    {
        var origin = new Vector2(tex.Width / 2f) - (part?.Location.ToVector2() ?? Vector2.Zero);
        sb.Draw(tex, center, part, tint, angle, origin, size * Layout.CandyTextureReach / tex.Width, SpriteEffects.None, 0);
    }

    private static Color[] Bake(Func<Vector2, Vector4> sample)
    {
        const int size = Layout.CandyTextureSize;
        var data = new Color[size * size];
        for (int i = 0; i < data.Length; i++)
        {
            var pixel = new Vector2(i % size + 0.5f, i / size + 0.5f);
            data[i] = new Color(sample((pixel / size * 2 - Vector2.One) * Layout.CandyTextureReach));
        }
        return data;
    }

    // Premultiplied colour of one point: shadow, then the halo of a bonus, then the candy.
    private static Vector4 Sample(Form form, Vector3 color, Look look, Vector2 p)
    {
        if (look == Look.Butterfly) return Blocks.Butterfly(p, color, q => Distance(form, q));
        if (look == Look.Paint) return Blocks.Paint(p, color, q => Distance(form, q));
        const float shadowInner = -0.12f, shadowOuter = 0.2f;
        float d = Distance(form, p), shadow = Distance(form, p - new Vector2(0, Layout.CandyShadowDrop));
        var result = Over(Vector4.Zero, Layout.Shadow.ToVector3(), Layout.CandyShadowAlpha * (1 - Smooth(shadowInner, shadowOuter, shadow)));
        if (look is Look.LineH or Look.LineV or Look.Bomb && d > 0)
            result = Over(result, Vector3.Lerp(color, Vector3.One, Layout.HaloWhiteness), Layout.HaloAlpha * Exp(-d * d / (Layout.HaloWidth * Layout.HaloWidth)));
        float body = Body(d);
        return body > 0 ? Over(result, Candy(form, color, look, p), body) : result;
    }

    internal static float Body(float distance) => 1 - Smooth(-0.02f, 0.02f, distance);

    // The fire of a Bomb, the rim and tail of a chameleon, or the whole Line with its stripes brightest. Alpha 0 = additive.
    private static Vector4 Lights(Form form, Look look, Vector2 p)
    {
        const float plain = 0.5f;
        float d = Distance(form, p), body = Body(d);
        if (look == Look.Chameleon) return new(Vector3.Lerp(Rainbow(p), Vector3.One, plain) * (body * Max(Rim(d), Tail(form, p))), 0);
        if (look != Look.Bomb) return new(Vector3.One * (body * MathHelper.Lerp(plain, 1, Stripes(look == Look.LineH ? p.Y : p.X))), 0);
        var (fire, hot, _) = Fire(p);
        return new(fire * (hot * body), 0);
    }

    private static Vector3 Candy(Form form, Vector3 color, Look look, Vector2 p)
    {
        const float step = 0.01f, ambient = 0.25f, lift = 0.16f, gloss = 0.12f, glossPower = 10;
        var (dx, dy) = (new Vector2(step, 0), new Vector2(0, step));
        var normal = Vector3.Normalize(new(
            (Height(form, p - dx) - Height(form, p + dx)) / (2 * step),
            (Height(form, p - dy) - Height(form, p + dy)) / (2 * step), 1));
        float lit = Clamp01(Vector3.Dot(normal, Light));

        var deep = color * color * 0.75f + color * 0.12f;
        var c = Vector3.Lerp(deep, Vector3.Lerp(color, Vector3.One, lift), ambient + (1 - ambient) * lit);
        c = Vector3.Lerp(c, Vector3.One, Sugar(p) * (0.35f + 0.65f * lit));
        if (look is Look.LineH or Look.LineV)
            c = Vector3.Lerp(c, Layout.Stripe.ToVector3() * (0.72f + 0.3f * lit), Stripes(look == Look.LineH ? p.Y : p.X));
        if (look == Look.Bomb) c = Crack(c, p);
        if (look == Look.Chameleon)
        {
            c = Vector3.Lerp(c, Rainbow(p) * (0.6f + 0.5f * lit), Rim(Distance(form, p)));
            c = Vector3.Lerp(c, Layout.Stripe.ToVector3() * (0.72f + 0.3f * lit), Tail(form, p));
        }
        return c + Vector3.One * (gloss * Pow(Clamp01(Vector3.Dot(normal, Shine)), glossPower));
    }

    // A chameleon's rim: a band of all candy colours around the outline.
    private static float Rim(float distance) => Smooth(-0.18f, -0.14f, distance);

    private static Vector3 Rainbow(Vector2 p)
    {
        const int turns = 2;
        float at = (Atan2(p.Y, p.X) / Tau + 1) * Layout.Rainbow.Length * turns;
        int i = (int)at;
        Vector3 Of(int n) => Layout.Rainbow[n % Layout.Rainbow.Length].ToVector3();
        return Vector3.Lerp(Of(i), Of(i + 1), Smooth(0.3f, 0.7f, at - i));
    }

    // Its curled tail: a spiral that gets thinner inwards.
    private static float Tail(Form form, Vector2 p)
    {
        p.Y -= form.Drop;
        const float outer = 0.36f, coil = 0.17f, coils = 1.8f, width = 0.052f, soft = 0.025f;
        float near = float.MaxValue, turn = (Atan2(p.Y, p.X) / Tau + 1) % 1, r = p.Length();
        for (float t = turn; t <= coils; t++)
            if (outer - coil * t > 0) near = Min(near, Abs(r - (outer - coil * t)) - width * (1 - 0.35f * t / coils));
        return 1 - Smooth(-soft, soft, near);
    }

    // Sugar grains: one jittered dot per grid square, some squares empty; returns how white the point is.
    internal static float Sugar(Vector2 p)
    {
        const float density = 19, offset = 40, empty = 0.45f, jitter = 0.5f, inner = 0.2f, outer = 0.42f;
        var g = p * density + new Vector2(offset); // the hash shows a pattern around (0, 0)
        int x = (int)Floor(g.X), y = (int)Floor(g.Y);
        float grain = Hash(x, y);
        if (grain <= empty) return 0;
        var dot = new Vector2(x + 0.5f, y + 0.5f) + new Vector2(0.5f - Hash(y, x), 0.5f - Hash(x + 9, y)) * jitter;
        return (grain - 0.25f) * (1 - Smooth(inner, outer, Vector2.Distance(g, dot)));
    }

    // Spec 18: three stripes along the firing direction; across = distance from the candy's middle line.
    private static float Stripes(float across)
    {
        const float middleHalf = 0.1f, sideAt = 0.52f, sideHalf = 0.08f, soft = 0.02f, strength = 0.95f;
        across = Abs(across);
        return strength * (1 - Smooth(-soft, soft, Min(across - middleHalf, Abs(across - sideAt) - sideHalf)));
    }

    // Breaks the sugar into plates with a glowing core and hot cracks between them.
    private static Vector3 Crack(Vector3 sugar, Vector2 p)
    {
        const float bevel = 0.22f, bevelShade = 0.35f, glow = 0.55f, glowRadius = 0.5f;
        var (fire, hot, gap) = Fire(p);
        var c = Vector3.Lerp(sugar * (1 - bevelShade * (1 - Smooth(CrackOuter, bevel, gap))), fire, hot);
        float spill = Exp(-Vector2.DistanceSquared(p, Plates[0]) / (glowRadius * glowRadius)); // core light on the plates around it
        return c + Layout.Ember.ToVector3() * (glow * Max(hot, spill));
    }

    private const float CrackOuter = 0.1f;

    // Colour and strength of the fire at a point, and how far it is from a crack.
    private static (Vector3 Fire, float Hot, float Gap) Fire(Vector2 p)
    {
        const float crackInner = 0.035f, coreInner = 0.12f, coreOuter = 0.42f;
        float near = float.MaxValue, second = float.MaxValue;
        foreach (var plate in Plates)
        {
            float l = Vector2.Distance(p, plate);
            if (l < near) (near, second) = (l, near);
            else second = Min(second, l);
        }
        float gap = second - near; // 0 on a crack
        float core = near == Vector2.Distance(p, Plates[0]) ? 1 - Smooth(coreInner, coreOuter, near) : 0;
        float crack = (1 - Smooth(crackInner, CrackOuter, gap)) * (1.1f - 0.45f * p.Length()); // cooler towards the rim
        float hot = Clamp01(crack + core);
        return (Vector3.Lerp(Layout.Ember.ToVector3(), Layout.Core.ToVector3(), Clamp01(hot * 1.1f - 0.1f + core * 0.4f)), hot, gap);
    }

    // Negative inside, 0 on the outline.
    private static float Distance(Form f, Vector2 p)
    {
        if (f.Normals.Length == 0) return p.Length() - f.Radius;
        p = new Vector2(p.X * f.Narrow, p.Y - f.Drop);
        float sum = 0;
        foreach (var n in f.Normals) sum += Exp(f.Sharpness * (Vector2.Dot(p, n) - f.Radius));
        return Log(sum) / f.Sharpness;
    }

    // Domed surface: rises from the outline, flat once `rim` inside it.
    private static float Height(Form f, Vector2 p)
    {
        const float rim = 0.5f, height = 0.5f;
        float t = 1 - Clamp01(-Distance(f, p) / rim);
        return height * Sqrt(1 - t * t);
    }

    // Bakes a texture from a premultiplied colour per pixel; the sample point is in pixels from the texture's centre.
    internal static Texture2D Texture(GraphicsDevice gd, int width, int height, Func<Vector2, Vector4> sample)
    {
        var data = new Color[width * height];
        Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++) data[y * width + x] = new Color(sample(new(x + 0.5f - width / 2f, y + 0.5f - height / 2f)));
        });
        var tex = new Texture2D(gd, width, height);
        tex.SetData(data);
        return tex;
    }

    // Signed distance in pixels to a rounded box centred on (0, 0).
    internal static float RoundedBox(Vector2 p, Vector2 half, float radius)
    {
        var q = new Vector2(Abs(p.X), Abs(p.Y)) - half + new Vector2(radius);
        return Vector2.Max(q, Vector2.Zero).Length() + Min(Max(q.X, q.Y), 0) - radius;
    }

    // Opacity of a shape from its distance in pixels: one smooth pixel at the edge.
    internal static float Inside(float distance) => 1 - Smooth(-0.6f, 0.6f, distance);
    internal static float SoftShadow(float distance) => Layout.ShadowAlpha * (1 - Smooth(-8, 12, distance));

    internal static Vector4 Over(Vector4 under, Vector3 color, float alpha) => under * (1 - alpha) + new Vector4(color * alpha, alpha);
    private static Vector2 Direction(float angle) => new(Cos(angle), Sin(angle));
    private static float Clamp01(float x) => Math.Clamp(x, 0, 1);

    internal static float Smooth(float from, float to, float x)
    {
        float t = Clamp01((x - from) / (to - from));
        return t * t * (3 - 2 * t);
    }

    // Repeatable pseudo-random 0..1 per grid square.
    internal static float Hash(int x, int y)
    {
        uint n = (uint)(x * 374761393 + y * 668265263);
        n = (n ^ (n >> 13)) * 1274126177;
        return ((n ^ (n >> 16)) & 0xffff) / 65535f;
    }
}
