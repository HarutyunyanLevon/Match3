using Match3.Core;

namespace Match3.Game;

// The pieces table while it is edited (docs/plans/mechanics.md): every state is a snapshot that never changes.
// A bad value or file throws and changes nothing.
public class PieceTable(Dictionary<string, PieceType> types)
{
    private readonly Stack<Dictionary<string, PieceType>> _undo = [], _redo = [];
    private Dictionary<string, PieceType> _saved = types; // as last saved or loaded
    private (string Id, string Column)? _open; // the cell being typed in: all of it is one step
    public Dictionary<string, PieceType> Types { get; private set; } = types;
    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;
    public bool Unsaved => !Same(Types, _saved);

    private static bool Same(Dictionary<string, PieceType> a, Dictionary<string, PieceType> b) => a.Values.SequenceEqual(b.Values);

    // Edits of one cell are one step until EndEdit.
    public void Edit(string id, string column, string text)
    {
        var next = PieceTypes.With(Types, id, column, text);
        if (Same(next, Types)) return;
        if (_open == (id, column)) Types = next;
        else
        {
            EndEdit();
            Set(next);
            _open = (id, column);
        }
    }

    public void EndEdit()
    {
        if (_open != null && Same(_undo.Peek(), Types)) _undo.Pop(); // typed back to what it was
        _open = null;
    }

    private void Set(Dictionary<string, PieceType> next)
    {
        _undo.Push(Types);
        _redo.Clear();
        Types = next;
    }

    public void Undo() => Step(_undo, _redo);
    public void Redo() => Step(_redo, _undo);

    private void Step(Stack<Dictionary<string, PieceType>> from, Stack<Dictionary<string, PieceType>> to)
    {
        EndEdit();
        if (from.Count == 0) return;
        to.Push(Types);
        Types = from.Pop();
    }

    // The project's file first if the game runs from the repo, or the next build would bring the old values back; then the one next to the exe.
    public static string[] Files(string exeFolder)
    {
        string copy = Path.Combine(exeFolder, "Assets", "pieces.csv");
        for (var folder = new DirectoryInfo(exeFolder); folder != null; folder = folder.Parent)
            if (File.Exists(Path.Combine(folder.FullName, "Match3.slnx")))
                return [Path.Combine(folder.FullName, "src", "Match3.Game", "Assets", "pieces.csv"), copy];
        return [copy];
    }

    // One undoable step, unless the file holds the same table.
    public void Reload(string exeFolder)
    {
        EndEdit();
        var loaded = PieceTypes.Load(Files(exeFolder)[0]);
        if (Types.Keys.Except(loaded.Keys).FirstOrDefault() is { } id) throw new InvalidDataException($"pieces.csv: no row for '{id}', which the running game needs");
        if (!Same(loaded, Types)) Set(loaded);
        _saved = loaded;
    }

    // What went wrong with each file, null = saved.
    public (string Path, string? Problem)[] Save(string exeFolder)
    {
        EndEdit();
        var results = Files(exeFolder).Select(path =>
        {
            try
            {
                PieceTypes.Save(Types, path);
                return (path, (string?)null);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return (path, e.Message);
            }
        }).ToArray();
        if (results.All(r => r.Item2 == null)) _saved = Types;
        return results;
    }
}
