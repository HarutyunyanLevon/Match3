using Match3.Core;

namespace Match3.Tests;

// 2x2 squares and the Butterfly they make (docs/plans/mechanics.md, step 9).
public class SquareTests
{
    static readonly GameConfig Cfg = new();
    const float Dt = 0.01f;

    static Simulation Sim(Board b) => new(b, new Random(1), Cfg, TestBoards.Types, TestBoards.Plain.Spawn);
    static Board Full(params string[] rows) => TestBoards.WithSquares(TestBoards.Full(rows));

    static List<SimEvent> Run(Simulation s, float seconds)
    {
        var events = new List<SimEvent>();
        for (float t = 0; t < seconds; t += Dt) { s.Tick(Dt); events.AddRange(s.Events); }
        return events;
    }

    [Fact]
    public void ASquareIsFoundOnlyWhereSquaresAreOn()
    {
        var b = TestBoards.Parse("GRRG", "BRRB");
        Assert.Empty(Matcher.FindRuns(b));
        var run = Assert.Single(Matcher.FindRuns(TestBoards.WithSquares(b)));
        Assert.True(run.IsSquare);
        Assert.Equal([new(0, 1), new(0, 2), new(1, 1), new(1, 2)], run.Cells);
    }

    [Fact]
    public void OnlyIdleMatchableCandiesOfOneColourMakeASquare()
    {
        Assert.Empty(Matcher.FindRuns(TestBoards.WithSquares(TestBoards.Parse("RR", "Rr"))));
        Assert.Empty(Matcher.FindRuns(TestBoards.WithSquares(TestBoards.Parse("RR", "RG"))));
        Assert.Empty(Matcher.FindRuns(TestBoards.WithSquares(TestBoards.Parse("RR", "R.")))); // the edges too
        var b = TestBoards.WithSquares(TestBoards.Parse("RR", "RR"));
        b[0, 0] = new Piece(TestBoards.Bomb, PieceColor.Red);
        Assert.Single(Matcher.FindRuns(b));
        b[0, 0] = new Piece(TestBoards.ColorBall);
        Assert.Empty(Matcher.FindRuns(b));
        foreach (var c in b.Cells) b[c] = c.Row < 2 && c.Col < 2 ? new Piece(TestBoards.Stone with { CanMatch = true }) : null;
        Assert.Empty(Matcher.FindRuns(b)); // no colour
    }

    [Fact]
    public void ASwapThatMakesOnlyASquareStaysAndLeavesAButterflyWhereItWasMoved()
    {
        string[] rows = ["RRG", "RGR"];
        Assert.Contains(new SwappedBack(new(1, 1), new(1, 2)), Swap(TestBoards.Full(rows)));

        var b = Full(rows);
        Assert.NotNull(Matcher.FindMove(b));
        var events = Swap(b);
        Assert.Contains(new Swapped(new(1, 1), new(1, 2)), events);
        Assert.Contains(new Created(new(1, 1), TestBoards.Butterfly), events);
        Assert.Equal(4, events.Count(e => e is Killed));
        Assert.Equal((TestBoards.Butterfly, PieceColor.Red), (b[1, 1]!.Type, b[1, 1]!.Color));

        static List<SimEvent> Swap(Board b)
        {
            var s = Sim(b);
            Assert.True(s.TrySwap(new(1, 1), new(1, 2)));
            return Run(s, 2 * Cfg.SwapTime + 2 * Dt);
        }
    }

    [Fact]
    public void ASquareCountsAsAPossibleMove()
    {
        var b = TestBoards.Parse("RRG", "RGR");
        b[new Cell(0, 1), Layer.Cover] = new Piece(TestBoards.Ice); // or there would be runs to make
        b[0, 2] = new Piece(TestBoards.Box);
        Assert.Null(Matcher.FindMove(b));
        Assert.Equal((new Cell(1, 1), new Cell(1, 2)), Matcher.FindMove(TestBoards.WithSquares(b)));
    }

    // Without a swap the bonus goes to the crossing, else to the lowest-then-leftmost destroyed candy.
    [Theory]
    [InlineData(new[] { "RR", "RR" }, 1, 0, "butterfly")]
    [InlineData(new[] { "RRR", "RRG" }, 1, 0, "butterfly")]         // a run of 3 alone makes nothing
    [InlineData(new[] { "RRR", "RRR" }, 1, 0, "butterfly")]         // two squares and two runs: one bonus
    [InlineData(new[] { "RRRR", "RRG" }, 1, 0, "line_v")]           // Line over Butterfly
    [InlineData(new[] { "RR", "RR", "RG", "RG" }, 3, 0, "line_h")]
    [InlineData(new[] { "RRRRR", "RRG" }, 1, 0, "bomb")]            // Bomb over both
    [InlineData(new[] { "RRR", "RRG", "RGG" }, 0, 0, "bomb")]       // a crossing
    public void TheStrongestBonusWins(string[] rows, int r, int c, string type)
    {
        var s = Sim(Full(rows));
        s.Tick(Dt);
        var m = Assert.Single(s.Events.OfType<Matched>());
        int cells = rows.Sum(row => row.Count(x => x == 'R'));
        var (color, matched, kills) = Assert.Single(m.Groups);
        Assert.Equal((PieceColor.Red, cells, cells), (color!.Value, matched.Count, kills));
        Assert.Equal([new Created(new(r, c), TestBoards.Types[type])], s.Events.OfType<Created>());
    }

    [Fact]
    public void TheButterflyGoesToADestroyedCandy()
    {
        var b = Full("RR", "RR");
        b[new Cell(1, 0), Layer.Cover] = new Piece(TestBoards.Ice);
        var s = Sim(b);
        s.Tick(Dt);
        Assert.Equal([new Created(new(1, 1), TestBoards.Butterfly)], s.Events.OfType<Created>());
        Assert.Equal(3, s.Events.Count(e => e is Killed));
    }

    [Fact]
    public void ASquareHitsItsNeighbours()
    {
        var b = Full("RR", "RR");
        b[0, 2] = new Piece(TestBoards.Box);
        b[2, 0] = new Piece(TestBoards.Box);
        var s = Sim(b);
        s.Tick(Dt);
        Assert.Equal([new(0, 2), new(2, 0)], s.Events.OfType<Damaged>().Select(d => d.Cell));
    }
}
