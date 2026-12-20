using Match3.Core;
using Microsoft.Xna.Framework;

namespace Match3.Game;

// Every visual/layout value of the Game project. Gameplay values live in Assets/config.json.
public static class Layout
{
    public const int WindowWidth = 800, WindowHeight = 900;
    public const int HudHeight = 100;
    public const int CellSize = 80, PiecePadding = 6;

    public static Rectangle BoardRect(int cells) =>
        new((WindowWidth - cells * CellSize) / 2, HudHeight + (WindowHeight - HudHeight - cells * CellSize) / 2, cells * CellSize, cells * CellSize);

    public static readonly Rectangle CenterButton = new((WindowWidth - 200) / 2, 450, 200, 70);
    public static readonly Rectangle OkButton = new((WindowWidth - 200) / 2, 500, 200, 70);

    public const int TitleFont = 120, ButtonFont = 40, HudLabelFont = 22, HudFont = 64, GameOverFont = 72, GameOverLongFont = 54, FinalScoreFont = 40;
    public static readonly Vector2 TitlePos = new(WindowWidth / 2f, 280);
    public static readonly Vector2 ScorePos = new(WindowWidth / 4f, 34), TimePos = new(WindowWidth * 3 / 4f, 34); // labels
    public const int HudValueDrop = 44; // from the label down to its number
    public static readonly Vector2 GameOverPos = new(WindowWidth / 2f, 340), FinalScorePos = new(WindowWidth / 2f, 430);
    // Timer bar, under the numbers. In the last HurryTime seconds it and the time turn red and beat.
    public static readonly Rectangle TimeBar = new(WindowWidth / 2 - 320, 125, 640, 20), TimeFill = new(TimeBar.X + 4, TimeBar.Y + 4, TimeBar.Width - 8, TimeBar.Height - 8);
    public static readonly Color TimeTop = new(130, 236, 255), TimeBottom = new(36, 140, 244), HurryTop = new(255, 130, 120), HurryBottom = new(236, 24, 60), HurryText = new(255, 92, 100);
    public const int GoalFont = 20;
    public static readonly Vector2 GoalPos = new(WindowWidth / 2f, 158); // between the bar and the board
    public const float HurryTime = 10, HurryPop = 0.18f, HurryFlash = 0.6f;
    public const float CountTime = 0.35f, CountPop = 0.14f; // score
    // Combo text between score and time, from the first colour at x2 to the last at the highest multiplier.
    public const int ComboFont = 84, ComboOutline = 4;
    public static readonly Vector2 ComboPos = new(WindowWidth / 2f, 62);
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

    // Menu: letters hop one after another; candies sink behind them, from far (small, dim, slow) to near.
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
    public const int DebugMargin = 20, DebugSpacing = 10, DebugSeedWidth = 160, DebugButtonPadding = 6;
    public const int DebugInfoSpacing = 30; // between the keys and what they do
    // Keys 1-8 pick a speed by its place here.
    public static readonly (string Text, float Scale)[] DebugSpeeds =
        [("1", 1), ("1/2", 1 / 2f), ("1/3", 1 / 3f), ("1/4", 1 / 4f), ("5/4", 5 / 4f), ("6/4", 6 / 4f), ("7/4", 7 / 4f), ("8/4", 8 / 4f)];
    public const float DebugStepTime = 1 / 60f, FpsRefreshTime = 1; // seconds
    // Piece palette: rows of square slots, a row label on the left and the type id under each type.
    public const int PaletteTop = 130, PaletteLabelWidth = 90, PaletteSlot = 64, PaletteRowHeight = 100, PalettePerRow = 7;
    public const int PaletteFont = 20, PaletteCaptionY = 12, PaletteBorder = 4;
    // Console: a row of filters, the scrolling list fills the rest of the window.
    public const int ConsoleFilterSpacing = 24, ConsoleCheckSpacing = 6;
    public const int ConsoleTokenLength = 3, ConsoleTokenWidth = 28; // a board token is 2 characters and a space
    public const string LogFolder = "logs", LogTimeFormat = "yyyy-MM-dd-HHmmss"; // saved logs, next to the game
    public const float ConsoleWheelScale = 0.5f; // pixels per wheel unit, a notch is 120 units
    public static readonly Color ConsoleBackground = new(14, 14, 22);
    public static readonly Color[] ConsoleColors = [Color.White, new(245, 210, 60), new(255, 100, 100)]; // indexed by (int)LogLevel

    public const float DeathPopScale = 1.2f, DeathPopPart = 0.3f;
}
