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

    public const int TitleFont = 120, ButtonFont = 40, HudLabelFont = 22, HudFont = 64, GameOverFont = 72, FinalScoreFont = 40;
    public static readonly Vector2 TitlePos = new(WindowWidth / 2f, 280);
    public static readonly Vector2 ScorePos = new(WindowWidth / 4f, 34), TimePos = new(WindowWidth * 3 / 4f, 34); // labels
    public const int HudValueDrop = 44; // from the label down to its number
    public static readonly Vector2 GameOverPos = new(WindowWidth / 2f, 340), FinalScorePos = new(WindowWidth / 2f, 430);

    public static readonly Color Text = Color.White, LabelText = new(255, 200, 240);
    public const float TextShadowDrop = 0.08f, TextShadowBlur = 0.05f; // of the font size

    // Backdrop (Backdrop.cs), in pixels.
    public static readonly Color BackgroundTop = new(122, 48, 140), Background = new(44, 28, 96);
    public const int BokehSeed = 7, BokehCount = 20, BokehMin = 30, BokehMax = 130;
    public const float BokehAlpha = 0.05f;
    public static readonly Color Panel = new(52, 26, 92), PanelRim = new(206, 130, 230), CellLight = new(76, 42, 122), CellDark = new(68, 36, 112);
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
    public static readonly Rectangle Dialog = new((WindowWidth - 480) / 2, 270, 480, 340);
    public const float OverlayAlpha = 0.6f;
    public static readonly Color SelectionGlow = new(255, 110, 220);

    // Indexed by (int)PieceColor; uncoloured pieces use Neutral.
    public static readonly Color[] PieceColors =
        [new(245, 66, 78), new(60, 200, 104), new(48, 146, 246), new(255, 190, 40), new(164, 84, 232)];
    public static readonly Color Neutral = new(160, 120, 80);
    public const int NeutralShape = 1; // square

    // Candy textures (Shapes.cs). Lengths are in candy half-sizes; Reach leaves room for the shadow and halo, Size is 2x what is on screen.
    public const float CandyTextureReach = 1.5f;
    public const int CandyTextureSize = (int)(2 * (CellSize - 2 * PiecePadding) * CandyTextureReach), CandySupersample = 2;
    public const float CandyShadowAlpha = 0.38f, CandyShadowDrop = 0.15f;
    // Bonus candies (spec 15-28): halo in the candy's colour, Line stripes, Bomb core.
    public const float HaloAlpha = 0.75f, HaloWidth = 0.2f, HaloWhiteness = 0.25f;
    public static readonly Color Stripe = new(255, 252, 244), Ember = new(255, 120, 30), Core = new(255, 250, 200);

    public const float PulseSpeed = 10, PulseAmount = 0.1f;
    // Destroyers and blast, in pixels / seconds. The blast uses the bomb's Ember and Core colours.
    public static readonly Color BeamGlow = new(120, 205, 255), BeamEdge = new(255, 130, 220);
    public const int TrailLength = 140, BeamReach = 32, BlastTextureSize = 300;
    public const float BlastRing = 0.8f, BlastFlashTime = 0.2f; // ring radius inside its texture

    // Squish (Squish.cs), as a part of the candy's height; seconds.
    public const float FallStretch = 0.08f, LandSquash = 0.12f, SwapStretch = 0.05f, WobbleTime = 0.25f;

    public const float DeathPopScale = 1.2f, DeathPopPart = 0.3f;
}
