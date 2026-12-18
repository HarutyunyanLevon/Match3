using System.Numerics;
using Match3.Core;

namespace Match3.Tests;

public class SimulationTests
{
    static Simulation Sim(Board b) => new(b, new Random(1));

    static void Run(Simulation s, float seconds)
    {
        for (float t = 0; t < seconds; t += 0.01f) s.Tick(0.01f);
    }

    [Fact]
    public void MatchingSwapEndsSwappedAndIdle()
    {
        var b = TestBoards.Parse("RRG", "BBR");
        Piece g = b[0, 2]!, r = b[1, 2]!;
        var s = Sim(b);
        Assert.True(s.TrySwap(new(0, 2), new(1, 2)));
        Run(s, 0.5f);
        Assert.Same(r, b[0, 2]);
        Assert.Same(g, b[1, 2]);
        Assert.Equal(PieceState.Idle, r.State);
        Assert.Equal(PieceState.Idle, g.State);
    }

    [Fact]
    public void NotAdjacentReturnsFalseAndChangesNothing()
    {
        var b = TestBoards.Parse("RGB");
        Piece r = b[0, 0]!, bl = b[0, 2]!;
        Assert.False(Sim(b).TrySwap(new(0, 0), new(0, 2)));
        Assert.Same(r, b[0, 0]);
        Assert.Same(bl, b[0, 2]);
        Assert.Equal(PieceState.Idle, r.State);
    }

    [Fact]
    public void NonMatchingSwapReturns()
    {
        var b = TestBoards.Parse("RGB");
        Piece r = b[0, 0]!, g = b[0, 1]!;
        var s = Sim(b);
        Assert.True(s.TrySwap(new(0, 0), new(0, 1)));
        Run(s, 0.2f);
        Assert.Same(r, b[0, 0]); // grid already swapped back, sliding home
        Assert.Equal(PieceState.Swapping, r.State);
        Assert.NotEqual(Vector2.Zero, r.Offset);
        Run(s, 0.3f);
        Assert.Same(r, b[0, 0]);
        Assert.Same(g, b[0, 1]);
        Assert.Equal(PieceState.Idle, r.State);
        Assert.Equal(PieceState.Idle, g.State);
        Assert.Equal(Vector2.Zero, r.Offset);
    }

    [Fact]
    public void OffsetsAnimateToZero()
    {
        var b = TestBoards.Parse("RRG", "BBR");
        Piece r = b[1, 2]!;
        var s = Sim(b);
        s.TrySwap(new(0, 2), new(1, 2));
        Assert.Equal(new Vector2(0, 1), r.Offset); // starts drawn at its old cell (one row below)
        s.Tick(Timings.Swap / 2);
        Assert.NotEqual(Vector2.Zero, r.Offset);
        Assert.True(r.Offset.Y is > 0 and < 1);
        Run(s, 0.5f);
        Assert.Equal(Vector2.Zero, r.Offset);
        Assert.Equal(Vector2.Zero, b[1, 2]!.Offset);
    }

    [Fact]
    public void CannotSwapPieceAlreadySwapping()
    {
        var b = TestBoards.Parse("RGB");
        var s = Sim(b);
        Assert.True(s.TrySwap(new(0, 0), new(0, 1)));
        Assert.False(s.TrySwap(new(0, 1), new(0, 2)));
    }

    [Fact]
    public void RejectsOutOfBoundsAndEmpty()
    {
        var s = Sim(TestBoards.Parse("R."));
        Assert.False(s.TrySwap(new(0, 0), new(0, -1)));
        Assert.False(s.TrySwap(new(0, 0), new(0, 1)));
    }
}
