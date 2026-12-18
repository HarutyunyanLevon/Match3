namespace Match3.Core;

public record Run(List<Cell> Cells, bool IsHorizontal);

public static class Matcher
{
    // All horizontal and vertical runs of 3+ same-colour idle pieces. Crossing runs share a cell.
    public static List<Run> FindRuns(Board board)
    {
        var runs = new List<Run>();
        for (int i = 0; i < Board.Size; i++)
        {
            Scan(board, runs, i, true);
            Scan(board, runs, i, false);
        }
        return runs;
    }

    // First adjacent swap (right or down) that would create a match, or null if there is none.
    public static (Cell, Cell)? FindMove(Board board)
    {
        for (int r = 0; r < Board.Size; r++)
            for (int c = 0; c < Board.Size; c++)
                foreach (var b in new[] { new Cell(r, c + 1), new Cell(r + 1, c) })
                {
                    var a = new Cell(r, c);
                    if (!Board.InBounds(b) || board[a] == null || board[b] == null) continue;
                    (board[a], board[b]) = (board[b], board[a]);
                    bool match = FindRuns(board).Count > 0;
                    (board[a], board[b]) = (board[b], board[a]);
                    if (match) return (a, b);
                }
        return null;
    }

    static void Scan(Board board, List<Run> runs, int line, bool horizontal)
    {
        var run = new List<Cell>();
        PieceColor? color = null;
        for (int j = 0; j <= Board.Size; j++)
        {
            var cell = horizontal ? new Cell(line, j) : new Cell(j, line);
            var p = j < Board.Size ? board[cell] : null;
            PieceColor? c = p is { State: PieceState.Idle } ? p.Color : null;
            if (c != null && c == color) { run.Add(cell); continue; }
            if (run.Count >= 3) runs.Add(new Run(run, horizontal));
            run = c != null ? [cell] : [];
            color = c;
        }
    }
}
