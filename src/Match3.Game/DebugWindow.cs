using Match3.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Myra;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;

namespace Match3.Game;

// The F1 window around the game (docs/plans/debug-window.md). All Myra code lives here.
public class DebugWindow(Match3Game game)
{
    private readonly record struct Ui(Desktop Desktop, TextBox Seed, Label PauseText, VerticalStackPanel Lines, ScrollViewer Scroll);
    private Ui? _ui; // created on the first F1
    public bool IsOpen { get; private set; }
    public bool Paused { get; private set; }
    public (PieceType Type, PieceColor Color)? Picked { get; private set; } // board clicks place this piece
    private int _shownVersion = -1; // GameLog.Version the console shows
    private static readonly PieceType[] Types = [.. GameScreen.Types.Values];
    private static int ColorRow => (Types.Length - 1) / Layout.PalettePerRow + 1; // below the type rows

    public void Toggle(int seed)
    {
        if (IsOpen) { Close(); return; }
        _ui ??= Build();
        IsOpen = true;
        Resize(Layout.DebugWindowWidth);
        _ui.Value.Seed.Text = seed.ToString(); // after the resize: it runs a layout, which must not re-wrap the console at 800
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
        if (_shownVersion != game.Log.Version) UpdateConsole(_ui!.Value);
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
        var middle = Slot(ColorRow, GameScreen.Cfg.Colors / 2);
        if (Picked != null)
            game.DrawTextCentered("Esc: stop placing", Layout.PaletteFont, new(middle.Center.X, middle.Bottom + Layout.PaletteHintY), Layout.Text);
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
        var seed = new TextBox { Width = Layout.DebugSeedWidth, VerticalAlignment = VerticalAlignment.Center };
        var generate = new Button { Content = new Label { Text = "Generate" }, Padding = new Thickness(Layout.DebugButtonPadding) };
        generate.Click += (_, _) => Generate(seed);
        var pauseText = new Label { Text = "Pause" };
        var pause = new Button { Content = pauseText, Padding = new Thickness(Layout.DebugButtonPadding) };
        pause.Click += (_, _) => SetPaused(!Paused);

        var seedRow = new HorizontalStackPanel { Spacing = Layout.DebugSpacing };
        seedRow.Widgets.Add(new Label { Text = "Seed", VerticalAlignment = VerticalAlignment.Center });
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
        var lines = new VerticalStackPanel();
        // The built-in wheel step grows with the content, so it is off and the handler scrolls.
        var scroll = new ScrollViewer
        {
            Content = lines, ShowHorizontalScrollBar = false, ScrollMultiplier = 0, Background = new SolidBrush(Layout.ConsoleBackground),
        };
        scroll.MouseWheelChanged += (_, e) => ScrollTo(scroll, scroll.ScrollPosition.Y - (int)(e.Data * Layout.ConsoleWheelScale));
        StackPanel.SetProportionType(scroll, ProportionType.Fill);
        var console = new VerticalStackPanel
        {
            Top = Layout.DebugGameView.Bottom, Height = Layout.WindowHeight - Layout.DebugGameView.Bottom,
            Padding = new Thickness(Layout.DebugSpacing), Spacing = Layout.DebugSpacing,
        };
        console.Widgets.Add(BuildFilters());
        console.Widgets.Add(scroll);
        root.Widgets.Add(console);
        return new(new Desktop { Root = root }, seed, pauseText, lines, scroll);
    }

    private HorizontalStackPanel BuildFilters()
    {
        var log = game.Log;
        var row = new HorizontalStackPanel { Spacing = Layout.ConsoleFilterSpacing };
        void Add(string text, bool on, Action<bool> show)
        {
            var check = new CheckButton { Content = new Label { Text = text }, IsChecked = on, CheckContentSpacing = Layout.ConsoleCheckSpacing };
            check.IsCheckedChanged += (_, _) => show(check.IsChecked);
            row.Widgets.Add(check);
        }
        void Level(string text, LogLevel level) => Add(text, log.Levels.Contains(level), on => log.Show(level, on));
        void Flag(string text, LogFlag flag) => Add(text, log.Flags.Contains(flag), on => log.Show(flag, on));
        Level("Info", LogLevel.Info);
        Level("Warnings", LogLevel.Warning);
        Level("Errors", LogLevel.Error);
        Flag("Board state", LogFlag.Board);
        Flag("Swaps", LogFlag.Swaps);
        Flag("Matches", LogFlag.Matches);
        Flag("Bonuses", LogFlag.Bonuses);
        return row;
    }

    // Makes the lines match the log, touching only those that changed. Follows the newest line
    // if it was in view, otherwise the line at the top of the view stays where it is.
    private void UpdateConsole(Ui ui)
    {
        _shownVersion = game.Log.Version;
        var rows = ui.Lines.Widgets;
        int y = ui.Scroll.ScrollPosition.Y;
        bool atBottom = y >= ui.Scroll.ScrollMaximum.Y;
        var reading = rows.Where(w => w.ContainerBounds.Bottom > y).Select(w => (Row: w, Y: w.ContainerBounds.Top)).ToList();

        var entries = game.Log.Visible.ToList();
        var visible = new HashSet<object>(entries, ReferenceEqualityComparer.Instance); // equal texts are different lines
        for (int i = rows.Count - 1; i >= 0; i--)
            if (!visible.Contains(rows[i].Tag)) rows.RemoveAt(i);
        for (int i = 0; i < entries.Count; i++)
            if (i == rows.Count || !ReferenceEquals(rows[i].Tag, entries[i]))
            {
                var row = BuildRow(entries[i]);
                row.Tag = entries[i];
                rows.Insert(i, row);
            }
        ui.Desktop.UpdateLayout();

        var anchor = reading.Find(r => visible.Contains(r.Row.Tag));
        if (anchor.Row != null) y += anchor.Row.ContainerBounds.Top - anchor.Y;
        ScrollTo(ui.Scroll, atBottom ? int.MaxValue : y);
    }

    private static void ScrollTo(ScrollViewer scroll, int y) => scroll.ScrollPosition = new(0, Math.Clamp(y, 0, scroll.ScrollMaximum.Y));

    private Widget BuildRow(LogEntry entry)
    {
        // Commands off: a "/" in an exception message must stay text.
        Label Text(string text) => new()
        {
            SupportsCommands = false, Text = text, Wrap = true, TextColor = Layout.ConsoleColors[(int)entry.Level],
        };
        if (entry.Flag != LogFlag.Board) return Text($"{entry.Level}: {entry.Text}");
        // The font is proportional, so each board column is its own fixed-width label.
        var board = new HorizontalStackPanel { Spacing = Layout.DebugSpacing };
        board.Widgets.Add(Text($"{entry.Level}:"));
        var lines = entry.Text.Split('\n');
        for (int c = 0; c < lines[0].Length; c += Layout.ConsoleTokenLength)
        {
            var column = Text(string.Join('\n', lines.Select(l => l.Substring(c, Layout.ConsoleTokenLength - 1))));
            column.Width = Layout.ConsoleTokenWidth;
            board.Widgets.Add(column);
        }
        return board;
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
