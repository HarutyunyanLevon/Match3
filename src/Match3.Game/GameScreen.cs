using Match3.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Match3.Game;

// Placeholder: board view and HUD come in later steps.
public class GameScreen(Match3Game game) : IScreen
{
    public GameSession Session { get; } = new(Random.Shared.Next());

    public void Update(GameTime gameTime) => Session.Tick((float)gameTime.ElapsedGameTime.TotalSeconds);

    public void Draw(SpriteBatch sb) => game.DrawTextCentered("Game", 48, new Vector2(400, 450), Color.White);
}
