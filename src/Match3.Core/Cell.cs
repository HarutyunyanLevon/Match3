namespace Match3.Core;

public readonly record struct Cell(int Row, int Col)
{
    public bool IsAdjacent(Cell o) => Math.Abs(Row - o.Row) + Math.Abs(Col - o.Col) == 1;
}
