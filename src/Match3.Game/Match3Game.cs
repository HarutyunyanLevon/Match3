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
    public Backdrop Backdrop { get; private set; } = null!;
    public IScreen Screen { get; set; } = null!;
    public Point Mouse { get; private set; } // in game space (800x900), also while the debug window shrinks the game
    public Point WindowMouse => _mouse.Position;
    public bool Clicked { get; private set; }
    public bool RightClicked { get; private set; }
    public GraphicsDeviceManager Graphics { get; }
    public DebugWindow Debug { get; }
    public GameLog Log { get; } = new();
    public Sounds Sounds { get; } = new();
    public bool Fading => _fade > 0 || _next != null; // no input, and game time stands still
    public Limit Limit { get; set; } // of the next new game
    public float Time { get; set; } = GameScreen.Cfg.Duration; // the limits of new games, each kept while the other one is used
    public int Moves { get; set; } = GameScreen.Cfg.Moves;
    public bool Held { get; private set; } // the left button is down
    private Action? _next; // opens the next screen once the fade-out is done
    private float _fade; // 0 = none, 1 = only dusk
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
        Shapes = new Shapes(this);
        Sprites = new Sprites(GraphicsDevice);
        Backdrop = new Backdrop(GraphicsDevice, Layout.BoardRect(GameScreen.Cfg.BoardSize));
        Fonts.AddFont(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts", "Poppins-Bold.ttf")));
        Sounds.Load();
        Screen = new MenuScreen(this, GameScreen.Levels[0]);
    }

    protected override void Update(GameTime gameTime)
    {
        var prev = _mouse;
        _mouse = Microsoft.Xna.Framework.Input.Mouse.GetState();
        (_prevKeys, _keys) = (_keys, Keyboard.GetState());
        Sounds.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
        StepFade((float)gameTime.ElapsedGameTime.TotalSeconds);
        if (KeyPressed(Keys.M) && !Debug.Typing) Sounds.ToggleMute();
        // Points outside the view land outside 800x900, so they hit no button or cell.
        var view = Debug.IsOpen ? Layout.DebugGameView : Layout.GameView;
        Mouse = new Point(_mouse.X * Layout.WindowWidth / view.Width, _mouse.Y * Layout.WindowHeight / view.Height);
        Clicked = IsActive && !Fading && _mouse.LeftButton == ButtonState.Pressed && prev.LeftButton == ButtonState.Released;
        Held = IsActive && !Fading && _mouse.LeftButton == ButtonState.Pressed;
        RightClicked = IsActive && !Fading && _mouse.RightButton == ButtonState.Pressed && prev.RightButton == ButtonState.Released;
        Screen.Update(gameTime);
        base.Update(gameTime);
    }

    // Fades out, opens the next screen, fades in.
    public void GoTo(Action open) => _next = open;

    private void StepFade(float dt)
    {
        _fade = Math.Clamp(_fade + (_next != null ? dt : -dt) / Layout.FadeTime, 0, 1);
        if (_fade < 1 || _next == null) return;
        _next();
        _next = null;
    }

    // Every new game (Play or Generate) starts here, with a fresh log.
    public void NewGame(Level level, int seed)
    {
        var screen = new GameScreen(this, level, seed);
        Screen = screen;
        Log.Clear();
        foreach (string problem in GameScreen.LevelFiles.LeftOut) Log.Error($"{problem}. The level is not in the menu");
        Log.Info($"New game, level {level.Name}, seed {seed}");
        Log.Board(screen.Session.Sim.Board);
    }

    // The pieces table was edited: the running game and the levels follow it.
    public void Retype()
    {
        (Screen as GameScreen)?.Session.Retype(GameScreen.Types);
        foreach (string problem in GameScreen.LevelFiles.Read(GameScreen.Types))
            Log.Error(GameScreen.LevelFiles.LeftOut.Contains(problem) ? $"{problem}. The level is not in the menu" : $"{problem}. Its next games use its last good version");
    }

    protected override void Draw(GameTime gameTime)
    {
        if (Debug.IsOpen) GraphicsDevice.SetRenderTarget(_target ??= new(GraphicsDevice, Layout.WindowWidth, Layout.WindowHeight));
        GraphicsDevice.Clear(Layout.Background);
        Batch.Begin();
        Backdrop.Draw(Batch, (float)gameTime.TotalGameTime.TotalSeconds);
        Screen.Draw(Batch);
        Batch.Draw(Pixel, Layout.GameView, Layout.Background * _fade);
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

    public bool CtrlDown => _keys.IsKeyDown(Keys.LeftControl) || _keys.IsKeyDown(Keys.RightControl);
    public bool KeyPressed(Keys key) => !Fading && _keys.IsKeyDown(key) && _prevKeys.IsKeyUp(key);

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
