using Match3.Core;

namespace Match3.Tests;

public class MoveFinderTests
{
    [Fact]
    public void FindsHorizontalMove()
    {
        var board = TestBoards.Parse("RRGR");
        Assert.Equal((new Cell(0, 2), new Cell(0, 3)), Matcher.FindMove(board));
    }

    [Fact]
    public void FindsVerticalMove()
    {
        var board = TestBoards.Parse("R", "R", "G", "R");
        Assert.Equal((new Cell(2, 0), new Cell(3, 0)), Matcher.FindMove(board));
    }

    [Fact]
    public void NoMove_ReturnsNull_AndLeavesBoardIntact()
    {
        var board = TestBoards.Parse("RGBY", "BYRG", "RGBY", "BYRG");
        var before = board[0, 0];
        Assert.Null(Matcher.FindMove(board));
        Assert.Same(before, board[0, 0]);
    }
}
