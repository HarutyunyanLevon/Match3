namespace Match3.Core;

public static class Generator
{
    public static PieceColor RandomColor(Random rng, int colors) => (PieceColor)rng.Next(colors);

    // Fills an empty board so it has no runs and at least MinMoves moves.
    public static void Fill(Board board, Random rng, GameConfig cfg, PieceType spawn)
    {
        foreach (var cell in board.Cells) board[cell] = new Piece(spawn);
        var free = board.Cells.ToHashSet(); // cells no planted move uses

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

        foreach (var cell in board.Cells)
            if (board[cell] is { Color: null }) Recolor(board, rng, cfg.Colors, cell);
    }

    // The reshuffle: moves the pieces of a full board to new cells so it has no runs and at least one move.
    // Pieces change colour only if no swap gets them out of a run. Nothing here makes a new run, so one pass over the cells is enough.
    public static void Rearrange(Board board, Random rng, int colors)
    {
        var pieces = board.Cells.Select(cell => board[cell]!).ToArray();
        rng.Shuffle(pieces);
        var gems = (pieces.GroupBy(p => p.Color).FirstOrDefault(g => g.Count() >= 3) ?? pieces.AsEnumerable()).Take(3).ToList();
        foreach (var gem in gems) gem.Color = gems[0].Color; // changes nothing unless no colour has 3 pieces

        // The planted cells are never in a line, so every run has another cell that can be changed. That includes the gap:
        // any colour that makes no run there keeps the move.
        var moves = Moves(board).ToArray();
        var planted = moves[rng.Next(moves.Length)].Gems;
        var rest = board.Cells.Except(planted).ToArray();
        foreach (var (cell, p) in planted.Concat(rest).Zip(gems.Concat(pieces.Except(gems)))) board[cell] = p;

        bool InRun(Cell cell) => MakesRun(board, cell, board[cell]!.Color);
        bool SwapOut(Cell a, Cell b)
        {
            (board[a], board[b]) = (board[b], board[a]);
            if (!InRun(a) && !InRun(b)) return true;
            (board[a], board[b]) = (board[b], board[a]);
            return false;
        }
        rng.Shuffle(rest);
        foreach (var cell in rest)
            if (InRun(cell) && !rest.Any(other => SwapOut(cell, other))) Recolor(board, rng, colors, cell);
    }

    // Every move shape: swapping Gems[0] into the gap lines it up with the other two, the gap being at either end or in the middle.
    static IEnumerable<(Cell Gap, Cell[] Gems)> Moves(Board board)
    {
        foreach (var gap in board.Cells)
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

    static void Recolor(Board board, Random rng, int colors, Cell at)
    {
        var free = FreeColors(board, at, colors);
        board[at]!.Color = free[rng.Next(free.Count)];
    }

    static bool MakesRun(Board board, Cell at, PieceColor? color)
    {
        int Same(int dr, int dc)
        {
            int n = 0;
            for (var c = new Cell(at.Row + dr, at.Col + dc); board.InBounds(c) && board[c]?.Color == color; c = new(c.Row + dr, c.Col + dc)) n++;
            return n;
        }
        return Same(0, -1) + 1 + Same(0, 1) >= Matcher.MinRun || Same(-1, 0) + 1 + Same(1, 0) >= Matcher.MinRun;
    }
}
