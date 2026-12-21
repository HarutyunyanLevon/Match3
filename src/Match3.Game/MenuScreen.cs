using FontStashSharp;
using Match3.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static System.MathF;

namespace Match3.Game;

// Spec 1: the Play button, with the title and drifting candies around it. The level tiles show what is new in each level.
// The slider sets the time or the moves, whichever the switch is on.
public class MenuScreen : IScreen
{
    private const string Title = "Match3";
    private static readonly string[] Bonuses = ["line_h", "bomb", "line_v"];
    private static PieceType[] Plain => [.. new[] { "bomb", "gem", "line_h" }.Select(id => GameScreen.Types[id])]; // for a level that shows nothing new
    private static int Count => GameScreen.Levels.Length;
    private readonly Match3Game _game;
    private readonly CandyButton[] _tiles;
    private readonly CandyButton _play, _time, _moves, _slider;
    private Level _level;
    private float _age, _knob, _shown; // seconds; 0 = on Time, 1 = on Moves; where the slider's knob is drawn, 0..1
    private bool _dragging;

    public MenuScreen(Match3Game game, Level selected)
    {
        (_game, _level) = (game, GameScreen.LevelFiles.Latest(selected)); // the table may have been edited since
        _tiles = [.. GameScreen.Levels.Select((level, i) => new CandyButton(game, Layout.MenuTile(i, Count), level.Name))];
        _play = new(game, Layout.PlayButton(Count), "Play");
        var r = Layout.MenuSwitch(Count);
        var half = new Point(r.Width / 2, r.Height);
        _time = new(game, new(r.Location, half), "Time");
        _moves = new(game, new(new(r.Center.X, r.Y), half), "Moves");
        _knob = game.Limit == Limit.Moves ? 1 : 0;
        _slider = new(game, Layout.MenuSlider(Count), "");
        _shown = Range.Part(Value);
    }

    private SliderRange Range => _game.Limit == Limit.Time ? Layout.TimeRange : Layout.MovesRange;
    private float Value => _game.Limit == Limit.Time ? _game.Time : _game.Moves;

    public void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _age += dt;
        for (int i = 0; i < Count; i++)
            if (_tiles[i].Update(dt)) _level = GameScreen.Levels[i];
        if (_time.Update(dt)) _game.Limit = Limit.Time;
        if (_moves.Update(dt)) _game.Limit = Limit.Moves;
        _knob = Math.Clamp(_knob + (_game.Limit == Limit.Moves ? dt : -dt) / Layout.SwitchTime, 0, 1);
        _dragging = (_slider.Update(dt) || _dragging) && _game.Held; // a click on the groove jumps there, then it drags
        if (_dragging)
        {
            int value = Range.At(Layout.SliderPart(Layout.MenuSlider(Count), _game.Mouse.X));
            if (_game.Limit == Limit.Time) _game.Time = value;
            else _game.Moves = value;
        }
        _shown += (Range.Part(Value) - _shown) * Math.Min(1, dt * Layout.SliderSpeed);
        if (_play.Update(dt)) _game.GoTo(() => _game.NewGame(_level, Random.Shared.Next()));
    }

    public void Draw(SpriteBatch sb)
    {
        for (int i = 0; i < Layout.MenuCandies; i++) DrawCandy(sb, i);
        DrawTitle(sb);
        for (int i = 0; i < Count; i++) DrawTile(sb, i);
        DrawFitted(GoalText(_level, _game.Limit, Value), Layout.MenuGoalFont, Layout.MenuGoalPos(Count), Layout.WindowWidth - 2 * Layout.MenuTextMargin, 1, Layout.MenuGoalOutline);
        _game.Sprites.DrawSwitch(sb, Layout.MenuSwitch(Count), _knob);
        foreach (var (half, on) in new[] { (_time, 1 - _knob), (_moves, _knob) })
            _game.DrawTextCentered(half.Text, Layout.SwitchFont, half.Center, Color.Lerp(Layout.SwitchOff, Layout.Text, Math.Max(on, half.Hover)), half.Scale.Y);
        var slider = Layout.MenuSlider(Count);
        var knob = Layout.SliderKnob(slider, _shown);
        _game.Sprites.DrawSlider(sb, slider, knob, _slider.Scale, _dragging ? 1 : _slider.Hover);
        DrawFitted(LimitText(_game.Limit, Value), Layout.SliderFont, knob - new Vector2(0, Layout.ButtonLipHeight), Layout.SliderKnobSize.X - 2 * Layout.MenuTextMargin, _slider.Scale.Y);
        _play.Draw(sb);
        _game.DrawTextCentered(_game.Sounds.Hint, Layout.HintFont, Layout.HintPos, Layout.Hint);
    }

    private void DrawTile(SpriteBatch sb, int i)
    {
        var (level, tile) = (GameScreen.Levels[i], _tiles[i]);
        _game.Sprites.DrawTile(sb, tile.Center, tile.Scale, level == _level, tile.Hover);
        var shows = level.Shows.Count > 0 ? level.Shows : Plain;
        int perRow = (int)Ceiling(Sqrt(shows.Count));
        float step = Layout.MenuIconArea / (float)perRow;
        for (int n = 0; n < shows.Count; n++)
        {
            var at = Layout.Spot(n, shows.Count, perRow) * step - new Vector2(0, Layout.MenuIconRise);
            _game.Shapes.DrawIcon(sb, shows[n], (PieceColor)((i + n) % Layout.PieceColors.Length), tile.Center + at * tile.Scale, step * Layout.MenuIconPart, tile.Scale);
        }
        DrawFitted(level.Name, Layout.MenuNameFont, tile.Center + new Vector2(0, Layout.MenuNameDrop) * tile.Scale, Layout.MenuTileSize.X - 2 * Layout.MenuTextMargin, tile.Scale.Y);
    }

    // Shrinks a long text to the width. All texts of a row share one baseline: letters that hang down (y, p) do not lift theirs.
    private void DrawFitted(string text, int font, Vector2 center, float width, float scale, int outline = 0)
    {
        var glyphs = _game.Fonts.GetFont(font);
        var size = glyphs.MeasureString(text);
        scale *= Math.Min(1, width / size.X);
        center.Y += (size.Y - glyphs.MeasureString("A").Y) / 2 * scale;
        _game.DrawTextCentered(text, font, center, Layout.Text, scale, outline: outline);
    }

    // "Break 12 ice, clear 8 jellies · 60 seconds"
    public static string GoalText(Level level, Limit limit, float value)
    {
        string goals = string.Join(", ", level.Goals.Select(g => g.Wanted == Level.All ? $"clear all {Name(g.Type.Id, g.Wanted)}" : $"{Verb(g.Type)} {g.Wanted} {Name(g.Type.Id, g.Wanted)}"));
        goals = goals == "" ? "Best score" : char.ToUpperInvariant(goals[0]) + goals[1..];
        return $"{goals} \u00b7 {LimitText(limit, value)}";
    }

    public static string LimitText(Limit limit, float value) => limit == Limit.Time ? FormattableString.Invariant($"{value:0.#} seconds") : FormattableString.Invariant($"{value} moves");

    private static string Verb(PieceType type) => type.Collect ? "collect" : type.FiresOnSwap ? "use" : type.Layer == Layer.Bottom ? "clear" : type.CanMatch ? "pop" : "break";

    private static string Name(string id, int count)
    {
        string name = id.Replace('_', ' ').Replace("color", "colour");
        return count == 1 || name is "ice" or "slime" ? name : name[^1] == 'y' ? $"{name[..^1]}ies" : name[^1] == 'x' ? $"{name}es" : $"{name}s";
    }

    // Far candies first. The two fractions spread the candies evenly over the window (R2 sequence).
    private void DrawCandy(SpriteBatch sb, int i)
    {
        const float spreadX = 0.7549f, spreadY = 0.5698f;
        const int margin = Layout.MenuCandyMargin;
        float near = i / (Layout.MenuCandies - 1f), swing = Sin(_age * Layout.MenuSwaySpeed + i);
        float sunk = i * spreadY * (Layout.WindowHeight + 2 * margin) + _age * MathHelper.Lerp(Layout.MenuFarSpeed, Layout.MenuNearSpeed, near);
        var at = new Vector2(i * spreadX % 1 * Layout.WindowWidth + swing * Layout.MenuSway, sunk % (Layout.WindowHeight + 2 * margin) - margin);
        string type = i % Layout.MenuBonusEvery == 0 ? Bonuses[i / Layout.MenuBonusEvery % Bonuses.Length] : "gem";
        _game.Shapes.DrawPiece(sb, GameScreen.Types[type], (PieceColor)(i % Layout.PieceColors.Length), at, MathHelper.Lerp(Layout.MenuFarSize, Layout.MenuNearSize, near),
            MathHelper.Lerp(Layout.MenuFarAlpha, Layout.MenuNearAlpha, near), angle: swing * Layout.MenuTurn);
    }

    // All outlines first, so that none covers the next letter. The font's own outline has notched corners,
    // so here it is copies of the letter in a circle, and lower ones for depth.
    private void DrawTitle(SpriteBatch sb)
    {
        var font = _game.Fonts.GetFont(Layout.TitleFont);
        var start = Layout.TitlePos(Count) - font.MeasureString(Title) / 2;
        const int copies = 24;
        for (int n = 0; n < copies; n++)
        {
            var (sin, cos) = SinCos(n * Tau / copies);
            DrawLetters(new Vector2(cos, sin) * Layout.TitleOutline, _ => Layout.Shadow);
            DrawLetters(new Vector2(cos, sin) * Layout.TitleOutline + new Vector2(0, Layout.TitleDepth), _ => Layout.Shadow);
        }
        DrawLetters(Vector2.Zero, i => Color.Lerp(Layout.PieceColors[i % Layout.PieceColors.Length], Color.White, Layout.TitleWhiteness));

        void DrawLetters(Vector2 offset, Func<int, Color> color)
        {
            for (int i = 0; i < Title.Length; i++)
            {
                string letter = Title[i..(i + 1)];
                float x = font.MeasureString(Title[..(i + 1)]).X - font.MeasureString(letter).X; // where the letter starts
                float age = Max(0, _age - i * Layout.TitleHopDelay) % Layout.TitleHopEvery;
                float hop = Layout.TitleHop * Exp(-age * Layout.TitleHopDamping) * Abs(Sin(age * Layout.TitleHopSpeed));
                sb.DrawString(font, letter, start + offset + new Vector2(x, -hop), color(i));
            }
        }
    }
}
