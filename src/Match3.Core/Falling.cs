using System.Numerics;

namespace Match3.Core;

// Gravity, spawning, sliding, growing and falling.
class Falling(Board board, Random rng, GameConfig cfg, IReadOnlyList<(PieceType Type, int Weight)> spawn, List<SimEvent> events)
{
    public IReadOnlyList<(PieceType Type, int Weight)> Spawn { get; set; } = spawn;
    readonly int[] _side = [.. Enumerable.Repeat(1, board.Size)]; // per column: where the last slide into it came from, 1 = right

    // The grid changes right away: pieces drop into gaps below them and are drawn above (Offset.Y < 0) until they fall in.
    // Pieces that cannot fall and held cells block; empty top cells get new pieces from above the board.
    public void Gravity()
    {
        for (int c = 0; c < board.Size; c++)
        {
            int empty = -1; // lowest unfilled empty row above the last blocker
            for (int r = board.Size - 1; r >= 0; r--)
            {
                if (SlidingOut(r, c)) empty = -1; // the pieces above wait until it is out of their way
                var p = board[r, c];
                bool held = board.IsHeld(new(r, c));
                if (p == null && !held)
                    empty = Math.Max(empty, r);
                else if (p == null || held || !Falls(p.Type) || p.Offset.X != 0 || p.State is PieceState.Dying or PieceState.Swapping or PieceState.Growing)
                    empty = -1;
                else if (empty >= 0)
                {
                    board[r, c] = null;
                    board[empty, c] = p;
                    p.Offset.Y -= empty - r;
                    p.State = PieceState.Falling;
                    empty--;
                }
            }
            // New pieces stack up from just above the board, or above the piece below if that is still up there.
            float top = empty + 1 < board.Size ? Math.Min(0, empty + 1 + (board[empty + 1, c]?.Offset.Y ?? 0)) : 0;
            for (int r = empty; r >= 0; r--)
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
            if (!Open(r, from) || board[r, from] == null || board.IsHeld(new(r - 1, from))) continue; // it would fall straight down, or is held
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

    bool Closed(int r, int c) => (board[r, c] is { State: not PieceState.Dying } p && !Falls(p.Type))
        || (board.IsHeld(new(r, c)) && board[r, c, Layer.Cover]!.State != PieceState.Dying);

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
                if (p.State == PieceState.Growing && (p.Progress += dt / cfg.GrowTime) >= 1)
                {
                    p.State = PieceState.Idle; // no Landed: it did not fall
                    p.Progress = 0;
                }
                float y = p.State == PieceState.Falling ? Move(p, r, c, below[c].Row - 1, below[c].Speed, dt) : Drawn(p, r, c).Row;
                foreach (int col in new[] { c, Drawn(p, r, c).Old })
                    if (y < below[col].Row) below[col] = (y, p.Velocity);
            }
    }

    // Returns the row it is drawn in now. rest = the lowest it can be, on top of what is below.
    float Move(Piece p, int r, int c, float rest, float restSpeed, float dt)
    {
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
        if (r + 1 < board.Size && board[r + 1, c] is null or { State: PieceState.Falling } && !board.IsHeld(new(r + 1, c))) return r; // falls on from here
        p.State = PieceState.Idle;
        p.Velocity = 0;
        events.Add(new Landed(new(r, c)));
        return r;
    }
}
