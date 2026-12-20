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

    static Board With(Board board, PieceType type, int r, int c)
    {
        board[new Cell(r, c), type.Layer] = new Piece(type);
        return board;
    }

    [Theory]
    [InlineData("ice", 0, 0, true)]  // held, but only a part of the match
    [InlineData("ice", 0, 2, false)] // the gap
    [InlineData("ice", 0, 3, false)] // the mover
    [InlineData("box", 0, 2, false)]
    [InlineData("stone", 0, 2, false)]
    [InlineData("jelly", 0, 2, true)]
    public void OnlyFreePiecesMove(string type, int r, int c, bool move) =>
        Assert.Equal(move, Matcher.FindMove(With(TestBoards.Parse("RRGR"), TestBoards.Types[type], r, c)) != null);

    [Fact]
    public void AMoveMustHitSomething()
    {
        var board = TestBoards.Parse("RRGR");
        var hard = TestBoards.Gem with { HitByMatch = false };
        foreach (int c in new[] { 0, 1, 3 }) board[0, c] = new Piece(hard, PieceColor.Red);
        Assert.Null(Matcher.FindMove(board));
        Assert.NotNull(Matcher.FindMove(With(board, TestBoards.Ice, 0, 0)));
    }
}
