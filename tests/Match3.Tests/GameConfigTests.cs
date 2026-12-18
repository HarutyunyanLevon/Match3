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
    public void PiecesCsvHasGem() =>
        Assert.Equal(TestBoards.Gem, PieceTypes.Load(Path.Combine(AppContext.BaseDirectory, "pieces.csv"))["gem"]);
}
