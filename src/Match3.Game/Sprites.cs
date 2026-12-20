using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Match3.Game.Shapes;
using static System.MathF;

namespace Match3.Game;

// Everything drawn over the backdrop that is not a candy, baked once at startup.
// Button, dialog and selection textures are SoftMargin larger than the shape on each side, for its shadow or glow.
public class Sprites(GraphicsDevice gd)
{
    private readonly Texture2D _button = Boxed(gd, Layout.CenterButton.Size, Button);
    private readonly Texture2D _dialog = Boxed(gd, Layout.Dialog.Size, (p, half) => Backdrop.Panel(Vector4.Zero, p, half));
    private readonly Texture2D _selection = Boxed(gd, new(Layout.CellSize), Selection);
    private readonly Texture2D _groove = Boxed(gd, Layout.TimeBar.Size, Groove);
    private readonly Texture2D _time = Boxed(gd, Layout.TimeFill.Size, (p, half) => Fill(p, half, Layout.TimeTop, Layout.TimeBottom));
    private readonly Texture2D _hurry = Boxed(gd, Layout.TimeFill.Size, (p, half) => Fill(p, half, Layout.HurryTop, Layout.HurryBottom));
    private readonly Texture2D _streak = Texture(gd, Layout.StreakLength, Layout.GlowTextureSize, Streak);
    // Glow, ring and grain are square; glow and ring are additive (alpha 0).
    public Texture2D Glow { get; } = Texture(gd, Layout.GlowTextureSize, Layout.GlowTextureSize, p => Light(Vector3.One, Falloff(p.Length() / (Layout.GlowTextureSize / 2f))));
    public Texture2D Ring { get; } = Texture(gd, Layout.RingTextureSize, Layout.RingTextureSize, p => ShockRing(p.Length() / (Layout.RingTextureSize / 2f)));
    public Texture2D Grain { get; } = Texture(gd, Layout.GrainTextureSize, Layout.GrainTextureSize, p => SugarGrain(p / (Layout.GrainTextureSize / 2f)));

    // light = 0..1 of the way from idle to hovered.
    public void DrawButton(SpriteBatch sb, Vector2 center, Vector2 scale, float light) =>
        sb.Draw(_button, center, null, Color.Lerp(Layout.ButtonIdle, Color.White, light), 0, _button.Bounds.Size.ToVector2() / 2, scale, SpriteEffects.None, 0);
    public void DrawDialog(SpriteBatch sb) => DrawBoxed(sb, _dialog, Layout.Dialog, Color.White);
    public void DrawSelection(SpriteBatch sb, Rectangle cell) => DrawBoxed(sb, _selection, cell, Color.White);

    // Spec 13: part = 0..1 of the time is left, flash = 0..1 brighter.
    public void DrawTimeBar(SpriteBatch sb, float part, bool hurry, float flash)
    {
        DrawBoxed(sb, _groove, Layout.TimeBar, Color.White);
        var (tex, r) = (hurry ? _hurry : _time, Layout.TimeFill);
        DrawFill(sb, tex, r, r.Width * part, Color.White);
        if (flash > 0) DrawFill(sb, tex, r, r.Width * part, Additive(Color.White, flash * Layout.HurryFlash));
    }

    // Cuts the bar into two round ends and a stretched middle; too short for both ends, it is a shrinking ball.
    private static void DrawFill(SpriteBatch sb, Texture2D tex, Rectangle r, float width, Color tint)
    {
        int end = Layout.SoftMargin + r.Height / 2;
        float scale = Math.Min(1, width / r.Height), middle = Math.Max(0, width - r.Height);
        var at = new Vector2(r.X + scale * r.Height / 2, r.Center.Y); // the centre of the left end
        var origin = new Vector2(0, tex.Height / 2f);
        sb.Draw(tex, at, new Rectangle(0, 0, end, tex.Height), tint, 0, origin with { X = end }, scale, SpriteEffects.None, 0);
        sb.Draw(tex, at, new Rectangle(tex.Width / 2, 0, 1, tex.Height), tint, 0, origin, new Vector2(middle, scale), SpriteEffects.None, 0);
        sb.Draw(tex, at + new Vector2(middle, 0), new Rectangle(tex.Width - end, 0, end, tex.Height), tint, 0, origin, scale, SpriteEffects.None, 0);
    }

    // Textures are premultiplied, so alpha 0 adds light inside the normal blend state.
    public static Color Additive(Color color, float strength) => (color * strength) with { A = 0 };

    // size = width in pixels on screen.
    public static void DrawCentered(SpriteBatch sb, Texture2D tex, Vector2 center, float size, Color color, float angle = 0) =>
        sb.Draw(tex, center, null, color, angle, new Vector2(tex.Width / 2f), size / tex.Width, SpriteEffects.None, 0);

    // Spec 21: a white-hot head with a glowing trail back to the tail.
    public void DrawBeam(SpriteBatch sb, Vector2 tail, Vector2 head, Color color)
    {
        var way = head - tail;
        foreach (var (tint, trail, round) in new[] { (Additive(color, 1), Layout.BeamWidth, Layout.BeamHead), (Additive(Color.White, 1), Layout.BeamCoreWidth, Layout.BeamCoreHead) })
        {
            sb.Draw(_streak, head, null, tint, Atan2(way.Y, way.X), new Vector2(_streak.Width, _streak.Height / 2f), new Vector2(way.Length() / _streak.Width, trail / _streak.Height), SpriteEffects.None, 0);
            DrawCentered(sb, Glow, head, round, tint);
        }
    }

    private static Texture2D Boxed(GraphicsDevice gd, Point size, Func<Vector2, Vector2, Vector4> sample) =>
        Texture(gd, size.X + 2 * Layout.SoftMargin, size.Y + 2 * Layout.SoftMargin, p => sample(p, size.ToVector2() / 2));

    private static void DrawBoxed(SpriteBatch sb, Texture2D tex, Rectangle r, Color tint)
    {
        r.Inflate(Layout.SoftMargin, Layout.SoftMargin);
        sb.Draw(tex, r, tint);
    }

    // Candy pill: shadow, dark bottom lip, then the face with a light top and a gloss streak.
    private static Vector4 Button(Vector2 p, Vector2 half)
    {
        const float glossY = 0.72f, glossWidth = 0.72f, glossHeight = 0.1f, glossAlpha = 0.3f;
        var c = Over(Vector4.Zero, Layout.Shadow.ToVector3(), SoftShadow(RoundedBox(p - new Vector2(0, Layout.ShadowDrop), half, half.Y)));
        c = Over(c, Layout.ButtonLip.ToVector3(), Inside(RoundedBox(p, half, half.Y)));
        var face = half - new Vector2(0, Layout.ButtonLipHeight);
        p.Y += Layout.ButtonLipHeight;
        c = Over(c, Vector3.Lerp(Layout.ButtonTop.ToVector3(), Layout.ButtonBottom.ToVector3(), Smooth(-face.Y, face.Y, p.Y)), Inside(RoundedBox(p, face, face.Y)));
        var gloss = new Vector2(half.X * glossWidth, half.Y * glossHeight);
        return Over(c, Vector3.One, glossAlpha * Inside(RoundedBox(p + new Vector2(0, face.Y * glossY), gloss, gloss.Y)));
    }

    // The timer bar's dark bed, with the panel's rim.
    private static Vector4 Groove(Vector2 p, Vector2 half)
    {
        const float rim = 2, rimAlpha = 0.6f;
        float d = RoundedBox(p, half, half.Y);
        var c = Over(Vector4.Zero, Layout.Shadow.ToVector3(), SoftShadow(RoundedBox(p - new Vector2(0, Layout.ShadowDrop), half, half.Y)));
        c = Over(c, Layout.Shadow.ToVector3(), Inside(d));
        return Over(c, Layout.PanelRim.ToVector3(), rimAlpha * Inside(Abs(d) - rim / 2));
    }

    // The timer bar's candy: a glow, a light top and a gloss streak, the same along its whole length.
    private static Vector4 Fill(Vector2 p, Vector2 half, Color top, Color bottom)
    {
        const float glowWidth = 7, glowAlpha = 0.5f, glossY = 0.45f, glossHeight = 0.16f, glossAlpha = 0.6f;
        float d = RoundedBox(p, half, half.Y);
        var c = Light(bottom.ToVector3(), glowAlpha * Exp(-d * d / (glowWidth * glowWidth)));
        c = Over(c, Vector3.Lerp(top.ToVector3(), bottom.ToVector3(), Smooth(-half.Y, half.Y, p.Y)), Inside(d));
        var gloss = new Vector2(half.X - half.Y, half.Y * glossHeight);
        return Over(c, Vector3.One, glossAlpha * Inside(RoundedBox(p + new Vector2(0, half.Y * glossY), gloss, gloss.Y)));
    }

    // Spec 9: bright outline on the cell's edge, a glow around it and a lighter cell.
    private static Vector4 Selection(Vector2 p, Vector2 half)
    {
        const float fill = 0.22f, width = 4, glowWidth = 7, glowAlpha = 0.9f;
        float d = RoundedBox(p, half - new Vector2(Layout.CellGap), Layout.CellRadius);
        var c = Over(Vector4.Zero, Layout.SelectionGlow.ToVector3(), glowAlpha * Exp(-d * d / (glowWidth * glowWidth)));
        c = Over(c, Vector3.One, fill * Inside(d));
        return Over(c, Vector3.One, Inside(Abs(d) - width / 2));
    }

    private static Vector4 Light(Vector3 color, float strength) => new(color * strength, 0);

    // 1 in the middle, 0 at r = 1.
    private static float Falloff(float r) => r < 1 ? Pow(1 - r * r, 3) : 0;

    // Flies to the right: thin and dark at the left end, widest near the right end, where it fades into the head.
    private static Vector4 Streak(Vector2 p)
    {
        const float tail = 0.3f, end = 0.75f;
        float along = p.X / Layout.StreakLength + 0.5f;
        return Light(Vector3.One, along * (1 - Smooth(end, 1, along)) * Falloff(Abs(p.Y) / (Layout.GlowTextureSize / 2f * MathHelper.Lerp(tail, 1, along))));
    }

    // r = 0 in the middle, 1 at the texture's edge.
    private static Vector4 ShockRing(float r)
    {
        const float line = 0.04f, glow = 0.13f, glowAlpha = 0.9f;
        float d = (r - Layout.RingRadius) * (r - Layout.RingRadius), edge = 1 - Smooth(0.9f, 1, r);
        return Light(Layout.Core.ToVector3(), Exp(-d / (line * line))) + Light(Layout.Ember.ToVector3(), edge * glowAlpha * Exp(-d / (glow * glow)));
    }

    // A small crystal, lit from the top, in a soft glow; p = -1..1.
    private static Vector4 SugarGrain(Vector2 p)
    {
        const float half = 0.45f, radius = 0.2f, glow = 0.5f, dark = 0.82f, soft = 0.08f;
        float body = 1 - Smooth(-soft, soft, RoundedBox(p, new Vector2(half), radius));
        return Over(Light(Vector3.One, glow * Falloff(p.Length())), Vector3.One * MathHelper.Lerp(1, dark, Smooth(-half, half, p.X + p.Y)), body);
    }
}
