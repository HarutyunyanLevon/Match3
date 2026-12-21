using System.Text.Json;

namespace Match3.Core;

// Every gameplay value.
public record GameConfig
{
    public int BoardSize { get; init; } = 8; // cells per side
    public int Colors { get; init; } = 5; // spec 5; Load accepts only 5
    public int MinMoves { get; init; } = 5; // possible moves a new board has at least, 1-8
    public int StepsPerSecond { get; init; } = 240; // simulation steps per game second, whatever the frame rate or debug speed
    public float Duration { get; init; } = 60f; // seconds, the base limit; the menu can change it
    public int Moves { get; init; } = 30; // the base limit; the menu can change it
    public int PointsPerPiece { get; init; } = 10;
    public int MaxMultiplier { get; init; } = 10; // cascade multiplier cap: swapping during cascades would grow it without end
    public float SwapTime { get; init; } = 0.15f; // seconds
    public float DeathTime { get; init; } = 0.2f; // seconds
    public float FallAcceleration { get; init; } = 60f; // cells/s^2: 1-cell fall ~0.18 s
    public float FallMaxSpeed { get; init; } = 15f; // cells/s
    public float GrowTime { get; init; } = 0.2f; // seconds a new piece grows in a gap nothing can fall into
    public int LineRun { get; init; } = 4; // exactly this long -> Line, spec 15
    public int BombRun { get; init; } = 5; // this long or more -> Bomb, spec 23
    public float DestroyerSpeed { get; init; } = 20f; // cells/s
    public float BombDelay { get; init; } = 0.25f; // seconds, spec 27
    public int BombRadius { get; init; } = 1; // cells from centre: 1 = 3x3, spec 27
    public float FlySpeed { get; init; } = 9f; // cells/s of a butterfly
    public int PaintRadius { get; init; } = 1; // cells from centre: 1 = 3x3
    public float ColorTime { get; init; } = 0.4f; // seconds a colour ball needs for all its candies
    public IReadOnlyList<string> Drops { get; init; } = NewBonuses; // what drop_chance and a long cascade leave, each as likely
    public int ChainBonus { get; init; } = 5; // a cascade this long turns a candy into a drop, 0 = never
    public float ReshuffleTextTime { get; init; } = 0.6f; // seconds the pieces stand still before they slide
    public float ReshuffleSlideTime { get; init; } = 0.9f; // seconds

    static readonly string[] NewBonuses = ["color_ball", "butterfly", "paint"];

    public int PointsOf(Killed k) => PointsPerPiece * k.Chain;

    // Missing keys keep their defaults.
    public static GameConfig Load(string path)
    {
        var cfg = JsonSerializer.Deserialize<GameConfig>(File.ReadAllText(path)) ?? new();
        if (cfg.Colors != 5) throw new InvalidDataException($"Colors must be 5, not {cfg.Colors}");
        if (cfg.MinMoves is < 1 or > 8) throw new InvalidDataException($"MinMoves must be 1 to 8, not {cfg.MinMoves}");
        if (cfg.StepsPerSecond < 1) throw new InvalidDataException($"StepsPerSecond must be at least 1, not {cfg.StepsPerSecond}");
        if (!(cfg.Duration > 0 && float.IsFinite(cfg.Duration))) throw new InvalidDataException($"Duration must be above 0, not {cfg.Duration}");
        if (cfg.Moves < 1) throw new InvalidDataException($"Moves must be at least 1, not {cfg.Moves}");
        return cfg;
    }
}
