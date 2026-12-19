namespace Match3.Core;

public static class Generator
{
    public static PieceColor RandomColor(Random rng, int colors) => (PieceColor)rng.Next(colors);

    // Fills empty cells and recolours existing pieces in place (also the reshuffle for dead boards)
    // so the board has no runs and at least MinMoves moves.
    public static void Fill(Board board, Random rng, GameConfig cfg, PieceType spawn)
    {
        var free = new HashSet<Cell>(); // cells no planted move uses
        foreach (var cell in Cells(board))
        {
            var p = board[cell] ??= new Piece(spawn);
            p.Color = null;
            if (p.Type.Colored) free.Add(cell);
        }

        int planted = 0;
        var moves = Moves(board).ToArray();
        rng.Shuffle(moves);
        foreach (var move in moves)
        {
            if (planted == cfg.MinMoves) break;
            if (!free.Contains(move.Gap) || !move.Gems.All(free.Contains) || !Plant(board, rng, cfg.Colors, move.Gems)) continue;
            free.Remove(move.Gap);
            free.ExceptWith(move.Gems);
            planted++;
        }
        if (planted < cfg.MinMoves)
            throw new InvalidOperationException($"Only {planted} of MinMoves {cfg.MinMoves} fit on a {board.Size}x{board.Size} board");

        foreach (var cell in Cells(board))
            if (board[cell] is { Type.Colored: true, Color: null } p)
            {
                var colors = FreeColors(board, cell, cfg.Colors);
                p.Color = colors[rng.Next(colors.Count)];
            }
    }

    // Every move shape: swapping Gems[0] into the gap lines it up with the other two, the gap being at either end or in the middle.
    static IEnumerable<(Cell Gap, Cell[] Gems)> Moves(Board board)
    {
        foreach (var gap in Cells(board))
        {
            Cell At(int dr, int dc) => new(gap.Row + dr, gap.Col + dc);
            Cell[] sides = [At(0, 1), At(1, 0), At(0, -1), At(-1, 0)];
            Cell[][] pairs =
            [
                [At(0, -2), At(0, -1)], [At(0, -1), At(0, 1)], [At(0, 1), At(0, 2)],
                [At(-2, 0), At(-1, 0)], [At(-1, 0), At(1, 0)], [At(1, 0), At(2, 0)],
            ];
            foreach (var pair in pairs)
                foreach (var mover in sides.Except(pair))
                {
                    Cell[] gems = [mover, .. pair];
                    if (gems.All(board.InBounds)) yield return (gap, gems);
                }
        }
    }

    // Gives the cells one random colour that makes no run; false, with the cells uncoloured, if there is none.
    static bool Plant(Board board, Random rng, int colors, Cell[] gems)
    {
        var order = Enumerable.Range(0, colors).Select(i => (PieceColor)i).ToArray();
        rng.Shuffle(order);
        foreach (var color in order)
        {
            foreach (var gem in gems) board[gem]!.Color = color;
            if (!gems.Any(gem => MakesRun(board, gem, color))) return true;
        }
        foreach (var gem in gems) board[gem]!.Color = null;
        return false;
    }

    // The colours that complete no run at the cell. At most 2 per axis are blocked, so with 5 colours there is always one.
    static List<PieceColor> FreeColors(Board board, Cell at, int colors) =>
        Enumerable.Range(0, colors).Select(i => (PieceColor)i).Where(color => !MakesRun(board, at, color)).ToList();

    static bool MakesRun(Board board, Cell at, PieceColor color)
    {
        int Same(int dr, int dc)
        {
            int n = 0;
            for (var c = new Cell(at.Row + dr, at.Col + dc); board.InBounds(c) && board[c]?.Color == color; c = new(c.Row + dr, c.Col + dc)) n++;
            return n;
        }
        return Same(0, -1) + 1 + Same(0, 1) >= Matcher.MinRun || Same(-1, 0) + 1 + Same(1, 0) >= Matcher.MinRun;
    }

    static IEnumerable<Cell> Cells(Board board)
    {
        for (int r = 0; r < board.Size; r++)
            for (int c = 0; c < board.Size; c++)
                yield return new(r, c);
    }
}
