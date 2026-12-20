using System.Text;

namespace Match3.Core;

public enum LogLevel { Info, Warning, Error }

public enum LogFlag { None, Board, Swaps, Matches, Bonuses }

// Time = game seconds.
public record LogEntry(float Time, LogLevel Level, LogFlag Flag, string Text)
{
    public string Prefix => FormattableString.Invariant($"[{Time:0.00}] {Level}:");
    public string Line => Prefix + (Flag == LogFlag.Board ? "\n" : " ") + Text; // board rows start on their own line
}

// Text log of a whole game for the debug console. Filters hide entries, they never delete them.
public class GameLog
{
    public const int MaxVisible = 500;

    readonly List<LogEntry> _entries = [];
    float _time; // game time of the last Read
    readonly HashSet<LogLevel> _levels = [.. Enum.GetValues<LogLevel>()];
    readonly HashSet<LogFlag> _flags = [.. Enum.GetValues<LogFlag>()];

    public int Version { get; private set; } // grows whenever the entries or the filters change
    public IReadOnlySet<LogLevel> Levels => _levels;
    public IReadOnlySet<LogFlag> Flags => _flags;
    public IEnumerable<LogEntry> Visible =>
        _entries.Where(e => _levels.Contains(e.Level) && (e.Flag == LogFlag.None || _flags.Contains(e.Flag))).TakeLast(MaxVisible);

    public void Show(LogLevel level, bool on) { if (on ? _levels.Add(level) : _levels.Remove(level)) Version++; }
    public void Show(LogFlag flag, bool on) { if (on ? _flags.Add(flag) : _flags.Remove(flag)) Version++; }

    public void Info(string text, LogFlag flag = LogFlag.None) => Add(LogLevel.Info, flag, text);
    public void Warning(string text, LogFlag flag = LogFlag.None) => Add(LogLevel.Warning, flag, text);
    public void Error(string text, LogFlag flag = LogFlag.None) => Add(LogLevel.Error, flag, text);
    public void Board(Board board) => Info(BoardText(board), LogFlag.Board);

    // A new game starts at time 0; clearing in the middle of a game keeps its time.
    public void Clear(float time = 0)
    {
        _entries.Clear();
        _time = time;
        Version++;
    }

    // The whole log for a file, ignoring the filters.
    public string Export(GameSession session, int seed) => string.Join('\n', [
        $"Level: {session.Level.Name}",
        FormattableString.Invariant($"Seed: {seed}"),
        FormattableString.Invariant($"Score: {session.Score}"),
        FormattableString.Invariant($"Time left: {session.TimeLeft:0.00}"),
        $"Moves left: {session.MovesLeft}",
        "Board:", BoardText(session.Sim.Board), "",
        .. _entries.Select(e => e.Line), ""]);

    // Logs the events of the last tick: call once after each session.Tick.
    public void Read(GameSession session)
    {
        _time = session.Elapsed;
        foreach (var e in session.Sim.Events)
            switch (e)
            {
                case Swapped s: Info($"Swapped {At(s.A)} with {At(s.B)}", LogFlag.Swaps); break;
                case SwappedBack s: Info($"Swapped back {At(s.A)} with {At(s.B)}: no match", LogFlag.Swaps); break;
                case Matched m:
                    foreach (var (color, cells, _) in m.Groups)
                        Info($"Matched {color?.ToString() ?? "uncoloured"} x{m.Chain}: {string.Join(' ', cells.Select(At))}", LogFlag.Matches);
                    break;
                case Damaged d: Info($"Damaged {d.Type.Id} at {At(d.Cell)}: {d.Hp} hp left", LogFlag.Matches); break;
                case Collected c: Info($"Collected {c.Type.Id} at {At(c.Cell)}", LogFlag.Matches); break;
                case Spread s: Info($"{s.Eaten.Color} candy at {At(s.To)} taken over from {At(s.From)}", LogFlag.Matches); break;
                case Recolored r: Info($"{At(r.Cell)} turned {r.Color}", LogFlag.Matches); break;
                case Created c: Info($"Created {c.Type.Effect} at {At(c.Cell)}", LogFlag.Bonuses); break;
                case Dropped d: Info($"Dropped {d.Type.Id} at {At(d.Cell)}", LogFlag.Bonuses); break;
                case Fired f: Info($"Fired {f.Effect} at {At(f.Cell)}", LogFlag.Bonuses); break;
                case Painted p: Info($"Painted {p.Color}: {string.Join(' ', p.Cells.Select(At))}", LogFlag.Bonuses); break;
                case Zapped z: Info($"Zapped {z.Color} at {At(new((int)MathF.Round(z.At.Y), (int)MathF.Round(z.At.X)))}", LogFlag.Bonuses); break;
                case GoalReached g: Info($"Goal reached: {g.Type.Id}"); break;
                case ReshuffleStarted { Requested: true }: Info("Reshuffling (debug)"); break;
                case ReshuffleStarted: Warning("No moves left: reshuffling"); break;
                case NoMoves: Warning("No moves left, and a reshuffle cannot make one"); break;
            }
    }

    // Call once when the game is over: End can come between two ticks.
    public void End(GameSession session) => Info(session.Result switch
    {
        Result.Won => "Level complete",
        Result.Lost => $"Level lost, still needed: {string.Join(", ", session.GoalsLeft.Where(g => g.Left > 0).Select(g => $"{g.Type.Id} {g.Left}"))}",
        _ => "Game over",
    });

    void Add(LogLevel level, LogFlag flag, string text)
    {
        _entries.Add(new(_time, level, flag, text));
        Version++;
    }

    // 1-based, so a person can count the cells on screen.
    static string At(Cell c) => $"({c.Row + 1},{c.Col + 1})";

    // Main layer, one "colour initial + mark" token per cell.
    static string BoardText(Board board)
    {
        var sb = new StringBuilder();
        for (int r = 0; r < board.Size; r++)
        {
            if (r > 0) sb.Append('\n');
            for (int c = 0; c < board.Size; c++)
            {
                if (c > 0) sb.Append(' ');
                sb.Append(board[r, c] is { } p ? $"{p.Color?.ToString()[0] ?? '#'}{Mark(p.Type)}" : ". ");
            }
        }
        return sb.ToString();
    }

    // Plain candies have none.
    static char Mark(PieceType type) => type is { Effect: Effect.None, Act: Act.None, CanMatch: true } ? ' ' : type.Symbol;
}
