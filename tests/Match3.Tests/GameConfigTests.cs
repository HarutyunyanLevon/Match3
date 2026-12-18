using Match3.Core;

namespace Match3.Tests;

public class GameConfigTests
{
    [Fact]
    public void ConfigJsonMatchesDefaults() =>
        Assert.Equal(new GameConfig(), GameConfig.Load(Path.Combine(AppContext.BaseDirectory, "config.json")));
}
