using Match3.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Myra;
using Myra.Graphics2D.UI;

namespace Match3.Game;

// The F1 window around the game (docs/plans/debug-window.md). All Myra code lives here.
public class DebugWindow(Match3Game game)
{
    private readonly record struct Ui(Desktop Desktop, TextBox Seed, Label PauseText);
    private Ui? _ui; // created on the first F1
    public bool IsOpen { get; private set; }
    public bool Paused { get; private set; }
    public (PieceType Type, PieceColor Color)? Picked { get; private set; } // board clicks place this piece
    private static readonly PieceType[] Types = [.. GameScreen.Types.Values];
    private static int ColorRow => (Types.Length - 1) / Layout.PalettePerRow + 1; // below the type rows

    public void Toggle(int seed)
    {
        if (IsOpen) { Close(); return; }
        _ui ??= Build();
        _ui.Value.Seed.Text = seed.ToString();
        IsOpen = true;
        Resize(Layout.DebugWindowWidth);
    }

    public void Close()
    {
        if (!IsOpen) return;
        SetPaused(false);
        Picked = null;
        IsOpen = false;
        Resize(Layout.WindowWidth);
    }

    public void SetPaused(bool paused)
    {
        if (Paused == paused) return;
        Paused = paused;
        _ui!.Value.PauseText.Text = paused ? "Resume" : "Pause";
        game.Log.Info(paused ? "Paused" : "Resumed");
    }

    public void Update()
    {
        if (game.KeyPressed(Keys.Escape)) Picked = null;
        if (!game.Clicked) return;
        for (int i = 0; i < Types.Length; i++)
            if (Slot(0, i).Contains(game.WindowMouse)) Picked = (Types[i], Picked?.Color ?? default);
        for (int i = 0; i < GameScreen.Cfg.Colors; i++)
            if (Slot(ColorRow, i).Contains(game.WindowMouse)) Picked = (Picked?.Type ?? Types[0], (PieceColor)i);
    }

    public void Render()
    {
        game.Batch.Begin();
        DrawPalette((GameScreen)game.Screen); // the window is only open on the Game Screen
        game.Batch.End();
        _ui!.Value.Desktop.Render();
    }

    private void DrawPalette(GameScreen screen)
    {
        DrawLabel("Type", 0);
        DrawLabel("Colour", ColorRow);
        for (int i = 0; i < Types.Length; i++)
        {
            var slot = Slot(0, i);
            DrawSlot(screen, slot, Types[i], Types[i].Colored ? Picked?.Color ?? default : null, Picked?.Type == Types[i]);
            game.DrawTextCentered(Types[i].Id, Layout.PaletteFont, new(slot.Center.X, slot.Bottom + Layout.PaletteCaptionY), Layout.Text);
        }
        for (int i = 0; i < GameScreen.Cfg.Colors; i++)
            DrawSlot(screen, Slot(ColorRow, i), Types[0], (PieceColor)i, Picked?.Color == (PieceColor)i);
    }

    private void DrawLabel(string text, int row) => game.DrawTextCentered(text, Layout.PaletteFont,
        new(Layout.DebugGameView.Right + Layout.DebugMargin + Layout.PaletteLabelWidth / 2f, Slot(row, 0).Center.Y), Layout.Text);

    private void DrawSlot(GameScreen screen, Rectangle slot, PieceType type, PieceColor? color, bool picked)
    {
        var border = slot;
        border.Inflate(Layout.PaletteBorder, Layout.PaletteBorder);
        if (picked) game.Batch.Draw(game.Pixel, border, Layout.Text);
        game.Batch.Draw(game.Pixel, slot, picked ? Layout.CellSelected : Layout.CellLight);
        screen.DrawPiece(game.Batch, type, color, slot.Center.ToVector2(), slot.Width - 2 * Layout.PiecePadding);
    }

    // The i-th palette square (window pixels) of a group that starts at `row` and wraps.
    private static Rectangle Slot(int row, int i) => new(
        Layout.DebugGameView.Right + Layout.DebugMargin + Layout.PaletteLabelWidth + i % Layout.PalettePerRow * (Layout.PaletteSlot + Layout.DebugSpacing),
        Layout.PaletteTop + (row + i / Layout.PalettePerRow) * Layout.PaletteRowHeight, Layout.PaletteSlot, Layout.PaletteSlot);

    private void Resize(int width)
    {
        game.Graphics.PreferredBackBufferWidth = width;
        game.Graphics.ApplyChanges();
    }

    private Ui Build()
    {
        MyraEnvironment.Game = game;
        var seed = new TextBox { Width = Layout.DebugSeedWidth };
        var generate = new Button { Content = new Label { Text = "Generate" } };
        generate.Click += (_, _) => Generate(seed);
        var pauseText = new Label { Text = "Pause" };
        var pause = new Button { Content = pauseText };
        pause.Click += (_, _) => SetPaused(!Paused);

        var seedRow = new HorizontalStackPanel { Spacing = Layout.DebugSpacing };
        seedRow.Widgets.Add(new Label { Text = "Seed" });
        seedRow.Widgets.Add(seed);
        seedRow.Widgets.Add(generate);
        var panel = new VerticalStackPanel
        {
            Left = Layout.DebugGameView.Right + Layout.DebugMargin, Top = Layout.DebugMargin, Spacing = Layout.DebugSpacing,
        };
        panel.Widgets.Add(seedRow);
        panel.Widgets.Add(pause);
        var root = new Panel();
        root.Widgets.Add(panel);
        return new(new Desktop { Root = root }, seed, pauseText);
    }

    // New game from the typed seed, or from a random one if the field is empty. The pause state stays.
    private void Generate(TextBox field)
    {
        string text = field.Text?.Trim() ?? "";
        int seed = Random.Shared.Next();
        if (text != "" && !int.TryParse(text, out seed))
        {
            game.Log.Warning($"Bad seed \"{text}\": use a whole number from {int.MinValue} to {int.MaxValue}");
            return;
        }
        var screen = new GameScreen(game, seed);
        game.Screen = screen;
        field.Text = seed.ToString();
        game.Log.Info($"Generated a new game, seed {seed}");
        game.Log.Board(screen.Session.Sim.Board);
    }
}
