# Day 1 plan — core loop

Goal: a playable 60-second match-3 with no bonuses. Covers spec items 1–14.
Every Core step is test-first (xUnit, seeded RNG, drive the simulation with `Tick(dt)`).

## Core model (`Match3.Core`)

```
Board (8x8 grid of Piece?)
Piece        Color (0..4), State, Offset (visual drift from its cell, in cells)
PieceState   Idle | Swapping | Falling | Dying
Simulation   Tick(dt): advance swaps, falls, deaths; then match idle pieces
GameSession  Simulation + Score + TimeLeft (60 s) + IsOver
```

The view only reads `Piece.Offset` / `State` and draws; Core never knows about pixels.

## Steps

| # | Step | Where | Done when |
|---|------|-------|-----------|
| 1 | `Board`, `Piece`, `PieceColor`, `Cell` (row, col) types | Core | compiles |
| 2 | Match finder: all horizontal/vertical runs of 3+ among **idle** pieces | Core | tests: rows, columns, crosses, ignores moving pieces |
| 3 | Move finder: is there any swap that makes a match | Core | tests on hand-made boards |
| 4 | Generator: random fill with no ready matches and ≥1 move; reshuffle for dead boards | Core | tests over 1000 seeds |
| 5 | Swap: `TrySwap(a, b)` only for two idle adjacent pieces; animate over 0.15 s; swap back if no match | Core | tests: adjacent / not adjacent / swap-back |
| 6 | Destroy + gravity: matched pieces go Dying (0.2 s), then removed; pieces above fall, new ones spawn above the board and fall in | Core | tests: column refills, nothing floats, cascades chain |
| 7 | Live input: swaps allowed on idle pieces while others fall (decision 11b) | Core | test: swap during a cascade resolves correctly |
| 8 | Scoring: 10 per piece × cascade multiplier (chain resets when the board is fully idle) | Core | tests |
| 9 | `GameSession`: 60 s timer, hard stop at 0, `IsOver` | Core | tests |
| 10 | Screen system: `IScreen` (Update/Draw), switch screens; Main Menu with Play button | Game | click Play opens game |
| 11 | Shape textures drawn in code (circle, square, triangle, diamond, hexagon in 5 colours) + font (bundled OFL font via FontStashSharp) | Game | board renders |
| 12 | Board view: draw pieces at cell + offset, mouse → cell, selection pulse/glow, click rules (spec 8–10) | Game | can play |
| 13 | HUD: score and time left; Game Over overlay with Ok → Main Menu | Game | full loop playable |
| 14 | Self-check against spec 1–14, update README, tag end of day | — | all items ticked |

## Open details (decide while building, cheap to change)

- Animation speeds (swap 0.15 s, death 0.2 s, fall acceleration) live in one `Timings` class.
- Window 800x900, board centred, HUD on top.
- Font: a free OFL font (e.g. Roboto or Inter) checked into `Assets/Fonts` with its licence. Windows system fonts can't be redistributed.
