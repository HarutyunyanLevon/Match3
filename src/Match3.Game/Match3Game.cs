using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Match3.Game;

public class Match3Game : Microsoft.Xna.Framework.Game
{
    private readonly GraphicsDeviceManager _graphics;

    public Match3Game()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 800,
            PreferredBackBufferHeight = 900,
        };
        IsMouseVisible = true;
        Window.Title = "Match3";
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(24, 24, 36));
        base.Draw(gameTime);
    }
}
