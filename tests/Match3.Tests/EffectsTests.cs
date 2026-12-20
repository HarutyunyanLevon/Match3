using Match3.Game;
using Microsoft.Xna.Framework;

namespace Match3.Tests;

public class EffectsTests
{
    [Fact]
    public void ParticlesStayUnderTheCapAndAllEnd()
    {
        var particles = new Particles();
        for (int i = 0; i < 100; i++) particles.Burst(Vector2.Zero, Layout.BurstCount, Layout.BurstSpeed, Color.White);
        Assert.Equal(Layout.MaxParticles, particles.Count);
        for (float t = 0; t <= Layout.GrainMaxLife; t += 0.01f) particles.Step(0.01f);
        Assert.Equal(0, particles.Count);
    }

    [Fact]
    public void ShakeStaysWithinItsLimitAndEnds()
    {
        var sizes = Enumerable.Range(0, 200).Select(i => BoardView.Shake(Layout.ShakeTime * i / 200).Length()).ToList();
        Assert.InRange(sizes.Max(), Layout.ShakeSize / 2, Layout.ShakeSize);
        Assert.Equal(Vector2.Zero, BoardView.Shake(Layout.ShakeTime));
    }
}
