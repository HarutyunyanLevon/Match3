# Architecture rewrite plan (day1, before bonuses)

Goal: no magic numbers, data-driven piece types, 3 layers per cell, smoother animation.
Gameplay stays exactly spec 1–14; all 28 existing tests keep passing (updated where APIs change).
Decisions behind this: CLAUDE.md "Decisions" (Config, Cell layers, Piece types, Colours, Animation, Simulation structure).

## Target model (`Match3.Core`)

```
GameConfig      record, defaults for every value; loaded from Assets/config.json (System.Text.Json)
                BoardSize, Colors, Duration, PointsPerPiece, SwapTime, DeathTime,
                FallAcceleration, FallMaxSpeed
Layer           Bottom | Main | Cover
PieceType       Id, Layer, Matchable, Fallable, Swappable, Clickable, Colored, Hp
PieceTypes      loads Assets/pieces.csv → Dictionary<string, PieceType>
Piece           Type, Color?, State, Offset, Hp, Progress (0..1 of the current animation), Velocity
Board           Size x Size cells x 3 layers: board[cell, layer]; board[cell] = Main;
                Top(cell) = top-most non-empty layer (for clicks)
Simulation      Tick(dt) = Swaps() → Deaths() → Gravity() → Falls() → Matches(); Events list per tick
GameSession     config + timer + score (from Matched/Destroyed events) + IsOver
```

`pieces.csv` (day1 has one row):

```
id,layer,matchable,fallable,swappable,clickable,colored,hp
gem,Main,1,1,1,1,1,1
```

Game side: `Layout` static class (window, HUD height, cell size, board origin, shape colours).
View draws Bottom → Main → Cover, eases with `Progress`, click → `Board.Top(cell)`.

## Steps

All steps R1–R6 done (tag `rewrite-end`).

| # | Step | Done when |
|---|------|-----------|
| R1 | `GameConfig` + `Assets/config.json` + loader; replace `Timings` and every literal in Core (8, 5, 60, 10, ...) | tests pass with `GameConfig` defaults; a test loads the json |
| R2 | `Layer`, `PieceType`, `pieces.csv` + loader; `Piece` gets `Type`/`Hp`; matching uses type + colour and the `Matchable` flag, gravity `Fallable`, swap `Swappable` | tests pass; loader test |
| R3 | Board with 3 layers, `Top(cell)`; Core only uses Main for gameplay | tests pass; layer/Top test |
| R4 | `Simulation` split into phase methods; per-tick `Events`; score moves to read events; `Piece.Progress` for swap/death; fall accelerates (config) | tests pass; progress + acceleration tests |
| R5 | View: `Layout` constants, draws 3 layers, click hits `Top`, easing (swap ease-in-out, death pop → shrink + fade, accelerating fall) | builds, screenshot looks right |
| R6 | Self-check: no literals left (grep), README/CLAUDE.md updated, tag `rewrite-end` | Levon reviews |

After Levon's review: bonuses (spec 15–28) as new piece types in `pieces.csv`.

## Rules

- Minimal code. No feature beyond the step. Each step: fresh subagent, reads only what it needs, commits.
- Cross-layer rules (cover locking main, etc.) are deferred: build the layers, keep rules minimal.
