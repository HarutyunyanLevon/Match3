using System.Numerics;

namespace Match3.Core;

public class Piece(PieceType type, PieceColor? color = null)
{
    public PieceType Type { get; internal set; } = type; // replaced by an edit of the table
    PieceColor? _color = color;
    public PieceColor? Color { get => Type.HasColor ? _color : null; set => _color = value; }
    public PieceState State = PieceState.Idle;
    public Vector2 Offset; // visual drift from its cell, in cells (X = col, Y = row)
    public float Progress; // 0..1 of the current Swapping/Dying/Shuffling/Cracked/Growing animation, 0 otherwise
    public float Velocity; // fall speed, cells/s
    int _damage; // stays when the type's hp is edited, which leaves at least 1
    public int Hp { get => Math.Max(State == PieceState.Dying ? 0 : 1, Type.Hp - _damage); set => _damage = Type.Hp - value; }
}
