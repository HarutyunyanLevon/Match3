using System.Numerics;

namespace Match3.Core;

// The cell of a piece larger than one is its top-left one.
public abstract record SimEvent;
public record Matched(List<(PieceColor? Color, List<Cell> Cells, int Kills)> Groups, int Chain) : SimEvent; // Kills = how many Killed the group caused: the last ones of the tick, group by group
public record Destroyed(Cell Cell) : SimEvent;
public record Landed(Cell Cell) : SimEvent;
public record Created(Cell Cell, PieceType Type) : SimEvent;
public record Dropped(Cell Cell, PieceType Type) : SimEvent; // a destroyed piece or a long cascade left a new bonus
public record Damaged(Cell Cell, PieceType Type, int Hp) : SimEvent; // a piece was hit and has Hp left
public record Killed(Cell Cell, PieceType Type, PieceColor? Color, int Chain) : SimEvent; // a piece started dying drawn in Cell; scores
public record Collected(Cell Cell, PieceType Type, PieceColor? Color, int Chain) : Killed(Cell, Type, Color, Chain); // not destroyed: it leaves from the bottom row
public record Spread(Cell From, Cell To, Piece Eaten) : SimEvent; // a new piece like the one in From grows in To, in place of Eaten
public record Recolored(Cell Cell, PieceColor Color) : SimEvent;
public record Fired(Cell Cell, Effect Effect, PieceColor? Color) : SimEvent;
public record Exploded(Cell Cell) : SimEvent; // a bomb's blast hit, BombDelay after it fired
public record Painted(Cell Cell, PieceColor Color, List<Cell> Cells) : SimEvent; // a splash around Cell gave Cells its colour
public record Zapped(Cell From, Vector2 At, PieceColor? Color) : SimEvent; // a colour ball fired from From hit a candy drawn at At (X = col, Y = row)
public record Swapped(Cell A, Cell B) : SimEvent; // a swap finished and stays
public record SwappedBack(Cell A, Cell B) : SimEvent; // the return slide of a failed swap finished
public record ReshuffleStarted(bool Requested) : SimEvent; // not requested: no moves were left
public record GoalReached(PieceType Type) : SimEvent; // from GameSession: none is needed any more
public record NoMoves : SimEvent; // no moves were left and no reshuffle can make one
