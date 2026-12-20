using Match3.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Effect = Match3.Core.Effect;

namespace Match3.Game;

// Where the board is on screen and how it looks: cells, selection, pieces and effects.
public class BoardView(Match3Game game, Simulation sim)
{
    private static readonly RasterizerState Scissor = new() { ScissorTestEnable = true };
    private const int CellSize = Layout.CellSize;
    private const float PieceSize = CellSize - 2 * Layout.PiecePadding;

    // A light that fades out, growing from the first to the second size.
    private record struct Flash(Texture2D Texture, Vector2 At, Color Color, float From, float To, float Life, float Age = 0);
    private record struct Beam(Vector2 From, Vector2 Dir, Color Color, float Length = 0); // pixels
    private record struct Bolt(Vector2 From, Vector2 To, Color Color, float Age = 0); // a colour ball's beam
    private record struct Drop(PieceType Type, PieceColor? Color, Vector2 At, float Age = 0); // a collected piece
    private record struct Ooze(Vector2 From, Piece Eaten, float Age = 0); // From = cells to where a new slime comes from
    private record struct Swell(Cell At, Vector2 Shift, PieceColor? Color, float Age = 0); // a fired bomb; Shift = cells from At to where it was hit

    private readonly List<Flash> _under = [], _over = []; // the pieces
    private readonly List<Beam> _beams = [];
    private readonly List<Bolt> _bolts = [];
    private readonly List<Swell> _swells = [];
    private readonly List<Drop> _drops = [];
    private readonly Dictionary<Piece, Ooze> _oozes = []; // by the new slime
    private readonly Particles _particles = new();
    private readonly FloatingPoints _points = new(GameScreen.Cfg);
    private readonly Random _rng = new(Layout.EffectSeed);
    private readonly Squish _squish = new(GameScreen.Cfg.FallMaxSpeed);
    private float _time, _shakeAge = Layout.ShakeTime;
    private int N => sim.Board.Size;
    private Rectangle BoardRect => Layout.BoardRect(N);
    private int Left => BoardRect.X;
    private int Top => BoardRect.Y;

    public Cell? CellAt(Point p) => BoardRect.Contains(p) ? new Cell((p.Y - Top) / CellSize, (p.X - Left) / CellSize) : null;
    private Vector2 Center(float row, float col) => new(Left + (col + 0.5f) * CellSize, Top + (row + 0.5f) * CellSize);

    private Vector2 Center(Cell at, PieceType type) => Center(type.Middle(at).Y, type.Middle(at).X);

    // Call after each simulation step: everything runs in game time, effects start from that step's events.
    public void Step(float dt)
    {
        _time += dt;
        _squish.Step(sim, dt);
        for (int i = 0; i < _swells.Count; i++) _swells[i] = _swells[i] with { Age = _swells[i].Age + dt };
        foreach (var (p, o) in _oozes)
            if (o.Age + dt >= Layout.OozeTime) _oozes.Remove(p);
            else _oozes[p] = o with { Age = o.Age + dt };
        StepEffects(dt);
        _points.Read(sim.Events);
        foreach (var e in sim.Events)
            switch (e)
            {
                case Killed { Type.Collect: true } k:
                    var at = Center(k.Cell, k.Type);
                    _drops.Add(new(k.Type, k.Color, at));
                    Flare(at, Layout.WonText);
                    break;
                case Spread s: _oozes[sim.Board[s.To]!] = new(new(s.From.Col - s.To.Col, s.From.Row - s.To.Row), s.Eaten); break;
                case Recolored r: Pop(Center(r.Cell.Row, r.Cell.Col), Layout.ChipCount, [Layout.ColorOf(r.Color), .. Layout.Rainbow]); break;
                case Killed { Cell.Row: >= 0 } k: // not above the board
                    foreach (var c in k.Type.CellsFrom(k.Cell)) Pop(Center(c.Row, c.Col), Layout.BurstCount, ShardsOf(k.Type, k.Color));
                    if (k.Type.IsLarge) Burst(Center(k.Cell, k.Type), CellSize * Math.Max(k.Type.Width, k.Type.Height));
                    break;
                case Damaged d:
                    Pop(Center(d.Cell, d.Type), Layout.ChipCount, ShardsOf(d.Type, null));
                    // It may be falling, with its cell further down: the nearest of its type.
                    if (sim.Board.Pieces(d.Type.Layer).Where(p => p.At.Col == d.Cell.Col && p.Piece.Type.Id == d.Type.Id)
                        .MinBy(p => Math.Abs(p.At.Row + p.Piece.Offset.Y - d.Cell.Row)).Piece is { } hit) _squish.Jolt(hit);
                    break;
                case Fired { Effect: Effect.Bomb } f: _swells.Add(new(f.Cell, ShiftOf(f.Cell), f.Color)); break;
                case Fired { Effect: Effect.LineH or Effect.LineV } f: Shoot(Center(f.Cell.Row, f.Cell.Col), f.Effect == Effect.LineH ? Vector2.UnitX : Vector2.UnitY, Layout.ColorOf(f.Color)); break;
                case Exploded x: Explode(x.Cell); break;
                case Painted p: Splash(p); break;
                case Zapped z:
                    _bolts.Add(new(Center(z.From.Row, z.From.Col), Center(z.At.Y, z.At.X), Layout.ColorOf(z.Color)));
                    break;
                case Dropped d: Reveal(Center(d.Cell.Row, d.Cell.Col)); break;
            }
        foreach (var f in sim.Flyers)
            if (_rng.NextSingle() < Layout.FlyDustRate * dt)
                _particles.Burst(Center(f.Pos.Y, f.Pos.X), 1, Layout.FlyDustSpeed, Sprites.Additive(Layout.ColorOf(f.Color), 1), Color.White, Layout.Core);
    }

    // What does not depend on the board; also finishes after Game Over, when the simulation stands still.
    public void StepEffects(float dt)
    {
        _shakeAge += dt;
        _particles.Step(dt);
        _points.Step(dt);
        Fade(_under, dt);
        Fade(_over, dt);
        for (int i = _drops.Count - 1; i >= 0; i--)
            if (DropAt(_drops[i] = _drops[i] with { Age = _drops[i].Age + dt }).Y > Layout.WindowHeight + CellSize) _drops.RemoveAt(i);
        for (int i = _bolts.Count - 1; i >= 0; i--)
            if ((_bolts[i] = _bolts[i] with { Age = _bolts[i].Age + dt }).Age >= Layout.ZapTime) _bolts.RemoveAt(i);
        // Spec 19-21: beams fly at the destroyers' speed, and on past the edge until their trail has left the board too.
        for (int i = _beams.Count - 1; i >= 0; i--)
        {
            var b = _beams[i];
            bool inside = BoardRect.Contains(b.From + b.Dir * b.Length);
            b.Length += GameScreen.Cfg.DestroyerSpeed * CellSize * dt;
            var head = b.From + b.Dir * b.Length;
            if (BoardRect.Contains(head))
            {
                if (_rng.NextSingle() < Layout.SparkRate * dt)
                    _particles.Burst(head, 1, Layout.SparkSpeed, Sprites.Additive(b.Color, 1), Sprites.Additive(Color.Lerp(b.Color, Color.White, 0.6f), 1));
            }
            else if (inside) Flare(head, b.Color);
            _beams[i] = b;
            if (b.Length > N * CellSize + Layout.TrailLength) _beams.RemoveAt(i);
        }
    }

    private static Vector2 DropAt(Drop d) => d.At + new Vector2(0, (Layout.DropFall / 2 * d.Age - Layout.DropHop) * d.Age);

    private static void Fade(List<Flash> flashes, float dt)
    {
        for (int i = flashes.Count - 1; i >= 0; i--)
            if ((flashes[i] = flashes[i] with { Age = flashes[i].Age + dt }).Age >= flashes[i].Life) flashes.RemoveAt(i);
    }

    private static Color[] ShardsOf(PieceType type, PieceColor? color)
    {
        if (Layout.ShardColors.TryGetValue(type.Id, out var shards)) return shards;
        var c = Layout.ColorOf(color);
        return [c, c, Color.Lerp(c, Color.White, 0.45f), Color.White];
    }

    // The flash has the first colour.
    private void Pop(Vector2 at, int grains, Color[] colors)
    {
        _under.Add(new(game.Sprites.Glow, at, Sprites.Additive(colors[0], Layout.MatchFlashAlpha), Layout.MatchFlashSize / 2, Layout.MatchFlashSize, Layout.MatchFlashTime));
        _particles.Burst(at, grains, Layout.BurstSpeed, colors);
    }

    private void Shoot(Vector2 at, Vector2 dir, Color color)
    {
        _beams.Add(new(at, dir, color));
        _beams.Add(new(at, -dir, color));
        Flare(at, color);
    }

    private void Flare(Vector2 at, Color color)
    {
        _over.Add(new(game.Sprites.Glow, at, Sprites.Additive(color, 1), Layout.BeamFlashSize / 2, Layout.BeamFlashSize, Layout.BeamFlashTime));
        _over.Add(new(game.Sprites.Glow, at, Sprites.Additive(Color.White, 1), Layout.BeamFlashSize / 2, Layout.BeamFlashSize / 4, Layout.BeamFlashTime));
    }

    // Spec 27: the ring grows from one cell to the edge of the blast.
    private void Explode(Cell cell)
    {
        _swells.Remove(_swells.Find(s => s.At == cell));
        _shakeAge = 0;
        var at = Center(cell.Row, cell.Col);
        const float ring = 1 / Layout.RingRadius;
        _over.Add(new(game.Sprites.Glow, at, Sprites.Additive(Layout.BlastGlow, 1), Layout.BlastFlashSize / 2, Layout.BlastFlashSize, Layout.BlastFlashTime));
        _over.Add(new(game.Sprites.Glow, at, Sprites.Additive(Layout.Core, 1), Layout.BlastCoreSize, Layout.BlastCoreSize / 2, Layout.BlastCoreTime));
        _over.Add(new(game.Sprites.Ring, at, Color.White, CellSize * ring, CellSize * (2 * GameScreen.Cfg.BombRadius + 1) * ring, Layout.BlastTime));
        _particles.Burst(at, Layout.BlastCount, Layout.BlastSpeed, Layout.BlastColors);
    }

    private void Splash(Painted p)
    {
        var (at, color) = (Center(p.Cell.Row, p.Cell.Col), Layout.ColorOf(p.Color));
        _under.Add(new(game.Sprites.Glow, at, color, Layout.SplashSize / 3, Layout.SplashSize, Layout.SplashTime));
        _over.Add(new(game.Sprites.Glow, at, Sprites.Additive(color, 1), Layout.SplashSize / 3, Layout.SplashSize, Layout.SplashTime));
        _particles.Burst(at, Layout.BlastCount, Layout.BlastSpeed, color, color, Color.Lerp(color, Color.White, 0.4f));
        foreach (var cell in p.Cells) _particles.Burst(Center(cell.Row, cell.Col), Layout.ChipCount, Layout.BurstSpeed / 2, color);
    }

    // A new bonus appears.
    private void Reveal(Vector2 at) => Burst(at, CellSize);

    // A golden flash, a ring that grows to twice the size, and sugar of all colours.
    private void Burst(Vector2 at, float size)
    {
        const float ring = 1 / Layout.RingRadius;
        Flare(at, Layout.WonText);
        _over.Add(new(game.Sprites.Ring, at, Color.White, size * ring / 2, size * 2 * ring, Layout.BlastTime));
        _particles.Burst(at, Layout.BlastCount, Layout.BurstSpeed, Layout.Rainbow);
    }

    // A falling or sliding bomb is hit between cells: how far from the centre of the cell it is drawn.
    private Vector2 ShiftOf(Cell at) => sim.Board.Cells
        .Where(c => sim.Board[c] is { State: PieceState.Dying, Type.Effect: Effect.Bomb })
        .Select(c => new Vector2(c.Col - at.Col, c.Row - at.Row) + sim.Board[c]!.Offset)
        .FirstOrDefault(shift => MathF.Abs(shift.X) <= 0.5f && MathF.Abs(shift.Y) <= 0.5f);

    // Offset `age` seconds after the last blast: never longer than ShakeSize.
    public static Vector2 Shake(float age)
    {
        if (age >= Layout.ShakeTime) return Vector2.Zero;
        var (sin, cos) = MathF.SinCos(age * Layout.ShakeTurn);
        return new Vector2(cos, sin) * (Layout.ShakeSize * (1 - age / Layout.ShakeTime) * MathF.Sin(age * Layout.ShakeSpeed));
    }

    // time = seconds the screen is open, for the pulse of the selected piece.
    public void Draw(SpriteBatch sb, Cell? selected, float time)
    {
        sb.End();
        // The board shakes as a whole over the still backdrop.
        var shake = Shake(_shakeAge);
        var shaken = Matrix.CreateTranslation(shake.X, shake.Y, 0);
        sb.Begin(transformMatrix: shaken);
        game.Backdrop.DrawBoard(sb);
        if (selected is { } s)
            game.Sprites.DrawSelection(sb, new Rectangle(Left + s.Col * CellSize, Top + s.Row * CellSize, CellSize, CellSize));
        sb.End();

        // Clip to the inside of the panel: pieces spawning above the board stay off the HUD, halos at its edge stay whole.
        var clip = BoardRect;
        clip.Inflate(Layout.PanelMargin - Layout.PanelRimWidth, Layout.PanelMargin - Layout.PanelRimWidth);
        clip.Offset(shake);
        game.GraphicsDevice.ScissorRectangle = clip;
        sb.Begin(rasterizerState: Scissor, transformMatrix: shaken);
        DrawFlashes(sb, _under);
        foreach (var layer in Enum.GetValues<Layer>()) // Bottom -> Main -> Cover
        foreach (var (at, p) in sim.Board.Pieces(layer)) DrawPiece(sb, p, at, selected == at && layer == Layer.Main ? time : null);
        foreach (var swell in _swells) DrawSwell(sb, swell);
        foreach (var b in _beams)
            game.Sprites.DrawBeam(sb, b.From + b.Dir * Math.Max(0, b.Length - Layout.TrailLength), b.From + b.Dir * b.Length, b.Color);
        foreach (var b in _bolts) // the head gets there in the first half of the time, the tail in the second
            game.Sprites.DrawBeam(sb, Vector2.Lerp(b.From, b.To, Math.Max(0, 2 * b.Age / Layout.ZapTime - 1)), Vector2.Lerp(b.From, b.To, Math.Min(1, 2 * b.Age / Layout.ZapTime)), b.Color);
        foreach (var f in sim.Flyers) DrawFlyer(sb, f);
        sb.End();

        // Bursts, flashes and points may fly over the rim.
        sb.Begin(transformMatrix: shaken);
        DrawFlashes(sb, _over);
        _particles.Draw(sb, game.Sprites.Grain);
        foreach (var d in _drops) game.Shapes.DrawPiece(sb, d.Type, d.Color, DropAt(d), PieceSize * Math.Min(Layout.DropScale, 1 + d.Age));
        foreach (var l in _points.Labels) DrawPoints(l);
        sb.End();
        sb.Begin();
    }

    // pulse = time for the pulse of the selected piece.
    private void DrawPiece(SpriteBatch sb, Piece p, Cell at, float? pulse)
    {
        var (r, c) = (at.Row, at.Col);
        var offset = p.Offset;
        float size = PieceSize, alpha = 1, t = p.Progress;
        // Core moves swaps and reshuffles linearly; redraw them with ease-in-out (smoothstep) on the same remaining path.
        if (p.State is PieceState.Swapping or PieceState.Shuffling && t < 1) offset *= (1 - t * t * (3 - 2 * t)) / (1 - t);
        bool oozes = _oozes.TryGetValue(p, out var ooze) && p.State != PieceState.Dying;
        if (p.State == PieceState.Growing && !oozes) size *= GameScreen.PopIn(t);
        if (p.State == PieceState.Dying)
        {
            if (p.Type.Effect is Effect.Bomb or Effect.Fly || p.Type.Collect) return; // drawn as a swell, a flyer or a drop
            const float pop = Layout.DeathPopPart;
            if (t < pop) size *= MathHelper.Lerp(1, Layout.DeathPopScale, t / pop);
            else (size, alpha) = (size * Layout.DeathPopScale * (1 - (t - pop) / (1 - pop)), 1 - (t - pop) / (1 - pop));
        }
        if (pulse is { } time) size *= 1 + Layout.PulseAmount * MathF.Sin(time * Layout.PulseSpeed);
        var center = Center(at, p.Type) + offset * CellSize;
        var (scale, drop) = _squish.Of(p);
        var span = (new Vector2(p.Type.Width, p.Type.Height) * CellSize - new Vector2(2 * Layout.PiecePadding)) / PieceSize; // 1 for a single cell
        scale *= span;
        center.Y += drop * size * span.Y;
        if (oozes)
        {
            float k = ooze.Age / Layout.OozeTime, rest = (1 - k) * (1 - k);
            game.Shapes.DrawPiece(sb, ooze.Eaten.Type, ooze.Eaten.Color, center, PieceSize * (1 - k), 1 - k);
            center += ooze.From * CellSize * rest;
            var (across, along) = Squish.Stretched(Layout.OozeStretch * MathF.Sin(MathF.PI * k));
            scale *= ooze.From.X != 0 ? new Vector2(along, across) : new Vector2(across, along);
        }
        if (p.Type.Act == Act.Spread) scale *= Squish.Stretched(Layout.SlimeWobble * MathF.Sin(_time * Layout.SlimeSpeed + r * 2 + c));
        if (p.Type.Layer == Layer.Bottom) scale *= Squish.Stretched(Layout.JellyWobble * MathF.Sin(_time * Layout.JellySpeed + r + c));
        game.Shapes.DrawPiece(sb, p.Type, p.Color, center, size, alpha, scale, hp: (float)p.Hp / p.Type.Hp);
        game.Shapes.DrawCracks(sb, p.Type, Shapes.CrackStage(p.Hp, p.Type.Hp), center, size, alpha, scale);
        if (p.Type.Effect == Effect.Bomb)
            game.Shapes.DrawHeat(sb, p.Type, p.Color, center, size, Layout.HeatAmount * (0.5f + 0.5f * MathF.Sin(_time * Layout.HeatSpeed)), scale);
        else if (p.Type.Act == Act.Recolor && p.State == PieceState.Idle && !sim.Board.IsHeld(new(r, c)))
            game.Shapes.DrawHeat(sb, p.Type, p.Color, center, size, Warning(p.Type) * (0.5f + 0.5f * MathF.Sin(_time * Layout.WarnSpeed)), scale);
        else if (p.Type.Effect is Effect.LineH or Effect.LineV && p.State != PieceState.Dying && _time / Layout.GlintTime % 1 / Layout.GlintSweep is < 1 and var glint)
            game.Shapes.DrawGlint(sb, p.Type, p.Color, center, size, glint, scale);
    }

    // 0..1: how near its next turn is.
    private float Warning(PieceType type)
    {
        float left = sim.UntilTurn(type);
        return sim.Limit == Limit.Time ? Math.Max(0, 1 - left / Layout.WarnTime) : left <= 1 ? Layout.WarnByMoves : 0;
    }

    // Spec 27: for the delay before its blast a fired bomb swells and its fire flares.
    private void DrawSwell(SpriteBatch sb, Swell s)
    {
        float t = Math.Min(1, s.Age / GameScreen.Cfg.BombDelay), size = PieceSize * MathHelper.Lerp(1, Layout.SwellScale, t);
        var center = Center(s.At.Row + s.Shift.Y * (1 - t), s.At.Col + s.Shift.X * (1 - t));
        var bomb = GameScreen.Types["bomb"];
        Sprites.DrawCentered(sb, game.Sprites.Glow, center, Layout.SwellGlowSize, Sprites.Additive(Layout.BlastGlow, t));
        game.Shapes.DrawPiece(sb, bomb, s.Color, center, size);
        game.Shapes.DrawHeat(sb, bomb, s.Color, center, size, 1, Vector2.One);
        Sprites.DrawCentered(sb, game.Sprites.Glow, center, size, Sprites.Additive(Layout.Core, t * t * 0.6f));
    }

    private void DrawFlyer(SpriteBatch sb, Flyer f)
    {
        float flap = MathHelper.Lerp(Layout.FlapNarrow, 1, 0.5f + 0.5f * MathF.Cos(_time * Layout.FlapSpeed)), sway = MathF.Sin(_time * Layout.FlySwaySpeed);
        var center = Center(f.Pos.Y, f.Pos.X) + new Vector2(0, sway * Layout.FlySway);
        Sprites.DrawCentered(sb, game.Sprites.Glow, center, Layout.FlyGlowSize, Sprites.Additive(Layout.ColorOf(f.Color), 1));
        game.Shapes.DrawPiece(sb, GameScreen.Types["butterfly"], f.Color, center, PieceSize * Layout.FlySize, 1, new Vector2(flap, 1), Math.Clamp(f.Way.X, -1, 1) * Layout.FlyLean);
    }

    private void DrawPoints(FloatingPoints.Label l)
    {
        float t = l.Quiet / Layout.PointsLife;
        var at = Center(l.At.Y, l.At.X) - new Vector2(0, Layout.PointsRise * t * (2 - t));
        game.DrawTextCentered($"{l.Points}", Layout.PointsFont, at, l.Color, Hud.Bounce(l.Age, -Layout.PointsBounce), 1 - t * t * t, Layout.PointsOutline);
    }

    private static void DrawFlashes(SpriteBatch sb, List<Flash> flashes)
    {
        foreach (var f in flashes)
        {
            float t = f.Age / f.Life;
            Sprites.DrawCentered(sb, f.Texture, f.At, MathHelper.Lerp(f.From, f.To, MathF.Sqrt(t)), f.Color * (1 - t * t));
        }
    }

    public void DrawReshuffleText(SpriteBatch sb)
    {
        if (!sim.Reshuffling) return;
        var center = BoardRect.Center;
        sb.Draw(game.Pixel, new Rectangle(Left, center.Y - Layout.ReshuffleBandHeight / 2, BoardRect.Width, Layout.ReshuffleBandHeight), Layout.ReshuffleBand);
        game.DrawTextCentered("No moves, reshuffling", Layout.ReshuffleFont, center.ToVector2(), Layout.Text);
    }
}
