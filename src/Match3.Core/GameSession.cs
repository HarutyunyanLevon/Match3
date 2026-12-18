namespace Match3.Core;

public class GameSession
{
    public const float Duration = 60f;

    public Simulation Sim { get; }
    public float TimeLeft { get; private set; } = Duration;
    public bool IsOver => TimeLeft <= 0;

    public GameSession(int seed) : this(new Random(seed)) { }

    public GameSession(Random rng)
    {
        var board = new Board();
        Generator.Fill(board, rng);
        Sim = new Simulation(board, rng);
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
