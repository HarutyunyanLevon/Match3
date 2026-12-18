using FontStashSharp;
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
    public MouseState Mouse { get; private set; }
    public bool Clicked { get; private set; }

    public Match3Game()
    {
        _ = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = Layout.WindowWidth, PreferredBackBufferHeight = Layout.WindowHeight };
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
        var prev = Mouse;
        Mouse = Microsoft.Xna.Framework.Input.Mouse.GetState();
        Clicked = IsActive && Mouse.LeftButton == ButtonState.Pressed && prev.LeftButton == ButtonState.Released;
        Screen.Update(gameTime);
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Layout.Background);
        Batch.Begin();
        Screen.Draw(Batch);
        Batch.End();
        base.Draw(gameTime);
    }

    public bool ButtonClicked(Rectangle r) => Clicked && r.Contains(Mouse.Position);

    public void DrawButton(Rectangle r, string text)
    {
        Batch.Draw(Pixel, r, r.Contains(Mouse.Position) ? Layout.ButtonHover : Layout.Button);
        DrawTextCentered(text, Layout.ButtonFont, r.Center.ToVector2(), Layout.Text);
    }

    public void DrawTextCentered(string text, int size, Vector2 center, Color color)
    {
        var font = Fonts.GetFont(size);
        Batch.DrawString(font, text, center - font.MeasureString(text) / 2, color);
    }
}
