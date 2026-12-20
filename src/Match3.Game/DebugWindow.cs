using System.Diagnostics;
using System.Globalization;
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
    private readonly record struct Ui(Desktop Desktop, TextBox Seed, Label PauseText, Label LimitText, Label SpeedText, Label FpsText, VerticalStackPanel Lines, ScrollViewer Scroll);
    private Ui? _ui; // created on the first F1
    private GameScreen Current => (GameScreen)game.Screen; // the window is only open on the Game Screen
    public bool IsOpen { get; private set; }
    public bool Paused { get; private set; }
    public bool Typing => _ui?.Desktop.FocusedKeyboardWidget != null; // only the seed field takes the keyboard focus
    public (PieceType Type, PieceColor Color)? Picked { get; private set; } // board clicks place this piece
    private int _speed; // index in Layout.DebugSpeeds, kept while paused
    private bool _step; // "." was pressed this frame
    private readonly Stopwatch _frameClock = new();
    private double _fpsTime, _slowest; // seconds, since the last refresh of the FPS text
    private int _frames;
    private int _shownVersion = -1; // GameLog.Version the console shows
    private static readonly PieceType[] Types = [.. GameScreen.Types.Values];
    private static int ColorRow => (Types.Length - 1) / Layout.PalettePerRow + 1; // below the type rows

    private static readonly (string Keys, string Action)[] Shortcuts =
    [
        ("F1", "open / close this window"),
        ("1 2 3 4", "speed 1, 1/2, 1/3, 1/4"),
        ("5 6 7 8", "speed 5/4, 6/4, 7/4, 8/4"),
        ("Space", "pause / resume"),
        (".", "one step while paused"),
        ("E", "end the game"),
        ("M", "mute / unmute"),
        ("Right-click", "pick the type and colour of a board piece"),
        ("Esc", "stop placing"),
    ];

    public void Toggle(int seed)
    {
        if (IsOpen) { Close(); return; }
        _ui ??= Build();
        IsOpen = true;
        _ui.Value.LimitText.Text = $"{game.Limit}";
        Resize(Layout.DebugWindowWidth);
        _ui.Value.Seed.Text = seed.ToString(); // after the resize: it runs a layout, which must not re-wrap the console at 800
        (_frames, _fpsTime, _slowest) = (0, 0, 0);
        _frameClock.Restart();
    }

    public void Close()
    {
        if (!IsOpen) return;
        SetPaused(false);
        SetSpeed(0);
        _ui!.Value.Desktop.FocusedKeyboardWidget = null;
        Picked = null;
        IsOpen = false;
        Resize(Layout.WindowWidth);
    }

    public void SetPaused(bool paused)
    {
        if (Paused == paused) return;
        Paused = paused;
        _ui!.Value.PauseText.Text = paused ? "Resume" : "Pause";
        UpdateSpeedText();
        game.Log.Info(paused ? "Paused" : "Resumed");
    }

    // Also for the next games. A game that is over keeps its limit.
    private void SwitchLimit()
    {
        game.Limit = game.Limit == Limit.Time ? Limit.Moves : Limit.Time;
        if (!Current.Session.IsOver) Current.Session.Limit = game.Limit;
        _ui!.Value.LimitText.Text = $"{game.Limit}";
        game.Log.Info($"Limit: {game.Limit}");
    }

    private void SetSpeed(int speed)
    {
        if (_speed == speed) return;
        _speed = speed;
        UpdateSpeedText();
        game.Log.Info($"Speed: {Layout.DebugSpeeds[speed].Text}");
    }

    private void UpdateSpeedText() =>
        _ui!.Value.SpeedText.Text = $"Speed: {Layout.DebugSpeeds[_speed].Text}{(Paused ? " (paused)" : "")}";

    // How much game time this frame runs: none while paused, except for a single step.
    public float SimTime(float dt) => (!Paused ? dt : _step ? Layout.DebugStepTime : 0) * Layout.DebugSpeeds[_speed].Scale;

    public void Update()
    {
        var ui = _ui!.Value;
        _step = false;
        if (game.KeyPressed(Keys.Escape)) Picked = null;
        // Myra buttons never take the keyboard focus, so Space cannot click one as well.
        if (!Typing) Hotkeys();
        else if (game.KeyPressed(Keys.Enter) || (game.Clicked || game.RightClicked) && !ui.Seed.ContainsGlobalPoint(game.WindowMouse))
            ui.Desktop.FocusedKeyboardWidget = null;
        if (!game.Clicked) return;
        for (int i = 0; i < Types.Length; i++)
            if (Slot(0, i).Contains(game.WindowMouse)) Pick(Types[i], null);
        for (int i = 0; i < GameScreen.Cfg.Colors; i++)
            if (Slot(ColorRow, i).Contains(game.WindowMouse)) Picked = (Picked?.Type ?? Types[0], (PieceColor)i);
    }

    // A type without a colour keeps the picked colour, for the next type that has one.
    public void Pick(PieceType type, PieceColor? color) => Picked = (type, color ?? Picked?.Color ?? default);

    private void Hotkeys()
    {
        for (int i = 0; i < Layout.DebugSpeeds.Length; i++)
            if (game.KeyPressed(Keys.D1 + i) || game.KeyPressed(Keys.NumPad1 + i)) SetSpeed(i);
        if (game.KeyPressed(Keys.Space)) SetPaused(!Paused);
        _step = game.KeyPressed(Keys.OemPeriod) || game.KeyPressed(Keys.Decimal);
        if (game.KeyPressed(Keys.E)) Current.Session.End();
    }

    public void Render()
    {
        CountFrame();
        game.Batch.Begin();
        DrawPalette();
        game.Batch.End();
        if (_shownVersion != game.Log.Version) UpdateConsole(_ui!.Value);
        _ui!.Value.Desktop.Render();
    }

    // Real time between draws, not game time.
    private void CountFrame()
    {
        double frame = _frameClock.Elapsed.TotalSeconds;
        _frameClock.Restart();
        _frames++;
        _fpsTime += frame;
        _slowest = Math.Max(_slowest, frame);
        if (_fpsTime < Layout.FpsRefreshTime) return;
        _ui!.Value.FpsText.Text = FormattableString.Invariant($"FPS: {_frames / _fpsTime:0}, slowest {_slowest * 1000:0.0} ms");
        (_frames, _fpsTime, _slowest) = (0, 0, 0);
    }

    private void DrawPalette()
    {
        DrawLabel("Type", 0);
        DrawLabel("Colour", ColorRow);
        for (int i = 0; i < Types.Length; i++)
        {
            var slot = Slot(0, i);
            DrawSlot(slot, Types[i], Types[i].HasColor ? Picked?.Color ?? default : null, Picked?.Type == Types[i]);
            game.DrawTextCentered(Types[i].Id, Layout.PaletteFont, new(slot.Center.X, slot.Bottom + Layout.PaletteCaptionY), Layout.Text);
        }
        for (int i = 0; i < GameScreen.Cfg.Colors; i++)
            DrawSlot(Slot(ColorRow, i), Types[0], (PieceColor)i, Picked?.Color == (PieceColor)i);
        var free = Slot(ColorRow, GameScreen.Cfg.Colors); // the two empty places after the colours
        if (Picked != null)
            game.DrawTextCentered("Esc: stop placing", Layout.PaletteFont, new(free.Right + Layout.DebugSpacing / 2, free.Center.Y), Layout.Text);
    }

    private void DrawLabel(string text, int row) => game.DrawTextCentered(text, Layout.PaletteFont,
        new(Layout.DebugGameView.Right + Layout.DebugMargin + Layout.PaletteLabelWidth / 2f, Slot(row, 0).Center.Y), Layout.Text);

    private void DrawSlot(Rectangle slot, PieceType type, PieceColor? color, bool picked)
    {
        var border = slot;
        border.Inflate(Layout.PaletteBorder, Layout.PaletteBorder);
        if (picked) game.Batch.Draw(game.Pixel, border, Layout.Text);
        game.Batch.Draw(game.Pixel, slot, Layout.CellLight);
        game.Shapes.DrawPiece(game.Batch, type, color, slot.Center.ToVector2(), slot.Width - 2 * Layout.PiecePadding);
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
        var pause = BuildButton("Pause", () => SetPaused(!Paused));
        var limit = BuildButton("", SwitchLimit);
        var speedText = new Label { SupportsCommands = false, Text = "Speed: 1", VerticalAlignment = VerticalAlignment.Center };
        var fpsText = new Label { VerticalAlignment = VerticalAlignment.Center };
        var shortcuts = BuildShortcuts();

        var seedRow = new HorizontalStackPanel { Spacing = Layout.DebugSpacing };
        seedRow.Widgets.Add(new Label { Text = "Seed", VerticalAlignment = VerticalAlignment.Center });
        seedRow.Widgets.Add(seed);
        seedRow.Widgets.Add(BuildButton("Generate", () => Generate(seed)));
        seedRow.Widgets.Add(BuildButton("Shortcuts", () => shortcuts.Visible = !shortcuts.Visible));
        seedRow.Widgets.Add(fpsText);
        var timeRow = new HorizontalStackPanel { Spacing = Layout.DebugSpacing };
        timeRow.Widgets.Add(BuildButton("Destroy everything", DestroyAll));
        timeRow.Widgets.Add(BuildButton("Reshuffle", Reshuffle));
        timeRow.Widgets.Add(pause);
        timeRow.Widgets.Add(limit);
        timeRow.Widgets.Add(speedText);
        var panel = new VerticalStackPanel
        {
            Left = Layout.DebugGameView.Right + Layout.DebugMargin, Top = Layout.DebugMargin, Spacing = Layout.DebugSpacing,
        };
        panel.Widgets.Add(seedRow);
        panel.Widgets.Add(timeRow);
        var root = new Panel();
        root.Widgets.Add(panel);
        root.Widgets.Add(shortcuts);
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
        var filters = BuildFilters();
        filters.Widgets.Add(BuildButton("Print board", () => game.Log.Board(Current.Session.Sim.Board)));
        filters.Widgets.Add(BuildButton("Clear log", () => game.Log.Clear(Current.Session.Elapsed)));
        filters.Widgets.Add(BuildButton("Save log", SaveLog));
        console.Widgets.Add(filters);
        console.Widgets.Add(scroll);
        root.Widgets.Add(console);
        return new(new Desktop { Root = root }, seed, (Label)pause.Content, (Label)limit.Content, speedText, fpsText, lines, scroll);
    }

    private static Button BuildButton(string text, Action click)
    {
        var button = new Button { Content = new Label { Text = text }, Padding = new Thickness(Layout.DebugButtonPadding) };
        button.Click += (_, _) => click();
        return button;
    }

    // Hidden until Shortcuts is clicked; sits at the bottom of the panel, between the palette and the console.
    private static HorizontalStackPanel BuildShortcuts()
    {
        var list = new HorizontalStackPanel
        {
            Visible = false, Spacing = Layout.DebugInfoSpacing, VerticalAlignment = VerticalAlignment.Bottom,
            Left = Layout.DebugGameView.Right + Layout.DebugMargin, Top = Layout.DebugGameView.Bottom - Layout.WindowHeight - Layout.DebugSpacing,
        };
        // Commands off: the texts contain "/".
        list.Widgets.Add(new Label { SupportsCommands = false, Text = string.Join('\n', Shortcuts.Select(s => s.Keys)) });
        list.Widgets.Add(new Label { SupportsCommands = false, Text = string.Join('\n', Shortcuts.Select(s => s.Action)) });
        return list;
    }

    private HorizontalStackPanel BuildFilters()
    {
        var log = game.Log;
        var row = new HorizontalStackPanel { Spacing = Layout.ConsoleFilterSpacing };
        void Add(string text, bool on, Action<bool> show)
        {
            var check = new CheckButton { Content = new Label { Text = text }, IsChecked = on, CheckContentSpacing = Layout.ConsoleCheckSpacing, VerticalAlignment = VerticalAlignment.Center };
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
    // if it was in view or nothing that was is left, otherwise the line at the top of the view stays where it is.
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
        ScrollTo(ui.Scroll, atBottom || anchor.Row == null ? int.MaxValue : y);
    }

    private static void ScrollTo(ScrollViewer scroll, int y) => scroll.ScrollPosition = new(0, Math.Clamp(y, 0, scroll.ScrollMaximum.Y));

    private Widget BuildRow(LogEntry entry)
    {
        // Commands off: a "/" in an exception message must stay text.
        Label Text(string text) => new()
        {
            SupportsCommands = false, Text = text, Wrap = true, TextColor = Layout.ConsoleColors[(int)entry.Level],
        };
        if (entry.Flag != LogFlag.Board) return Text(entry.Line);
        // The font is proportional, so each board column is its own fixed-width label.
        var board = new HorizontalStackPanel { Spacing = Layout.DebugSpacing };
        board.Widgets.Add(Text(entry.Prefix));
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
        game.NewGame(Current.Session.Level, seed);
        field.Text = seed.ToString();
    }

    private void DestroyAll()
    {
        if (!Current.Session.TakesInput) return;
        Current.Session.DestroyAll();
        game.Log.Info(Paused ? "Destroy everything: happens on resume or step" : "Destroy everything");
    }

    private void Reshuffle()
    {
        if (!Current.Session.TakesInput || Current.Session.Sim.Reshuffling) return;
        Current.Session.Reshuffle();
        game.Log.Info(Paused ? "Reshuffle: happens on resume or step" : "Reshuffle");
    }

    private void SaveLog()
    {
        string folder = Path.Combine(AppContext.BaseDirectory, Layout.LogFolder);
        string name = Path.Combine(folder, $"match3-{DateTime.Now.ToString(Layout.LogTimeFormat, CultureInfo.InvariantCulture)}-{Current.Seed}");
        string path = name + ".txt";
        for (int i = 2; File.Exists(path); i++) path = $"{name}-{i}.txt"; // saved twice in one second
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(path, game.Log.Export(Current.Session, Current.Seed));
            game.Log.Info($"Saved the log to {path}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            game.Log.Error($"Cannot save the log: {e.Message}");
        }
    }
}
