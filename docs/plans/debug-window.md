# Branches and debug window plan

Status: steps 0–10 done 2026-12-19, Levon reviews.

## Branches

| Branch | Meaning |
|--------|---------|
| `spec-version` | `day1` renamed. Spec 1–28 only, frozen except for bug fixes, which are merged into `extra`. |
| `extra` | Starts from `spec-version`. All extras, replaces `day2` … `day7`. First feature: the debug window. |

Done: `day1` is renamed and deleted on GitHub. `main` was dropped on 2026-12-19 (Levon): only these two branches exist.
Tags `day1-end` and `day1-spec` keep their names.

## Debug window

F1 on the Game Screen opens and closes it, in every build. Until F1 is pressed the game looks and plays exactly as the spec version.

Window 800x900 → 1200x900 while open:

    +------------------+---------------------------+
    | game at 2/3 size | Seed [12345] [Generate]   |
    | 533x600          | [Pause]                   |
    |                  | Type:   gem line_h line_v bomb |
    |                  | Colour: R G B Y P         |
    +------------------+---------------------------+
    | [x]Info [x]Warnings [x]Errors |              |
    | [x]Board state [x]Swaps [x]Matches [x]Bonuses|
    | console, 300 px high, scrolls                |
    +----------------------------------------------+

**UI library**: Myra 1.6.8 (C#, MIT), used only by the debug window. Checked in a throwaway project with our MonoGame
3.8.6.1, FontStashSharp 1.6.2 and .NET 10: builds, resizes, draws a text box, button, checkbox and scrolling list.

**Placing pieces**
- Pick a type and a colour; every board click then places that piece until Esc. Types come from `pieces.csv`. A type without colour ignores the colour.
- While a piece is picked, board clicks place and do not swap.
- Only resting cells can be replaced. Clicking a moving or dying piece logs a warning.
- A match made this way fires at once while the game runs.

**Pause**
- Stops the simulation, so the timer, falling, matches and the automatic reshuffle all stop. Pieces can still be placed, not swapped.
- On resume the board plays on: ready matches fire, and a board with no moves is reshuffled as usual.
- Closing the window resumes the game and drops the picked piece.

**Seed and Generate**
- Every game runs on a whole-number seed (random for a normal Play), shown in the field.
- Generate starts a new game from the seed: fresh board, score 0, full timer. An empty field picks a random seed and shows it. Anything that is not a number logs a warning.
- Same seed = same starting board. Refills also depend on when you click.

**Console**

| Level / flag | Lines |
|---|---|
| Board state | the board as 8 text rows, after it settles, after Generate and after a placement |
| Swaps | swapped A with B; swapped back, no match |
| Matches | cells, colour, cascade multiplier |
| Bonuses | created, fired |
| Info, no flag | generate, pause/resume, placement |
| Warnings | reshuffle (no moves), refused placement, bad seed |
| Errors | an exception in the game update: logged and the game pauses. With the window closed it crashes as now |

Filters hide lines, they do not delete them. The last 500 lines are kept.

## Code

- Core: `Simulation.Place`, new events (`Swapped`, `SwappedBack`, `Reshuffled`, `Settled`), `GameLog` (levels, flags, filter, event text, board text).
- Game: `DebugWindow.cs` (all Myra code), game drawn to a render target and scaled, mouse position mapped back, seed passed to `GameScreen`.

## Steps (one commit each)

| # | Step | Done when |
|---|------|-----------|
| 0 | Branches, README and CLAUDE.md branch tables and decisions | pushed; `day1` deleted once the default branch is changed |
| 1 | Core: new events, `Place` | tests |
| 2 | Core: `GameLog` | tests for filters and texts |
| 3 | Game: F1, resize, scaling, mouse mapping, Myra panel with seed, Generate, Pause | clicks hit the right cell in both sizes |
| 4 | Game: piece palette and placing | screenshots |
| 5 | Game: console and filters | screenshots |
| 6 | Self-check: all tests, spec unchanged with the window closed, README | Levon reviews |

Not included: frozen timer, slow motion, single-step, board copy/load, filters for falls and score, replay.

## Round 2 (Levon's answers, 2026-12-19)

Where this differs from the text above, this wins.

**Speed and pause**
- Keys 1–4 → 1x, 1/2, 1/3, 1/4; 5–8 → 5/4, 6/4, 7/4, 8/4. Space = the Pause button; resuming returns to the previous speed.
- Speed scales everything, the 60 s timer included. Pressing 1–8 while paused keeps the pause; the speed applies on resume.
- Speed is a text label. Generate keeps it, closing the window returns to 1x.
- Single step while paused: `.` runs one 1/60 s tick at the current speed.
- `E` ends the game at once (Game Over).
- Hotkeys work only while the window is open and the seed field is not active. Enter or a click outside leaves the field.

**Info**
- An Info button shows/hides the list of all shortcuts.
- The Game Screen has a small "F1: debug mode" label.
- FPS counter in the window: FPS and the slowest frame of the last second in ms.

**Destroy everything** button
- Like a real hit: every piece dies, every bonus fires, points count (x1 when nothing was chaining). Runs in the next tick, so on resume or single step if paused.

**Log**
- Every new game (Play or Generate) clears the log, then logs the seed and the board once. The board is no longer printed after placements or when it settles. A bad seed clears nothing.
- Print board button, Clear log button.
- Every line starts with the game time, `[12.35]`.
- The log keeps the whole game; the console shows the last 500 visible lines.
- Save log button: `logs/match3-<date>-<seed>.txt` next to the game, all lines ignoring the filters, with seed, score, time and the current board at the top. The console prints the full path.

**Placing**: right-click a board piece to pick its type and colour.

Later: show a possible move.

| # | Step |
|---|------|
| 7 | Core: log changes, `DestroyAll`, `End` |
| 8 | Game: speed, hotkeys, single step, info, F1 label, FPS |
| 9 | Game: log buttons, saving, destroy everything, right-click pick |
| 10 | Self-check, README |
