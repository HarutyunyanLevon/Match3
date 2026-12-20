using Match3.Core;

namespace Match3.Tests;

public class LevelTests
{
    static readonly GameConfig Cfg = new();
    static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "Assets", "Levels");
    static readonly Dictionary<string, PieceType> Types = TestBoards.Types;

    internal static Level Load(string file) => Level.Load(Path.Combine(Folder, file), Cfg, TestBoards.Types);

    static readonly string[] Good =
    [
        "name: Test level", "shows: ice, box", "goal: ice 2, box 1", "time: 30.5", "moves: 10", "spawn: gem 3, stone 1", "",
        "bottom:", "........", "........", "........", "........", "........", "........", "........", "J......J",
        "main:", "B......G", "........", "........", "...*....", "........", "........", "........", ".......T",
        "cover:", "II......", "........", "........", "........", "........", "........", "........", "........",
    ];

    [Fact]
    public void EverythingIsRead()
    {
        var level = Level.Parse("x.txt", Good, Cfg, Types);
        Assert.Equal(("Test level", 30.5f, 10), (level.Name, level.Time, level.Moves));
        Assert.Equal([TestBoards.Ice, TestBoards.Box], level.Shows);
        Assert.Equal([(TestBoards.Ice, 2), (TestBoards.Box, 1)], level.Goals);
        Assert.Equal([(TestBoards.Gem, 3), (TestBoards.Stone, 1)], level.Spawn);

        var b = new GameSession(Cfg, new Random(1), TestBoards.Types, level).Sim.Board;
        Assert.Equal((TestBoards.Box, TestBoards.Gem, TestBoards.Bomb, TestBoards.Stone), (b[0, 0]!.Type, b[0, 7]!.Type, b[3, 3]!.Type, b[7, 7]!.Type));
        Assert.Equal([new(0, 0), new(0, 1)], b.Cells.Where(c => b[c, Layer.Cover]?.Type == TestBoards.Ice));
        Assert.Equal([new(7, 0), new(7, 7)], b.Cells.Where(c => b[c, Layer.Bottom]?.Type == TestBoards.Jelly));
        Assert.All(b.Cells, c => Assert.Equal(b[c]!.Type.HasColor, b[c]!.Color != null));
        Assert.Equal(61, b.Cells.Count(c => b[c]!.Type == TestBoards.Gem));
    }

    [Fact]
    public void OnlyTheNameIsNeeded()
    {
        var level = Level.Parse("x.txt", ["name: Plain"], Cfg, Types);
        Assert.Equal((Cfg.Duration, Cfg.Moves), (level.Time, level.Moves));
        Assert.Equal([(TestBoards.Gem, 1)], level.Spawn);
        Assert.True(level.Squares);
        Assert.Empty(level.Shows);
        Assert.Empty(level.Goals);
        Assert.Empty(level.Layout);
    }

    // Replaces one line (1-based) of the good file.
    [Theory]
    [InlineData(1, "", "line 1, name: missing key")]
    [InlineData(1, "name:", "line 1, name: bad value ''")]
    [InlineData(1, "Name: x", "line 1, Name: unknown key")]
    [InlineData(1, "hello", "line 1, hello: unknown key")]
    [InlineData(5, "time: 9", "line 5, time: duplicate key")]
    [InlineData(2, "shows: snow", "line 2, shows: unknown piece 'snow'")]
    [InlineData(3, "goal: snow 2", "line 3, goal: unknown piece 'snow'")]
    [InlineData(3, "goal: ice", "line 3, goal: bad value 'ice'")]
    [InlineData(3, "goal:", "line 3, goal: bad value ''")]
    [InlineData(3, "goal: ice 0", "line 3, goal: bad value '0'")]
    [InlineData(3, "goal: ice 1.5", "line 3, goal: bad value '1.5'")]
    [InlineData(3, "goal: ice 1, ice 1", "line 3, goal: duplicate piece 'ice'")]
    [InlineData(3, "goal: ice 3", "line 3, goal: 3 ice wanted, but the level has 2")]
    [InlineData(3, "goal: slime 1", "line 3, goal: 1 slime wanted, but the level has 0")]
    [InlineData(3, "goal: box all, slime all", "line 3, goal: 'all' needs slime in the level and none falling in")]
    [InlineData(3, "goal: stone all", "line 3, goal: 'all' needs stone in the level and none falling in")]
    [InlineData(6, "squares: 2", "line 6, squares: bad value '2'")]
    [InlineData(6, "squares:", "line 6, squares: bad value ''")]
    [InlineData(6, "spawn: gem all", "line 6, spawn: bad value 'all'")]
    [InlineData(4, "time: 0", "line 4, time: bad value '0'")]
    [InlineData(4, "time: -5", "line 4, time: bad value '-5'")]
    [InlineData(4, "time: 1,5", "line 4, time: bad value '1,5'")]
    [InlineData(5, "moves: 0", "line 5, moves: bad value '0'")]
    [InlineData(5, "moves: many", "line 5, moves: bad value 'many'")]
    [InlineData(6, "spawn: gem -1", "line 6, spawn: bad value '-1'")]
    [InlineData(6, "spawn: snow 1", "line 6, spawn: unknown piece 'snow'")]
    [InlineData(6, "spawn: gem 1, box 1", "line 6, spawn: box cannot fall in")]
    [InlineData(6, "spawn: gem 1, ice 1", "line 6, spawn: ice cannot fall in")]
    [InlineData(17, "main: x", "line 17, main: unexpected 'x'")]
    [InlineData(19, "..?.....", "line 19, main: unknown symbol '?'")]
    [InlineData(19, "..I.....", "line 19, main: ice belongs to cover")]
    [InlineData(27, "..G.....", "line 27, cover: gem belongs to main")]
    [InlineData(19, "..CC....", "line 19, main: cake at column 3 needs 'C' in 2x2 cells")]
    [InlineData(19, ".......C\n.......C", "line 19, main: cake at column 8 needs 'C' in 2x2 cells", 2)]
    [InlineData(25, "CC.....T", "line 25, main: cake at column 1 needs 'C' in 2x2 cells")]
    [InlineData(19, "CCC.....\nCC......", "line 19, main: cake at column 3 needs 'C' in 2x2 cells", 2)]
    [InlineData(19, ".CC.....\nCCC.....\nCC......", "line 20, main: cake at column 1 needs 'C' in 2x2 cells", 3)] // one cell belongs to the first
    [InlineData(3, "goal: cake 1", "line 3, goal: 1 cake wanted, but the level has 0")]
    [InlineData(19, ".......", "line 19, main: needs 8 cells, not 7")]
    [InlineData(19, ".........", "line 19, main: needs 8 cells, not 9")]
    [InlineData(25, "", "line 17, main: needs 8 rows, not 7")]
    [InlineData(25, "........\n........", "line 17, main: needs 8 rows, not 9")]
    public void BadFileIsRejected(int line, string text, string error, int replaced = 1)
    {
        string[] lines = [.. Good[..(line - 1)], text, .. Good[(line - 1 + replaced)..]];
        Assert.Equal("x.txt " + error, Assert.Throws<InvalidDataException>(() => Level.Parse("x.txt", string.Join('\n', lines).Split('\n'), Cfg, Types)).Message);
    }

    [Fact]
    public void LargePiecesFillTheirCellsAndCountOnce()
    {
        var wide = new PieceType("wide", 'W', Width: 3, Height: 2);
        var level = Level.Parse("x.txt", ["name: x", "goal: cake 3, gem 46", "spawn: stone 1", "main:", "CCCC....", "CCCC....", "CC......", "CC......", "........", "........", ".....WWW", ".....WWW"],
            Cfg, new(Types) { ["wide"] = wide });
        Assert.Equal([(new(0, 0), TestBoards.Cake), (new(0, 2), TestBoards.Cake), (new(2, 0), TestBoards.Cake), (new(6, 5), wide)], level.Layout);
        var session = new GameSession(Cfg, new Random(1), TestBoards.Types, level);
        TestBoards.AssertWhole(session.Sim.Board);
        Assert.Equal(46, TestBoards.Pieces(session.Sim.Board).Count(p => p!.Type == TestBoards.Gem));
        Assert.Throws<InvalidDataException>(() => Level.Parse("x.txt", ["name: x", "goal: gem 61", "spawn: stone 1", "main:", "CC......", "CC......", .. Enumerable.Repeat("........", 6)], Cfg, Types));
        session = new GameSession(Cfg, new Random(1), TestBoards.Types, level with { Goals = [(TestBoards.Cake, Level.All)] });
        Assert.Equal(3, session.GoalsLeft.Single().Left);
    }

    // What falls in, is made by matches or drops, or spreads can come again.
    [Theory]
    [InlineData("goal: gem 500")]
    [InlineData("goal: stone 500")]
    [InlineData("goal: line_h 500")]
    [InlineData("goal: slime 500")]
    public void AGoalCanWantMoreThanTheLayoutHas(string goal)
    {
        string[] lines = [.. Good];
        lines[2] = goal;
        lines[18] = "......S.";
        Assert.Equal(500, Level.Parse("x.txt", lines, Cfg, Types).Goals.Single().Wanted);
    }

    [Fact]
    public void NewBonusesCanOnlyBeAGoalWhereTheyCome()
    {
        Assert.Equal(6, Level.Parse("x.txt", ["name: x", "goal: butterfly 6"], Cfg, Types).Goals.Single().Wanted);
        Assert.Contains("6 butterfly wanted", Assert.Throws<InvalidDataException>(() => Level.Parse("x.txt", ["name: x", "goal: butterfly 6", "squares: 0"], Cfg, Types)).Message);
    }

    [Theory]
    [InlineData("snow")]
    [InlineData("ice")]
    public void BadDropsStopTheGame(string id) => Assert.Contains($"'{id}'", Assert.Throws<InvalidDataException>(() =>
        new GameSession(Cfg with { Drops = [id] }, new Random(1), TestBoards.Types, TestBoards.Plain)).Message);

    [Fact]
    public void AGoalCanBeAllOfAPiece()
    {
        string[] lines = [.. Good];
        lines[2] = "goal: ice all";
        Assert.Equal([(TestBoards.Ice, Level.All)], Level.Parse("x.txt", lines, Cfg, Types).Goals);
    }

    [Fact]
    public void RandomCandiesCountForAGoalWhenNoneFallIn()
    {
        Level Parse(int gems) => Level.Parse("x.txt", ["name: x", $"goal: gem {gems}", "spawn: stone 1"], Cfg, Types);
        Assert.Equal(64, Parse(64).Goals.Single().Wanted);
        Assert.Throws<InvalidDataException>(() => Parse(65));
    }

    [Fact]
    public void EveryLevelLoadsAndBuilds()
    {
        var files = Directory.GetFiles(Folder);
        Assert.NotEmpty(files);
        foreach (string file in files)
        {
            var level = Level.Load(file, Cfg, TestBoards.Types);
            for (int seed = 0; seed < 200; seed++)
            {
                var board = new GameSession(Cfg, new Random(seed), TestBoards.Types, level).Sim.Board;
                Assert.Empty(Matcher.FindRuns(board));
                Assert.NotNull(Matcher.FindMove(board));
            }
        }
    }

    [Fact]
    public void ClassicIsTheSpecGame()
    {
        var level = Load("01-classic.txt");
        Assert.Equal(("Classic", 60f, false), (level.Name, level.Time, level.Squares));
        Assert.Equal([(TestBoards.Gem, 1)], level.Spawn);
        Assert.Empty(level.Goals);
        Assert.Empty(level.Layout);
    }

    [Fact]
    public void ColouredLayoutPiecesMakeNoReadyMatch()
    {
        var level = Level.Parse("x.txt", ["name: x", "main:", .. Enumerable.Repeat("GG*G.GGG", 8)], Cfg, Types);
        for (int seed = 0; seed < 200; seed++)
        {
            var b = new Board(Cfg.BoardSize);
            foreach (var (cell, type) in level.Layout) b[cell] = new Piece(type);
            try { Generator.Fill(b, new Random(seed), Cfg, TestBoards.Gem); }
            catch (InvalidOperationException) { continue; } // no move by chance: nothing could be planted
            Assert.All(b.Cells, c => Assert.NotNull(b[c]!.Color));
            Assert.Empty(Matcher.FindRuns(b));
        }
    }

    [Fact]
    public void SpawnWeightsAreRespected()
    {
        var rng = new Random(1);
        int stones = Enumerable.Range(0, 10_000).Count(_ => Generator.Next(rng, Cfg.Colors, [(TestBoards.Gem, 3), (TestBoards.Stone, 1)]).Type == TestBoards.Stone);
        Assert.InRange(stones, 2300, 2700);
    }

    [Fact]
    public void TheLevelDecidesWhatFallsIn()
    {
        var s = new GameSession(Cfg, new Random(1), TestBoards.Types, TestBoards.Plain with { Spawn = [(TestBoards.Stone, 1)] });
        s.DestroyAll();
        for (int i = 0; i < 300; i++) s.Tick(0.01f);
        Assert.All(TestBoards.Pieces(s.Sim.Board), p => Assert.Equal((TestBoards.Stone, null), (p!.Type, p.Color)));
    }
}

public class LimitAndGoalTests
{
    const float Dt = 0.01f;
    static readonly GameConfig Cfg = new();
    static readonly Cell A = new(0, 2), B = new(1, 2); // swapping them lines up 3 reds on Easy
    static Board Easy() => TestBoards.Full("RRG", "BBR");

    static GameSession Session(Board b, Limit limit, int moves = 25, float time = 60, params (PieceType, int)[] goals) =>
        new(Cfg, new Simulation(b, new Random(1), Cfg, TestBoards.Types, TestBoards.Plain.Spawn),
            TestBoards.Plain with { Moves = moves, Time = time, Goals = goals }) { Limit = limit };

    static void Run(GameSession s, float seconds) { for (float t = 0; t < seconds; t += Dt) s.Tick(Dt); }

    static void Finish(GameSession s)
    {
        for (int i = 0; i < 6000 && !s.IsOver; i++) s.Tick(Dt);
        Assert.True(s.IsOver);
    }

    [Fact]
    public void OnlyASwapThatStaysCostsAMove()
    {
        var s = Session(Easy(), Limit.Moves, 5);
        Assert.True(s.TrySwap(new(7, 0), new(7, 1)));
        Run(s, 2 * Cfg.SwapTime + 2 * Dt);
        Assert.Equal((5, 0), (s.MovesLeft, s.Score));
        Assert.True(s.TrySwap(A, B));
        Run(s, Cfg.SwapTime + 2 * Dt);
        Assert.Equal(4, s.MovesLeft);
        Assert.Equal(60, s.TimeLeft); // the clock does not run
        Assert.True(s.Elapsed > 0);
    }

    [Fact]
    public void ASwapCutShortByADeathStaysAndCosts()
    {
        var s = Session(Easy(), Limit.Moves, 5);
        s.TrySwap(A, B);
        s.Tick(Dt);
        s.DestroyAll();
        s.Tick(Dt);
        Assert.Equal((4, 0), (s.MovesLeft, s.Sim.SwapsInFlight));

        s = Session(Easy(), Limit.Moves, 5);
        s.TrySwap(new(7, 0), new(7, 1));
        Run(s, Cfg.SwapTime + 3 * Dt); // on the way back
        s.DestroyAll();
        s.Tick(Dt);
        Assert.Equal((5, 0), (s.MovesLeft, s.Sim.SwapsInFlight));
    }

    [Theory]
    [InlineData(Limit.Moves, 1, false)]
    [InlineData(Limit.Moves, 2, true)]
    [InlineData(Limit.Time, 1, true)]
    public void SwapsInFlightNeedAMoveEach(Limit limit, int moves, bool second)
    {
        var s = Session(Easy(), limit, moves);
        Assert.True(s.TrySwap(A, B));
        Assert.Equal(second, s.TrySwap(new(7, 0), new(7, 1)));
    }

    // Column 1: three reds clear, then the green above them lands beside two more.
    static Board Cascade() => TestBoards.Full("", "", "", "", "G", "R", "R", "GRG");

    [Theory]
    [InlineData(6, Result.Won)]
    [InlineData(5000, Result.Lost)]
    [InlineData(0, Result.Finished)]
    public void TheLastMovesCascadeCounts(int wanted, Result result)
    {
        var b = Cascade();
        var s = Session(b, Limit.Moves, 1, goals: wanted == 0 ? [] : [(TestBoards.Gem, wanted)]);
        Assert.True(s.TrySwap(new(7, 0), new(7, 1)));
        Run(s, Cfg.SwapTime + 2 * Dt);
        Assert.Equal((0, 30, false), (s.MovesLeft, s.Score, s.IsOver));
        Assert.False(s.TakesInput);
        Finish(s);
        Assert.Equal(result, s.Result);
        Assert.True(s.Score >= 90);
        Assert.True(s.Sim.AllIdle());
    }

    [Fact]
    public void WinningStopsInputAndClockAndEndsAtRest()
    {
        // The goal is reached just before time runs out; the board needs longer to settle.
        var s = Session(Easy(), Limit.Time, time: Cfg.SwapTime + 5 * Dt, goals: (TestBoards.Gem, 3));
        s.TrySwap(A, B);
        while (!s.Sim.Events.Contains(new GoalReached(TestBoards.Gem))) s.Tick(Dt);
        Assert.Equal([(TestBoards.Gem, 0)], s.GoalsLeft);
        float left = s.TimeLeft;
        Assert.True(left > 0);
        Assert.Equal(Result.None, s.Result);
        Assert.False(s.TrySwap(new(7, 0), new(7, 1)));
        Finish(s);
        Assert.Equal((Result.Won, left), (s.Result, s.TimeLeft));
        Assert.True(s.Sim.AllIdle());
    }

    [Fact]
    public void AllGoalsAreNeeded()
    {
        var b = Easy();
        b[new Cell(0, 0), Layer.Cover] = new Piece(TestBoards.Ice);
        var s = Session(b, Limit.Time, goals: [(TestBoards.Gem, 2), (TestBoards.Ice, 1)]);
        s.TrySwap(A, B);
        Run(s, 0.3f);
        Assert.Equal([(TestBoards.Gem, 0), (TestBoards.Ice, 1)], s.GoalsLeft);
        Assert.True(s.TakesInput);
        s.End();
        Assert.Equal(Result.Lost, s.Result);
    }

    [Fact]
    public void BonusKillsCountForTheGoal()
    {
        var b = TestBoards.Full("RRR");
        b[0, 1] = new Piece(TestBoards.Bomb, PieceColor.Red);
        b[1, 1] = new Piece(TestBoards.Stone);
        var s = Session(b, Limit.Time, goals: [(TestBoards.Stone, 1), (TestBoards.Bomb, 1)]);
        Finish(s);
        Assert.Equal(Result.Won, s.Result);
    }

    [Fact]
    public void RunningOutOfTimeLosesOnlyWithOpenGoals()
    {
        var s = Session(Easy(), Limit.Time, goals: (TestBoards.Gem, 3));
        s.Tick(60);
        Assert.Equal(Result.Lost, s.Result);
        s = Session(Easy(), Limit.Time);
        s.Tick(60);
        Assert.Equal(Result.Finished, s.Result);
    }

    [Fact]
    public void AStuckBoardLosesWithOpenGoals()
    {
        var b = TestBoards.Dead();
        foreach (var c in b.Cells.Where(c => c.Row > 1 || c.Col > 1)) b[c] = new Piece(TestBoards.Box);
        var s = Session(b, Limit.Moves, goals: (TestBoards.Box, 1));
        Finish(s);
        Assert.Equal((Result.Lost, true), (s.Result, s.Sim.IsStuck));
    }

    [Fact]
    public void NoReshuffleStartsWhenTheGameIsEnding()
    {
        var sim = new Simulation(TestBoards.Dead(), new Random(1), Cfg, TestBoards.Types, TestBoards.Plain.Spawn) { Ending = true };
        sim.Tick(Dt);
        Assert.Empty(sim.Events);
        Assert.True(sim.AllIdle());
    }

    [Fact]
    public void TheLimitCanChangeInTheMiddle()
    {
        var s = Session(Easy(), Limit.Time, 1);
        s.TrySwap(A, B);
        Run(s, 1);
        Assert.Equal(0, s.MovesLeft); // counted, but no limit
        Assert.True(s.TakesInput);
        s.Limit = Limit.Moves; // already used up
        Assert.False(s.TakesInput);
        Finish(s);
        Assert.Equal(Result.Finished, s.Result);
        Assert.True(s.Sim.AllIdle());

        s = Session(Easy(), Limit.Moves, time: 2);
        Run(s, 3);
        Assert.Equal((2, false), (s.TimeLeft, s.IsOver));
        s.Limit = Limit.Time;
        Run(s, 1);
        Assert.InRange(s.TimeLeft, 0.9f, 1.1f);
        Run(s, 1.1f);
        Assert.True(s.IsOver);
    }
}
