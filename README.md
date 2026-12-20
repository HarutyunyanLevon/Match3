# Match3

A 60-second Match-3 game in C# with MonoGame, made as a test task for Game Forest. Game logic lives in a pure C# library with xUnit tests; the MonoGame project only draws, plays sounds and reads input.

Sugar candies on a dusk-coloured board, all drawn in code: the textures are computed at startup, there are no image or sound files.

<img src="docs/img/game.jpg" width="400" alt="The game: a bomb blast and two destroyers on the board">

## Branches

| Branch | Meaning |
|--------|---------|
| `spec-version` | The spec-only version of the game: requirements 1–28 and nothing else. Default branch. |
| `extra` | Extra features built on top of `spec-version`. |

## What `extra` adds

- **Effects**: sugar bursts, glowing beams with sparks, bombs that swell for their 250 ms and burst with a shockwave and a small shake. Lines glint and bomb cores pulse.
- **Score and time**: floating points, a score that counts up, combo text from x2 to x10, a timer bar that turns red in the last 10 seconds.
- **Menu**: drifting candies and a hopping title; fades between screens. The 60 seconds start after the fade.
- **Sound**: all effects are made in code at startup. **M** mutes, on every screen.
- **Boards** start with at least 5 possible moves; with no moves left, the pieces visibly slide to new places.
- **Debug window** (F1), see below.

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
  - `GameConfig` — every gameplay value (board size, colours, minimum moves on a new board, simulation steps per second, duration, points, multiplier cap, swap/death/fall timings, bonus run lengths, destroyer speed, bomb delay/radius, reshuffle text/slide times), loaded from `Assets/config.json`.
  - `PieceType` — data-driven piece kinds loaded from `Assets/pieces.csv` (layer, size, hp, what it can do, what hits it, its effect).
  - `Board` — each cell has three layers (`Bottom`, `Main`, `Cover`); gameplay uses `Main`, a click hits `Board.Top(cell)`.
  - `Simulation` — fixed-step phases (deaths, gravity, falls, swaps, reshuffle, matches); each tick fills `Events` (see `SimEvent.cs`). `Piece.Progress` drives swap/death/reshuffle animation. When no moves are left the same pieces slide to new cells (`Reshuffler`).
  - `Falling`, `Swaps`, `Bonuses`, `Reshuffler` — the parts `Simulation` runs. A column falls as a stack: pieces never overlap. Destroyers and bombs hit the piece drawn in a cell.
  - `Generator` — new boards with planted moves, and the new arrangement for a reshuffle; no retries.
  - `GameSession` — timer (stopped during a reshuffle), score (read from events), game over.
- `src/Match3.Game` — MonoGame screens, input, easing. `BoardView.cs` draws the board and its effects, `Hud.cs` score, combo and time. `Shapes.cs` (candies), `Sprites.cs` (buttons, selection, beam, effects), `Backdrop.cs` (background, board) and `Sounds.cs` compute their textures and samples once at startup; `Squish.cs` deforms candies that fall, land or swap. `Layout.cs` holds every visual constant (window, cell size, fonts, colours). Font in `Assets/Fonts`.
- `tests/Match3.Tests` — xUnit tests for Core, squish, effects and sounds (a test keeps `config.json` equal to `GameConfig` defaults).

## Debug window (`extra` only)

Press **F1** on the Game Screen. Until then the game plays by the rules of `spec-version`; what differs is the look and sound, how boards are generated and the animated reshuffle.

- **Seed / Generate** — new game from the typed seed; an empty field picks a random one. The same seed gives the same starting board.
- **Pause** (Space) — stops the timer and the whole simulation. `.` runs one step while paused.
- **Speed** — keys 1–4: 1x, 1/2, 1/3, 1/4; 5–8: 5/4, 6/4, 7/4, 2x. The timer is scaled too.
- **E** ends the game. The **Shortcuts** button lists all keys; they are ignored while typing a seed.
- **Destroy everything** — kills every piece like a real hit: bonuses fire, points count.
- **Reshuffle** — starts the reshuffle that otherwise comes when no moves are left: "No moves, reshuffling" appears and the same pieces slide to new cells, with the timer stopped. Waits until the board is at rest; ignored while one is running.
- **FPS** — frames per second and the slowest frame of the last second.
- **Type / Colour** — pick a piece, then click board cells to place it, also while paused. Right-click a board piece to pick it. Esc stops placing. Moving pieces can't be replaced.
- **Console** — info, warnings and errors, with filters for board state, swaps, matches and bonuses. Board state marks: `-` / `|` Line, `*` Bomb. Every new game clears the log and prints the board once; **Print board**, **Clear log** and **Save log** (`logs/` next to the game, the whole log) do the rest.
- **Pieces tab** — edits `pieces.csv` while the game runs: pick a piece, change its values. Layer, width and height apply from the next game. Undo / Redo (Ctrl+Z / Ctrl+Y), **Save** (the project's file when run from the repo, and the copy next to the game), **Reload** from disk; `*` marks unsaved edits.

Code: `DebugWindow.cs` and `PiecesTab.cs` (Myra UI), `PieceTable.cs` (undo, save), `GameLog.cs` and `Simulation.Place` in Core. Plan: `docs/plans/debug-window.md`.

## Tweaking

- `src/Match3.Game/Assets/config.json` — edit values, missing keys keep their defaults. If you change a default in `GameConfig`, change the json too.
- `src/Match3.Game/Assets/pieces.csv` — one row per piece type, columns explained in `docs/plans/mechanics.md` (flags are `1`/`0`). A wrong value stops the start with a message naming the row and column.

## Bonuses

- Chosen in `Bonuses.For`: exactly 4 in a row → **Line** perpendicular to the run; 5+ in a row, or a horizontal and vertical run crossing (L/T) → **Bomb** (Bomb wins). Same colour as the run. It lands on the cell a player swap moved a piece into; in cascades on the crossing, else the lowest-then-leftmost cell.
- Fired when destroyed (match, Destroyer or blast). A Line sends two Destroyers to the board edges, killing every cell they pass; a Bomb kills the 3x3 around it after 250 ms. Bonuses hit this way fire too.
- Look: a Line is a candy with white stripes in its direction, a Bomb is a cracked sugar shell around a hot core; both have a halo. Destroyers are beams with a trail; a blast is a growing ring of light with sugar shards.

## Spec checklist (items 1–28)

| # | Requirement | Where |
|---|-------------|-------|
| 1 | Main Menu with Play | `MenuScreen.cs`, `Match3Game.cs` |
| 2 | Play opens Game Screen | `MenuScreen.cs` |
| 3–4 | 8x8 board, one element per cell | `GameConfig.cs`, `Board.cs`, `Simulation.cs` (gravity/refill) |
| 5 | Five coloured shapes | `PieceColor.cs`, `Shapes.cs` |
| 6 | Random placement (no ready matches, at least `MinMoves` moves) | `Generator.cs`, `GeneratorTests` |
| 7 | 3+ in a row disappear, fall, refill from above | `Matcher.cs`, `Simulation.cs`, `MatcherTests`, `SimulationTests` |
| 8–9 | Click selects; the selected piece bounces in a bright outline | `GameScreen.cs`, `BoardView.cs` |
| 10 | Adjacent swap, non-adjacent resets, no match swaps back | `GameScreen.cs`, `Simulation.TrySwap`, `SimulationTests` |
| 11 | All movement animated | `Simulation.cs` (offsets), `BoardView.cs` |
| 12 | Score per destroyed element, shown | `GameSession.cs` (from `Killed` events), `Hud.cs`, `GameSessionTests` |
| 13 | 60 s timer, shown, hard stop | `GameSession.cs`, `Hud.cs`, `GameSessionTests` |
| 14 | Game Over with Ok → Main Menu | `GameScreen.cs`, `CandyButton.cs` |
| 15–18 | Exactly 4 → Line on the moved piece's cell, same colour, perpendicular | `Bonuses.For`, `SwapCreatesBonusOnTheMovedCell`, `CascadeCreatesBonus` |
| 19–21 | Line fires two Destroyers to the edges, destroying what they pass, animated | `Simulation.Kill`, `Bonuses.Flights`, `Destroyer.cs`, `BoardView.cs`, `MatchedLineKillsItsLineOverTime` |
| 22 | Destroyer triggers bonuses it passes | `Simulation.Kill`, `DestroyerTriggersBombItPasses` |
| 23–24, 26 | 5+ → Bomb on the moved piece's cell, same colour | `Bonuses.For`, `SwapCreatesBonusOnTheMovedCell` |
| 25 | H x V crossing → Bomb at the crossing | `Bonuses.For`, `CascadeCreatesBonus` |
| 27 | Bomb: 3x3 destroyed after 250 ms | `Bonuses.Blasts`, `GameConfig.BombDelay`/`BombRadius`, `BombBlasts3x3AfterDelay` |
| 28 | Bonuses in the blast fire | `Simulation.Kill`, `BombBlastTriggersLineInside` |
