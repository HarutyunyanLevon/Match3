using Match3.Core;

namespace Match3.Tests;

public class MatcherTests
{
    [Fact]
    public void RowRun()
    {
        var runs = Matcher.FindRuns(TestBoards.Parse("GRRRB"));
        var run = Assert.Single(runs);
        Assert.True(run.IsHorizontal);
        Assert.Equal([new(0, 1), new(0, 2), new(0, 3)], run.Cells);
    }

    [Fact]
    public void BonusMatchesGemsOfItsColour()
    {
        var board = TestBoards.Parse("GRRRB");
        board[0, 2] = new Piece(TestBoards.LineV, PieceColor.Red);
        Assert.Equal([new(0, 1), new(0, 2), new(0, 3)], Assert.Single(Matcher.FindRuns(board)).Cells);
    }

    [Fact]
    public void ColumnRun()
    {
        var runs = Matcher.FindRuns(TestBoards.Parse("B", "B", "B", "G"));
        var run = Assert.Single(runs);
        Assert.False(run.IsHorizontal);
        Assert.Equal([new(0, 0), new(1, 0), new(2, 0)], run.Cells);
    }

    [Fact]
    public void CrossSharesCell()
    {
        var runs = Matcher.FindRuns(TestBoards.Parse(".Y.", "YYY", ".Y."));
        Assert.Equal(2, runs.Count);
        Assert.Equal(5, runs.SelectMany(r => r.Cells).Distinct().Count());
    }

    [Fact]
    public void RunOfFiveIsOneRun()
    {
        var run = Assert.Single(Matcher.FindRuns(TestBoards.Parse("PPPPP")));
        Assert.Equal(5, run.Cells.Count);
    }

    [Fact]
    public void MovingPiecesAndGapsBreakRuns()
    {
        Assert.Empty(Matcher.FindRuns(TestBoards.Parse("RRrRR", "GG.GG")));
    }

    [Fact]
    public void NoMatches()
    {
        Assert.Empty(Matcher.FindRuns(TestBoards.Parse("RRGGB", "GBRYP")));
    }
}
