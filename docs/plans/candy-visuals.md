# Candy visuals, effects and sound plan

Status: approved by Levon 2026-12-20, bomb B. Done 2026-12-20.

![Look, bomb ideas and squish](img/candy.jpg)

## Decisions (Levon, 2026-12-20)

1. **Look**: sugar gummies on a dark berry "dusk" board.
2. **Art**: drawn in code by us. No SpriteCook, no image files.
3. **Line**: striped sugar candy; the stripes point the way it fires.
4. **Bomb**: **B in the picture**: a cracked sugar shell around a hot core.
5. **Squish**: candies are a little squishy when falling and landing, less when swapping.
6. **Effects**: punchy.
7. **Sound**: yes, on `extra`.
8. **`spec-version`**: a light version. `extra` gets everything.
9. **Extra ideas, all wanted**: special bonus gems, growing combo text, timer bar, score that counts up, livelier menu, screen fades.

## What each branch gets

| | `spec-version` | `extra` |
|---|---|---|
| Sugar gummies, striped Line, new Bomb | yes | yes, plus a moving glint on Lines and a pulsing bomb core |
| Dusk background, board panel, buttons | yes | yes, with slow drifting lights |
| Squish | yes | yes |
| Match | pop and shrink, as now | pop, sugar burst in the candy's colour, floating points |
| Destroyers | candy-coloured beam | glowing beam with sparks |
| Bomb blast | soft round flash | core swells for the 250 ms, then shockwave, sugar shards, small shake |
| HUD | restyled score and time | plus counting score, timer bar, combo text |
| Menu and Game Over | restyled | plus drifting candies and fades |
| Sound | no | yes |

## How it looks and moves

- **Bomb (B)**: the sugar shell is cracked around a hot core. The core pulses slowly. When it fires, the cracks flare and the candy swells for the existing 250 ms, then bursts.
- **Squish**: falling stretches a candy up to 8% by its speed. Landing squashes it about 12%, then it wobbles back in about 0.25 s with its bottom edge staying on the floor. Swapping squashes it about 5% along its path. The landing in the picture is stronger than this, so that it shows in a still.
- **Selected candy** (spec 9): bright outline and a soft bounce.
- **Combo text**: "x2", "x3", ... grows with the multiplier up to its cap.
- **Timer bar**: under the HUD, next to the number. Turns red and pulses in the last 10 s.
- **Shake**: at most 4 px and 0.2 s, drawing only, so clicks still land on the right cell.
- **Sounds**: swap, failed swap, pop (higher with each combo step), beam, bomb, button, last-seconds tick, game over. `M` mutes.

## How it is built

- **Textures**: `Shapes.cs` bakes each candy once at startup from its distance field: 5 colours x plain, Line H, Line V, Bomb. The mockup already uses this code.
- **Glow**: soft textures drawn with additive blending. No shaders, because we have no content pipeline.
- **Squish and effects** live in the view and read the simulation's state and events, in game time. Debug pause and slow motion keep working.
- **Core**: rules and timings do not change. One addition on `extra`: `Killed` also carries the candy's colour, so the burst matches.
- **Sounds**: made in code at startup. No files, no licences.
- **Merging**: `spec-version` draws inside `GameScreen`, `extra` in `BoardView`. Shared drawing goes in separate files, so only the call sites can conflict.

## Steps (one commit each)

On `spec-version`:
1. Candy textures with Line and Bomb looks.
2. Background, board panel, cells, buttons, selection, beam and flash colours.
3. Squish, with a test for its curve (starts and ends at rest, stays within limits).

On `extra`:

4. Merge `spec-version`, connect it to `BoardView` and the debug palette.
5. Glow, sugar bursts, beams, bomb blast and shake.
6. Floating points, combo text, score count-up, timer bar.
7. Menu, Game Over and fades.
8. Sound and mute.
9. Self-check and docs: README, CLAUDE.md.

## Checks

- All tests pass on both branches after each step.
- Screenshots of every state on both branches: rest, fall, land, swap, beam, blast, menu, Game Over, debug window.
- Startup and frame time measured before and after; the game must hold 60 fps during a "destroy all".
- Spec items 1–28 gone through again on both branches, mainly 5 (shapes), 9 (selection), 11 and 21 (animated), 27 (250 ms).

## Result

All 9 steps are built. Measured on an RTX 4080 SUPER with 16 threads:

| | Before (`4d58fa5`) | `extra` now |
|---|---|---|
| Frame, uncapped Release, average | 0.20 ms | 0.24 ms |
| Slowest frame, with a "destroy all" every 4 s | 13.8 ms | 4.5 ms |
| Start to first menu frame, Release / Debug | 0.43 / 0.43 s | 0.67 / 0.74 s |

- The first version started in 0.94 / 1.0 s. One sample per texture pixel and no tiered JIT brought that down; the look did not change.
- Whole games played through the real screens by a script last 60.0 s from the end of the fade to Game Over.
- The layout fits boards up to 8x8; a larger `BoardSize` covers the timer bar.

## Left out

Music, a settings screen, image assets, shaders.
