namespace Match3.Core;

public class GameSession
{
    public Simulation Sim { get; }
    public float TimeLeft { get; private set; }
    public bool IsOver => TimeLeft <= 0;


    public GameSession(GameConfig cfg, Random rng, Dictionary<string, PieceType> types)
    {
        TimeLeft = cfg.Duration;
        var board = new Board(cfg.BoardSize);
        var gem = types["gem"];
        Generator.Fill(board, rng, cfg.Colors, gem);
        Sim = new Simulation(board, rng, cfg, gem);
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
