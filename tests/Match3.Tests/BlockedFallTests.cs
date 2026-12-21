using System.Numerics;
using Match3.Core;

namespace Match3.Tests;

// Falling, sliding, growing in place and reshuffling around blockers (docs/plans/mechanics.md).
public class BlockedFallTests
{
    static readonly GameConfig Cfg = new();
    const float Dt = 0.01f;


    internal static Piece Put(Board b, PieceType type, int r, int c) => b[new Cell(r, c), type.Layer] = new Piece(type);

    static void Run(Simulation s, float seconds)
    {
        for (float t = 0; t < seconds; t += Dt) s.Tick(Dt);
    }

    static bool AtRest(Board b) =>
        b.Cells.All(c => b[c] != null && Enum.GetValues<Layer>().All(l => b[c, l] is null or { State: PieceState.Idle }));

    // Ticks until the board is still, checking every tick.
    internal static void Settle(Simulation s, float limit = 60)
    {
        for (float t = 0; t < limit; t += Dt)
        {
            Step(s, Dt);
            if (AtRest(s.Board) && s.AllIdle()) return;
        }
        Assert.Fail("board never settled");
    }

    // Ice on any of its cells holds a large piece.
    static bool IsFixed(Board b, Cell c) => b.IsHeld(c) || b[c] is { Type.CanFall: false }
        || (b[c] is { Type.IsLarge: true } p && p.Type.CellsFrom(b.Origin(c, Layer.Main)).Any(b.IsHeld));

    // The cells pieces can get to from the top: straight down, or diagonally unless they would pass between two fixed corners.
    static HashSet<Cell> Reachable(Board b, HashSet<Cell> closed)
    {
        bool Open(Cell c) => b.InBounds(c) && !closed.Contains(c);
        var found = new HashSet<Cell>();
        var next = new Stack<Cell>(b.Cells.Where(c => c.Row == 0 && Open(c)));
        while (next.TryPop(out var at))
        {
            if (!found.Add(at)) continue;
            var down = at with { Row = at.Row + 1 };
            if (!Open(down)) continue;
            foreach (int d in new[] { -1, 0, 1 })
                if (Open(down with { Col = at.Col + d })) next.Push(down with { Col = at.Col + d });
        }
        return found;
    }

    // Pieces drawn in the same column, also the one a slider is leaving, never overlap. Only at a corner may a slider
    // pass over what it slides around: what stands above its new cell, and what it rested on in its old column.
    static void NoOverlaps(Board b)
    {
        var drawn = new List<(Cell At, float Y, Piece P)>[b.Size];
        for (int c = 0; c < b.Size; c++) drawn[c] = [];
        foreach (var at in b.Cells)
        {
            if (b[at] is not { State: not PieceState.Swapping } p) continue;
            drawn[at.Col].Add((at, at.Row + p.Offset.Y, p));
            if (p.Offset.X == 0) continue;
            Assert.Equal(-p.Offset.Y, Math.Abs(p.Offset.X));
            drawn[at.Col + Math.Sign(p.Offset.X)].Add((at, at.Row + p.Offset.Y, p));
        }
        bool Corner((Cell At, float Y, Piece P) s, (Cell At, float Y, Piece P) o, int col) => s.P.Offset.X != 0
            && (s.At.Col == col ? o.At == s.At with { Row = s.At.Row - 1 } && o.P.Offset == Vector2.Zero : o.Y >= s.At.Row);
        for (int c = 0; c < b.Size; c++)
            foreach (var x in drawn[c])
                foreach (var y in drawn[c])
                    if (x.P != y.P && Math.Abs(x.Y - y.Y) <= 0.999f && !Corner(x, y, c) && !Corner(y, x, c))
                        Assert.Fail($"{x.At} drawn in row {x.Y} overlaps {y.At} in row {y.Y}");
    }

    // Fixed pieces, and large ones that do not fall now.
    static bool IsClosed(Board b, Cell c) => b[c] is { State: not PieceState.Dying } p && (!p.Type.CanFall || (p.Type.IsLarge && (p.State != PieceState.Falling || IsFixed(b, c))))
        || b[c, Layer.Cover] is { Type.CanBlock: true, State: not PieceState.Dying };

    // One tick: no overlaps, no early landings, fixed pieces stand still, and pieces grow only where none can ever get to.
    internal static void Step(Simulation s, float dt)
    {
        var b = s.Board;
        var still = b.Cells.Where(c => b[c] is { State: not (PieceState.Dying or PieceState.Falling) } && IsFixed(b, c)).ToDictionary(c => c, c => b[c]!);
        var growing = TestBoards.Pieces(b).Where(p => p?.State == PieceState.Growing).ToHashSet();
        var closed = b.Cells.Where(c => IsClosed(b, c)).ToDictionary(c => c, c => b[c]);
        s.Tick(dt);
        foreach (var (c, p) in still)
            if (IsFixed(b, c)) Assert.True(b[c] == p && p.Offset == Vector2.Zero, $"the piece fixed at {c} moved");
        foreach (var e in s.Events.OfType<Landed>())
        {
            var type = b[e.Cell]!.Type;
            Assert.Equal(e.Cell, b.Origin(e.Cell, Layer.Main));
            var under = Enumerable.Range(e.Cell.Col, type.Width).Select(col => new Cell(e.Cell.Row + type.Height, col));
            Assert.False(under.All(c => b.InBounds(c) && (b[c] is { State: PieceState.Falling } || (b[c] == null && !b.IsHeld(c)))), $"{e.Cell} landed early");
        }
        Assert.DoesNotContain(TestBoards.Pieces(b), p => p is { Type.IsLarge: true } && p.Offset.X != 0);
        // What fell in this tick was not in the way of anything.
        HashSet<Cell>? reachable = null;
        HashSet<Cell> Reached() => reachable ??= Reachable(b, [.. closed.Where(c => c.Value is not { State: PieceState.Falling, Type.CanFall: true } p || !p.Type.IsLarge || IsFixed(b, c.Key)).Select(c => c.Key)]);
        var drops = s.Events.OfType<Dropped>().Select(d => d.Cell).ToHashSet();
        foreach (var c in b.Cells)
            if (b[c] is { State: PieceState.Growing, Type.CanFall: true } p && !growing.Contains(p) && !drops.Contains(c)) // not slime
                Assert.False(Reached().Contains(c), $"{c} grew where a piece could come");
        TestBoards.AssertWhole(b);
        if (!s.Reshuffling) NoOverlaps(b); // its pieces cross on purpose
    }

    // Bottom rows of a board of stones: B = box, I = stone under ice, . = empty.
    internal static Board Stones(params string[] rows)
    {
        var b = new Board(TestBoards.Size);
        foreach (var c in b.Cells)
        {
            int i = c.Row - (b.Size - rows.Length);
            char ch = i < 0 ? 'S' : rows[i][c.Col];
            if (ch != '.') Put(b, ch == 'B' ? TestBoards.Box : TestBoards.Stone, c.Row, c.Col);
            if (ch == 'I') Put(b, TestBoards.Ice, c.Row, c.Col);
        }
        return b;
    }

    [Theory]
    [InlineData("gem")]
    [InlineData("stone")]
    public void GapUnderABoxIsFilledFromTheSide(string type)
    {
        var b = Stones("BSSSSSSS",
                       ".SSSSSSS");
        Piece slider = Put(b, TestBoards.Types[type], 6, 1), above = b[5, 1]!, top = b[0, 1]!;
        var s = TestBoards.Sim(b);
        Step(s, Dt);
        Assert.Same(slider, b[7, 0]);
        Assert.Equal(PieceState.Falling, slider.State);
        Assert.InRange(slider.Offset.X, 0.9f, 0.999f);
        Assert.Equal(-slider.Offset.X, slider.Offset.Y);
        Settle(s);
        Assert.Same(slider, b[7, 0]);
        Assert.Same(above, b[6, 1]); // its old column refills from the top
        Assert.Same(top, b[1, 1]);
        Assert.Same(TestBoards.Gem, b[0, 1]!.Type);
    }

    [Fact]
    public void BothSidesTakeTurns()
    {
        var b = Stones("SSSBSSSS",
                       "SSS.SSSS");
        var s = TestBoards.Sim(b);
        foreach (int from in new[] { 2, 4, 2, 4 })
        {
            b[7, 3] = null;
            Piece slider = b[6, from]!;
            Settle(s);
            Assert.Same(slider, b[7, 3]);
        }
    }

    [Fact]
    public void SeveralGapsFillOneByOneAndLandOnlyAtTheBottom()
    {
        var b = Stones("BSSSSSSS",
                       ".SSSSSSS",
                       ".SSSSSSS",
                       ".SSSSSSS");
        Piece first = b[4, 1]!;
        var s = TestBoards.Sim(b);
        var landed = new List<Cell>();
        for (int i = 0; i < 300; i++)
        {
            Step(s, Dt);
            Assert.DoesNotContain(TestBoards.Pieces(b), p => p?.State == PieceState.Growing);
            landed.AddRange(s.Events.OfType<Landed>().Select(e => e.Cell).Where(c => c.Col == 0));
        }
        Assert.Same(first, b[7, 0]);
        Assert.Equal([new(7, 0), new(6, 0), new(5, 0)], landed);
    }

    [Fact]
    public void SlidesChainDownAStaircase()
    {
        var b = Stones("SBBBBBBB",
                       "SSBBBBBB",
                       "SSSBBBBB",
                       "SSS.BBBB"); // only slides get there
        Piece[] steps = [b[6, 2]!, b[5, 1]!, b[4, 0]!];
        var s = TestBoards.Sim(b);
        Step(s, Dt);
        Assert.Equal<Piece?>(steps, [b[7, 3], b[6, 2], b[5, 1]]);
        Assert.All(steps, p => Assert.True(p.Offset.X < 0));
        for (int i = 0; i < 300; i++)
        {
            Step(s, Dt);
            Assert.DoesNotContain(TestBoards.Pieces(b), p => p?.State == PieceState.Growing);
        }
        Assert.Equal<Piece?>(steps, [b[7, 3], b[6, 2], b[5, 1]]);
        Assert.DoesNotContain(null, TestBoards.Pieces(b));
    }

    [Theory]
    [InlineData("SBSSSSSS", "B.BSSSSS")] // between two corners
    [InlineData("IBISSSSS", "S.SSSSSS")] // held
    [InlineData("SBISSSSS", "B.SSSSSS")]
    public void NothingSlidesBetweenCornersOrFromUnderIce(params string[] rows)
    {
        var b = Stones(rows);
        Piece left = b[6, 0]!, right = b[6, 2]!;
        var s = TestBoards.Sim(b);
        Step(s, Dt);
        Assert.Equal(PieceState.Growing, b[7, 1]!.State);
        Settle(s);
        Assert.Same(left, b[6, 0]);
        Assert.Same(right, b[6, 2]);
    }

    // The ice breaks while another piece slides in under it.
    [Fact]
    public void AFreedPieceWaitsForTheSliderUnderIt()
    {
        var b = Stones("BBISSSSS",
                       "SS.SSSSS");
        Piece freed = b[6, 2]!;
        var s = TestBoards.Sim(b);
        Step(s, Dt);
        Assert.NotEqual(0, b[7, 2]!.Offset.X);
        b[new Cell(6, 2), Layer.Cover] = null;
        b[7, 1] = null;
        Settle(s); // no overlaps
        Assert.Same(freed, b[7, 1]);
    }

    [Fact]
    public void ACornerOnOneSideLeavesTheOther()
    {
        var b = Stones("SBSSSSSS",
                       "B.SSSSSS");
        var s = TestBoards.Sim(b);
        for (int i = 0; i < 2; i++)
        {
            b[7, 1] = null;
            Piece slider = b[6, 2]!;
            Settle(s);
            Assert.Same(slider, b[7, 1]);
        }
    }

    // A destroyer along the row the slider leaves or enters hits it only while it is drawn there, and it dies on the spot.
    [Theory]
    [InlineData(6, 1)]
    [InlineData(7, 0)]
    public void DestroyerHitsASliderWhereItIsDrawn(int row, int col)
    {
        int hits = 0;
        for (int delay = 0; delay < 40; delay++)
        {
            var b = Stones("BSSSSSSS",
                           "SSSSSSSS");
            for (int c = 3; c < 6; c++) b[row, c] = new Piece(c == 5 ? TestBoards.LineH : TestBoards.Gem, PieceColor.Red);
            Piece slider = b[6, 1]!;
            var s = TestBoards.Sim(b);
            for (int i = 0; i < 100 && slider.State != PieceState.Dying; i++)
            {
                if (i == delay) b[7, 0] = null;
                var before = slider.Offset;
                Step(s, Dt);
                if (slider.State != PieceState.Dying || slider.Offset.X == 0) continue;
                hits++;
                Assert.Contains(new Killed(new(row, col), TestBoards.Stone, null, 1), s.Events);
                Assert.Equal(before, slider.Offset);
                Assert.Equal(row == 6, slider.Offset.X > 0.5f);
            }
            Settle(s);
        }
        Assert.True(hits > 3);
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
            var s = new Simulation(b, rng, Cfg, TestBoards.Types, TestBoards.Plain.Spawn);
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

    // Everything so far on one board, with the limit switched in the middle. The board always rests between two turns.
    [Theory]
    [InlineData(0, 0.03), InlineData(1, 0.03), InlineData(3, 0.08)]
    public void SeededGamesWithPiecesThatActKeepTheRules(int seed, double density)
    {
        var rng = new Random(seed);
        int acts = 0, collected = 0, rests = 0;
        for (int game = 0; game < 4; game++)
        {
            var b = GeneratorTests.Layout(rng, density, TestBoards.Box, TestBoards.Stone, TestBoards.Ice, TestBoards.Jelly, TestBoards.Slime, TestBoards.Cherry, TestBoards.Chameleon);
            try { Generator.Fill(b, rng, Cfg, TestBoards.Gem); }
            catch (InvalidOperationException) { continue; } // no move fits
            var s = new Simulation(b, rng, Cfg, TestBoards.Types, [(TestBoards.Gem, 10), (TestBoards.Chameleon, 2), (TestBoards.Cherry, 1), (TestBoards.Stone, 1)]);
            for (int tick = 1; tick < 40 * 60; tick++)
            {
                if (tick % (10 * 60) == 0) s.Limit = s.Limit == Limit.Time ? Limit.Moves : Limit.Time;
                if (tick % 100 == 0) SimulationTests.SwapRandomMatch(s, rng);
                var busy = b.Cells.Where(c => b[c] is { State: not PieceState.Idle } || b.IsHeld(c)).ToDictionary(c => c, c => (b[c], b[c]?.Color));
                Step(s, 1 / 60f);
                foreach (var e in s.Events.OfType<Spread>()) Assert.True(e.Eaten.State == PieceState.Idle && !b.IsHeld(e.To) && !b.IsHeld(e.From));
                foreach (var (c, (p, color)) in busy) if (p != null && b.IsHeld(c) && b[c] == p) Assert.Equal(color, p.Color);
                acts += s.Events.Count(e => e is Spread or Recolored);
                collected += s.Events.Count(e => e is Collected);
                if (s.AllIdle()) rests++;
                Assert.DoesNotContain(s.AllIdle() ? b.Cells : [], c => c.Row == b.Size - 1 && b[c]!.Type.Collect && !b.IsHeld(c));
            }
            Settle(s);
            for (int i = 0; i < 3; i++) Step(s, Dt);
            Assert.True(Matcher.FindMove(b) != null || s.IsStuck || s.Reshuffling || !AtRest(b));
        }
        Assert.True(acts > 20 && collected > 0 && rests > 500, $"{acts} acts, {collected} collected, {rests} rests");
    }

    // Every piece and rule at once, as in a level with squares and drops.
    [Theory]
    [InlineData(0, 0.02), InlineData(1, 0.02), InlineData(3, 0.05), InlineData(4, 0.05)]
    public void SeededGamesWithNewBonusesKeepTheRules(int seed, double density)
    {
        var rng = new Random(seed);
        var seen = new HashSet<string>();
        PieceType[] types = [.. TestBoards.Types.Values.Where(t => t != TestBoards.Gem)];
        for (int game = 0; game < 4; game++)
        {
            var b = TestBoards.WithSquares(GeneratorTests.Layout(rng, density, types));
            try { Generator.Fill(b, rng, Cfg, TestBoards.Gem); }
            catch (InvalidOperationException) { continue; } // no move fits
            Assert.Empty(Matcher.FindRuns(b));
            var s = new Simulation(b, rng, Cfg, TestBoards.Types, [(TestBoards.Gem, 20), (TestBoards.Chameleon, 1), (TestBoards.Cherry, 1), (TestBoards.Stone, 1)]) { Wanted = t => t.Id is "jelly" or "ice" };
            float busy = 0;
            for (int tick = 1; tick < 30 * 60; tick++)
            {
                if (tick % 60 == 0)
                {
                    var at = new Cell(rng.Next(b.Size), rng.Next(b.Size));
                    if (b[at]?.Type.HasColor == true) s.Place(at, TestBoards.Types[Cfg.Drops[rng.Next(3)]], b[at]!.Color);
                }
                if (tick % 60 == 30 && Matcher.FindMove(b) is var (x, y)) s.TrySwap(x, y);
                if (tick % 45 == 0) SimulationTests.SwapRandomMatch(s, rng);
                int flying = s.Flyers.Count;
                Step(s, 1 / 60f);
                foreach (var e in s.Events)
                    if (e is Painted or Zapped or Dropped) seen.Add(e.GetType().Name);
                    else if (e is Matched { Groups: var groups } && groups.Exists(g => g.Cells.Count == 4)) seen.Add("4");
                if (flying > s.Flyers.Count) seen.Add("flown");
                Assert.All(TestBoards.Pieces(b).OfType<Piece>(), p => Assert.Equal(p.Type.HasColor, p.Color != null));
                // Chameleons change after a tick's matches, so a match they make waits for the next tick, and no longer.
                if (s.AllIdle() && !s.Events.Exists(e => e is Recolored)) Assert.Empty(Matcher.FindRuns(b));
                busy = s.AllIdle() ? 0 : busy + 1 / 60f;
                Assert.InRange(busy, 0, 25);
            }
            Settle(s);
        }
        Assert.Equal(["4", "Dropped", "Painted", "Zapped", "flown"], seen.Order(StringComparer.Ordinal));
    }

    // Large pieces of three sizes in every place, pieces put over and beside them, and everything else a level can have.
    [Theory]
    [InlineData(0, 0.01), InlineData(1, 0.02), InlineData(2, 0.04)]
    public void SeededGamesWithLargePiecesKeepTheRules(int seed, double density)
    {
        var rng = new Random(seed);
        PieceType cake = TestBoards.Cake with { Hp = 3 }, tall = cake with { Id = "tall", Symbol = 't', Width = 1, Height = 3 }, wide = cake with { Id = "wide", Symbol = 'w', Width = 3, Height = 2 },
            wafer = TestBoards.Wafer, high = wafer with { Id = "high", Symbol = 'h', Width = 1, Height = 2 }, square = wafer with { Id = "square", Symbol = 'q', Height = 2 }, plank = wafer with { Id = "plank", Symbol = 'p', Width = 3 };
        var all = new Dictionary<string, PieceType>(TestBoards.Types) { ["cake"] = cake, ["tall"] = tall, ["wide"] = wide, ["high"] = high, ["square"] = square, ["plank"] = plank };
        PieceType[] large = [cake, tall, wide, wafer, high, square, plank], types = [.. all.Values.Where(t => t != TestBoards.Gem)];
        int placed = 0, refused = 0, killed = 0, fell = 0, games = 0;
        for (int game = 0; game < 4; game++)
        {
            var b = TestBoards.WithSquares(GeneratorTests.Layout(rng, density, types));
            try { Generator.Fill(b, rng, Cfg, TestBoards.Gem); }
            catch (InvalidOperationException) { continue; } // no move fits
            games++;
            TestBoards.AssertWhole(b);
            var s = new Simulation(b, rng, Cfg, all, [(TestBoards.Gem, 20), (TestBoards.Chameleon, 1), (TestBoards.Cherry, 1), (TestBoards.Stone, 1)]) { Wanted = t => t.IsLarge };
            for (int tick = 1; tick < 25 * 60; tick++)
            {
                if (tick % 50 == 0)
                {
                    var at = new Cell(rng.Next(b.Size), rng.Next(b.Size));
                    var type = rng.Next(3) == 0 ? large[rng.Next(large.Length)] : types[rng.Next(types.Length)];
                    if (type.Layer == Layer.Cover && b[at]?.State != PieceState.Idle) continue; // would hold a piece in mid-air
                    if (s.Place(at, type, PieceColor.Red)) placed++; else refused++;
                }
                if (tick % 45 == 0) SimulationTests.SwapRandomMatch(s, rng);
                var dying = Enum.GetValues<Layer>().SelectMany(b.Pieces).Where(p => p.Piece.State == PieceState.Dying).ToList();
                Step(s, 1 / 60f);
                Assert.Equal(dying.Where(p => b[p.At, p.Piece.Type.Layer] != p.Piece).Select(p => p.At).Order(Comparer<Cell>.Create((x, y) => (x.Row, x.Col).CompareTo((y.Row, y.Col)))),
                    s.Events.OfType<Destroyed>().Select(d => d.Cell).Order(Comparer<Cell>.Create((x, y) => (x.Row, x.Col).CompareTo((y.Row, y.Col)))));
                killed += s.Events.Count(e => e is Killed { Type.IsLarge: true });
                Assert.Equal(s.Events.OfType<Damaged>().Count(d => d.Type.IsLarge), s.Events.OfType<Damaged>().Count(d => d.Type.IsLarge && (d.Type.CanFall || b.Origin(d.Cell, Layer.Main) == d.Cell)));
                fell += s.Events.OfType<Landed>().Count(l => b[l.Cell]!.Type.IsLarge);
            }
            Settle(s, 30);
        }
        Assert.True(games == 0 || (fell > 3 && placed > 20 && refused > 0 && killed > 3), $"{fell} fell, {placed} placed, {refused} refused, {killed} killed in {games} games");
    }

    [Theory]
    [InlineData("box")]
    [InlineData("ice")]
    public void GapUnderAFullRowOfBlockersGrowsInPlace(string type)
    {
        var b = TestBoards.Full();
        for (int c = 1; c < b.Size; c++) Put(b, TestBoards.Types[type], 3, c);
        var blocker = Put(b, TestBoards.Types[type], 3, 0);
        Piece held = b[3, 0]!, above = b[2, 0]!, low = b[4, 0]!;
        b[6, 0] = b[7, 0] = null;
        var s = TestBoards.Sim(b);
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
        var s = TestBoards.Sim(b);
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
        var s = TestBoards.Sim(b);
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
        var s = TestBoards.Sim(b);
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
        var s = TestBoards.Sim(b);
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
            var s = new Simulation(b, new Random(seed), Cfg, TestBoards.Types, TestBoards.Plain.Spawn);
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
        var s = TestBoards.Sim(b);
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
        var g = new GameSession(Cfg, TestBoards.Sim(b), TestBoards.Plain);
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
