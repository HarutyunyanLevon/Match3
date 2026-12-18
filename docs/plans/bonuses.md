# Bonuses plan (spec 15–28, day1)

Built on the rewrite (GameConfig, pieces.csv, layers, Simulation phases + events). Decisions: CLAUDE.md
(Line direction perpendicular, bonus placement, priority Bomb > Line, scoring incl. bonus kills).

## Model

- `pieces.csv` gets an `effect` column (`none`, `line_h`, `line_v`, `bomb`) and rows `line_h`, `line_v`, `bomb`
  (Main layer, matchable, fallable, swappable, colored). `PieceType.Effect` enum.
- Matching: matchable + coloured pieces match by **colour** regardless of type (a Line matches gems of its colour).
- Config: `DestroyerSpeed` (cells/s), `BombDelay` = 0.25, `BombRadius` = 1.
- Bonus firing = the piece is destroyed by a match, a Destroyer or a blast (spec 19, 22, 27, 28).
- Score: points per **destroyed** piece (Destroyed events) × current chain, so bonus kills score too.

## Steps

Status: B1–B5 done (tag `day1-spec`).

| # | Step | Done when |
|---|------|-----------|
| B1 | `Effect` column + 3 rows; match by colour; config values | tests: line matches gems of its colour; loader |
| B2 | Creation: exactly-4 run → Line perpendicular (spec 15–18); 5+ → Bomb (23–24, 26); H×V intersection → Bomb at intersection (25). Placed on the swapped piece in the run, else lowest-then-leftmost; the new bonus is not destroyed. Bomb > Line | tests for each rule |
| B3 | Firing: Line → two Destroyers fly to the edges at DestroyerSpeed, destroying what they pass, triggering bonuses (19–22). Bomb → destroyed, after BombDelay the 3x3 is destroyed, bonuses inside fire (27–28). Destroyers/bomb timers are simulated time; events `Fired`, `Destroyed`. Score from Destroyed | tests by ticking |
| B4 | View: Line = gem shape + stripe in its direction, Bomb = shape + ring; draw Destroyers (animated, spec 21); bomb flash; layout values in `Layout` | build + screenshots |
| B5 | Self-check spec 15–28, README spec table 1–28, CLAUDE.md status, tag `day1-spec` | Levon reviews |
