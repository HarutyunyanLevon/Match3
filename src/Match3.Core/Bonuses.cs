using System.Numerics;

namespace Match3.Core;

// Which bonus a match creates, and what fired bonuses do: blasts, destroyers, butterflies, paint and colour balls.
// All of it waits until the match or hit that fired it is done.
class Bonuses(Simulation sim, GameConfig cfg, Random rng, Dictionary<string, PieceType> types)
{
    readonly List<Destroyer> _destroyers = [];
    readonly List<(Cell At, float T)> _blasts = []; // bombs waiting for BombDelay
    readonly List<Flyer> _flyers = [];
    readonly List<(Cell At, PieceColor Color)> _splashes = [];
    readonly List<Zap> _zaps = [];
    Board Board => sim.Board;
    public Dictionary<string, PieceType> Types { get; set; } = types;
    public IReadOnlyList<Destroyer> Destroyers => _destroyers;
    public IReadOnlyList<Flyer> Flyers => _flyers;
    public bool Active => _destroyers.Count > 0 || _blasts.Count > 0 || _flyers.Count > 0 || _splashes.Count > 0 || _zaps.Count > 0;

    // Bomb > Line > Butterfly: H x V crossing -> Bomb at the crossing (25); 5+ -> Bomb (23); exactly 4 -> Line perpendicular to the run (15, 18); a 2x2 square -> Butterfly.
    // destroyed = the matched cells whose candy died: only they can hold the bonus.
    public (Cell, PieceType)? For(List<Run> group, List<Cell> destroyed, IReadOnlyList<Cell> moved)
    {
        var runs = group.FindAll(r => !r.IsSquare);
        var cross = runs.Where(r => r.IsHorizontal).SelectMany(r => r.Cells)
            .Intersect(runs.Where(r => !r.IsHorizontal).SelectMany(r => r.Cells)).ToList();
        string? type = cross.Count > 0 || runs.Exists(r => r.Cells.Count >= cfg.BombRun) ? "bomb"
            : runs.Find(r => r.Cells.Count == cfg.LineRun) is { } line ? line.IsHorizontal ? "line_v" : "line_h"
            : runs.Count < group.Count ? "butterfly" : null;
        if (type == null || destroyed.Count == 0) return null;
        // Placement: the crossing, else the piece moved last, else lowest-then-leftmost (16, 24).
        var at = cross.Where(destroyed.Contains).Concat(destroyed.Where(moved.Contains))
            .Append(destroyed.OrderByDescending(c => c.Row).ThenBy(c => c.Col).First()).First();
        return (at, Types[type]);
    }

    // at = the cell it is drawn in, pos = where exactly. with = what it was swapped with, if that fired it.
    public void Fire(Cell at, Vector2 pos, Piece p, Piece? with)
    {
        switch (p.Type.Effect)
        {
            case Effect.Bomb: _blasts.Add((at, 0)); break;
            case Effect.LineH or Effect.LineV:
                foreach (int d in new[] { -1, 1 })
                    _destroyers.Add(new Destroyer(at, p.Type.Effect == Effect.LineH ? new(d, 0) : new(0, d)));
                break;
            case Effect.Fly: _flyers.Add(new(pos, p.Color)); break;
            case Effect.Paint when p.Color is { } color: _splashes.Add((at, color)); break;
            case Effect.Color when with is { Type.Effect: Effect.Color }:
                if (with.State != PieceState.Dying) _zaps.Add(new(at, null, true)); // one for both
                break;
            case Effect.Color: _zaps.Add(new(at, with?.Color, false)); break;
        }
    }

    public void Tick(float dt)
    {
        Blasts(dt);
        Flights(dt);
        Flutter(dt);
        Splash();
        Zaps(dt);
    }

    void Blasts(float dt)
    {
        for (int i = _blasts.Count - 1; i >= 0; i--)
        {
            var (at, t) = _blasts[i];
            if ((t += dt) < cfg.BombDelay) { _blasts[i] = (at, t); continue; }
            _blasts.RemoveAt(i);
            sim.Events.Add(new Exploded(at));
            int k = cfg.BombRadius;
            var once = new HashSet<Piece>();
            for (int r = -k; r <= k; r++)
                for (int c = -k; c <= k; c++)
                    sim.Hit(new(at.Row + r, at.Col + c), Cause.Bonus, once);
        }
    }

    // Destroyers hit each cell when they reach its centre and vanish once past the edge (spec 20-22).
    void Flights(float dt)
    {
        foreach (var d in _destroyers.ToList())
        {
            d.Dist += cfg.DestroyerSpeed * dt;
            Cell at = d.From;
            while (d.Done < (int)d.Dist && Board.InBounds(at))
            {
                d.Done++;
                at = new(d.From.Row + (int)d.Dir.Y * d.Done, d.From.Col + (int)d.Dir.X * d.Done);
                sim.Hit(at, Cause.Bonus, d.Hit);
                if (d.Dir.Y < 0) sim.Hit(at with { Row = at.Row + 1 }, Cause.Bonus, d.Hit); // a piece falling past it may have just crossed into the cell behind
            }
            if (!Board.InBounds(at)) _destroyers.Remove(d);
        }
    }

    // Butterflies follow their target, also while it falls, and hit it once. Without one they leave over the top edge.
    void Flutter(float dt)
    {
        foreach (var f in _flyers.ToList())
        {
            if (!f.Leaving && (f.Target is not { Type.HitByBonus: true } || sim.PosOf(f.Target) == null)) f.Leaving = (f.Target = Choose(f)) == null;
            var way = (f.Leaving ? f.Pos with { Y = -1 } : sim.PosOf(f.Target!)!.Value) - f.Pos;
            float step = cfg.FlySpeed * dt;
            if (way.Length() > step)
            {
                f.Way = Vector2.Normalize(way);
                f.Pos += f.Way * step;
                continue;
            }
            _flyers.Remove(f);
            if (!f.Leaving) sim.Strike(f.Target!);
        }
    }

    // A random piece whose hit brings a goal nearer, if it can one no other butterfly is after; else a random candy.
    Piece? Choose(Flyer flyer)
    {
        bool Wanted(Piece? p) => p is { State: not PieceState.Dying } && (p.Type.HitByBonus || p.Type.HitByAbove) && sim.Wanted(p.Type);
        var taken = _flyers.Where(f => f != flyer).Select(f => f.Target).ToHashSet();
        var hits = Board.Cells.Select(at => (At: at, sim.Target(at, Cause.Bonus)?.Piece)).Where(t => t.Piece != null).ToList(); // a large piece once per cell
        // Of the piece hit, what it covers (unless a free cell of that can be hit), and the jelly under it.
        bool Helps(Cell at, Piece hit) => Wanted(hit) || (hit.Type.Layer == Layer.Cover && Wanted(Board[at]) && !hits.Exists(t => t.Piece == Board[at])) || Wanted(Board[at, Layer.Bottom]);
        var goals = hits.Where(t => Helps(t.At, t.Piece!)).Select(t => t.Piece).Distinct().ToArray();
        var candies = hits.Where(t => t.Piece!.Color != null).Select(t => t.Piece).Distinct().ToArray();
        var from = new[] { [.. goals.Where(p => !taken.Contains(p))], goals, [.. candies.Where(p => !taken.Contains(p))], candies }.FirstOrDefault(c => c.Length > 0);
        return from?[rng.Next(from.Length)];
    }

    void Splash()
    {
        foreach (var (center, color) in _splashes)
        {
            var cells = new List<Cell>();
            foreach (var (from, at, p) in sim.Shown())
            {
                if (p.Color == null || Board.IsHeld(from) || Math.Max(Math.Abs(at.Row - center.Row), Math.Abs(at.Col - center.Col)) > cfg.PaintRadius) continue;
                p.Color = color;
                cells.Add(at);
            }
            sim.Events.Add(new Painted(center, color, cells));
        }
        _splashes.Clear();
    }

    // The nearest candies go first, the last one after ColorTime.
    void Zaps(float dt)
    {
        foreach (var z in _zaps.ToList())
        {
            if (z.Targets == null)
            {
                var candies = sim.Shown().Where(s => s.Piece.Color != null).ToList();
                var colors = candies.Select(s => s.Piece.Color).Distinct().ToArray();
                var color = z.All || colors.Length == 0 ? null : z.Color ?? colors[rng.Next(colors.Length)];
                z.Targets = [.. candies.Where(s => z.All || s.Piece.Color == color)
                    .OrderBy(s => Math.Pow(s.At.Row - z.From.Row, 2) + Math.Pow(s.At.Col - z.From.Col, 2)).Select(s => s.Piece).Distinct()];
            }
            z.T += dt;
            for (; z.Done < z.Targets.Length && z.T >= cfg.ColorTime * z.Done / z.Targets.Length; z.Done++)
            {
                if (sim.PosOf(z.Targets[z.Done]) is not { } pos) continue; // gone
                sim.Events.Add(new Zapped(z.From, pos, z.Targets[z.Done].Color));
                sim.Strike(z.Targets[z.Done]);
            }
            if (z.Done == z.Targets.Length) _zaps.Remove(z);
        }
    }

    // A fired colour ball. Color = what it was swapped with, null = a random one.
    class Zap(Cell from, PieceColor? color, bool all)
    {
        public readonly Cell From = from;
        public readonly PieceColor? Color = color;
        public readonly bool All = all;
        public Piece[]? Targets;
        public int Done;
        public float T;
    }
}
