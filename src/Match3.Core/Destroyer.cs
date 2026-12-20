using System.Numerics;

namespace Match3.Core;

// A Line's projectile (spec 19-21). Pos/Dir in cells (X = col, Y = row).
public class Destroyer(Cell from, Vector2 dir)
{
    public readonly Cell From = from;
    public readonly Vector2 Dir = dir;
    public float Dist { get; internal set; } // cells flown
    internal int Done; // cells passed so far
    internal readonly HashSet<Piece> Hit = []; // each piece only once
    public Vector2 Pos => new Vector2(From.Col, From.Row) + Dir * Dist;
}
