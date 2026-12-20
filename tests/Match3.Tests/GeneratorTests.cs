using Match3.Core;

namespace Match3.Tests;

public class GeneratorTests
{
    static Board New(int seed, int minMoves = 5, bool squares = false)
    {
        var board = new Board(TestBoards.Size) { Squares = squares };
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
    [InlineData(5, false)]
    [InlineData(8, false)]
    [InlineData(5, true)]
    [InlineData(8, true)]
    public void NewBoardIsFullWithNoRunsAndMinMoves(int minMoves, bool squares)
    {
        var seen = new int[5];
        for (int seed = 0; seed < 300; seed++)
        {
            var board = New(seed, minMoves, squares);
            Assert.DoesNotContain(null, Colors(board));
            Assert.Empty(Matcher.FindRuns(board));
            Assert.InRange(CountMoves(board), minMoves, int.MaxValue);
            foreach (var color in Colors(board)) seen[(int)color!]++;
        }
        Assert.All(seen, n => Assert.InRange(n, 300 * 64 * 0.18, 300 * 64 * 0.22)); // a fifth each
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

    // Random boxes, stones, ice and jelly, each on this part of the cells.
    internal static Board Layout(Random rng, double density) => Layout(rng, density, TestBoards.Box, TestBoards.Stone, TestBoards.Ice, TestBoards.Jelly);
    internal static Board Layout(Random rng, double density, params PieceType[] types)
    {
        var board = new Board(TestBoards.Size);
        foreach (var cell in board.Cells)
            foreach (var type in types)
                if (rng.NextDouble() < density && board.Fits(cell, type)) board[cell, type.Layer] = new Piece(type);
        return board;
    }

    static (Piece? Piece, PieceColor? Color)[] Layers(Board board) =>
        [.. from layer in Enum.GetValues<Layer>() from cell in board.Cells select (board[cell, layer], board[cell, layer]?.Color)];

    [Theory]
    [InlineData(0.05, 5, false), InlineData(0.15, 1, false), InlineData(0.3, 1, false)]
    [InlineData(0.05, 5, true), InlineData(0.15, 1, true), InlineData(0.3, 1, true)]
    public void FillWorksAroundBlockers(double density, int minMoves, bool squares)
    {
        int filled = 0;
        for (int seed = 0; seed < 120; seed++)
        {
            var board = Layout(new Random(seed), density);
            if (squares) board = TestBoards.WithSquares(board);
            var before = Layers(board);
            try { Generator.Fill(board, new Random(seed), new GameConfig(), TestBoards.Gem); }
            catch (InvalidOperationException e)
            {
                Assert.Contains("MinMoves", e.Message);
                Assert.Null(Matcher.FindMove(board));
                continue;
            }
            filled++;
            Assert.All(before.Zip(Layers(board)), p => Assert.True(p.First.Piece == null || p.First == p.Second));
            Assert.All(board.Cells, cell => Assert.True(board[cell] is { } p && p.Type.HasColor == (p.Color != null)));
            Assert.Empty(Matcher.FindRuns(board));
            Assert.InRange(CountFreeMoves(board), minMoves, int.MaxValue);
        }
        Assert.InRange(filled, density < 0.3 ? 120 : 60, 120);

        static int CountFreeMoves(Board board)
        {
            int moves = 0;
            foreach (var a in board.Cells)
                foreach (var b in new[] { new Cell(a.Row, a.Col + 1), new Cell(a.Row + 1, a.Col) })
                {
                    if (!board.InBounds(b) || !board.CanSwap(a) || !board.CanSwap(b)) continue;
                    (board[a], board[b]) = (board[b], board[a]);
                    if (Matcher.FindRuns(board).Count > 0) moves++;
                    (board[a], board[b]) = (board[b], board[a]);
                }
            return moves;
        }
    }

    [Fact]
    public void FillThrowsWhenNoMoveFits()
    {
        var board = new Board(TestBoards.Size);
        foreach (var cell in board.Cells.Where(cell => cell.Row > 1 || cell.Col > 1)) board[cell] = new Piece(TestBoards.Box);
        Assert.Contains("MinMoves", Assert.Throws<InvalidOperationException>(() => Generator.Fill(board, new Random(1), new GameConfig(), TestBoards.Gem)).Message);
    }

    [Theory]
    [InlineData(0.05, false), InlineData(0.15, false), InlineData(0.3, false)]
    [InlineData(0.05, true), InlineData(0.15, true), InlineData(0.3, true)]
    public void RearrangeMovesOnlyFreePieces(double density, bool squares)
    {
        int done = 0;
        for (int seed = 0; seed < 120; seed++)
        {
            var rng = new Random(seed);
            var board = Layout(rng, density);
            if (squares) board = TestBoards.WithSquares(board);
            foreach (var cell in board.Cells.Where(cell => board[cell] == null)) // no runs, but maybe no moves either
                do board[cell] = new Piece(TestBoards.Gem, Generator.RandomColor(rng, 5));
                while (Matcher.FindRuns(board).Count > 0);
            var before = Layers(board);
            var main = TestBoards.Pieces(board).ToHashSet();
            var still = board.Cells.Where(cell => !board.CanSwap(cell)).ToDictionary(cell => cell, cell => (board[cell], board[cell]!.Color));
            if (!Generator.Rearrange(board, rng, 5))
            {
                Assert.Equal(before, Layers(board));
                Assert.Null(Matcher.FindMove(board));
                continue;
            }
            done++;
            AssertHasMove(board);
            Assert.All(still, s => Assert.Equal(s.Value, (board[s.Key], board[s.Key]!.Color)));
            Assert.Equal(main, TestBoards.Pieces(board).ToHashSet());
            Assert.All(board.Cells, cell => Assert.Equal(board[cell]!.Type.HasColor, board[cell]!.Color != null));
        }
        Assert.InRange(done, density < 0.3 ? 120 : 60, 120);
    }

    static void AssertHasMove(Board board)
    {
        Assert.Empty(Matcher.FindRuns(board));
        Assert.NotNull(Matcher.FindMove(board));
    }

    // Boxes but for one move shape: the free pieces must take the colour of the held ones.
    [Fact]
    public void RearrangeRecoloursToMatchHeldCandies()
    {
        var board = TestBoards.Parse("RRGB");
        foreach (var cell in board.Cells.Where(cell => board[cell] == null)) board[cell] = new Piece(TestBoards.Box);
        board[new Cell(0, 0), Layer.Cover] = new Piece(TestBoards.Ice);
        board[new Cell(0, 1), Layer.Cover] = new Piece(TestBoards.Ice);
        Assert.True(Generator.Rearrange(board, new Random(1), 5));
        AssertHasMove(board);
        Assert.Equal(PieceColor.Red, board[0, 3]!.Color);
    }

    static void AssertPlayable(Board board)
    {
        Assert.DoesNotContain(null, Colors(board));
        AssertHasMove(board);
    }

    static Board Rearranged(Board board, int seed)
    {
        Generator.Rearrange(board, new Random(seed), 5);
        return board;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RearrangeKeepsEveryPieceAndColour(bool squares)
    {
        for (int seed = 0; seed < 1000; seed++)
            foreach (var board in new[] { New(seed, squares: squares), squares ? TestBoards.WithSquares(TestBoards.Dead()) : TestBoards.Dead() })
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
            var board = new Board(size) { Squares = seed % 2 == 1 };
            for (int i = 0; i < size * size; i++)
                board[i / size, i % size] = new Piece(i % 2 == 0 ? TestBoards.Bomb : TestBoards.LineH,
                    Enum.GetValues<PieceColor>().First(color => color.ToString()[0] == pattern[i % pattern.Length]));
            var before = TestBoards.Pieces(board).ToHashSet();
            AssertPlayable(Rearranged(board, seed));
            Assert.Equal(before, TestBoards.Pieces(board).ToHashSet());
        }
    }
}
