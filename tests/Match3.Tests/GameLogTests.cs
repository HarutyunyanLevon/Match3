using Match3.Core;

namespace Match3.Tests;

public class GameLogTests
{
    static readonly GameConfig Cfg = new();
    static GameSession Session(Board b) => new(Cfg, new Simulation(b, new Random(1), Cfg, TestBoards.Types));

    static GameLog Play(GameSession s, float seconds)
    {
        var log = new GameLog();
        for (float t = 0; t < seconds; t += 0.01f) { s.Tick(0.01f); log.Read(s); }
        return log;
    }

    static LogEntry Info(LogFlag flag, string text) => new(LogLevel.Info, flag, text);

    [Fact]
    public void SwapAndMatchLines()
    {
        var s = Session(TestBoards.Full("RRG", "BBR"));
        s.TrySwap(new(0, 2), new(1, 2));
        Assert.Equal(
            [Info(LogFlag.Swaps, "Swapped (1,3) with (2,3)"), Info(LogFlag.Matches, "Matched Red x1: (1,1) (1,2) (1,3)")],
            Play(s, Cfg.SwapTime + 0.02f).Visible); // Killed adds no line
    }

    [Fact]
    public void FailedSwapLine()
    {
        var s = Session(TestBoards.Full("RGB"));
        s.TrySwap(new(0, 0), new(0, 1));
        Assert.Equal([Info(LogFlag.Swaps, "Swapped back (1,1) with (1,2): no match")], Play(s, 0.5f).Visible);
    }

    [Fact]
    public void GroupsMatchedTogetherGetALineEach()
    {
        var lines = Play(Session(TestBoards.Full("RRR", "", "BBB")), 0.01f).Visible.ToList();
        Assert.Contains(Info(LogFlag.Matches, "Matched Red x1: (1,1) (1,2) (1,3)"), lines);
        Assert.Contains(Info(LogFlag.Matches, "Matched Blue x1: (3,1) (3,2) (3,3)"), lines);
    }

    [Fact]
    public void BonusLines()
    {
        var created = Play(Session(TestBoards.Full("RRRR")), 0.01f);
        Assert.Contains(Info(LogFlag.Bonuses, "Created LineV at (1,1)"), created.Visible);

        var b = TestBoards.Full("RRR");
        b[0, 1] = new Piece(TestBoards.Bomb, PieceColor.Red);
        Assert.Contains(Info(LogFlag.Bonuses, "Fired Bomb at (1,2)"), Play(Session(b), 0.01f).Visible);
    }

    [Fact]
    public void ReshuffleWarnsThenLogsTheBoard()
    {
        var row1 = "RGBYRGBY"; var row2 = "BYRGBYRG";
        var s = Session(TestBoards.Parse(row1, row1, row2, row2, row1, row1, row2, row2));
        var log = Play(s, 0.01f);
        var board = new GameLog();
        board.Board(s.Sim.Board);
        Assert.Equal([new(LogLevel.Warning, LogFlag.None, "No moves left: board reshuffled"), board.Visible.Single()], log.Visible);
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
        b[1, 3] = new Piece(TestBoards.Gem with { Colored = false });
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
    public void KeepsTheLast500()
    {
        var log = new GameLog();
        for (int i = 0; i < 501; i++) log.Info($"{i}");
        Assert.Equal(500, log.Visible.Count());
        Assert.Equal("1", log.Visible.First().Text);
        Assert.Equal("500", log.Visible.Last().Text);
    }
}
