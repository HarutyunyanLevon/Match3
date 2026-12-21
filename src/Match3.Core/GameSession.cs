namespace Match3.Core;

public enum Limit { Time, Moves }

// Finished: a level without goals ended.
public enum Result { None, Finished, Won, Lost }

public class GameSession
{
    public Simulation Sim { get; }
    public Level Level { get; private set; }
    // What ends the game. Can change at any time: moves are always counted, the clock runs only while time is the limit.
    // Changing to moves when none are left ends the game as after a last move: once the board is at rest.
    public Limit Limit { get; set; }
    public float Time { get; } // the limits it started with, chosen in the menu
    public int Moves { get; }
    public float TimeLeft { get; private set; }
    public int MovesLeft { get; private set; }
    public float Elapsed { get; private set; } // seconds played, in both modes
    public Result Result { get; private set; } // lost because no move can be made: Sim.IsStuck
    public bool IsOver => Result != Result.None;
    public bool TakesInput => !IsOver && !Ending;
    public int Score { get; private set; }
    readonly GameConfig _cfg;
    readonly Dictionary<string, int> _killed = []; // by type id
    readonly HashSet<string> _reached = []; // goals, by type id
    double _due; // steps not run yet, less than one between frames

    // Without a time or moves: the base ones of the config.
    public GameSession(GameConfig cfg, Random rng, Dictionary<string, PieceType> types, Level level, float? time = null, int? moves = null)
        : this(cfg, NewSim(cfg, rng, types, level), level, time, moves) { }

    public GameSession(GameConfig cfg, Simulation sim, Level level, float? time = null, int? moves = null)
    {
        (_cfg, Sim, Level) = (cfg, sim, level);
        (TimeLeft, MovesLeft) = (Time, Moves) = (time ?? cfg.Duration, moves ?? cfg.Moves);
        sim.Wanted = type => GoalsLeft.Any(g => g.Type.Id == type.Id && g.Left > 0);
    }

    static Simulation NewSim(GameConfig cfg, Random rng, Dictionary<string, PieceType> types, Level level)
    {
        foreach (string id in cfg.Drops)
            if (types.GetValueOrDefault(id) is not { Layer: Layer.Main, IsLarge: false }) throw new InvalidDataException($"config.json, Drops: '{id}' is no Main piece of one cell");
        var board = new Board(cfg.BoardSize) { Squares = level.Squares };
        foreach (var (cell, type) in level.Layout) board[cell, type.Layer] = new Piece(type);
        Generator.Fill(board, rng, cfg, types["gem"]);
        return new Simulation(board, rng, cfg, types, level.Spawn);
    }

    // How many of each goal are still needed. All = until none is on the board, so this can grow too.
    public IEnumerable<(PieceType Type, int Left)> GoalsLeft =>
        Level.Goals.Select(g => (g.Type, g.Wanted == Level.All ? OnBoard(g.Type) : Math.Max(0, g.Wanted - _killed.GetValueOrDefault(g.Type.Id))));
    int OnBoard(PieceType type) => Sim.Board.Pieces(type.Layer).Count(p => p.Piece.State != PieceState.Dying && p.Piece.Type.Id == type.Id);
    bool GoalsReached => Level.Goals.Count > 0 && GoalsLeft.All(g => g.Left == 0);

    // Decided: the game only waits for the board to come to rest.
    bool Ending => GoalsReached || (Limit == Limit.Moves && MovesLeft == 0);

    // With moves as the limit, every swap in flight may still cost one.
    public bool TrySwap(Cell a, Cell b) => TakesInput && (Limit == Limit.Time || MovesLeft > Sim.SwapsInFlight) && Sim.TrySwap(a, b);
    public void DestroyAll() { if (TakesInput) Sim.DestroyAll(); }
    public void Reshuffle() { if (TakesInput) Sim.Reshuffle(); }

    // The pieces table was edited.
    public void Retype(Dictionary<string, PieceType> types)
    {
        Sim.Retype(types);
        Level = Level with { Goals = [.. Level.Goals.Select(g => (Sim.TypeOf(g.Type), g.Wanted))] };
    }

    public void End()
    {
        if (!IsOver) Result = GoalsReached ? Result.Won : Level.Goals.Count > 0 ? Result.Lost : Result.Finished;
    }

    // How many fixed steps of 1 / StepsPerSecond are due after `time` more seconds; the rest carries over.
    public int Steps(float time)
    {
        _due += (double)time * _cfg.StepsPerSecond;
        int steps = (int)_due;
        _due -= steps;
        return steps;
    }

    // Hard stop when time runs out or at End: once over, the simulation is frozen mid-cascade.
    public void Tick(float dt)
    {
        if (IsOver) { Sim.Events.Clear(); return; } // the last tick's events must not be read again
        if (!Sim.Reshuffling)
        {
            Elapsed += dt;
            if (Limit == Limit.Time && !GoalsReached) TimeLeft = Math.Max(0, TimeLeft - dt);
        }
        (Sim.Ending, Sim.Limit) = (Ending, Limit);
        Sim.Tick(dt);
        foreach (var e in Sim.Events.ToArray())
            if (e is Killed k) Count(k);
            else if (e is Swapped) MovesLeft = Math.Max(0, MovesLeft - 1);
        if (Ending ? Sim.AllIdle() : Sim.IsStuck || (Limit == Limit.Time && TimeLeft <= 0)) End();
    }

    void Count(Killed k)
    {
        Score += _cfg.PointsOf(k);
        _killed[k.Type.Id] = _killed.GetValueOrDefault(k.Type.Id) + 1;
        if (GoalsLeft.Any(g => g.Type.Id == k.Type.Id && g.Left == 0) && _reached.Add(k.Type.Id)) Sim.Events.Add(new GoalReached(k.Type));
    }
}
