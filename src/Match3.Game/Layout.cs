using Match3.Core;
using Microsoft.Xna.Framework;

namespace Match3.Game;

// Every visual/layout value of the Game project. Gameplay values live in Assets/config.json.
public static class Layout
{
    public const int WindowWidth = 800, WindowHeight = 900;
    public const int HudHeight = 116;
    public const int CellSize = 80, PiecePadding = 6;

    public static Rectangle BoardRect(int cells) =>
        new((WindowWidth - cells * CellSize) / 2, HudHeight + (WindowHeight - HudHeight - cells * CellSize) / 2, cells * CellSize, cells * CellSize);

    public static readonly Point ButtonSize = new(200, 70);
    public static readonly Rectangle OkButton = new(new((WindowWidth - ButtonSize.X) / 2, 500), ButtonSize);

    public const int TitleFont = 104, ButtonFont = 40, HudLabelFont = 22, HudFont = 64, GameOverFont = 72, GameOverLongFont = 54, FinalScoreFont = 40;
    public static readonly Vector2 ScorePos = new(WindowWidth / 4f, 24), TimePos = new(WindowWidth * 3 / 4f, 24); // labels
    public const int HudValueDrop = 42; // from the label down to its number
    public static readonly Vector2 GameOverPos = new(WindowWidth / 2f, 340), FinalScorePos = new(WindowWidth / 2f, 430);
    // Bar of the time or moves left, under the numbers. In the last HurryTime seconds or HurryMoves moves it and the number turn red and beat.
    public static readonly Rectangle TimeBar = new(WindowWidth / 2 - 320, 106, 640, 20), TimeFill = new(TimeBar.X + 4, TimeBar.Y + 4, TimeBar.Width - 8, TimeBar.Height - 8);
    public static readonly Color TimeTop = new(130, 236, 255), TimeBottom = new(36, 140, 244), HurryTop = new(255, 130, 120), HurryBottom = new(236, 24, 60), HurryText = new(255, 92, 100);
    // Goals between the bar and the board: an icon, and how many are left or a check mark.
    public const int GoalFont = 34, GoalIcon = 38, GoalStep = 140, GoalCheck = 34, GoalCheckTexture = 2 * GoalCheck;
    public static readonly Color TickTop = new(120, 232, 120), TickBottom = new(24, 160, 84);
    public static readonly Vector2 GoalPos = new(WindowWidth / 2f, 153), GoalIconShift = new(-26, 0), GoalCountShift = new(24, -3); // the middle goal; parts of one goal
    public const float GoalBounce = 0.45f;
    public const int HurryMoves = 5;
    public const float BarSpeed = 12, MoveBeat = 0.5f; // of the way per second; seconds
    public const float HurryTime = 10, HurryPop = 0.18f, HurryFlash = 0.6f;
    public const float CountTime = 0.35f, CountPop = 0.14f; // score
    // Combo text between score and time, from the first colour at x2 to the last at the highest multiplier.
    public const int ComboFont = 84, ComboOutline = 4;
    public static readonly Vector2 ComboPos = new(WindowWidth / 2f, 54);
    public static readonly Color[] ComboColors = [new(255, 236, 150), new(255, 176, 40), new(255, 104, 40), new(255, 50, 90)];
    public const float ComboMinScale = 0.65f, ComboBounce = 0.4f, ComboFadeTime = 0.4f;
    public const float BounceDamping = 11, BounceSpeed = 22; // per second, radians per second

    public const int HintFont = 22;
    public static readonly Vector2 HintPos = new(WindowWidth / 2f, 874); // below the board panel and its shadow

    public static readonly Color Text = Color.White, LabelText = new(255, 200, 240), Hint = new(190, 160, 220);
    public const float TextShadowDrop = 0.08f, TextShadowBlur = 0.05f; // of the font size

    // Backdrop (Backdrop.cs), in pixels.
    public static readonly Color BackgroundTop = new(122, 48, 140), Background = new(44, 28, 96);
    public const int BokehSeed = 7, BokehCount = 20, BokehMin = 30, BokehMax = 130;
    public const float BokehAlpha = 0.05f, BokehSoftness = 0.08f; // softness = part of the radius
    public const float BokehDrift = 60, BokehSpeed = 0.15f; // pixels each way, radians per second
    public static readonly Color Panel = new(52, 26, 92), PanelRim = new(206, 130, 230), CellLight = new(76, 42, 122), CellDark = new(68, 36, 112);
    public const int BoardMargin = 36; // room around the cells for the panel's rim and shadow
    public const int PanelMargin = 9, PanelRimWidth = 3, PanelRadius = 26, CellGap = 3, CellRadius = 14;
    public const float PanelRimAlpha = 0.8f;
    // Soft shadow of candies, panels, buttons and text.
    public static readonly Color Shadow = new(14, 4, 36);
    public const float ShadowAlpha = 0.5f;
    public const int ShadowDrop = 7;

    // Sprites (Sprites.cs), in pixels.
    public const int SoftMargin = 24; // room for a shadow or glow
    public static readonly Color ButtonTop = new(255, 112, 178), ButtonBottom = new(226, 36, 120), ButtonLip = new(150, 14, 84);
    public const int ButtonLipHeight = 4;
    public static readonly Color ButtonIdle = new(225, 225, 225); // dims the button until it is hovered
    public const float ButtonHoverScale = 0.05f, ButtonHoverTime = 0.1f; // a press wobbles like a landing candy (Squish)
    public static readonly Rectangle Dialog = new((WindowWidth - 480) / 2, 270, 480, 340);
    public const float OverlayAlpha = 0.6f;
    public const float DialogTime = 0.35f, DialogDrop = 120, DialogOvershoot = 1.3f; // pops in from this many pixels above; overshoot 1.3 = about 6%
    public const float FadeTime = 0.22f; // each way, between menu and game
    public static readonly Color SelectionGlow = new(255, 110, 220);
    // Level complete: bonus candies pop up on the dialog's top edge, sugar fireworks behind it.
    public static readonly Color WonText = new(255, 226, 120);
    public static readonly (string Type, PieceColor Color, Vector2 At, float Size)[] Crown =
        [("line_h", PieceColor.Blue, new(-96, 2), 84), ("line_v", PieceColor.Green, new(96, 2), 84), ("bomb", PieceColor.Red, new(0, -14), 112)]; // from the middle of the edge
    public const float CrownDelay = 0.15f, FireworkEvery = 0.28f, FireworkTime = 3;

    // Menu, from top to bottom: title, level tiles in centred rows, the level's goal, the Time / Moves switch, its slider, Play.
    // All of it closes in around MenuCenter when there are fewer rows; 15 levels fit.
    public const int MenuPerRow = 5, MenuGap = 12, MenuCenter = 384;
    public static readonly Point MenuTileSize = new(138, 138), SwitchSize = new(280, 50);
    public const int MenuTitleRise = 76, MenuGoalDrop = 28, MenuSwitchDrop = 80, MenuSliderDrop = 136, MenuPlayDrop = 210; // from the edge of the tiles
    public const int MenuNameFont = 22, MenuGoalFont = 28, MenuGoalOutline = 3, SwitchFont = 26, MenuTileRadius = 24;
    public const int MenuIconArea = 92, MenuIconRise = 12, MenuNameDrop = 48, MenuTextMargin = 12; // in a tile
    public const float MenuIconPart = 0.88f; // the rest is the gap between icons
    public const float SwitchTime = 0.12f;
    // The slider: a thin groove like the switch's and a small candy button on it that carries the value. Limits a player can pick.
    public static readonly Point SliderSize = new(420, 40), SliderKnobSize = new(168, 38); // the size takes clicks
    public const int SliderFont = 24, SliderGroove = 22;
    public const float SliderSpeed = 20; // the knob closes this part of the gap per second, so a step or a mode change glides
    public static readonly SliderRange TimeRange = new(30, 180, 10), MovesRange = new(10, 60, 5); // seconds, moves
    public static readonly Color TileOn = new(126, 62, 172), SwitchOff = new(190, 160, 220);

    // Where the i-th of count things is when they fill centred rows, in steps from the middle.
    public static Vector2 Spot(int i, int count, int perRow)
    {
        int row = i / perRow, inRow = Math.Min(perRow, count - row * perRow);
        return new(i % perRow - (inRow - 1) / 2f, row - ((count - 1) / perRow) / 2f);
    }

    private static Rectangle Centered(Vector2 at, Point size) => new((int)at.X - size.X / 2, (int)at.Y - size.Y / 2, size.X, size.Y);
    private static int MenuHalf(int levels) => ((levels - 1) / MenuPerRow + 1) * (MenuTileSize.Y + MenuGap) / 2;
    public static Rectangle MenuTile(int i, int levels) =>
        Centered(new Vector2(WindowWidth / 2f, MenuCenter) + Spot(i, levels, MenuPerRow) * (MenuTileSize + new Point(MenuGap)).ToVector2(), MenuTileSize);
    public static Vector2 TitlePos(int levels) => new(WindowWidth / 2f, MenuCenter - MenuHalf(levels) - MenuTitleRise);
    public static Vector2 MenuGoalPos(int levels) => new(WindowWidth / 2f, MenuCenter + MenuHalf(levels) + MenuGoalDrop);
    public static Rectangle MenuSwitch(int levels) => Centered(new(WindowWidth / 2f, MenuCenter + MenuHalf(levels) + MenuSwitchDrop), SwitchSize);
    public static Rectangle MenuSlider(int levels) => Centered(new(WindowWidth / 2f, MenuCenter + MenuHalf(levels) + MenuSliderDrop), SliderSize);
    // The knob's centre at part 0..1 of the way, and back from the mouse.
    public static Vector2 SliderKnob(Rectangle r, float part) => new(MathHelper.Lerp(r.X + SliderKnobSize.X / 2f, r.Right - SliderKnobSize.X / 2f, part), r.Center.Y);
    public static float SliderPart(Rectangle r, float x) => Math.Clamp((x - SliderKnob(r, 0).X) / (SliderKnob(r, 1).X - SliderKnob(r, 0).X), 0, 1);
    public static Rectangle PlayButton(int levels) => Centered(new(WindowWidth / 2f, MenuCenter + MenuHalf(levels) + MenuPlayDrop), ButtonSize);

    // Menu background: letters hop one after another; candies sink behind them, from far (small, dim, slow) to near.
    public const int TitleOutline = 6, TitleDepth = 5;
    public const float TitleWhiteness = 0.2f, TitleHop = 34, TitleHopEvery = 4, TitleHopDelay = 0.12f, TitleHopSpeed = 7, TitleHopDamping = 2.6f;
    public const int MenuCandies = 22, MenuBonusEvery = 3, MenuCandyMargin = 100; // the margin hides them while they wrap around
    public const float MenuFarSize = 44, MenuNearSize = 120, MenuFarSpeed = 10, MenuNearSpeed = 34, MenuFarAlpha = 0.25f, MenuNearAlpha = 0.7f;
    public const float MenuSway = 18, MenuTurn = 0.35f, MenuSwaySpeed = 0.5f; // pixels, radians, radians per second

    // Indexed by (int)PieceColor; uncoloured pieces use Neutral.
    public static readonly Color[] PieceColors =
        [new(245, 66, 78), new(60, 200, 104), new(48, 146, 246), new(255, 190, 40), new(164, 84, 232)];
    public static readonly Color Neutral = new(160, 120, 80);
    public const int NeutralShape = 1; // square
    public static Color ColorOf(PieceColor? color) => color is { } c ? PieceColors[(int)c] : Neutral;

    // Candy textures (Shapes.cs). Lengths are in candy half-sizes; Reach leaves room for the shadow and halo, Size is 2x what is on screen.
    public const float CandyTextureReach = 1.5f;
    public const int CandyTextureSize = (int)(2 * (CellSize - 2 * PiecePadding) * CandyTextureReach);
    public const float CandyShadowAlpha = 0.38f, CandyShadowDrop = 0.15f;
    // Bonus candies (spec 15-28): halo in the candy's colour, Line stripes, Bomb core.
    public const float HaloAlpha = 0.75f, HaloWidth = 0.2f, HaloWhiteness = 0.25f;
    public static readonly Color Stripe = new(255, 252, 244), Ember = new(255, 120, 30), Core = new(255, 250, 200);

    // Pieces that are no candies (Blocks.cs), and the shards they break into.
    public static readonly Color IceDeep = new(96, 184, 255), IceFrost = new(226, 246, 255);
    public static readonly Color Wood = new(226, 152, 84), WoodDark = new(104, 50, 34), Nail = new(255, 226, 150);
    public static readonly Color JellyTop = new(255, 150, 212), JellyBottom = new(232, 40, 138);
    public static readonly Color StoneLight = new(206, 210, 226), StoneDark = new(70, 70, 98);
    public static readonly Color SlimeLight = new(196, 244, 60), SlimeDark = new(40, 112, 24);
    public static readonly Color CherryLight = new(250, 40, 70), CherryDark = new(96, 0, 30), Leaf = new(120, 214, 84), LeafDark = new(28, 104, 52);
    public static readonly Color BallDark = new(18, 10, 40), BallLight = new(150, 126, 210);
    public static readonly Color BugDark = new(70, 32, 40), BugLight = new(255, 214, 120), BucketDark = new(120, 124, 160), BucketLight = new(250, 250, 255);
    public static readonly Color Icing = new(255, 248, 240), IcingPink = new(255, 120, 176), Sponge = new(250, 206, 122), Jam = new(220, 36, 84), Plate = new(214, 206, 240);
    public const int CakeSlices = 8, CakeTextureSize = 300; // one slice less for each 1 / CakeSlices of its hp; a cake is drawn two cells wide
    public static readonly Color WaferLight = new(255, 208, 132), WaferDark = new(158, 84, 36);
    public const float WaferLong = (2 * CellSize - 2 * PiecePadding) / (float)(CellSize - 2 * PiecePadding); // half its length, in candy half-sizes
    public static readonly Color[] Rainbow = [PieceColors[0], PieceColors[3], PieceColors[1], PieceColors[2], PieceColors[4]]; // a chameleon's rim
    public static readonly Dictionary<string, Color[]> ShardColors = new()
    {
        ["ice"] = [IceDeep, IceFrost, Color.White], ["box"] = [Wood, WoodDark, Nail], ["jelly"] = [JellyBottom, JellyTop], ["stone"] = [StoneLight, StoneDark, new(140, 142, 164)],
        ["slime"] = [SlimeLight, SlimeDark, new(130, 206, 40)], ["cherry"] = [CherryLight, CherryDark, Leaf], ["color_ball"] = [Color.White, .. Rainbow],
        ["cake"] = [Sponge, Icing, IcingPink, Jam], ["wafer"] = [WaferLight, WaferDark, IcingPink],
    };
    public const int CrackStages = 3;
    public const float JellyWobble = 0.035f, JellySpeed = 3; // radians per second
    public const float SlimeWobble = 0.05f, SlimeSpeed = 4.2f;
    public const float OozeTime = 0.45f, OozeStretch = 0.5f; // a new slime flows out of the one beside it
    public const float DropHop = 420, DropFall = 2100, DropScale = 1.2f; // a collected piece hops and falls off the screen: pixels/s, pixels/s^2
    // A chameleon shines up in the last seconds before it changes, or steadily if it does so after the next move.
    public const float WarnTime = 1, WarnByMoves = 0.45f, WarnSpeed = 14;
    // A fired butterfly: flaps its wings to FlapNarrow of their width, sways, leans into its way and leaves sugar behind.
    public const float FlySize = 1.2f, FlapSpeed = 26, FlapNarrow = 0.35f, FlySway = 9, FlySwaySpeed = 9, FlyLean = 0.4f, FlyGlowSize = 130, FlyDustRate = 70, FlyDustSpeed = 60;
    public const float SplashTime = 0.35f, SplashSize = 330; // paint
    public const float ZapTime = 0.22f; // a colour ball's beam to one candy
    public const int ChipCount = 9; // a hit that does not destroy

    // The look of a piece without a drawing: a tile with its symbol. Covers let the candy show through.
    public const int TileRadius = 14, TileFont = 40;
    public const float CoverTileAlpha = 0.5f;

    // Reshuffle text: a dark band across the board with the text centred in it.
    public const int ReshuffleFont = 48, ReshuffleBandHeight = 120;
    public static readonly Color ReshuffleBand = Shadow * 0.8f;

    public const float PulseSpeed = 10, PulseAmount = 0.1f;
    // Effects (BoardView.cs, Sprites.cs, Particles.cs), in pixels / seconds. The blast uses the bomb's Ember and Core colours.
    public const int GlowTextureSize = 128, StreakLength = 256, RingTextureSize = 320, GrainTextureSize = 32;
    public const float RingRadius = 0.8f; // inside its texture
    public const float MatchFlashSize = 170, MatchFlashTime = 0.22f, MatchFlashAlpha = 0.8f;
    public const float TrailLength = 240, BeamWidth = 100, BeamCoreWidth = 34, BeamHead = 120, BeamCoreHead = 48; // the trail glows 0.15 s at DestroyerSpeed
    public const float BeamFlashSize = 190, BeamFlashTime = 0.2f;
    public const float SwellScale = 1.25f, SwellGlowSize = 200;
    public const float BlastTime = 0.35f, BlastFlashSize = 330, BlastFlashTime = 0.25f, BlastCoreSize = 170, BlastCoreTime = 0.2f;
    public const float ShakeSize = 4, ShakeTime = 0.2f, ShakeSpeed = 110, ShakeTurn = 9; // speeds in radians per second
    public const float HeatSpeed = 4, HeatAmount = 0.45f; // pulse of a bomb's core
    public const float GlintTime = 2.2f, GlintSweep = 0.4f, GlintAlpha = 0.6f; // every GlintTime, for this part of it
    public const int GlintWidth = 64, GlintSlice = 4; // in texture pixels
    // Sugar particles.
    public const int MaxParticles = 900, EffectSeed = 5;
    public const int BurstCount = 12, BlastCount = 36;
    public const float BurstSpeed = 430, BlastSpeed = 620, SparkSpeed = 130, SparkRate = 90; // sparks per second of each beam
    public const float GrainGravity = 750, GrainMinSize = 9, GrainMaxSize = 22, GrainMinLife = 0.3f, GrainMaxLife = 0.6f, GrainMaxSpin = 12;
    public static readonly Color BlastGlow = new(255, 160, 40);
    public static readonly Color[] BlastColors = [Ember, Core, new(255, 190, 40), new(255, 90, 90), new(255, 130, 200)];

    // Floating points (FloatingPoints.cs).
    public const int PointsFont = 48, PointsOutline = 3, MaxPoints = 16;
    public const float PointsLife = 0.9f, PointsMergeTime = 0.15f, PointsRise = 44, PointsBounce = 0.6f, PointsWhiteness = 0.6f;
    public static readonly Vector2 PointsGap = new(1.5f, 0.65f); // cells between two numbers
    public static readonly Color HitPoints = Core; // blasts and destroyers

    // Squish (Squish.cs), as a part of the candy's height; seconds.
    public const float FallStretch = 0.08f, LandSquash = 0.12f, SwapStretch = 0.05f, WobbleTime = 0.25f;

    // Debug window (F1): the game shrinks to the top left, the panel is right of it, the console goes below.
    public const int DebugWindowWidth = 1200;
    public static readonly Rectangle GameView = new(0, 0, WindowWidth, WindowHeight), DebugGameView = new(0, 0, WindowWidth * 2 / 3, WindowHeight * 2 / 3);
    public const int DebugMargin = 20, DebugSpacing = 10, DebugSeedWidth = 160, DebugButtonPadding = 6, DebugPanelTop = 62; // below the tabs
    public const int DebugPanelWidth = DebugWindowWidth - 2 * DebugMargin - WindowWidth * 2 / 3;
    public const int DebugInfoSpacing = 30; // between the keys and what they do
    // Keys 1-8 pick a speed by its place here.
    public static readonly (string Text, float Scale)[] DebugSpeeds =
        [("1", 1), ("1/2", 1 / 2f), ("1/3", 1 / 3f), ("1/4", 1 / 4f), ("5/4", 5 / 4f), ("6/4", 6 / 4f), ("7/4", 7 / 4f), ("8/4", 8 / 4f)];
    public const float DebugStepTime = 1 / 60f, FpsRefreshTime = 1; // seconds
    // Piece palette: rows of square slots, a row label on the left and the type id under each type.
    public const int PaletteTop = 152, PaletteLabelWidth = 64, PaletteSlot = 52, PaletteStep = 70, PaletteRowHeight = 78, PalettePerRow = 8;
    public const int PaletteLabelFont = 16, PaletteFont = 14, PaletteCaptionY = 10, PaletteCaptionWidth = PaletteStep - 4, PaletteBorder = 4;
    // Pieces tab: the form fills columns of FormRows rows. FormTop is below the tab's buttons and two rows of the palette.
    public const int FormTop = 250, FormRows = 8, FormRowHeight = 28, FormLabelWidth = 118, FormFieldWidth = 80;
    public const float DisabledAlpha = 0.35f, BackTabAlpha = 0.6f;
    public static readonly Color BadField = new(150, 30, 40);
    // Console: a row of filters, the scrolling list fills the rest of the window.
    public const int ConsoleFilterSpacing = 24, ConsoleCheckSpacing = 6;
    public const int ConsoleTokenLength = 3, ConsoleTokenWidth = 28; // a board token is 2 characters and a space
    public const string LogFolder = "logs", LogTimeFormat = "yyyy-MM-dd-HHmmss"; // saved logs, next to the game
    public const float ConsoleWheelScale = 0.5f; // pixels per wheel unit, a notch is 120 units
    public static readonly Color ConsoleBackground = new(14, 14, 22);
    public static readonly Color[] ConsoleColors = [Color.White, new(245, 210, 60), new(255, 100, 100)]; // indexed by (int)LogLevel

    public const float DeathPopScale = 1.2f, DeathPopPart = 0.3f;
}
