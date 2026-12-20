using System.Globalization;
using Match3.Core;

namespace Match3.Tests;

public class GameLogTests
{
    static readonly GameConfig Cfg = new();
    static GameSession Session(Board b, Level? level = null) => new(Cfg, new Simulation(b, new Random(1), Cfg, TestBoards.Types, TestBoards.Plain.Spawn), level ?? TestBoards.Plain);

    static GameLog Play(GameSession s, float seconds)
    {
        var log = new GameLog();
        for (float t = 0; t < seconds; t += 0.01f) { s.Tick(0.01f); log.Read(s); }
        return log;
    }

    static LogEntry Info(LogFlag flag, string text) => new(0, LogLevel.Info, flag, text);
    static IEnumerable<LogEntry> Entries(GameLog log) => log.Visible.Select(e => e with { Time = 0 }); // for tests of the texts only

    [Fact]
    public void SwapAndMatchLines()
    {
        var s = Session(TestBoards.Full("RRG", "BBR"));
        s.TrySwap(new(0, 2), new(1, 2));
        Assert.Equal(
            [Info(LogFlag.Swaps, "Swapped (1,3) with (2,3)"), Info(LogFlag.Matches, "Matched Red x1: (1,1) (1,2) (1,3)")],
            Entries(Play(s, Cfg.SwapTime + 0.02f))); // Killed adds no line
    }

    [Fact]
    public void FailedSwapLine()
    {
        var s = Session(TestBoards.Full("RGB"));
        s.TrySwap(new(0, 0), new(0, 1));
        Assert.Equal([Info(LogFlag.Swaps, "Swapped back (1,1) with (1,2): no match")], Entries(Play(s, 0.5f)));
    }

    [Fact]
    public void GroupsMatchedTogetherGetALineEach()
    {
        var lines = Entries(Play(Session(TestBoards.Full("RRR", "", "BBB")), 0.01f)).ToList();
        Assert.Contains(Info(LogFlag.Matches, "Matched Red x1: (1,1) (1,2) (1,3)"), lines);
        Assert.Contains(Info(LogFlag.Matches, "Matched Blue x1: (3,1) (3,2) (3,3)"), lines);
    }

    [Fact]
    public void BonusLines()
    {
        var created = Play(Session(TestBoards.Full("RRRR")), 0.01f);
        Assert.Contains(Info(LogFlag.Bonuses, "Created LineV at (1,1)"), Entries(created));

        var b = TestBoards.Full("RRR");
        b[0, 1] = new Piece(TestBoards.Bomb, PieceColor.Red);
        Assert.Contains(Info(LogFlag.Bonuses, "Fired Bomb at (1,2)"), Entries(Play(Session(b), 0.01f)));
    }

    [Fact]
    public void DamagedLine()
    {
        var b = TestBoards.Full("RRR");
        b[new Cell(0, 1), Layer.Cover] = new Piece(TestBoards.Ice);
        Assert.Contains(Info(LogFlag.Matches, "Damaged ice at (1,2): 1 hp left"), Entries(Play(Session(b), 0.01f)));
    }

    [Fact]
    public void GoalAndResultLines()
    {
        string[] Lines(params (PieceType, int)[] goals)
        {
            var s = Session(TestBoards.Full("RRR"), TestBoards.Plain with { Goals = goals });
            var log = Play(s, 0.01f);
            if (!s.TakesInput) while (!s.IsOver) s.Tick(0.01f);
            s.End();
            log.End(s);
            return [.. log.Visible.Where(e => e.Flag == LogFlag.None).Select(e => e.Text)];
        }
        Assert.Equal(["Goal reached: gem", "Level complete"], Lines((TestBoards.Gem, 3)));
        Assert.Equal(["Goal reached: gem", "Level lost, still needed: ice 2, box 1"], Lines((TestBoards.Gem, 3), (TestBoards.Ice, 2), (TestBoards.Box, 1)));
        Assert.Equal(["Game over"], Lines());
    }

    [Fact]
    public void ReshuffleWarns()
    {
        Assert.Equal([new(0, LogLevel.Warning, LogFlag.None, "No moves left: reshuffling")], Entries(Play(Session(TestBoards.Dead()), 2f)));
    }

    [Fact]
    public void RequestedReshuffleIsInfo()
    {
        var s = Session(TestBoards.Full("RRG", "BBR"));
        s.Reshuffle();
        Assert.Equal([Info(LogFlag.None, "Reshuffling (debug)")], Entries(Play(s, 2f)));
    }

    [Fact]
    public void LastTickIsNotLoggedAgainAfterGameOver()
    {
        var s = Session(TestBoards.Full("RRR"));
        var log = new GameLog();
        s.Tick(Cfg.Duration);
        log.Read(s);
        int version = log.Version;
        Assert.NotEmpty(log.Visible);
        s.Tick(0.01f);
        log.Read(s);
        Assert.Equal(version, log.Version);
    }

    [Fact]
    public void BoardTextShowsColoursBonusesAndEmptyCells()
    {
        var b = TestBoards.Parse("RGBYP.");
        b[1, 0] = new Piece(TestBoards.LineH, PieceColor.Red);
        b[1, 1] = new Piece(TestBoards.LineV, PieceColor.Green);
        b[1, 2] = new Piece(TestBoards.Bomb, PieceColor.Blue);
        b[1, 3] = new Piece(TestBoards.Gem with { HasColor = false });
        var log = new GameLog();
        log.Board(b);
        var entry = log.Visible.Single();
        Assert.Equal((LogLevel.Info, LogFlag.Board), (entry.Level, entry.Flag));
        var rows = entry.Text.Split('\n');
        Assert.Equal(TestBoards.Size, rows.Length);
        Assert.Equal("R  G  B  Y  P  .  .  . ", rows[0]);
        Assert.Equal("R- G| B* #  .  .  .  . ", rows[1]);
    }

    [Fact]
    public void BoardTextShowsTheSymbolsOfBlockers()
    {
        var b = new Board(2);
        b[0, 0] = new Piece(TestBoards.Box);
        b[0, 1] = new Piece(TestBoards.Stone);
        var log = new GameLog();
        log.Board(b);
        Assert.Equal("#B #T\n.  . ", log.Visible.Single().Text);
    }

    [Fact]
    public void FiltersHideButKeepEntries()
    {
        var log = new GameLog();
        log.Info("swap", LogFlag.Swaps);
        log.Info("plain");
        log.Warning("warn");
        log.Error("err");
        string[] Texts() => log.Visible.Select(e => e.Text).ToArray();

        log.Show(LogFlag.Swaps, false);
        log.Show(LogFlag.None, false); // entries without a flag are filtered by level only
        Assert.Equal(["plain", "warn", "err"], Texts());
        log.Show(LogFlag.Swaps, true);
        log.Show(LogLevel.Info, false);
        Assert.Equal(["warn", "err"], Texts());
        log.Show(LogLevel.Info, true);
        Assert.Equal(["swap", "plain", "warn", "err"], Texts());
    }

    [Fact]
    public void VersionGrowsOnlyOnChange()
    {
        var log = new GameLog();
        log.Info("a");
        Assert.Equal(1, log.Version);
        log.Show(LogLevel.Info, true); // already on
        Assert.Equal(1, log.Version);
        log.Show(LogLevel.Info, false);
        Assert.Equal(2, log.Version);
    }

    [Fact]
    public void ShowsTheLast500VisibleButKeepsAll()
    {
        var log = new GameLog();
        log.Warning("old");
        for (int i = 0; i < 501; i++) log.Info($"{i}");
        Assert.Equal(500, log.Visible.Count());
        Assert.Equal("1", log.Visible.First().Text);
        Assert.Equal("500", log.Visible.Last().Text);
        log.Show(LogLevel.Info, false);
        Assert.Equal("old", log.Visible.Single().Text);
    }

    [Fact]
    public void EntriesCarryTheGameTime()
    {
        var s = Session(TestBoards.Full("RRR"));
        var log = new GameLog();
        log.Info("start");
        s.Tick(0.25f);
        log.Read(s);
        log.Warning("between ticks");
        Assert.Equal([0f, 0.25f, 0.25f], log.Visible.Select(e => e.Time));
    }

    [Fact]
    public void LineHasTimeAndLevelInAnyCulture()
    {
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE"); // decimal comma
        try
        {
            Assert.Equal("[12.35] Warning: text", new LogEntry(12.35f, LogLevel.Warning, LogFlag.None, "text").Line);
            Assert.Equal("[0.00] Info:\nR  G \nB  Y ", new LogEntry(0, LogLevel.Info, LogFlag.Board, "R  G \nB  Y ").Line);
        }
        finally { CultureInfo.CurrentCulture = culture; }
    }

    [Fact]
    public void ClearEmptiesTheLogAndResetsItsTime()
    {
        var log = Play(Session(TestBoards.Full("RRR")), 0.1f);
        int version = log.Version;
        log.Clear();
        Assert.Empty(log.Visible);
        Assert.True(log.Version > version);
        log.Info("new");
        Assert.Equal(0, log.Visible.Single().Time);
        log.Clear(12.35f); // in the middle of a game
        log.Info("later");
        Assert.Equal(12.35f, log.Visible.Single().Time);
    }

    [Fact]
    public void ExportHasHeaderBoardAndEveryEntryIgnoringFilters()
    {
        var s = Session(TestBoards.Full("RRR"));
        var log = new GameLog();
        log.Board(s.Sim.Board);
        string start = log.Visible.Single().Text;
        s.Tick(0.25f);
        log.Read(s);
        for (int i = 0; i < 600; i++) log.Info($"{i}");
        foreach (var level in Enum.GetValues<LogLevel>()) log.Show(level, false);
        foreach (var flag in Enum.GetValues<LogFlag>()) log.Show(flag, false);
        Assert.Empty(log.Visible);

        var now = new GameLog();
        now.Board(s.Sim.Board);
        string expected = $"Level: Plain\nSeed: -7\nScore: 30\nTime left: 59.75\nMoves left: 25\nBoard:\n{now.Visible.Single().Text}\n\n"
            + $"[0.00] Info:\n{start}\n[0.25] Info: Matched Red x1: (1,1) (1,2) (1,3)\n"
            + string.Concat(Enumerable.Range(0, 600).Select(i => $"[0.25] Info: {i}\n"));
        Assert.Equal(expected, log.Export(s, -7));
    }
}
