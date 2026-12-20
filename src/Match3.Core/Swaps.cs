using System.Numerics;

namespace Match3.Core;

// Pieces sliding into each other's cells, and back if nothing matches (spec 10).
class Swaps(Board board, GameConfig cfg, List<SimEvent> events)
{
    class Swap(Cell a, Cell b)
    {
        public readonly Cell A = a, B = b;
        public float T;
        public bool Returning;
    }

    readonly List<Swap> _swaps = [];
    public int Count => _swaps.Count;
    readonly List<Cell> _moved = [];
    public IReadOnlyList<Cell> Moved => _moved; // pairs of cells a player swap moved a piece into, resolved this tick (spec 16, 24)

    public bool TryStart(Cell a, Cell b)
    {
        if (!board.InBounds(a) || !board.InBounds(b) || !a.IsAdjacent(b)) return false;
        if (!Free(a) || !Free(b)) return false;
        var s = new Swap(a, b);
        Exchange(s);
        _swaps.Add(s);
        return true;
    }

    bool Free(Cell c) => board[c] is { State: PieceState.Idle } && board.CanSwap(c);

    public void Tick(float dt)
    {
        _moved.Clear();
        foreach (var s in _swaps.ToList())
        {
            s.T += dt;
            float k = Math.Max(0, 1 - s.T / cfg.SwapTime);
            board[s.A]!.Offset = Delta(s.A, s.B) * k;
            board[s.B]!.Offset = Delta(s.B, s.A) * k;
            board[s.A]!.Progress = board[s.B]!.Progress = 1 - k;
            if (s.T < cfg.SwapTime) continue;

            board[s.A]!.State = board[s.B]!.State = PieceState.Idle;
            board[s.A]!.Progress = board[s.B]!.Progress = 0;
            if (!s.Returning && !Matcher.Fires(board[s.A]!, board[s.B]!) && !Matcher.Fires(board[s.B]!, board[s.A]!) && !Matcher.FindRuns(board).Any(r => r.Cells.Contains(s.A) || r.Cells.Contains(s.B)))
            {
                s.Returning = true;
                s.T = 0;
                Exchange(s);
            }
            else
            {
                if (!s.Returning) _moved.AddRange([s.A, s.B]);
                events.Add(s.Returning ? new SwappedBack(s.A, s.B) : new Swapped(s.A, s.B));
                _swaps.Remove(s);
            }
        }
    }

    // A piece of the swap is being destroyed: the other one stays in its new cell, so the swap counts.
    public void Cancel(Cell at)
    {
        foreach (var s in _swaps.Where(s => s.A == at || s.B == at).ToList())
        {
            _swaps.Remove(s);
            if (!s.Returning) events.Add(new Swapped(s.A, s.B));
            var other = board[s.A == at ? s.B : s.A]!; // shortcut: the partner snaps to its cell
            other.State = PieceState.Idle;
            other.Offset = Vector2.Zero;
            other.Progress = 0;
        }
    }

    // Swaps the two pieces in the grid and starts them sliding from their old cells.
    void Exchange(Swap s)
    {
        (board[s.A], board[s.B]) = (board[s.B], board[s.A]);
        foreach (var (at, from) in new[] { (s.A, s.B), (s.B, s.A) })
        {
            board[at]!.State = PieceState.Swapping;
            board[at]!.Offset = Delta(at, from);
        }
    }

    static Vector2 Delta(Cell at, Cell from) => new(from.Col - at.Col, from.Row - at.Row);
}
