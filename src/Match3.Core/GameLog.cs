using System.Text;

namespace Match3.Core;

public enum LogLevel { Info, Warning, Error }

public enum LogFlag { None, Board, Swaps, Matches, Bonuses }

public record LogEntry(LogLevel Level, LogFlag Flag, string Text);

// Text log of a game for the debug console. Filters hide entries, they never delete them.
public class GameLog
{
    public const int MaxEntries = 500;

    readonly Queue<LogEntry> _entries = [];
    readonly HashSet<LogLevel> _levels = [.. Enum.GetValues<LogLevel>()];
    readonly HashSet<LogFlag> _flags = [.. Enum.GetValues<LogFlag>()];

    public int Version { get; private set; } // grows whenever the entries or the filters change
    public IReadOnlySet<LogLevel> Levels => _levels;
    public IReadOnlySet<LogFlag> Flags => _flags;
    public IEnumerable<LogEntry> Visible =>
        _entries.Where(e => _levels.Contains(e.Level) && (e.Flag == LogFlag.None || _flags.Contains(e.Flag)));

    public void Show(LogLevel level, bool on) { if (on ? _levels.Add(level) : _levels.Remove(level)) Version++; }
    public void Show(LogFlag flag, bool on) { if (on ? _flags.Add(flag) : _flags.Remove(flag)) Version++; }

    public void Info(string text, LogFlag flag = LogFlag.None) => Add(new(LogLevel.Info, flag, text));
    public void Warning(string text, LogFlag flag = LogFlag.None) => Add(new(LogLevel.Warning, flag, text));
    public void Error(string text, LogFlag flag = LogFlag.None) => Add(new(LogLevel.Error, flag, text));
    public void Board(Board board) => Info(BoardText(board), LogFlag.Board);

    // Logs the events of the last tick: call once after each session.Tick.
    public void Read(GameSession session)
    {
        foreach (var e in session.Sim.Events)
            switch (e)
            {
                case Swapped s: Info($"Swapped {At(s.A)} with {At(s.B)}", LogFlag.Swaps); break;
                case SwappedBack s: Info($"Swapped back {At(s.A)} with {At(s.B)}: no match", LogFlag.Swaps); break;
                case Matched m:
                    foreach (var (color, cells) in m.Groups)
                        Info($"Matched {color?.ToString() ?? "uncoloured"} x{m.Chain}: {string.Join(' ', cells.Select(At))}", LogFlag.Matches);
                    break;
                case Created c: Info($"Created {c.Type.Effect} at {At(c.Cell)}", LogFlag.Bonuses); break;
                case Fired f: Info($"Fired {f.Effect} at {At(f.Cell)}", LogFlag.Bonuses); break;
                case Reshuffled: Warning("No moves left: board reshuffled"); break;
                case Settled: Board(session.Sim.Board); break;
            }
    }

    void Add(LogEntry entry)
    {
        _entries.Enqueue(entry);
        if (_entries.Count > MaxEntries) _entries.Dequeue();
        Version++;
    }

    // 1-based, so a person can count the cells on screen.
    static string At(Cell c) => $"({c.Row + 1},{c.Col + 1})";

    // Main layer, one "colour initial + bonus mark" token per cell.
    static string BoardText(Board board)
    {
        var sb = new StringBuilder();
        for (int r = 0; r < board.Size; r++)
        {
            if (r > 0) sb.Append('\n');
            for (int c = 0; c < board.Size; c++)
            {
                if (c > 0) sb.Append(' ');
                sb.Append(board[r, c] is { } p ? $"{p.Color?.ToString()[0] ?? '#'}{Mark(p.Type.Effect)}" : ". ");
            }
        }
        return sb.ToString();
    }

    static char Mark(Effect effect) => effect switch
    {
        Effect.LineH => '-',
        Effect.LineV => '|',
        Effect.Bomb => '*',
        _ => ' ',
    };
}
