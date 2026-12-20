using Match3.Game;

namespace Match3.Tests;

public class SoundsTests
{
    [Fact]
    public void SameSoundWaitsForItsGap()
    {
        var sounds = new Sounds(); // not loaded: silent, as without an audio device
        Assert.True(sounds.Play(Sound.Boom));
        Assert.False(sounds.Play(Sound.Boom));
        Assert.True(sounds.Play(Sound.Beam));
        sounds.Update(Sounds.Gap * 0.9f);
        Assert.False(sounds.Play(Sound.Boom));
        sounds.Update(Sounds.Gap * 0.2f);
        Assert.True(sounds.Play(Sound.Boom));
    }

    [Fact]
    public void PopsRiseWithTheComboUpToTheCap()
    {
        for (int chain = 1; chain < Sounds.PopSteps; chain++)
        {
            Assert.Equal(Sounds.PopOf(chain) + 1, Sounds.PopOf(chain + 1));
            Assert.InRange(Sounds.PopHz(chain) / Sounds.PopHz(chain - 1), 1.1f, 1.2f); // 2 or 3 semitones
        }
        Assert.Equal(Sounds.PopOf(Sounds.PopSteps), Sounds.PopOf(Sounds.PopSteps + 5));
    }

    [Fact]
    public void SoundsStartAndEndNearZeroAndNeverClip()
    {
        var all = Sounds.Bake();
        Assert.Equal((int)Sounds.PopOf(Sounds.PopSteps) + 1, all.Length);
        foreach (var s in all)
        {
            Assert.InRange(s[0], -50, 50);
            Assert.InRange(s[^1], -50, 50);
            Assert.InRange(s.Max(v => Math.Abs((int)v)), 3000, 22000);
        }
    }
}
