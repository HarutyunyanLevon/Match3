using Microsoft.Xna.Framework;

namespace Match3.Game;

// Every visual/layout value of the Game project. Gameplay values live in Assets/config.json.
public static class Layout
{
    public const int WindowWidth = 800, WindowHeight = 900;
    public const int HudHeight = 100;
    public const int CellSize = 80, PiecePadding = 8;
    public const int ShapeTextureSize = 64, ShapeSupersample = 4;

    public static readonly Rectangle CenterButton = new((WindowWidth - 200) / 2, 450, 200, 70);
    public static readonly Rectangle OkButton = new((WindowWidth - 200) / 2, 500, 200, 70);

    public const int TitleFont = 96, ButtonFont = 40, HudFont = 36, GameOverFont = 72, FinalScoreFont = 40;
    public static readonly Vector2 TitlePos = new(WindowWidth / 2f, 280);
    public static readonly Vector2 ScorePos = new(WindowWidth / 4f, HudHeight / 2f), TimePos = new(WindowWidth * 3 / 4f, HudHeight / 2f);
    public const int HintFont = 22;
    public static readonly Vector2 HintPos = new(WindowWidth / 2f, 862); // below the board
    public static readonly Vector2 GameOverPos = new(WindowWidth / 2f, 340), FinalScorePos = new(WindowWidth / 2f, 430);

    public static readonly Color Background = new(24, 24, 36);
    public static readonly Color CellLight = new(44, 44, 64), CellDark = new(36, 36, 54), CellSelected = new(90, 90, 130);
    public static readonly Color Button = new(60, 120, 220), ButtonHover = new(90, 170, 255), Text = Color.White, Hint = new(130, 130, 155);
    public const float OverlayAlpha = 0.7f;
    // Indexed by (int)PieceColor; uncoloured pieces use Neutral.
    public static readonly Color[] PieceColors =
        [new(235, 70, 70), new(80, 200, 90), new(70, 140, 240), new(245, 210, 60), new(170, 90, 220)];
    public static readonly Color Neutral = new(160, 120, 80);
    public const int NeutralShape = 1; // square texture

    // Reshuffle text: a dark band across the board with the text centred in it.
    public const int ReshuffleFont = 48, ReshuffleBandHeight = 120;
    public static readonly Color ReshuffleBand = Color.Black * 0.75f;

    public const float PulseSpeed = 10, PulseAmount = 0.1f;
    // Bonus markers (spec 15-28), sizes as a fraction of the piece size.
    public static readonly Color Marker = Color.White, RingInner = new(20, 20, 30);
    public const float StripeLength = 0.8f, StripeWidth = 0.2f, RingOuter = 0.5f, RingInnerSize = 0.3f;
    public const int CircleShape = 0; // circle texture
    // Destroyers and blast, in pixels / seconds.
    public static readonly Color Destroyer = Color.White, Trail = new Color(255, 255, 255) * 0.35f, BlastFlash = new Color(255, 240, 200) * 0.8f;
    public const float DestroyerLength = 40, DestroyerWidth = 12, TrailLength = 120, BlastFlashTime = 0.2f;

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
    public const int PaletteFont = 20, PaletteCaptionY = 12, PaletteBorder = 4, PaletteHintY = 30;
    // Console: a row of filters, the scrolling list fills the rest of the window.
    public const int ConsoleFilterSpacing = 24, ConsoleCheckSpacing = 6;
    public const int ConsoleTokenLength = 3, ConsoleTokenWidth = 28; // a board token is 2 characters and a space
    public const string LogFolder = "logs", LogTimeFormat = "yyyy-MM-dd-HHmmss"; // saved logs, next to the game
    public const float ConsoleWheelScale = 0.5f; // pixels per wheel unit, a notch is 120 units
    public static readonly Color ConsoleBackground = new(14, 14, 22);
    public static readonly Color[] ConsoleColors = [Color.White, new(245, 210, 60), new(255, 100, 100)]; // indexed by (int)LogLevel

    public const float DeathPopScale = 1.2f, DeathPopPart = 0.3f;
}
