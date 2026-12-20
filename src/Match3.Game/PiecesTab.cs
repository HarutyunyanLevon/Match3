using Match3.Core;
using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;

namespace Match3.Game;

// The debug window's editor of pieces.csv: one form for the piece picked in the palette, built from the table's columns.
public class PiecesTab
{
    private const string Note = "layer, width and height: from the next game";
    private readonly Match3Game _game;
    private readonly List<Action> _fill = []; // one per editor: shows the table's value
    private readonly Button _undo, _redo, _save;
    private readonly Label _message = new() { SupportsCommands = false, Wrap = true, Width = Layout.DebugPanelWidth };
    private bool _filling; // the editors change because the table did
    private static PieceTable Table => GameScreen.Table;
    public Widget Root { get; }
    public string Picked { get; private set; } = GameScreen.Types.Keys.First();

    public PiecesTab(Match3Game game)
    {
        _game = game;
        _undo = DebugWindow.BuildButton("Undo", Undo);
        _redo = DebugWindow.BuildButton("Redo", Redo);
        _save = DebugWindow.BuildButton("Save", Save);
        var buttons = new HorizontalStackPanel { Spacing = Layout.DebugSpacing };
        foreach (var button in new[] { _undo, _redo, _save, DebugWindow.BuildButton("Reload", Reload) }) buttons.Widgets.Add(button);

        var form = new HorizontalStackPanel { Spacing = Layout.DebugSpacing, Top = Layout.FormTop };
        foreach (var part in PieceTypes.Columns.Chunk(Layout.FormRows))
        {
            var column = new VerticalStackPanel();
            foreach (var (name, type) in part)
            {
                var row = new HorizontalStackPanel { Height = Layout.FormRowHeight };
                row.Widgets.Add(new Label { Text = name, Width = Layout.FormLabelWidth, VerticalAlignment = VerticalAlignment.Center });
                var editor = BuildEditor(name, type);
                editor.Id = name;
                editor.VerticalAlignment = VerticalAlignment.Center;
                row.Widgets.Add(editor);
                column.Widgets.Add(row);
            }
            form.Widgets.Add(column);
        }
        _message.Top = Layout.FormTop + Layout.FormRows * Layout.FormRowHeight + Layout.DebugSpacing;
        var root = new Panel { Left = Layout.DebugGameView.Right + Layout.DebugMargin, Top = Layout.DebugPanelTop };
        root.Widgets.Add(buttons);
        root.Widgets.Add(form);
        root.Widgets.Add(_message);
        Root = root;
        Refresh();
    }

    private Widget BuildEditor(string column, Type type)
    {
        string Value() => PieceTypes.Text(GameScreen.Types[Picked], column);
        if (column == "id")
        {
            var id = new Label();
            _fill.Add(() => id.Text = Value());
            return id;
        }
        if (type == typeof(bool))
        {
            var check = new CheckButton();
            check.IsCheckedChanged += (_, _) => Choose(column, PieceTypes.Text(check.IsChecked));
            _fill.Add(() => check.IsChecked = Value() == PieceTypes.Text(true));
            return check;
        }
        if (type.IsEnum)
        {
            string[] names = [.. Enum.GetValues(type).Cast<object>().Select(PieceTypes.Text)];
            var list = new ComboView { Width = Layout.FormFieldWidth };
            foreach (string name in names) list.Widgets.Add(new Label { Text = name });
            list.SelectedIndexChanged += (_, _) => { if (list.SelectedIndex is { } i) Choose(column, names[i]); };
            _fill.Add(() => list.SelectedIndex = Array.IndexOf(names, Value()));
            return list;
        }
        var text = new TextBox { Width = Layout.FormFieldWidth };
        var (plain, focused) = (text.Background, text.FocusedBackground);
        text.TextChangedByUser += (_, _) =>
        {
            string? problem = Try(() => Table.Edit(Picked, column, text.Text ?? ""));
            var bad = new SolidBrush(Layout.BadField);
            (text.Background, text.FocusedBackground) = problem == null ? (plain, focused) : (bad, bad);
            Show(problem);
        };
        // Leaving the field brings back the last valid value.
        text.KeyboardFocusChanged += (_, _) =>
        {
            if (text.IsKeyboardFocused) return;
            Table.EndEdit();
            Refresh();
        };
        _fill.Add(() =>
        {
            if (text.IsKeyboardFocused) return; // still typing
            text.Text = Value();
            (text.Background, text.FocusedBackground) = (plain, focused);
        });
        return text;
    }

    public void Pick(string id)
    {
        Picked = id;
        Refresh();
    }

    // A checkbox or a list: every change is a step of its own.
    private void Choose(string column, string value)
    {
        if (_filling) return;
        string? problem = Try(() => Table.Edit(Picked, column, value));
        Table.EndEdit();
        Refresh();
        Show(problem);
    }

    // Runs a change of the table and gives it to the game. Returns why it was refused.
    private string? Try(Action change)
    {
        var before = Table.Types;
        try { change(); }
        catch (Exception e) when (e is InvalidDataException or IOException or UnauthorizedAccessException) { return e.Message; }
        if (Table.Types != before) _game.Retype();
        Refresh();
        return null;
    }

    public void Undo() => Step(Table.Undo);
    public void Redo() => Step(Table.Redo);

    private void Step(Action step)
    {
        Root.Desktop.FocusedKeyboardWidget = null;
        Try(step);
    }

    private void Reload()
    {
        if (Try(() => Table.Reload(AppContext.BaseDirectory)) is { } problem) _game.Log.Error($"Not reloaded: {problem}");
        else _game.Log.Info($"Reloaded {PieceTable.Files(AppContext.BaseDirectory)[0]}");
    }

    private void Save()
    {
        foreach (var (path, problem) in Table.Save(AppContext.BaseDirectory))
            if (problem == null) _game.Log.Info($"Saved {path}");
            else _game.Log.Error($"Not saved: {path}: {problem}");
        foreach (string problem in GameScreen.LevelFiles.Problems) _game.Log.Warning($"The saved table breaks a level, and the next start of the game leaves it out: {problem}");
        Refresh();
    }

    // Shows the table as it is now.
    private void Refresh()
    {
        if (!GameScreen.Types.ContainsKey(Picked)) Picked = GameScreen.Types.Keys.First(); // a row that only a reload had
        _filling = true;
        foreach (var fill in _fill) fill();
        _filling = false;
        (_undo.Enabled, _redo.Enabled, _save.Enabled) = (Table.CanUndo, Table.CanRedo, Table.Unsaved);
        foreach (var button in new[] { _undo, _redo, _save }) button.Opacity = button.Enabled ? 1 : Layout.DisabledAlpha;
        Show(null);
    }

    private void Show(string? problem)
    {
        _message.Text = problem ?? Note;
        _message.TextColor = Layout.ConsoleColors[(int)(problem == null ? LogLevel.Info : LogLevel.Error)];
    }
}
