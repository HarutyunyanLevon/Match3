using Match3.Core;

namespace Match3.Tests;

public class GeneratorTests
{
    [Fact]
    public void FilledBoardIsFullWithNoRunsAndAMove()
    {
        for (int seed = 0; seed < 1000; seed++)
        {
            var board = new Board(TestBoards.Size);
            Generator.Fill(board, new Random(seed), 5, TestBoards.Gem);
            for (int r = 0; r < TestBoards.Size; r++)
                for (int c = 0; c < TestBoards.Size; c++)
                    Assert.NotNull(board[r, c]);
            Assert.Empty(Matcher.FindRuns(board));
            Assert.NotNull(Matcher.FindMove(board));
        }
    }

    [Fact]
    public void ReshufflingADeadBoardGivesNoRunsAndAMove()
    {
        for (int seed = 0; seed < 1000; seed++)
        {
            // checkerboard of 4 colours in 2x2 tiles has no runs and no moves
            var row1 = "RGBYRGBY"; var row2 = "BYRGBYRG";
            var board = TestBoards.Parse(row1, row1, row2, row2, row1, row1, row2, row2);
            if (seed == 0) Assert.Null(Matcher.FindMove(board));
            var piece = board[0, 0];
            Generator.Fill(board, new Random(seed), 5, TestBoards.Gem);
            Assert.Same(piece, board[0, 0]); // pieces are recoloured in place
            Assert.Empty(Matcher.FindRuns(board));
            Assert.NotNull(Matcher.FindMove(board));
        }
    }
}
