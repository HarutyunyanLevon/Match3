using Match3.Core;

namespace Match3.Tests;

public class GameSessionTests
{
    [Fact]
    public void StartsAt60WithFullMatchlessBoard()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types);
        Assert.Equal(60f, s.TimeLeft);
        Assert.False(s.IsOver);
        for (int r = 0; r < TestBoards.Size; r++)
            for (int c = 0; c < TestBoards.Size; c++)
                Assert.NotNull(s.Sim.Board[r, c]);
        Assert.Empty(Matcher.FindRuns(s.Sim.Board));
    }

    [Fact]
    public void Ticking60sEndsTheGameAndFreezesIt()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types);
        for (int i = 0; i < 120; i++) s.Tick(0.5f);
        Assert.True(s.IsOver);
        Assert.Equal(0f, s.TimeLeft);

        var (a, b) = Matcher.FindMove(s.Sim.Board)!.Value;
        Assert.False(s.TrySwap(a, b));
        var before = s.Sim.Board[a];
        int score = s.Sim.Score;
        s.Tick(1f);
        Assert.Same(before, s.Sim.Board[a]);
        Assert.Equal(score, s.Sim.Score);
        Assert.Equal(0f, s.TimeLeft);
    }
}
