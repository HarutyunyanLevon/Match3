using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Match3.Game;

public class MenuScreen(Match3Game game) : IScreen
{
    private static readonly Rectangle PlayButton = new(300, 450, 200, 70);
    public void Update(GameTime gameTime)
    {
        if (game.ButtonClicked(PlayButton)) game.Screen = new GameScreen(game);
    }

    public void Draw(SpriteBatch sb)
    {
        game.DrawTextCentered("Match3", 96, new Vector2(400, 280), Color.White);
        game.DrawButton(PlayButton, "Play");
    }
}
