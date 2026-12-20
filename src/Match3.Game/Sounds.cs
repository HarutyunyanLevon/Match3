using System.Runtime.InteropServices;
using Match3.Core;
using Microsoft.Xna.Framework.Audio;
using static System.MathF;

namespace Match3.Game;

// Pop is the first of PopSteps sounds, one for each combo step.
public enum Sound { Select, Swap, Bonk, Land, Sparkle, Beam, Fuse, Boom, Click, Tick, LastTick, GameOver, Shuffle, Crack, Break, Splat, Win, Collect, Ooze, Recolor, Flutter, Splash, Zap, Bite, Party, Pop }

// All sounds, computed once at startup, and when they play. Without an audio device the game stays silent.
public class Sounds
{
    public const int Rate = 44100, PopSteps = 10;
    public const float Gap = 0.045f; // seconds before the same sound may play again
    private const float LandGap = 0.12f;
    private const float PitchSpread = 0.02f; // octaves up or down, so that repeats do not sound mechanical
    private const float FadeOut = 0.01f; // seconds, so that no sound ends in a click
    private const float LastTicks = 3; // seconds left
    private const int NoiseSeed = 11;
    // Loudest sample of each sound, 1 = full scale. Low enough for several sounds at once.
    private const float PopPeak = 0.34f, SelectPeak = 0.2f, SwapPeak = 0.2f, BonkPeak = 0.34f, LandPeak = 0.12f, SparklePeak = 0.18f, BeamPeak = 0.26f,
        FusePeak = 0.28f, BoomPeak = 0.5f, ClickPeak = 0.28f, TickPeak = 0.24f, LastTickPeak = 0.27f, GameOverPeak = 0.27f, ShufflePeak = 0.26f,
        CrackPeak = 0.3f, BreakPeak = 0.36f, SplatPeak = 0.26f, WinPeak = 0.3f, CollectPeak = 0.3f, OozePeak = 0.2f, RecolorPeak = 0.13f, FlutterPeak = 0.2f, SplashPeak = 0.32f, ZapPeak = 0.26f, BitePeak = 0.3f, PartyPeak = 0.36f;
    private const float C4 = 261.6f, E4 = 329.6f, G4 = 392, C5 = 523.3f, E5 = 659.3f, G5 = 784, C6 = 1046.5f, E6 = 1318.5f, G6 = 1568, C7 = 2093;
    private static readonly int[] Pentatonic = [0, 2, 4, 7, 9]; // semitones

    public bool Muted { get; private set; }
    public string Hint => Muted ? "M: unmute" : "M: mute";
    private SoundEffect[] _effects = [];
    private readonly Random _rng = new(); // never the simulation's
    private readonly float[] _readyAt = new float[(int)Sound.Pop + PopSteps];
    private float _time; // real seconds, also in slow motion
    private int _second; // shown on the timer

    public void Load()
    {
        try
        {
            _effects = [.. Bake().Select(s => new SoundEffect(MemoryMarshal.AsBytes<short>(s).ToArray(), Rate, AudioChannels.Mono))];
        }
        catch (NoAudioHardwareException) { }
    }

    public void ToggleMute()
    {
        Muted = !Muted;
        SoundEffect.MasterVolume = Muted ? 0 : 1; // also silences what is playing
    }

    public void Update(float dt) => _time += dt;

    // False if the same sound has only just started.
    public bool Play(Sound sound)
    {
        int i = (int)sound;
        if (_time < _readyAt[i]) return false;
        _readyAt[i] = _time + (sound == Sound.Land ? LandGap : Gap);
        try
        {
            if (i < _effects.Length) _effects[i].Play(1, (_rng.NextSingle() * 2 - 1) * PitchSpread, 0);
        }
        catch (NoAudioHardwareException) { _effects = []; }
        return true;
    }

    // Call after each simulation step.
    public void Read(GameSession session)
    {
        foreach (var e in session.Sim.Events)
            if (SoundOf(e) is { } sound) Play(sound);
        int second = (int)Ceiling(session.TimeLeft);
        if (session.Limit == Limit.Time && second != _second && second > 0 && second <= Layout.HurryTime) Play(second <= LastTicks ? Sound.LastTick : Sound.Tick);
        _second = second;
    }

    private static Sound? SoundOf(SimEvent e) => e switch
    {
        Collected => Sound.Collect,
        Killed { Type.Id: "cake" } => Sound.Party,
        Killed { Type.Layer: Layer.Bottom } or Killed { Type.Act: Act.Spread } => Sound.Splat,
        Killed { Type.CanMatch: false } => Sound.Break,
        Killed k => PopOf(k.Chain),
        Damaged { Type.Id: "cake" } => Sound.Bite,
        Damaged => Sound.Crack,
        Spread => Sound.Ooze,
        Recolored => Sound.Recolor,
        Landed => Sound.Land,
        Created or Dropped => Sound.Sparkle,
        Fired { Effect: Effect.Bomb } => Sound.Fuse,
        Fired { Effect: Effect.LineH or Effect.LineV } => Sound.Beam,
        Fired { Effect: Effect.Fly } => Sound.Flutter,
        Fired { Effect: Effect.Color } => Sound.Zap,
        Painted => Sound.Splash,
        Exploded => Sound.Boom,
        SwappedBack => Sound.Bonk,
        ReshuffleStarted => Sound.Shuffle,
        _ => null,
    };

    public static Sound PopOf(int chain) => Sound.Pop + Math.Clamp(chain, 1, PopSteps) - 1;
    public static float PopHz(int step) => C5 * Pow(2, step / Pentatonic.Length + Pentatonic[step % Pentatonic.Length] / 12f);

    // The samples of every sound, indexed by Sound.
    public static short[][] Bake() => [.. Enumerable.Range(0, (int)Sound.Pop + PopSteps).AsParallel().AsOrdered().Select(i =>
    {
        var rng = new Random(NoiseSeed + i);
        return i < (int)Sound.Pop ? Bake((Sound)i, rng) : Pop(PopHz(i - (int)Sound.Pop), rng);
    })];

    private static short[] Bake(Sound sound, Random rng)
    {
        var noise = new Noise(rng);
        switch (sound)
        {
            case Sound.Select:
                return Render(0.06f, SelectPeak, t => Tone(Glide(t, 900, 1250, 0.01f)) * Hit(t, 0.002f, 0.012f));
            case Sound.Swap:
                return Render(0.16f, SwapPeak, t => (noise.Next(500 + 9000 * t) + 0.12f * Tone(Glide(t, 280, 560, 0.1f))) * Pow(Sin(PI * t / 0.16f), 2));
            case Sound.Bonk:
                return Render(0.26f, BonkPeak, t => Knock(t, 250, 205) + 0.8f * Knock(t - 0.1f, 210, 165));
            case Sound.Land:
                return Render(0.1f, LandPeak, t => (Tone(Glide(t, 230, 120, 0.02f)) + 0.4f * noise.Next(700)) * Hit(t, 0.003f, 0.022f));
            case Sound.Sparkle:
                return Render(0.45f, SparklePeak, t => Phrase(t, 0.05f, 0.08f, C6, E6, G6, C7) + 0.12f * noise.Next(7000) * Hit(t, 0.02f, 0.1f));
            case Sound.Beam:
                return Render(0.36f, BeamPeak, t => Tone(Glide(t, 1900, 330, 0.07f)) * Hit(t, 0.004f, 0.075f) + 0.7f * noise.Next(5000 - 10000 * t) * Hit(t, 0.02f, 0.1f));
            case Sound.Fuse:
                float fuse = Math.Max(FadeOut, GameScreen.Cfg.BombDelay); // shortcut: real seconds, so in debug slow motion the boom comes later
                return Render(fuse, FusePeak, t => (noise.Next(900 + 3000 * t / fuse) + 0.2f * Tone(Glide(t, 70, 190, fuse))) * Pow(t / fuse, 1.5f));
            case Sound.Boom:
                var crumbs = new Noise(rng);
                float crunch = 0;
                return Render(0.55f, BoomPeak, t =>
                {
                    crunch = rng.NextSingle() < 0.006f ? 1 : crunch * 0.996f; // sugar shards: short random crackles
                    return 2.2f * Tone(Glide(t, 230, 66, 0.06f)) * Hit(t, 0.003f, 0.12f) + 4 * noise.Next(650) * Hit(t, 0.003f, 0.09f)
                        + 3 * crumbs.Next(3200) * crunch * Hit(t, 0.003f, 0.12f);
                });
            case Sound.Click:
                return Render(0.09f, ClickPeak, t => Tone(Glide(t, 420, 760, 0.012f)) * Hit(t, 0.002f, 0.018f) + 0.25f * noise.Next(4000) * Hit(t, 0.001f, 0.006f));
            case Sound.Tick:
                return Render(0.1f, TickPeak, t => Bell(t, G5, 0.02f));
            case Sound.LastTick:
                return Render(0.2f, LastTickPeak, t => Bell(t, C6, 0.025f) + 0.7f * Bell(t - 0.09f, C6, 0.025f));
            case Sound.GameOver:
                return Render(1.3f, GameOverPeak, t => Phrase(t, 0.17f, 0.2f, G5, E5, C5, G4) + 0.5f * (Bell(t - 0.51f, C4, 0.25f) + Bell(t - 0.51f, E4, 0.25f)));
            case Sound.Shuffle:
                return Render(0.75f, ShufflePeak, t =>
                {
                    float beat = t % 0.05f; // one candy knocking on the next; in turn low and high
                    float hz = PopHz((int)(t / 0.05f) * 3 % 7) * 0.7f;
                    return (Bell(beat, hz, 0.01f) + 0.5f * noise.Next(3000) * Hit(beat, 0.002f, 0.009f)) * Sin(PI * t / 0.75f);
                });
            case Sound.Crack:
                return Render(0.14f, CrackPeak, t => noise.Next(4800) * (Hit(t, 0.0008f, 0.009f) + 0.8f * Hit(t - 0.022f, 0.0008f, 0.007f) + 0.5f * Hit(t - 0.055f, 0.0008f, 0.012f))
                    + 0.3f * Tone(Glide(t, 1700, 800, 0.01f)) * Hit(t, 0.001f, 0.012f));
            case Sound.Break:
                var splinters = new Noise(rng);
                float snap = 0;
                return Render(0.34f, BreakPeak, t =>
                {
                    snap = rng.NextSingle() < 0.004f ? 1 : snap * 0.994f; // pieces that fall apart
                    return 0.8f * Knock(t, 340, 170) + 2 * noise.Next(2600) * Hit(t, 0.001f, 0.022f) + 2.5f * splinters.Next(4200) * snap * Hit(t, 0.003f, 0.09f);
                });
            case Sound.Splat:
                return Render(0.2f, SplatPeak, t => (Tone(Glide(t, 520, 170, 0.035f)) * (1 + 0.5f * Sin(Tau * 32 * t)) + 0.5f * noise.Next(900)) * Hit(t, 0.006f, 0.04f));
            case Sound.Win:
                return Render(1.7f, WinPeak, t => Phrase(t, 0.11f, 0.16f, C5, E5, G5, C6, G5, C6) + 0.7f * Phrase(t - 0.66f, 0.02f, 0.4f, C5, E5, G5, C6, E6)
                    + 0.15f * noise.Next(7000) * Hit(t - 0.66f, 0.02f, 0.2f));
            case Sound.Collect:
                return Render(0.5f, CollectPeak, t => Phrase(t, 0.07f, 0.11f, G5, C6, E6) + 0.6f * Tone(Glide(t, 300, 900, 0.03f)) * Hit(t, 0.003f, 0.03f));
            case Sound.Ooze:
                return Render(0.42f, OozePeak, t => (Tone(Glide(t, 110, 260, 0.25f)) * (1 + 0.7f * Sin(Tau * 19 * t)) + 0.8f * noise.Next(600)) * Pow(Sin(PI * t / 0.42f), 2));
            case Sound.Recolor:
                return Render(0.3f, RecolorPeak, t => Phrase(t, 0.03f, 0.05f, E5, G5, C6, E6, G6));
            case Sound.Flutter:
                return Render(0.5f, FlutterPeak, t => (noise.Next(1500 + 1500 * t) * Pow(0.5f + 0.5f * Sin(Tau * 17 * t), 2) + 0.12f * Tone(Glide(t, 700, 1500, 0.4f))) * Sin(PI * t / 0.5f));
            case Sound.Splash:
                return Render(0.4f, SplashPeak, t => (1.6f * noise.Next(2600 - 4500 * t) + 0.7f * Tone(Glide(t, 300, 90, 0.05f))) * Hit(t, 0.004f, 0.07f)
                    + 0.5f * Bell(t - 0.14f, 900, 0.02f) + 0.4f * Bell(t - 0.21f, 1250, 0.02f)); // two drops after it
            case Sound.Zap:
                return Render(0.6f, ZapPeak, t => (Tone(Glide(t, 300, 1500, 0.3f)) * (0.6f + 0.4f * Sign(Sin(Tau * 38 * t))) + 0.5f * noise.Next(5000)) * Hit(t, 0.01f, 0.2f)
                    + 0.5f * Phrase(t, 0.06f, 0.07f, C5, E5, G5, C6, E6, G6, C7));
            case Sound.Bite: // soft sponge, with a few crumbs
                return Render(0.2f, BitePeak, t => (Tone(Glide(t, 300, 130, 0.03f)) + 1.2f * noise.Next(1100)) * Hit(t, 0.004f, 0.035f) + 0.4f * noise.Next(3800) * Hit(t - 0.05f, 0.002f, 0.015f));
            case Sound.Party: // a cork, then a short fanfare
                return Render(0.9f, PartyPeak, t => Tone(Glide(t, 180, 640, 0.015f)) * Hit(t, 0.002f, 0.03f) + noise.Next(3000) * Hit(t, 0.002f, 0.05f)
                    + 0.7f * Phrase(t - 0.08f, 0.07f, 0.16f, G5, C6, E6, G6) + 0.12f * noise.Next(7000) * Hit(t - 0.1f, 0.02f, 0.2f));
            default: throw new ArgumentOutOfRangeException(nameof(sound));
        }
    }

    // A bubble: the pitch jumps up to the note, with two grains of sugar.
    private static short[] Pop(float hz, Random rng)
    {
        var noise = new Noise(rng);
        return Render(0.14f, PopPeak, t => Tone(Glide(t, hz * 0.45f, hz, 0.014f)) * Hit(t, 0.003f, 0.03f)
            + 0.5f * noise.Next(5500) * (Hit(t, 0.001f, 0.008f) + 0.6f * Hit(t - 0.028f, 0.001f, 0.01f)));
    }

    // Soft saturation, a faded end, and the loudest sample at peak.
    private static short[] Render(float seconds, float peak, Func<float, float> wave)
    {
        var x = new float[(int)(seconds * Rate)];
        for (int i = 0; i < x.Length; i++)
            x[i] = Tanh(wave(i / (float)Rate)) * Math.Min(1, (x.Length - 1 - i) / (FadeOut * Rate));
        float scale = peak * short.MaxValue / x.Max(Abs);
        return [.. x.Select(v => (short)(v * scale))];
    }

    // 0 at the start, up within about attack, then fading by decay. Silent before t = 0.
    private static float Hit(float t, float attack, float decay) => t <= 0 ? 0 : (1 - Exp(-t / attack)) * Exp(-t / decay);

    // Cycles done after t seconds while the pitch goes from one frequency to another, most of it within time.
    private static float Glide(float t, float from, float to, float time) => to * t + (from - to) * time * (1 - Exp(-t / time));

    // A sine made warm by a slightly detuned copy and a quiet octave.
    private static float Tone(float cycles) => 0.7f * Sin(Tau * cycles) + 0.3f * Sin(Tau * cycles * 1.006f) + 0.2f * Sin(2 * Tau * cycles);

    private static float Bell(float t, float hz, float decay) => Tone(hz * t) * Hit(t, 0.003f, decay) + 0.15f * Sin(3 * Tau * hz * t) * Hit(t, 0.003f, decay / 3);

    private static float Knock(float t, float from, float to) => Tone(Glide(t, from, to, 0.03f)) * Hit(t, 0.003f, 0.04f);

    // Notes one after another, ringing into each other.
    private static float Phrase(float t, float every, float decay, params float[] notes)
    {
        float sum = 0;
        for (int i = 0; i < notes.Length; i++) sum += Bell(t - i * every, notes[i], decay);
        return sum;
    }

    // White noise through a wide band-pass filter (state variable filter; stable up to about 7 kHz), then a low-pass against harsh hiss.
    private class Noise(Random rng)
    {
        private float _low, _band, _soft;

        public float Next(float hz)
        {
            float f = 2 * Sin(PI * hz / Rate);
            _low += f * _band;
            _band += f * (rng.NextSingle() * 2 - 1 - _low - _band);
            return _soft += f * (_band - _soft);
        }
    }
}
