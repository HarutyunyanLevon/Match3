using System.Globalization;

namespace Match3.Core;

// One level file; its format: docs/plans/mechanics.md. No goals = best score. The Main cells the layout leaves free get random candies.
public record Level(string Name, float Time, int Moves, IReadOnlyList<(PieceType Type, int Weight)> Spawn)
{
    public IReadOnlyList<PieceType> Shows { get; init; } = []; // what the menu announces
    public IReadOnlyList<(PieceType Type, int Wanted)> Goals { get; init; } = [];
    public IReadOnlyList<(Cell Cell, PieceType Type)> Layout { get; init; } = [];

    public bool Squares { get; init; } = true; // and drops: off only in Classic

    public const int All = 0; // as Wanted: goal "slime all" is reached once none is on the board

    const string Candy = "gem"; // the default spawn, and what '.' means in the main grid
    static readonly string[] Grids = [.. Enum.GetNames<Layer>().Select(n => n.ToLowerInvariant())];
    static readonly string[] Keys = ["name", "shows", "goal", "time", "moves", "spawn", "squares", .. Grids];

    public static Level Load(string path, GameConfig cfg, Dictionary<string, PieceType> types) =>
        Parse(Path.GetFileName(path), File.ReadAllLines(path), cfg, types);

    public static Level Parse(string file, string[] lines, GameConfig cfg, Dictionary<string, PieceType> types)
    {
        var values = new Dictionary<string, (int Line, string Text)>();
        var layout = new List<(Cell Cell, PieceType Type)>();
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].Trim() == "") continue;
            int colon = lines[i].IndexOf(':');
            string key = colon < 0 ? lines[i].Trim() : lines[i][..colon].Trim(), text = lines[i][(colon + 1)..].Trim();
            if (colon < 0 || !Keys.Contains(key)) throw Bad(i, key, "unknown key");
            if (!values.TryAdd(key, (i, text))) throw Bad(i, key, "duplicate key");
            if (!Grids.Contains(key)) continue;
            if (text != "") throw Bad(i, key, $"unexpected '{text}'");
            ReadGrid(i, key);
            i += cfg.BoardSize;
        }

        var spawn = values.ContainsKey("spawn") ? Amounts("spawn") : [(types[Candy], 1)];
        foreach (var type in spawn.Select(s => s.Type).Append(types[Candy])) // the free cells start with candies
            if (type is not { Layer: Layer.Main, IsLarge: false, CanFall: true }) throw Bad(values.GetValueOrDefault("spawn").Line, "spawn", $"{type.Id} cannot fall in");
        bool squares = !values.TryGetValue("squares", out var on) || on.Text == "1" || (on.Text == "0" ? false : throw Bad(on.Line, "squares", $"bad value '{on.Text}'"));
        var goals = values.ContainsKey("goal") ? Amounts("goal") : [];
        foreach (var (type, wanted) in goals)
        {
            int there = layout.Count(p => p.Type == type);
            if (type.Id == Candy) there += cfg.BoardSize * cfg.BoardSize - layout.Where(p => p.Type.Layer == Layer.Main).Sum(p => p.Type.Width * p.Type.Height);
            bool fallsIn = spawn.Any(s => s.Type == type);
            if (wanted == All && (there == 0 || fallsIn)) throw Bad(values["goal"].Line, "goal", $"'all' needs {type.Id} in the level and none falling in");
            // More can come: it falls in, matches and drops make it, or it spreads.
            if (fallsIn || type.Effect is Effect.LineH or Effect.LineV or Effect.Bomb || (squares && type.Effect != Effect.None) || (type.Act == Act.Spread && there > 0)) continue;
            if (wanted > there) throw Bad(values["goal"].Line, "goal", $"{wanted} {type.Id} wanted, but the level has {there}");
        }
        return new(Text("name"), Time(), values.ContainsKey("moves") ? Count("moves", values["moves"].Text) : cfg.Moves, spawn)
        {
            Shows = values.TryGetValue("shows", out var shows) ? [.. Parts(shows.Text).Select(id => Piece("shows", id))] : [],
            Goals = goals,
            Layout = layout,
            Squares = squares,
        };

        InvalidDataException Bad(int line, string key, string problem) => new($"{file} line {line + 1}, {key}: {problem}");

        void ReadGrid(int at, string key)
        {
            var rows = lines.Skip(at + 1).TakeWhile(l => l.Trim() != "" && !l.Contains(':')).Select(l => l.Trim()).ToArray();
            if (rows.Length != cfg.BoardSize) throw Bad(at, key, $"needs {cfg.BoardSize} rows, not {rows.Length}");
            for (int r = 0; r < rows.Length; r++)
                if (rows[r].Length != cfg.BoardSize) throw Bad(at + 1 + r, key, $"needs {cfg.BoardSize} cells, not {rows[r].Length}");
            var board = new Board(cfg.BoardSize); // the cells covered so far
            for (int r = 0; r < rows.Length; r++)
            {
                int line = at + 1 + r;
                for (int c = 0; c < rows[r].Length; c++)
                {
                    char symbol = rows[r][c];
                    if (symbol == PieceTypes.NoPiece) continue;
                    var type = types.Values.FirstOrDefault(t => t.Symbol == symbol) ?? throw Bad(line, key, $"unknown symbol '{symbol}'");
                    if (type.Layer != Enum.Parse<Layer>(key, true)) throw Bad(line, key, $"{type.Id} belongs to {type.Layer.ToString().ToLowerInvariant()}");
                    var cell = new Cell(r, c); // its top-left one, as the others come later
                    if (board[cell, type.Layer] != null) continue;
                    if (!board.Fits(cell, type) || !type.CellsFrom(cell).All(o => rows[o.Row][o.Col] == symbol && board[o, type.Layer] == null))
                        throw Bad(line, key, $"{type.Id} at column {c + 1} needs '{symbol}' in {type.Width}x{type.Height} cells");
                    board[cell, type.Layer] = new Piece(type);
                    layout.Add((cell, type));
                }
            }
        }

        string Text(string key) => !values.TryGetValue(key, out var v) ? throw Bad(0, key, "missing key") : v.Text != "" ? v.Text : throw Bad(v.Line, key, "bad value ''");

        float Time()
        {
            if (!values.TryGetValue("time", out var v)) return cfg.Duration;
            return float.TryParse(v.Text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out float t) && t > 0 && float.IsFinite(t)
                ? t : throw Bad(v.Line, "time", $"bad value '{v.Text}'");
        }

        int Count(string key, string text) =>
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int n) && n > 0 ? n : throw Bad(values[key].Line, key, $"bad value '{text}'");

        PieceType Piece(string key, string id) => types.GetValueOrDefault(id) ?? throw Bad(values[key].Line, key, $"unknown piece '{id}'");

        // "ice 12, box 3"; a goal can be "slime all"
        List<(PieceType Type, int)> Amounts(string key)
        {
            var amounts = new List<(PieceType Type, int)>();
            foreach (string part in Text(key).Split(','))
            {
                if (part.Split(' ', StringSplitOptions.RemoveEmptyEntries) is not [var id, var count]) throw Bad(values[key].Line, key, $"bad value '{part.Trim()}'");
                var type = Piece(key, id);
                if (amounts.Any(a => a.Type == type)) throw Bad(values[key].Line, key, $"duplicate piece '{id}'");
                amounts.Add((type, key == "goal" && count == "all" ? All : Count(key, count)));
            }
            return amounts;
        }
    }

    static string[] Parts(string text) => text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
