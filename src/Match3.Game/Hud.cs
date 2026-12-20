using Match3.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Match3.Game;

// Above the board: score, combo, time or moves left and their bar, goals. Moves in game time.
public class Hud(Match3Game game, GameSession session)
{
    private const float Settled = 10; // seconds, after any bounce
    private readonly CountUp _score = new();
    private int _combo; // the multiplier shown, 0 = none
    private float _comboAge, _comboQuiet; // since its last match, since the chain ended
    private readonly (PieceType Type, int Left, float Age)[] _goals = [.. session.GoalsLeft.Select(g => (g.Type, g.Left, Settled))]; // Age = since Left changed
    private int _moves = session.MovesLeft;
    private float _moveAge = Settled, _bar = 1; // since the last move; part shown

    private bool Timed => session.Limit == Limit.Time;
    private float Part => Timed ? session.TimeLeft / session.Level.Time : (float)session.MovesLeft / session.Level.Moves;

    // Call after each simulation step, and while the game is over.
    public void Step(float dt)
    {
        _score.Step(session.Score, dt);
        _bar += (Part - _bar) * Math.Min(1, dt * Layout.BarSpeed); // a move takes a whole bite off the bar
        (_moves, _moveAge) = (session.MovesLeft, _moves == session.MovesLeft ? _moveAge + dt : 0);
        foreach (var ((type, left), i) in session.GoalsLeft.Select((g, i) => (g, i)))
            _goals[i] = (type, left, left == _goals[i].Left ? _goals[i].Age + dt : 0);
        _comboAge += dt;
        _comboQuiet = session.Sim.Chain > 0 && !session.IsOver ? 0 : _comboQuiet + dt;
        if (session.Sim.Events.Find(e => e is Matched { Chain: > 1 }) is Matched m && !session.IsOver) (_combo, _comboAge) = (m.Chain, 0);
        else if (_comboQuiet >= Layout.ComboFadeTime) _combo = 0;
    }

    // Spec 12-13: score and time left, or moves left.
    public void Draw(SpriteBatch sb)
    {
        float left = Timed ? session.TimeLeft : session.MovesLeft;
        bool hurry = left <= (Timed ? Layout.HurryTime : Layout.HurryMoves);
        float beat = !hurry ? 0 : MathF.Pow(Timed ? left % 1 : Math.Max(0, 1 - _moveAge / Layout.MoveBeat), 2); // jumps to 1 when the number changes
        DrawStat("SCORE", _score.Value, Layout.ScorePos, Layout.Text, _score.Scale);
        DrawStat(Timed ? "TIME" : "MOVES", (int)MathF.Ceiling(left), Layout.TimePos, hurry ? Layout.HurryText : Layout.Text, 1 + Layout.HurryPop * beat);
        game.Sprites.DrawTimeBar(sb, _bar, hurry, beat);
        for (int i = 0; i < _goals.Length; i++) DrawGoal(sb, _goals[i], Layout.GoalPos + Layout.Spot(i, _goals.Length, _goals.Length) * Layout.GoalStep);
        if (_combo == 0) return;
        float heat = Math.Min(1, (_combo - 2f) / Math.Max(1, GameScreen.Cfg.MaxMultiplier - 2));
        float scale = MathHelper.Lerp(Layout.ComboMinScale, 1, heat) * Bounce(_comboAge, Layout.ComboBounce);
        game.DrawTextCentered($"x{_combo}", Layout.ComboFont, Layout.ComboPos, Heat(heat), scale, 1 - _comboQuiet / Layout.ComboFadeTime, Layout.ComboOutline);
    }

    private void DrawGoal(SpriteBatch sb, (PieceType Type, int Left, float Age) goal, Vector2 at)
    {
        float bounce = Bounce(goal.Age, Layout.GoalBounce);
        game.Shapes.DrawIcon(sb, goal.Type, default, at + Layout.GoalIconShift, Layout.GoalIcon, Vector2.One);
        at += Layout.GoalCountShift;
        if (goal.Left == 0) Sprites.DrawCentered(sb, game.Sprites.Check, at, Layout.GoalCheck * bounce, Color.White);
        else game.DrawTextCentered($"{goal.Left}", Layout.GoalFont, at, Layout.Text, bounce);
    }

    // A scale that starts at 1 + amount and swings to rest at 1.
    public static float Bounce(float age, float amount) => 1 + amount * MathF.Exp(-age * Layout.BounceDamping) * MathF.Cos(age * Layout.BounceSpeed);

    private static Color Heat(float heat)
    {
        float at = heat * (Layout.ComboColors.Length - 1);
        int i = Math.Min((int)at, Layout.ComboColors.Length - 2);
        return Color.Lerp(Layout.ComboColors[i], Layout.ComboColors[i + 1], at - i);
    }

    // A small label with a big number under it.
    private void DrawStat(string label, int value, Vector2 at, Color color, float scale)
    {
        game.DrawTextCentered(label, Layout.HudLabelFont, at, Layout.LabelText);
        game.DrawTextCentered($"{value}", Layout.HudFont, at + new Vector2(0, Layout.HudValueDrop), color, scale);
    }
}
