using System.Globalization;
using Match3.Core;
using Match3.Game;

namespace Match3.Tests;

// Only temp folders: a test must never write the project's pieces.csv.
public sealed class PieceTableTests : IDisposable
{
    readonly string _root = Directory.CreateTempSubdirectory("match3").FullName;
    readonly PieceTable _table = new(TestBoards.Types);

    public void Dispose() => Directory.Delete(_root, true);

    // An exe folder; repo = inside a project folder.
    string Exe(bool repo)
    {
        string exe = Path.Combine(_root, "bin", "play");
        Directory.CreateDirectory(Path.Combine(exe, "Assets"));
        if (!repo) return exe;
        File.WriteAllText(Path.Combine(_root, "Match3.slnx"), "");
        Directory.CreateDirectory(Path.Combine(_root, "src", "Match3.Game", "Assets"));
        return exe;
    }

    [Fact]
    public void WritingTheUntouchedFileChangesNothing()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "pieces.csv");
        Assert.Equal(File.ReadAllText(path).ReplaceLineEndings("\n"), PieceTypes.Write(PieceTypes.Load(path)));
    }

    [Fact]
    public void AnyTableSurvivesARoundTripInAnyCulture()
    {
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new("de-DE"); // decimal comma
        try
        {
            var odd = new PieceType("odd", 'é', Layer.Bottom, 2, 3, int.MaxValue, true, false, true, false, true, false, true, false, true,
                Effect.LineV, true, Act.Recolor, 1234.567f, 8, true, 0.1f);
            var types = new Dictionary<string, PieceType> { ["odd"] = odd, ["tiny"] = new("tiny", '"', ActSeconds: 1e-20f), ["huge"] = new("huge", '#', ActSeconds: float.MaxValue) };
            Assert.Equal(types.ToList(), PieceTypes.Parse(PieceTypes.Write(types).Split('\n')).ToList());
        }
        finally { CultureInfo.CurrentCulture = culture; }
    }

    [Fact]
    public void EditUndoRedo()
    {
        _table.Edit("box", "hp", "5");
        _table.EndEdit();
        _table.Edit("ice", "can_block", "0");
        Assert.Equal((5, false), (_table.Types["box"].Hp, _table.Types["ice"].CanBlock));
        Assert.Equal(2, TestBoards.Types["box"].Hp); // snapshots
        _table.Undo();
        _table.Undo();
        _table.Undo(); // nothing left
        Assert.Equal(TestBoards.Types, _table.Types);
        Assert.False(_table.CanUndo);
        _table.Redo();
        Assert.Equal((5, true, true), (_table.Types["box"].Hp, _table.Types["ice"].CanBlock, _table.CanRedo));
        _table.Edit("box", "hp", "6");
        Assert.False(_table.CanRedo);
    }

    [Fact]
    public void TypingInOneCellIsOneStep()
    {
        _table.Edit("box", "hp", "1");
        _table.Edit("box", "hp", "12");
        _table.Undo();
        Assert.Equal((2, false), (_table.Types["box"].Hp, _table.CanUndo));
        _table.Edit("box", "hp", "1");
        _table.Edit("box", "hp", "2");
        _table.EndEdit();
        Assert.False(_table.CanUndo); // typed back
    }

    [Fact]
    public void UnsavedComparesWithTheLastSaveOrLoad()
    {
        string exe = Exe(repo: false);
        Assert.False(_table.Unsaved);
        _table.Edit("box", "hp", "5");
        Assert.True(_table.Unsaved);
        _table.Undo();
        Assert.False(_table.Unsaved);
        _table.Redo();
        Assert.All(_table.Save(exe), r => Assert.Null(r.Problem));
        Assert.False(_table.Unsaved);
        _table.Undo();
        Assert.True(_table.Unsaved);
    }

    [Theory]
    [InlineData("hp", "0", "bad value '0'")]
    [InlineData("hp", "", "bad value ''")]
    [InlineData("symbol", "G", "duplicate 'G'")]
    [InlineData("symbol", ",", "bad value ','")]
    [InlineData("drop_chance", "0,5", "bad value '0,5'")]
    [InlineData("layer", "Top", "bad value 'Top'")]
    public void BadEditIsRefused(string column, string text, string problem)
    {
        var error = Assert.Throws<InvalidDataException>(() => _table.Edit("box", column, text));
        Assert.Equal($"pieces.csv line 7 (box), {column}: {problem}", error.Message);
        Assert.Same(TestBoards.Types, _table.Types);
        Assert.False(_table.CanUndo);
    }

    [Fact]
    public void ReloadIsOneUndoableStep()
    {
        string exe = Exe(repo: false), file = PieceTable.Files(exe)[0];
        PieceTypes.Save(PieceTypes.With(TestBoards.Types, "box", "hp", "9"), file);
        _table.Edit("box", "hp", "5");
        _table.Reload(exe);
        Assert.Equal((9, false), (_table.Types["box"].Hp, _table.Unsaved));
        _table.Undo();
        Assert.Equal((5, true), (_table.Types["box"].Hp, _table.Unsaved));
        _table.Redo();
        Assert.Equal((9, false), (_table.Types["box"].Hp, _table.Unsaved));
    }

    [Fact]
    public void BadFileKeepsTheTable()
    {
        string exe = Exe(repo: false), file = PieceTable.Files(exe)[0];
        _table.Edit("box", "hp", "5");
        var before = _table.Types;
        Assert.ThrowsAny<IOException>(() => _table.Reload(exe)); // no file
        File.WriteAllText(file, PieceTypes.Write(TestBoards.Types).Replace("box,B", "box,G"));
        Assert.Throws<InvalidDataException>(() => _table.Reload(exe));
        File.WriteAllLines(file, PieceTypes.Write(TestBoards.Types).Split('\n').Where(l => !l.StartsWith("bomb")));
        Assert.Contains("no row for 'bomb'", Assert.Throws<InvalidDataException>(() => _table.Reload(exe)).Message);
        Assert.Same(before, _table.Types);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SaveWritesTheProjectFileToo(bool repo)
    {
        string exe = Exe(repo), copy = Path.Combine(exe, "Assets", "pieces.csv"), project = Path.Combine(_root, "src", "Match3.Game", "Assets", "pieces.csv");
        Assert.Equal(repo ? [project, copy] : [copy], PieceTable.Files(exe));
        _table.Edit("box", "hp", "5");
        _table.Save(exe);
        Assert.All(PieceTable.Files(exe), path => Assert.Equal(_table.Types, PieceTypes.Load(path)));
        Assert.Equal(repo, File.Exists(project));
    }

    [Fact]
    public void FailedSaveLeavesTheOldFileAndStaysUnsaved()
    {
        string exe = Exe(repo: true), copy = PieceTable.Files(exe)[1];
        File.WriteAllText(copy, "old");
        _table.Edit("box", "hp", "5");
        using (File.Open(copy, FileMode.Open, FileAccess.Read, FileShare.Read)) // as a spreadsheet program does
        {
            var results = _table.Save(exe);
            Assert.Null(results[0].Problem);
            Assert.NotNull(results[1].Problem);
        }
        Assert.Equal("old", File.ReadAllText(copy));
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(copy)!)); // no half file
        Assert.True(_table.Unsaved);
    }

    [Fact]
    public void BrokenLevelKeepsItsLastGoodVersion()
    {
        var cfg = new GameConfig();
        string grid = "BB......\n" + string.Concat(Enumerable.Repeat("........\n", 7));
        File.WriteAllText(Path.Combine(_root, "1.txt"), "name: Box\ngoal: box 2\nmain:\n" + grid);
        File.WriteAllText(Path.Combine(_root, "2.txt"), "name: Plain\n");
        var levels = new LevelFiles(cfg, TestBoards.Types, _root);
        var good = levels.Levels[0];

        var types = PieceTypes.With(PieceTypes.With(TestBoards.Types, "box", "layer", "Cover"), "box", "hp", "7");
        Assert.Equal(["1.txt line 4, main: box belongs to cover"], levels.Read(types));
        Assert.Empty(levels.Read(types)); // told once
        Assert.Same(good, levels.Latest(good));
        var session = levels.NewGame(good, 1);
        Assert.Equal((Layer.Main, 7), (session.Sim.Board[0, 0]!.Type.Layer, session.Sim.Board[0, 0]!.Hp));

        Assert.Equal(["1.txt line 1, spawn: gem cannot fall in", "2.txt line 1, spawn: gem cannot fall in"], levels.Read(PieceTypes.With(TestBoards.Types, "gem", "can_fall", "0")));
        var still = PieceTypes.With(TestBoards.Types, "gem", "can_swap", "0"); // loads, but no board has a move
        Assert.All(levels.Read(still), p => Assert.Contains("MinMoves", p));
        Assert.Equal(2, levels.Problems.Count());
        Assert.False(levels.NewGame(levels.Levels[1], 1).Sim.Board[0, 0]!.Type.CanSwap);

        levels.Read(TestBoards.Types);
        Assert.Empty(levels.Problems);
    }

    [Fact]
    public void TheGameStartsWithoutTheLevelsThatCannotLoad()
    {
        File.WriteAllLines(Path.Combine(_root, "1.txt"), ["name: One", "spawn: snow 1"]);
        File.WriteAllLines(Path.Combine(_root, "2.txt"), ["name: Two"]);
        File.WriteAllLines(Path.Combine(_root, "3.txt"), ["name: Three", "main:", .. Enumerable.Repeat("BBBBBBBB", 8)]); // no move
        var levels = new LevelFiles(new GameConfig(), TestBoards.Types, _root);
        Assert.Equal(["Two"], levels.Levels.Select(l => l.Name));
        Assert.Equal(2, levels.LeftOut.Count());
        Assert.Equal("1.txt line 2, spawn: unknown piece 'snow'", levels.LeftOut.First());
        Assert.StartsWith("3.txt: ", levels.LeftOut.Last());
        Assert.Equal("Two", levels.Latest(levels.Levels[0]).Name);
        Assert.NotNull(levels.NewGame(levels.Levels[0], 1));

        File.Delete(Path.Combine(_root, "2.txt"));
        var error = Assert.Throws<InvalidDataException>(() => new LevelFiles(new GameConfig(), TestBoards.Types, _root));
        Assert.Contains("No level can be loaded", error.Message);
        Assert.Contains("1.txt line 2", error.Message);
    }
}

public class RetypeTests
{
    const float Dt = 1f / 60;
    static readonly GameConfig Cfg = new();
    static readonly Cell C = new(3, 3);

    static Simulation Sim(Board b) => new(b, new Random(1), Cfg, TestBoards.Types, TestBoards.Plain.Spawn);
    static Dictionary<string, PieceType> With(string id, string column, string text) => PieceTypes.With(TestBoards.Types, id, column, text);

    [Fact]
    public void DamageStaysAndOneHpIsLeft()
    {
        var b = TestBoards.Full();
        var box = b[C] = new Piece(TestBoards.Box) { Hp = 1 };
        var sim = Sim(b);
        foreach (var (hp, left) in new[] { ("5", 4), ("1", 1), ("12", 11), ("2", 1) }) // 1 while 12 is typed forgets nothing
        {
            sim.Retype(With("box", "hp", hp));
            Assert.Equal(left, box.Hp);
        }
    }

    [Fact]
    public void LayerAndSizeWaitForTheNextGame()
    {
        var b = TestBoards.Full();
        b[C] = new Piece(TestBoards.Box);
        var sim = Sim(b);
        sim.Retype(PieceTypes.With(With("box", "layer", "Cover"), "box", "width", "2"));
        Assert.Equal(TestBoards.Box, b[C]!.Type);
        Assert.Equal(TestBoards.Box, sim.Types["box"]);
    }

    [Fact]
    public void ColourComesBack()
    {
        var b = TestBoards.Full();
        b[C] = new Piece(TestBoards.Box);
        var colors = TestBoards.Pieces(b).Select(p => p!.Color).ToList();
        var sim = Sim(b);
        sim.Retype(With("gem", "has_color", "0"));
        Assert.All(TestBoards.Pieces(b), p => Assert.Null(p!.Color));
        sim.Retype(TestBoards.Types);
        Assert.Equal(colors, TestBoards.Pieces(b).Select(p => p!.Color));
        sim.Retype(With("box", "has_color", "1"));
        Assert.NotNull(b[C]!.Color);
    }

    [Fact]
    public void SpawnBonusesAndGoalsFollow()
    {
        var level = TestBoards.Plain with { Goals = [(TestBoards.Gem, 1000)] };
        var b = TestBoards.Full("RR.RR", "..R..");
        var session = new GameSession(Cfg, Sim(b), level);
        session.Retype(PieceTypes.With(With("gem", "hp", "3"), "bomb", "hp", "4"));
        Assert.Equal(3, session.GoalsLeft.Single().Type.Hp);
        foreach (var p in TestBoards.Pieces(b)) p!.Hp = 1;
        Assert.True(session.TrySwap(new(0, 2), new(1, 2)));
        for (int i = 0; i < 60; i++) session.Tick(Dt);
        Assert.Contains(TestBoards.Pieces(b), p => p is { Type.Id: "bomb", Hp: 4 });
        Assert.Contains(TestBoards.Pieces(b), p => p is { Type.Id: "gem", Hp: 3 });
    }

    [Fact]
    public void ASizeChangeReadsTheLevelsAgainAndWaitsForTheNextGame()
    {
        string root = Directory.CreateTempSubdirectory("match3").FullName;
        File.WriteAllLines(Path.Combine(root, "1.txt"), ["name: Cake", "goal: cake 1", "main:", "CC......", "CC......", .. Enumerable.Repeat("........", 6)]);
        var levels = new LevelFiles(Cfg, TestBoards.Types, root);
        var session = levels.NewGame(levels.Levels[0], 1);
        Piece cake = session.Sim.Board[1, 1]!;

        var small = With("cake", "width", "1");
        session.Retype(small);
        Assert.Empty(levels.Read(small));
        Assert.Equal((2, 2), (cake.Type.Width, cake.Type.Height));
        TestBoards.AssertWhole(session.Sim.Board);
        var next = levels.NewGame(levels.Levels[0], 1).Sim.Board; // two narrow ones now
        TestBoards.AssertWhole(next);
        Assert.Equal((1, 2, true), (next[0, 0]!.Type.Width, next.Pieces(Layer.Main).Count(p => p.Piece.Type.Id == "cake"), next[0, 0] != next[0, 1]));

        var wide = With("cake", "width", "3");
        Assert.Equal(["1.txt line 4, main: cake at column 1 needs 'C' in 3x2 cells"], levels.Read(wide));
        TestBoards.AssertWhole(levels.NewGame(levels.Levels[0], 1).Sim.Board); // its last good version
        Directory.Delete(root, true);
    }

    static bool Still(Simulation sim) => sim.AllIdle() && !sim.Reshuffling;

    static void AssertSound(Simulation sim)
    {
        TestBoards.AssertWhole(sim.Board);
        Assert.All(TestBoards.Pieces(sim.Board).OfType<Piece>(), p => Assert.True(p.State != PieceState.Idle || p.Offset == System.Numerics.Vector2.Zero));
    }

    [Fact]
    public void CanFallOffWhileFallingStillLands()
    {
        var b = TestBoards.Full();
        for (int r = 4; r < 8; r++) b[r, 3] = null;
        var sim = Sim(b);
        for (int i = 0; i < 5; i++) sim.Tick(Dt);
        Assert.Contains(TestBoards.Pieces(b), p => p!.State == PieceState.Falling);
        sim.Retype(With("gem", "can_fall", "0"));
        for (int i = 0; i < 2000 && !Still(sim); i++) { sim.Tick(Dt); AssertSound(sim); }
        Assert.True(Still(sim));
    }

    [Fact]
    public void IceTurnedOffAndOnWhilePiecesMove()
    {
        var b = TestBoards.Full();
        b[C, Layer.Cover] = new Piece(TestBoards.Ice);
        for (int r = 4; r < 8; r++) b[r, 3] = null;
        var sim = Sim(b);
        for (int i = 0; i < 1000; i++)
        {
            if (i % 4 == 0 && i < 400) sim.Retype(With("ice", "can_block", i % 8 == 0 ? "0" : "1"));
            sim.Tick(Dt);
            AssertSound(sim);
        }
        Assert.True(Still(sim));
    }

    // Any cell of the table changed at any moment: nothing throws or breaks the board, and with the old table back it comes to rest.
    [Fact]
    public void RandomEditsDuringPlay()
    {
        string[] columns = [.. PieceTypes.Columns.Select(c => c.Name).Where(c => c is not ("id" or "symbol"))];
        for (int seed = 0; seed < 25; seed++)
        {
            var rng = new Random(seed);
            var b = seed % 2 == 0 ? TestBoards.Full() : TestBoards.WithSquares(TestBoards.Full());
            foreach (var cell in b.Cells)
                if (rng.Next(5) == 0)
                {
                    var type = TestBoards.Types.Values.ElementAt(rng.Next(TestBoards.Types.Count));
                    if (b.Fits(cell, type)) b[cell, type.Layer] = new Piece(type, Generator.RandomColor(rng, Cfg.Colors));
                }
            var sim = new Simulation(b, rng, Cfg, TestBoards.Types, TestBoards.Plain.Spawn);
            var types = TestBoards.Types;
            for (int i = 0; i < 900; i++)
            {
                if (i % 50 == 0 && Matcher.FindMove(b) is var (x, y)) sim.TrySwap(x, y);
                if (rng.Next(8) == 0)
                {
                    string id = types.Keys.ElementAt(rng.Next(types.Count)), column = columns[rng.Next(columns.Length)];
                    var kind = PieceTypes.Columns.First(c => c.Name == column).Type;
                    string text = kind.IsEnum ? PieceTypes.Text(Enum.GetValues(kind).GetValue(rng.Next(Enum.GetValues(kind).Length))!) : kind == typeof(int) ? $"{rng.Next(1, 4)}" : $"{rng.Next(2)}";
                    sim.Retype(types = PieceTypes.With(types, id, column, text));
                }
                if (rng.Next(10) == 0) sim.TrySwap(new(rng.Next(8), rng.Next(8)), new(rng.Next(8), rng.Next(8)));
                if (rng.Next(200) == 0) sim.DestroyAll();
                if (rng.Next(200) == 0) sim.Reshuffle();
                sim.Tick(Dt);
                AssertSound(sim);
            }
            sim.Retype(TestBoards.Types);
            for (int i = 0; i < 6000 && !Still(sim); i++) { sim.Tick(Dt); AssertSound(sim); }
            Assert.True(Still(sim), $"seed {seed} never rests");
        }
    }
}
