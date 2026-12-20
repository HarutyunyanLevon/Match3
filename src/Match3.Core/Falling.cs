using System.Numerics;

namespace Match3.Core;

// Gravity, spawning, sliding, growing and falling.
class Falling(Board board, Random rng, GameConfig cfg, IReadOnlyList<(PieceType Type, int Weight)> spawn, List<SimEvent> events)
{
    public IReadOnlyList<(PieceType Type, int Weight)> Spawn { get; set; } = spawn;
    readonly int[] _side = [.. Enumerable.Repeat(1, board.Size)]; // per column: where the last slide into it came from, 1 = right

    // The grid changes right away: pieces drop into gaps below them and are drawn above (Offset.Y < 0) until they fall in.
    // Pieces that cannot fall and held cells block; empty top cells get new pieces from above the board.
    // Row by row, so that all that is under a large piece has moved before it: it drops as one, as far as all its columns let it.
    public void Gravity()
    {
        var empty = new int[board.Size]; // per column: lowest unfilled empty row above the last blocker
        Array.Fill(empty, -1);
        for (int r = board.Size - 1; r >= 0; r--)
        {
            for (int c = 0; c < board.Size; c++)
                if (SlidingOut(r, c)) empty[c] = -1; // the pieces above wait until it is out of their way
            for (int c = 0; c < board.Size; c++)
            {
                var p = board[r, c];
                if (p == null && !board.IsHeld(new(r, c)))
                {
                    empty[c] = Math.Max(empty[c], r);
                    continue;
                }
                var at = board.Origin(new(r, c), Layer.Main);
                var (width, height) = p == null ? (1, 1) : (p.Type.Width, p.Type.Height);
                if (c != at.Col || r != at.Row + height - 1) continue; // a large piece moves with its bottom left cell
                int to = empty[c]; // the row its bottom gets to
                for (int col = c + 1; col < c + width; col++) to = Math.Min(to, empty[col]);
                if (p == null || !p.Type.CanFall || p.Offset.X != 0 || p.State is PieceState.Dying or PieceState.Swapping or PieceState.Growing || IsHeld(p, at)) to = -1;
                if (to >= 0)
                {
                    board[at] = null;
                    board[to - height + 1, c] = p;
                    p!.Offset.Y -= to - r;
                    p.State = PieceState.Falling;
                }
                Array.Fill(empty, to < 0 ? -1 : to - height, c, width);
            }
        }
        for (int c = 0; c < board.Size; c++)
        {
            // New pieces stack up from just above the board, or above the piece below if that is still up there.
            int below = empty[c] + 1;
            float top = below < board.Size ? Math.Min(0, below + (board[below, c]?.Offset.Y ?? 0)) : 0;
            for (int r = empty[c]; r >= 0; r--)
            {
                var p = board[r, c] = Generator.Next(rng, cfg.Colors, Spawn);
                p.State = PieceState.Falling;
                p.Offset = new(0, --top - r);
            }
        }
        FillGaps();
    }

    // Gaps left under something that stays: a piece beside it slides in, or a new one grows where none can ever come.
    void FillGaps()
    {
        var fed = Fed();
        var top = new float[board.Size]; // per column: drawn row of the highest piece so far
        Array.Fill(top, board.Size);
        for (int r = board.Size - 1; r >= 0; r--)
        {
            for (int c = 0; c < board.Size; c++)
                if (board[r, c] is { } p)
                {
                    var (y, old) = Drawn(p, r, c);
                    top[c] = Math.Min(top[c], y);
                    top[old] = Math.Min(top[old], y);
                }
            for (int c = 0; c < board.Size; c++)
            {
                if (board[r, c] != null) continue;
                if (!fed[r, c])
                {
                    // Unless it is held, it waits for what is still drawn in it, and for the gap below, so that they grow together.
                    if (!Closed(r, c) && (top[c] < r + 1 || (r + 1 < board.Size && board[r + 1, c] == null && !fed[r + 1, c]))) continue;
                    (board[r, c] = Generator.Next(rng, cfg.Colors, Spawn)).State = PieceState.Growing;
                    top[c] = Math.Min(top[c], r);
                }
                else if (r > 0 && Closed(r - 1, c) && !board.IsHeld(new(r, c)) && top[c] >= r) Slide(r, c, top);
            }
        }
    }

    // If both sides can, they take turns.
    void Slide(int r, int c, float[] top)
    {
        foreach (int side in new[] { -_side[c], _side[c] })
        {
            int from = c + side;
            if (!Open(r, from) || board[r, from] is not { } under || board.IsHeld(new(r - 1, from))) continue; // it would fall straight down, or is held
            if (Drawn(under, r, from).Row < r) continue; // just set free above a piece that is still sliding in
            if (board[r - 1, from] is not { State: PieceState.Idle } p || !Falls(p.Type)) continue;
            (board[r - 1, from], board[r, c]) = (null, p);
            p.State = PieceState.Falling;
            p.Offset = new(side, -1);
            top[c] = top[from] = r - 1;
            _side[c] = side;
            return;
        }
    }

    // The cells a piece from above the board can get to, straight down or by slides.
    bool[,] Fed()
    {
        var fed = new bool[board.Size, board.Size];
        for (int r = 0; r < board.Size; r++)
            for (int c = 0; c < board.Size; c++)
                fed[r, c] = Open(r, c) && (r == 0 || fed[r - 1, c] || (Open(r, c - 1) && fed[r - 1, c - 1]) || (Open(r, c + 1) && fed[r - 1, c + 1]));
        return fed;
    }

    // On the board and not closed for good. What is only in the way for now, such as a dying box, is open.
    bool Open(int r, int c) => board.InBounds(new(r, c)) && !Closed(r, c);

    static bool Falls(PieceType type) => type is { CanFall: true, IsLarge: false };

    // Closed for good, or until something happens under it: a large piece that rests may fall later, but nothing gets past it before that.
    bool Closed(int r, int c) => IsShut(r, c) || (board[r, c] is { } p && !Falls(p.Type) && Stays(r, c));

    bool IsShut(int r, int c) => board.IsHeld(new(r, c)) && board[r, c, Layer.Cover]!.State != PieceState.Dying;

    // Nothing in the cell, or under what is in it, is about to move or go.
    bool Stays(int r, int c)
    {
        if (r == board.Size || IsShut(r, c)) return true;
        if (board[r, c] is not { State: not PieceState.Dying } p) return false;
        if (!p.Type.CanFall) return true;
        var at = board.Origin(new(r, c), Layer.Main);
        return p.Type.CellsFrom(at).Any(cell => IsShut(cell.Row, cell.Col))
            || (p.State != PieceState.Falling && Enumerable.Range(at.Col, p.Type.Width).Any(col => Stays(at.Row + p.Type.Height, col)));
    }

    bool IsHeld(Piece p, Cell at) => p.Type.CellsFrom(at).Any(board.IsHeld);

    // The row a piece is drawn in, and the column it is sliding out of: its own if it is not sliding. Swapping pieces count by their cell.
    static (float Row, int Old) Drawn(Piece p, int r, int c) => p.State == PieceState.Swapping ? (r, c) : (r + p.Offset.Y, c + Math.Sign(p.Offset.X));

    // A piece that slid from here to the row below is still partly in this column.
    bool SlidingOut(int r, int c)
    {
        foreach (int to in new[] { c - 1, c + 1 })
            if (board.InBounds(new(r + 1, to)) && board[r + 1, to] is { } p && Drawn(p, r + 1, to).Old == c) return true;
        return false;
    }

    // Going bottom to top, a piece never gets closer than one cell to the one below, so lower pieces land first.
    // A slider holds up its old column too, but passes the corner of the piece it rested on there.
    public void Fall(float dt)
    {
        var below = new (float Row, float Speed)[board.Size]; // per column: the highest drawn piece so far, at first the floor
        Array.Fill(below, (board.Size, 0));
        for (int r = board.Size - 1; r >= 0; r--)
            for (int c = 0; c < board.Size; c++)
            {
                if (board[r, c] is not { } p) continue;
                var at = board.Origin(new(r, c), Layer.Main);
                if (c != at.Col || r != at.Row + p.Type.Height - 1) continue;
                if (p.State == PieceState.Growing && (p.Progress += dt / cfg.GrowTime) >= 1)
                {
                    p.State = PieceState.Idle; // no Landed: it did not fall
                    p.Progress = 0;
                }
                var (rest, speed) = below[c];
                for (int col = c + 1; col < c + p.Type.Width; col++)
                    if (below[col].CompareTo((rest, speed)) < 0) (rest, speed) = below[col];
                float y = p.State == PieceState.Falling ? Move(p, at, rest - p.Type.Height, speed, dt) : Drawn(p, at.Row, c).Row;
                int old = Drawn(p, at.Row, c).Old; // beside c, or c itself
                for (int col = Math.Min(c, old); col < Math.Max(c + p.Type.Width, old + 1); col++)
                    if (y < below[col].Row) below[col] = (y, p.Velocity);
            }
    }

    // Returns the row its top is drawn in now. rest = the lowest it can be, on top of what is below.
    float Move(Piece p, Cell at, float rest, float restSpeed, float dt)
    {
        int r = at.Row;
        p.Velocity = Math.Min(cfg.FallMaxSpeed, p.Velocity + cfg.FallAcceleration * dt);
        float y = r + p.Offset.Y, next = y + p.Velocity * dt, limit = Math.Min(r, rest);
        if (next > limit)
        {
            if (rest <= r) p.Velocity = Math.Min(p.Velocity, restSpeed);
            next = Math.Max(y, limit); // held back, but never moved up
        }
        p.Offset.Y = next - r;
        if (p.Offset.X != 0) p.Offset.X = MathF.CopySign(p.Offset.Y, p.Offset.X); // a slide is a straight diagonal
        if (next < r) return next;
        p.Offset = Vector2.Zero;
        var under = Enumerable.Range(at.Col, p.Type.Width).Select(col => new Cell(r + p.Type.Height, col));
        if (under.All(c => board.InBounds(c) && board[c] is null or { State: PieceState.Falling } && !board.IsHeld(c))) return r; // falls on from here
        p.State = PieceState.Idle;
        p.Velocity = 0;
        events.Add(new Landed(at));
        return r;
    }
}
