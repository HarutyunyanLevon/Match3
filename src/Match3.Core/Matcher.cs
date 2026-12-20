namespace Match3.Core;

// Cells that match: a row, a column, or a 2x2 square.
public record Run(List<Cell> Cells, bool IsHorizontal, bool IsSquare = false);

public static class Matcher
{
    public const int MinRun = 3; // spec 7: 3+ in a row
    static readonly Layer[] Layers = Enum.GetValues<Layer>();

    // All horizontal and vertical runs of MinRun+ idle matchable pieces: coloured ones match by colour whatever their type, others by type. Crossing runs share a cell.
    // Where the board has squares on, every 2x2 of one colour too.
    public static List<Run> FindRuns(Board board)
    {
        var runs = new List<Run>();
        for (int i = 0; i < board.Size; i++)
        {
            Scan(board, runs, i, true);
            Scan(board, runs, i, false);
        }
        if (board.Squares)
            foreach (var at in board.Cells)
                if (Key(board, at) is (null, { }) key && Square(at).All(c => Key(board, c) == key)) runs.Add(new Run([.. Square(at)], false, true));
        return runs;
    }

    // The 2x2 with its top-left cell here.
    internal static Cell[] Square(Cell at) => [at, new(at.Row, at.Col + 1), new(at.Row + 1, at.Col), new(at.Row + 1, at.Col + 1)];

    // What it matches with: its colour, or its type if it has none. Null if it matches nothing now.
    static (PieceType?, PieceColor?)? Key(Board board, Cell at) =>
        board.InBounds(at) && board[at] is { State: PieceState.Idle, Type: { CanMatch: true, IsLarge: false } } p ? (p.Color != null ? null : p.Type, p.Color) : null;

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

    // Swapping it with the other fires it, no match needed. A colour ball needs a colour, or another colour ball.
    public static bool Fires(Piece p, Piece with) => p.Type.FiresOnSwap && p.Type.Effect != Effect.None
        && (p.Type.Effect != Effect.Color || with.Color != null || with.Type.Effect == Effect.Color);

    // First adjacent swap (right or down) that would create a match that hits something, or fire a piece; null if there is none.
    public static (Cell, Cell)? FindMove(Board board)
    {
        for (int r = 0; r < board.Size; r++)
            for (int c = 0; c < board.Size; c++)
                foreach (var b in new[] { new Cell(r, c + 1), new Cell(r + 1, c) })
                {
                    var a = new Cell(r, c);
                    if (!board.InBounds(b) || !board.CanSwap(a) || !board.CanSwap(b)) continue;
                    if (Fires(board[a]!, board[b]!) || Fires(board[b]!, board[a]!)) return (a, b);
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
            var k = Key(board, cell);
            if (k != null && k == key) { run.Add(cell); continue; }
            if (run.Count >= MinRun) runs.Add(new Run(run, horizontal));
            run = k != null ? [cell] : [];
            key = k;
        }
    }
}
