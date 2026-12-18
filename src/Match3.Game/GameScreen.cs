using Match3.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Match3.Game;

public class GameScreen(Match3Game game) : IScreen
{
    private static readonly Rectangle OkButton = Layout.OkButton;
    private static readonly RasterizerState Scissor = new() { ScissorTestEnable = true };

    public GameSession Session { get; } = new(GameConfig.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "config.json")), Random.Shared,
        PieceTypes.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "pieces.csv")));
    private const int CellSize = Layout.CellSize;
    private int N => Session.Sim.Board.Size;
    private int Left => (Layout.WindowWidth - N * CellSize) / 2;
    private int Top => Layout.HudHeight + (Layout.WindowHeight - Layout.HudHeight - N * CellSize) / 2;
    private Rectangle BoardRect => new(Left, Top, N * CellSize, N * CellSize);
    private Cell? _sel;
    private Piece? _selPiece;
    private float _time;

    public void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _time += dt;
        Session.Tick(dt);
        // Spec 14: Game Over overlay, board input stops.
        if (Session.IsOver)
        {
            if (game.ButtonClicked(OkButton)) game.Screen = new MenuScreen(game);
            return;
        }
        var board = Session.Sim.Board;
        // Selection dies if the piece moved away or started animating.
        if (_sel is { } s && (board[s] != _selPiece || _selPiece?.State != PieceState.Idle)) _sel = null;
        if (game.Clicked && BoardRect.Contains(game.Mouse.Position)) Click(new Cell((game.Mouse.Y - Top) / CellSize, (game.Mouse.X - Left) / CellSize));
    }

    // Spec 8-10: select, swap with adjacent, otherwise reset.
    // A click hits only the top-most layer; only an idle, clickable, swappable Main piece can be selected.
    private void Click(Cell cell)
    {
        var board = Session.Sim.Board;
        if (_sel is { } s)
        {
            if (s.IsAdjacent(cell)) Session.TrySwap(s, cell);
            _sel = null;
        }
        else if (board.Top(cell) is { State: PieceState.Idle, Type: { Clickable: true, Swappable: true } } p && p == board[cell])
            (_sel, _selPiece) = (cell, p);
    }

    public void Draw(SpriteBatch sb)
    {
        for (int r = 0; r < N; r++)
        for (int c = 0; c < N; c++)
            sb.Draw(game.Pixel, new Rectangle(Left + c * CellSize, Top + r * CellSize, CellSize, CellSize),
                (r + c) % 2 == 0 ? Layout.CellLight : Layout.CellDark);
        if (_sel is { } s)
            sb.Draw(game.Pixel, new Rectangle(Left + s.Col * CellSize, Top + s.Row * CellSize, CellSize, CellSize), Layout.CellSelected);

        // Clip to the board so pieces spawning above it don't overlap the HUD.
        sb.End();
        game.GraphicsDevice.ScissorRectangle = BoardRect;
        sb.Begin(rasterizerState: Scissor);
        var board = Session.Sim.Board;
        foreach (var layer in Enum.GetValues<Layer>()) // Bottom -> Main -> Cover
        for (int r = 0; r < N; r++)
        for (int c = 0; c < N; c++)
        {
            if (board[r, c, layer] is not { } p) continue;
            var offset = p.Offset;
            float size = CellSize - 2 * Layout.PiecePadding, alpha = 1, t = p.Progress;
            // Core moves swaps linearly; redraw them with ease-in-out (smoothstep) on the same remaining path.
            if (p.State == PieceState.Swapping && t < 1) offset *= (1 - t * t * (3 - 2 * t)) / (1 - t);
            if (p.State == PieceState.Dying)
            {
                const float pop = Layout.DeathPopPart;
                if (t < pop) size *= MathHelper.Lerp(1, Layout.DeathPopScale, t / pop);
                else (size, alpha) = (size * Layout.DeathPopScale * (1 - (t - pop) / (1 - pop)), 1 - (t - pop) / (1 - pop));
            }
            if (_sel == new Cell(r, c) && layer == Layer.Main) size *= 1 + Layout.PulseAmount * MathF.Sin(_time * Layout.PulseSpeed);
            var center = new Vector2(Left + (c + offset.X + 0.5f) * CellSize, Top + (r + offset.Y + 0.5f) * CellSize);
            var tex = game.ShapeTextures[p.Color is { } col ? (int)col : Layout.NeutralShape];
            var tint = p.Color is { } k ? Layout.PieceColors[(int)k] : Layout.Neutral;
            sb.Draw(tex, center, null, tint * alpha, 0, new Vector2(tex.Width / 2f), size / tex.Width, SpriteEffects.None, 0);
        }
        sb.End();
        sb.Begin();

        // Spec 12-13: score and time left.
        game.DrawTextCentered($"Score: {Session.Score}", Layout.HudFont, Layout.ScorePos, Layout.Text);
        game.DrawTextCentered($"Time: {MathF.Ceiling(Session.TimeLeft)}", Layout.HudFont, Layout.TimePos, Layout.Text);
        if (!Session.IsOver) return;
        sb.Draw(game.Pixel, new Rectangle(0, 0, Layout.WindowWidth, Layout.WindowHeight), Color.Black * Layout.OverlayAlpha);
        game.DrawTextCentered("Game Over", Layout.GameOverFont, Layout.GameOverPos, Layout.Text);
        game.DrawTextCentered($"Score: {Session.Score}", Layout.FinalScoreFont, Layout.FinalScorePos, Layout.Text);
        game.DrawButton(OkButton, "Ok");
    }
}
