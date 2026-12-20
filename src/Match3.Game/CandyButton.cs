using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Match3.Game;

// A candy button: grows a little under the mouse and squashes on a press. The clickable rectangle never changes.
public class CandyButton(Match3Game game, Rectangle r, string text)
{
    private float _hover, _pressAge = Layout.WobbleTime; // 0..1, seconds

    // True when it is clicked.
    public bool Update(float dt)
    {
        bool over = r.Contains(game.Mouse), clicked = over && game.Clicked;
        _hover = Math.Clamp(_hover + (over ? dt : -dt) / Layout.ButtonHoverTime, 0, 1);
        _pressAge = clicked ? 0 : _pressAge + dt;
        if (clicked) game.Sounds.Play(Sound.Click);
        return clicked;
    }

    public void Draw(SpriteBatch sb)
    {
        var scale = Squish.Stretched(Squish.Wobble(_pressAge, 1)) * (1 + Layout.ButtonHoverScale * _hover);
        var center = r.Center.ToVector2();
        game.Sprites.DrawButton(sb, center, scale, _hover);
        game.DrawTextCentered(text, Layout.ButtonFont, center - new Vector2(0, Layout.ButtonLipHeight), Layout.Text, scale.Y);
    }
}
