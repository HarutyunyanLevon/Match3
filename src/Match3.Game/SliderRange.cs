namespace Match3.Game;

// Whole values from Min to Max in steps; Part is where a value sits, 0..1.
public readonly record struct SliderRange(int Min, int Max, int Step)
{
    public int At(float part) => Math.Clamp(Min + (int)MathF.Round(Math.Clamp(part, 0, 1) * (Max - Min) / Step) * Step, Min, Max);
    public float Part(float value) => Math.Clamp((value - Min) / (Max - Min), 0, 1);
}
