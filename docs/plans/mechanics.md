# New mechanics, bonuses and levels plan

Status: approved by Levon 2026-12-20, with diagonal fall added. All 12 steps done 2026-12-20, see Result; Levon reviews. Branch: `extra`.

## Decisions (Levon, 2026-12-20)

1. **Pieces**: ice, box, jelly, slime, stone, cherry, chameleon, cake, wafer, colour ball, butterfly, paint.
2. **Extras may change the spec's behaviour.** The old rule against it is dropped.
3. **Levels**: Classic (no new mechanics), one for each of the 12, and a Mix. All are open from the start. The player picks a level, sees its mechanics in advance, and presses Play.
4. **Goal**: each level has its own. Reaching it in time wins. Classic is 60 seconds for the best score, as now.
5. **Time or moves**: a switch in the menu and in the debug window.
6. **New bonuses** come from broken boxes and cakes, from long cascades, and a 2x2 square of one colour makes a Butterfly.
7. **Multicell**: the fixed Cake first, the falling Wafer as a later step.
8. **Behaviours** stay in `pieces.csv`, and the debug window gets an editor tab for it with undo, redo, save and reload.
9. **Code asks the table**, never a piece's name. Each special is one small piece of code that the table switches on.

10. **Diagonal fall**: candies slide diagonally into gaps that nothing above can fill.

## Defaults (approved)

| # | Question | Default |
|---|---|---|
| a | What fills a gap under a box, where nothing can fall in? | A candy beside the blocker slides in diagonally. If none can ever reach the gap, such as under a full row of boxes, new candies grow in place, so the board always fills up. |
| b | What costs a move? | Only a swap that stays. Swapping back is free. |
| c | When does a moves game end? | After the last move, once the board is still, so its cascade counts. In a timed game 0 s stays a hard stop. |
| d | Slime and chameleon in a moves game | They act after a number of moves instead of seconds. Otherwise waiting would change the board. |
| e | What does the editor edit? | The pieces table. Level layouts are edited as text files. |
| f | Square against Line and Bomb | Bomb, then Line, then Butterfly. |
| g | Colour ball with a Line or Bomb | Destroys that colour, as with a candy. Two colour balls clear the board. Other bonus pairs get no special effect yet. |
| h | Long cascade | Reaching x5 turns one random candy into a random new bonus. |

## The table: `pieces.csv`

The existing columns are renamed so they read as questions. `clickable` goes away: it always equals `can_swap`. The loader finds columns by their header, and a wrong value stops the start with a message naming the row and column.

| Column | Meaning |
|---|---|
| `id`, `symbol` | Name, and the letter used in level files |
| `layer`, `width`, `height` | Bottom, Main or Cover; size in cells |
| `hp` | Hits it takes |
| `can_fall`, `can_swap`, `can_match`, `has_color` | 1 or 0 |
| `can_block` | Holds its cell: nothing falls in or out, and the piece in it cannot be swapped |
| `hit_by_match`, `hit_by_near`, `hit_by_bonus`, `hit_by_above` | What damages it: a match on it, a match beside it, a bonus, the piece above it being destroyed |
| `effect` | What it fires when destroyed: none, line_h, line_v, bomb, color, fly, paint |
| `fires_on_swap` | 1 = swapping it fires it, no match needed |
| `act`, `act_seconds`, `act_moves` | What it does by itself (none, spread, recolor) and how often in each mode, 0 = never |
| `collect` | 1 = collected when it reaches the bottom row |
| `drop_chance` | 0 to 1: chance to leave a new bonus when destroyed |

Starting values ("-" = 0 or none):

| id | layer | size | hp | fall | swap | match | color | block | hit by | effect | act | other |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| gem | Main | 1x1 | 1 | 1 | 1 | 1 | 1 | - | match, bonus | - | - | |
| line_h, line_v, bomb | Main | 1x1 | 1 | 1 | 1 | 1 | 1 | - | match, bonus | as now | - | |
| ice | Cover | 1x1 | 2 | - | - | - | - | 1 | match, bonus | - | - | |
| box | Main | 1x1 | 2 | - | - | - | - | 1 | near, bonus | - | - | drops 0.3 |
| jelly | Bottom | 1x1 | 1 | - | - | - | - | - | above | - | - | |
| slime | Main | 1x1 | 1 | - | - | - | - | 1 | near, bonus | - | spread, 4 s or 1 move | |
| stone | Main | 1x1 | 1 | 1 | - | - | - | - | bonus | - | - | |
| cherry | Main | 1x1 | 1 | 1 | 1 | - | - | - | nothing | - | - | collected |
| chameleon | Main | 1x1 | 1 | 1 | 1 | 1 | 1 | - | match, bonus | - | recolor, 3 s or 1 move | |
| cake | Main | 2x2 | 8 | - | - | - | - | 1 | near, bonus | - | - | drops 1 |
| wafer | Main | 2x1 | 2 | 1 | - | - | - | - | near, bonus | - | - | |
| color_ball | Main | 1x1 | 1 | 1 | 1 | - | - | - | bonus | color | - | fires on swap |
| butterfly | Main | 1x1 | 1 | 1 | 1 | 1 | 1 | - | match, bonus | fly | - | |
| paint | Main | 1x1 | 1 | 1 | 1 | 1 | 1 | - | match, bonus | paint | - | |

## Rules

- **Hit**: every hit takes 1 hp from the top layer of the cell that the cause can damage. Ice takes the hit, and the candy under it survives. One match, blast or flight hits a multicell piece once. Ice takes at most one hit per `DeathTime`, so a match made only of iced candies does not break it at once.
- **Large pieces** (any size, any layer) are one piece in all their cells: one hit per match, blast or flight, one death, one drop, in the bottom row of their cells. A cover protects only its own cell; a butterfly gets stopped only if all cells are covered. When one dies, what lies under each of its cells is hit. They never swap or match, whatever the table says.
- **Large pieces that fall**: as one piece, once the cells under all its columns are free, and only straight down; ice on any of its cells holds it. It lands on the highest thing under it. While it rests on something that stays, be it a box or a candy, it counts as a blocker, so the gap under its free part fills by slides or grows in place. While it falls, or what holds it up is about to move or break, the gap waits for it.
- **Match bonus under ice**: it goes to a matched cell that was really destroyed. If there is none, no bonus is made.
- **Diagonal fall**: straight down always goes first. Only when nothing above a gap can fall into it, the falling single-cell piece up-left or up-right of it slides in, one cell at a time, and falls on from there. If both sides could, they take turns, by a rule and not by chance. Candies held by ice never slide, and nothing slides between two blockers that touch only at a corner.
- **Collect**: a cherry that stands still in the bottom row, not under ice, leaves the board. It counts and scores like a destroyed piece, with the multiplier of the chain it comes in, but does not make the chain longer.
- **Turns**: all pieces of a type act together, on one clock. In a moves game a turn comes once the board is at rest after the move, so its whole cascade counts; quick moves made before that share one turn. Only pieces that stand still and are not iced take part. The clock stands still during a reshuffle, while paused and once the game is decided.
- **Slime**: when its turn comes and no slime was hit since the last one, one random slime takes over a plain candy beside it.
- **Chameleon**: at each turn all of them change to another random colour. A match this makes is found on the next simulation step. They shine up in the last second before it; in a moves game they shine all the time, because every move changes them.
- **Colour ball**: hit by a bonus instead of swapped, it takes a random colour.
- **Butterfly**: flies to a random piece the goal still needs, else a random candy, and hits it once. If its target disappears on the way, it picks another.
- **Paint**: gives its colour to the coloured pieces in the 3x3 around it.
- **Reshuffle**: only free single-cell pieces that can be swapped move. Blockers and iced candies stay. If no move can be made from what is left, the level ends with "No moves left".
- **Squares and new bonus drops** are on in every level except Classic.
- **Drops**: a destroyed Main piece leaves one by its `drop_chance`; so does a cascade that reaches x5 (`ChainBonus`), in place of a random plain candy. Which ones: `Drops` in config.json, each as likely.

## Levels

One text file per level in `Assets/Levels`, sorted by file name:

```
name: Ice
shows: ice
goal: ice 12
spawn: gem 1
main:
........   (8 rows; "." = random candy)
cover:
..IIII..   (8 rows; "." = nothing)
```

- `goal` is a piece and how many of it must be destroyed or collected, so one rule covers all levels ("butterfly 5", "cherry 3"). Several goals are allowed. No goal means best score.
- `goal: slime all` is reached when none is left on the board. The number shown is how many there are now, so it grows when slime spreads. A count would let a player clear the board of slime too early and never win.
- Time and moves are not in the file: every level starts at 60 seconds or 30 moves (`Duration`, `Moves` in config.json), and a slider in the menu changes them, 30-180 seconds or 10-60 moves. `time:` and `moves:` are unknown keys.
- `spawn` lists what falls in from the top, with weights, such as `gem 20, cherry 1`.
- `squares: 0` turns off 2x2 squares, drops and the long cascade bonus together. Only Classic has it; the default is 1.
- Unknown pieces, wrong row lengths and goals for missing pieces leave the level out of the menu, with an error in the log that names the file and line. The game only refuses to start when no level loads.
- A multicell piece writes its letter in every cell it covers.

## Architecture changes

| Part | Change |
|---|---|
| `PieceType` | New columns, loader by header |
| `Board` | A multicell piece sits in all its cells and knows its top-left one. `Pieces` lists each piece once. |
| `Simulation` | `Kill` becomes `Hit(cell, cause)`: layer, hp, then death and effect. New events, such as `Damaged`, `Collected`, `Recolored`, `Spread`, `Dropped`, `Painted`, `Zapped`. |
| `Falling` | Blocked cells, diagonal slides, growing in place, spawn weights. Row by row instead of column by column, so a piece can change column, and a Wafer can rest on the highest thing under any of its cells. |
| `Matcher` | Squares; candies held by a blocker match but do not swap; a colour ball swap counts as a move |
| `Bonuses` | Colour, fly and paint effects; drops |
| `Actors` (new) | Spread and recolor, by seconds or moves |
| `LevelFiles` (new, Game) | Reads all levels, again after an edit of the table; keeps the last good version of one that breaks |
| `Generator`, `Reshuffler` | Work around blockers and level layouts |
| `Level` (new) | Reads a level file |
| `GameSession` | Goals, time or moves, win or lose. It always counts both time and moves, so the switch works in the middle of a game. |
| `MenuScreen` | Level tiles with mechanic icons, the Time / Moves switch, Play |
| `Hud`, `BoardView`, `Shapes`, `Sounds` | Goal and moves left, new pieces drawn in code, cracks by hp, "Level complete" |

## Editor tab

The debug window gets two tabs: **Play** (what is there now) and **Pieces**.

- Pick a piece from the palette. Its columns show as a form: checkboxes for 1/0, number fields, and lists for layer, effect and act.
- A valid edit works at once in the running game. Layer and size apply from the next game. A wrong value turns red and is not applied.
- **Undo / Redo** (also Ctrl+Z / Ctrl+Y) step through all edits. **Save** writes the file. **Reload** reads it from disk, and can be undone too. A `*` marks unsaved edits.
- Save writes the project's `src/Match3.Game/Assets/pieces.csv` when the game runs from the repo, as well as the copy next to the exe. Otherwise the next build could bring the old values back.

## Steps (one commit each)

| # | Step | Done when |
|---|---|---|
| 1 | Table columns and loader | The game plays exactly as before, all current tests pass |
| 2 | `Hit` with layers and hp: ice, box, jelly, stone | Tests for each cause and layer |
| 3 | Falling, growing in place, generator, possible moves and reshuffle around blockers | Seeded games with random blockers: no stuck gaps, no overlaps, always rests |
| 4 | Diagonal fall | The same seeded games: no overlaps, no stuck gaps, always rests, growing in place only where no slide can reach |
| 5 | Level files, goals, time or moves, win or lose | Tests for both modes and for bad files |
| 6 | Menu, HUD and looks; Classic, Ice, Box, Jelly and Stone levels | Screenshots. **Levon can play from here.** |
| 7 | Editor tab | Undo, redo, save and reload tested; screenshots |
| 8 | Cherry, Chameleon, Slime, with levels | Tests in both modes, screenshots |
| 9 | Squares, Butterfly, Paint, Colour ball, drops, with levels | Tests, screenshots |
| 10 | Cake, with its level | Tests: hit once per match, all four cells clear together |
| 11 | Wafer, with its level | The overlap test from `falling-refactor.md` on boards with wafers |
| 12 | Mix level, goals tuned with a simulated player, README, CLAUDE.md | Levon reviews |

The Wafer is the first to cut if the deadline (about 25 December) gets close.

## Result

1000 games per level and mode at the base limits, 60 seconds or 30 moves, with a simulated player who takes the best swap he sees. With time he thinks 2.5 to 3.5 seconds before each, a human pace; with moves 1 to 1.5 seconds, which does not matter there. The goal was 85-90% with time, Mix the hardest. One count serves both modes, and 60 seconds at that pace are about 20 swaps against 30 moves, so moves win 95-100%. The old goals (65-80% at a swap every 1 to 1.5 seconds, each level with its own time and moves) win 4-49% with time at the slower pace and 60 seconds, and 33-79% with 30 moves (300 games each).

| Level | Old goal | Goal | Wins, time | Wins, moves |
|---|---|---|---|---|
| Classic | best score | best score | - | - |
| Ice | ice 28 | ice 15 | 88% | 100% |
| Box | box 44 | box 32 | 85% | 100% |
| Jelly | jelly 64 | jelly 53 | 86% | 99% |
| Stone | stone 30 | stone 16 | 85% | 97% |
| Cherry | cherry 8 | cherry 2 | 87% | 97% |
| Chameleon | chameleon 40 | chameleon 21 | 89% | 100% |
| Slime | slime all | slime all, 24 slime and 12 boxes instead of 28 and 24 | 85% | 95% |
| Butterfly | butterfly 18 | butterfly 7 | 91% | 100% |
| Paint | paint 13, box 20 | paint 9, box 18 | 86% | 97% |
| Colour ball | color ball 12, box 24 | color ball 8, box 21 | 87% | 97% |
| Cake | cake 6 | cake 2, 4 fewer boxes | 91% | 100% |
| Wafer | wafer 11, box 28 | wafer 6, box 17 | 88% | 100% |
| Mix | jelly 40, ice 12, cherry 3 | jelly 28, ice 5, cherry 1, 2 more cherries low on the board | 85% | 98% |

Counts alone could not do three levels: slime all has no count, a cake more or less is 98% or 84%, and Mix stayed under 76% for even one cherry, as the cherries got stuck on the cake. Butterfly 8 was 83%.

Release build on Levon's PC: first frame after 1.2-1.3 s. A typical frame takes 0.9-1.4 ms and 99% stay under 3.5 ms, of 16.7 ms at 60 fps. A simulation step takes 0.02 ms, the worst one 1.9 ms, of 4.2 ms at 240 steps per second. The first use of some code or text in a run costs a single slow frame: up to 106 ms for the first frames of a game, 20-30 ms for a few later ones.

Built differently than planned:

- The Wafer was not cut.
- Many levels have boxes beside their own piece, for a goal that takes the whole time.
- `slime all` as a goal, and a level file with a mistake is left out of the menu instead of stopping the game.

## Not included

- A level editor on the board, stars, saved progress and unlocking.
- Special effects for swapping two bonuses, except two colour balls.
- Adding new rows in the editor: a new piece also needs a drawing, so it starts in the file.
