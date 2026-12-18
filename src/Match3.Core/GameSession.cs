namespace Match3.Core;

public class GameSession
{
    public Simulation Sim { get; }
    public float TimeLeft { get; private set; }
    public bool IsOver => TimeLeft <= 0;

    public GameSession(int seed) : this(new GameConfig(), new Random(seed)) { }

    public GameSession(GameConfig cfg, Random rng)
    {
        TimeLeft = cfg.Duration;
        var board = new Board();
        Generator.Fill(board, rng, cfg.Colors);
        Sim = new Simulation(board, rng, cfg);
    }

    public bool TrySwap(Cell a, Cell b) => !IsOver && Sim.TrySwap(a, b);

    // Hard stop at 0: once over, the simulation is frozen mid-cascade.
    public void Tick(float dt)
    {
        if (IsOver) return;
        TimeLeft = Math.Max(0, TimeLeft - dt);
        Sim.Tick(dt);
    }
}
