using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Match3.Game;

public class MenuScreen(Match3Game game) : IScreen
{
    public void Update(GameTime gameTime)
    {
        if (game.ButtonClicked(Layout.CenterButton)) game.Screen = new GameScreen(game);
    }

    public void Draw(SpriteBatch sb)
    {
        sb.Draw(game.MenuBackdrop, Vector2.Zero, Color.White);
        game.DrawTextCentered("Match3", Layout.TitleFont, Layout.TitlePos, Layout.Text);
        game.DrawButton(Layout.CenterButton, "Play");
    }
}
