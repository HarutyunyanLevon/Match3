using Microsoft.Xna.Framework;

namespace Match3.Game;

// Every visual/layout value of the Game project. Gameplay values live in Assets/config.json.
public static class Layout
{
    public const int WindowWidth = 800, WindowHeight = 900;
    public const int HudHeight = 100;
    public const int CellSize = 80, PiecePadding = 6;

    public static readonly Rectangle CenterButton = new((WindowWidth - 200) / 2, 450, 200, 70);
    public static readonly Rectangle OkButton = new((WindowWidth - 200) / 2, 500, 200, 70);

    public const int TitleFont = 96, ButtonFont = 40, HudFont = 36, GameOverFont = 72, FinalScoreFont = 40;
    public static readonly Vector2 TitlePos = new(WindowWidth / 2f, 280);
    public static readonly Vector2 ScorePos = new(WindowWidth / 4f, HudHeight / 2f), TimePos = new(WindowWidth * 3 / 4f, HudHeight / 2f);
    public static readonly Vector2 GameOverPos = new(WindowWidth / 2f, 340), FinalScorePos = new(WindowWidth / 2f, 430);

    public static readonly Color Background = new(24, 24, 36);
    public static readonly Color CellLight = new(44, 44, 64), CellDark = new(36, 36, 54), CellSelected = new(90, 90, 130);
    public static readonly Color Button = new(60, 120, 220), ButtonHover = new(90, 170, 255), Text = Color.White;
    public const float OverlayAlpha = 0.7f;
    // Indexed by (int)PieceColor; uncoloured pieces use Neutral.
    public static readonly Color[] PieceColors =
        [new(245, 66, 78), new(60, 200, 104), new(48, 146, 246), new(255, 190, 40), new(164, 84, 232)];
    public static readonly Color Neutral = new(160, 120, 80);
    public const int NeutralShape = 1; // square

    // Candy textures (Shapes.cs). Lengths are in candy half-sizes; Reach leaves room for the shadow and halo, Size is 2x what is on screen.
    public const float CandyTextureReach = 1.5f;
    public const int CandyTextureSize = (int)(2 * (CellSize - 2 * PiecePadding) * CandyTextureReach), CandySupersample = 2;
    public static readonly Color CandyShadow = new(14, 4, 36);
    public const float CandyShadowAlpha = 0.38f, CandyShadowDrop = 0.15f;
    // Bonus candies (spec 15-28): halo in the candy's colour, Line stripes, Bomb core.
    public const float HaloAlpha = 0.75f, HaloWidth = 0.2f, HaloWhiteness = 0.25f;
    public static readonly Color Stripe = new(255, 252, 244), Ember = new(255, 120, 30), Core = new(255, 250, 200);

    public const float PulseSpeed = 10, PulseAmount = 0.1f;
    // Destroyers and blast, in pixels / seconds.
    public static readonly Color Destroyer = Color.White, Trail = new Color(255, 255, 255) * 0.35f, BlastFlash = new Color(255, 240, 200) * 0.8f;
    public const float DestroyerLength = 40, DestroyerWidth = 12, TrailLength = 120, BlastFlashTime = 0.2f;

    public const float DeathPopScale = 1.2f, DeathPopPart = 0.3f;
}
