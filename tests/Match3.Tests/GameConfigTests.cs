using Match3.Core;

namespace Match3.Tests;

public class GameConfigTests
{
    [Fact]
    public void ConfigJsonMatchesDefaults() =>
        Assert.Equal(new GameConfig(), GameConfig.Load(Path.Combine(AppContext.BaseDirectory, "config.json")));
}

public class PieceTypesTests
{
    [Fact]
    public void PiecesCsvHasGemAndBonuses() =>
        Assert.Equal(TestBoards.Types, PieceTypes.Load(Path.Combine(AppContext.BaseDirectory, "pieces.csv")));
}

public class BoardTests
{
    static readonly Cell C = new(0, 0);

    [Fact]
    public void TopPrefersCoverThenMainThenNull()
    {
        var b = new Board(TestBoards.Size);
        Assert.Null(b.Top(C));
        var main = new Piece(TestBoards.Gem, PieceColor.Red);
        b[C] = main;
        Assert.Same(main, b.Top(C));
        Assert.Same(main, b[C, Layer.Main]);
        var cover = new Piece(TestBoards.Gem, null);
        b[C, Layer.Cover] = cover;
        Assert.Same(cover, b.Top(C));
    }

    [Fact]
    public void SessionBoardSizeComesFromConfig()
    {
        var s = new GameSession(new GameConfig { BoardSize = 6, Colors = 5 }, new Random(1), TestBoards.Types);
        Assert.Equal(6, s.Sim.Board.Size);
        Assert.False(s.Sim.Board.InBounds(new(6, 0)));
    }
}
