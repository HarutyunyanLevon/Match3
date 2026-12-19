using System.Text.Json;
using Match3.Core;

namespace Match3.Tests;

public class GameConfigTests
{
    [Fact]
    public void ConfigJsonMatchesDefaults() =>
        Assert.Equal(new GameConfig(), GameConfig.Load(Path.Combine(AppContext.BaseDirectory, "config.json")));

    [Fact]
    public void ConfigJsonListsEveryValue() =>
        Assert.Equal(typeof(GameConfig).GetProperties().Select(p => p.Name),
            JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "config.json"))).RootElement.EnumerateObject().Select(p => p.Name));

    [Fact]
    public void StepsPerSecondIsLoaded()
    {
        string path = Path.GetTempFileName();
        File.WriteAllText(path, """{ "StepsPerSecond": 120 }""");
        Assert.Equal(new GameConfig { StepsPerSecond = 120 }, GameConfig.Load(path));
        File.Delete(path);
    }

    [Theory]
    [InlineData("Colors", 4)]
    [InlineData("Colors", 6)]
    [InlineData("MinMoves", 0)]
    [InlineData("MinMoves", 9)]
    [InlineData("StepsPerSecond", 0)]
    public void BadValueIsRejected(string key, int value)
    {
        string path = Path.GetTempFileName();
        File.WriteAllText(path, $$"""{ "{{key}}": {{value}} }""");
        var error = Assert.Throws<InvalidDataException>(() => GameConfig.Load(path));
        Assert.StartsWith($"{key} must be", error.Message);
        Assert.EndsWith($"not {value}", error.Message);
        File.Delete(path);
    }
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
