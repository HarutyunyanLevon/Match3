using FontStashSharp;
using Match3.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Match3.Game;

public interface IScreen
{
    void Update(GameTime gameTime);
    void Draw(SpriteBatch sb);
}

public class Match3Game : Microsoft.Xna.Framework.Game
{
    public SpriteBatch Batch { get; private set; } = null!;
    public FontSystem Fonts { get; } = new();
    public Texture2D Pixel { get; private set; } = null!;
    public Texture2D[] ShapeTextures { get; private set; } = null!;
    public IScreen Screen { get; set; } = null!;
    public Point Mouse { get; private set; } // in game space (800x900), also while the debug window shrinks the game
    public Point WindowMouse => _mouse.Position;
    public bool Clicked { get; private set; }
    public bool RightClicked { get; private set; }
    public GraphicsDeviceManager Graphics { get; }
    public DebugWindow Debug { get; }
    public GameLog Log { get; } = new();
    private MouseState _mouse;
    private KeyboardState _keys, _prevKeys;
    private RenderTarget2D? _target; // the game at full size while the debug window is open

    public Match3Game()
    {
        Graphics = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = Layout.WindowWidth, PreferredBackBufferHeight = Layout.WindowHeight };
        Debug = new DebugWindow(this);
        IsMouseVisible = true;
        Window.Title = "Match3";
    }

    protected override void LoadContent()
    {
        Batch = new SpriteBatch(GraphicsDevice);
        Pixel = new Texture2D(GraphicsDevice, 1, 1);
        Pixel.SetData([Color.White]);
        ShapeTextures = Shapes.Create(GraphicsDevice);
        Fonts.AddFont(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts", "Poppins-Bold.ttf")));
        Screen = new MenuScreen(this);
    }

    protected override void Update(GameTime gameTime)
    {
        var prev = _mouse;
        _mouse = Microsoft.Xna.Framework.Input.Mouse.GetState();
        (_prevKeys, _keys) = (_keys, Keyboard.GetState());
        // Points outside the view land outside 800x900, so they hit no button or cell.
        var view = Debug.IsOpen ? Layout.DebugGameView : Layout.GameView;
        Mouse = new Point(_mouse.X * Layout.WindowWidth / view.Width, _mouse.Y * Layout.WindowHeight / view.Height);
        Clicked = IsActive && _mouse.LeftButton == ButtonState.Pressed && prev.LeftButton == ButtonState.Released;
        RightClicked = IsActive && _mouse.RightButton == ButtonState.Pressed && prev.RightButton == ButtonState.Released;
        Screen.Update(gameTime);
        base.Update(gameTime);
    }

    // Every new game (Play or Generate) starts here, with a fresh log.
    public void NewGame(int seed)
    {
        var screen = new GameScreen(this, seed);
        Screen = screen;
        Log.Clear();
        Log.Info($"New game, seed {seed}");
        Log.Board(screen.Session.Sim.Board);
    }

    protected override void Draw(GameTime gameTime)
    {
        if (Debug.IsOpen) GraphicsDevice.SetRenderTarget(_target ??= new(GraphicsDevice, Layout.WindowWidth, Layout.WindowHeight));
        GraphicsDevice.Clear(Layout.Background);
        Batch.Begin();
        Screen.Draw(Batch);
        Batch.End();
        if (Debug.IsOpen)
        {
            GraphicsDevice.SetRenderTarget(null);
            GraphicsDevice.Clear(Layout.Background);
            Batch.Begin();
            Batch.Draw(_target, Layout.DebugGameView, Color.White);
            Batch.End();
            Debug.Render();
        }
        base.Draw(gameTime);
    }

    public bool KeyPressed(Keys key) => _keys.IsKeyDown(key) && _prevKeys.IsKeyUp(key);

    public bool ButtonClicked(Rectangle r) => Clicked && r.Contains(Mouse);

    public void DrawButton(Rectangle r, string text)
    {
        Batch.Draw(Pixel, r, r.Contains(Mouse) ? Layout.ButtonHover : Layout.Button);
        DrawTextCentered(text, Layout.ButtonFont, r.Center.ToVector2(), Layout.Text);
    }

    public void DrawTextCentered(string text, int size, Vector2 center, Color color)
    {
        var font = Fonts.GetFont(size);
        Batch.DrawString(font, text, center - font.MeasureString(text) / 2, color);
    }
}
