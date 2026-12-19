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

    public void Render() => _ui!.Value.Desktop.Render();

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
