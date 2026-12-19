using System.Text.Json;

namespace Match3.Core;

// Every gameplay value.
public record GameConfig
{
    public int BoardSize { get; init; } = 8; // cells per side
    public int Colors { get; init; } = 5; // must not exceed PieceColor values / view shape colours
    public int StepsPerSecond { get; init; } = 240; // simulation steps per game second, whatever the frame rate or debug speed
    public float Duration { get; init; } = 60f; // seconds
    public int PointsPerPiece { get; init; } = 10;
    public float SwapTime { get; init; } = 0.15f; // seconds
    public float DeathTime { get; init; } = 0.2f; // seconds
    public float FallAcceleration { get; init; } = 60f; // cells/s^2: 1-cell fall ~0.18 s
    public float FallMaxSpeed { get; init; } = 15f; // cells/s
    public int LineRun { get; init; } = 4; // exactly this long -> Line, spec 15
    public int BombRun { get; init; } = 5; // this long or more -> Bomb, spec 23
    public float DestroyerSpeed { get; init; } = 20f; // cells/s
    public float BombDelay { get; init; } = 0.25f; // seconds, spec 27
    public int BombRadius { get; init; } = 1; // cells from centre: 1 = 3x3, spec 27

    // Missing keys keep their defaults.
    public static GameConfig Load(string path) => JsonSerializer.Deserialize<GameConfig>(File.ReadAllText(path)) ?? new();
}
