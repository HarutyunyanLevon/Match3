using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Match3.Game;

// Sugar grains and sparks: they fly out, fall and shrink. At most Layout.MaxParticles; more are not added.
public class Particles
{
    private record struct Grain(Vector2 At, Vector2 Velocity, float Age, float Life, float Size, float Spin, Color Color);
    private readonly List<Grain> _grains = [];
    private readonly Random _rng = new(Layout.EffectSeed); // never the simulation's
    public int Count => _grains.Count;

    // Each grain gets a random one of the colours; alpha 0 makes it a spark of light.
    public void Burst(Vector2 at, int count, float speed, params ReadOnlySpan<Color> colors)
    {
        const float slowest = 0.25f, startTime = 0.05f;
        for (; count > 0 && Count < Layout.MaxParticles; count--)
        {
            var (sin, cos) = MathF.SinCos(Between(0, MathF.Tau));
            var velocity = new Vector2(cos, sin) * speed * Between(slowest, 1);
            _grains.Add(new(at + velocity * startTime, velocity, 0, Between(Layout.GrainMinLife, Layout.GrainMaxLife),
                Between(Layout.GrainMinSize, Layout.GrainMaxSize), Between(-Layout.GrainMaxSpin, Layout.GrainMaxSpin), colors[_rng.Next(colors.Length)]));
        }
    }

    public void Step(float dt)
    {
        for (int i = _grains.Count - 1; i >= 0; i--)
        {
            var g = _grains[i];
            g.Age += dt;
            g.Velocity += new Vector2(0, Layout.GrainGravity * dt);
            g.At += g.Velocity * dt;
            if (g.Age < g.Life) { _grains[i] = g; continue; }
            _grains[i] = _grains[^1];
            _grains.RemoveAt(_grains.Count - 1);
        }
    }

    public void Draw(SpriteBatch sb, Texture2D tex)
    {
        foreach (var g in _grains)
        {
            float t = g.Age / g.Life;
            Sprites.DrawCentered(sb, tex, g.At, g.Size * (1 - t * t), g.Color, g.Spin * g.Age);
        }
    }

    private float Between(float min, float max) => MathHelper.Lerp(min, max, _rng.NextSingle());
}
