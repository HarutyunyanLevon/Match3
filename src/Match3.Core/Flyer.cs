using System.Numerics;

namespace Match3.Core;

// A fired butterfly on its way. Pos in cells (X = col, Y = row).
public class Flyer(Vector2 pos, PieceColor? color)
{
    public Vector2 Pos { get; internal set; } = pos;
    public Vector2 Way { get; internal set; } // the direction it flies in, length 1
    public readonly PieceColor? Color = color;
    internal Piece? Target;
    internal bool Leaving; // found nothing to hit
}
