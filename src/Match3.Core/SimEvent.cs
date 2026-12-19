namespace Match3.Core;

public abstract record SimEvent;
public record Matched(List<(PieceColor? Color, List<Cell> Cells)> Groups, int Chain) : SimEvent;
public record Destroyed(Cell Cell) : SimEvent;
public record Landed(Cell Cell) : SimEvent;
public record Created(Cell Cell, PieceType Type) : SimEvent;
public record Killed(Cell Cell, int Chain) : SimEvent; // a piece started dying (match, destroyer or blast); scores
public record Fired(Cell Cell, Effect Effect) : SimEvent;
public record Swapped(Cell A, Cell B) : SimEvent; // a swap finished and stays
public record SwappedBack(Cell A, Cell B) : SimEvent; // the return slide of a failed swap finished
public record Reshuffled : SimEvent; // no moves were left, the board was recoloured
public record Settled : SimEvent; // fully idle again after matches or a reshuffle
