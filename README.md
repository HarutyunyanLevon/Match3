# Match3

A 60-second Match-3 game in C# with MonoGame, made as a test task for Game Forest. Game logic lives in a pure C# library with xUnit tests; the MonoGame project only draws and reads input.

## Branches

| Branch | Meaning |
|--------|---------|
| `day1` | Full spec (1–28) on the rewritten architecture: core loop plus Line and Bomb bonuses. |
| `day2` | Every requirement of the task met (adds Line and Bomb bonuses). Baseline submission. |
| `day7` | day2 plus polish and extra features. |
| `main` | Latest (= day7). |

## Build, run, test

Requires the .NET 10 SDK.

```
dotnet build
dotnet test
dotnet run --project src/Match3.Game
dotnet publish src/Match3.Game -c Release -r win-x64 --self-contained
```

## Layout

- `src/Match3.Core` — pure logic, no MonoGame:
  - `GameConfig` — every gameplay value (board size, colours, duration, points, swap/death/fall timings, bonus run lengths, destroyer speed, bomb delay/radius), loaded from `Assets/config.json`.
  - `PieceType` — data-driven piece kinds loaded from `Assets/pieces.csv` (layer + behaviour flags: matchable, fallable, swappable, clickable, colored, hp).
  - `Board` — each cell has three layers (`Bottom`, `Main`, `Cover`); gameplay uses `Main`, a click hits `Board.Top(cell)`.
  - `Simulation` — fixed-step phases (deaths, gravity, falls, swaps, matches); each tick fills `Events` (`Matched`, `Destroyed`, `Landed`). `Piece.Progress` drives swap/death animation.
  - `GameSession` — timer, score (read from events), game over.
- `src/Match3.Game` — MonoGame screens, code-drawn shapes, input, easing. `Layout.cs` holds every visual constant (window, cell size, fonts, colours). Font in `Assets/Fonts`.
- `tests/Match3.Tests` — xUnit tests for Core (a test keeps `config.json` equal to `GameConfig` defaults).

## Tweaking

- `src/Match3.Game/Assets/config.json` — edit values, missing keys keep their defaults. If you change a default in `GameConfig`, change the json too.
- `src/Match3.Game/Assets/pieces.csv` — one row per piece type: `id,layer,matchable,fallable,swappable,clickable,colored,hp,effect` (flags are `1`/`0`; effect is `none`, `line_h`, `line_v` or `bomb`).

## Bonuses

- Made in `Simulation.Matches`: exactly 4 in a row → **Line** perpendicular to the run; 5+ in a row, or a horizontal and vertical run crossing (L/T) → **Bomb** (Bomb wins). Same colour as the run. It lands on the cell a player swap moved a piece into; in cascades on the crossing, else the lowest-then-leftmost cell.
- Fired when destroyed (match, Destroyer or blast). A Line sends two Destroyers to the board edges, killing every cell they pass; a Bomb kills the 3x3 around it after 250 ms. Bonuses hit this way fire too.
- Look: the gem shape plus a stripe in the Line's direction, or a ring for a Bomb; Destroyers are glowing bars with a trail; a blast is a growing square flash.

## Spec checklist (items 1–28)

| # | Requirement | Where |
|---|-------------|-------|
| 1 | Main Menu with Play | `MenuScreen.cs`, `Match3Game.cs` |
| 2 | Play opens Game Screen | `MenuScreen.cs` |
| 3–4 | 8x8 board, one element per cell | `GameConfig.cs`, `Board.cs`, `Simulation.cs` (gravity/refill) |
| 5 | Five coloured shapes | `PieceColor.cs`, `Shapes.cs` |
| 6 | Random placement (no ready matches, at least one move) | `Generator.cs`, `GeneratorTests` |
| 7 | 3+ in a row disappear, fall, refill from above | `Matcher.cs`, `Simulation.cs`, `MatcherTests`, `SimulationTests` |
| 8–9 | Click selects, selected piece pulses | `GameScreen.cs` |
| 10 | Adjacent swap, non-adjacent resets, no match swaps back | `GameScreen.cs`, `Simulation.TrySwap`, `SimulationTests` |
| 11 | All movement animated | `Simulation.cs` (offsets), `GameScreen.cs` |
| 12 | Score per destroyed element, shown | `GameSession.cs` (from `Matched` events), `GameScreen.cs`, `GameSessionTests` |
| 13 | 60 s timer, shown, hard stop | `GameSession.cs`, `GameSessionTests` |
| 14 | Game Over with Ok → Main Menu | `GameScreen.cs` |
| 15–18 | Exactly 4 → Line on the moved piece's cell, same colour, perpendicular | `Simulation.Bonus`, `SwapCreatesBonusOnTheMovedCell`, `CascadeCreatesBonus` |
| 19–21 | Line fires two Destroyers to the edges, destroying what they pass, animated | `Simulation.Kill`/`Flights`, `Destroyer.cs`, `GameScreen.cs`, `MatchedLineKillsItsLineOverTime` |
| 22 | Destroyer triggers bonuses it passes | `Simulation.Kill`, `DestroyerTriggersBombItPasses` |
| 23–24, 26 | 5+ → Bomb on the moved piece's cell, same colour | `Simulation.Bonus`, `SwapCreatesBonusOnTheMovedCell` |
| 25 | H x V crossing → Bomb at the crossing | `Simulation.Bonus`, `CascadeCreatesBonus` |
| 27 | Bomb: 3x3 destroyed after 250 ms | `Simulation.Blasts`, `GameConfig.BombDelay`/`BombRadius`, `BombBlasts3x3AfterDelay` |
| 28 | Bonuses in the blast fire | `Simulation.Kill`, `BombBlastTriggersLineInside` |
