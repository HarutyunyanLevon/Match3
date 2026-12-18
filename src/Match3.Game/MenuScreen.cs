using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Match3.Game;

public class MenuScreen(Match3Game game) : IScreen
{
    private static readonly Rectangle PlayButton = new(300, 450, 200, 70);
    private bool _hover;

    public void Update(GameTime gameTime)
    {
        _hover = PlayButton.Contains(game.Mouse.Position);
        if (_hover && game.Clicked) game.Screen = new GameScreen(game);
    }

    public void Draw(SpriteBatch sb)
    {
        game.DrawTextCentered("Match3", 96, new Vector2(400, 280), Color.White);
        sb.Draw(game.Pixel, PlayButton, _hover ? new Color(90, 170, 255) : new Color(60, 120, 220));
        game.DrawTextCentered("Play", 40, PlayButton.Center.ToVector2(), Color.White);
    }
}
