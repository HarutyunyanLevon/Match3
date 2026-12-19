namespace Match3.Core;

public class GameSession
{
    public Simulation Sim { get; }
    public float TimeLeft { get; private set; }
    public bool IsOver => TimeLeft <= 0;
    public int Score { get; private set; }
    readonly GameConfig _cfg;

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
        Generator.Fill(board, rng, cfg.Colors, types["gem"]);
        return new Simulation(board, rng, cfg, types);
    }

    public bool TrySwap(Cell a, Cell b) => !IsOver && Sim.TrySwap(a, b);

    // Hard stop at 0: once over, the simulation is frozen mid-cascade.
    public void Tick(float dt)
    {
        if (IsOver) { Sim.Events.Clear(); return; } // the last tick's events must not be read again
        TimeLeft = Math.Max(0, TimeLeft - dt);
        Sim.Tick(dt);
        foreach (var e in Sim.Events)
            if (e is Killed k) Score += _cfg.PointsPerPiece * k.Chain;
    }
}
