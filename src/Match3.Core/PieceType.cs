using System.Globalization;
using System.Numerics;
using System.Reflection;

namespace Match3.Core;

public enum Layer { Bottom, Main, Cover }

public enum Effect { None, LineH, LineV, Bomb, Color, Fly, Paint }

public enum Act { None, Spread, Recolor }

// What hits a piece: a match on it, a match beside it, a bonus, the Main piece above it dying.
public enum Cause { Match, Near, Bonus, Above }

// What each column means: docs/plans/mechanics.md.
public record PieceType(
    string Id, char Symbol, Layer Layer = Layer.Main, int Width = 1, int Height = 1, int Hp = 1,
    bool CanFall = false, bool CanSwap = false, bool CanMatch = false, bool HasColor = false, bool CanBlock = false,
    bool HitByMatch = false, bool HitByNear = false, bool HitByBonus = false, bool HitByAbove = false,
    Effect Effect = Effect.None, bool FiresOnSwap = false,
    Act Act = Act.None, float ActSeconds = 0, int ActMoves = 0,
    bool Collect = false, float DropChance = 0)
{
    public bool HitBy(Cause cause) => cause switch
    {
        Cause.Match => HitByMatch,
        Cause.Near => HitByNear,
        Cause.Bonus => HitByBonus,
        _ => HitByAbove,
    };

    public bool IsLarge => Width > 1 || Height > 1;

    // The cells it covers with its top-left one here, and the middle of them (X = col, Y = row).
    public IEnumerable<Cell> CellsFrom(Cell at) => from r in Enumerable.Range(0, Height) from c in Enumerable.Range(0, Width) select new Cell(at.Row + r, at.Col + c);
    public Vector2 Middle(Cell at) => new(at.Col + (Width - 1) / 2f, at.Row + (Height - 1) / 2f);
}

public static class PieceTypes
{
    public const char NoPiece = '.'; // an empty place in level files

    // The columns of pieces.csv are the parameters of PieceType in snake_case: CanFall is can_fall.
    static readonly ConstructorInfo Ctor = typeof(PieceType).GetConstructors()[0];
    public static readonly IReadOnlyList<(string Name, Type Type)> Columns = [.. Ctor.GetParameters().Select(p => (Snake(p.Name!), p.ParameterType))];
    static readonly Dictionary<string, PropertyInfo> Properties = Ctor.GetParameters().ToDictionary(p => Snake(p.Name!), p => typeof(PieceType).GetProperty(p.Name!)!);

    public static Dictionary<string, PieceType> Load(string path) => Parse(File.ReadAllLines(path));

    // A header row, then one row per type; columns in any order, bools as 1/0.
    public static Dictionary<string, PieceType> Parse(string[] lines)
    {
        var header = Split(lines.FirstOrDefault() ?? "");
        foreach (var (name, _) in Columns)
            if (header.Count(h => h == name) is var n and not 1) throw Bad(1, "header", name, n == 0 ? "missing column" : "duplicate column");
        if (header.Except(Columns.Select(c => c.Name)).FirstOrDefault() is { } unknown) throw Bad(1, "header", unknown, "unknown column");

        var types = new Dictionary<string, PieceType>();
        for (int i = 1; i < lines.Length; i++)
        {
            if (lines[i].Trim() == "") continue;
            var row = Split(lines[i]);
            string Cell(string column) => row.ElementAtOrDefault(Array.IndexOf(header, column)) ?? "";
            if (row.Length > header.Length) throw Bad(i + 1, Cell("id"), header[^1], "more values than columns");
            Add(types, i + 1, Cell);
        }
        return types;
    }

    static void Add(Dictionary<string, PieceType> types, int line, Func<string, string> cell)
    {
        InvalidDataException BadCell(string column, string problem) => Bad(line, cell("id"), column, $"{problem} '{cell(column)}'");
        var type = (PieceType)Ctor.Invoke([.. Columns.Select(c => Value(c.Name, c.Type, cell(c.Name)) ?? throw BadCell(c.Name, "bad value"))]);
        if (types.Values.Any(t => t.Symbol == type.Symbol)) throw BadCell("symbol", "duplicate");
        if (!types.TryAdd(type.Id, type)) throw BadCell("id", "duplicate");
    }

    // A new table with one cell changed, checked like a file.
    public static Dictionary<string, PieceType> With(Dictionary<string, PieceType> types, string id, string column, string text)
    {
        var changed = new Dictionary<string, PieceType>();
        foreach (var type in types.Values)
            Add(changed, changed.Count + 2, name => type.Id == id && name == column ? text.Trim() : Text(type, name)); // + 2: the header, and lines count from 1
        return changed;
    }

    // The file's text: Parse gives the same table back.
    public static string Write(Dictionary<string, PieceType> types) => string.Concat(
        types.Values.Select(type => Columns.Select(c => Text(type, c.Name))).Prepend(Columns.Select(c => c.Name)).Select(row => string.Join(',', row) + "\n"));

    // Written beside the file first, so that a failed save leaves the old one whole.
    public static void Save(Dictionary<string, PieceType> types, string path)
    {
        string part = path + ".tmp";
        try
        {
            File.WriteAllText(part, Write(types));
            File.Move(part, path, true);
        }
        catch
        {
            if (File.Exists(part)) File.Delete(part);
            throw;
        }
    }

    public static string Text(PieceType type, string column) => Text(Properties[column].GetValue(type)!);

    // A value as it stands in the file.
    public static string Text(object value) => value switch
    {
        bool on => on ? "1" : "0",
        Layer layer => $"{layer}",
        Enum name => Snake($"{name}"),
        _ => Convert.ToString(value, CultureInfo.InvariantCulture)!,
    };

    // null = not a valid value for this column.
    static object? Value(string column, Type type, string text)
    {
        if (type == typeof(string)) return text != "" ? text : null;
        if (type == typeof(char)) return text.Length == 1 && text[0] is not (NoPiece or ':' or ',') ? text[0] : null; // they mean something else in level files or in this one
        if (type == typeof(bool)) return text is "0" or "1" ? text == "1" : null;
        if (type.IsEnum) return Enum.GetValues(type).Cast<object>().FirstOrDefault(v => Snake($"{v}") == text.ToLowerInvariant());
        int min = column is "width" or "height" or "hp" ? 1 : 0;
        if (type == typeof(int)) return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n >= min ? n : null;
        float max = column == "drop_chance" ? 1 : float.MaxValue;
        return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float x) && x >= min && x <= max ? x : null;
    }

    static string[] Split(string line) => [.. line.Split(',').Select(f => f.Trim())];

    static string Snake(string name) => string.Concat(name.Select((c, i) => i > 0 && char.IsUpper(c) ? $"_{c}" : $"{c}")).ToLowerInvariant();

    static InvalidDataException Bad(int line, string id, string column, string problem) => new($"pieces.csv line {line} ({id}), {column}: {problem}");
}
