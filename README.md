# Match3

A Match-3 game in C# with MonoGame, made as a test task for Game Forest. The game logic is a pure C# library covered by xUnit tests; the MonoGame project only draws, plays sounds and reads input.

Sugar candies on a dusk-coloured board, all drawn in code: every texture and sound is computed once at startup, the repository has no image or sound assets.

## Branches

| Branch | What it is |
|--------|------------|
| `spec-version` | The game exactly as the task describes it: requirements 1–28 and nothing more. Default branch. |
| `extra` | **This branch.** Everything on top of `spec-version`: levels, new pieces, effects, sound, a debug window. Its Classic level keeps the spec rules. |

## Screenshots

**`spec-version`**: main menu, a bomb blast with two destroyers, Game Over.

<img src="docs/img/spec-menu.jpg" width="260" alt="Main menu with the Play button"> <img src="docs/img/spec-game.jpg" width="260" alt="A bomb blast and two destroyers on the board"> <img src="docs/img/spec-game-over.jpg" width="260" alt="Game Over with the final score and the Ok button">

**`extra`**: the level menu with the Time / Moves switch and its slider, and the Mix level with a colour ball firing beside the cake.

<img src="docs/img/extra-menu.jpg" width="395" alt="The menu: 14 levels, the goal, the Time / Moves switch and its slider"> <img src="docs/img/extra-mix.png" width="395" alt="The Mix level: a colour ball fires beside the cake">

What `extra` looks like: a level menu with a Time / Moves switch, and the Mix level with new pieces and bonuses.

<img src="docs/img/extra-menu.jpg" width="395" alt="The extra menu: 14 levels, the goal, the Time / Moves switch and its slider"> <img src="docs/img/extra-mix.png" width="395" alt="The Mix level: a colour ball fires beside the cake">

To play it: `git checkout extra`, then build and run as below.

## Build and run

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download). Built and tested on Windows; MonoGame DesktopGL also targets Linux and macOS.

```
git clone https://github.com/HarutyunyanLevon/Match3.git
cd Match3
git checkout extra
dotnet run --project src/Match3.Game
```

Tests:

```
dotnet test
```

A self-contained build that runs without the SDK:

```
dotnet publish src/Match3.Game -c Release -r win-x64 --self-contained
```

The game is then in `src/Match3.Game/bin/Release/net10.0/win-x64/publish/Match3.Game.exe` (use `linux-x64` or `osx-arm64` for other systems).

## How to play

- Pick a level on the menu, then **Time** or **Moves** and how much of it on the slider, then **Play**.
- Click a candy to select it, then click a candy beside it to swap the two. A swap that makes no match swaps back; a click elsewhere drops the selection. Candies that stand still can be swapped while others fall.
- Lines of 3+ of one colour vanish; candies above fall, straight down or sliding diagonally around blockers, and new ones drop in.
- **Exactly 4 in a row** makes a **Line**: two destroyers fly to the board edges. **5 in a row** or an **L / T** makes a **Bomb**: the 3x3 around it blows up 250 ms after it is hit. Outside Classic a **2x2 square** makes a **Butterfly**. Bonuses hit by other bonuses fire too.
- Every destroyed piece scores 10 points, times the cascade multiplier (x2 ... x10).
- Reach every goal shown under the timer to win; Classic has no goal, it is played for the best score.

## What `extra` adds

- **14 levels**, all open from the start: Classic, one for each new piece, and Mix. See below.
- **12 new pieces**, blockers of any size, diagonal falls around them, and three new bonuses.
- **Effects**: sugar bursts, glowing beams with sparks, bombs that swell for their 250 ms and burst with a shockwave and a small shake. Lines glint and bomb cores pulse.
- **Score and time**: floating points, a score that counts up, combo text from x2 to x10, a timer bar that turns red in the last 10 seconds.
- **Menu**: level tiles, drifting candies and a hopping title; fades between screens. The time starts after the fade.
- **Sound**: all effects are made in code at startup. **M** mutes, on every screen.
- **Boards** start with at least 5 possible moves; with no moves left, the pieces visibly slide to new places.
- **Debug window** (F1), see below.

## Levels and goals

Pick a level, then **Time** or **Moves** and how much of it on the slider below the switch, then Play. Every level starts at 60 seconds or 30 moves; the slider goes from 30 to 180 seconds in steps of 10, or from 10 to 60 moves in steps of 5, and keeps each value while the game runs. The line above the switch says what to do, for example "Clear 28 jellies, break 5 ice, collect 1 cherry · 60 seconds".

- Reaching all goals wins. Running out of time or moves before that loses, and so does a board where not even a reshuffle can make a move.
- **Classic** has no goal and none of the new pieces: 60 seconds (or 30 moves) for the best score, by the rules of the spec.
- A move is a swap that stays; swapping back is free. After the last move its cascade still counts. At 0 seconds the game stops at once.
- In all levels but Classic a 2x2 square of one colour matches too and makes a Butterfly, and a cascade that reaches x5 turns a candy into a new bonus.

## Controls

| Input | Does |
|---|---|
| Click | Selects a candy; a click on one beside it swaps the two |
| M | Sound on / off |
| F1 | Debug window, on the Game Screen |

## The new pieces

| Piece | What it does | What breaks it |
|---|---|---|
| Ice | Holds the candy under it | 2 hits: matches with that candy, bonuses |
| Box | Stands still, sometimes leaves a new bonus | 2 hits: matches beside it, bonuses |
| Jelly | Lies under the pieces | A piece destroyed on it |
| Stone | Falls, but cannot be swapped or matched | Bonuses only |
| Cherry | Collected when it reaches the bottom row | Nothing |
| Chameleon | Changes colour every 3 seconds or every move | Matches, bonuses |
| Slime | Takes over a candy beside it every 4 seconds or every move, unless slime was hit | Matches beside it, bonuses |
| Butterfly | Flies to a piece the goal still needs and hits it | Matches, bonuses |
| Paint | Gives its colour to the 3x3 around it | Matches, bonuses |
| Colour ball | Swapped with a candy, destroys all of that colour; two of them clear the board | Bonuses, or its own swap |
| Cake | 2x2, stands still, always leaves a new bonus | 8 hits: matches beside it, bonuses |
| Wafer | 2x1, falls as one piece | 2 hits: matches beside it, bonuses |

## Layout

- `src/Match3.Core` — pure logic, no MonoGame:
  - `GameConfig` — every gameplay value (board size, colours, minimum moves on a new board, simulation steps per second, the base time and moves, points, multiplier cap, timings and speeds, bonus run lengths and radii, drops), loaded from `Assets/config.json`.
  - `PieceType` — data-driven piece kinds loaded from `Assets/pieces.csv` (layer, size, hp, what it can do, what hits it, its effect). The code asks these columns, not a piece's name.
  - `Level` — reads a level file from `Assets/Levels`.
  - `Board` — each cell has three layers: `Bottom` (jelly), `Main`, `Cover` (ice); a click hits only the top-most piece. A large piece is in all its cells.
  - `Simulation` — fixed-step phases (deaths, bonuses, gravity, falls, swaps, reshuffle, matches, pieces that act), and the one way a piece is hit and destroyed; each tick fills `Events` (see `SimEvent.cs`). `Piece.Progress` drives swap/death/reshuffle animation. When no moves are left the same pieces slide to new cells (`Reshuffler`).
  - `Falling`, `Swaps`, `Bonuses`, `Reshuffler`, `Actors` (slime, chameleon) — the parts `Simulation` runs. Pieces fall straight down first, then slide diagonally into gaps under blockers; where none can come, new ones grow. They never overlap. Destroyers and bombs hit the piece drawn in a cell.
  - `Generator` — new boards with planted moves, and the new arrangement for a reshuffle; no retries.
  - `GameSession` — time (stopped during a reshuffle) or moves, score and goals (read from events), won or lost.
- `src/Match3.Game` — MonoGame screens, input, easing. `BoardView.cs` draws the board and its effects, `Hud.cs` score, combo, goals, time or moves. `Shapes.cs` (candies), `Blocks.cs` (the other pieces), `Sprites.cs` (buttons, selection, beam, effects), `Backdrop.cs` (background, board) and `Sounds.cs` compute their textures and samples once at startup; `Squish.cs` deforms candies that fall, land or swap. `Layout.cs` holds every visual constant (window, cell size, fonts, colours). Font in `Assets/Fonts`.
- `tests/Match3.Tests` — xUnit tests for Core, levels, menu layout, squish, effects and sounds (a test keeps `config.json` equal to `GameConfig` defaults).

## Debug window (`extra` only)

Press **F1** on the Game Screen. It has two tabs, **Play** and **Pieces**.

- **Seed / Generate** — new game from the typed seed; an empty field picks a random one. The same seed gives the same starting board.
- **Pause** (Space) — stops the timer and the whole simulation. `.` runs one step while paused.
- **Time / Moves** — switches the limit of the running game and the next ones; the running game then counts against the menu slider's value of that limit.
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
- `src/Match3.Game/Assets/pieces.csv` — one row per piece type, flags are `1`/`0`. Edit it in the Pieces tab or as text. Columns: `symbol` (its letter in level files), `layer`, `width`, `height`, `hp`, `can_...` (fall, swap, match, block), `has_color`, `hit_by_...` (a match on it, a match near it, a bonus, the piece above it), `effect` and `fires_on_swap`, `act` with `act_seconds` and `act_moves`, `collect`, `drop_chance`. More in `docs/plans/mechanics.md`. A wrong value stops the start with a message naming the row and column.
- `src/Match3.Game/Assets/Levels/*.txt` — one level per file, in the menu by file name. A new file is a new level; 15 fit.

```
name: Frozen jelly
shows: ice, jelly
goal: ice 2, jelly 8
spawn: gem 20, cherry 1
bottom:
........
........
........
........
........
........
........
JJJJJJJJ
cover:
...II...
........
........
........
........
........
........
........
```

- `shows` is what the menu tile shows, `spawn` what falls in from the top, with weights.
- `goal: slime all` means until none is left; no goal means best score. `squares: 0` turns off 2x2 squares and new bonuses.
- The grids are `bottom`, `main` and `cover`, with the symbols of `pieces.csv`. In `main` a `.` is a random candy, in the others nothing. A large piece writes its letter in every cell.
- A file with a mistake is left out of the menu, and the debug console says why.

## Bonuses

- Chosen in `Bonuses.For`: a 2x2 square → **Butterfly** (not in Classic); exactly 4 in a row → **Line** perpendicular to the run; 5+ in a row, or a horizontal and vertical run crossing (L/T) → **Bomb**. The bigger one wins: Bomb, Line, Butterfly. Same colour as the run. It lands on the cell a player swap moved a piece into; in cascades on the crossing, else the lowest-then-leftmost cell.
- Fired when destroyed (match, Destroyer or blast). A Line sends two Destroyers to the board edges, killing every cell they pass; a Bomb kills the 3x3 around it after 250 ms. Bonuses hit this way fire too.
- Look: a Line is a candy with white stripes in its direction, a Bomb is a cracked sugar shell around a hot core; both have a halo. Destroyers are beams with a trail; a blast is a growing ring of light with sugar shards.

## Spec checklist (items 1–28)

The Classic level keeps these rules.

| # | Requirement | Where |
|---|-------------|-------|
| 1 | Main Menu with Play (and, on `extra`, level tiles and the Time / Moves switch) | `MenuScreen.cs`, `Match3Game.cs` |
| 2 | Play opens Game Screen | `MenuScreen.cs` |
| 3–4 | 8x8 board, one element per cell | `GameConfig.cs`, `Board.cs`, `Falling.cs` (gravity/refill) |
| 5 | Five coloured shapes | `PieceColor.cs`, `Shapes.cs` |
| 6 | Random placement (no ready matches, at least `MinMoves` moves) | `Generator.cs`, `GeneratorTests` |
| 7 | 3+ in a row disappear, fall, refill from above | `Matcher.cs`, `Simulation.cs`, `Falling.cs`, `MatcherTests`, `SimulationTests` |
| 8–9 | Click selects; the selected piece bounces in a bright outline | `GameScreen.cs`, `BoardView.cs` |
| 10 | Adjacent swap, non-adjacent resets, no match swaps back | `GameScreen.cs`, `Swaps.cs`, `SimulationTests` |
| 11 | All movement animated | `Swaps.cs`, `Falling.cs`, `Reshuffler.cs` (offsets), `BoardView.cs` |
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
