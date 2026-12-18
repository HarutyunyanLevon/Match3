# Match3

A 60-second Match-3 game in C# with MonoGame, made as a test task for Game Forest. Game logic lives in a pure C# library with xUnit tests; the MonoGame project only draws and reads input.

## Branches

| Branch | Meaning |
|--------|---------|
| `day1` | Core loop: menu, 8x8 board, swap/match/gravity, score, 60 s timer, Game Over. No bonuses. |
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
  - `GameConfig` — every gameplay value (board size, colours, duration, points, swap/death/fall timings), loaded from `Assets/config.json`.
  - `PieceType` — data-driven piece kinds loaded from `Assets/pieces.csv` (layer + behaviour flags: matchable, fallable, swappable, clickable, colored, hp).
  - `Board` — each cell has three layers (`Bottom`, `Main`, `Cover`); gameplay uses `Main`, a click hits `Board.Top(cell)`.
  - `Simulation` — fixed-step phases (deaths, gravity, falls, swaps, matches); each tick fills `Events` (`Matched`, `Destroyed`, `Landed`). `Piece.Progress` drives swap/death animation.
  - `GameSession` — timer, score (read from events), game over.
- `src/Match3.Game` — MonoGame screens, code-drawn shapes, input, easing. `Layout.cs` holds every visual constant (window, cell size, fonts, colours). Font in `Assets/Fonts`.
- `tests/Match3.Tests` — xUnit tests for Core (a test keeps `config.json` equal to `GameConfig` defaults).

## Tweaking

- `src/Match3.Game/Assets/config.json` — edit values, missing keys keep their defaults. If you change a default in `GameConfig`, change the json too.
- `src/Match3.Game/Assets/pieces.csv` — one row per piece type: `id,layer,matchable,fallable,swappable,clickable,colored,hp` (flags are `1`/`0`).

## Spec checklist (day1: items 1–14)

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
