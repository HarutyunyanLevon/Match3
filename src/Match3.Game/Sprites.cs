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
    private readonly Texture2D _beam = Texture(gd, Layout.TrailLength + 2 * Layout.BeamReach, 2 * Layout.BeamReach, Beam);
    private readonly Texture2D _blast = Texture(gd, Layout.BlastTextureSize, Layout.BlastTextureSize, p => Blast(p.Length() / (Layout.BlastTextureSize / 2f)));

    public void DrawButton(SpriteBatch sb, Rectangle r, bool hover) => DrawBoxed(sb, _button, r, hover ? Color.White : Layout.ButtonIdle);
    public void DrawDialog(SpriteBatch sb) => DrawBoxed(sb, _dialog, Layout.Dialog, Color.White);
    public void DrawSelection(SpriteBatch sb, Rectangle cell) => DrawBoxed(sb, _selection, cell, Color.White);

    // Spec 21: a bright head with a tapered trail behind it.
    public void DrawBeam(SpriteBatch sb, Vector2 head, Vector2 dir) =>
        sb.Draw(_beam, head, null, Color.White, Atan2(dir.Y, dir.X), new Vector2(_beam.Width - Layout.BeamReach, Layout.BeamReach), 1, SpriteEffects.None, 0);

    // Spec 27: t = 0..1 over the flash; its ring grows from one cell to `span`, the width of the blast, in pixels.
    public void DrawBlast(SpriteBatch sb, Vector2 center, float span, float t)
    {
        float ring = MathHelper.Lerp(Layout.CellSize, span, Sqrt(t));
        sb.Draw(_blast, center, null, Color.White * (1 - t * t), 0, new Vector2(_blast.Width / 2f), ring / Layout.BlastRing / _blast.Width, SpriteEffects.None, 0);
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

    // Spec 9: bright outline on the cell's edge, a glow around it and a lighter cell.
    private static Vector4 Selection(Vector2 p, Vector2 half)
    {
        const float fill = 0.22f, width = 4, glowWidth = 7, glowAlpha = 0.9f;
        float d = RoundedBox(p, half - new Vector2(Layout.CellGap), Layout.CellRadius);
        var c = Over(Vector4.Zero, Layout.SelectionGlow.ToVector3(), glowAlpha * Exp(-d * d / (glowWidth * glowWidth)));
        c = Over(c, Vector3.One, fill * Inside(d));
        return Over(c, Vector3.One, Inside(Abs(d) - width / 2));
    }

    // Flies to the right; the head is BeamReach from the right edge.
    private static Vector4 Beam(Vector2 p)
    {
        const float tail = 4, head = 16, fade = 0.8f, solid = 1.4f;
        float x = p.X - Layout.TrailLength / 2f; // 0 at the head
        float along = Math.Clamp(1 + x / Layout.TrailLength, 0, 1), width = MathHelper.Lerp(tail, head, along);
        float v = Exp(-(p.Y * p.Y + Max(x, 0) * Max(x, 0)) / (width * width)) * Pow(along, fade);
        var glow = Vector3.Lerp(Layout.BeamEdge.ToVector3(), Layout.BeamGlow.ToVector3(), Smooth(0, 0.5f, v));
        return Over(Vector4.Zero, Vector3.Lerp(glow, Vector3.One, Smooth(0.4f, 0.8f, v)), Min(1, v * solid));
    }

    // r = 0 in the middle, 1 at the texture's edge.
    private static Vector4 Blast(float r)
    {
        const float ringWidth = 0.09f, coreWidth = 0.35f, fill = 0.3f, white = 0.8f;
        float ring = Exp(-Pow((r - Layout.BlastRing) / ringWidth, 2)), core = Exp(-r * r / (coreWidth * coreWidth));
        float strength = Max(Max(ring, core), fill * (1 - Smooth(Layout.BlastRing - ringWidth, Layout.BlastRing, r)));
        return Over(Vector4.Zero, Vector3.Lerp(Layout.Ember.ToVector3(), Layout.Core.ToVector3(), Smooth(fill, white, strength)), strength);
    }
}
