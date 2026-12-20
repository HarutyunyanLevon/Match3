namespace Match3.Core;

public static class Generator
{
    public static PieceColor RandomColor(Random rng, int colors) => (PieceColor)rng.Next(colors);

    // A new piece during the game. A single type uses no random number.
    public static Piece Next(Random rng, int colors, IReadOnlyList<(PieceType Type, int Weight)> spawn)
    {
        int i = 0;
        if (spawn.Count > 1)
            for (long at = rng.NextInt64(spawn.Sum(s => (long)s.Weight)); at >= spawn[i].Weight; i++) at -= spawn[i].Weight;
        return new(spawn[i].Type, RandomColor(rng, colors));
    }

    static IEnumerable<PieceColor> AllColors(int colors) => Enumerable.Range(0, colors).Select(i => (PieceColor)i);

    // Fills the empty Main cells so that they make no runs (or squares, where they match) and at least MinMoves moves, or as many as fit around the pieces already there.
    // Those get a colour too if they need one.
    public static void Fill(Board board, Random rng, GameConfig cfg, PieceType gem)
    {
        bool bare = board.Cells.All(cell => board.Top(cell) == null);
        var cells = board.Cells.Where(cell => board[cell] == null).ToArray();
        foreach (var cell in cells) board[cell] = new Piece(gem);
        var free = cells.ToHashSet(); // new cells no planted move uses

        int planted = 0;
        var moves = Moves(board).ToArray();
        rng.Shuffle(moves);
        foreach (var move in moves)
        {
            if (planted == cfg.MinMoves) break;
            if (!board.CanSwap(move.Gap) || !board.CanSwap(move.Gems[0])) continue;
            if (!free.Contains(move.Gap) || !move.Gems.All(free.Contains) || !Plant(board, rng, cfg.Colors, move.Gems)) continue;
            free.Remove(move.Gap);
            free.ExceptWith(move.Gems);
            planted++;
        }
        foreach (var cell in board.Cells)
            if (board[cell] is { Color: null, Type.HasColor: true }) Recolor(board, rng, cfg.Colors, cell);
        if (bare ? planted < cfg.MinMoves : Matcher.FindMove(board) == null)
            throw new InvalidOperationException($"Only {planted} of MinMoves {cfg.MinMoves} fit on {(bare ? "a" : "this")} {board.Size}x{board.Size} board");
    }

    // The reshuffle: moves the free pieces of a full board to new cells so it has no runs and at least one move. All others stay.
    // Pieces change colour only if there is no move or no way out of a run without it. False, with nothing changed, if no move can be made at all.
    // Nothing here makes a new run, so one pass over the cells is enough.
    public static bool Rearrange(Board board, Random rng, int colors)
    {
        var cells = board.Cells.Where(cell => board.CanSwap(cell) && board[cell]!.Type is { Width: 1, Height: 1 }).ToArray();
        var old = cells.Select(cell => board[cell]!).ToArray();
        Piece[] pieces = [.. old];
        rng.Shuffle(pieces);
        foreach (var cell in cells) board[cell] = null;
        if (PlantFrom(pieces, board, rng, colors, [.. cells]) is not { } planted)
        {
            foreach (var (cell, p) in cells.Zip(old)) board[cell] = p;
            return false;
        }

        // The planted cells make no run with each other or the fixed pieces, so every run has another cell that can be changed.
        // That includes the gap: any colour that makes no run there keeps the move.
        var rest = cells.Except(planted).ToArray();
        foreach (var (cell, p) in rest.Zip(pieces.Except(planted.Select(cell => board[cell]!)).ToArray())) board[cell] = p;

        bool InRun(Cell cell) => board[cell] is { Type.CanMatch: true, Color: { } color } && MakesRun(board, cell, color);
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
        return true;
    }

    // Puts pieces into the free cells of one random move, and returns those cells; null if no move can be made.
    // The two gems beside the gap may be fixed pieces: then the others must have their colour.
    static Cell[]? PlantFrom(Piece[] pieces, Board board, Random rng, int colors, HashSet<Cell> free)
    {
        var gems = pieces.Where(p => p.Type is { HasColor: true, CanMatch: true, HitByMatch: true }).ToArray();
        var moves = Moves(board).Where(m => free.Contains(m.Gap) && free.Contains(m.Gems[0])
            && m.Gems.All(cell => free.Contains(cell) || board[cell] is { Type.CanMatch: true, Color: not null })).ToArray();
        if (moves.Length == 0) return null;
        int start = rng.Next(moves.Length);
        var order = gems.Select(p => p.Color).OfType<PieceColor>().Union(AllColors(colors)).ToArray();
        foreach (bool recolor in new[] { false, true })
            for (int i = 0; i < moves.Length; i++)
            {
                var move = moves[(start + i) % moves.Length].Gems;
                var open = move.Where(free.Contains).ToArray();
                foreach (var color in order)
                {
                    if (move.Except(open).Any(cell => board[cell]!.Color != color)) continue;
                    var picked = gems.OrderByDescending(p => p.Color == color).Take(open.Length).ToArray();
                    if (picked.Length < open.Length || (!recolor && picked[^1].Color != color)) continue;
                    foreach (var cell in open) board[cell] = new Piece(picked[0].Type, color); // a try, before any piece changes colour
                    bool fits = !open.Any(cell => MakesRun(board, cell, color));
                    foreach (var (cell, p) in open.Zip(picked)) board[cell] = fits ? p : null;
                    if (!fits) continue;
                    foreach (var p in picked) p.Color = color;
                    return open;
                }
            }
        return null;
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
        var order = AllColors(colors).ToArray();
        rng.Shuffle(order);
        foreach (var color in order)
        {
            foreach (var gem in gems) board[gem]!.Color = color;
            if (!gems.Any(gem => MakesRun(board, gem, color))) return true;
        }
        foreach (var gem in gems) board[gem]!.Color = null;
        return false;
    }

    // The colours that complete no run or square at the cell. Only those of the 4 cells beside it can, so with 5 colours there is always one.
    static List<PieceColor> FreeColors(Board board, Cell at, int colors) =>
        AllColors(colors).Where(color => !MakesRun(board, at, color)).ToList();

    // Gives the piece there a random colour that makes no ready match.
    internal static void Recolor(Board board, Random rng, int colors, Cell at)
    {
        var free = FreeColors(board, at, colors);
        board[at]!.Color = free[rng.Next(free.Count)];
    }

    static bool MakesRun(Board board, Cell at, PieceColor color)
    {
        int Same(int dr, int dc)
        {
            int n = 0;
            for (var c = new Cell(at.Row + dr, at.Col + dc); board.InBounds(c) && board[c] is { Type.CanMatch: true } p && p.Color == color; c = new(c.Row + dr, c.Col + dc)) n++;
            return n;
        }
        bool Is(Cell c) => c == at || (board.InBounds(c) && board[c] is { Type.CanMatch: true } p && p.Color == color);
        return Same(0, -1) + 1 + Same(0, 1) >= Matcher.MinRun || Same(-1, 0) + 1 + Same(1, 0) >= Matcher.MinRun
            || (board.Squares && Matcher.Square(new(at.Row - 1, at.Col - 1)).Any(corner => Matcher.Square(corner).All(Is)));
    }
}
