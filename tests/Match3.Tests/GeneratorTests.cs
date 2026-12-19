using Match3.Core;

namespace Match3.Tests;

public class GeneratorTests
{
    static Board New(int seed, int minMoves = 5)
    {
        var board = new Board(TestBoards.Size);
        Generator.Fill(board, new Random(seed), new GameConfig { MinMoves = minMoves }, TestBoards.Gem);
        return board;
    }

    static IEnumerable<PieceColor?> Colors(Board board) =>
        from r in Enumerable.Range(0, board.Size) from c in Enumerable.Range(0, board.Size) select board[r, c]?.Color;

    // Tries every adjacent swap (right and down).
    static int CountMoves(Board board)
    {
        int moves = 0;
        for (int r = 0; r < board.Size; r++)
            for (int c = 0; c < board.Size; c++)
                foreach (var b in new[] { new Cell(r, c + 1), new Cell(r + 1, c) })
                {
                    var a = new Cell(r, c);
                    if (!board.InBounds(b)) continue;
                    (board[a], board[b]) = (board[b], board[a]);
                    if (Matcher.FindRuns(board).Count > 0) moves++;
                    (board[a], board[b]) = (board[b], board[a]);
                }
        return moves;
    }

    [Theory]
    [InlineData(5)]
    [InlineData(8)]
    public void NewBoardIsFullWithNoRunsAndMinMoves(int minMoves)
    {
        var seen = new int[5];
        for (int seed = 0; seed < 1000; seed++)
        {
            var board = New(seed, minMoves);
            Assert.DoesNotContain(null, Colors(board));
            Assert.Empty(Matcher.FindRuns(board));
            Assert.InRange(CountMoves(board), minMoves, int.MaxValue);
            foreach (var color in Colors(board)) seen[(int)color!]++;
        }
        Assert.All(seen, n => Assert.InRange(n, 64_000 * 0.18, 64_000 * 0.22)); // a fifth each
    }

    [Fact]
    public void SameSeedGivesTheSameBoard()
    {
        Assert.Equal(Colors(New(1)), Colors(New(1)));
        Assert.NotEqual(Colors(New(1)), Colors(New(2)));
    }

    [Fact]
    public void BoardTooSmallForMinMovesThrows() =>
        Assert.Contains("MinMoves", Assert.Throws<InvalidOperationException>(() =>
            Generator.Fill(new Board(4), new Random(1), new GameConfig(), TestBoards.Gem)).Message);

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
            Generator.Fill(board, new Random(seed), new GameConfig(), TestBoards.Gem);
            Assert.Same(piece, board[0, 0]); // pieces are recoloured in place
            Assert.Empty(Matcher.FindRuns(board));
            Assert.NotNull(Matcher.FindMove(board));
        }
    }
}
