using System.Numerics;
using Match3.Core;

namespace Match3.Tests;

// Large pieces that fall (docs/plans/mechanics.md). Every tick also keeps the rules of BlockedFallTests.Step.
public class LargeFallTests
{
    const float Dt = 0.01f;
    const float Rest = 5; // seconds any of these boards may take to come to rest
    static readonly PieceType Wafer = TestBoards.Wafer;

    static PieceType Type(int width, int height) => Wafer with { Id = "big", Width = width, Height = height };
    static Board Stones(params string[] rows) => BlockedFallTests.Stones(rows);
    static Piece Put(Board b, PieceType type, int r, int c) => BlockedFallTests.Put(b, type, r, c);
    static Cell At(Board b, Piece p) => b.Pieces(p.Type.Layer).First(x => x.Piece == p).At;

    static List<SimEvent> Settle(Simulation s)
    {
        var events = new List<SimEvent>();
        for (float t = 0; t < Rest; t += Dt)
        {
            events.AddRange(Step(s));
            if (s.AllIdle()) return events;
        }
        Assert.Fail("never at rest");
        return events;
    }

    static List<SimEvent> Step(Simulation s)
    {
        BlockedFallTests.Step(s, Dt);
        return [.. s.Events];
    }

    static bool Grows(Board b) => TestBoards.Pieces(b).Any(p => p?.State == PieceState.Growing);

    [Theory]
    [InlineData(2, 1), InlineData(1, 2), InlineData(2, 2), InlineData(3, 1)]
    public void ItFallsAsOneWithWhatIsOnIt(int width, int height)
    {
        var b = Stones();
        var big = Put(b, Type(width, height), 2, 3);
        Piece[] above = [.. Enumerable.Range(3, width).Select(c => b[1, c]!)];
        foreach (int r in new[] { 5, 6, 7 })
            for (int c = 3; c < 3 + width; c++) b[r, c] = null;
        var s = TestBoards.Sim(b);
        Step(s);
        Assert.Equal(new(5, 3), At(b, big)); // the grid first
        Assert.InRange(big.Offset.Y, -3, -2.9f);
        var events = Settle(s);
        Assert.Equal(new(5, 3), At(b, big));
        Assert.Equal((PieceState.Idle, Vector2.Zero, 0f), (big.State, big.Offset, big.Velocity));
        Assert.Single(events.OfType<Landed>(), e => e.Cell == new Cell(5, 3));
        Assert.All(above, p => Assert.Equal(4, At(b, p).Row));
        Assert.False(Grows(b));
    }

    // One column may be deeper than the others: it lands on the highest, and what is left under it fills from the side.
    [Theory]
    [InlineData(2, 1, 0), InlineData(2, 1, 1), InlineData(2, 2, 0), InlineData(3, 1, 0), InlineData(3, 1, 1), InlineData(3, 2, 2)]
    public void ItRestsOnTheHighestThingUnderIt(int width, int height, int step)
    {
        var b = Stones();
        var big = Put(b, Type(width, height), 1, 3);
        for (int r = 1 + height; r < 8; r++)
            for (int c = 3; c < 3 + width; c++)
                if (c != 3 + step || r < 6) b[r, c] = null;
        var s = TestBoards.Sim(b);
        Step(s);
        Assert.Equal(new(6 - height, 3), At(b, big));
        while (big.State == PieceState.Falling)
        {
            Assert.True(width == 3 && step == 1 || b.Cells.Count(c => b[c] == null) == (width - 1) * 2); // the gap waits until it lies still
            Step(s);
        }
        Settle(s);
        Assert.Equal(new(6 - height, 3), At(b, big));
    }

    [Fact]
    public void GapUnderItsFreeHalfFillsFromTheSide()
    {
        var b = Stones(".SSSSSSS",
                       "SS.SSSSS");
        var wafer = Put(b, Wafer, 6, 1);
        b[7, 2] = null;
        Piece slider = b[6, 3]!;
        var s = TestBoards.Sim(b);
        b[6, 0] = new Piece(TestBoards.Stone);
        Step(s);
        Assert.Same(slider, b[7, 2]);
        Settle(s);
        Assert.Equal(new(6, 1), At(b, wafer));
        b[7, 1] = null; // what it rested on goes: its other half keeps it up
        Settle(s);
        Assert.Equal(new(6, 1), At(b, wafer));
        Assert.Same(slider, b[7, 2]);
    }

    // At the edge nothing gets past it, whether it rests on a box or on something that can still go.
    [Theory]
    [InlineData("box"), InlineData("stone")]
    public void GapNothingCanReachGrows(string support)
    {
        var b = Stones();
        var wafer = Put(b, Wafer, 5, 0);
        Put(b, TestBoards.Types[support], 6, 1);
        b[6, 0] = b[7, 0] = null;
        var s = TestBoards.Sim(b);
        Step(s);
        Assert.Equal(PieceState.Growing, b[6, 0]!.State);
        Settle(s);
        b[6, 1] = b[7, 1] = null;
        Settle(s);
        Assert.Equal(new(5, 0), At(b, wafer));
        b[6, 0] = b[6, 1] = null; // now it goes down
        Settle(s);
        Assert.Equal(new(6, 0), At(b, wafer));
    }

    // Its support is breaking, or stands on something that is: the gap waits and it falls into it.
    [Theory]
    [InlineData(6), InlineData(7)]
    public void GapUnderAWaferAboutToFallWaits(int dying)
    {
        foreach (int col in new[] { 0, 3 })
        {
            var b = Stones();
            var wafer = Put(b, Wafer, 5, col);
            b[6, col] = b[7, col] = null;
            b[dying, col + 1]!.State = PieceState.Dying;
            var s = TestBoards.Sim(b);
            while (b[dying, col + 1]?.State == PieceState.Dying)
            {
                Assert.Equal((null, null), (b[6, col], b[7, col]));
                Step(s);
            }
            Assert.Equal(new(6, col), At(b, wafer));
            Settle(s);
            Assert.Equal(new(6, col), At(b, wafer));
        }
    }

    [Fact]
    public void WafersFallLikeBricks()
    {
        var b = Stones();
        Piece low = Put(b, Wafer, 3, 2), left = Put(b, Wafer, 2, 1), right = Put(b, Wafer, 2, 3), top = Put(b, Wafer, 1, 2);
        for (int r = 4; r < 8; r++)
            for (int c = 1; c < 5; c++) b[r, c] = null;
        var s = TestBoards.Sim(b);
        var landed = Settle(s).OfType<Landed>().Select(e => e.Cell).Where(c => b[c]!.Type == Wafer).ToList();
        Assert.Equal([new(7, 2), new(6, 1), new(6, 3), new(5, 2)], landed);
        Assert.Equal<Piece?>([low, left, right, top], landed.Select(c => b[c]));
    }

    [Theory]
    [InlineData(1), InlineData(3)] // over its left and its right corner
    public void ACakeCornerHoldsIt(int col)
    {
        var b = Stones();
        Put(b, TestBoards.Cake, 6, 2);
        var wafer = Put(b, Wafer, 1, col);
        for (int r = 2; r < 8; r++)
            foreach (int c in new[] { col, col + 1 })
                if (b[r, c]!.Type != TestBoards.Cake) b[r, c] = null;
        var s = TestBoards.Sim(b);
        while (At(b, wafer).Row < 5 || wafer.State == PieceState.Falling) Step(s);
        for (int i = 0; i < Rest / Dt && !s.AllIdle(); i++)
        {
            Step(s);
            Assert.False(Grows(b)); // all of it comes from beside the wafer
        }
        Assert.Equal(new(5, col), At(b, wafer));
        Assert.True(s.AllIdle());
    }

    // A destroyer along a row it falls through hits it only while it is drawn there.
    [Theory]
    [InlineData(1), InlineData(2)]
    public void ItIsHitWhereItIsDrawn(int hp)
    {
        int hits = 0;
        for (int delay = 0; delay < 40; delay++)
        {
            var b = Stones();
            for (int c = 4; c < 7; c++) b[5, c] = new Piece(c == 6 ? TestBoards.LineH : TestBoards.Gem, PieceColor.Red);
            var wafer = Put(b, Wafer with { HitByNear = false }, 3, 1);
            wafer.Hp = hp;
            var s = TestBoards.Sim(b);
            for (int i = 0; i < 100 && wafer.Hp == hp; i++)
            {
                if (i == delay)
                    for (int r = 4; r < 8; r++) b[r, 1] = b[r, 2] = null;
                var before = wafer.Offset;
                var at = At(b, wafer);
                Step(s);
                if (wafer.Hp == hp) continue;
                hits++;
                Assert.InRange(at.Row + before.Y, 4.49f, 5.5f);
                if (hp == 2) Assert.Contains(new Damaged(new(5, 1), wafer.Type, 1), s.Events);
                else
                {
                    Assert.Contains(new Killed(new(5, 1), wafer.Type, null, 1), s.Events);
                    Assert.Equal(before, wafer.Offset); // it breaks on the spot
                }
            }
            Settle(s);
        }
        Assert.True(hits > 2, $"{hits}");
    }

    [Fact]
    public void IceOnOneHalfHoldsAllOfIt()
    {
        var b = Stones();
        var wafer = Put(b, Wafer, 5, 3);
        var ice = Put(b, TestBoards.Ice, 5, 4);
        b[6, 3] = b[6, 4] = b[7, 3] = null;
        var s = TestBoards.Sim(b);
        Settle(s);
        Assert.Equal(new(5, 3), At(b, wafer));
        ice.State = PieceState.Dying;
        for (int r = 6; r < 8; r++) b[r, 3] = b[r, 4] = null;
        Step(s);
        Assert.Equal(new(5, 3), At(b, wafer));
        Assert.Null(b[6, 3]); // it waits for the wafer
        Settle(s);
        Assert.Equal(new(7, 3), At(b, wafer));
    }

    // The debug window can do all of this in mid-air.
    [Theory]
    [InlineData("fixed"), InlineData("iced"), InlineData("dying")]
    public void WhatHappensToItInMidAirLeavesNoGap(string what)
    {
        for (int delay = 1; delay < 30; delay += 3)
        {
            var b = Stones();
            var wafer = Put(b, Wafer, 1, 0);
            for (int r = 2; r < 8; r++) b[r, 0] = b[r, 1] = null;
            var s = TestBoards.Sim(b);
            for (int i = 0; i < delay; i++) Step(s);
            if (what == "fixed") s.Retype(new(TestBoards.Types) { ["wafer"] = Wafer with { CanFall = false } });
            else if (what == "iced") Assert.True(s.Place(At(b, wafer), TestBoards.Ice, null));
            else wafer.State = PieceState.Dying;
            Settle(s);
        }
    }

    [Fact]
    public void ACakeFallsOnceTheTableLetsIt()
    {
        var b = Stones();
        var cake = Put(b, TestBoards.Cake, 4, 3);
        b[6, 3] = b[6, 4] = null;
        var s = TestBoards.Sim(b);
        Settle(s);
        Assert.Equal(new(4, 3), At(b, cake));
        s.Retype(new(TestBoards.Types) { ["cake"] = TestBoards.Cake with { CanFall = true } });
        b[7, 3] = b[7, 4] = b[6, 3] = null;
        Settle(s);
        Assert.Equal(new(5, 3), At(b, cake)); // one stone is still under it
        b[7, 4] = b[7, 3] = null;
        Settle(s);
        Assert.Equal(new(6, 3), At(b, cake));
    }

    // Large pieces of all sizes in mid-air over every kind of ground.
    [Fact]
    public void AnyStartComesToRest()
    {
        var rng = new Random(5);
        PieceType[] types = [Wafer, Type(1, 2), Type(2, 2), Type(3, 1), Type(3, 2), TestBoards.Cake, TestBoards.Box, TestBoards.Stone, TestBoards.Ice];
        for (int game = 0; game < 40; game++)
        {
            var b = new Board(TestBoards.Size);
            for (int i = 0; i < 4 + game % 12; i++)
            {
                var (at, type) = (b.Cells[rng.Next(b.Cells.Count)], types[rng.Next(types.Length)]);
                if (b.Fits(at, type)) Put(b, type, at.Row, at.Col);
            }
            Settle(TestBoards.Sim(b));
        }
    }
}
