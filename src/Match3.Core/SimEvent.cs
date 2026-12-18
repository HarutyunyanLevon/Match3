namespace Match3.Core;

public abstract record SimEvent;
public record Matched(List<Cell> Cells, int Chain) : SimEvent;
public record Destroyed(Cell Cell) : SimEvent;
public record Landed(Cell Cell) : SimEvent;
public record Created(Cell Cell, PieceType Type) : SimEvent;
