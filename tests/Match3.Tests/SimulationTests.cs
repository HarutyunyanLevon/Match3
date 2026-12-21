using System.Numerics;
using Match3.Core;

namespace Match3.Tests;

public class SimulationTests
{
    static readonly GameConfig Cfg = new();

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
        var s = TestBoards.Sim(b);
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
        Assert.False(TestBoards.Sim(b).TrySwap(new(0, 0), new(0, 2)));
        Assert.Same(r, b[0, 0]);
        Assert.Same(bl, b[0, 2]);
        Assert.Equal(PieceState.Idle, r.State);
    }

    [Fact]
    public void NonMatchingSwapReturns()
    {
        var b = TestBoards.Full("RGB");
        Piece r = b[0, 0]!, g = b[0, 1]!;
        var s = TestBoards.Sim(b);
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
        var s = TestBoards.Sim(b);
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
        var s = TestBoards.Sim(b);
        Assert.True(s.TrySwap(new(0, 0), new(0, 1)));
        Assert.False(s.TrySwap(new(0, 1), new(0, 2)));
    }

    [Fact]
    public void RejectsOutOfBoundsAndEmpty()
    {
        var s = TestBoards.Sim(TestBoards.Parse("R."));
        Assert.False(s.TrySwap(new(0, 0), new(0, -1)));
        Assert.False(s.TrySwap(new(0, 0), new(0, 1)));
    }

    [Fact]
    public void MatchedRowDiesThenColumnsFallAndRefill()
    {
        var b = TestBoards.Full(".......", ".......", ".......", ".......", ".......", ".......", "YYYBGBG", "RRRGBGB");
        Piece r = b[7, 0]!, above = b[6, 0]!, top = b[0, 0]!;
        var s = TestBoards.Sim(b);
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
        var s = TestBoards.Sim(b);
        Settle(s);
        Assert.False(TestBoards.Contains(b, g));
        Assert.False(TestBoards.Contains(b, g1));
        Assert.False(TestBoards.Contains(b, g2));
    }

    [Fact]
    public void SwapElsewhereWhileACascadeRuns()
    {
        var b = TestBoards.Full("", "", "", ".....GGB", ".......G", "", "", "RRR");
        Piece g1 = b[3, 5]!, g2 = b[3, 6]!, g3 = b[4, 7]!;
        var s = TestBoards.Sim(b);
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
        var s = TestBoards.Sim(b);
        Run(s, 0.1f);
        Assert.True(s.TrySwap(new(4, 2), new(4, 3)));
        Settle(s);
        Assert.False(TestBoards.Contains(b, g1) || TestBoards.Contains(b, g2) || TestBoards.Contains(b, g3));
        Assert.Empty(Matcher.FindRuns(b));
    }

    [Fact]
    public void CannotSwapFallingOrDyingPiece()
    {
        Assert.False(TestBoards.Sim(TestBoards.Parse("rG")).TrySwap(new(0, 0), new(0, 1)));
        var b = TestBoards.Full("RRR");
        var s = TestBoards.Sim(b);
        s.Tick(0.01f);
        Assert.False(s.TrySwap(new(0, 0), new(1, 0)));
    }

    static GameSession Session(Board b) => new(Cfg, TestBoards.Sim(b), TestBoards.Plain);

    [Fact]
    public void MatchOfThreeScores30()
    {
        var s = Session(TestBoards.Full("RRR"));
        s.Tick(0.01f);
        Assert.Equal(30, s.Score);
    }

    [Fact]
    public void MultiplierStopsAtTheCap()
    {
        var cfg = Cfg with { MaxMultiplier = 1 };
        var s = new GameSession(cfg, new Simulation(TestBoards.Full("", "", "", "", "G", "R", "R", "RGG"), new Random(1), cfg, TestBoards.Types, TestBoards.Plain.Spawn), TestBoards.Plain);
        for (int i = 0; i < 1000 && s.Score <= 30; i++) s.Tick(0.01f);
        Assert.Equal(30 + 3 * 10, s.Score); // the second pass would be x2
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
        var s = TestBoards.Sim(b);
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
        var s = TestBoards.Sim(b);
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

    // A column is a stack: pieces keep their order, never overlap and land bottom first. Killed pieces die where they are drawn.
    [Theory]
    [InlineData(0), InlineData(1), InlineData(2), InlineData(3), InlineData(4)]
    [InlineData(5), InlineData(6), InlineData(7), InlineData(8), InlineData(9)]
    public void FallingPiecesNeverOverlapOrLandEarly(int seed)
    {
        var g = new GameSession(Cfg, new Random(seed), TestBoards.Types, TestBoards.Plain);
        var b = g.Sim.Board;
        var player = new Random(seed + 1000);
        for (int tick = 1; !g.IsOver; tick++)
        {
            if (tick % 20 == 0) SwapRandomMatch(g, player);
            var before = new Dictionary<Piece, float>(); // drawn rows
            for (int r = 0; r < TestBoards.Size; r++)
                for (int c = 0; c < TestBoards.Size; c++)
                    if (b[r, c] is { State: PieceState.Idle or PieceState.Falling } p) before[p] = r + p.Offset.Y;
            g.Tick(1 / 60f);
            for (int r = 0; r < TestBoards.Size; r++)
                for (int c = 0; c < TestBoards.Size; c++)
                    if (b[r, c] is { State: PieceState.Dying } p && before.TryGetValue(p, out float y)) // a match may land it first, one step of falling
                        Assert.True(Math.Abs(r + p.Offset.Y - y) < Cfg.FallMaxSpeed / 60 + 0.001f, $"tick {tick}: ({r}, {c}) jumped from row {y} when killed");
            foreach (var at in g.Sim.Events.OfType<Landed>().Select(e => e.Cell))
                Assert.False(at.Row + 1 < TestBoards.Size && b[at.Row + 1, at.Col] is { State: PieceState.Falling }, $"tick {tick}: {at} landed early");
            for (int c = 0; c < TestBoards.Size; c++)
                for (int r = 1; r < TestBoards.Size; r++)
                {
                    if (b[r - 1, c] is not { State: not PieceState.Swapping } upper) continue;
                    int below = r;
                    while (below < TestBoards.Size && b[below, c] == null) below++;
                    if (below == TestBoards.Size || b[below, c] is not { State: not PieceState.Swapping } lower) continue;
                    float gap = below + lower.Offset.Y - (r - 1 + upper.Offset.Y);
                    Assert.True(gap > 0.999f, $"tick {tick}: col {c} rows {r - 1}/{below} are {gap} apart");
                }
        }
    }

    static void SwapRandomMatch(GameSession g, Random player) => SwapRandomMatch(g.Sim, player);

    internal static void SwapRandomMatch(Simulation s, Random player)
    {
        var b = s.Board;
        var moves = new List<(Cell, Cell)>();
        for (int r = 0; r < TestBoards.Size; r++)
            for (int c = 0; c < TestBoards.Size; c++)
                foreach (var to in new[] { new Cell(r, c + 1), new Cell(r + 1, c) })
                {
                    var from = new Cell(r, c);
                    if (!b.InBounds(to) || b[from] is not { State: PieceState.Idle } || b[to] is not { State: PieceState.Idle } || !b.CanSwap(from) || !b.CanSwap(to)) continue;
                    (b[from], b[to]) = (b[to], b[from]);
                    if (Matcher.FindRuns(b).Any(run => run.Cells.Contains(from) || run.Cells.Contains(to))) moves.Add((from, to));
                    (b[from], b[to]) = (b[to], b[from]);
                }
        if (moves.Count == 0) return;
        var (x, y) = moves[player.Next(moves.Count)];
        s.TrySwap(x, y);
    }

    [Fact]
    public void NewPiecesStackAboveOnesStillWaitingAboveTheBoard()
    {
        var b = TestBoards.Full();
        b[0, 0] = b[1, 0] = null;
        b[2, 0] = new Piece(TestBoards.Gem, PieceColor.Red) { State = PieceState.Falling, Offset = new(0, -5) }; // drawn at row -3
        TestBoards.Sim(b).Tick(0);
        Assert.Equal(-4, 1 + b[1, 0]!.Offset.Y);
        Assert.Equal(-5, b[0, 0]!.Offset.Y);
    }

    static bool AllFull(Board b)
    {
        for (int r = 0; r < TestBoards.Size; r++)
            for (int c = 0; c < TestBoards.Size; c++)
                if (b[r, c] == null) return false;
        return true;
    }

    // Bonus creation (spec 15-18, 23-26).
    static Piece SwapAndResolve(Board b, Cell a, Cell c)
    {
        var s = TestBoards.Sim(b);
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
        var s = TestBoards.Sim(b);
        s.Tick(0.01f);
        Assert.Equal(type, b[r, c]!.Type.Id);
        Assert.Equal(PieceState.Idle, b[r, c]!.State);
        Assert.Contains(s.Events, e => e is Created(var at, _) && at == new Cell(r, c));
    }

    [Fact]
    public void PlainThreeCreatesNoBonus()
    {
        var b = TestBoards.Full("RRR");
        var s = TestBoards.Sim(b);
        s.Tick(0.01f);
        Assert.DoesNotContain(s.Events, e => e is Created);
        Assert.All(new[] { 0, 1, 2 }, c => Assert.Equal(PieceState.Dying, b[0, c]!.State));
    }

    // Bonus firing (spec 19-22, 27-28).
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
        var s = TestBoards.Sim(b);
        s.Tick(0.01f);
        Assert.Contains(s.Events, e => e is Fired(var at, _, _) && at == new Cell(0, 0));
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
        var s = TestBoards.Sim(b);
        bool fired = false;
        for (int i = 0; i < 100; i++) { s.Tick(0.01f); fired |= s.Events.Any(e => e is Fired(var at, Effect.Bomb, _) && at == new Cell(0, 5)); }
        Assert.True(fired);
        Assert.False(TestBoards.Contains(b, below));
    }

    [Fact]
    public void BombBlasts3x3AfterDelay()
    {
        var b = WithBonus(TestBoards.Full("", "", "", "RRR"), TestBoards.Bomb, 3, 1);
        Piece near = b[4, 2]!, far = b[5, 1]!;
        var s = TestBoards.Sim(b);
        s.Tick(0.01f);
        Run(s, 0.19f);
        Assert.Equal(PieceState.Idle, near.State);
        Run(s, 0.06f);
        Assert.Equal(PieceState.Dying, near.State);
        Assert.Equal(PieceState.Idle, far.State);
    }

    [Fact]
    public void ExplodedFiresOnceWhenTheBlastHits()
    {
        var b = WithBonus(TestBoards.Full("", "", "", "RRR"), TestBoards.Bomb, 3, 1);
        Piece near = b[4, 2]!;
        var s = TestBoards.Sim(b);
        float now = 0, fired = -1;
        var exploded = new List<(Cell At, float Time)>();
        for (int i = 0; i < 100; i++)
        {
            s.Tick(0.01f);
            now += 0.01f;
            if (s.Events.Contains(new Fired(new(3, 1), Effect.Bomb, PieceColor.Red))) fired = now;
            foreach (var e in s.Events.OfType<Exploded>()) exploded.Add((e.Cell, now));
            Assert.Equal(exploded.Count > 0, near.State == PieceState.Dying || !TestBoards.Contains(b, near));
        }
        var (at, time) = Assert.Single(exploded);
        Assert.Equal(new Cell(3, 1), at);
        Assert.InRange(time - fired, Cfg.BombDelay - 0.001f, Cfg.BombDelay + 0.011f); // within a tick
    }

    [Fact]
    public void BombBlastTriggersLineInside()
    {
        var b = WithBonus(WithBonus(TestBoards.Full("", "", "", "RRR"), TestBoards.Bomb, 3, 1), TestBoards.LineV, 4, 1);
        Piece bottom = b[7, 1]!;
        var s = TestBoards.Sim(b);
        bool fired = false;
        for (int i = 0; i < 100; i++) { s.Tick(0.01f); fired |= s.Events.Any(e => e is Fired(_, Effect.LineV, _)); }
        Assert.True(fired);
        Assert.False(TestBoards.Contains(b, bottom));
    }

    // RRR at the row's left matches and fires its bonus (at column 2); column 3 falls, drawn `up` rows above its cells.
    static Board WithFallingColumn(PieceType bonus, int row, int up)
    {
        var b = WithBonus(TestBoards.Full([.. Enumerable.Repeat("", row), "RRR"]), bonus, row, 2);
        for (int r = 0; r < TestBoards.Size; r++)
            (b[r, 3]!.State, b[r, 3]!.Offset) = (PieceState.Falling, new(0, -up));
        return b;
    }

    // The second tick is long enough for the bonus to hit column 3, and hits come before falls.
    static Simulation FireAtColumn3(Board b)
    {
        var s = TestBoards.Sim(b);
        s.Tick(0.001f);
        s.Tick(Cfg.BombDelay);
        return s;
    }

    [Fact]
    public void DestroyerMissesPieceDrawnAboveItsRow()
    {
        var b = WithFallingColumn(TestBoards.LineH, 5, 4); // lowest piece is drawn in row 3
        FireAtColumn3(b);
        Assert.Equal(PieceState.Dying, b[5, 4]!.State); // it did fly past
        for (int r = 0; r < TestBoards.Size; r++) Assert.NotEqual(PieceState.Dying, b[r, 3]!.State);
    }

    [Fact]
    public void UpwardDestroyerHitsEveryPieceFallingTowardsIt() // spec 20
    {
        for (float up = 2; up < 3; up += 0.05f)
        {
            var b = WithBonus(TestBoards.Full("", "", "", "", "", "", "", ".RRR"), TestBoards.LineV, 7, 3);
            var visible = new List<Piece>();
            for (int r = 0; r < 7; r++)
            {
                var p = b[r, 3]!;
                (p.State, p.Offset, p.Velocity) = (PieceState.Falling, new(0, -up), Cfg.FallMaxSpeed);
                if (r - up >= 0) visible.Add(p);
            }
            var s = TestBoards.Sim(b);
            for (int i = 0; i < 60; i++) s.Tick(1 / 60f);
            Assert.DoesNotContain(visible, p => TestBoards.Contains(b, p));
        }
    }

    [Fact]
    public void BlastMissesPieceDrawnAboveTheBoard()
    {
        var b = WithFallingColumn(TestBoards.Bomb, 0, 1);
        FireAtColumn3(b);
        Assert.NotEqual(PieceState.Dying, b[0, 3]!.State); // drawn in row -1
        Assert.Equal(PieceState.Dying, b[1, 3]!.State);    // drawn in row 0
    }

    [Theory]
    [InlineData("line_h")]
    [InlineData("bomb")]
    public void HitsThePieceDrawnInTheCellWhereItIsDrawn(string bonus)
    {
        var b = WithFallingColumn(TestBoards.Types[bonus], 5, 2);
        Piece drawn = b[7, 3]!, assigned = b[5, 3]!;
        var s = FireAtColumn3(b);
        Assert.Equal(PieceState.Dying, drawn.State);
        Assert.Equal(-2, drawn.Offset.Y, 0.01f); // no jump
        Assert.Contains(s.Events, e => e is Killed(var at, _, _, _) && at == new Cell(5, 3));
        Assert.NotEqual(PieceState.Dying, assigned.State);
    }

    [Theory]
    [InlineData("line_v")]
    [InlineData("bomb")]
    public void FallingBonusFiresFromWhereItIsDrawn(string bonus)
    {
        var b = WithBonus(WithFallingColumn(TestBoards.LineH, 5, 2), TestBoards.Types[bonus], 7, 3);
        (b[7, 3]!.State, b[7, 3]!.Offset) = (PieceState.Falling, new(0, -2));
        Piece inBlast = b[6, 4]!, below = b[7, 4]!;
        var s = FireAtColumn3(b);
        var from = new Cell(5, 3);
        Assert.Contains(s.Events, e => e is Fired(var at, _, _) && at == from);
        if (bonus == "line_v")
        {
            Assert.Equal(2, s.Destroyers.Count(d => d.From == from && d.Dir.X == 0));
            return;
        }
        s.Tick(Cfg.BombDelay);
        Assert.Equal(PieceState.Dying, inBlast.State);
        Assert.NotEqual(PieceState.Dying, below.State); // would be inside a blast centred on its grid cell
    }

    [Fact]
    public void BonusKillsScore()
    {
        var s = Session(WithBonus(TestBoards.Full("RRR"), TestBoards.LineH, 0, 0));
        for (int i = 0; i < 100; i++) s.Tick(0.01f);
        Assert.True(s.Score >= TestBoards.Size * 10, $"score {s.Score}");
    }

    static List<SimEvent> Collect(Simulation s, float seconds)
    {
        var events = new List<SimEvent>();
        for (float t = 0; t < seconds; t += 0.01f) { s.Tick(0.01f); events.AddRange(s.Events); }
        return events;
    }

    [Fact]
    public void MatchingSwapEmitsSwappedOnce()
    {
        var s = TestBoards.Sim(TestBoards.Full("RRG", "BBR"));
        s.TrySwap(new(0, 2), new(1, 2));
        var events = Collect(s, Cfg.SwapTime + 0.01f);
        Assert.Equal(new Swapped(new(0, 2), new(1, 2)), Assert.Single(events.OfType<Swapped>()));
        Assert.Empty(events.OfType<SwappedBack>());
    }

    [Fact]
    public void FailedSwapEmitsOnlySwappedBackAfterTheReturn()
    {
        var s = TestBoards.Sim(TestBoards.Full("RGB"));
        s.TrySwap(new(0, 0), new(0, 1));
        Assert.Empty(Collect(s, 0.2f)); // still sliding home
        Assert.Equal([new SwappedBack(new(0, 0), new(0, 1))], Collect(s, 0.3f));
    }

    // Runs a reshuffle that has just started to its end; nothing else may happen meanwhile.
    static void FinishReshuffle(Simulation s)
    {
        Assert.True(s.Reshuffling);
        Assert.All(TestBoards.Pieces(s.Board), p => Assert.Equal((PieceState.Shuffling, Vector2.Zero), (p!.State, p.Offset)));
        Assert.Empty(Collect(s, Cfg.ReshuffleTextTime + Cfg.ReshuffleSlideTime + 0.05f));
        Assert.False(s.Reshuffling);
        Assert.All(TestBoards.Pieces(s.Board), p => Assert.Equal((PieceState.Idle, Vector2.Zero, 0f), (p!.State, p.Offset, p.Progress)));
        Assert.Empty(Matcher.FindRuns(s.Board));
        Assert.NotNull(Matcher.FindMove(s.Board));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)] // the pending request is used up
    public void DeadBoardIsReshuffledOnceKeepingItsPieces(bool requested)
    {
        var b = TestBoards.Dead();
        b[3, 3] = new Piece(TestBoards.Bomb, b[3, 3]!.Color);
        var before = TestBoards.Pieces(b).ToDictionary(p => p!, p => p!.Color);
        var s = TestBoards.Sim(b);
        if (requested) s.Reshuffle();
        s.Tick(0.01f);
        Assert.Equal([new ReshuffleStarted(false)], s.Events);
        FinishReshuffle(s);
        Assert.Equal(before.Keys.ToHashSet(), TestBoards.Pieces(b).ToHashSet()!);
        Assert.All(before, p => Assert.Equal(p.Value, p.Key.Color));
        Assert.Empty(Collect(s, 1f));
    }

    [Fact]
    public void RequestedReshuffleStartsOnAPlayableBoardAtRest()
    {
        var s = TestBoards.Sim(TestBoards.Full("RRG", "BBR"));
        s.Tick(0.01f); // already at rest
        Assert.Empty(s.Events);
        s.Reshuffle();
        s.Tick(0.01f);
        Assert.Equal([new ReshuffleStarted(true)], s.Events);
        FinishReshuffle(s);
        Assert.Empty(Collect(s, 1f));
    }

    [Fact]
    public void ReshuffleRequestedMidCascadeWaitsForRest()
    {
        var s = TestBoards.Sim(TestBoards.Full("RRR"));
        s.Tick(0.01f);
        s.Reshuffle();
        s.Tick(0.01f);
        Assert.False(s.Reshuffling);
        for (int i = 0; i < 1000 && !s.Reshuffling; i++) s.Tick(0.01f);
        Assert.IsType<ReshuffleStarted>(s.Events.Last());
        FinishReshuffle(s);
    }

    [Fact]
    public void ReshuffleRequestedDuringAReshuffleIsIgnored()
    {
        var s = TestBoards.Sim(TestBoards.Dead());
        s.Tick(0.01f);
        s.Reshuffle();
        FinishReshuffle(s);
        Assert.Empty(Collect(s, 1f));
    }

    [Fact]
    public void ReshuffleSlidesPiecesFromWhereTheyWere()
    {
        var b = TestBoards.Dead();
        var s = TestBoards.Sim(b);
        Dictionary<Piece, Vector2> Drawn() => (from r in Enumerable.Range(0, TestBoards.Size) from c in Enumerable.Range(0, TestBoards.Size)
            select (P: b[r, c]!, At: new Vector2(c, r))).ToDictionary(x => x.P, x => x.At + x.P.Offset);
        var start = Drawn();
        s.Tick(0.01f);
        while (b[0, 0]!.Offset == Vector2.Zero && TestBoards.Pieces(b).All(p => p!.Offset == Vector2.Zero))
        {
            Assert.True(s.Reshuffling);
            Assert.Equal(start, Drawn());
            s.Tick(0.01f);
        }
        Assert.Equal(start, Drawn()); // in new cells, drawn at the old ones
        Assert.All(start.Keys, p => Assert.Equal(0, p.Progress));
        var full = start.Keys.ToDictionary(p => p, p => p.Offset);
        float progress = 0;
        for (s.Tick(0.01f); s.Reshuffling; s.Tick(0.01f))
        {
            float now = b[0, 0]!.Progress;
            Assert.InRange(now, progress + 0.001f, 1);
            Assert.All(full, p =>
            {
                Assert.Equal(now, p.Key.Progress);
                Assert.True(Vector2.Distance(p.Value * (1 - now), p.Key.Offset) < 0.001f);
            });
            progress = now;
        }
        Assert.InRange(progress, 0.95f, 1);
        Assert.True(AllIdle(b));
    }

    [Fact]
    public void ReshuffleBlocksInputAndDestroyAllWaits()
    {
        var b = TestBoards.Dead();
        var s = TestBoards.Sim(b);
        s.Tick(0.01f);
        s.DestroyAll();
        while (s.Reshuffling)
        {
            Assert.False(s.TrySwap(new(0, 0), new(0, 1)));
            Assert.False(s.Place(new(0, 0), TestBoards.Gem, PieceColor.Red));
            s.Tick(0.01f);
            Assert.Empty(s.Events);
        }
        s.Tick(0.01f);
        Assert.Equal(64, CountKilled(s));
        AssertAllDyingThenRefills(s);
    }

    [Fact]
    public void ReshuffleWithZeroTimesEndsAtOnce()
    {
        var s = new Simulation(TestBoards.Dead(), new Random(1), Cfg with { ReshuffleTextTime = 0, ReshuffleSlideTime = 0 }, TestBoards.Types, TestBoards.Plain.Spawn);
        for (int i = 0; i < 3; i++) s.Tick(0); // start, new cells, end
        Assert.True(AllIdle(s.Board));
        Assert.All(TestBoards.Pieces(s.Board), p => Assert.Equal(Vector2.Zero, p!.Offset));
    }

    [Fact]
    public void MovesAreSearchedOnceAtRestAndAgainAfterPlace()
    {
        var row1 = "RGBYRGBY"; var row2 = "BYRGBYRG";
        var b = TestBoards.Parse(row1, row1, "BRRGBYRG", row2, row1, row1, row2, row2); // dead but for the red at (2, 1)
        var s = TestBoards.Sim(b);
        s.Tick(0.01f);
        Assert.Empty(s.Events);
        b[2, 1]!.Color = PieceColor.Yellow; // behind the simulation's back: not noticed
        s.Tick(0.01f);
        Assert.Empty(s.Events);
        Assert.True(s.Place(new(2, 1), TestBoards.Gem, PieceColor.Yellow));
        s.Tick(0.01f);
        Assert.Equal([new ReshuffleStarted(false)], s.Events);
    }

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
        var s = TestBoards.Sim(b);
        s.DestroyAll();
        Assert.True(AllIdle(b));
        s.Tick(0.01f);
        Assert.Equal(64, CountKilled(s));
        Assert.All(s.Events.OfType<Killed>(), k => Assert.Equal(1, k.Chain));
        Assert.All(s.Events.OfType<Killed>(), k => Assert.Equal(b[k.Cell]!.Color, k.Color));
        Assert.Equal([new Fired(new(3, 3), Effect.Bomb, PieceColor.Red), new Fired(new(6, 6), Effect.LineH, PieceColor.Blue)], s.Events.OfType<Fired>());
        Assert.Equal(2, s.Destroyers.Count);
        AssertAllDyingThenRefills(s);
    }

    [Fact]
    public void DestroyAllMidSwap()
    {
        var s = TestBoards.Sim(TestBoards.Full("RRG", "BBR"));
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
        var s = TestBoards.Sim(b);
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
        var s = TestBoards.Sim(b);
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
        var s = TestBoards.Sim(TestBoards.Full("RRR"));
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
        var s = TestBoards.Sim(b);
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
        Assert.True(TestBoards.Sim(b).Place(new(0, 0), cover, null));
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
        Refused(TestBoards.Sim(TestBoards.Parse("r")), PieceState.Falling);
        var swapping = TestBoards.Sim(TestBoards.Full("RGB"));
        swapping.TrySwap(new(0, 0), new(0, 1));
        Refused(swapping, PieceState.Swapping);
        var dying = TestBoards.Sim(TestBoards.Full("RRR"));
        dying.Tick(0.01f);
        Refused(dying, PieceState.Dying);
        Assert.False(dying.Place(new(-1, 0), TestBoards.Gem, PieceColor.Blue));
        Assert.False(dying.Place(new(0, TestBoards.Size), TestBoards.Gem, PieceColor.Blue));
    }

    [Fact]
    public void PlacedPieceCompletingARunMatches()
    {
        var b = TestBoards.Full("RRG");
        var s = TestBoards.Sim(b);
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
        var s = TestBoards.Sim(b);
        Assert.True(s.Place(new(0, 2), TestBoards.Bomb, PieceColor.Red));
        s.Tick(0.01f);
        Assert.Contains(new Fired(new(0, 2), Effect.Bomb, PieceColor.Red), s.Events);
        Run(s, Cfg.BombDelay + 0.01f);
        Assert.Equal(PieceState.Dying, near.State);
    }
}
