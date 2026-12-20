using Match3.Core;

namespace Match3.Tests;

static class TestBoards
{
    public static readonly int Size = new GameConfig().BoardSize;
    public static readonly PieceType Gem = new("gem", 'G', CanFall: true, CanSwap: true, CanMatch: true, HasColor: true, HitByMatch: true, HitByBonus: true);
    public static readonly PieceType LineH = Gem with { Id = "line_h", Symbol = '-', Effect = Effect.LineH };
    public static readonly PieceType LineV = Gem with { Id = "line_v", Symbol = '|', Effect = Effect.LineV };
    public static readonly PieceType Bomb = Gem with { Id = "bomb", Symbol = '*', Effect = Effect.Bomb };
    public static readonly PieceType Ice = new("ice", 'I', Layer.Cover, Hp: 2, CanBlock: true, HitByMatch: true, HitByBonus: true);
    public static readonly PieceType Box = new("box", 'B', Hp: 2, CanBlock: true, HitByNear: true, HitByBonus: true, DropChance: 0.3f);
    public static readonly PieceType Jelly = new("jelly", 'J', Layer.Bottom, HitByAbove: true);
    public static readonly PieceType Stone = new("stone", 'T', CanFall: true, HitByBonus: true);
    public static readonly PieceType Slime = new("slime", 'S', CanBlock: true, HitByNear: true, HitByBonus: true, Act: Act.Spread, ActSeconds: 4, ActMoves: 1);
    public static readonly PieceType Cherry = new("cherry", 'H', CanFall: true, CanSwap: true, Collect: true);
    public static readonly PieceType Chameleon = Gem with { Id = "chameleon", Symbol = 'M', Act = Act.Recolor, ActSeconds = 3, ActMoves = 1 };
    public static readonly PieceType ColorBall = new("color_ball", 'O', CanFall: true, CanSwap: true, HitByBonus: true, Effect: Effect.Color, FiresOnSwap: true);
    public static readonly PieceType Butterfly = Gem with { Id = "butterfly", Symbol = 'F', Effect = Effect.Fly };
    public static readonly PieceType Paint = Gem with { Id = "paint", Symbol = 'P', Effect = Effect.Paint };
    public static readonly PieceType Cake = new("cake", 'C', Width: 2, Height: 2, Hp: 8, CanBlock: true, HitByNear: true, HitByBonus: true, DropChance: 1);
    public static readonly PieceType Wafer = new("wafer", 'W', Width: 2, Hp: 2, CanFall: true, HitByNear: true, HitByBonus: true);
    public static readonly Dictionary<string, PieceType> Types = new[] { Gem, LineH, LineV, Bomb, Ice, Box, Jelly, Stone, Slime, Cherry, Chameleon, ColorBall, Butterfly, Paint, Cake, Wafer }.ToDictionary(t => t.Id);
    public static readonly Level Plain = new("Plain", new GameConfig().Duration, new GameConfig().Moves, [(Gem, 1)]) { Squares = false };

    // Rows of letters R G B Y P; lowercase = falling piece, '.' = empty. Missing rows/cols stay empty.
    public static Board Parse(params string[] rows)
    {
        var board = new Board(TestBoards.Size);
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
                board[r, c] = new Piece(Gem, color) { State = char.IsLower(ch) ? PieceState.Falling : PieceState.Idle };
            }
        return board;
    }

    // Parse, then fill every empty cell with a Y/P checker (or the next colour that makes no run), so the board is full and still.
    public static Board Full(params string[] rows)
    {
        var board = Parse(rows);
        for (int r = 0; r < TestBoards.Size; r++)
            for (int c = 0; c < TestBoards.Size; c++)
                if (board[r, c] == null)
                    for (int k = 0; k < 5; k++)
                    {
                        board[r, c] = new Piece(Gem, (PieceColor)((k + 3 + (r + c) % 2) % 5)); // Y/P checker first
                        if (!Matcher.FindRuns(board).Any(run => run.Cells.Contains(new(r, c)))) break;
                    }
        return board;
    }

    // The same pieces on a board where squares match.
    public static Board WithSquares(Board board)
    {
        var squares = new Board(board.Size) { Squares = true };
        foreach (var layer in Enum.GetValues<Layer>())
            foreach (var (at, p) in board.Pieces(layer)) squares[at, layer] = p;
        return squares;
    }

    // 4 colours in 2x2 tiles: no runs and no moves.
    public static Board Dead()
    {
        var row1 = "RGBYRGBY"; var row2 = "BYRGBYRG";
        return Parse(row1, row1, row2, row2, row1, row1, row2, row2);
    }

    public static IEnumerable<Piece?> Pieces(Board board) =>
        from r in Enumerable.Range(0, board.Size) from c in Enumerable.Range(0, board.Size) select board[r, c];

    // Every piece is in exactly the cells it covers, and nowhere twice.
    public static void AssertWhole(Board board)
    {
        foreach (var layer in Enum.GetValues<Layer>())
        {
            var seen = new HashSet<Piece>();
            int covered = 0;
            foreach (var (at, p) in board.Pieces(layer))
            {
                if (!seen.Add(p)) Assert.Fail($"{p.Type.Id} is at {at} and in another place too");
                foreach (var c in p.Type.CellsFrom(at))
                    if (board[c, layer] != p) Assert.Fail($"{p.Type.Id} at {at} misses {c}");
                covered += p.Type.Width * p.Type.Height;
            }
            Assert.Equal(board.Cells.Count(c => board[c, layer] != null), covered);
        }
    }

    public static bool Contains(Board board, Piece piece)
    {
        for (int r = 0; r < TestBoards.Size; r++)
            for (int c = 0; c < TestBoards.Size; c++)
                if (board[r, c] == piece) return true;
        return false;
    }
}
