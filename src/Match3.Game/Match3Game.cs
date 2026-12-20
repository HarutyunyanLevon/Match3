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
    public Shapes Shapes { get; private set; } = null!;
    public Sprites Sprites { get; private set; } = null!;
    public Texture2D MenuBackdrop { get; private set; } = null!;
    public Texture2D BoardBackdrop { get; private set; } = null!;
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
        Shapes = new Shapes(GraphicsDevice);
        Sprites = new Sprites(GraphicsDevice);
        MenuBackdrop = Backdrop.Bake(GraphicsDevice);
        BoardBackdrop = Backdrop.Bake(GraphicsDevice, Layout.BoardRect(GameScreen.Cfg.BoardSize));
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
        Sprites.DrawButton(Batch, r, r.Contains(Mouse));
        DrawTextCentered(text, Layout.ButtonFont, r.Center.ToVector2() - new Vector2(0, Layout.ButtonLipHeight), Layout.Text);
    }

    public void DrawTextCentered(string text, int size, Vector2 center, Color color, float scale = 1, float alpha = 1, int outline = 0)
    {
        var font = Fonts.GetFont(size);
        var middle = font.MeasureString(text) / 2;
        var zoom = new Vector2(scale); // the glyphs stay in one size, so animating it adds nothing to the font's atlas
        var shadow = Layout.Shadow * (alpha * alpha); // fades first, or it would darken the fading text
        int blur = Math.Max(1, (int)(size * Layout.TextShadowBlur)); // also moves the glyphs right and down by this much
        Batch.DrawString(font, text, center, shadow, 0, middle - new Vector2(-blur, size * Layout.TextShadowDrop - blur), zoom, effect: FontSystemEffect.Blurry, effectAmount: blur);
        if (outline > 0)
            Batch.DrawString(font, text, center, shadow, 0, middle + new Vector2(outline), zoom, effect: FontSystemEffect.Stroked, effectAmount: outline);
        Batch.DrawString(font, text, center, color * alpha, 0, middle, zoom);
    }
}
