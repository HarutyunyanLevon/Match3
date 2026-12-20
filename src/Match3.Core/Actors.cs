namespace Match3.Core;

// What pieces do by themselves. All pieces of a type share one clock, so the player learns one beat: a turn comes every ActSeconds,
// or with moves as the limit every ActMoves moves. Then it waits until the board is at rest, so that a move's whole cascade counts for it;
// moves made before that share the turn. 0 = never.
class Actors(Board board, Random rng, GameConfig cfg, List<SimEvent> events)
{
    class Clock
    {
        public float Time;
        public int Moves;
        public bool Hit; // a piece of the type was hit or destroyed since the last turn
    }

    readonly Dictionary<string, Clock> _clocks = []; // by type id

    // Seconds or moves until the type's next turn.
    public float Left(PieceType type, Limit limit)
    {
        var clock = _clocks.GetValueOrDefault(type.Id) ?? new();
        var (wait, done) = limit == Limit.Time ? (type.ActSeconds, clock.Time) : (type.ActMoves, clock.Moves);
        return type.Act == Act.None || wait == 0 ? float.PositiveInfinity : Math.Max(0, wait - done);
    }

    // Call after the matches of a tick, so that no turn breaks one that was just made. True if a piece changed.
    public bool Tick(float dt, IEnumerable<PieceType> types, Limit limit, bool atRest)
    {
        bool acted = false;
        foreach (var type in types)
        {
            if (type.Act == Act.None) continue;
            if (!_clocks.TryGetValue(type.Id, out var clock)) clock = _clocks[type.Id] = new();
            foreach (var e in events)
                if (e is Swapped && limit == Limit.Moves) clock.Moves++;
                else if (e is Killed k && k.Type.Id == type.Id || e is Damaged d && d.Type.Id == type.Id) clock.Hit = true;
            if (limit == Limit.Time) clock.Time += dt;
            if (Left(type, limit) > 0 || (limit == Limit.Moves && !atRest)) continue;
            _clocks[type.Id] = new();
            acted |= type.Act == Act.Recolor ? Recolor(type) : !clock.Hit && Spread(type);
        }
        return acted;
    }

    // Only pieces that stand still and are not held take part.
    bool Free(Cell at) => board.InBounds(at) && board[at] is { State: PieceState.Idle } && !board.IsHeld(at);
    Cell[] Ready(PieceType type) => [.. board.Pieces(Layer.Main).Where(p => p.Piece.Type.Id == type.Id && p.Piece.Type.CellsFrom(p.At).All(Free)).Select(p => p.At)];

    bool Recolor(PieceType type)
    {
        var cells = Ready(type).Where(c => board[c]!.Color != null).ToList();
        foreach (var cell in cells)
        {
            var color = (PieceColor)(((int)board[cell]!.Color! + 1 + rng.Next(cfg.Colors - 1)) % cfg.Colors); // any but its own
            board[cell]!.Color = color;
            events.Add(new Recolored(cell, color));
        }
        return cells.Count > 0;
    }

    // One piece takes over one plain candy beside it. A large one would not fit there.
    bool Spread(PieceType type)
    {
        if (type.IsLarge) return false;
        Cell[] Targets(Cell from) => [.. from.Neighbours().Where(c => Free(c)
            && board[c] is { Color: not null, Type: { CanMatch: true, Effect: Effect.None, IsLarge: false } } p && p.Type.Id != type.Id)];
        var sources = Ready(type).Where(c => Targets(c).Length > 0).ToArray();
        if (sources.Length == 0) return false;
        var from = sources[rng.Next(sources.Length)];
        var targets = Targets(from);
        var to = targets[rng.Next(targets.Length)];
        events.Add(new Spread(from, to, board[to]!));
        board[to] = new Piece(board[from]!.Type, board[from]!.Color) { State = PieceState.Growing };
        return true;
    }
}
