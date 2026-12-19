using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Match3.Game;

public class MenuScreen(Match3Game game) : IScreen
{
    private static readonly Rectangle PlayButton = Layout.CenterButton;
    public void Update(GameTime gameTime)
    {
        if (game.ButtonClicked(PlayButton)) game.Screen = new GameScreen(game, Random.Shared.Next());
    }

    public void Draw(SpriteBatch sb)
    {
        game.DrawTextCentered("Match3", Layout.TitleFont, Layout.TitlePos, Layout.Text);
        game.DrawButton(PlayButton, "Play");
    }
}
