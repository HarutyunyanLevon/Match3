using Match3.Core;

namespace Match3.Tests;

static class TestBoards
{
    // Rows of letters R G B Y P; lowercase = falling piece, '.' = empty. Missing rows/cols stay empty.
    public static Board Parse(params string[] rows)
    {
        var board = new Board();
        for (int r = 0; r < rows.Length; r++)
            for (int c = 0; c < rows[r].Length; c++)
            {
                char ch = rows[r][c];
                if (ch == '.') continue;
                var color = char.ToUpper(ch) switch
                {
                    'R' => PieceColor.Red, 'G' => PieceColor.Green, 'B' => PieceColor.Blue,
                    'Y' => PieceColor.Yellow, 'P' => PieceColor.Purple,
                    _ => throw new ArgumentException($"bad char '{ch}'"),
                };
                board[r, c] = new Piece(color) { State = char.IsLower(ch) ? PieceState.Falling : PieceState.Idle };
            }
        return board;
    }
}
