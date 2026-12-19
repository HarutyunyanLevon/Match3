namespace Match3.Core;

public abstract record SimEvent;
public record Matched(List<Cell> Cells, int Chain) : SimEvent;
public record Destroyed(Cell Cell) : SimEvent;
public record Landed(Cell Cell) : SimEvent;
public record Created(Cell Cell, PieceType Type) : SimEvent;
public record Killed(Cell Cell, int Chain) : SimEvent; // a piece started dying (match, destroyer or blast) drawn in Cell; scores
public record Fired(Cell Cell, Effect Effect) : SimEvent;
