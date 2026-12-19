# Falling fix, refactor, generation and reshuffle plan

Status: steps 1–9 done 2026-12-19, Levon reviews.

Result: the same 300-game measurement now gives zero for all three problems, on both branches. New boards have at least 11 possible moves in 20,000 tries (median 25, was 19).

## What is wrong now

Measured in a throwaway copy: 300 full 60 s games at 60 ticks/s, with a simulated player making random matching swaps.

| Problem | How often | Cause |
|---|---|---|
| Pieces overlap or pass through each other | every game, 10% of the time | Each piece animates on its own and ignores the one below. New pieces always spawn at a fixed height, even if earlier ones are still there. A fast piece can overtake a slower one below it. |
| Upper piece lands before the lower one | 1.4% of landings; 584 matches included a piece above one still falling | same |
| A piece hit in mid-air jumps to its target cell, then dies | 3% of kills | `Kill` resets the drawn position |

A prototype of the stack rule below brought all three to zero over the same 300 games. It did not yet include the "hit what is drawn" rule.

Also found:
- The simulation uses the frame time times the debug speed, not the fixed timestep we decided on. So debug speed can change results.
- `FindMove` searches the whole board on every tick while the board is still.
- `GameScreen` keeps its own copy of the bomb timing for the flash.

## Decisions (Levon, 2026-12-19)

1. **Falling**: each column is a stack, processed bottom to top. A falling piece is never closer than one cell to the piece below. New pieces start above the topmost piece of their column.
2. **Hits**: a destroyer or bomb hits the piece drawn in the cell (its centre is inside it), not the one heading for it. The piece dies where it is drawn, and a bonus fires from there. Swapping pieces count as being in their new cell, as now.
3. **Refactor**: split `Simulation`, move board drawing out of `GameScreen`, build the fixed timestep.
4. **Generation**: no retries, and a minimum number of moves in the config (`MinMoves`, 5).
5. **Reshuffle**: the same pieces move to new cells and keep colours and bonuses. Only if no valid arrangement is found do some pieces change colour.
6. **Animation**: "No moves, reshuffling" appears, then all pieces slide straight to their new cells. About 1.5 s in total.
7. **Timer**: stops during a reshuffle. This is an agreed exception, on `extra` only, to "extras don't change the 60 s timer".

## Design

### Core

| Class | Job |
|---|---|
| `Simulation` | Runs the phases in today's order, holds the events, the chain and `Kill`, and starts a reshuffle |
| `Falling` | Gravity, spawning, the stack rule, landing |
| `Swaps` | Starting, sliding, swapping back, cancelling |
| `Bonuses` | Which bonus a match creates; bomb delays; destroyer flight |
| `Matcher` | Runs, groups (L/T), possible moves |
| `Generator` | New boards, and the new arrangement for a reshuffle |

**Fixed timestep**: 1/240 s. Every frame runs as many steps as its time needs, and the rest carries over. At 1/60 s, slow motion would visibly stutter. The same seed with the same clicks at the same steps gives the same game at any speed. `.` still advances 1/60 s at the current speed.

**Possible moves** are searched once when the board comes to rest or is changed by placing, not on every tick.

### New board

1. Plant `MinMoves` moves. Each takes 4 free cells: three of one colour plus the gap that one of them can be swapped into. Positions are tried in random order, so nothing loops without end.
2. Fill the other cells one by one with a random colour that completes no run. At most 4 colours can be blocked for a cell, so with 5 colours one is always free.

The config is rejected with a clear message if `Colors` is not 5 or `MinMoves` is outside 1–8.

### Reshuffle

1. The board is still and has no moves, or the debug button was pressed and the board has come to rest.
2. All pieces enter a new `Shuffling` state, which already blocks swapping, matching and placing. The text shows for 0.6 s (`ReshuffleTextTime`).
3. New arrangement: plant one move from existing pieces, shuffle the rest, then swap pieces out of any ready runs, with a limit on attempts. Pieces still in a run after that change colour.
4. Pieces slide for 0.9 s (`ReshuffleSlideTime`) with ease-in-out, then become idle.

`GameSession` does not count time down meanwhile. `E` still ends the game, and "Destroy everything" waits until the reshuffle is over.

### Game

- `BoardView`: cells, pieces, destroyers, blast flash, reshuffle text. The flash starts from a new `Exploded` event, so the timing lives only in Core.
- `GameScreen`: input, HUD, Game Over.
- Debug window: **Reshuffle** button next to "Destroy everything". If the game is paused, it happens on resume or step, and the log says so. The log tells an automatic reshuffle (warning) from a debug one (info).

## Steps (one commit each)

| # | Branch | Step | Done when |
|---|---|---|---|
| 1 | `spec-version` | Falling as a stack | New tests fail first, then pass: seeded full games where pieces never overlap and never land early |
| 2 | `spec-version` | Hit what is drawn | Tests: a destroyer misses a piece still above its row, hits the one drawn there, no jumps |
| 3 | `extra` | Merge, then split `Simulation` | All tests pass without changing what they check |
| 4 | `extra` | Fixed timestep, move search only when still | Test: same seed and swaps give the same game at 1x and 1/3 |
| 5 | `extra` | `BoardView`, `Exploded` | Looks the same in screenshots |
| 6 | `extra` | New generator, `MinMoves` | 1,000 seeds: no runs, at least `MinMoves` moves; bad config rejected |
| 7 | `extra` | Reshuffle in Core | Tests: same pieces kept, no runs, a move exists, timer stopped, input blocked, odd boards still work |
| 8 | `extra` | Text, slide, debug button, log lines | Screenshots |
| 9 | `extra` | Self-check: the 300-game measurement again, README, CLAUDE.md | Levon reviews |

After step 9 both branches are pushed to GitHub.

## Not included

- The new generator, reshuffle and refactor on `spec-version`: it only gets the falling and hit fixes.
- Smarter refills. None of the 300 games ran out of moves, so the text will mostly be seen through the debug button.
- Reshuffle rules for pieces that cannot move: no such type exists yet.
