using System.Numerics;
using Match3.Core;
using Match3.Game;

namespace Match3.Tests;

// Pieces larger than one cell that do not fall (docs/plans/mechanics.md, step 10).
public class LargePieceTests
{
    static readonly GameConfig Cfg = new();
    const float Dt = 0.01f;
    static readonly PieceType Cake = TestBoards.Cake;

    static Simulation Sim(Board b, Dictionary<string, PieceType>? types = null) => new(b, new Random(1), Cfg, types ?? TestBoards.Types, TestBoards.Plain.Spawn);

    static Piece Put(Board b, PieceType type, int r, int c, PieceColor? color = null)
    {
        var p = new Piece(type, color);
        b[new Cell(r, c), type.Layer] = p;
        return p;
    }

    static List<SimEvent> Run(Simulation s, float seconds)
    {
        var events = new List<SimEvent>();
        for (float t = 0; t < seconds; t += Dt)
        {
            s.Tick(Dt);
            events.AddRange(s.Events);
            TestBoards.AssertWhole(s.Board);
        }
        return events;
    }

    [Theory]
    [InlineData(2, 2), InlineData(1, 3), InlineData(3, 2), InlineData(8, 8)]
    public void TheBoardKeepsItWhole(int width, int height)
    {
        var type = Cake with { Width = width, Height = height };
        foreach (var layer in Enum.GetValues<Layer>())
        {
            var b = new Board(TestBoards.Size);
            var at = new Cell(TestBoards.Size - height, TestBoards.Size - width);
            Assert.True(b.Fits(at, type));
            Assert.False(b.Fits(at with { Row = at.Row + 1 }, type) || b.Fits(at with { Col = at.Col + 1 }, type) || b.Fits(new(-1, 0), type) || b.Fits(new(1, 1), type with { Width = int.MaxValue }));
            foreach (var cell in type.CellsFrom(at))
            {
                var p = b[at, layer] = new Piece(type with { Layer = layer });
                TestBoards.AssertWhole(b);
                Assert.All(type.CellsFrom(at), c => Assert.Equal(at, b.Origin(c, layer)));
                Assert.Equal([(at, p)], b.Pieces(layer));
                b[cell, layer] = new Piece(TestBoards.Gem); // on any part of it: all of it goes
                Assert.Single(b.Cells, c => b[c, layer] != null);
                b[cell, layer] = null;
            }
        }
    }

    [Fact]
    public void AnotherLargePieceOnAPartTakesAllOfTheOldOne()
    {
        var b = new Board(TestBoards.Size);
        foreach (var (r, c) in new[] { (2, 2), (2, 4), (4, 2) }) Put(b, Cake, r, c);
        var p = Put(b, Cake, 3, 3);
        TestBoards.AssertWhole(b);
        Assert.Equal([(new(3, 3), p)], b.Pieces(Layer.Main));
    }

    // An L of reds along two sides of it.
    [Fact]
    public void AMatchHitsItOnce()
    {
        var b = TestBoards.Full("RRRG", "RGBY", "RBYG");
        var cake = Put(b, Cake, 1, 1);
        var events = Run(Sim(b), Dt);
        Assert.Equal([new Damaged(new(1, 1), Cake, 7)], events.OfType<Damaged>());
        Assert.Equal(7, cake.Hp);
    }

    [Fact]
    public void TwoMatchesHitItTwice()
    {
        var b = TestBoards.Full("RRRG", "", "", "BBB");
        var cake = Put(b, Cake, 1, 0);
        Assert.Equal(2, Run(Sim(b), Dt).OfType<Matched>().Single().Groups.Count);
        Assert.Equal(6, cake.Hp);
    }

    // The bomb covers two of its cells, the line flies through two.
    [Theory]
    [InlineData("bomb"), InlineData("line_h")]
    public void ABlastOrAFlightHitsItOnce(string bonus)
    {
        var b = TestBoards.Full("", "", "R", "R", "R");
        Put(b, TestBoards.Types[bonus], 3, 0, PieceColor.Red);
        var cake = Put(b, Cake with { HitByNear = false }, 3, bonus == "bomb" ? 1 : 4);
        var s = Sim(b);
        Run(s, 0.6f);
        Assert.Equal(7, cake.Hp);
    }

    [Fact]
    public void ACoverProtectsOnlyTheCellItIsOn()
    {
        int Hp(params (int, int)[] iced)
        {
            var b = TestBoards.Full("", "", "R", "R", "R");
            Put(b, TestBoards.Bomb, 3, 0, PieceColor.Red);
            var cake = Put(b, Cake with { HitByNear = false }, 3, 1);
            foreach (var (r, c) in iced) Put(b, TestBoards.Ice, r, c);
            Run(Sim(b), Cfg.BombDelay + 2 * Dt);
            Assert.All(iced, at => Assert.Equal(at.Item2 == 1 ? 1 : 2, b[new Cell(at.Item1, at.Item2), Layer.Cover]!.Hp)); // column 2 is out of reach
            return cake.Hp;
        }
        Assert.Equal(7, Hp((3, 1)));
        Assert.Equal(8, Hp((3, 1), (4, 1)));
        Assert.Equal(7, Hp((3, 2), (4, 2)));
    }

    // A butterfly flies to its middle, and is stopped only by covers on all its cells.
    [Theory]
    [InlineData(0), InlineData(1), InlineData(4)]
    public void AButterflyHitsIt(int iced)
    {
        var b = TestBoards.Full("RRR");
        Put(b, TestBoards.Butterfly, 0, 1, PieceColor.Red);
        var cake = Put(b, Cake, 4, 4);
        foreach (var c in Cake.CellsFrom(new(4, 4)).Take(iced)) Put(b, TestBoards.Ice, c.Row, c.Col);
        var s = Sim(b);
        s.Wanted = t => t.Id == "cake";
        Run(s, Dt);
        var flyer = Assert.Single(s.Flyers);
        var last = flyer.Pos;
        while (s.Flyers.Count > 0)
        {
            last = flyer.Pos;
            Run(s, Dt);
        }
        Assert.Equal(iced == 4 ? 8 : 7, cake.Hp);
        if (iced == 0) Assert.True(Vector2.Distance(last, new(4.5f, 4.5f)) < 2 * Cfg.FlySpeed * Dt);
        else if (iced == 4) Assert.Equal(3 * 2 + 1, Cake.CellsFrom(new(4, 4)).Sum(c => b[c, Layer.Cover]!.Hp));
    }

    // No cell of a large piece makes it a likelier target than a small one.
    [Fact]
    public void AButterflyCountsItOnce()
    {
        int cakes = 0;
        for (int seed = 0; seed < 200; seed++)
        {
            var b = TestBoards.Full("RRR");
            Put(b, TestBoards.Butterfly, 0, 1, PieceColor.Red);
            var cake = Put(b, Cake, 4, 4);
            Put(b, TestBoards.Box, 7, 0);
            var s = new Simulation(b, new Random(seed), Cfg, TestBoards.Types, TestBoards.Plain.Spawn) { Wanted = t => t.Id is "cake" or "box" };
            s.Tick(Dt);
            while (s.Flyers.Count > 0) s.Tick(Dt);
            if (cake.Hp < 8) cakes++;
        }
        Assert.InRange(cakes, 75, 125);
    }

    [Theory]
    [InlineData(2, 2), InlineData(1, 3), InlineData(3, 2)]
    public void ItDiesAsOneAndLeavesOneDrop(int width, int height)
    {
        var type = Cake with { Id = "big", Symbol = 'b', Width = width, Height = height, Hp = 1 };
        var types = new Dictionary<string, PieceType>(TestBoards.Types) { ["big"] = type };
        var b = TestBoards.WithSquares(TestBoards.Full("RRR"));
        Put(b, type, 1, 0);
        var covered = type.CellsFrom(new(1, 0)).ToList();
        foreach (var c in covered) Put(b, TestBoards.Jelly, c.Row, c.Col);
        Put(b, TestBoards.Jelly, 7, 7);
        var g = new GameSession(Cfg, Sim(b, types), TestBoards.Plain with { Goals = [(type, 2), (TestBoards.Jelly, Level.All)] });
        g.Tick(Dt);
        Assert.Equal([new Killed(new(1, 0), type, null, 1)], g.Sim.Events.OfType<Killed>().Where(k => k.Type == type));
        Assert.Equal(covered, g.Sim.Events.OfType<Killed>().Where(k => k.Type == TestBoards.Jelly).Select(k => k.Cell)); // each once
        Assert.Equal([(type, 1), (TestBoards.Jelly, 1)], g.GoalsLeft);
        Assert.Equal((3 + 1 + covered.Count) * Cfg.PointsPerPiece, g.Score);
        Assert.Equal(PieceState.Dying, b[covered[^1]]!.State);

        var events = new List<SimEvent>();
        for (int i = 0; b[1, 0]?.Type == type; i++)
        {
            Assert.All(covered, c => Assert.Equal(type, b[c]!.Type));
            Assert.InRange(i * Dt, 0, Cfg.DeathTime + Dt); // not faster with more cells either
            if (i > 0) Assert.InRange(b[1, 0]!.Progress, (i - 1) * Dt / Cfg.DeathTime, (i + 1) * Dt / Cfg.DeathTime);
            g.Tick(Dt);
            events.AddRange(g.Sim.Events);
        }
        var drop = Assert.Single(events.OfType<Dropped>()).Cell;
        Assert.Contains(drop, covered);
        Assert.Equal(3 + covered.Count + 1, events.OfType<Destroyed>().Count()); // the match, the jellies and it
        Assert.DoesNotContain(TestBoards.Pieces(b), p => p?.Type == type);
        events = Run(g.Sim, 5);
        Assert.Empty(events.OfType<Dropped>());
        Assert.True(g.Sim.AllIdle());
    }

    [Fact]
    public void DestroyEverythingKillsItOnce()
    {
        var b = TestBoards.Full();
        Put(b, Cake, 3, 3);
        var s = Sim(b);
        s.DestroyAll();
        Assert.Equal(61, Run(s, Dt).OfType<Killed>().Count());
        Run(s, 4);
        Assert.True(s.AllIdle());
    }

    [Theory]
    [InlineData(Layer.Cover, Cause.Match), InlineData(Layer.Bottom, Cause.Above)]
    public void LargeCoversAndBottomsAreHitOnceToo(Layer layer, Cause cause)
    {
        var type = new PieceType("big", 'b', layer, 2, 2, 3, CanBlock: true, HitByMatch: cause == Cause.Match, HitByAbove: cause == Cause.Above);
        var b = TestBoards.Full("RRR");
        var big = Put(b, type, 0, 0);
        var events = Run(Sim(b), Dt);
        // A cover is hit by the match; what is under dying candies is hit by each of them.
        Assert.Equal(layer == Layer.Cover ? 2 : 1, big.Hp);
        Assert.Equal(layer == Layer.Cover ? 1 : 3, events.OfType<Killed>().Count());
        if (layer == Layer.Cover) Assert.False(Sim(b).TrySwap(new(1, 1), new(2, 1)));
    }

    [Fact]
    public void ALargePieceThatDiesHitsALargeBottomOnce()
    {
        var b = TestBoards.Full("RRR");
        Put(b, Cake with { Hp = 1 }, 1, 0);
        var big = Put(b, new PieceType("big", 'b', Layer.Bottom, 2, 2, 3, HitByAbove: true), 1, 0);
        Run(Sim(b), Dt);
        Assert.Equal(2, big.Hp);
    }

    // Whatever the table says, it stays where it is and takes no part in matches.
    [Fact]
    public void ItNeverFallsSwapsOrMatches()
    {
        var type = TestBoards.Gem with { Width = 2, Height = 2 };
        var b = TestBoards.WithSquares(TestBoards.Full("", "", "...R"));
        var big = Put(b, type, 2, 1, PieceColor.Red);
        for (int r = 4; r < 8; r++) b[r, 1] = b[r, 2] = null;
        var s = Sim(b);
        Assert.False(s.TrySwap(new(2, 2), new(2, 3)));
        Assert.DoesNotContain(Run(s, 5).OfType<Killed>(), k => k.Type == type);
        Assert.Equal((new(2, 1), Vector2.Zero), (b.Origin(new(3, 2), Layer.Main), big.Offset));
        s.Reshuffle();
        Run(s, 3);
        Assert.Same(big, b[3, 2]);
        Assert.True(s.AllIdle());
    }

    [Fact]
    public void ReshuffleLeavesItInPlace()
    {
        var b = TestBoards.Dead();
        var cake = Put(b, Cake, 2, 2);
        var s = Sim(b);
        s.Reshuffle();
        Assert.Single(Run(s, Dt).OfType<ReshuffleStarted>());
        while (s.Reshuffling)
        {
            Run(s, Dt);
            Assert.Equal((new(2, 2), Vector2.Zero), (b.Origin(new(3, 3), Layer.Main), cake.Offset));
        }
        Assert.Equal(PieceState.Idle, cake.State);
        Assert.NotNull(Matcher.FindMove(b));
    }

    [Fact]
    public void PiecesThatActCountOncePerTurn()
    {
        var big = new PieceType("big", 'b', Width: 2, Height: 2, HasColor: true, Act: Act.Recolor, ActSeconds: 1);
        var blob = big with { Id = "blob", Symbol = 'o', HasColor = false, Act = Act.Spread };
        var b = TestBoards.Full();
        Put(b, big, 1, 1, PieceColor.Red);
        Put(b, big, 5, 5, PieceColor.Red);
        Put(b, TestBoards.Ice, 6, 6); // one held cell keeps it from acting
        Put(b, blob, 1, 5);
        var events = Run(Sim(b, new(TestBoards.Types) { ["big"] = big, ["blob"] = blob }), 1.5f);
        Assert.Equal(new(1, 1), Assert.Single(events.OfType<Recolored>()).Cell);
        Assert.Empty(events.OfType<Spread>());
    }

    [Fact]
    public void PlacingPutsItsTopLeftCellThere()
    {
        var b = TestBoards.Full();
        var s = Sim(b);
        Assert.True(s.Place(new(6, 6), Cake, null));
        Assert.Equal(new(6, 6), b.Origin(new(7, 7), Layer.Main));
        foreach (var at in new Cell[] { new(7, 0), new(0, 7), new(-1, 0), new(0, 8) }) Assert.False(s.Place(at, Cake, null));
        Assert.True(s.Place(new(5, 5), Cake, null)); // over a part of the first
        TestBoards.AssertWhole(b);
        Assert.Single(b.Pieces(Layer.Main), p => p.Piece.Type == Cake);
        Assert.True(s.Place(new(6, 6), TestBoards.Gem, PieceColor.Red));
        TestBoards.AssertWhole(b);
        Assert.DoesNotContain(b.Pieces(Layer.Main), p => p.Piece.Type == Cake);
        Run(s, 4);
        b[1, 1]!.State = PieceState.Dying;
        Assert.False(s.Place(new(0, 0), Cake, null)); // its last cell is busy
        Assert.True(s.Place(new(0, 2), Cake, null));
    }

    [Fact]
    public void TheLogPrintsItsLetterInEveryCell()
    {
        var b = TestBoards.Full();
        Put(b, Cake, 0, 0);
        var log = new GameLog();
        log.Board(b);
        Assert.All(log.Visible.Single().Text.Split('\n')[..2], row => Assert.StartsWith("#C #C ", row));
    }

    // The blast reaches its right cells only, and the points stand in its middle.
    [Fact]
    public void PointsAppearAtItsMiddle()
    {
        var points = new FloatingPoints(Cfg);
        points.Read([new Exploded(new(3, 3)), new Killed(new(2, 1), Cake, null, 1)]);
        var label = Assert.Single(points.Labels);
        Assert.Equal((new Microsoft.Xna.Framework.Vector2(1.5f, 2.5f), Layout.HitPoints), (label.At, label.Color));
        points.Read([new Killed(new(6, 6), TestBoards.Gem, null, 1)]); // not the same flight
        Assert.Equal(2, points.Labels.Count);
    }
}
