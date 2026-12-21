# Match3 — Game Forest test task

Test task for a programmer position at Game Forest: a Match-3 game in **C#**.
Deadline: **7 days**. Any third-party library or framework is allowed **except Unity and Godot**.

Status: `spec-version` complete: spec 1–28 on the rewritten architecture. Architecture and tech stack are decided in grilling sessions with Levon; record decisions in the "Decisions" section below.

On `extra`: debug window (F1, `docs/plans/debug-window.md`); falling fix, refactor, board generation and animated reshuffle (`docs/plans/falling-refactor.md`); candy visuals, effects and sound (`docs/plans/candy-visuals.md`); 14 levels with goals, Time / Moves, 12 new pieces and an editor for them (`docs/plans/mechanics.md`). All done. The plan docs were removed from the repo on 2026-12-21 for the hand-off; they are in git history.

## Environment

- Windows 11, .NET SDKs installed: 9.0, 10.0.
- Git repo, GitHub remote `origin` (HarutyunyanLevon/Match3). New work goes on `extra`.
- Solution: `Match3.slnx` → `src/Match3.Core`, `src/Match3.Game` (MonoGame.Framework.DesktopGL 3.8.6.1, FontStashSharp.MonoGame 1.6.2, Myra 1.6.8 for the debug window, raw assets in `Assets/`), `tests/Match3.Tests` (xUnit).
- Build/test: `dotnet build`, `dotnet test`. Run: `dotnet run --project src/Match3.Game`.

## Branch plan

| Branch | Meaning |
|--------|---------|
| `spec-version` | Spec only: **every requirement below met** (1–28). Baseline submission and default branch, frozen except for bug fixes. Was `day1`. Tag `day1-end` = first cut (spec 1–14, old architecture). |
| `extra` | All extras, on top of `spec-version`; bug fixes are merged in from it. Replaces the planned `day2` … `day7`. |

Rule (changed 2026-12-20): extras may change the spec's behaviour on `extra`. The Classic level keeps the spec rules.

## Requirements (the spec, translated)

### Screens and flow
1. On launch: **Main Menu** with a single **Play** button.
2. Play opens the **Game Screen**.
13. Player has **60 seconds**. Remaining time is visible on the Game Screen. When it runs out the game ends.
14. On game end: **"Game Over"** message with a single **Ok** button → back to Main Menu.

### Board
3. Field is **8x8** square cells.
4. Exactly one element per cell.
5. **Five** element types: differently coloured geometric shapes (squares, circles, ...).
6. Elements are placed randomly.
7. Any 3+ in a row (horizontal or vertical) disappear. Elements above fall into the gaps; where nothing is above, new elements just appear.

### Input
8. Mouse click selects any element.
9. Selected element is visually distinct (spins, bounces, changes colour, glows, ...).
10. Second click selects another element:
    - adjacent horizontally/vertically → the two swap;
    - not adjacent → selection resets;
    - if the swap causes no element to disappear → they swap back.
11. **All element movements are animated.**

### Score
12. Points for every destroyed element. Score is visible on the Game Screen.

### Line bonus
15. A match of **exactly 4** in a row creates a **Line** bonus.
16. It appears in place of one of the matched elements: **the one that was moved last**.
17. Same colour as the matched elements.
18. Direction is either vertical or horizontal.
19. When a Line takes part in a match it fires: the element is destroyed and two **Destroyers** fly out in opposite directions (along its direction), each flying straight to the board edge.
20. Every element a Destroyer passes over is destroyed.
21. **Destroyer movement is animated.**
22. A Destroyer passing over another bonus triggers that bonus.

### Bomb bonus
23. A match of **5 or more** in a row creates a **Bomb**.
24. It appears in place of the element **that was moved last**.
25. An intersection of a horizontal and a vertical match (3+ each) creates a **Bomb at the intersection**.
26. Same colour as the matched elements.
27. When a Bomb takes part in a match it fires: the element is destroyed, then **after 250 ms** everything in the **3x3** square centred on it is destroyed.
28. Any other bonus inside the blast area is triggered.

### Spec ambiguities (all resolved, see Decisions)
- Line direction → perpendicular to the match.
- "Moved last" in cascades → intersection, else lowest-then-leftmost cell.
- Points → 10 per destroyed element, bonus kills included, cascade multiplier.
- Initial board → no ready matches, at least one move (`MinMoves` = 5 on `extra`); reshuffle when no moves.
- Input during cascades → allowed for idle pieces; hard stop at 0 s.
- L/T vs 4/5 lines → Bomb > Line (> Butterfly from a 2x2 square, `extra`, not in Classic).

## Decisions

- **spec-version scope** (was `day1`, changed 2026-12-18): the full spec, all 28 items. Order: spec 1–14 (done, tag `day1-end`) → architecture rewrite (`docs/plans/rewrite.md`, Levon reviews it) → bonuses 15–28.
- **extra**: extras only; a complete, polished match-3 by the deadline. First extra: the debug window (`docs/plans/debug-window.md`).
- **Delivery**: GitHub repo link given to the interviewer.
- **extra direction**: stay arcade (60 s mode), go deep on polish: bonus+bonus combos, juice, sound, high scores, modes, plus more piece types.
- **Visuals** (2026-12-20): sugar candies on a dusk board, a little squishy when they fall, land or swap. All drawn in code and baked to textures once at startup; no image assets. `extra` adds particles, glow, combo text, timer bar and fades (`docs/plans/candy-visuals.md`).
- **Tests**: xUnit tests for the logic layer (matching, gravity, bonus creation/triggering) from day1.
- **Line direction**: perpendicular to the match (horizontal 4 → vertical Line, and vice versa).
- **Board start**: no ready matches and at least one possible move (`extra`: at least `MinMoves`, planted). On a level's layout: as many as fit, at least one. Reshuffle when no moves are left; if that cannot make one, the level ends with "No moves left".
- **Input during cascades**: allowed (pieces that are idle can be swapped while others fall), hard stop at 0 s. Levon wants this "if it's easy": fallback is input lock + finish cascade, then Game Over.
- **Scoring**: 10 points per destroyed element (bonus kills included), cascade multiplier x2, x3, ... up to x10 (`MaxMultiplier`, 2026-12-20).
- **Bonus placement in cascades** (default, not grilled): no "moved last" element, so the bonus goes to the lowest-then-leftmost cell of the match; for L/T the intersection gets a Bomb. Priority: 5-line/intersection Bomb > 4-line Line > 2x2 Butterfly (`extra`). Only a matched cell whose candy died can hold it.
- **Framework**: MonoGame.
- **Engine model**: time-based simulation. Board ticks with a fixed timestep (`extra`: `StepsPerSecond` = 240, so slow motion stays smooth); every piece has a state (idle, swapping, falling, dying). Idle pieces stay swappable during cascades. Destroyer flight and the 250 ms Bomb delay are simulated time. Tests drive it by ticking.
- **Solution layout**: `Match3.Core` (pure logic, no MonoGame reference) + `Match3.Game` (MonoGame) + `Match3.Tests` (xUnit).
- **.NET**: .NET 10; ship a self-contained publish build.
- **Matching**: checked every tick among idle pieces only; a piece joins matches the moment it lands.
- **Screens/UI**: small hand-rolled screen system (Menu, Game, Game Over overlay); UI library only on `extra`, C# only (no native ImGui): Myra, for the debug window.
- **Randomness**: one seeded RNG injected into Core.
- **Assets**: no MGCB content pipeline. The font (TTF), `config.json`, `pieces.csv` and `Levels/*.txt` are copied to the output; text via FontStashSharp. No PNG or WAV: textures and sounds are made in code at startup. No music.
- **GitHub layout**: only two branches, no `main`: `spec-version` (default) is the spec-only game, `extra` is built on top. README explains branches and build/run.
- **Config**: gameplay values (scoring, timings, speeds, colour count, drops) in `Assets/config.json` → `GameConfig` record with defaults, injected into Core; on `extra` goals and what falls in are per level (`Assets/Levels` → `Level`), time and moves are the player's choice on a menu slider (base 60 s / 30 moves, `Duration` / `Moves`); layout/visual values (window, cell size, HUD, colours) as named C# constants in Game. No magic numbers.
- **Cell layers**: each cell has 3 layers: Bottom, Main, Cover. Layers are for drawing and click hit-testing: a click hits only the top-most non-empty layer, never passes through. Gameplay then asks that piece's behaviours. `spec-version` only fills Main. On `extra` a `can_block` cover holds its cell, a hit takes 1 hp from the top layer the cause can damage, and a Main piece that dies hits what is under it. A piece larger than one cell sits in all its cells.
- **Piece types**: data-driven. `Assets/pieces.csv`, one row per type with behaviour columns → `PieceType` (columns: `docs/plans/mechanics.md`). A piece = `{ Type, Color?, State, Offset, Hp, Progress }`. Core asks the table, never a piece's name, except `gem` and what matches and drops create.
- **Colours**: one `gem` type with a colour property; matchable coloured pieces match by colour regardless of type (so a Line matches gems of its colour). Bonuses carry a colour too.
- **Animation**: Core exposes per-piece animation progress (0..1); the view applies easing (swap ease-in-out, dying pop then shrink+fade, accelerating fall). Values from config.
- **Simulation structure**: `Simulation` runs the phases and owns events, chain and `Kill`; on `extra` the work is split into `Falling`, `Swaps`, `Bonuses`, `Reshuffler` and `Actors`, damage goes through `Hit`, and `GameSession` owns goals, time or moves, won or lost. Per-tick event list (Matched, Destroyed, Landed, ...); score/sound read events.
- **Working style**: plan doc first, Levon approves it, then one step at a time (fresh subagent each), commit per step, keep code minimal.
- **Git flow** (changed 2026-12-19): `spec-version` → merged into `extra`. Never the other way.
- **Falling, refactor, generation, reshuffle** (2026-12-19, plan `docs/plans/falling-refactor.md`; built): columns fall as stacks (later: row by row, with slides); bombs and destroyers hit the piece drawn in the cell; boards are built without retries with at least `MinMoves` moves; a reshuffle moves the same pieces, shows "No moves, reshuffling", and stops the timer (agreed exception to the 60 s rule, `extra` only). Falling and hit fixes go to `spec-version` first.
- **New mechanics and levels** (2026-12-20, plan `docs/plans/mechanics.md`; built): 12 new pieces, diagonal fall, 2x2 squares and drops, 14 levels (Classic, one per piece, Mix) with goals, time or moves switch, behaviours in `pieces.csv` with an editor tab in the debug window. Goals are tuned (2026-12-21) for the base 60 s / 30 moves so that a greedy simulated player who swaps every 2.5–3.5 s wins 85–90% with time; with moves he wins 95–100%, as one count serves both modes. Time and moves come from a menu slider, not the level.

## Working rules

- Keep game logic (board, matching, gravity, bonuses) independent from rendering so it can be unit-tested.
- Each requirement above should be traceable to code/tests by its number.
