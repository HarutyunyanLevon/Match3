namespace Match3.Core;

// Size x Size cells, 3 layers each. A piece larger than one cell is in all the cells it covers.
public class Board(int size)
{
    public int Size { get; } = size;
    public bool Squares { get; init; } // 2x2 squares match too, and new bonuses drop
    public IReadOnlyList<Cell> Cells { get; } = [.. from r in Enumerable.Range(0, size) from c in Enumerable.Range(0, size) select new Cell(r, c)];
    readonly Piece?[,,] _cells = new Piece?[size, size, Enum.GetValues<Layer>().Length];

    public Piece? this[int row, int col, Layer layer]
    {
        get => _cells[row, col, (int)layer];
        // Clears all cells of a large piece that was here, and fills all cells of a large one put here with its top-left cell.
        set
        {
            var at = new Cell(row, col);
            if (_cells[row, col, (int)layer] is { Type.IsLarge: true } old)
                foreach (var c in old.Type.CellsFrom(Origin(at, layer))) _cells[c.Row, c.Col, (int)layer] = null;
            if (value is { Type.IsLarge: true })
                foreach (var c in value.Type.CellsFrom(at))
                {
                    this[c, layer] = null;
                    _cells[c.Row, c.Col, (int)layer] = value;
                }
            else _cells[row, col, (int)layer] = value;
        }
    }

    public Piece? this[Cell c, Layer layer] { get => this[c.Row, c.Col, layer]; set => this[c.Row, c.Col, layer] = value; }
    public Piece? this[int row, int col] { get => this[row, col, Layer.Main]; set => this[row, col, Layer.Main] = value; }
    public Piece? this[Cell c] { get => this[c, Layer.Main]; set => this[c, Layer.Main] = value; }

    public Cell Origin(Cell at, Layer layer)
    {
        if (this[at, layer] is not { Type.IsLarge: true } p) return at;
        while (at.Row > 0 && this[at.Row - 1, at.Col, layer] == p) at = at with { Row = at.Row - 1 };
        while (at.Col > 0 && this[at.Row, at.Col - 1, layer] == p) at = at with { Col = at.Col - 1 };
        return at;
    }

    // Each piece once, with its top-left cell. Read lazily, so the loop may change the board.
    public IEnumerable<(Cell At, Piece Piece)> Pieces(Layer layer)
    {
        foreach (var at in Cells)
            if (this[at, layer] is { } p && Origin(at, layer) == at) yield return (at, p);
    }

    public bool Fits(Cell at, PieceType type) => InBounds(at) && type.Height <= Size - at.Row && type.Width <= Size - at.Col;

    public Piece? Top(Cell c) => this[c, Layer.Cover] ?? this[c, Layer.Main] ?? this[c, Layer.Bottom];

    // A blocking cover holds the cell: nothing falls in or out, and the piece in it cannot be swapped.
    public bool IsHeld(Cell c) => this[c, Layer.Cover] is { Type.CanBlock: true };
    public bool CanSwap(Cell c) => this[c] is { Type: { CanSwap: true, IsLarge: false } } && !IsHeld(c);

    public bool InBounds(Cell c) => c.Row >= 0 && c.Row < Size && c.Col >= 0 && c.Col < Size;
}
