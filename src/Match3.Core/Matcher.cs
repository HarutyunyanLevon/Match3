namespace Match3.Core;

public record Run(List<Cell> Cells, bool IsHorizontal);

public static class Matcher
{
    public const int MinRun = 3; // spec 7: 3+ in a row
    static readonly Layer[] Layers = Enum.GetValues<Layer>();

    // All horizontal and vertical runs of MinRun+ idle matchable pieces: coloured ones match by colour whatever their type, others by type. Crossing runs share a cell.
    public static List<Run> FindRuns(Board board)
    {
        var runs = new List<Run>();
        for (int i = 0; i < board.Size; i++)
        {
            Scan(board, runs, i, true);
            Scan(board, runs, i, false);
        }
        return runs;
    }

    // Runs sharing a cell (so the same colour) form one group, e.g. an L or T.
    internal static List<List<Run>> Groups(List<Run> runs)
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

    // First adjacent swap (right or down) that would create a match that hits something, or null if there is none.
    public static (Cell, Cell)? FindMove(Board board)
    {
        for (int r = 0; r < board.Size; r++)
            for (int c = 0; c < board.Size; c++)
                foreach (var b in new[] { new Cell(r, c + 1), new Cell(r + 1, c) })
                {
                    var a = new Cell(r, c);
                    if (!board.InBounds(b) || !board.CanSwap(a) || !board.CanSwap(b)) continue;
                    (board[a], board[b]) = (board[b], board[a]);
                    bool match = FindRuns(board).Any(run => (run.Cells.Contains(a) || run.Cells.Contains(b)) && run.Cells.Any(at => Layers.Any(l => board[at, l] is { Type.HitByMatch: true })));
                    (board[a], board[b]) = (board[b], board[a]);
                    if (match) return (a, b);
                }
        return null;
    }

    static void Scan(Board board, List<Run> runs, int line, bool horizontal)
    {
        var run = new List<Cell>();
        (PieceType?, PieceColor?)? key = null;
        for (int j = 0; j <= board.Size; j++)
        {
            var cell = horizontal ? new Cell(line, j) : new Cell(j, line);
            var p = j < board.Size ? board[cell] : null;
            (PieceType?, PieceColor?)? k = p is { State: PieceState.Idle, Type.CanMatch: true } ? (p.Color != null ? null : p.Type, p.Color) : null;
            if (k != null && k == key) { run.Add(cell); continue; }
            if (run.Count >= MinRun) runs.Add(new Run(run, horizontal));
            run = k != null ? [cell] : [];
            key = k;
        }
    }
}
