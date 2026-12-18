using Match3.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Match3.Game;

// Static board view for now; offsets, animation, input and HUD come in later steps.
public class GameScreen(Match3Game game) : IScreen
{
    private const int CellSize = 80, Left = (800 - Board.Size * CellSize) / 2, Top = 100 + (800 - Board.Size * CellSize) / 2;

    public GameSession Session { get; } = new(Random.Shared.Next());

    public void Update(GameTime gameTime) => Session.Tick((float)gameTime.ElapsedGameTime.TotalSeconds);

    public void Draw(SpriteBatch sb)
    {
        var board = Session.Sim.Board;
        for (int r = 0; r < Board.Size; r++)
        for (int c = 0; c < Board.Size; c++)
        {
            if (board[r, c] is not { } p) continue;
            var rect = new Rectangle(Left + c * CellSize + 8, Top + r * CellSize + 8, CellSize - 16, CellSize - 16);
            sb.Draw(game.ShapeTextures[(int)p.Color], rect, Shapes.Colors[(int)p.Color]);
        }
    }
}
