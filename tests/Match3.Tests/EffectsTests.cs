using Match3.Core;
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

    [Fact]
    public void FloatingPointsAddUpToTheScore()
    {
        var cfg = new GameConfig();
        for (int seed = 0; seed < 10; seed++)
        {
            var s = new GameSession(cfg, new Random(seed), TestBoards.Types, TestBoards.Plain);
            var points = new FloatingPoints(cfg);
            for (int i = 0; i < 3000; i++)
            {
                // Swaps during cascades, with bonuses dropped in: matches, flights and blasts overlap.
                if (i % 40 == 0 && Matcher.FindMove(s.Sim.Board) is { } m) s.TrySwap(m.Item1, m.Item2);
                if (i % 150 == 0) s.Sim.Place(new(i / 150 % 8, i % 7), new[] { TestBoards.Bomb, TestBoards.LineH, TestBoards.LineV }[i / 150 % 3], PieceColor.Red);
                if (i == 2500) s.DestroyAll();
                int score = s.Score;
                s.Tick(1f / cfg.StepsPerSecond);
                points.Step(1f / cfg.StepsPerSecond);
                int shown = points.Labels.Sum(l => l.Points);
                if (points.Labels.Count > Layout.MaxPoints - 8) continue; // the oldest may leave early
                points.Read(s.Sim.Events);
                Assert.Equal(s.Score - score, points.Labels.Sum(l => l.Points) - shown);
            }
            Assert.True(s.Score > 640);
        }
    }

    [Fact]
    public void ADestroyerFlightIsOneNumberAndLabelsStayUnderTheCap()
    {
        var points = new FloatingPoints(new GameConfig());
        for (int col = 0; col < 8; col++)
        {
            points.Read([new Killed(new(3, col), TestBoards.Gem, PieceColor.Red, 2)]);
            points.Step(0.05f);
        }
        Assert.Equal(160, Assert.Single(points.Labels).Points);
        for (int i = 0; i < 50; i++) points.Read([new Exploded(new(3, 3)), new Killed(new(3, 3), TestBoards.Gem, PieceColor.Red, 1)]);
        Assert.Equal(Layout.MaxPoints, points.Labels.Count);
    }

    [Fact]
    public void CountUpOnlyRisesAndReachesANewTargetInTime()
    {
        var count = new CountUp();
        int last = 0;
        for (float t = 0; t < 0.1f; t += 0.01f) Rise(50);
        Assert.InRange(last, 1, 49);
        for (float t = 0; t < Layout.CountTime + 0.01f; t += 0.01f) Rise(1230); // changed on the way
        Assert.Equal(1230, last);

        void Rise(int target)
        {
            count.Step(target, 0.01f);
            Assert.InRange(count.Value, last, target);
            last = count.Value;
        }
    }
}
