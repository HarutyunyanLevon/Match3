# Match3

A 60-second Match-3 game in C# with MonoGame, made as a test task for Game Forest. The game logic is a pure C# library covered by xUnit tests; the MonoGame project only draws, animates and reads input.

The candies, board and buttons are drawn in code: every texture is computed once at startup, the repository has no image assets.

<img src="docs/img/spec-menu.jpg" width="260" alt="Main menu with the Play button"> <img src="docs/img/spec-game.jpg" width="260" alt="A bomb blast and two destroyers on the board"> <img src="docs/img/spec-game-over.jpg" width="260" alt="Game Over with the final score and the Ok button">

## Branches

| Branch | What it is |
|--------|------------|
| `spec-version` | **This branch.** The game as the task describes it: requirements 1–28 and nothing more. Default branch. |
| `extra` | Everything on top: 14 levels with goals, 12 new pieces, effects, sound, a debug window. See its README. |

What `extra` looks like: a level menu with a Time / Moves switch, and the Mix level with new pieces and bonuses.

<img src="docs/img/extra-menu.jpg" width="395" alt="The extra menu: 14 levels, the goal, the Time / Moves switch and its slider"> <img src="docs/img/extra-mix.png" width="395" alt="The Mix level: a colour ball fires beside the cake">

To play it: `git checkout extra`, then build and run as below.

## Build and run

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download). Built and tested on Windows; MonoGame DesktopGL also targets Linux and macOS.

```
git clone https://github.com/HarutyunyanLevon/Match3.git
cd Match3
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

- **Play** on the main menu starts a game of 60 seconds.
- Click a candy to select it (it bounces in a bright frame), then click a candy beside it to swap the two. A swap that makes no line of 3 or more swaps back; a click on a candy that is not beside the selected one drops the selection.
- Lines of 3+ of one colour vanish, the candies above fall, new ones drop in from the top. You can keep swapping candies that stand still while others fall.
- Every destroyed candy gives 10 points; each further match of the same cascade multiplies it (x2, x3, ... up to x10).
- **Exactly 4 in a row** makes a **Line** (white stripes) on the cell you moved; when it is matched or hit, two destroyers fly to the board edges and destroy everything they pass.
- **5 in a row**, or an **L / T** of two lines, makes a **Bomb** (cracked shell with a hot core); 250 ms after it is hit, the 3x3 around it is destroyed.
- Bonuses hit by a destroyer or a blast fire too.
- At 0 seconds the game stops at once and shows **Game Over** with your score; **Ok** returns to the menu.

## Code layout

- `src/Match3.Core`: the rules, no MonoGame.
  - `Simulation`: runs the board in fixed steps (deaths, blasts, destroyers, gravity, falls, swaps, matches). Every piece has a state (idle, swapping, falling, dying) and an animation `Progress`; each tick fills `Events` (`SimEvent.cs`) for the score and the view. `Kill` is the one way a piece is destroyed and fires its bonus.
  - `Matcher` finds runs and possible moves, `Generator` fills a board with no ready matches and at least one move (and reshuffles a board with none).
  - `Board`: 8x8 cells with three layers (`Bottom`, `Main`, `Cover`) for drawing and click hit-testing; this version only fills `Main`.
  - `GameSession`: timer, score and game over.
  - `GameConfig`: every gameplay value, read from `Assets/config.json`. `PieceType`: piece kinds and their behaviour flags, read from `Assets/pieces.csv`.
- `src/Match3.Game`: MonoGame screens (`MenuScreen`, `GameScreen`), input and easing. `Shapes.cs` (candies), `Sprites.cs` (buttons, selection, beam, blast) and `Backdrop.cs` compute their textures at startup; `Squish.cs` makes candies stretch as they fall and squash as they land. `Layout.cs` holds every visual constant.
- `tests/Match3.Tests`: xUnit tests for matching, gravity, swaps, bonuses, scoring, the timer and board generation.

## Tweaking

- `src/Match3.Game/Assets/config.json`: board size, duration, points, timings, speeds, bonus run lengths, bomb delay and radius. Missing keys keep their defaults.
- `src/Match3.Game/Assets/pieces.csv`: one row per piece type, `id,layer,matchable,fallable,swappable,clickable,colored,effect` (flags `1`/`0`, effect `none`, `line_h`, `line_v` or `bomb`).

## Decisions where the spec leaves a choice

- **Line direction**: perpendicular to the match (a horizontal 4 makes a vertical Line).
- **"Moved last" in a cascade**: no piece was moved, so the bonus goes to the crossing of an L / T, else to the lowest, then leftmost cell of the match.
- **L / T versus long lines**: Bomb wins over Line.
- **Start board**: no ready matches and at least one possible move; a board with no moves left is reshuffled.
- **Input during cascades**: allowed for candies that stand still; at 0 seconds everything stops.

## Spec checklist (items 1–28)

| # | Requirement | Where |
|---|-------------|-------|
| 1 | Main Menu with Play | `MenuScreen.cs`, `Match3Game.cs` |
| 2 | Play opens Game Screen | `MenuScreen.cs` |
| 3–4 | 8x8 board, one element per cell | `GameConfig.cs`, `Board.cs`, `Simulation.Gravity` |
| 5 | Five coloured shapes | `PieceColor.cs`, `Shapes.cs` |
| 6 | Random placement (no ready matches, at least one move) | `Generator.cs`, `GeneratorTests` |
| 7 | 3+ in a row disappear, fall, refill from above | `Matcher.cs`, `Simulation.cs`, `MatcherTests`, `SimulationTests` |
| 8–9 | Click selects; the selected piece bounces in a bright outline | `GameScreen.cs`, `Sprites.cs` |
| 10 | Adjacent swap, non-adjacent resets, no match swaps back | `GameScreen.Click`, `Simulation.TrySwap`, `SimulationTests` |
| 11 | All movement animated | `Simulation.cs` (offsets, progress), `GameScreen.cs` (easing) |
| 12 | Score per destroyed element, shown | `GameSession.cs` (from `Killed` events), `GameScreen.cs`, `GameSessionTests` |
| 13 | 60 s timer, shown, hard stop | `GameSession.cs`, `GameSessionTests` |
| 14 | Game Over with Ok → Main Menu | `GameScreen.cs` |
| 15–18 | Exactly 4 → Line on the moved piece's cell, same colour, perpendicular | `Simulation.Bonus`, `SwapCreatesBonusOnTheMovedCell`, `CascadeCreatesBonus` |
| 19–21 | Line fires two Destroyers to the edges, destroying what they pass, animated | `Simulation.Kill` / `Flights`, `Destroyer.cs`, `GameScreen.cs`, `MatchedLineKillsItsLineOverTime` |
| 22 | Destroyer triggers bonuses it passes | `Simulation.Kill`, `DestroyerTriggersBombItPasses` |
| 23–24, 26 | 5+ → Bomb on the moved piece's cell, same colour | `Simulation.Bonus`, `SwapCreatesBonusOnTheMovedCell` |
| 25 | H x V crossing → Bomb at the crossing | `Simulation.Bonus`, `CascadeCreatesBonus` |
| 27 | Bomb: 3x3 destroyed after 250 ms | `Simulation.Blasts`, `GameConfig.BombDelay` / `BombRadius`, `BombBlasts3x3AfterDelay` |
| 28 | Bonuses in the blast fire | `Simulation.Kill`, `BombBlastTriggersLineInside` |
