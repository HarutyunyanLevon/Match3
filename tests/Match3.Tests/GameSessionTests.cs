using Match3.Core;

namespace Match3.Tests;

public class GameSessionTests
{
    [Fact]
    public void StartsAt60WithFullMatchlessBoard()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain);
        Assert.Equal(60f, s.TimeLeft);
        Assert.False(s.IsOver);
        for (int r = 0; r < TestBoards.Size; r++)
            for (int c = 0; c < TestBoards.Size; c++)
                Assert.NotNull(s.Sim.Board[r, c]);
        Assert.Empty(Matcher.FindRuns(s.Sim.Board));
    }

    [Fact]
    public void StartsWithTheChosenLimitsElseTheBaseOnes()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain);
        Assert.Equal((60f, 30, 60f, 30), (s.Time, s.Moves, s.TimeLeft, s.MovesLeft));
        s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain, 90, 15);
        Assert.Equal((90f, 15, 90f, 15), (s.Time, s.Moves, s.TimeLeft, s.MovesLeft));
    }

    [Fact]
    public void Ticking60sEndsTheGameAndFreezesIt()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain);
        for (int i = 0; i < 120; i++) s.Tick(0.5f);
        Assert.True(s.IsOver);
        Assert.Equal(0f, s.TimeLeft);

        var (a, b) = Matcher.FindMove(s.Sim.Board)!.Value;
        Assert.False(s.TrySwap(a, b));
        var before = s.Sim.Board[a];
        int score = s.Score;
        s.Tick(1f);
        Assert.Same(before, s.Sim.Board[a]);
        Assert.Equal(score, s.Score);
        Assert.Equal(0f, s.TimeLeft);
    }

    [Fact]
    public void DestroyAllScoresEveryPiece()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain);
        s.DestroyAll();
        Assert.Equal(0, s.Score);
        s.Tick(0.01f);
        Assert.Equal(640, s.Score);
    }

    [Fact]
    public void EndStopsTheGameAtOnceAndKeepsTheTimePlayed()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain);
        s.Tick(0.25f);
        var (a, b) = Matcher.FindMove(s.Sim.Board)!.Value;
        s.DestroyAll(); // still pending when the game ends
        s.End();
        Assert.True(s.IsOver);
        Assert.False(s.TrySwap(a, b));
        s.DestroyAll();
        s.Tick(1f);
        Assert.Equal(0, s.Score);
        Assert.Equal(PieceState.Idle, s.Sim.Board[a]!.State);
        Assert.Equal(0.25f, s.Elapsed);
    }

    [Fact]
    public void ReshuffleStopsTheTimer()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain);
        s.Tick(0.25f);
        s.Reshuffle();
        s.Tick(0.25f); // starts it
        Assert.True(s.Sim.Reshuffling);
        while (s.Sim.Reshuffling)
        {
            s.Tick(0.01f);
            Assert.Equal(0.5f, s.Elapsed);
        }
        s.Tick(0.25f);
        Assert.Equal(0.75f, s.Elapsed);
        Assert.Equal(59.25f, s.TimeLeft);
    }

    [Fact]
    public void EndWorksDuringAReshuffleAndNoneStartsWhenOver()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain);
        s.Reshuffle();
        s.Tick(0.01f);
        Assert.True(s.Sim.Reshuffling);
        s.End();
        Assert.True(s.IsOver);

        s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain);
        s.End();
        s.Reshuffle();
        s.Tick(0.01f);
        s.Sim.Tick(0.01f); // not even a pending request
        Assert.False(s.Sim.Reshuffling);
    }

    // A whole game at a debug speed, 60 frames/s, with a swap on every 60th step.
    static (int Steps, int Score, string Board) Play(float speed)
    {
        var cfg = new GameConfig();
        var s = new GameSession(cfg, new Random(1), TestBoards.Types, LevelTests.Load("01-classic.txt"));
        int step = 0;
        while (!s.IsOver)
            for (int n = s.Steps(1 / 60f * speed); n > 0 && !s.IsOver; n--)
            {
                if (step++ % 60 == 0 && Matcher.FindMove(s.Sim.Board) is var (a, b)) s.TrySwap(a, b);
                s.Tick(1f / cfg.StepsPerSecond);
            }
        var log = new GameLog();
        log.Board(s.Sim.Board);
        return (step, s.Score, log.Visible.Single().Text);
    }

    [Fact]
    public void SameSeedAndSwapsGiveTheSameGameAtAnySpeed()
    {
        var normal = Play(1);
        Assert.True(normal.Score > 0);
        Assert.Equal(normal, Play(1 / 3f));
        Assert.Equal(normal, Play(8 / 4f));
    }

    // Recorded before there were levels.
    [Fact]
    public void ClassicPlaysAsBeforeLevels()
    {
        string board = string.Join('\n',
            [
                "G  Y  B  P  Y  G  G  R ",
                "B  G  B  R  G  B  B  B ",
                "P  Y  B  G  P  P  R  G ",
                "Y  R  .  Y  Y  G  R  R ",
                "G  G  P  Y  G  P- G  G-",
                "R  Y  Y  P  P  G  P  R ",
                "P  P- Y  G  R  G  G* Y ",
                "R  G  G  B  P  Y  B  Y ",
            ]);
        Assert.Equal((14401, 92340, board), Play(1));
    }

    [Fact]
    public void StepsLoseNoTime()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain);
        var rng = new Random(1);
        double time = 0;
        int steps = 0;
        for (int i = 0; i < 10_000; i++)
        {
            float frame = rng.NextSingle() * 0.03f; // many are shorter than one step
            time += frame;
            steps += s.Steps(frame);
            Assert.InRange(time * 240 - steps, -0.001, 1.001);
        }
    }
}
