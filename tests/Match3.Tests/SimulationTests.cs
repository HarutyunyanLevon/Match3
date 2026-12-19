using System.Numerics;
using Match3.Core;

namespace Match3.Tests;

public class SimulationTests
{
    static readonly GameConfig Cfg = new();
    static Simulation Sim(Board b) => new(b, new Random(1), Cfg, TestBoards.Types);

    static void Run(Simulation s, float seconds)
    {
        for (float t = 0; t < seconds; t += 0.01f) s.Tick(0.01f);
    }

    // Ticks until every cell holds an idle piece (at least one tick).
    static void Settle(Simulation s)
    {
        for (int i = 0; i < 1000; i++)
        {
            s.Tick(0.01f);
            if (AllIdle(s.Board)) return;
        }
        Assert.Fail("board never settled");
    }

    static bool AllIdle(Board b)
    {
        for (int r = 0; r < TestBoards.Size; r++)
            for (int c = 0; c < TestBoards.Size; c++)
                if (b[r, c] is not { State: PieceState.Idle }) return false;
        return true;
    }

    [Fact]
    public void MatchingSwapStaysSwappedAndDestroysTheRun()
    {
        var b = TestBoards.Full("RRG", "BBR");
        Piece g = b[0, 2]!, r = b[1, 2]!;
        var s = Sim(b);
        Assert.True(s.TrySwap(new(0, 2), new(1, 2)));
        Run(s, Cfg.SwapTime + 0.01f);
        Assert.Same(r, b[0, 2]);
        Assert.Same(g, b[1, 2]);
        Assert.Equal(PieceState.Dying, r.State);
        Assert.Equal(PieceState.Idle, g.State);
        Piece r0 = b[0, 0]!;
        Settle(s);
        Assert.False(TestBoards.Contains(b, r));
        Assert.False(TestBoards.Contains(b, r0));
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
        var b = TestBoards.Full("RGB");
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
        var b = TestBoards.Full("RRG", "BBR");
        Piece r = b[1, 2]!;
        var s = Sim(b);
        s.TrySwap(new(0, 2), new(1, 2));
        Assert.Equal(new Vector2(0, 1), r.Offset); // starts drawn at its old cell (one row below)
        s.Tick(Cfg.SwapTime / 2);
        Assert.NotEqual(Vector2.Zero, r.Offset);
        Assert.True(r.Offset.Y is > 0 and < 1);
        Run(s, 0.1f);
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

    [Fact]
    public void MatchedRowDiesThenColumnsFallAndRefill()
    {
        var b = TestBoards.Full(".......", ".......", ".......", ".......", ".......", ".......", "YYYBGBG", "RRRGBGB");
        Piece r = b[7, 0]!, above = b[6, 0]!, top = b[0, 0]!;
        var s = Sim(b);
        s.Tick(0.01f);
        Assert.Equal(PieceState.Dying, r.State);
        Assert.Equal(PieceState.Dying, above.State); // Y row matches too
        Assert.Equal(PieceState.Idle, top.State);    // waits above dying pieces
        Assert.Same(top, b[0, 0]);
        Run(s, Cfg.DeathTime);
        Assert.False(TestBoards.Contains(b, r));
        Assert.Same(top, b[2, 0]);                   // moved down two cells in the grid at once
        Assert.Equal(PieceState.Falling, top.State);
        Assert.True(top.Offset.Y < 0);               // still drawn above its new cell
        Assert.True(AllFull(b));
        Assert.True(1 + b[1, 0]!.Offset.Y < 0);      // new pieces spawned above the board
        Settle(s);
        Assert.True(AllIdle(b));                     // full board, nothing floats
    }

    [Fact]
    public void FallingPiecesCascadeIntoASecondMatch()
    {
        // column 0 rows 5-7 match; the G above drops into row 7 next to G G
        var b = TestBoards.Full("", "", "", "", "G", "R", "R", "RGG");
        Piece g = b[4, 0]!, g1 = b[7, 1]!, g2 = b[7, 2]!;
        var s = Sim(b);
        Settle(s);
        Assert.False(TestBoards.Contains(b, g));
        Assert.False(TestBoards.Contains(b, g1));
        Assert.False(TestBoards.Contains(b, g2));
    }

    [Fact]
    public void DeadBoardIsReshuffled()
    {
        var row1 = "RGBYRGBY"; var row2 = "BYRGBYRG";
        var b = TestBoards.Parse(row1, row1, row2, row2, row1, row1, row2, row2);
        Sim(b).Tick(0.01f);
        Assert.NotNull(Matcher.FindMove(b));
    }

    [Fact]
    public void SwapElsewhereWhileACascadeRuns()
    {
        var b = TestBoards.Full("", "", "", ".....GGB", ".......G", "", "", "RRR");
        Piece g1 = b[3, 5]!, g2 = b[3, 6]!, g3 = b[4, 7]!;
        var s = Sim(b);
        s.Tick(0.01f);
        Assert.Equal(PieceState.Dying, b[7, 0]!.State);
        Assert.True(s.TrySwap(new(3, 7), new(4, 7)));
        Settle(s);
        Assert.False(TestBoards.Contains(b, g1) || TestBoards.Contains(b, g2) || TestBoards.Contains(b, g3));
        Assert.True(AllFull(b));
        Assert.Empty(Matcher.FindRuns(b));
    }

    [Fact]
    public void SwapMatchIsKeptWhenTheCellBelowEmptiesMidSwap()
    {
        // column 2 rows 5-7 die; B<->G at row 4 makes GGG while the G's column below empties
        var b = TestBoards.Full("", "", "", "", "GGBG", "..R", "..R", "..R");
        Piece g1 = b[4, 0]!, g2 = b[4, 1]!, g3 = b[4, 3]!;
        var s = Sim(b);
        Run(s, 0.1f);
        Assert.True(s.TrySwap(new(4, 2), new(4, 3)));
        Settle(s);
        Assert.False(TestBoards.Contains(b, g1) || TestBoards.Contains(b, g2) || TestBoards.Contains(b, g3));
        Assert.Empty(Matcher.FindRuns(b));
    }

    [Fact]
    public void CannotSwapFallingOrDyingPiece()
    {
        Assert.False(Sim(TestBoards.Parse("rG")).TrySwap(new(0, 0), new(0, 1)));
        var b = TestBoards.Full("RRR");
        var s = Sim(b);
        s.Tick(0.01f);
        Assert.False(s.TrySwap(new(0, 0), new(1, 0)));
    }

    static GameSession Session(Board b) => new(Cfg, Sim(b));

    [Fact]
    public void MatchOfThreeScores30()
    {
        var s = Session(TestBoards.Full("RRR"));
        s.Tick(0.01f);
        Assert.Equal(30, s.Score);
    }

    [Fact]
    public void SecondCascadePassScoresDouble()
    {
        var s = Session(TestBoards.Full("", "", "", "", "G", "R", "R", "RGG"));
        s.Tick(0.01f);
        Assert.Equal(30, s.Score);
        Matched? second = null;
        for (int i = 0; i < 1000 && s.Score == 30; i++)
        {
            s.Tick(0.01f);
            second = s.Sim.Events.OfType<Matched>().FirstOrDefault();
        }
        Assert.Equal(30 + 3 * 10 * 2, s.Score);
        Assert.Equal(2, second!.Chain);
    }

    [Fact]
    public void ChainResetsAfterSettling()
    {
        var b = TestBoards.Full("RRR");
        var s = Session(b);
        for (int i = 0; i < 1000; i++) { s.Tick(0.01f); if (i > 0 && AllIdle(b)) break; }
        Assert.True(AllIdle(b));
        int before = s.Score;
        var fresh = TestBoards.Full("RRG", "BBR");
        for (int r = 0; r < TestBoards.Size; r++)
            for (int c = 0; c < TestBoards.Size; c++)
                b[r, c] = fresh[r, c];
        s.Sim.TrySwap(new(0, 2), new(1, 2));
        for (float t = 0; t < Cfg.SwapTime + 0.01f; t += 0.01f) s.Tick(0.01f);
        Assert.Equal(before + 30, s.Score);
    }

    [Fact]
    public void ProgressIsHalfwayMidSwapAndMidDeath()
    {
        var b = TestBoards.Full("RRG", "BBR");
        Piece r = b[1, 2]!;
        var s = Sim(b);
        s.TrySwap(new(0, 2), new(1, 2));
        s.Tick(Cfg.SwapTime / 2);
        Assert.Equal(0.5f, r.Progress, 0.01f);
        s.Tick(Cfg.SwapTime / 2);
        Assert.Equal(PieceState.Dying, r.State);
        Assert.Equal(0f, r.Progress);
        s.Tick(Cfg.DeathTime / 2);
        Assert.Equal(0.5f, r.Progress, 0.01f);
    }

    [Fact]
    public void FallAcceleratesAndLandedFires()
    {
        var b = TestBoards.Full("", "", "", "", "", "", "", "RRR");
        var s = Sim(b);
        Run(s, Cfg.DeathTime + 0.01f);
        Piece p = b[7, 0]!;
        Assert.Equal(PieceState.Falling, p.State);
        float y0 = p.Offset.Y; s.Tick(0.01f);
        float y1 = p.Offset.Y; s.Tick(0.01f);
        Assert.True(p.Offset.Y - y1 > y1 - y0);
        bool landed = false;
        for (int i = 0; i < 1000 && !landed; i++)
        {
            s.Tick(0.01f);
            landed = s.Events.OfType<Landed>().Any();
        }
        Assert.True(landed);
    }

    static bool AllFull(Board b)
    {
        for (int r = 0; r < TestBoards.Size; r++)
            for (int c = 0; c < TestBoards.Size; c++)
                if (b[r, c] == null) return false;
        return true;
    }

    // B2: bonus creation (spec 15-18, 23-26).
    static Piece SwapAndResolve(Board b, Cell a, Cell c)
    {
        var s = Sim(b);
        Assert.True(s.TrySwap(a, c));
        Run(s, Cfg.SwapTime + 0.01f);
        return b[a]!;
    }

    [Theory]
    [InlineData(new[] { "RRGR", "..R" }, 0, 2, 1, 2, "line_v")]          // horizontal 4 -> vertical line
    [InlineData(new[] { "R", "R", "GR", "R" }, 2, 0, 2, 1, "line_h")]    // vertical 4 -> horizontal line
    [InlineData(new[] { "RRGRR", "..R" }, 0, 2, 1, 2, "bomb")]           // 5 in a row -> bomb
    public void SwapCreatesBonusOnTheMovedCell(string[] rows, int r1, int c1, int r2, int c2, string type)
    {
        var p = SwapAndResolve(TestBoards.Full(rows), new(r1, c1), new(r2, c2));
        Assert.Equal(type, p.Type.Id);
        Assert.Equal(PieceColor.Red, p.Color);
        Assert.Equal(PieceState.Idle, p.State);
    }

    [Theory]
    [InlineData(new[] { "RRR", "R", "R" }, 0, 0, "bomb")]    // L -> bomb at the intersection
    [InlineData(new[] { "R", "R", "R", "R" }, 3, 0, "line_h")] // cascade 4 -> lowest-then-leftmost
    public void CascadeCreatesBonus(string[] rows, int r, int c, string type)
    {
        var b = TestBoards.Full(rows);
        var s = Sim(b);
        s.Tick(0.01f);
        Assert.Equal(type, b[r, c]!.Type.Id);
        Assert.Equal(PieceState.Idle, b[r, c]!.State);
        Assert.Contains(s.Events, e => e is Created(var at, _) && at == new Cell(r, c));
    }

    [Fact]
    public void PlainThreeCreatesNoBonus()
    {
        var b = TestBoards.Full("RRR");
        var s = Sim(b);
        s.Tick(0.01f);
        Assert.DoesNotContain(s.Events, e => e is Created);
        Assert.All(new[] { 0, 1, 2 }, c => Assert.Equal(PieceState.Dying, b[0, c]!.State));
    }

    // B3: bonus firing (spec 19-22, 27-28).
    static Board WithBonus(Board b, PieceType t, int r, int c)
    {
        b[r, c] = new Piece(t, b[r, c]!.Color);
        return b;
    }

    [Theory]
    [InlineData(false)] // line_h kills its row
    [InlineData(true)]  // line_v kills its column
    public void MatchedLineKillsItsLineOverTime(bool vertical)
    {
        var b = vertical ? WithBonus(TestBoards.Full("R", "R", "R"), TestBoards.LineV, 0, 0) : WithBonus(TestBoards.Full("RRR"), TestBoards.LineH, 0, 0);
        var line = Enumerable.Range(0, TestBoards.Size).Select(i => vertical ? b[i, 0]! : b[0, i]!).ToList();
        var s = Sim(b);
        s.Tick(0.01f);
        Assert.Contains(s.Events, e => e is Fired(var at, _) && at == new Cell(0, 0));
        Assert.Equal(PieceState.Idle, line[^1].State); // destroyers have not reached the edge yet
        Assert.Equal(2, s.Destroyers.Count);
        Run(s, 1f);
        Assert.All(line, p => Assert.False(TestBoards.Contains(b, p)));
        Assert.Empty(s.Destroyers);
    }

    [Fact]
    public void DestroyerTriggersBombItPasses()
    {
        var b = WithBonus(WithBonus(TestBoards.Full("RRR"), TestBoards.LineH, 0, 0), TestBoards.Bomb, 0, 5);
        Piece below = b[1, 5]!;
        var s = Sim(b);
        bool fired = false;
        for (int i = 0; i < 100; i++) { s.Tick(0.01f); fired |= s.Events.Any(e => e is Fired(var at, Effect.Bomb) && at == new Cell(0, 5)); }
        Assert.True(fired);
        Assert.False(TestBoards.Contains(b, below));
    }

    [Fact]
    public void BombBlasts3x3AfterDelay()
    {
        var b = WithBonus(TestBoards.Full("", "", "", "RRR"), TestBoards.Bomb, 3, 1);
        Piece near = b[4, 2]!, far = b[5, 1]!;
        var s = Sim(b);
        s.Tick(0.01f);
        Run(s, 0.19f);
        Assert.Equal(PieceState.Idle, near.State);
        Run(s, 0.06f);
        Assert.Equal(PieceState.Dying, near.State);
        Assert.Equal(PieceState.Idle, far.State);
    }

    [Fact]
    public void BombBlastTriggersLineInside()
    {
        var b = WithBonus(WithBonus(TestBoards.Full("", "", "", "RRR"), TestBoards.Bomb, 3, 1), TestBoards.LineV, 4, 1);
        Piece bottom = b[7, 1]!;
        var s = Sim(b);
        bool fired = false;
        for (int i = 0; i < 100; i++) { s.Tick(0.01f); fired |= s.Events.Any(e => e is Fired(_, Effect.LineV)); }
        Assert.True(fired);
        Assert.False(TestBoards.Contains(b, bottom));
    }

    [Fact]
    public void BonusKillsScore()
    {
        var s = Session(WithBonus(TestBoards.Full("RRR"), TestBoards.LineH, 0, 0));
        for (int i = 0; i < 100; i++) s.Tick(0.01f);
        Assert.True(s.Score >= TestBoards.Size * 10, $"score {s.Score}");
    }

    // D1: swap/reshuffle events, Place.
    static List<SimEvent> Collect(Simulation s, float seconds)
    {
        var events = new List<SimEvent>();
        for (float t = 0; t < seconds; t += 0.01f) { s.Tick(0.01f); events.AddRange(s.Events); }
        return events;
    }

    [Fact]
    public void MatchingSwapEmitsSwappedOnce()
    {
        var s = Sim(TestBoards.Full("RRG", "BBR"));
        s.TrySwap(new(0, 2), new(1, 2));
        var events = Collect(s, Cfg.SwapTime + 0.01f);
        Assert.Equal(new Swapped(new(0, 2), new(1, 2)), Assert.Single(events.OfType<Swapped>()));
        Assert.Empty(events.OfType<SwappedBack>());
    }

    [Fact]
    public void FailedSwapEmitsOnlySwappedBackAfterTheReturn()
    {
        var s = Sim(TestBoards.Full("RGB"));
        s.TrySwap(new(0, 0), new(0, 1));
        Assert.Empty(Collect(s, 0.2f)); // still sliding home
        Assert.Equal([new SwappedBack(new(0, 0), new(0, 1))], Collect(s, 0.3f));
    }

    [Fact]
    public void DeadBoardEmitsReshuffledOnce()
    {
        var row1 = "RGBYRGBY"; var row2 = "BYRGBYRG";
        var s = Sim(TestBoards.Parse(row1, row1, row2, row2, row1, row1, row2, row2));
        s.Tick(0.01f);
        Assert.Equal([new Reshuffled()], s.Events);
        s.Tick(0.01f);
        Assert.Empty(s.Events);
    }

    // D7: DestroyAll.
    static int CountKilled(Simulation s) => s.Events.OfType<Killed>().Count();

    // Every piece is dying now, and the board refills and comes to rest with nothing left in flight.
    static void AssertAllDyingThenRefills(Simulation s)
    {
        for (int r = 0; r < TestBoards.Size; r++)
            for (int c = 0; c < TestBoards.Size; c++)
                Assert.Equal(PieceState.Dying, s.Board[r, c]!.State);
        Settle(s);
        Run(s, 3f); // longer than any late cascade
        Assert.True(AllIdle(s.Board));
        Assert.Empty(s.Destroyers);
        Assert.Empty(Matcher.FindRuns(s.Board));
    }

    [Fact]
    public void DestroyAllWaitsForTheTickThenKillsAllAndFiresBonuses()
    {
        var b = TestBoards.Full();
        b[3, 3] = new Piece(TestBoards.Bomb, PieceColor.Red);
        b[6, 6] = new Piece(TestBoards.LineH, PieceColor.Blue);
        var s = Sim(b);
        s.DestroyAll();
        Assert.True(AllIdle(b));
        s.Tick(0.01f);
        Assert.Equal(64, CountKilled(s));
        Assert.All(s.Events.OfType<Killed>(), k => Assert.Equal(1, k.Chain));
        Assert.Equal([new Fired(new(3, 3), Effect.Bomb), new Fired(new(6, 6), Effect.LineH)], s.Events.OfType<Fired>());
        Assert.Equal(2, s.Destroyers.Count);
        AssertAllDyingThenRefills(s);
    }

    [Fact]
    public void DestroyAllMidSwap()
    {
        var s = Sim(TestBoards.Full("RRG", "BBR"));
        s.TrySwap(new(0, 2), new(1, 2));
        Run(s, Cfg.SwapTime / 2);
        s.DestroyAll();
        s.Tick(0.01f);
        Assert.Equal(64, CountKilled(s));
        AssertAllDyingThenRefills(s);
    }

    [Fact]
    public void DestroyAllMidFall()
    {
        var b = TestBoards.Full("", "", "", "", "", "", "", "RRR");
        var s = Sim(b);
        Run(s, Cfg.DeathTime + 0.05f);
        Assert.Equal(PieceState.Falling, b[7, 0]!.State);
        s.DestroyAll();
        s.Tick(0.01f);
        Assert.Equal(64, CountKilled(s));
        AssertAllDyingThenRefills(s);
    }

    [Fact]
    public void DestroyAllWithBombAndDestroyersInFlightSkipsDyingPieces()
    {
        var b = TestBoards.Full("RRR");
        b[0, 0] = new Piece(TestBoards.Bomb, PieceColor.Red);
        b[0, 1] = new Piece(TestBoards.LineV, PieceColor.Red);
        var s = Sim(b);
        s.Tick(0.01f);
        s.DestroyAll();
        s.Tick(0.01f);
        Assert.NotEmpty(s.Destroyers);
        Assert.Equal(61, CountKilled(s)); // the matched three were dying already
        AssertAllDyingThenRefills(s);
    }

    [Fact]
    public void DestroyAllUsesTheCurrentChainAndTheCascadeContinuesIt()
    {
        var s = Sim(TestBoards.Full("RRR"));
        s.Tick(0.01f); // x1
        for (int c = 0; c < 3; c++) s.Place(new(7, c), TestBoards.Gem, PieceColor.Blue);
        s.Tick(0.01f); // x2
        s.DestroyAll();
        s.Tick(0.01f);
        Assert.All(s.Events.OfType<Killed>(), k => Assert.Equal(2, k.Chain));
        Assert.Equal(3, Collect(s, 3f).OfType<Matched>().First().Chain);
    }

    [Fact]
    public void PlaceReplacesIdlePieceAndFillsEmptyCell()
    {
        var b = TestBoards.Parse("R.");
        var s = Sim(b);
        Assert.True(s.Place(new(0, 0), TestBoards.Bomb, PieceColor.Blue));
        Assert.True(s.Place(new(0, 1), TestBoards.Gem, PieceColor.Green));
        Assert.Equal(("bomb", PieceColor.Blue), (b[0, 0]!.Type.Id, b[0, 0]!.Color));
        Assert.Equal(("gem", PieceColor.Green), (b[0, 1]!.Type.Id, b[0, 1]!.Color));
    }

    [Fact]
    public void PlaceWritesOnlyTheTypesLayer()
    {
        var b = TestBoards.Parse("r"); // a falling Main piece does not block the Cover layer
        Piece main = b[0, 0]!;
        var cover = TestBoards.Gem with { Id = "cover", Layer = Layer.Cover };
        Assert.True(Sim(b).Place(new(0, 0), cover, null));
        Assert.Same(main, b[0, 0]);
        Assert.Same(cover, b[new Cell(0, 0), Layer.Cover]!.Type);
    }

    [Fact]
    public void PlaceRefusesMovingOrDyingPieceAndOutOfBounds()
    {
        static void Refused(Simulation s, PieceState state)
        {
            Piece p = s.Board[0, 0]!;
            Assert.Equal(state, p.State);
            Assert.False(s.Place(new(0, 0), TestBoards.Gem, PieceColor.Blue));
            Assert.Same(p, s.Board[0, 0]);
        }
        Refused(Sim(TestBoards.Parse("r")), PieceState.Falling);
        var swapping = Sim(TestBoards.Full("RGB"));
        swapping.TrySwap(new(0, 0), new(0, 1));
        Refused(swapping, PieceState.Swapping);
        var dying = Sim(TestBoards.Full("RRR"));
        dying.Tick(0.01f);
        Refused(dying, PieceState.Dying);
        Assert.False(dying.Place(new(-1, 0), TestBoards.Gem, PieceColor.Blue));
        Assert.False(dying.Place(new(0, TestBoards.Size), TestBoards.Gem, PieceColor.Blue));
    }

    [Fact]
    public void PlacedPieceCompletingARunMatches()
    {
        var b = TestBoards.Full("RRG");
        var s = Sim(b);
        Assert.True(s.Place(new(0, 2), TestBoards.Gem, PieceColor.Red));
        Assert.Equal(PieceState.Idle, b[0, 2]!.State); // Place itself only writes the board
        s.Tick(0.01f);
        Assert.Single(s.Events.OfType<Matched>());
        Assert.All(new[] { 0, 1, 2 }, c => Assert.Equal(PieceState.Dying, b[0, c]!.State));
    }

    [Fact]
    public void PlacedBombCompletingARunFires()
    {
        var b = TestBoards.Full("RRG");
        Piece near = b[1, 3]!;
        var s = Sim(b);
        Assert.True(s.Place(new(0, 2), TestBoards.Bomb, PieceColor.Red));
        s.Tick(0.01f);
        Assert.Contains(new Fired(new(0, 2), Effect.Bomb), s.Events);
        Run(s, Cfg.BombDelay + 0.01f);
        Assert.Equal(PieceState.Dying, near.State);
    }
}
