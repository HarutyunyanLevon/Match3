# Branches and debug window plan

Status: approved 2026-12-19.

## Branches

| Branch | Meaning |
|--------|---------|
| `spec-version` | `day1` renamed. Spec 1–28 only, frozen except for bug fixes, which are merged into `extra`. |
| `extra` | Starts from `spec-version`. All extras, replaces `day2` … `day7`. First feature: the debug window. |
| `main` | Follows `extra`. |

GitHub has only `day1` (first commit, all of it is in `spec-version`) and it is the default branch.
1. Push `spec-version`, `extra` and `main`.
2. Levon sets `main` as the default branch in the GitHub settings (GitHub refuses to delete the default branch).
3. Delete `day1` on GitHub.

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
