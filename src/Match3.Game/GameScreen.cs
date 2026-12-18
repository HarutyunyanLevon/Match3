using Match3.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Match3.Game;

public class GameScreen(Match3Game game) : IScreen
{
    private const int CellSize = 80, Left = (800 - Board.Size * CellSize) / 2, Top = 100 + (800 - Board.Size * CellSize) / 2;
    private static readonly Rectangle BoardRect = new(Left, Top, Board.Size * CellSize, Board.Size * CellSize);
    private static readonly RasterizerState Scissor = new() { ScissorTestEnable = true };

    public GameSession Session { get; } = new(Random.Shared.Next());
    private Cell? _sel;
    private Piece? _selPiece;
    private float _time;

    public void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _time += dt;
        Session.Tick(dt);
        var board = Session.Sim.Board;
        // Selection dies if the piece moved away or started animating.
        if (_sel is { } s && (board[s] != _selPiece || _selPiece?.State != PieceState.Idle)) _sel = null;
        if (game.Clicked && BoardRect.Contains(game.Mouse.Position)) Click(new Cell((game.Mouse.Y - Top) / CellSize, (game.Mouse.X - Left) / CellSize));
    }

    // Spec 8-10: select, swap with adjacent, otherwise reset.
    private void Click(Cell cell)
    {
        var board = Session.Sim.Board;
        if (_sel is { } s)
        {
            if (s.IsAdjacent(cell)) Session.TrySwap(s, cell);
            _sel = null;
        }
        else if (board[cell] is { State: PieceState.Idle } p) (_sel, _selPiece) = (cell, p);
    }

    public void Draw(SpriteBatch sb)
    {
        for (int r = 0; r < Board.Size; r++)
        for (int c = 0; c < Board.Size; c++)
            sb.Draw(game.Pixel, new Rectangle(Left + c * CellSize, Top + r * CellSize, CellSize, CellSize),
                (r + c) % 2 == 0 ? new Color(44, 44, 64) : new Color(36, 36, 54));
        if (_sel is { } s)
            sb.Draw(game.Pixel, new Rectangle(Left + s.Col * CellSize, Top + s.Row * CellSize, CellSize, CellSize), new Color(90, 90, 130));

        // Clip to the board so pieces spawning above it don't overlap the HUD.
        sb.End();
        game.GraphicsDevice.ScissorRectangle = BoardRect;
        sb.Begin(rasterizerState: Scissor);
        var board = Session.Sim.Board;
        for (int r = 0; r < Board.Size; r++)
        for (int c = 0; c < Board.Size; c++)
        {
            if (board[r, c] is not { } p) continue;
            var center = new Vector2(Left + (c + p.Offset.X + 0.5f) * CellSize, Top + (r + p.Offset.Y + 0.5f) * CellSize);
            float size = CellSize - 16, alpha = 1;
            if (p.State == PieceState.Dying) (size, alpha) = (size * 0.6f, 0.5f); // shortcut: static look, no death progress in Core
            if (_sel == new Cell(r, c)) size *= 1 + 0.1f * MathF.Sin(_time * 10);
            var tex = game.ShapeTextures[(int)p.Color];
            sb.Draw(tex, center, null, Shapes.Colors[(int)p.Color] * alpha, 0, new Vector2(tex.Width / 2f), size / tex.Width, SpriteEffects.None, 0);
        }
        sb.End();
        sb.Begin();
    }
}
