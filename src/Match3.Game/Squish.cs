using Match3.Core;
using Microsoft.Xna.Framework;

namespace Match3.Game;

// Soft candies: stretched while falling, squashed and wobbling after landing, a little stretched along a swap.
// View only: it watches each piece's speed, because Core has already zeroed it when the piece lands.
public class Squish(float fallMaxSpeed)
{
    // Speeds are 0..1 of fallMaxSpeed; Age = seconds since the last landing.
    private record struct Motion(float Speed, float Impact, float Age);
    private static readonly Layer[] Layers = Enum.GetValues<Layer>();
    private Dictionary<Piece, Motion> _motions = [], _next = []; // only pieces that fall or wobble

    // Call after every simulation tick.
    public void Step(Simulation sim, float dt)
    {
        _next.Clear();
        foreach (var layer in Layers)
        for (int r = 0; r < sim.Board.Size; r++)
        for (int c = 0; c < sim.Board.Size; c++)
        {
            if (sim.Board[r, c, layer] is not { } p) continue;
            _motions.TryGetValue(p, out var m);
            if (p.State != PieceState.Dying) // a dying piece keeps its shape, so its size does not jump
            {
                float speed = p.State == PieceState.Falling ? p.Velocity / fallMaxSpeed : 0;
                m = speed == 0 && m.Speed > 0 ? new(0, m.Speed, 0) : new(speed, m.Impact, m.Age + dt);
            }
            if (m.Speed > 0 || (m.Impact > 0 && m.Age < Layout.WobbleTime)) _next[p] = m;
        }
        (_motions, _next) = (_next, _motions);
    }

    // A damaged piece wobbles as if it had landed hard.
    public void Jolt(Piece p) => _motions[p] = new(0, 1, 0);

    // Scale to draw the piece with, and how far to move it down (in candy sizes) so that its bottom edge stays in place.
    public (Vector2 Scale, float Drop) Of(Piece p)
    {
        _motions.TryGetValue(p, out var m);
        float fall = p.State == PieceState.Swapping ? 1 : 1 - Math.Abs(p.Offset.X); // a slide turns into a fall: no upright stretch at its start
        float stretch = Layout.FallStretch * m.Speed * fall + Wobble(m.Age, m.Impact);
        var scale = Stretched(stretch);
        if (p.State == PieceState.Swapping)
        {
            var (across, along) = Stretched(SwapStretch(p.Progress));
            scale *= p.Offset.X != 0 ? new Vector2(along, across) : new Vector2(across, along);
        }
        return (scale, -stretch / 2);
    }

    // Taller by `stretch` (negative = flatter), and narrower to keep the area.
    public static Vector2 Stretched(float stretch) => new(1 / (1 + stretch), 1 + stretch);

    // Stretch `age` seconds after landing: one squash, one weaker stretch back, then rest.
    public static float Wobble(float age, float impact)
    {
        const float peak = 0.767f; // highest value of sin(tau t) (1 - t)
        float t = age / Layout.WobbleTime;
        return t < 1 ? -Layout.LandSquash * impact * MathF.Sin(MathF.Tau * t) * (1 - t) / peak : 0;
    }

    // Follows the speed of an eased swap: none at both ends, most in the middle.
    public static float SwapStretch(float progress) => Layout.SwapStretch * 4 * progress * (1 - progress);
}
