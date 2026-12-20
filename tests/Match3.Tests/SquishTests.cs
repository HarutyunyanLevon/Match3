using Match3.Core;
using Match3.Game;

namespace Match3.Tests;

public class SquishTests
{
    [Fact]
    public void WobbleStartsAndEndsAtRestWithinLimits()
    {
        Assert.Equal(0, Squish.Wobble(0, 1));
        Assert.Equal(0, Squish.Wobble(Layout.WobbleTime * 0.9999f, 1), 4);
        Assert.Equal(0, Squish.Wobble(Layout.WobbleTime * 2, 1));
        var curve = Enumerable.Range(0, 101).Select(i => Squish.Wobble(Layout.WobbleTime * i / 100, 1)).ToList();
        Assert.Equal(-Layout.LandSquash, curve.Min(), 3);
        Assert.InRange(curve.Max(), 0.01f, Layout.LandSquash / 2);
    }

    [Fact]
    public void WobbleScalesWithImpact()
    {
        float at = Layout.WobbleTime / 4;
        Assert.Equal(0, Squish.Wobble(at, 0));
        Assert.Equal(Squish.Wobble(at, 1) / 2, Squish.Wobble(at, 0.5f), 5);
    }

    [Fact]
    public void SwapStretchIsZeroAtBothEnds()
    {
        Assert.Equal(0, Squish.SwapStretch(0));
        Assert.Equal(0, Squish.SwapStretch(1));
        Assert.Equal(Layout.SwapStretch, Squish.SwapStretch(0.5f), 5);
    }

    [Fact]
    public void StretchKeepsArea()
    {
        foreach (float s in new[] { -Layout.LandSquash, 0, Layout.FallStretch })
            Assert.Equal(1, Squish.Stretched(s).X * Squish.Stretched(s).Y, 4);
    }

    [Fact]
    public void FallingPieceStretchesThenSquashesThenRests()
    {
        var cfg = new GameConfig();
        var board = TestBoards.Full();
        var piece = board[0, 0]!;
        (piece.State, piece.Offset) = (PieceState.Falling, new(0, -2));
        var sim = new Simulation(board, new Random(1), cfg, TestBoards.Types, TestBoards.Plain.Spawn);
        var squish = new Squish(cfg.FallMaxSpeed);
        var heights = new List<float>();
        for (int i = 0; i < 120; i++)
        {
            sim.Tick(1 / 120f);
            squish.Step(sim, 1 / 120f);
            var (scale, drop) = squish.Of(piece);
            Assert.Equal(0.5f, drop + scale.Y / 2, 4); // the bottom edge stays in place
            heights.Add(scale.Y);
        }
        Assert.InRange(heights.Max(), 1.05f, 1 + Layout.FallStretch + 0.0001f);
        Assert.InRange(heights.Min(), 1 - Layout.LandSquash - 0.0001f, 0.9f);
        Assert.True(heights.IndexOf(heights.Max()) < heights.IndexOf(heights.Min()));
        Assert.Equal(1, heights[^1]);
    }

    [Fact]
    public void DyingPieceKeepsItsShape()
    {
        var cfg = new GameConfig();
        var board = TestBoards.Full();
        var piece = board[0, 0]!;
        (piece.State, piece.Offset) = (PieceState.Falling, new(0, -2));
        var sim = new Simulation(board, new Random(1), cfg, TestBoards.Types, TestBoards.Plain.Spawn);
        var squish = new Squish(cfg.FallMaxSpeed);
        for (int i = 0; i < 10; i++) { sim.Tick(1 / 120f); squish.Step(sim, 1 / 120f); }
        var before = squish.Of(piece);
        Assert.True(before.Scale.Y > 1);
        (piece.State, piece.Velocity) = (PieceState.Dying, 0);
        squish.Step(sim, 1 / 120f);
        Assert.Equal(before, squish.Of(piece));
    }

    [Fact]
    public void DialogPopsInFromNothingToItsFullSize()
    {
        Assert.Equal(0, GameScreen.PopIn(0), 5);
        Assert.Equal(1, GameScreen.PopIn(1));
        Assert.Equal(1, GameScreen.PopIn(5));
        Assert.InRange(Enumerable.Range(0, 101).Max(i => GameScreen.PopIn(i / 100f)), 1.01f, 1.1f);
    }
}
