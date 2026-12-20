using System.Numerics;
using Match3.Core;

namespace Match3.Tests;

// Falling, growing in place and reshuffling around blockers (docs/plans/mechanics.md, step 3).
public class BlockedFallTests
{
    static readonly GameConfig Cfg = new();
    const float Dt = 0.01f;

    static Simulation Sim(Board b) => new(b, new Random(1), Cfg, TestBoards.Types);

    static Piece Put(Board b, PieceType type, int r, int c) => b[new Cell(r, c), type.Layer] = new Piece(type);

    static void Run(Simulation s, float seconds)
    {
        for (float t = 0; t < seconds; t += Dt) s.Tick(Dt);
    }

    static bool AtRest(Board b) =>
        b.Cells.All(c => b[c] != null && Enum.GetValues<Layer>().All(l => b[c, l] is null or { State: PieceState.Idle }));

    // Ticks until the board is still, checking every tick.
    static void Settle(Simulation s)
    {
        for (float t = 0; t < 60; t += Dt)
        {
            Step(s, Dt);
            if (AtRest(s.Board) && s.Destroyers.Count == 0) return;
        }
        Assert.Fail("board never settled");
    }

    static bool IsFixed(Board b, Cell c) => b.IsHeld(c) || b[c] is { Type.CanFall: false };

    // One tick: no overlaps, no early landings, fixed pieces stand still, and pieces grow only under something fixed.
    static void Step(Simulation s, float dt)
    {
        var b = s.Board;
        var still = b.Cells.Where(c => b[c] is { State: not PieceState.Dying } && IsFixed(b, c)).ToDictionary(c => c, c => b[c]!);
        var growing = TestBoards.Pieces(b).Where(p => p?.State == PieceState.Growing).ToHashSet();
        s.Tick(dt);
        foreach (var (c, p) in still)
            if (IsFixed(b, c)) Assert.True(b[c] == p && p.Offset == Vector2.Zero, $"the piece fixed at {c} moved");
        foreach (var e in s.Events.OfType<Landed>())
            Assert.False(e.Cell.Row + 1 < b.Size && b[e.Cell.Row + 1, e.Cell.Col] is { State: PieceState.Falling }, $"{e.Cell} landed early");
        foreach (var c in b.Cells)
            if (b[c] is { State: PieceState.Growing } p && !growing.Contains(p))
                Assert.True(Enumerable.Range(0, c.Row + 1).Any(r => IsFixed(b, new(r, c.Col))), $"{c} grew under an open sky");
        if (s.Reshuffling) return; // its pieces cross on purpose
        for (int c = 0; c < b.Size; c++)
        {
            float above = float.MinValue;
            for (int r = 0; r < b.Size; r++)
            {
                if (b[r, c] is not { State: not PieceState.Swapping } p) continue;
                float y = r + p.Offset.Y;
                Assert.True(y - above > 0.999f, $"({r}, {c}) is drawn {y - above} below the piece above");
                above = y;
            }
        }
    }

    [Theory]
    [InlineData(0, 0.05), InlineData(1, 0.05), InlineData(2, 0.05)]
    [InlineData(3, 0.15), InlineData(4, 0.15), InlineData(5, 0.15)]
    [InlineData(6, 0.3), InlineData(7, 0.3), InlineData(8, 0.3)]
    public void SeededGamesNeverOverlapAndAlwaysRest(int seed, double density)
    {
        var rng = new Random(seed);
        for (int game = 0; game < 4; game++)
        {
            var b = GeneratorTests.Layout(rng, density);
            try { Generator.Fill(b, rng, Cfg, TestBoards.Gem); }
            catch (InvalidOperationException) { continue; } // no move fits
            var s = new Simulation(b, rng, Cfg, TestBoards.Types);
            for (int tick = 1; tick < 15 * 60; tick++)
            {
                if (tick % 20 == 0) SimulationTests.SwapRandomMatch(s, rng);
                if (tick % 100 == 0)
                {
                    var at = new Cell(rng.Next(b.Size), rng.Next(b.Size));
                    if (b[at]?.Type.HasColor == true)
                        s.Place(at, new[] { TestBoards.Bomb, TestBoards.LineH, TestBoards.LineV }[rng.Next(3)], b[at]!.Color);
                }
                Step(s, 1 / 60f);
            }
            Settle(s);
            Assert.True(Matcher.FindMove(b) != null || s.IsStuck || s.Reshuffling || s.Events.OfType<ReshuffleStarted>().Any());
        }
    }

    [Theory]
    [InlineData("box")]
    [InlineData("ice")]
    public void GapUnderABlockerGrowsInPlace(string type)
    {
        var b = TestBoards.Full();
        var blocker = Put(b, TestBoards.Types[type], 3, 0);
        Piece held = b[3, 0]!, above = b[2, 0]!, low = b[4, 0]!;
        b[6, 0] = b[7, 0] = null;
        var s = Sim(b);
        s.Tick(Dt);
        Assert.Same(low, b[6, 0]); // it and the one below fall first
        Assert.Null(b[4, 0]);      // the gap waits until they are out of it
        for (int i = 0; b[4, 0] == null && i < 100; i++) Step(s, Dt);
        Assert.Equal((PieceState.Growing, PieceState.Growing), (b[4, 0]!.State, b[5, 0]!.State));
        Assert.Equal(Vector2.Zero, b[4, 0]!.Offset);
        Assert.False(s.TrySwap(new(4, 0), new(4, 1)));
        Piece grown = b[4, 0]!;
        for (float t = 0; t < Cfg.GrowTime + Dt; t += Dt)
        {
            Step(s, Dt);
            Assert.DoesNotContain(s.Events, e => e is Landed);
        }
        Assert.Equal(0, grown.Progress);
        Assert.NotEqual(PieceState.Growing, grown.State);
        Assert.Same(blocker, b[new Cell(3, 0), blocker.Type.Layer]);
        Assert.Same(held, b[3, 0]);
        Assert.Same(above, b[2, 0]);
    }

    [Fact]
    public void GrowingPiecesDoNotMatchUntilGrown()
    {
        var b = TestBoards.Full();
        for (int c = 0; c < 3; c++) b[7, c] = new Piece(TestBoards.Gem, PieceColor.Red) { State = PieceState.Growing };
        var s = Sim(b);
        Run(s, Cfg.GrowTime - 2 * Dt);
        Assert.Equal(PieceState.Growing, b[7, 0]!.State);
        Run(s, 3 * Dt);
        Assert.Equal(PieceState.Dying, b[7, 0]!.State);
    }

    [Theory]
    [InlineData(PieceState.Dying, false)]
    [InlineData(PieceState.Dying, true)] // the ice on it is breaking
    [InlineData(PieceState.Growing, false)]
    public void GapUnderAPieceStuckForNowDoesNotGrow(PieceState state, bool iced)
    {
        var b = TestBoards.Full();
        b[7, 0] = null;
        Piece top = b[0, 0]!;
        (iced ? Put(b, TestBoards.Ice, 6, 0) : b[6, 0]!).State = state;
        var s = Sim(b);
        for (int i = 0; i < 1000 && b[7, 0] == null; i++) Step(s, Dt);
        Assert.Equal(PieceState.Falling, b[7, 0]!.State);
        Settle(s);
        Assert.Contains(top, TestBoards.Pieces(b));
    }

    [Theory]
    [InlineData(PieceState.Idle)]
    [InlineData(PieceState.Dying)]
    public void EmptyCellUnderACoverFills(PieceState cover)
    {
        var b = TestBoards.Full();
        Put(b, TestBoards.Ice, 3, 0).State = cover;
        b[3, 0] = b[4, 0] = null; // as when a box under ice is broken
        Piece above = b[2, 0]!;
        var s = Sim(b);
        Step(s, Dt);
        Assert.Equal(cover == PieceState.Idle ? PieceState.Growing : null, b[3, 0]?.State);
        Assert.Same(above, b[2, 0]); // nothing falls in while the cover is there
        Settle(s);
    }

    [Fact]
    public void BreakingABoxLetsTheColumnFall()
    {
        var b = TestBoards.Full();
        Put(b, TestBoards.Box, 7, 0).State = PieceState.Dying;
        Piece above = b[6, 0]!;
        var s = Sim(b);
        Run(s, Cfg.DeathTime / 2);
        Assert.Same(above, b[6, 0]);
        Settle(s);
        Assert.Same(above, b[7, 0]);
    }

    // Boxes over whole columns or a whole row, and pockets closed on all sides: what is under them is emptied and fills up again.
    [Theory]
    [InlineData("B.B.B.B.")]
    [InlineData("BBBBBBBB")]
    [InlineData("........", "........", "........", "BBBBBBBB")]
    [InlineData("........", ".BBBB...", ".B..B...", ".BBBB...", "......BB", "......B.", "......BB")]
    public void ClosedPlacesFillUp(params string[] rows)
    {
        for (int seed = 0; seed < 10; seed++)
        {
            var b = new Board(TestBoards.Size);
            foreach (var c in b.Cells)
                if (c.Row < rows.Length && rows[c.Row][c.Col] == 'B') Put(b, TestBoards.Box, c.Row, c.Col).Hp = 1000;
            var boxes = b.Cells.Where(c => b[c] != null).ToDictionary(c => c, c => b[c]);
            var s = new Simulation(b, new Random(seed), Cfg, TestBoards.Types);
            Settle(s); // starts with every other cell empty
            Assert.All(boxes, box => Assert.Same(box.Value, b[box.Key]));
            for (int i = 0; i < 300; i++) Step(s, Dt);
            Settle(s);
        }
    }

    [Fact]
    public void ReshuffleLeavesBlockersInPlace()
    {
        var b = TestBoards.Dead();
        foreach (var (type, r, c) in new[] { (TestBoards.Box, 2, 2), (TestBoards.Stone, 7, 5), (TestBoards.Ice, 4, 4), (TestBoards.Jelly, 5, 1) }) Put(b, type, r, c);
        var fixedCells = new Cell[] { new(2, 2), new(7, 5), new(4, 4) };
        var before = fixedCells.Select(c => b[c]).ToList();
        Piece ice = b[new Cell(4, 4), Layer.Cover]!, jelly = b[new Cell(5, 1), Layer.Bottom]!;
        var all = TestBoards.Pieces(b).ToHashSet();
        Assert.Null(Matcher.FindMove(b));
        var s = Sim(b);
        Step(s, Dt);
        Assert.Equal([new ReshuffleStarted(false)], s.Events);
        while (s.Reshuffling)
        {
            Step(s, Dt);
            Assert.Equal(before, fixedCells.Select(c => b[c]));
        }
        Assert.True(AtRest(b));
        Assert.Equal(all, TestBoards.Pieces(b).ToHashSet());
        Assert.Same(ice, b[new Cell(4, 4), Layer.Cover]);
        Assert.Same(jelly, b[new Cell(5, 1), Layer.Bottom]);
        Assert.Null(b[2, 2]!.Color);
        Assert.Null(b[7, 5]!.Color);
        Assert.NotNull(Matcher.FindMove(b));
        Assert.False(s.IsStuck);
    }

    [Fact]
    public void GameEndsOnceWhenNoReshuffleHelps()
    {
        var b = TestBoards.Dead();
        foreach (var c in b.Cells.Where(c => c.Row > 1 || c.Col > 1)) Put(b, TestBoards.Box, c.Row, c.Col);
        var before = TestBoards.Pieces(b).ToList();
        var g = new GameSession(Cfg, Sim(b));
        var log = new GameLog();
        var events = new List<SimEvent>();
        for (float t = 0; t < 3; t += Dt)
        {
            g.Tick(Dt);
            log.Read(g);
            events.AddRange(g.Sim.Events);
        }
        Assert.Equal([new ReshuffleStarted(false), new NoMoves()], events);
        Assert.True(g.IsOver);
        Assert.True(g.TimeLeft > 0);
        Assert.Equal(before, TestBoards.Pieces(b));
        Assert.True(AtRest(b));
        Assert.Equal(2, log.Visible.Count(e => e.Level == LogLevel.Warning));
        for (int i = 0; i < 300; i++) // without a session: no retry either
        {
            g.Sim.Tick(Dt);
            Assert.Empty(g.Sim.Events);
        }
    }
}
