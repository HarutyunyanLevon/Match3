namespace Match3.Core;

// Size x Size cells, 3 layers each. Gameplay uses Main only; layers are for drawing and click hit-testing.
public class Board(int size)
{
    public int Size { get; } = size;
    public bool Squares { get; init; } // 2x2 squares match too, and new bonuses drop
    readonly Piece?[,,] _cells = new Piece?[size, size, Enum.GetValues<Layer>().Length];

    public Piece? this[int row, int col, Layer layer]
    {
        get => _cells[row, col, (int)layer];
        set => _cells[row, col, (int)layer] = value;
    }

    public Piece? this[Cell c, Layer layer] { get => this[c.Row, c.Col, layer]; set => this[c.Row, c.Col, layer] = value; }
    public Piece? this[int row, int col] { get => this[row, col, Layer.Main]; set => this[row, col, Layer.Main] = value; }
    public Piece? this[Cell c] { get => this[c, Layer.Main]; set => this[c, Layer.Main] = value; }

    // Top-most non-empty layer: a click hits only this piece.
    public Piece? Top(Cell c) => this[c, Layer.Cover] ?? this[c, Layer.Main] ?? this[c, Layer.Bottom];

    // A blocking cover holds the cell: nothing falls in or out, and the piece in it cannot be swapped.
    public bool IsHeld(Cell c) => this[c, Layer.Cover] is { Type.CanBlock: true };
    public bool CanSwap(Cell c) => this[c] is { Type.CanSwap: true } && !IsHeld(c);

    public IEnumerable<Cell> Cells => from r in Enumerable.Range(0, Size) from c in Enumerable.Range(0, Size) select new Cell(r, c);

    public bool InBounds(Cell c) => c.Row >= 0 && c.Row < Size && c.Col >= 0 && c.Col < Size;
}
