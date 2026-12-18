namespace Match3.Core;

public enum Layer { Bottom, Main, Cover }

public enum Effect { None, LineH, LineV, Bomb }

public record PieceType(string Id, Layer Layer, bool Matchable, bool Fallable, bool Swappable, bool Clickable, bool Colored, int Hp, Effect Effect = Effect.None);

public static class PieceTypes
{
    // pieces.csv: header row, then id,layer,matchable,fallable,swappable,clickable,colored,hp,effect (bools as 1/0, effect none/line_h/line_v/bomb).
    public static Dictionary<string, PieceType> Load(string path) =>
        File.ReadLines(path).Skip(1).Where(l => l.Trim() != "")
            .Select(l => l.Split(',').Select(f => f.Trim()).ToArray())
            .Select(f => new PieceType(f[0], Enum.Parse<Layer>(f[1]), f[2] == "1", f[3] == "1", f[4] == "1", f[5] == "1", f[6] == "1", int.Parse(f[7]), Enum.Parse<Effect>(f[8].Replace("_", ""), true)))
            .ToDictionary(t => t.Id);
}
