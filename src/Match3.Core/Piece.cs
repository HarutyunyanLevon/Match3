using System.Numerics;

namespace Match3.Core;

public class Piece(PieceColor color)
{
    public PieceColor Color = color;
    public PieceState State = PieceState.Idle;
    public Vector2 Offset; // visual drift from its cell, in cells (X = col, Y = row)
}
