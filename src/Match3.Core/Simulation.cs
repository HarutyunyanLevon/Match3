using System.Numerics;

namespace Match3.Core;

// Runs the phases of a tick in order and owns what they share: the events, the chain and how a piece is hit and dies.
public class Simulation
{
    public Board Board { get; }
    public List<SimEvent> Events { get; } = []; // what happened during the last Tick
    public IReadOnlyList<Destroyer> Destroyers => _bonuses.Destroyers;
    public IReadOnlyList<Flyer> Flyers => _bonuses.Flyers;
    public int Chain { get; private set; } // match passes since the board was last fully idle, at most MaxMultiplier
    static readonly Layer[] Layers = Enum.GetValues<Layer>();
    public Dictionary<string, PieceType> Types { get; private set; }
    readonly GameConfig _cfg;
    readonly Random _rng;
    readonly Falling _falling;
    readonly Swaps _swaps;
    readonly Bonuses _bonuses;
    readonly Reshuffler _reshuffler;
    readonly Actors _actors;
    bool _destroyAll, _reshuffle; // requests
    bool _rested; // still since the last search for a possible move

    public Simulation(Board board, Random rng, GameConfig cfg, Dictionary<string, PieceType> types, IReadOnlyList<(PieceType Type, int Weight)> spawn)
    {
        (Board, Types, _cfg, _rng) = (board, types, cfg, rng);
        _falling = new(board, rng, cfg, spawn, Events);
        _swaps = new(board, cfg, Events);
        _bonuses = new(this, cfg, rng, types);
        _reshuffler = new(board, rng, cfg);
        _actors = new(board, rng, cfg, Events);
    }

    public bool TrySwap(Cell a, Cell b) => _swaps.TryStart(a, b);

    // Replaces the resting pieces (or fills the empty cells) on the type's layer, with the top-left cell here; the next Tick finds any match.
    public bool Place(Cell at, PieceType type, PieceColor? color)
    {
        if (!Board.Fits(at, type) || type.CellsFrom(at).Any(c => Busy(c, type.Layer))) return false;
        Board[at, type.Layer] = new Piece(type, color);
        _rested = false;
        return true;
    }

    // Also an empty cell that a piece may still be falling or sliding through, on its way to one further down, or is dying in.
    bool Busy(Cell at, Layer layer) => Board[at, layer] is { State: not PieceState.Idle }
        || (layer == Layer.Main && Board[at] == null && Board.Cells.Any(c => c.Row > at.Row && Math.Abs(c.Col - at.Col) <= 1 && Board[c] is { } p && (p.State == PieceState.Falling || p.Offset.Y < 0)));

    // The table was edited: the pieces, what falls in and new bonuses follow it at once. Layers and sizes stay as they are until the next game.
    public void Retype(Dictionary<string, PieceType> types)
    {
        var old = Types;
        Types = new(old); // the table may have lost a row that is still on the board
        foreach (var t in types.Values)
            Types[t.Id] = old.TryGetValue(t.Id, out var o) ? t with { Layer = o.Layer, Width = o.Width, Height = o.Height } : t;
        foreach (var layer in Layers)
            foreach (var cell in Board.Cells)
                if (Board[cell, layer] is { } p)
                {
                    p.Type = TypeOf(p.Type);
                    if (p.Type.HasColor) p.Color ??= Generator.RandomColor(_rng, _cfg.Colors);
                }
        _falling.Spawn = [.. _falling.Spawn.Select(s => (TypeOf(s.Type), s.Weight))];
        _bonuses.Types = Types;
        _rested = false; // there may be no move now
    }

    public PieceType TypeOf(PieceType old) => Types.GetValueOrDefault(old.Id, old);

    // Runs inside the next Tick, because only events of a Tick are scored and logged.
    public void DestroyAll() => _destroyAll = true;

    // Waits until the board is at rest; ignored while one is running.
    public void Reshuffle() => _reshuffle |= !Reshuffling;
    public bool Reshuffling => _reshuffler.Active;
    public bool IsStuck { get; private set; } // no moves were left and no reshuffle could make one: the game is over

    public bool Ending { get; set; } // the game is over once the board is at rest: no reshuffle starts any more, and no piece acts
    public Func<PieceType, bool> Wanted { get; set; } = _ => false; // what the goals still need: butterflies go there first
    public Limit Limit { get; set; } // what pieces that act count: seconds or moves
    public float UntilTurn(PieceType type) => _actors.Left(type, Limit); // seconds or moves, infinite if it never acts
    public int SwapsInFlight => _swaps.Count;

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
        if (!_reshuffler.Tick(dt) && Matcher.FindMove(Board) == null) // a colour ball may still have one
        {
            IsStuck = _rested = true; // no new search, so no new try, until something changes
            Events.Add(new NoMoves());
        }
        FireSwapped();
        Collect();
        bool atRest = !Matches() && AllIdle();
        if (!Ending && !Reshuffling && _actors.Tick(dt, Types.Values, Limit, atRest)) atRest = false;
        if (atRest) Rest();
        else _rested = false;
    }

    // Pieces that fire by being swapped. One that is in a match now fires with that instead.
    void FireSwapped()
    {
        if (_swaps.Moved.Count == 0) return;
        var runs = Matcher.FindRuns(Board);
        foreach (var swap in _swaps.Moved.Chunk(2))
            foreach (var (at, other) in new[] { (swap[0], swap[1]), (swap[1], swap[0]) })
                if (Matcher.Fires(Board[at]!, Board[other]!) && !runs.Exists(r => r.Cells.Contains(at))) Kill(at, Layer.Main, with: Board[other]);
    }

    // Pieces that stand still in the bottom row leave the board there.
    void Collect()
    {
        for (int c = 0; c < Board.Size; c++)
        {
            var at = new Cell(Board.Size - 1, c);
            if (Board[at] is not { State: PieceState.Idle, Type.Collect: true } || Board.IsHeld(at)) continue;
            Kill(at, Layer.Main, true);
        }
    }

    void KillAll()
    {
        _destroyAll = _rested = false;
        Chain = Math.Max(1, Chain);
        foreach (var layer in Layers)
            foreach (var (at, _) in Board.Pieces(layer)) Kill(at, layer);
    }

    void Deaths(float dt)
    {
        foreach (var layer in Layers)
            foreach (var (at, p) in Board.Pieces(layer))
            {
                if (p.State is not (PieceState.Dying or PieceState.Cracked) || (p.Progress += dt / _cfg.DeathTime) < 1) continue;
                if (p.State == PieceState.Cracked)
                {
                    p.State = PieceState.Idle;
                    p.Progress = 0;
                    continue;
                }
                Board[at, layer] = null;
                Events.Add(new Destroyed(at));
                // Only now, so that what destroyed the piece does not hit its drop too. A collected piece leaves none.
                if (Board.Squares && layer == Layer.Main && !p.Type.Collect && p.Type.DropChance > 0 && _rng.NextSingle() < p.Type.DropChance)
                    Drop(at with { Row = at.Row + p.Type.Height - 1 }, p.Offset); // at the bottom of a large piece
            }
    }

    // Puts a random new bonus into the cell.
    void Drop(Cell at, Vector2 offset)
    {
        if (_cfg.Drops.Count == 0) return;
        var type = Types[_cfg.Drops[_rng.Next(_cfg.Drops.Count)]];
        Board[at] = new Piece(type) { Offset = offset, State = offset == Vector2.Zero ? PieceState.Growing : PieceState.Falling };
        if (type.HasColor) Generator.Recolor(Board, _rng, _cfg.Colors, at);
        Events.Add(new Dropped(DrawnAt(at), type));
    }

    // A long cascade turns a random plain candy into a new bonus.
    void RewardChain()
    {
        var plain = Board.Cells.Where(c => !Board.IsHeld(c)
            && Board[c] is { State: PieceState.Idle, Color: not null, Type: { CanMatch: true, Effect: Effect.None, Act: Act.None, IsLarge: false } }).ToArray();
        if (plain.Length > 0) Drop(plain[_rng.Next(plain.Length)], Vector2.Zero);
    }

    bool Matches()
    {
        // A match that can hit nothing now, such as one under cracked ice only, waits.
        var groups = Matcher.Groups(Matcher.FindRuns(Board)).Select(g => (Runs: g, Cells: g.SelectMany(r => r.Cells).Distinct().ToList()))
            .Where(g => g.Cells.Any(c => Target(c, Cause.Match) != null)).ToList();
        if (groups.Count == 0) return false;
        int before = Chain;
        Chain = Math.Min(Chain + 1, _cfg.MaxMultiplier);
        var matched = new List<(PieceColor?, List<Cell>, int)>();
        var all = groups.SelectMany(g => g.Cells).ToHashSet();
        foreach (var (runs, cells) in groups)
        {
            int kills = Events.Count(e => e is Killed);
            var once = new HashSet<Piece>();
            foreach (var cell in cells) Hit(cell, Cause.Match, once);
            foreach (var cell in cells.SelectMany(c => c.Neighbours()).Distinct().Where(c => !all.Contains(c))) Hit(cell, Cause.Near, once);
            matched.Add((Board[cells[0]]!.Color, cells, Events.Count(e => e is Killed) - kills));
            // The candy at the bonus cell dies too (and fires if it is a bonus).
            if (_bonuses.For(runs, cells.FindAll(c => Board[c]!.State == PieceState.Dying), _swaps.Moved) is not var (at, type)) continue;
            Board[at, type.Layer] = new Piece(type, Board[at]!.Color);
            Events.Add(new Created(at, type));
        }
        Events.Add(new Matched(matched, Chain));
        if (Board.Squares && before < _cfg.ChainBonus && Chain >= _cfg.ChainBonus) RewardChain();
        return true;
    }

    // Ends the chain, and reshuffles if no move is left.
    void Rest()
    {
        if (Ending || (_rested && !_reshuffle)) return;
        _rested = true;
        Chain = 0;
        bool dead = Matcher.FindMove(Board) == null;
        if (!dead && !_reshuffle) return;
        _reshuffle = false;
        _reshuffler.Start();
        Events.Add(new ReshuffleStarted(!dead));
    }

    // The cell a grid cell's piece is drawn in: its centre is inside. May be above the board; swapping pieces count by their grid cell.
    Cell DrawnAt(Cell at)
    {
        if (Board[at] is not { State: not PieceState.Swapping } p) return at;
        int row = (int)MathF.Floor(at.Row + p.Offset.Y + 0.5f);
        return new(row, row == at.Row ? at.Col : at.Col + Math.Sign(p.Offset.X)); // a slide crosses both borders at once
    }

    // The living Main pieces that are drawn on the board: their grid cell and the one they are drawn in, for each cell of a large one.
    internal IEnumerable<(Cell From, Cell At, Piece Piece)> Shown() => Board.Cells
        .Where(c => Board[c] is { State: not PieceState.Dying }).Select(c => (c, DrawnAt(c), Board[c]!)).Where(s => Board.InBounds(s.Item2));

    // Where the middle of a piece is drawn (X = col, Y = row); null once it is dying or gone.
    internal Vector2? PosOf(Piece p) => p.State != PieceState.Dying && CellOf(p) is { } at ? p.Type.Middle(at) + p.Offset : null;
    Cell? CellOf(Piece p) // its top-left one
    {
        foreach (var at in Board.Cells)
            if (Board[at, p.Type.Layer] == p) return at;
        return null;
    }

    // The top-most piece in the cell that the cause can damage, and its grid cell. Cover and Bottom pieces stay in their cell;
    // a Main piece counts where it is drawn, which while falling belongs to a lower grid cell, and while sliding to one beside it.
    internal (Cell From, Piece Piece)? Target(Cell at, Cause cause)
    {
        if (!Board.InBounds(at)) return null;
        if (Board[at, Layer.Cover] is { } cover && cover.Type.HitBy(cause)) // protects what is under it until it is gone
            return cover.State == PieceState.Dying || (cause == Cause.Match && cover.State == PieceState.Cracked) ? null : (at, cover);
        foreach (var from in Board.Cells)
        {
            if (Math.Abs(from.Col - at.Col) > 1 || Board[from] is not { State: not PieceState.Dying } p || DrawnAt(from) != at) continue;
            if (p.Type.HitBy(cause)) return (from, p);
            break;
        }
        return Board[at, Layer.Bottom] is { State: not PieceState.Dying } bottom && bottom.Type.HitBy(cause) ? (at, bottom) : null;
    }

    // The one way to damage: takes 1 hp. once = the pieces this match, blast or flight has already hit.
    internal void Hit(Cell at, Cause cause, HashSet<Piece> once)
    {
        if (Target(at, cause) is var (from, p) && once.Add(p)) Damage(from, p, cause);
    }

    // A bonus hits this very piece, wherever it is now; a cover over all of it takes the hit.
    internal void Strike(Piece p)
    {
        if (CellOf(p) is not { } at) return;
        if (p.Type.Layer != Layer.Main || p.Type.CellsFrom(at).All(c => Board[c, Layer.Cover] is { Type.HitByBonus: true })) Hit(at, Cause.Bonus, []);
        else if (p.State != PieceState.Dying && p.Type.HitByBonus) Damage(at, p, Cause.Bonus);
    }

    // from = any of its grid cells.
    void Damage(Cell from, Piece p, Cause cause)
    {
        from = Board.Origin(from, p.Type.Layer);
        if (--p.Hp <= 0)
        {
            Kill(from, p.Type.Layer);
            return;
        }
        if (cause == Cause.Match) p.State = PieceState.Cracked;
        Events.Add(new Damaged(p.Type.Layer == Layer.Main ? DrawnAt(from) : from, p.Type, p.Hp));
    }

    // The one way a piece is destroyed: it starts dying where it is drawn, scores, and fires its effect from there (spec 19, 22, 27, 28).
    // at = any of its grid cells. with = what it was swapped with, if that destroys it.
    void Kill(Cell at, Layer layer, bool collected = false, Piece? with = null)
    {
        if (Board[at, layer] is not { } p || p.State == PieceState.Dying) return;
        var drawn = at = Board.Origin(at, layer);
        if (layer == Layer.Main)
        {
            drawn = DrawnAt(at);
            _swaps.Cancel(at);
            if (p.State == PieceState.Swapping) p.Offset = Vector2.Zero;
        }
        var pos = p.Type.Middle(at) + p.Offset;
        p.State = PieceState.Dying;
        p.Progress = p.Velocity = 0;
        int chain = Math.Max(1, Chain); // only matches make it longer; a piece collected by a swap dies before the first one
        Events.Add(collected ? new Collected(drawn, p.Type, p.Color, chain) : new Killed(drawn, p.Type, p.Color, chain));
        var e = p.Type.Effect;
        if (e != Effect.None)
        {
            var middle = new Cell(drawn.Row + (p.Type.Height - 1) / 2, drawn.Col + (p.Type.Width - 1) / 2);
            Events.Add(new Fired(middle, e, p.Color));
            _bonuses.Fire(middle, pos, p, with);
        }
        if (layer != Layer.Main) return;
        var once = new HashSet<Piece>();
        foreach (var cell in p.Type.CellsFrom(drawn)) Hit(cell, Cause.Above, once);
    }

    // Every cell has a Main piece, and nothing moves, cracks or dies on any layer.
    public bool AllIdle()
    {
        if (_bonuses.Active) return false;
        for (int r = 0; r < Board.Size; r++)
            for (int c = 0; c < Board.Size; c++)
                if (Board[r, c] == null || Layers.Any(l => Board[r, c, l] is { State: not PieceState.Idle })) return false;
        return true;
    }
}
