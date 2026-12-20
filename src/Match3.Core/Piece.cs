using System.Numerics;

namespace Match3.Core;

public class Piece(PieceType type, PieceColor? color = null)
{
    public readonly PieceType Type = type;
    public PieceColor? Color = type.HasColor ? color : null;
    public PieceState State = PieceState.Idle;
    public Vector2 Offset; // visual drift from its cell, in cells (X = col, Y = row)
    public float Progress; // 0..1 of the current Swapping/Dying/Shuffling/Cracked/Growing animation, 0 otherwise
    public float Velocity; // fall speed, cells/s
    public int Hp = type.Hp;
}
