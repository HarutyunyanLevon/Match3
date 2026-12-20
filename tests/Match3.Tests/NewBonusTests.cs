using System.Numerics;
using Match3.Core;

namespace Match3.Tests;

// Butterfly, Paint and Colour ball (docs/plans/mechanics.md, step 9).
public class NewBonusTests
{
    static readonly GameConfig Cfg = new();
    const float Dt = 1f / 240;
    static readonly PieceType Ball = TestBoards.ColorBall, Butterfly = TestBoards.Butterfly, Paint = TestBoards.Paint;

    static Simulation Sim(Board b, int seed = 1, Dictionary<string, PieceType>? types = null) => new(b, new Random(seed), Cfg, types ?? TestBoards.Types, TestBoards.Plain.Spawn);

    static Piece Put(Board b, PieceType type, int r, int c, PieceColor? color = null) => b[new Cell(r, c), type.Layer] = new Piece(type, color);

    static List<SimEvent> Run(Simulation s, float seconds)
    {
        var events = new List<SimEvent>();
        for (float t = 0; t < seconds; t += Dt) { s.Tick(Dt); events.AddRange(s.Events); }
        return events;
    }

    static List<SimEvent> Settle(Simulation s)
    {
        var events = new List<SimEvent>();
        for (int i = 0; i < 240 * 30; i++)
        {
            s.Tick(Dt);
            events.AddRange(s.Events);
            if (s.AllIdle() && !s.Reshuffling) return events;
        }
        Assert.Fail("board never settled");
        return events;
    }

    // 3 reds in the top left corner, the middle one a piece of the type.
    static Board Match(PieceType type)
    {
        var b = TestBoards.Full("RRR");
        Put(b, type, 0, 1, PieceColor.Red);
        return b;
    }

    static Action<Simulation> Wants(params PieceType[] types) => s => s.Wanted = t => types.Any(w => w.Id == t.Id);

    // --- Butterfly ---

    [Theory]
    [InlineData("stone")] // on every layer, and what nothing but a bonus can hit
    [InlineData("box")]
    [InlineData("ice")]
    [InlineData("jelly")]
    public void AButterflyHitsWhatTheGoalNeedsOnce(string id)
    {
        var type = TestBoards.Types[id] with { Hp = 2 };
        for (int seed = 0; seed < 10; seed++)
        {
            var b = Match(Butterfly);
            var goal = Put(b, type, 6, 5);
            if (type.Layer == Layer.Bottom) goal.Hp = 1;
            var s = Sim(b, seed);
            Wants(type)(s);
            s.Tick(Dt);
            Assert.Contains(new Fired(new(0, 1), Effect.Fly, PieceColor.Red), s.Events);
            Assert.Equal(new Vector2(1, 0), Assert.Single(s.Flyers).Pos);
            Assert.False(s.AllIdle());
            float flight = MathF.Sqrt(16 + 36) / Cfg.FlySpeed;
            Assert.DoesNotContain(Run(s, flight - 0.03f), AtGoal);
            var events = Run(s, 0.06f).Where(AtGoal);
            Assert.Empty(s.Flyers);
            if (type.Layer == Layer.Bottom) Assert.Equal(2, events.Count()); // the candy and the jelly
            else Assert.Equal([new Damaged(new(6, 5), type, 1)], events);
        }
        static bool AtGoal(SimEvent e) => e is Damaged { Cell: { Row: 6, Col: 5 } } or Killed { Cell: { Row: 6, Col: 5 } };
    }

    [Fact]
    public void AGoalUnderIceIsReachedThroughTheIce()
    {
        var b = Match(Butterfly);
        Put(b, TestBoards.Stone, 6, 5);
        Put(b, TestBoards.Ice, 6, 5);
        var s = Sim(b);
        Wants(TestBoards.Stone)(s);
        Assert.Equal([new Damaged(new(6, 5), TestBoards.Ice, 1)], Settle(s).OfType<Damaged>());
    }

    [Theory]
    [InlineData("cherry")] // no bonus can hit it
    [InlineData("stone")] // reached: no goal needs it
    public void WithoutAGoalToHitItTakesARandomCandy(string id)
    {
        var targets = new HashSet<Cell>();
        for (int seed = 0; seed < 20; seed++)
        {
            var b = Match(Butterfly);
            Put(b, TestBoards.Types[id], 2, 5);
            var s = Sim(b, seed);
            if (id == "cherry") Wants(TestBoards.Cherry)(s);
            var kill = Settle(s).OfType<Killed>().ElementAt(3);
            Assert.NotNull(kill.Color);
            targets.Add(kill.Cell);
        }
        Assert.InRange(targets.Count, 10, 20);
    }

    [Fact]
    public void TwoButterfliesTakeDifferentTargets()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            var b = Match(Butterfly);
            Put(b, Butterfly, 0, 0, PieceColor.Red);
            foreach (var c in new[] { 4, 6 }) Put(b, TestBoards.Stone, 6, c);
            var s = Sim(b, seed);
            Wants(TestBoards.Stone)(s);
            Assert.Equal([4, 6], Run(s, 1.5f).OfType<Killed>().Where(k => k.Type == TestBoards.Stone).Select(k => k.Cell.Col).Order());
        }
    }

    [Fact]
    public void ALostTargetIsReplacedOnTheWay()
    {
        var b = Match(Butterfly);
        Put(b, TestBoards.Stone, 6, 5);
        var s = Sim(b);
        Wants(TestBoards.Stone, TestBoards.Box)(s);
        Run(s, 0.2f);
        var before = Assert.Single(s.Flyers).Pos;
        b[6, 5] = null;
        Put(b, TestBoards.Box, 7, 0);
        s.Tick(Dt);
        Assert.InRange(Vector2.Distance(before, Assert.Single(s.Flyers).Pos), 0, 2 * Cfg.FlySpeed * Dt); // turns, no jump
        Assert.Contains(new Damaged(new(7, 0), TestBoards.Box, 1), Run(s, 1.5f));
    }

    [Fact]
    public void ItFollowsAFallingTarget()
    {
        var b = Match(Butterfly);
        Put(b, TestBoards.Stone, 1, 6);
        for (int r = 2; r < 8; r++) b[r, 6] = null;
        var s = Sim(b);
        Wants(TestBoards.Stone)(s);
        Assert.Single(Settle(s).OfType<Killed>(), k => k.Type == TestBoards.Stone);
    }

    [Fact]
    public void WithNothingToHitItLeaves()
    {
        var b = new Board(TestBoards.Size);
        foreach (var c in b.Cells) b[c] = new Piece(TestBoards.Cherry with { Collect = false });
        for (int c = 0; c < 3; c++) Put(b, Butterfly, 5, c, PieceColor.Red);
        var s = new Simulation(b, new Random(1), Cfg, TestBoards.Types, [(TestBoards.Cherry with { Collect = false }, 1)]);
        Assert.Equal(3, Settle(s).Count(e => e is Killed));
        Assert.Empty(s.Flyers);
    }

    [Fact]
    public void ItsHitFiresOtherBonuses()
    {
        var b = Match(Butterfly);
        Put(b, TestBoards.Bomb, 6, 5, PieceColor.Blue);
        var s = Sim(b);
        Wants(TestBoards.Bomb)(s);
        Assert.Contains(new Exploded(new(6, 5)), Settle(s));
    }

    // --- Paint ---

    [Fact]
    public void PaintColoursThe3x3AroundIt()
    {
        var b = TestBoards.Full("", "", "", "", "", "", "", "RRR");
        Put(b, Paint, 7, 1, PieceColor.Red);
        Put(b, TestBoards.Stone, 6, 0);
        Put(b, TestBoards.LineV, 6, 2, PieceColor.Green);
        Put(b, TestBoards.Ice, 6, 1);
        var (held, line, far) = (b[6, 1]!.Color, b[6, 2]!, b[6, 3]!.Color);
        var s = Sim(b);
        s.Tick(Dt);
        Assert.Contains(new Fired(new(7, 1), Effect.Paint, PieceColor.Red), s.Events);
        Assert.Equal(PieceColor.Green, line.Color);
        s.Tick(Dt);
        var splash = Assert.Single(s.Events.OfType<Painted>());
        Assert.Equal((new Cell(7, 1), PieceColor.Red), (splash.Cell, splash.Color));
        Assert.Equal([new(6, 2)], splash.Cells); // not the dying ones, the stone or the iced one
        Assert.Equal((held, PieceColor.Red, far), (b[6, 1]!.Color, line.Color, b[6, 3]!.Color));
    }

    [Fact]
    public void FallingCandiesArePaintedToo()
    {
        var b = TestBoards.Full("", "", "", "", "", "", "", "RRR");
        Put(b, Paint, 7, 1, PieceColor.Red);
        b[6, 3] = b[5, 3] = null; // another column: only its drawn place counts
        var falling = b[4, 3]!;
        var s = Sim(b);
        b[7, 3] = null;
        falling.Color = PieceColor.Green;
        s.Tick(Dt);
        Assert.Equal((PieceState.Falling, PieceColor.Green), (falling.State, falling.Color));

        b = TestBoards.Full("", "", "", "", "", "", "RRR");
        Put(b, Paint, 6, 1, PieceColor.Red);
        var near = b[7, 2] = new Piece(TestBoards.Gem, PieceColor.Green) { State = PieceState.Falling, Offset = new(0, -0.3f) };
        s = Sim(b);
        s.Tick(Dt);
        s.Tick(Dt);
        Assert.Equal((PieceState.Falling, PieceColor.Red), (near.State, near.Color));
    }

    [Fact]
    public void PaintMakesMatchesAndNeverChangesAnotherMatchOfTheSameTick()
    {
        var b = TestBoards.Full("RRR", "BBB");
        Put(b, Paint, 0, 1, PieceColor.Red);
        var s = Sim(b);
        s.Tick(Dt);
        Assert.Equal([PieceColor.Red, PieceColor.Blue], s.Events.OfType<Matched>().Single().Groups.Select(g => g.Color!.Value).Order());

        b = TestBoards.Full("", "", "", "", "", "", "GYP", "RRR");
        Put(b, Paint, 7, 1, PieceColor.Red);
        s = Sim(b);
        var matches = Run(s, 3 * Dt).OfType<Matched>().ToList();
        Assert.Equal(2, matches.Count);
        Assert.Equal((PieceColor.Red, 2), (matches[1].Groups.Single().Color!.Value, matches[1].Chain));
    }

    // --- Colour ball ---

    static readonly Cell A = new(3, 3), B = new(3, 4);

    static List<SimEvent> SwapBall(Simulation s)
    {
        Assert.True(s.TrySwap(A, B));
        return Run(s, Cfg.SwapTime + Cfg.ColorTime + 3 * Dt);
    }

    static Cell[] Of(Board b, PieceColor color) => [.. b.Cells.Where(c => b[c]!.Color == color)];

    [Fact]
    public void ASwappedBallDestroysTheColour()
    {
        var b = TestBoards.Full();
        Put(b, Ball, 3, 3);
        Put(b, TestBoards.Bomb, 0, 0, PieceColor.Yellow);
        var partner = Put(b, TestBoards.Gem, 3, 4, PieceColor.Yellow);
        int yellow = Of(b, PieceColor.Yellow).Length;
        var session = new GameSession(Cfg, Sim(b), TestBoards.Plain) { Limit = Limit.Moves };
        Assert.True(session.TrySwap(A, B));
        var events = new List<SimEvent>();
        for (float t = 0; t < Cfg.SwapTime + Cfg.ColorTime + 3 * Dt; t += Dt) { session.Tick(Dt); events.AddRange(session.Sim.Events); }
        Assert.Contains(new Swapped(A, B), events);
        Assert.Equal(Cfg.Moves - 1, session.MovesLeft);
        Assert.Contains(events, e => e is Killed k && k.Type == Ball && k.Cell == B);
        Assert.Equal(yellow, events.Count(e => e is Zapped { Color: PieceColor.Yellow }));
        Assert.DoesNotContain(events, e => e is Zapped { Color: not PieceColor.Yellow });
        Assert.True(events.OfType<Killed>().First(k => k.Color != null).Cell.IsAdjacent(B)); // the nearest go first
        Assert.Equal(PieceState.Dying, partner.State);
        Assert.Contains(new Fired(new(0, 0), Effect.Bomb, PieceColor.Yellow), events);
    }

    [Fact]
    public void IceTakesTheHitOfAColourBall()
    {
        var b = TestBoards.Full();
        Put(b, Ball, 3, 3);
        var iced = Put(b, TestBoards.Gem, 6, 6, b[3, 4]!.Color);
        Put(b, TestBoards.Ice, 6, 6);
        Assert.Equal([new Damaged(new(6, 6), TestBoards.Ice, 1)], SwapBall(Sim(b)).OfType<Damaged>());
        Assert.Same(iced, b[6, 6]);
    }

    [Fact]
    public void TwoBallsClearEveryCandyOnce()
    {
        var b = TestBoards.Full();
        Put(b, Ball, 3, 3);
        Put(b, Ball, 3, 4);
        Put(b, TestBoards.Ice, 6, 6);
        Put(b, TestBoards.Box, 7, 0);
        var candies = TestBoards.Pieces(b).Where(p => p!.Color != null).ToList();
        var s = Sim(b);
        var events = SwapBall(s);
        Assert.Equal(2, events.Count(e => e is Killed k && k.Type == Ball));
        Assert.Equal([new Damaged(new(6, 6), TestBoards.Ice, 1)], events.OfType<Damaged>());
        Assert.Equal(61, events.Count(e => e is Zapped));
        Assert.Single(candies, p => p!.State != PieceState.Dying && TestBoards.Contains(b, p)); // the iced one
        Settle(s);
    }

    [Theory]
    [InlineData("cherry", false)]
    [InlineData("gem", true)]
    [InlineData("color_ball", true)]
    [InlineData("bomb", true)]
    public void ABallNeedsAColour(string other, bool stays)
    {
        var b = TestBoards.Full();
        Put(b, Ball, 3, 3);
        Put(b, TestBoards.Types[other], 3, 4, PieceColor.Red);
        Assert.Equal(stays, Matcher.Fires(b[A]!, b[B]!));
        var s = Sim(b);
        Assert.True(s.TrySwap(A, B));
        var events = Run(s, 2 * Cfg.SwapTime + 3 * Dt);
        Assert.Equal(stays, events.Contains(new Swapped(A, B)));
        Assert.Equal(!stays, events.Contains(new SwappedBack(A, B)));
        if (!stays) Assert.DoesNotContain(events, e => e is Killed);
    }

    [Fact]
    public void ABallHitByABonusTakesAColourOnTheBoard()
    {
        var seen = new HashSet<PieceColor?>();
        for (int seed = 0; seed < 30; seed++)
        {
            var b = TestBoards.Full("RRR"); // the rest is yellow and purple
            Put(b, TestBoards.LineV, 0, 1, PieceColor.Red);
            Put(b, Ball, 4, 1);
            var colors = TestBoards.Pieces(b).Select(p => p!.Color).ToHashSet();
            var zapped = Run(Sim(b, seed), 0.3f + Cfg.ColorTime).OfType<Zapped>().Select(z => z.Color).Distinct();
            seen.Add(Assert.Single(zapped));
            Assert.Contains(seen.Last(), colors);
        }
        Assert.True(seen.Count >= 2);
    }

    [Fact]
    public void ABallAloneMakesAMoveOnlyBesideAFreeColour()
    {
        Board Balls(bool iced)
        {
            var b = TestBoards.Dead();
            Put(b, Ball, 0, 0);
            if (iced) foreach (var (r, c) in new[] { (0, 1), (1, 0) }) Put(b, TestBoards.Ice, r, c);
            return b;
        }
        Assert.Equal((new Cell(0, 0), new Cell(0, 1)), Matcher.FindMove(Balls(false)));
        Assert.Null(Matcher.FindMove(Balls(true)));
    }

    // A reshuffle asked for where only a ball can be swapped finds no other arrangement: the game goes on.
    [Fact]
    public void ABallKeepsTheGameGoing()
    {
        var b = new Board(TestBoards.Size);
        foreach (var c in b.Cells) b[c] = new Piece(TestBoards.Box);
        Put(b, Ball, 0, 0);
        Put(b, TestBoards.Gem, 0, 1, PieceColor.Red);
        var s = Sim(b);
        s.Reshuffle();
        Run(s, Cfg.ReshuffleTextTime + 0.1f);
        Assert.False(s.IsStuck);
        Assert.False(s.Reshuffling);
    }

    // --- fires_on_swap on other pieces ---

    [Theory]
    [InlineData("line_h")]
    [InlineData("bomb")]
    [InlineData("butterfly")]
    [InlineData("paint")]
    public void AnyBonusCanFireOnSwap(string id)
    {
        var types = PieceTypes.With(TestBoards.Types, id, "fires_on_swap", "1");
        var b = TestBoards.Full();
        Put(b, types[id], 3, 3, PieceColor.Red);
        Put(b, types[id], 3, 4, PieceColor.Blue); // both fire
        var s = Sim(b, types: types);
        Assert.True(s.TrySwap(A, B));
        var events = Settle(s);
        Assert.Contains(new Swapped(A, B), events);
        Assert.Equal(2, events.Take(40).Count(e => e is Fired f && f.Effect == types[id].Effect && (f.Cell == A || f.Cell == B)));
    }

    [Fact]
    public void APieceThatFiresOnSwapStillTakesPartInItsMatch()
    {
        var types = PieceTypes.With(TestBoards.Types, "line_h", "fires_on_swap", "1");
        var b = TestBoards.Full("RRG", "BBR");
        Put(b, types["line_h"], 1, 2, PieceColor.Red);
        var s = Sim(b, types: types);
        s.TrySwap(new(0, 2), new(1, 2));
        var events = Run(s, Cfg.SwapTime + Dt);
        Assert.Equal(3, events.OfType<Matched>().Single().Groups.Single().Cells.Count);
        Assert.Single(events.OfType<Fired>());
    }

    [Fact]
    public void FiringNothingIsNoReasonToStay()
    {
        var types = PieceTypes.With(TestBoards.Types, "gem", "fires_on_swap", "1");
        var b = TestBoards.Dead();
        foreach (var c in b.Cells) b[c] = new Piece(types["gem"], b[c]!.Color);
        Assert.Null(Matcher.FindMove(b));
        var s = Sim(b, types: types);
        s.TrySwap(A, B);
        Assert.Contains(new SwappedBack(A, B), Run(s, 2 * Cfg.SwapTime + 2 * Dt));
    }

    // --- Drops ---

    // A box with 1 hp beside 3 reds.
    static Board BoxBeside(params string[] rows)
    {
        var b = TestBoards.WithSquares(TestBoards.Full(rows));
        Put(b, TestBoards.Box with { Hp = 1, DropChance = 1 }, 1, 1);
        return b;
    }

    [Fact]
    public void ABrokenBoxLeavesABonusInItsCell()
    {
        var seen = new HashSet<string>();
        for (int seed = 0; seed < 60; seed++)
        {
            var b = BoxBeside("RRR");
            var s = Sim(b, seed);
            var events = Run(s, Cfg.DeathTime - Dt);
            Assert.DoesNotContain(events, e => e is Dropped);
            events = Run(s, 3 * Dt);
            var type = Assert.Single(events.OfType<Dropped>()).Type;
            Assert.Equal((type, PieceState.Growing), (b[1, 1]!.Type, b[1, 1]!.State));
            Assert.Equal(type.HasColor, b[1, 1]!.Color != null);
            seen.Add(type.Id);
        }
        Assert.Equal(Cfg.Drops.Order(), seen.Order());
    }

    [Fact]
    public void ADroppedBonusMakesNoReadyMatch()
    {
        for (int seed = 0; seed < 100; seed++)
        {
            var b = TestBoards.WithSquares(TestBoards.Full("RGB", "", "BGR")); // any colour of the cells around it could match
            foreach (var (r, c) in new[] { (1, 0), (2, 0) }) b[r, c]!.Color = PieceColor.Blue;
            Put(b, TestBoards.Box with { DropChance = 1 }, 1, 1);
            b[1, 1]!.State = PieceState.Dying;
            var s = new Simulation(b, new Random(seed), Cfg with { Drops = ["paint"] }, TestBoards.Types, TestBoards.Plain.Spawn);
            Assert.Empty(Matcher.FindRuns(b));
            var events = Run(s, Cfg.DeathTime + Cfg.GrowTime + 3 * Dt);
            Assert.Contains(events, e => e is Dropped);
            Assert.DoesNotContain(events, e => e is Matched);
        }
    }

    [Theory]
    [InlineData("bomb")]
    [InlineData("line_v")]
    [InlineData("line_h")]
    [InlineData("color_ball")]
    public void WhatBreaksTheBoxSparesTheDrop(string id)
    {
        var b = TestBoards.WithSquares(TestBoards.Full("RRR"));
        Put(b, TestBoards.Box with { Hp = 1, DropChance = 1, HitByNear = false }, id == "line_h" ? 0 : 1, id == "line_h" ? 4 : 1);
        Put(b, TestBoards.Types[id == "color_ball" ? "bomb" : id], 0, 1, PieceColor.Red);
        if (id == "color_ball") { Put(b, Ball, 0, 1); Put(b, TestBoards.Bomb, 0, 0, PieceColor.Green); }
        var s = new Simulation(b, new Random(1), Cfg with { Drops = ["butterfly"] }, TestBoards.Types, TestBoards.Plain.Spawn);
        if (id == "color_ball") Assert.True(s.TrySwap(new(0, 1), new(0, 0)));
        Run(s, Cfg.SwapTime);
        for (int i = 0; i < 240 && !s.Events.Exists(e => e is Dropped); i++) s.Tick(Dt);
        var at = Assert.Single(s.Events.OfType<Dropped>()).Cell;
        var drop = b[at]!;
        Assert.Equal(Butterfly, drop.Type);
        Run(s, 0.1f);
        Assert.NotEqual(PieceState.Dying, drop.State);
    }

    [Fact]
    public void NothingDropsWhereSquaresAreOff()
    {
        var b = TestBoards.Full("RRR");
        Put(b, TestBoards.Box with { Hp = 1, DropChance = 1 }, 1, 1);
        Assert.DoesNotContain(Run(Sim(b), 1), e => e is Dropped);
    }

    // A falling piece that drops something leaves it where it was drawn.
    [Fact]
    public void ADropFallsOnFromWhereThePieceDied()
    {
        var b = TestBoards.WithSquares(TestBoards.Full());
        var stone = Put(b, TestBoards.Stone with { DropChance = 1 }, 7, 0);
        (stone.State, stone.Offset) = (PieceState.Dying, new(0, -2.2f));
        for (int r = 4; r < 7; r++) b[r, 0] = null;
        var s = Sim(b);
        while (!s.Events.Exists(e => e is Dropped)) s.Tick(Dt);
        Assert.Equal(new Cell(5, 0), s.Events.OfType<Dropped>().Single().Cell);
        Assert.InRange(b[7, 0]!.Offset.Y, -2.2f, -2.1f);
        Settle(s);
    }

    // --- Long cascades ---

    static Simulation Cascade(int chain, bool squares, int bonus)
    {
        var b = TestBoards.Full("RRR");
        var s = new Simulation(squares ? TestBoards.WithSquares(b) : b, new Random(3), Cfg with { ChainBonus = bonus, MaxMultiplier = 5 }, TestBoards.Types, TestBoards.Plain.Spawn);
        for (int i = 1; i < chain; i++) // each of these matches comes while the last one is still dying
        {
            s.Tick(Dt);
            Assert.Equal(i, s.Chain);
            Assert.DoesNotContain(s.Events, e => e is Dropped);
            for (int c = 0; c < 3; c++) s.Board[i, c] = new Piece(TestBoards.Gem, PieceColor.Blue);
        }
        return s;
    }

    [Fact]
    public void ALongCascadeTurnsOneCandyIntoABonusOnce()
    {
        var s = Cascade(5, true, 5);
        s.Tick(Dt);
        var drop = Assert.Single(s.Events.OfType<Dropped>());
        Assert.Contains(drop.Type.Id, Cfg.Drops);
        Assert.Equal(PieceState.Growing, s.Board[drop.Cell]!.State);
        for (int c = 0; c < 3; c++) s.Board[6, c] = new Piece(TestBoards.Gem, PieceColor.Blue); // x5 again, the highest
        s.Tick(Dt);
        Assert.Contains(s.Events, e => e is Matched { Chain: 5 });
        Assert.DoesNotContain(s.Events, e => e is Dropped);
    }

    [Theory]
    [InlineData(false, 5)] // Classic
    [InlineData(true, 0)]
    public void ALongCascadeCanLeaveNothing(bool squares, int bonus)
    {
        var s = Cascade(5, squares, bonus);
        s.Tick(Dt);
        Assert.Equal(5, s.Chain);
        Assert.DoesNotContain(s.Events, e => e is Dropped);
    }
}
