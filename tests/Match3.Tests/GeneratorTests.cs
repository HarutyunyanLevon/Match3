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

    static void AssertPlayable(Board board)
    {
        Assert.DoesNotContain(null, Colors(board));
        Assert.Empty(Matcher.FindRuns(board));
        Assert.NotNull(Matcher.FindMove(board));
    }

    static Board Rearranged(Board board, int seed)
    {
        Generator.Rearrange(board, new Random(seed), 5);
        return board;
    }

    [Fact]
    public void RearrangeKeepsEveryPieceAndColour()
    {
        for (int seed = 0; seed < 1000; seed++)
            foreach (var board in new[] { New(seed), TestBoards.Dead() })
            {
                var before = TestBoards.Pieces(board).ToDictionary(p => p!, p => p!.Color);
                Rearranged(board, seed);
                AssertPlayable(board);
                Assert.Equal(before.Keys.ToHashSet(), TestBoards.Pieces(board).ToHashSet()!);
                Assert.All(before, b => Assert.Equal(b.Value, b.Key.Color));
            }
    }

    [Fact]
    public void RearrangeIsDeterministic()
    {
        Assert.Equal(Colors(Rearranged(New(1), 7)), Colors(Rearranged(New(1), 7)));
        Assert.NotEqual(Colors(Rearranged(New(1), 7)), Colors(Rearranged(New(1), 8)));
    }

    // Boards that can't be played without new colours.
    [Theory]
    [InlineData("R", 8)]
    [InlineData("RG", 8)]
    [InlineData("RRRRRRRRRRRRRRRG", 8)] // 60 reds + 4 others
    [InlineData("RGBYP", 3)] // no colour has 3 pieces
    public void RearrangeRecoloursOddBoards(string pattern, int size)
    {
        for (int seed = 0; seed < 500; seed++)
        {
            var board = new Board(size);
            for (int i = 0; i < size * size; i++)
                board[i / size, i % size] = new Piece(i % 2 == 0 ? TestBoards.Bomb : TestBoards.LineH,
                    Enum.GetValues<PieceColor>().First(color => color.ToString()[0] == pattern[i % pattern.Length]));
            var before = TestBoards.Pieces(board).ToHashSet();
            AssertPlayable(Rearranged(board, seed));
            Assert.Equal(before, TestBoards.Pieces(board).ToHashSet());
        }
    }
}
