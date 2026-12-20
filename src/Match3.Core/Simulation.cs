using System.Numerics;

namespace Match3.Core;

// Runs the phases of a tick in order and owns what they share: the events, the chain and how a piece dies.
public class Simulation
{
    public Board Board { get; }
    public List<SimEvent> Events { get; } = []; // what happened during the last Tick
    public IReadOnlyList<Destroyer> Destroyers => _bonuses.Destroyers;
    public int Chain { get; private set; } // match passes since the board was last fully idle, at most MaxMultiplier
    readonly GameConfig _cfg;
    readonly Falling _falling;
    readonly Swaps _swaps;
    readonly Bonuses _bonuses;
    readonly Reshuffler _reshuffler;
    bool _destroyAll, _reshuffle; // requests
    bool _rested; // still since the last search for a possible move

    public Simulation(Board board, Random rng, GameConfig cfg, Dictionary<string, PieceType> types)
    {
        (Board, _cfg) = (board, cfg);
        _falling = new(board, rng, cfg, types["gem"], Events);
        _swaps = new(board, cfg, Events);
        _bonuses = new(board, cfg, types, Events, Hit);
        _reshuffler = new(board, rng, cfg);
    }

    public bool TrySwap(Cell a, Cell b) => _swaps.TryStart(a, b);

    // Replaces the resting piece (or fills the empty cell) on the type's layer; the next Tick finds any match.
    public bool Place(Cell at, PieceType type, PieceColor? color)
    {
        if (!Board.InBounds(at) || Board[at, type.Layer] is { State: not PieceState.Idle }) return false;
        Board[at, type.Layer] = new Piece(type, color);
        _rested = false;
        return true;
    }

    // Runs inside the next Tick, because only events of a Tick are scored and logged.
    public void DestroyAll() => _destroyAll = true;

    // Waits until the board is at rest; ignored while one is running.
    public void Reshuffle() => _reshuffle |= !Reshuffling;
    public bool Reshuffling => _reshuffler.Active;

    public void Tick(float dt)
    {
        Events.Clear();
        if (_destroyAll && !Reshuffling) KillAll();
        Deaths(dt);
        _bonuses.Tick(dt);
        _falling.Gravity();
        _falling.Fall(dt);
        // Swaps resolve after gravity so a finished swap's match is caught by the pass below before anything can fall.
        _swaps.Tick(dt);
        _reshuffler.Tick(dt);
        Matches();
    }

    void KillAll()
    {
        _destroyAll = _rested = false;
        Chain = Math.Max(1, Chain);
        for (int r = 0; r < Board.Size; r++)
            for (int c = 0; c < Board.Size; c++)
                Kill(new(r, c));
    }

    void Deaths(float dt)
    {
        for (int r = 0; r < Board.Size; r++)
            for (int c = 0; c < Board.Size; c++)
                if (Board[r, c] is { State: PieceState.Dying } p && (p.Progress += dt / _cfg.DeathTime) >= 1)
                {
                    Board[r, c] = null;
                    Events.Add(new Destroyed(new(r, c)));
                }
    }

    void Matches()
    {
        var groups = Matcher.Groups(Matcher.FindRuns(Board));
        if (groups.Count > 0)
        {
            Chain = Math.Min(Chain + 1, _cfg.MaxMultiplier);
            _rested = false;
            var matched = new List<(PieceColor?, List<Cell>)>();
            foreach (var group in groups)
            {
                var cells = group.SelectMany(r => r.Cells).Distinct().ToList();
                var (at, type) = _bonuses.For(group, cells, _swaps.Moved);
                foreach (var cell in cells) Kill(cell); // the piece at the bonus cell dies too (and fires if it is a bonus)
                matched.Add((Board[cells[0]]!.Color, cells));
                if (type == null) continue;
                Board[at] = new Piece(type, Board[at]!.Color);
                Events.Add(new Created(at, type));
            }
            Events.Add(new Matched(matched, Chain));
        }
        else if (!AllIdle()) _rested = false;
        else if (!_rested || _reshuffle)
        {
            _rested = true;
            Chain = 0;
            bool dead = Matcher.FindMove(Board) == null;
            if (!dead && !_reshuffle) return;
            _reshuffle = false;
            _reshuffler.Start();
            Events.Add(new ReshuffleStarted(!dead));
        }
    }

    // The cell a grid cell's piece is drawn in: its centre is inside. May be above the board; swapping pieces count by their grid cell.
    Cell DrawnAt(Cell at) => Board[at] is { State: not PieceState.Swapping } p ? at with { Row = (int)MathF.Floor(at.Row + p.Offset.Y + 0.5f) } : at;

    // Destroyers and blasts kill the piece drawn in the cell, which while falling belongs to a lower grid cell.
    void Hit(Cell at)
    {
        if (!Board.InBounds(at)) return;
        for (int r = 0; r < Board.Size; r++)
        {
            var from = new Cell(r, at.Col);
            if (Board[from] is not { State: not PieceState.Dying } || DrawnAt(from) != at) continue;
            Kill(from);
            return;
        }
    }

    // The one way a piece is destroyed: it starts dying where it is drawn, scores, and fires its effect from there (spec 19, 22, 27, 28).
    void Kill(Cell at)
    {
        if (Board[at] is not { } p || p.State == PieceState.Dying) return;
        var drawn = DrawnAt(at);
        _swaps.Cancel(at);
        if (p.State == PieceState.Swapping) p.Offset = Vector2.Zero;
        p.State = PieceState.Dying;
        p.Progress = p.Velocity = 0;
        Events.Add(new Killed(drawn, p.Color, Chain));
        var e = p.Type.Effect;
        if (e == Effect.None) return;
        Events.Add(new Fired(drawn, e, p.Color));
        _bonuses.Fire(drawn, e);
    }

    bool AllIdle()
    {
        if (_bonuses.Active) return false;
        for (int r = 0; r < Board.Size; r++)
            for (int c = 0; c < Board.Size; c++)
                if (Board[r, c] is not { State: PieceState.Idle }) return false;
        return true;
    }
}
