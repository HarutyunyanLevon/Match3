namespace Match3.Core;

public static class Generator
{
    public static PieceColor RandomColor(Random rng, int colors) => (PieceColor)rng.Next(colors);

    // Fills empty cells and recolours existing pieces in place (also the reshuffle for dead boards)
    // so the board has no runs and at least one move.
    public static void Fill(Board board, Random rng, int colors, PieceType spawn)
    {
        do
        {
            for (int r = 0; r < Board.Size; r++)
                for (int c = 0; c < Board.Size; c++)
                {
                    PieceColor color;
                    do color = RandomColor(rng, colors);
                    while (c >= 2 && board[r, c - 1]!.Color == color && board[r, c - 2]!.Color == color
                        || r >= 2 && board[r - 1, c]!.Color == color && board[r - 2, c]!.Color == color);
                    if (board[r, c] is { } p) p.Color = p.Type.Colored ? color : null;
                    else board[r, c] = new Piece(spawn, color);
                }
        } while (Matcher.FindMove(board) == null);
    }
}
