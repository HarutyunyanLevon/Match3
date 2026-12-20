using System.Numerics;

namespace Match3.Core;

// Which bonus a match creates, and what fired bonuses do: bomb delays and destroyer flight. hit damages what is drawn in a cell, each piece of the set only once.
class Bonuses(Board board, GameConfig cfg, Dictionary<string, PieceType> types, List<SimEvent> events, Action<Cell, HashSet<Piece>> hit)
{
    readonly List<Destroyer> _destroyers = [];
    readonly List<(Cell At, float T)> _blasts = []; // bombs waiting for BombDelay
    public Dictionary<string, PieceType> Types { get; set; } = types;
    public IReadOnlyList<Destroyer> Destroyers => _destroyers;
    public bool Active => _destroyers.Count > 0 || _blasts.Count > 0;

    // Bomb > Line: H x V crossing -> Bomb at the crossing (25); 5+ -> Bomb (23); exactly 4 -> Line perpendicular to the run (15, 18).
    // destroyed = the matched cells whose candy died: only they can hold the bonus.
    public (Cell, PieceType)? For(List<Run> group, List<Cell> destroyed, IReadOnlyList<Cell> moved)
    {
        var cross = group.Where(r => r.IsHorizontal).SelectMany(r => r.Cells)
            .Intersect(group.Where(r => !r.IsHorizontal).SelectMany(r => r.Cells)).ToList();
        var run = group[0]; // no crossing means the group is a single run
        string? type = cross.Count > 0 || run.Cells.Count >= cfg.BombRun ? "bomb" : run.Cells.Count != cfg.LineRun ? null : run.IsHorizontal ? "line_v" : "line_h";
        if (type == null || destroyed.Count == 0) return null;
        // Placement: the crossing, else the piece moved last, else lowest-then-leftmost (16, 24).
        var at = cross.Where(destroyed.Contains).Concat(destroyed.Where(moved.Contains))
            .Append(destroyed.OrderByDescending(c => c.Row).ThenBy(c => c.Col).First()).First();
        return (at, Types[type]);
    }

    public void Fire(Cell at, Effect e)
    {
        if (e == Effect.Bomb) _blasts.Add((at, 0));
        else
            foreach (int d in new[] { -1, 1 })
                _destroyers.Add(new Destroyer(at, e == Effect.LineH ? new(d, 0) : new(0, d)));
    }

    public void Tick(float dt)
    {
        Blasts(dt);
        Flights(dt);
    }

    void Blasts(float dt)
    {
        for (int i = _blasts.Count - 1; i >= 0; i--)
        {
            var (at, t) = _blasts[i];
            if ((t += dt) < cfg.BombDelay) { _blasts[i] = (at, t); continue; }
            _blasts.RemoveAt(i);
            events.Add(new Exploded(at));
            int k = cfg.BombRadius;
            var once = new HashSet<Piece>();
            for (int r = -k; r <= k; r++)
                for (int c = -k; c <= k; c++)
                    hit(new(at.Row + r, at.Col + c), once);
        }
    }

    // Destroyers hit each cell when they reach its centre and vanish once past the edge (spec 20-22).
    void Flights(float dt)
    {
        foreach (var d in _destroyers.ToList())
        {
            d.Dist += cfg.DestroyerSpeed * dt;
            Cell at = d.From;
            while (d.Done < (int)d.Dist && board.InBounds(at))
            {
                d.Done++;
                at = new(d.From.Row + (int)d.Dir.Y * d.Done, d.From.Col + (int)d.Dir.X * d.Done);
                hit(at, d.Hit);
                if (d.Dir.Y < 0) hit(at with { Row = at.Row + 1 }, d.Hit); // a piece falling past it may have just crossed into the cell behind
            }
            if (!board.InBounds(at)) _destroyers.Remove(d);
        }
    }
}
