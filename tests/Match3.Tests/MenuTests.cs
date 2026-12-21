using Match3.Core;
using Match3.Game;
using Microsoft.Xna.Framework;

namespace Match3.Tests;

public class MenuTests
{
    [Fact]
    public void UpTo15LevelsFitTheWindowWithoutOverlaps()
    {
        for (int count = 1; count <= 15; count++)
        {
            List<Rectangle> parts = [.. Enumerable.Range(0, count).Select(i => Layout.MenuTile(i, count)), Layout.MenuSwitch(count), Layout.MenuSlider(count), Layout.PlayButton(count)];
            Assert.All(parts, r => Assert.True(Layout.GameView.Contains(r)));
            Assert.All(parts, r => Assert.Single(parts, o => o.Intersects(r)));
            Assert.InRange(Layout.TitlePos(count).Y, Layout.TitleFont / 2f, parts[0].Top - Layout.TitleFont / 2f);
            Assert.InRange(Layout.MenuGoalPos(count).Y, parts[count - 1].Bottom + Layout.MenuGoalFont / 2f, Layout.MenuSwitch(count).Top - Layout.MenuGoalFont / 2f);
            Assert.True(Layout.PlayButton(count).Bottom < Layout.HintPos.Y - Layout.HintFont / 2f);
        }
    }

    [Theory]
    [InlineData(1, 4, 5, -0.5f, 0)]
    [InlineData(0, 14, 5, -2, -1)]
    [InlineData(10, 14, 5, -1.5f, 1)] // the short last row is centred
    [InlineData(2, 3, 2, 0, 0.5f)]
    public void RowsAreCentred(int i, int count, int perRow, float x, float y) =>
        Assert.Equal(new Vector2(x, y), Layout.Spot(i, count, perRow));

    [Fact]
    public void GoalTextSaysWhatToDoAndTheLimit()
    {
        var level = TestBoards.Plain;
        Assert.Equal("Best score \u00b7 60 seconds", MenuScreen.GoalText(level, Limit.Time, 60));
        Assert.Equal("Break 12 ice \u00b7 25 moves", MenuScreen.GoalText(level with { Goals = [(TestBoards.Ice, 12)] }, Limit.Moves, 25));
        Assert.Equal("Break 2 boxes, clear 20 jellies, break 1 stone \u00b7 60 seconds",
            MenuScreen.GoalText(level with { Goals = [(TestBoards.Box, 2), (TestBoards.Jelly, 20), (TestBoards.Stone, 1)] }, Limit.Time, 60));
        Assert.Equal("Collect 5 cherries, pop 20 chameleons, clear all slime \u00b7 25 moves",
            MenuScreen.GoalText(level with { Goals = [(TestBoards.Cherry, 5), (TestBoards.Chameleon, 20), (TestBoards.Slime, Level.All)] }, Limit.Moves, 25));
        Assert.Equal("Pop 6 butterflies, pop 5 paints, use 4 colour balls \u00b7 25 moves",
            MenuScreen.GoalText(level with { Goals = [(TestBoards.Butterfly, 6), (TestBoards.Paint, 5), (TestBoards.ColorBall, 4)] }, Limit.Moves, 25));
        Assert.Equal("Clear all boxes \u00b7 25 moves", MenuScreen.GoalText(level with { Goals = [(TestBoards.Box, Level.All)] }, Limit.Moves, 25));
    }

    [Theory]
    [InlineData(0, 30)]
    [InlineData(1, 180)]
    [InlineData(-2, 30)] // clamped
    [InlineData(3, 180)]
    [InlineData(0.2f, 60)] // 30 + 0.2 * 150 = 60
    [InlineData(0.23f, 60)] // to the nearest step
    [InlineData(0.24f, 70)]
    public void SliderPicksWholeSteps(float part, int value)
    {
        Assert.Equal(value, Layout.TimeRange.At(part));
        Assert.Equal(value, Layout.TimeRange.At(Layout.TimeRange.Part(value)));
    }

    [Fact]
    public void SliderFollowsTheMouseAndStopsAtTheEnds()
    {
        var r = Layout.MenuSlider(14);
        Assert.Equal((0f, 1f, 0f, 1f), (Layout.SliderPart(r, r.Left), Layout.SliderPart(r, r.Right), Layout.SliderPart(r, -100), Layout.SliderPart(r, 2000)));
        Assert.Equal(0.5f, Layout.SliderPart(r, r.Center.X), 3);
        Assert.Equal((10, 60, 0f, 1f), (Layout.MovesRange.At(0), Layout.MovesRange.At(1), Layout.MovesRange.Part(5), Layout.MovesRange.Part(99)));
        Assert.True(r.Contains(Layout.SliderKnob(r, 0).ToPoint()) && r.Contains(Layout.SliderKnob(r, 1).ToPoint()));
    }

    [Theory]
    [InlineData(1, 1, 0)] // never damaged, only whole or gone
    [InlineData(0, 1, 0)]
    [InlineData(2, 2, 0)]
    [InlineData(1, 2, 2)]
    [InlineData(0, 2, 3)]
    [InlineData(8, 8, 0)]
    [InlineData(7, 8, 1)]
    [InlineData(5, 8, 2)]
    [InlineData(1, 8, 3)]
    public void CracksGrowAsHpFalls(int hp, int full, int stage) => Assert.Equal(stage, Shapes.CrackStage(hp, full));
}
