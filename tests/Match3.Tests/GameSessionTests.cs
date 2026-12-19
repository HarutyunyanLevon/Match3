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
        int score = s.Score;
        s.Tick(1f);
        Assert.Same(before, s.Sim.Board[a]);
        Assert.Equal(score, s.Score);
        Assert.Equal(0f, s.TimeLeft);
    }

    [Fact]
    public void DestroyAllScoresEveryPiece()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types);
        s.DestroyAll();
        Assert.Equal(0, s.Score);
        s.Tick(0.01f);
        Assert.Equal(640, s.Score);
    }

    [Fact]
    public void EndStopsTheGameAtOnceAndKeepsTheTimePlayed()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types);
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
}
