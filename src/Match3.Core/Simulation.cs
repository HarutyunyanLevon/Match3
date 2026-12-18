using System.Numerics;

namespace Match3.Core;

public class Simulation(Board board, Random rng)
{
    class Swap(Cell a, Cell b)
    {
        public readonly Cell A = a, B = b;
        public float T;
        public bool Returning;
    }

    public Board Board { get; } = board;
    readonly Random _rng = rng; // used by refill in step 6
    readonly List<Swap> _swaps = [];

    public bool TrySwap(Cell a, Cell b)
    {
        if (!Board.InBounds(a) || !Board.InBounds(b) || !a.IsAdjacent(b)) return false;
        if (Board[a] is not { State: PieceState.Idle } || Board[b] is not { State: PieceState.Idle }) return false;
        var s = new Swap(a, b);
        Exchange(s);
        _swaps.Add(s);
        return true;
    }

    public void Tick(float dt)
    {
        foreach (var s in _swaps.ToList())
        {
            s.T += dt;
            float k = Math.Max(0, 1 - s.T / Timings.Swap);
            Board[s.A]!.Offset = Delta(s.A, s.B) * k;
            Board[s.B]!.Offset = Delta(s.B, s.A) * k;
            if (s.T < Timings.Swap) continue;

            Board[s.A]!.State = Board[s.B]!.State = PieceState.Idle;
            if (!s.Returning && !Matcher.FindRuns(Board).Any(r => r.Cells.Contains(s.A) || r.Cells.Contains(s.B)))
            {
                s.Returning = true;
                s.T = 0;
                Exchange(s);
            }
            else _swaps.Remove(s);
        }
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
