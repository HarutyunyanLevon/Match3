namespace Match3.Core;

// Gravity, spawning, growing and falling.
class Falling(Board board, Random rng, GameConfig cfg, PieceType spawn, List<SimEvent> events)
{
    // Per column: pieces drop into gaps below them right away in the grid and are drawn above (Offset.Y < 0)
    // until they fall in. Pieces that cannot fall and held cells block; empty top cells get new pieces from above the board.
    // Gaps under a blocker that stays grow new pieces in place.
    public void Gravity()
    {
        for (int c = 0; c < board.Size; c++)
        {
            int empty = -1; // lowest unfilled empty row above the last blocker
            for (int r = board.Size - 1; r >= 0; r--)
            {
                var p = board[r, c];
                bool held = board.IsHeld(new(r, c));
                if (p == null && empty < 0) empty = r;
                if (p == null && !held) continue;
                bool busy = p?.State is PieceState.Dying or PieceState.Swapping or PieceState.Growing; // will be gone or able to fall
                if (p == null || held || busy || !p.Type.CanFall)
                {
                    bool stays = !busy && !(held && board[r, c, Layer.Cover]!.State == PieceState.Dying);
                    if (empty >= 0 && stays) Grow(c, p == null ? r : r + 1, empty);
                    empty = -1;
                }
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
            float top = empty + 1 < board.Size ? Math.Min(0, empty + 1 + DriftOf(empty + 1, c)) : 0;
            for (int r = empty; r >= 0; r--)
                board[r, c] = new Piece(spawn, Generator.RandomColor(rng, cfg.Colors)) { State = PieceState.Falling, Offset = new(0, --top - r) };
        }
    }

    float DriftOf(int row, int col) => board[row, col]?.Offset.Y ?? 0; // no piece = an iced cell still empty

    // Waits while the piece that left the gap is still drawn in it.
    void Grow(int col, int from, int to)
    {
        if (to + 1 < board.Size && DriftOf(to + 1, col) < 0) return;
        for (int r = from; r <= to; r++)
            board[r, col] = new Piece(spawn, Generator.RandomColor(rng, cfg.Colors)) { State = PieceState.Growing };
    }

    // A column is a stack: going bottom to top, a piece never gets closer than one cell to the one below, so lower pieces land first.
    public void Fall(float dt)
    {
        for (int c = 0; c < board.Size; c++)
        {
            float below = board.Size, belowSpeed = 0; // drawn row and speed of the next piece down, at first the floor
            for (int r = board.Size - 1; r >= 0; r--)
            {
                if (board[r, c] is not { } p) continue;
                if (p.State == PieceState.Growing && (p.Progress += dt / cfg.GrowTime) >= 1)
                {
                    p.State = PieceState.Idle; // no Landed: it did not fall
                    p.Progress = 0;
                }
                float y = p.State == PieceState.Swapping ? r : r + p.Offset.Y;
                if (p.State == PieceState.Falling)
                {
                    p.Velocity = Math.Min(cfg.FallMaxSpeed, p.Velocity + cfg.FallAcceleration * dt);
                    float next = y + p.Velocity * dt, limit = Math.Min(r, below - 1);
                    if (next > limit)
                    {
                        p.Velocity = Math.Min(p.Velocity, belowSpeed);
                        next = Math.Max(y, limit); // held back, but never moved up
                    }
                    y = next;
                    p.Offset.Y = y - r;
                    if (y >= r)
                    {
                        p.State = PieceState.Idle;
                        p.Offset.Y = p.Velocity = 0;
                        events.Add(new Landed(new(r, c)));
                    }
                }
                below = y;
                belowSpeed = p.Velocity;
            }
        }
    }
}
