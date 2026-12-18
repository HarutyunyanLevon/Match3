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

    public bool TrySwap(Cell a, Cell b)
    {
        if (!Board.InBounds(a) || !Board.InBounds(b) || !a.IsAdjacent(b)) return false;
        if (Board[a] is not { State: PieceState.Idle, Type.Swappable: true } || Board[b] is not { State: PieceState.Idle, Type.Swappable: true }) return false;
        var s = new Swap(a, b);
        Exchange(s);
        _swaps.Add(s);
        return true;
    }

    public void Tick(float dt)
    {
        Events.Clear();
        _moved.Clear();
        Deaths(dt);
        Gravity();
        Falls(dt);
        // Swaps resolve after gravity so a finished swap's match is caught by the pass below before anything can fall.
        Swaps(dt);
        Matches();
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

    void Falls(float dt)
    {
        for (int r = 0; r < Board.Size; r++)
            for (int c = 0; c < Board.Size; c++)
                if (Board[r, c] is { State: PieceState.Falling } p)
                {
                    p.Velocity = Math.Min(cfg.FallMaxSpeed, p.Velocity + cfg.FallAcceleration * dt);
                    p.Offset.Y = Math.Min(0, p.Offset.Y + p.Velocity * dt);
                    if (p.Offset.Y < 0) continue;
                    p.State = PieceState.Idle;
                    p.Velocity = 0;
                    Events.Add(new Landed(new(r, c)));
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
                _swaps.Remove(s);
            }
        }
    }

    void Matches()
    {
        var matched = new List<Cell>();
        foreach (var group in Groups(Matcher.FindRuns(Board)))
        {
            var cells = group.SelectMany(r => r.Cells).Distinct().ToList();
            var (at, type) = Bonus(group, cells);
            var dying = cells.Where(c => type == null || c != at).ToList();
            foreach (var cell in dying) Board[cell]!.State = PieceState.Dying;
            matched.AddRange(dying);
            if (type == null) continue;
            Board[at] = new Piece(type, Board[at]!.Color); // a matched bonus just dies like a gem for now (firing is B3)
            Events.Add(new Created(at, type));
        }
        if (matched.Count > 0) Events.Add(new Matched(matched, ++_chain));
        else if (AllIdle())
        {
            _chain = 0;
            if (Matcher.FindMove(Board) == null) Generator.Fill(Board, _rng, cfg.Colors, spawn);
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
        if (run.Cells.Count >= 5) return (at, types["bomb"]);
        if (run.Cells.Count == 4) return (at, types[run.IsHorizontal ? "line_v" : "line_h"]);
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
            for (int r = empty; r >= 0; r--)
                Board[r, c] = new Piece(spawn, Generator.RandomColor(_rng, cfg.Colors)) { State = PieceState.Falling, Offset = new(0, -(empty + 1)) };
        }
    }

    bool AllIdle()
    {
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
