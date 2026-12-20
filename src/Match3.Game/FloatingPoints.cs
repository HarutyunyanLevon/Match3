using Match3.Core;
using Microsoft.Xna.Framework;

namespace Match3.Game;

// The points of each match, blast and destroyer flight, as numbers that rise from the killed candies. Together they are the score.
public class FloatingPoints(GameConfig cfg)
{
    public class Label(Vector2 at, int points, Color color)
    {
        public Vector2 At { get; } = at; // in cells: column, row
        public int Points { get; set; } = points;
        public Color Color { get; } = color;
        public float Age { get; set; }
        public float Quiet { get; set; } // since the last points were added
    }

    private readonly List<Label> _labels = []; // oldest first, at most Layout.MaxPoints
    private Label? _flight; // destroyers kill a candy at a time: their points go into one number
    public IReadOnlyList<Label> Labels => _labels;

    public void Step(float dt)
    {
        foreach (var l in _labels) (l.Age, l.Quiet) = (l.Age + dt, l.Quiet + dt);
        _labels.RemoveAll(l => l.Quiet >= Layout.PointsLife);
    }

    // Call once for each simulation step's events.
    public void Read(List<SimEvent> events)
    {
        if (!events.Exists(e => e is Killed)) return;
        var kills = events.OfType<Killed>().ToList();
        var groups = events.OfType<Matched>().SelectMany(m => m.Groups).ToList();
        int matched = kills.Count - groups.Sum(g => g.Kills); // the matches' kills are a step's last ones, group by group
        var hits = kills[..matched];
        foreach (var x in events.OfType<Exploded>())
        {
            bool InBlast(Killed k) => k.Type.CellsFrom(k.Cell).Any(c => Math.Abs(c.Row - x.Cell.Row) <= cfg.BombRadius && Math.Abs(c.Col - x.Cell.Col) <= cfg.BombRadius);
            Add(hits.FindAll(InBlast), Layout.HitPoints);
            hits.RemoveAll(InBlast);
        }
        if (_flight is { Quiet: < Layout.PointsMergeTime } f && _labels.Contains(f))
        {
            if (hits.Count > 0) (f.Points, f.Quiet) = (f.Points + hits.Sum(cfg.PointsOf), 0);
        }
        else _flight = Add(hits, Layout.HitPoints);
        foreach (var (color, _, count) in groups)
        {
            Add(kills.GetRange(matched, count), Color.Lerp(Layout.ColorOf(color), Color.White, Layout.PointsWhiteness));
            matched += count;
        }
    }

    private Label? Add(List<Killed> kills, Color color)
    {
        if (kills.Count == 0) return null;
        // Kills above the board score too, so they are shown at its top.
        var at = new Vector2(kills.Average(k => k.Type.Middle(k.Cell).X), Math.Max(0, kills.Average(k => k.Type.Middle(k.Cell).Y)));
        // Numbers rise, so a number that would start on another one goes below it, or well above it at the bottom of the board.
        foreach (int way in new[] { 0, 1, 2, -2, -3 })
        {
            var free = at + new Vector2(0, way * Layout.PointsGap.Y);
            if (free.Y < 0 || free.Y > cfg.BoardSize - 1 || _labels.Exists(l => Overlap(l.At, free))) continue;
            at = free;
            break;
        }
        if (_labels.Count == Layout.MaxPoints) _labels.RemoveAt(0);
        _labels.Add(new(at, kills.Sum(cfg.PointsOf), color));
        return _labels[^1];
    }

    private static bool Overlap(Vector2 a, Vector2 b) => MathF.Abs(a.X - b.X) < Layout.PointsGap.X && MathF.Abs(a.Y - b.Y) < Layout.PointsGap.Y - 0.01f;
}
