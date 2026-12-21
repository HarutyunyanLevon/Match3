using Match3.Core;

namespace Match3.Game;

// The level files, read again when the pieces table is edited. One that does not work with the new table
// stays at its last good version, and its games are set up with the table of that version. One that never worked is left out.
public class LevelFiles
{
    private record Entry(string Path, Level? Level, Dictionary<string, PieceType> Types, string? Problem = null);

    private readonly GameConfig _cfg;
    private readonly Entry[] _files;
    private Dictionary<string, PieceType> _types;
    public Level[] Levels { get; private set; } = [];
    public IEnumerable<string> Problems => _files.Select(f => f.Problem).OfType<string>();
    public IEnumerable<string> LeftOut => _files.Where(f => f.Level == null).Select(f => f.Problem!);

    public LevelFiles(GameConfig cfg, Dictionary<string, PieceType> types, string folder)
    {
        (_cfg, _types) = (cfg, types);
        _files = [.. Directory.GetFiles(folder, "*.txt").Order(StringComparer.Ordinal).Select(path => new Entry(path, null, types))];
        var problems = Read(types);
        if (Levels.Length == 0) throw new InvalidDataException($"No level can be loaded from {folder}\n{string.Join('\n', problems)}");
    }

    // Returns the problems that are new.
    public string[] Read(Dictionary<string, PieceType> types)
    {
        _types = types;
        var old = Problems.ToHashSet();
        for (int i = 0; i < _files.Length; i++) _files[i] = Read(_files[i]);
        Levels = [.. _files.Select(f => f.Level).OfType<Level>()];
        return [.. Problems.Where(p => !old.Contains(p))];
    }

    private Entry Read(Entry file)
    {
        try
        {
            var level = Level.Load(file.Path, _cfg, _types);
            _ = new GameSession(_cfg, new Random(0), _types, level); // the pieces may leave no possible move
            return new(file.Path, level, _types);
        }
        catch (Exception e) when (e is InvalidDataException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            string name = Path.GetFileName(file.Path);
            return file with { Problem = e.Message.StartsWith(name) ? e.Message : $"{name}: {e.Message}" };
        }
    }

    // The level as it was last read.
    public Level Latest(Level level) => Levels.FirstOrDefault(l => l.Name == level.Name) ?? level;

    public GameSession NewGame(Level level, int seed, float? time = null, int? moves = null)
    {
        var types = _files.FirstOrDefault(f => f.Level == level)?.Types ?? _types;
        var session = new GameSession(_cfg, new Random(seed), types, level, time, moves);
        if (types != _types) session.Retype(_types);
        return session;
    }
}
