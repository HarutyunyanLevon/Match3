namespace Match3.Core;

public class GameSession
{
    public Simulation Sim { get; }
    public float TimeLeft { get; private set; }
    public float Elapsed => _cfg.Duration - TimeLeft;
    public bool IsOver => _ended || TimeLeft <= 0 || Sim.IsStuck;
    public int Score { get; private set; }
    readonly GameConfig _cfg;
    bool _ended;
    double _due; // steps not run yet, less than one between frames

    public GameSession(GameConfig cfg, Random rng, Dictionary<string, PieceType> types)
        : this(cfg, NewSim(cfg, rng, types)) { }

    public GameSession(GameConfig cfg, Simulation sim)
    {
        _cfg = cfg;
        TimeLeft = cfg.Duration;
        Sim = sim;
    }

    static Simulation NewSim(GameConfig cfg, Random rng, Dictionary<string, PieceType> types)
    {
        var board = new Board(cfg.BoardSize);
        Generator.Fill(board, rng, cfg, types["gem"]);
        return new Simulation(board, rng, cfg, types);
    }

    public bool TrySwap(Cell a, Cell b) => !IsOver && Sim.TrySwap(a, b);
    public void DestroyAll() { if (!IsOver) Sim.DestroyAll(); }
    public void Reshuffle() { if (!IsOver) Sim.Reshuffle(); }
    public void End() => _ended = true; // TimeLeft stays, so Elapsed is still the time played

    // How many fixed steps of 1 / StepsPerSecond are due after `time` more seconds; the rest carries over.
    public int Steps(float time)
    {
        _due += (double)time * _cfg.StepsPerSecond;
        int steps = (int)_due;
        _due -= steps;
        return steps;
    }

    // Hard stop at 0 or End: once over, the simulation is frozen mid-cascade.
    public void Tick(float dt)
    {
        if (IsOver) { Sim.Events.Clear(); return; } // the last tick's events must not be read again
        if (!Sim.Reshuffling) TimeLeft = Math.Max(0, TimeLeft - dt);
        Sim.Tick(dt);
        foreach (var e in Sim.Events)
            if (e is Killed k) Score += _cfg.PointsOf(k);
    }
}
