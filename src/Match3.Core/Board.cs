namespace Match3.Core;

public class Board
{
    public const int Size = 8;
    readonly Piece?[,] _cells = new Piece?[Size, Size];

    public Piece? this[int row, int col]
    {
        get => _cells[row, col];
        set => _cells[row, col] = value;
    }

    public Piece? this[Cell c]
    {
        get => _cells[c.Row, c.Col];
        set => _cells[c.Row, c.Col] = value;
    }

    public static bool InBounds(Cell c) => c.Row is >= 0 and < Size && c.Col is >= 0 and < Size;
}
