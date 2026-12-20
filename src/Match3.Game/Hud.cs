using Match3.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Match3.Game;

// Above the board: score, combo, time or moves left and their bar, goals. Moves in game time.
public class Hud(Match3Game game, GameSession session)
{
    private readonly CountUp _score = new();
    private int _combo; // the multiplier shown, 0 = none
    private float _comboAge, _comboQuiet; // since its last match, since the chain ended

    // Call after each simulation step, and while the game is over.
    public void Step(float dt)
    {
        _score.Step(session.Score, dt);
        _comboAge += dt;
        _comboQuiet = session.Sim.Chain > 0 && !session.IsOver ? 0 : _comboQuiet + dt;
        if (session.Sim.Events.Find(e => e is Matched { Chain: > 1 }) is Matched m && !session.IsOver) (_combo, _comboAge) = (m.Chain, 0);
        else if (_comboQuiet >= Layout.ComboFadeTime) _combo = 0;
    }

    // Spec 12-13: score and time left, or moves left.
    public void Draw(SpriteBatch sb)
    {
        bool timed = session.Limit == Limit.Time;
        float left = timed ? session.TimeLeft : session.MovesLeft;
        bool hurry = timed && left <= Layout.HurryTime;
        float beat = hurry ? MathF.Pow(left % 1, 2) : 0; // jumps to 1 when the number changes
        DrawStat("SCORE", _score.Value, Layout.ScorePos, Layout.Text, _score.Scale);
        DrawStat(timed ? "TIME" : "MOVES", (int)MathF.Ceiling(left), Layout.TimePos, hurry ? Layout.HurryText : Layout.Text, 1 + Layout.HurryPop * beat);
        game.Sprites.DrawTimeBar(sb, left / (timed ? session.Level.Time : session.Level.Moves), hurry, beat);
        if (session.Level.Goals.Count > 0)
            game.DrawTextCentered(string.Join("   ", session.GoalsLeft.Select(g => $"{g.Type.Id} {g.Left}")), Layout.GoalFont, Layout.GoalPos, Layout.LabelText);
        if (_combo == 0) return;
        float heat = Math.Min(1, (_combo - 2f) / Math.Max(1, GameScreen.Cfg.MaxMultiplier - 2));
        float scale = MathHelper.Lerp(Layout.ComboMinScale, 1, heat) * Bounce(_comboAge, Layout.ComboBounce);
        game.DrawTextCentered($"x{_combo}", Layout.ComboFont, Layout.ComboPos, Heat(heat), scale, 1 - _comboQuiet / Layout.ComboFadeTime, Layout.ComboOutline);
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
