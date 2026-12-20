using FontStashSharp;
using Match3.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static System.MathF;

namespace Match3.Game;

// Spec 1: a single Play button, with the title and drifting candies around it.
public class MenuScreen(Match3Game game) : IScreen
{
    private const string Title = "Match3";
    private static readonly string[] Bonuses = ["line_h", "bomb", "line_v"];
    private readonly CandyButton _play = new(game, Layout.CenterButton, "Play");
    private float _time;

    public void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _time += dt;
        if (_play.Update(dt)) game.GoTo(() => game.NewGame(GameScreen.Levels[0], Random.Shared.Next()));
    }

    public void Draw(SpriteBatch sb)
    {
        for (int i = 0; i < Layout.MenuCandies; i++) DrawCandy(sb, i);
        DrawTitle(sb);
        _play.Draw(sb);
        game.DrawTextCentered(game.Sounds.Hint, Layout.HintFont, Layout.HintPos, Layout.Hint);
    }

    // Far candies first. The two fractions spread the candies evenly over the window (R2 sequence).
    private void DrawCandy(SpriteBatch sb, int i)
    {
        const float spreadX = 0.7549f, spreadY = 0.5698f;
        const int margin = Layout.MenuCandyMargin;
        float near = i / (Layout.MenuCandies - 1f), swing = Sin(_time * Layout.MenuSwaySpeed + i);
        float sunk = i * spreadY * (Layout.WindowHeight + 2 * margin) + _time * MathHelper.Lerp(Layout.MenuFarSpeed, Layout.MenuNearSpeed, near);
        var at = new Vector2(i * spreadX % 1 * Layout.WindowWidth + swing * Layout.MenuSway, sunk % (Layout.WindowHeight + 2 * margin) - margin);
        string type = i % Layout.MenuBonusEvery == 0 ? Bonuses[i / Layout.MenuBonusEvery % Bonuses.Length] : "gem";
        game.Shapes.DrawPiece(sb, GameScreen.Types[type], (PieceColor)(i % Layout.PieceColors.Length), at, MathHelper.Lerp(Layout.MenuFarSize, Layout.MenuNearSize, near),
            MathHelper.Lerp(Layout.MenuFarAlpha, Layout.MenuNearAlpha, near), angle: swing * Layout.MenuTurn);
    }

    // All outlines first, so that none covers the next letter. The font's own outline has notched corners,
    // so here it is copies of the letter in a circle, and lower ones for depth.
    private void DrawTitle(SpriteBatch sb)
    {
        var font = game.Fonts.GetFont(Layout.TitleFont);
        var start = Layout.TitlePos - font.MeasureString(Title) / 2;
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
                float age = Max(0, _time - i * Layout.TitleHopDelay) % Layout.TitleHopEvery;
                float hop = Layout.TitleHop * Exp(-age * Layout.TitleHopDamping) * Abs(Sin(age * Layout.TitleHopSpeed));
                sb.DrawString(font, letter, start + offset + new Vector2(x, -hop), color(i));
            }
        }
    }
}
