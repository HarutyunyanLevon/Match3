namespace Match3.Core;

public readonly record struct Cell(int Row, int Col)
{
    public bool IsAdjacent(Cell o) => Math.Abs(Row - o.Row) + Math.Abs(Col - o.Col) == 1;
    public Cell[] Neighbours() => [new(Row - 1, Col), new(Row, Col - 1), new(Row, Col + 1), new(Row + 1, Col)];
}
