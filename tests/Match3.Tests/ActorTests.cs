using Match3.Core;

namespace Match3.Tests;

// Cherries that are collected, and slime and chameleons that act by themselves (docs/plans/mechanics.md, step 8).
public class ActorTests
{
    static readonly GameConfig Cfg = new();
    const float Dt = 0.01f;
    static readonly PieceType Cherry = TestBoards.Cherry, Slime = TestBoards.Slime, Chameleon = TestBoards.Chameleon;
    static readonly Cell A = new(0, 2), B = new(1, 2); // swapping them lines up 3 reds on Easy
    static Board Easy() => TestBoards.Full("RRG", "BBR");

    static GameSession Session(Board b, Limit limit = Limit.Time, int seed = 1, Dictionary<string, PieceType>? types = null, params (PieceType, int)[] goals) =>
        new(Cfg, new Simulation(b, new Random(seed), Cfg, types ?? TestBoards.Types, TestBoards.Plain.Spawn), TestBoards.Plain with { Goals = goals }) { Limit = limit };

    static Piece Put(Board b, PieceType type, int r, int c, PieceColor? color = null) => b[new Cell(r, c), type.Layer] = new Piece(type, color);

    static List<SimEvent> Run(GameSession s, float seconds)
    {
        var events = new List<SimEvent>();
        for (float t = 0; t < seconds; t += Dt) { s.Tick(Dt); events.AddRange(s.Sim.Events); }
        return events;
    }

    static int Count(Board b, PieceType type) => b.Cells.Count(c => b[c] is { State: not PieceState.Dying } p && p.Type == type);

    // --- Collecting ---

    [Fact]
    public void ACherryThatFallsToTheBottomIsCollectedAndCounts()
    {
        var b = TestBoards.Full();
        var cherry = Put(b, Cherry, 6, 0);
        b[7, 0] = null;
        var s = Session(b, goals: (Cherry, 1));
        var events = Run(s, 1);
        Assert.Single(events, new Collected(new(7, 0), Cherry, null, 1));
        Assert.Contains(new GoalReached(Cherry), events);
        Assert.Equal(Result.Won, s.Result);
        Assert.Equal(Cfg.PointsPerPiece, s.Score);
        Assert.False(TestBoards.Contains(b, cherry));
        Assert.DoesNotContain(null, TestBoards.Pieces(b)); // refilled
    }

    [Fact]
    public void ACherrySwappedDownIsCollectedWithoutALongerChain()
    {
        var b = TestBoards.Full("", "", "", "", "", "", "GBG.RR", "BGBR");
        Put(b, Cherry, 6, 3); // the swap brings the red up and the cherry down
        var s = Session(b);
        Assert.True(s.TrySwap(new(6, 3), new(7, 3)));
        var events = Run(s, Cfg.SwapTime + 2 * Dt);
        Assert.Contains(new Collected(new(7, 3), Cherry, null, 1), events);
        Assert.Equal(1, events.OfType<Matched>().Single().Chain);
        Assert.Equal(40, s.Score);
        Assert.Equal(29, s.MovesLeft);
    }

    [Fact]
    public void AFailedSwapIntoTheBottomRowCollectsNothing()
    {
        var b = TestBoards.Dead();
        var cherry = Put(b, Cherry, 6, 3);
        var s = Session(b);
        Assert.True(s.TrySwap(new(6, 3), new(7, 3)));
        var events = Run(s, 2 * Cfg.SwapTime + Dt);
        Assert.Contains(new SwappedBack(new(6, 3), new(7, 3)), events);
        Assert.DoesNotContain(events, e => e is Collected);
        Assert.Same(cherry, b[6, 3]);
    }

    [Fact]
    public void ACherryThatSlidesToTheBottomIsCollected()
    {
        var b = TestBoards.Full();
        Put(b, TestBoards.Box, 6, 0);
        Put(b, Cherry, 6, 1);
        b[7, 0] = null;
        Assert.Contains(new Collected(new(7, 0), Cherry, null, 1), Run(Session(b), 1));
    }

    [Fact]
    public void ACherryUnderIceWaits()
    {
        var b = TestBoards.Full();
        var cherry = Put(b, Cherry, 7, 0);
        Put(b, TestBoards.Ice, 7, 0);
        var s = Session(b);
        Assert.Empty(Run(s, 1));
        Assert.Same(cherry, b[7, 0]);
        b[new Cell(7, 0), Layer.Cover] = null;
        s.Tick(Dt);
        Assert.Contains(new Collected(new(7, 0), Cherry, null, 1), s.Sim.Events);
    }

    [Fact]
    public void ACherryOverABoxStays()
    {
        var b = TestBoards.Full();
        Put(b, TestBoards.Box, 7, 0);
        Put(b, Cherry, 6, 0);
        Assert.Empty(Run(Session(b), 1));
    }

    // --- Slime ---

    static List<Spread> Spreads(List<SimEvent> events) => [.. events.OfType<Spread>()];

    [Fact]
    public void OneSlimeSpreadsEveryFewSeconds()
    {
        var b = TestBoards.Full();
        Put(b, Slime, 4, 4);
        Put(b, Slime, 0, 0);
        var before = b.Cells.ToDictionary(c => c, c => b[c]);
        var s = Session(b);
        Assert.Empty(Run(s, Slime.ActSeconds - 2 * Dt));
        var spread = Assert.Single(Spreads(Run(s, 4 * Dt)));
        Assert.True(spread.From.IsAdjacent(spread.To));
        Assert.Same(before[spread.To], spread.Eaten);
        Assert.Equal((Slime, PieceState.Growing), (b[spread.To]!.Type, b[spread.To]!.State));
        Assert.Equal(0, s.Score);
        Assert.Single(Spreads(Run(s, Slime.ActSeconds + 0.3f)));
        Assert.Equal(4, Count(b, Slime));
        Assert.True(s.Sim.AllIdle());
    }

    [Fact]
    public void EveryMoveCountsWhenMovesAreTheLimitAndOnlyAtRest()
    {
        var b = Easy();
        Put(b, Slime, 7, 7);
        var s = Session(b, Limit.Moves);
        Assert.Empty(Run(s, 10)); // waiting changes nothing
        s.TrySwap(new(7, 0), new(7, 1));
        Assert.Empty(Spreads(Run(s, 1))); // swapped back
        s.TrySwap(A, B);
        var spreads = 0;
        for (int i = 0; i < 300; i++)
        {
            bool settled = s.Sim.Board.Cells.All(c => b[c]?.State == PieceState.Idle);
            s.Tick(Dt);
            if (s.Sim.Events.OfType<Spread>().Any()) { spreads++; Assert.True(settled || s.Sim.Events.OfType<Landed>().Any()); }
        }
        Assert.Equal(1, spreads);
    }

    [Theory]
    [InlineData(Limit.Time)]
    [InlineData(Limit.Moves)]
    public void AHitSlimeSkipsItsTurn(Limit limit)
    {
        var b = Easy();
        Put(b, Slime, 1, 0); // beside the match
        Put(b, Slime, 7, 7);
        var s = Session(b, limit);
        s.TrySwap(A, B);
        var events = Run(s, Slime.ActSeconds + Dt);
        Assert.Contains(events, e => e is Killed k && k.Type == Slime);
        Assert.Empty(Spreads(events));
        Assert.Equal(1, Count(b, Slime));
        if (limit == Limit.Time) Assert.Single(Spreads(Run(s, Slime.ActSeconds + Dt))); // the next turn is free again
    }

    [Fact]
    public void SlimeTakesOnlyPlainFreeCandies()
    {
        var b = TestBoards.Full();
        Put(b, Slime, 3, 3);
        Put(b, TestBoards.Bomb, 2, 3, PieceColor.Red);
        Put(b, Cherry, 4, 3);
        Put(b, TestBoards.Ice, 3, 2);
        Put(b, TestBoards.Stone, 3, 4);
        Put(b, Slime, 7, 7);
        Put(b, TestBoards.Ice, 7, 7); // held: cannot spread itself
        var s = Session(b);
        Assert.Empty(Run(s, 3 * Slime.ActSeconds));
        b[3, 4] = new Piece(TestBoards.Gem, PieceColor.Green);
        Assert.Equal(new Cell(3, 4), Assert.Single(Spreads(Run(s, Slime.ActSeconds))).To);
    }

    [Fact]
    public void SlimeLeavesMovingPiecesAlone()
    {
        var b = TestBoards.Full();
        foreach (var c in new Cell(7, 0).Neighbours().Where(b.InBounds)) b[c]!.State = PieceState.Falling;
        foreach (var c in new Cell(7, 0).Neighbours().Where(b.InBounds)) b[c]!.Offset.Y = -1000;
        Put(b, Slime, 7, 0);
        Assert.Empty(Spreads(Run(Session(b), Slime.ActSeconds + 1)));
    }

    [Fact]
    public void SlimeLeftAloneEndsTheGame()
    {
        var b = TestBoards.Full();
        var types = PieceTypes.With(TestBoards.Types, "slime", "act_seconds", "0.1");
        Put(b, types["slime"], 3, 3);
        var s = Session(b, types: types, goals: (types["slime"], Level.All));
        for (int i = 0; i < 100 * 59 && !s.IsOver; i++) s.Tick(Dt);
        Assert.Equal((Result.Lost, true), (s.Result, s.Sim.IsStuck));
        Assert.InRange(Count(b, types["slime"]), 30, 64);
    }

    [Fact]
    public void AllMeansNoneLeftOnTheBoard()
    {
        var b = Easy();
        Put(b, Slime, 1, 0);
        var s = Session(b, goals: (Slime, Level.All));
        Assert.Equal([(Slime, 1)], s.GoalsLeft);
        Run(s, Slime.ActSeconds + Dt);
        Assert.Equal([(Slime, 2)], s.GoalsLeft); // it has spread
        foreach (var c in b.Cells.Where(c => b[c]!.Type == Slime && c != new Cell(1, 0)).ToList()) b[c] = new Piece(TestBoards.Stone);
        b[0, 0] = new Piece(TestBoards.Gem, PieceColor.Red);
        b[0, 1] = new Piece(TestBoards.Gem, PieceColor.Red);
        b[0, 2] = new Piece(TestBoards.Gem, PieceColor.Red);
        Assert.Single(Run(s, 2), new GoalReached(Slime));
        Assert.Equal(Result.Won, s.Result);
    }

    // --- Chameleon ---

    [Fact]
    public void ChameleonsChangeColourTogether()
    {
        var b = TestBoards.Full();
        Piece one = Put(b, Chameleon, 2, 2, PieceColor.Red), other = Put(b, Chameleon, 5, 5, PieceColor.Blue), iced = Put(b, Chameleon, 7, 7, PieceColor.Red);
        Put(b, TestBoards.Ice, 7, 7);
        var s = Session(b);
        Assert.Empty(Run(s, Chameleon.ActSeconds - 2 * Dt));
        Assert.InRange(s.Sim.UntilTurn(Chameleon), 0, 3 * Dt);
        var changes = Run(s, 4 * Dt).OfType<Recolored>().ToList();
        Assert.Equal([new(2, 2), new(5, 5)], changes.Select(r => r.Cell));
        Assert.NotEqual(PieceColor.Red, changes[0].Color);
        Assert.NotEqual(PieceColor.Blue, changes[1].Color);
        Assert.Equal(PieceColor.Red, iced.Color);
        if (one.State == PieceState.Idle) Assert.Equal(changes[0].Color, one.Color);
        Assert.NotNull(other.Color);
    }

    [Fact]
    public void AChangeOfColourCanMakeAMatch()
    {
        int matches = 0;
        for (int seed = 0; seed < 30; seed++)
        {
            var b = TestBoards.Full("", "", "", "R.R");
            Put(b, Chameleon, 3, 1, PieceColor.Blue);
            var s = Session(b, seed: seed);
            var events = Run(s, Chameleon.ActSeconds + 3 * Dt);
            if (events.OfType<Recolored>().First().Color != PieceColor.Red) continue;
            matches++;
            Assert.Equal((1, 30), (events.OfType<Matched>().Single().Chain, s.Score));
            Assert.Contains(events, e => e is Killed k && k.Type == Chameleon);
        }
        Assert.InRange(matches, 2, 20);
    }

    // The colour changes only after the matches of a tick: it never takes away the one a swap has just made.
    [Fact]
    public void AChangeNeverBreaksTheMatchOfASwap()
    {
        var b = Easy();
        Put(b, Chameleon, 1, 2, PieceColor.Red);
        var s = Session(b);
        Run(s, Chameleon.ActSeconds - Cfg.SwapTime - Dt); // the turn comes while it swaps or as it arrives
        for (int i = 0; i < 4; i++)
        {
            if (b[1, 2]!.Type != Chameleon || s.Sim.SwapsInFlight > 0) break;
            s.TrySwap(A, B);
            Assert.Contains(Run(s, Cfg.SwapTime + 2 * Dt), e => e is Matched);
        }
    }

    // --- Clocks ---

    [Fact]
    public void TheLimitCanChangeInTheMiddle()
    {
        var b = Easy();
        Put(b, Slime, 7, 7);
        var s = Session(b);
        Assert.Empty(Run(s, 3));
        s.Limit = Limit.Moves;
        Assert.Equal(1, s.Sim.Board.Cells.Count(c => b[c]!.Type == Slime));
        Assert.Empty(Run(s, 10));
        s.TrySwap(A, B);
        Assert.Single(Spreads(Run(s, 3)));
        s.Limit = Limit.Time; // the turn taken starts both counts again
        Assert.Empty(Spreads(Run(s, Slime.ActSeconds - 0.1f)));
        Assert.Single(Spreads(Run(s, 0.2f)));
    }

    [Fact]
    public void NobodyActsDuringAReshuffle()
    {
        var b = TestBoards.Full();
        Put(b, Slime, 7, 7);
        Put(b, Chameleon, 2, 2, PieceColor.Red);
        var s = Session(b);
        Run(s, 2.5f);
        s.Reshuffle();
        s.Tick(Dt);
        Assert.True(s.Sim.Reshuffling);
        float left = s.Sim.UntilTurn(Slime);
        while (s.Sim.Reshuffling) { Assert.Equal(left, s.Sim.UntilTurn(Slime)); s.Tick(0.3f); }
        Assert.Equal(1, Count(b, Slime));
    }

    [Fact]
    public void NobodyActsWhenTheGameIsEnding()
    {
        var b = TestBoards.Full();
        Put(b, Slime, 7, 7);
        var sim = new Simulation(b, new Random(1), Cfg, TestBoards.Types, TestBoards.Plain.Spawn) { Ending = true };
        for (int i = 0; i < 1000; i++) { sim.Tick(Dt); Assert.Empty(sim.Events); }
    }

    [Fact]
    public void ZeroMeansNever()
    {
        var b = Easy();
        var types = PieceTypes.With(PieceTypes.With(TestBoards.Types, "slime", "act_seconds", "0"), "slime", "act_moves", "0");
        Put(b, types["slime"], 7, 7);
        var s = Session(b, types: types);
        Assert.Empty(Run(s, 10));
        s.Limit = Limit.Moves;
        s.TrySwap(A, B);
        Assert.Empty(Spreads(Run(s, 3)));
    }

    class CountingRandom(int seed) : Random(seed)
    {
        public int Calls;
        public override int Next(int max) { Calls++; return base.Next(max); }
    }

    [Fact]
    public void WithoutActorsTheRandomNumbersStayTheSame()
    {
        var rng = new CountingRandom(1);
        var sim = new Simulation(TestBoards.Full(), rng, Cfg, TestBoards.Types, TestBoards.Plain.Spawn);
        for (int i = 0; i < 2000; i++) sim.Tick(Dt);
        Assert.Equal(0, rng.Calls);
    }
}
