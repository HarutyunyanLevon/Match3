using System.Numerics;

namespace Match3.Core;

public class Simulation(Board board, Random rng, GameConfig cfg, Dictionary<string, PieceType> types)
{
    readonly PieceType spawn = types["gem"];
    readonly List<Cell> _moved = []; // cells a player swap moved a piece into, resolved this tick (spec 16, 24)
    class Swap(Cell a, Cell b)
    {
        public readonly Cell A = a, B = b;
        public float T;
        public bool Returning;
    }

    public Board Board { get; } = board;
    readonly Random _rng = rng;
    readonly List<Swap> _swaps = [];
    public List<SimEvent> Events { get; } = []; // what happened during the last Tick
    int _chain; // match passes since the board was last fully idle
    readonly List<Destroyer> _destroyers = [];
    public IReadOnlyList<Destroyer> Destroyers => _destroyers;
    readonly List<(Cell At, float T)> _blasts = []; // bombs waiting for BombDelay
    bool _destroyAll;

    public bool TrySwap(Cell a, Cell b)
    {
        if (!Board.InBounds(a) || !Board.InBounds(b) || !a.IsAdjacent(b)) return false;
        if (Board[a] is not { State: PieceState.Idle, Type.Swappable: true } || Board[b] is not { State: PieceState.Idle, Type.Swappable: true }) return false;
        var s = new Swap(a, b);
        Exchange(s);
        _swaps.Add(s);
        return true;
    }

    // Replaces the resting piece (or fills the empty cell) on the type's layer; the next Tick finds any match.
    public bool Place(Cell at, PieceType type, PieceColor? color)
    {
        if (!Board.InBounds(at) || Board[at, type.Layer] is { State: not PieceState.Idle }) return false;
        Board[at, type.Layer] = new Piece(type, color);
        return true;
    }

    // Runs inside the next Tick, because only events of a Tick are scored and logged.
    public void DestroyAll() => _destroyAll = true;

    public void Tick(float dt)
    {
        Events.Clear();
        _moved.Clear();
        if (_destroyAll) KillAll();
        Deaths(dt);
        Blasts(dt);
        Flights(dt);
        Gravity();
        Falls(dt);
        // Swaps resolve after gravity so a finished swap's match is caught by the pass below before anything can fall.
        Swaps(dt);
        Matches();
    }

    void KillAll()
    {
        _destroyAll = false;
        _chain = Math.Max(1, _chain);
        for (int r = 0; r < Board.Size; r++)
            for (int c = 0; c < Board.Size; c++)
                Kill(new(r, c));
    }

    void Deaths(float dt)
    {
        for (int r = 0; r < Board.Size; r++)
            for (int c = 0; c < Board.Size; c++)
                if (Board[r, c] is { State: PieceState.Dying } p && (p.Progress += dt / cfg.DeathTime) >= 1)
                {
                    Board[r, c] = null;
                    Events.Add(new Destroyed(new(r, c)));
                }
    }

    // A column is a stack: going bottom to top, a piece never gets closer than one cell to the one below, so lower pieces land first.
    void Falls(float dt)
    {
        for (int c = 0; c < Board.Size; c++)
        {
            float below = Board.Size, belowSpeed = 0; // drawn row and speed of the next piece down, at first the floor
            for (int r = Board.Size - 1; r >= 0; r--)
            {
                if (Board[r, c] is not { } p) continue;
                float y = p.State == PieceState.Swapping ? r : r + p.Offset.Y;
                if (p.State == PieceState.Falling)
                {
                    p.Velocity = Math.Min(cfg.FallMaxSpeed, p.Velocity + cfg.FallAcceleration * dt);
                    float next = y + p.Velocity * dt, limit = Math.Min(r, below - 1);
                    if (next > limit)
                    {
                        p.Velocity = Math.Min(p.Velocity, belowSpeed);
                        next = Math.Max(y, limit); // held back, but never moved up
                    }
                    y = next;
                    p.Offset.Y = y - r;
                    if (y >= r)
                    {
                        p.State = PieceState.Idle;
                        p.Offset.Y = p.Velocity = 0;
                        Events.Add(new Landed(new(r, c)));
                    }
                }
                below = y;
                belowSpeed = p.Velocity;
            }
        }
    }

    void Swaps(float dt)
    {
        foreach (var s in _swaps.ToList())
        {
            s.T += dt;
            float k = Math.Max(0, 1 - s.T / cfg.SwapTime);
            Board[s.A]!.Offset = Delta(s.A, s.B) * k;
            Board[s.B]!.Offset = Delta(s.B, s.A) * k;
            Board[s.A]!.Progress = Board[s.B]!.Progress = 1 - k;
            if (s.T < cfg.SwapTime) continue;

            Board[s.A]!.State = Board[s.B]!.State = PieceState.Idle;
            Board[s.A]!.Progress = Board[s.B]!.Progress = 0;
            if (!s.Returning && !Matcher.FindRuns(Board).Any(r => r.Cells.Contains(s.A) || r.Cells.Contains(s.B)))
            {
                s.Returning = true;
                s.T = 0;
                Exchange(s);
            }
            else
            {
                if (!s.Returning) _moved.AddRange([s.A, s.B]);
                Events.Add(s.Returning ? new SwappedBack(s.A, s.B) : new Swapped(s.A, s.B));
                _swaps.Remove(s);
            }
        }
    }

    void Matches()
    {
        var groups = Groups(Matcher.FindRuns(Board));
        if (groups.Count > 0)
        {
            _chain++;
            var matched = new List<(PieceColor?, List<Cell>)>();
            foreach (var group in groups)
            {
                var cells = group.SelectMany(r => r.Cells).Distinct().ToList();
                var (at, type) = Bonus(group, cells);
                foreach (var cell in cells) Kill(cell); // the piece at the bonus cell dies too (and fires if it is a bonus)
                matched.Add((Board[cells[0]]!.Color, cells));
                if (type == null) continue;
                Board[at] = new Piece(type, Board[at]!.Color);
                Events.Add(new Created(at, type));
            }
            Events.Add(new Matched(matched, _chain));
        }
        else if (AllIdle())
        {
            _chain = 0;
            if (Matcher.FindMove(Board) == null)
            {
                Generator.Fill(Board, _rng, cfg.Colors, spawn);
                Events.Add(new Reshuffled());
            }
        }
    }

    // Runs sharing a cell (so the same colour) form one group, e.g. an L or T.
    static List<List<Run>> Groups(List<Run> runs)
    {
        var groups = new List<List<Run>>();
        foreach (var run in runs)
        {
            var g = new List<Run> { run };
            foreach (var o in groups.Where(o => o.Any(x => x.Cells.Intersect(run.Cells).Any())).ToList())
            {
                g.AddRange(o);
                groups.Remove(o);
            }
            groups.Add(g);
        }
        return groups;
    }

    // Bomb > Line: H x V crossing -> Bomb at the crossing (25); 5+ -> Bomb (23); exactly 4 -> Line perpendicular to the run (15, 18).
    (Cell, PieceType?) Bonus(List<Run> group, List<Cell> cells)
    {
        var cross = group.Where(r => r.IsHorizontal).SelectMany(r => r.Cells)
            .Intersect(group.Where(r => !r.IsHorizontal).SelectMany(r => r.Cells)).ToList();
        if (cross.Count > 0) return (cross[0], types["bomb"]);
        // No crossing means the group is a single run. Placement: the piece moved last, else lowest-then-leftmost (16, 24).
        var run = group[0];
        var at = cells.Where(_moved.Contains).Append(cells.OrderByDescending(c => c.Row).ThenBy(c => c.Col).First()).First();
        if (run.Cells.Count >= cfg.BombRun) return (at, types["bomb"]);
        if (run.Cells.Count == cfg.LineRun) return (at, types[run.IsHorizontal ? "line_v" : "line_h"]);
        return (at, null);
    }

    // Per column: pieces drop into gaps below them right away in the grid and are drawn above (Offset.Y < 0)
    // until they fall in. Dying/swapping/non-fallable pieces block; empty top cells get new pieces from above the board.
    void Gravity()
    {
        for (int c = 0; c < Board.Size; c++)
        {
            int empty = -1; // lowest unfilled empty row above the last blocker
            for (int r = Board.Size - 1; r >= 0; r--)
            {
                var p = Board[r, c];
                if (p == null) { if (empty < 0) empty = r; }
                else if (p.State is PieceState.Dying or PieceState.Swapping || !p.Type.Fallable) empty = -1;
                else if (empty >= 0)
                {
                    Board[r, c] = null;
                    Board[empty, c] = p;
                    p.Offset.Y -= empty - r;
                    p.State = PieceState.Falling;
                    empty--;
                }
            }
            // New pieces stack up from just above the board, or above the piece below if that is still up there.
            float top = empty + 1 < Board.Size ? Math.Min(0, empty + 1 + Board[empty + 1, c]!.Offset.Y) : 0;
            for (int r = empty; r >= 0; r--)
                Board[r, c] = new Piece(spawn, Generator.RandomColor(_rng, cfg.Colors)) { State = PieceState.Falling, Offset = new(0, --top - r) };
        }
    }

    // The cell a grid cell's piece is drawn in: its centre is inside. May be above the board; swapping pieces count by their grid cell.
    Cell DrawnAt(Cell at) => Board[at] is { State: not PieceState.Swapping } p ? at with { Row = (int)MathF.Floor(at.Row + p.Offset.Y + 0.5f) } : at;

    // Destroyers and blasts kill the piece drawn in the cell, which while falling belongs to a lower grid cell.
    void Hit(Cell at)
    {
        if (!Board.InBounds(at)) return;
        for (int r = 0; r < Board.Size; r++)
        {
            var from = new Cell(r, at.Col);
            if (Board[from] is not { State: not PieceState.Dying } || DrawnAt(from) != at) continue;
            Kill(from);
            return;
        }
    }

    // The one way a piece is destroyed: it starts dying where it is drawn, scores, and fires its effect from there (spec 19, 22, 27, 28).
    void Kill(Cell at)
    {
        if (Board[at] is not { } p || p.State == PieceState.Dying) return;
        var drawn = DrawnAt(at);
        foreach (var s in _swaps.Where(s => s.A == at || s.B == at).ToList())
        {
            _swaps.Remove(s);
            var other = Board[s.A == at ? s.B : s.A]!; // shortcut: the partner snaps to its cell
            other.State = PieceState.Idle;
            other.Offset = Vector2.Zero;
            other.Progress = 0;
        }
        if (p.State == PieceState.Swapping) p.Offset = Vector2.Zero;
        p.State = PieceState.Dying;
        p.Progress = p.Velocity = 0;
        Events.Add(new Killed(drawn, _chain));
        var e = p.Type.Effect;
        if (e == Effect.None) return;
        Events.Add(new Fired(drawn, e));
        if (e == Effect.Bomb) _blasts.Add((drawn, 0));
        else
            foreach (int d in new[] { -1, 1 })
                _destroyers.Add(new Destroyer(drawn, e == Effect.LineH ? new(d, 0) : new(0, d)));
    }

    void Blasts(float dt)
    {
        for (int i = _blasts.Count - 1; i >= 0; i--)
        {
            var (at, t) = _blasts[i];
            if ((t += dt) < cfg.BombDelay) { _blasts[i] = (at, t); continue; }
            _blasts.RemoveAt(i);
            int k = cfg.BombRadius;
            for (int r = -k; r <= k; r++)
                for (int c = -k; c <= k; c++)
                    Hit(new(at.Row + r, at.Col + c));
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
                Hit(at);
                if (d.Dir.Y < 0) Hit(at with { Row = at.Row + 1 }); // a piece falling past it may have just crossed into the cell behind
            }
            if (!Board.InBounds(at)) _destroyers.Remove(d);
        }
    }

    bool AllIdle()
    {
        if (_destroyers.Count > 0 || _blasts.Count > 0) return false;
        for (int r = 0; r < Board.Size; r++)
            for (int c = 0; c < Board.Size; c++)
                if (Board[r, c] is not { State: PieceState.Idle }) return false;
        return true;
    }

    // Swaps the two pieces in the grid and starts them sliding from their old cells.
    void Exchange(Swap s)
    {
        (Board[s.A], Board[s.B]) = (Board[s.B], Board[s.A]);
        foreach (var (at, from) in new[] { (s.A, s.B), (s.B, s.A) })
        {
            Board[at]!.State = PieceState.Swapping;
            Board[at]!.Offset = Delta(at, from);
        }
    }

    static Vector2 Delta(Cell at, Cell from) => new(from.Col - at.Col, from.Row - at.Row);
}
