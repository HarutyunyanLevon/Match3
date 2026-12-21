using System.Text.Json;
using Match3.Core;

namespace Match3.Tests;

public class GameConfigTests
{
    [Fact]
    public void ConfigJsonMatchesDefaults() =>
        Assert.Equal(JsonSerializer.Serialize(new GameConfig()), JsonSerializer.Serialize(GameConfig.Load(Path.Combine(AppContext.BaseDirectory, "config.json"))));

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
    [InlineData("Moves", 0)]
    [InlineData("Duration", 0)]
    [InlineData("Duration", -5)]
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

    const string Header = "id,symbol,layer,width,height,hp,can_fall,can_swap,can_match,has_color,can_block,hit_by_match,hit_by_near,hit_by_bonus,hit_by_above,effect,fires_on_swap,act,act_seconds,act_moves,collect,drop_chance";
    const string Slime = "slime,S,Main,2,1,3,0,0,0,0,1,0,1,1,0,fly,0,spread,1.5,2,0,0.3";

    [Fact]
    public void ColumnsAreFoundByHeader()
    {
        static string Reversed(string row) => string.Join(',', row.Split(',').Reverse());
        var slime = new PieceType("slime", 'S', Width: 2, Hp: 3, CanBlock: true, HitByNear: true, HitByBonus: true,
            Effect: Effect.Fly, Act: Act.Spread, ActSeconds: 1.5f, ActMoves: 2, DropChance: 0.3f);
        Assert.Equal(slime, PieceTypes.Parse([Reversed(Header), "", Reversed(Slime)])["slime"]);
    }

    [Theory]
    [InlineData("layer", "Top")]
    [InlineData("layer", "1")]
    [InlineData("width", "0")]
    [InlineData("height", "0")]
    [InlineData("hp", "0")]
    [InlineData("hp", "1.5")]
    [InlineData("can_fall", "yes")]
    [InlineData("effect", "boom")]
    [InlineData("act", "")]
    [InlineData("act_seconds", "-1")]
    [InlineData("act_moves", "-1")]
    [InlineData("drop_chance", "1.1")]
    [InlineData("drop_chance", "NaN")]
    [InlineData("symbol", "SS")]
    [InlineData("symbol", "")]
    [InlineData("symbol", ".")]
    [InlineData("symbol", ":")]
    [InlineData("symbol", "G", "duplicate")]
    [InlineData("id", "gem", "duplicate")]
    public void BadCellIsRejected(string column, string value, string problem = "bad value")
    {
        var row = Slime.Split(',');
        row[Array.IndexOf(Header.Split(','), column)] = value;
        string gem = Slime.Replace("slime,S", "gem,G");
        var error = Assert.Throws<InvalidDataException>(() => PieceTypes.Parse([Header, gem, string.Join(',', row)]));
        Assert.Equal($"pieces.csv line 3 ({row[0]}), {column}: {problem} '{value}'", error.Message);
    }

    [Fact]
    public void ExtraValueIsRejected() =>
        Assert.Equal("pieces.csv line 2 (slime), drop_chance: more values than columns",
            Assert.Throws<InvalidDataException>(() => PieceTypes.Parse([Header, Slime + ",1"])).Message);

    [Theory]
    [InlineData("", "hp: missing column")]
    [InlineData("hp,hp,", "hp: duplicate column")]
    [InlineData("hp,clickable,", "clickable: unknown column")]
    public void BadHeaderIsRejected(string hp, string problem)
    {
        var error = Assert.Throws<InvalidDataException>(() => PieceTypes.Parse([Header.Replace("hp,", hp), Slime]));
        Assert.Equal($"pieces.csv line 1 (header), {problem}", error.Message);
    }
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
        var s = new GameSession(new GameConfig { BoardSize = 6, Colors = 5 }, new Random(1), TestBoards.Types, TestBoards.Plain);
        Assert.Equal(6, s.Sim.Board.Size);
        Assert.False(s.Sim.Board.InBounds(new(6, 0)));
    }
}
