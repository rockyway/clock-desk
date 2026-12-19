namespace ZoneFloat.Services;

/// <summary>Synthesizes a mechanical wall clock: the Westminster melody, and on the hour one ping-pong per hour.</summary>
internal static class ChimeSound
{
    public const int SampleRate = 44100;
    internal const double StrikesStart = 21.5, StrikeGap = 2.4;
    private const double NoteGap = 0.8, PhraseLength = 5, PongDelay = 0.42, Tail = 6;
    private const double G3 = 196.00, C4 = 261.63, D4 = 293.66, E4 = 329.63;

    /// <summary>The five phrases of the Westminster chime. The hour plays 2 to 5, the quarters pick from all five.</summary>
    private static readonly double[][] Phrases =
    [
        [E4, D4, C4, G3],
        [C4, E4, D4, G3],
        [C4, D4, E4, C4],
        [E4, C4, D4, G3],
        [G3, D4, E4, C4],
    ];

    private static readonly int[] HourPhrases = [1, 2, 3, 4];

    /// <summary>Which phrases sound at a quarter past (1), half past (2) and a quarter to (3).</summary>
    private static readonly int[][] QuarterPhrases = [[0], [1, 2], [3, 4, 0]];

    /// <summary>Overtones of a struck rod: pitch ratio, loudness and fade time in seconds. High ones die first.</summary>
    private static readonly (double Ratio, double Level, double Fade)[] Partials =
    [
        (0.5, 0.34, 2.8), (1, 1, 2.4), (1.002, 0.5, 2.1), (2.003, 0.34, 1.2),
        (2.76, 0.1, 0.6), (5.4, 0.03, 0.18),
    ];

    /// <summary>How long the sound lasts, in seconds.</summary>
    public static double Duration(int strikes) => StrikesStart + (strikes - 1) * StrikeGap + PongDelay + Tail;

    /// <summary>How long a quarter-hour chime lasts, in seconds.</summary>
    public static double QuarterDuration(int quarter) =>
        (QuarterPhrases[quarter - 1].Length - 1) * PhraseLength + 3 * NoteGap + 4;

    /// <param name="quarter">1 for a quarter past, 2 for half past, 3 for a quarter to.</param>
    /// <returns>A complete 16-bit mono WAV file: the melody only, with no hour strikes.</returns>
    public static byte[] RenderQuarter(int quarter, double volume)
    {
        var mix = new float[(int)(QuarterDuration(quarter) * SampleRate)];
        PlayMelody(mix, QuarterPhrases[quarter - 1]);
        AddCase(mix);
        return ToWav(mix, volume);
    }

    private static void PlayMelody(float[] mix, int[] phrases)
    {
        for (var p = 0; p < phrases.Length; p++)
            for (var n = 0; n < 4; n++)
                Strike(mix, p * PhraseLength + n * NoteGap, Phrases[phrases[p]][n], 1);
    }

    /// <returns>A complete 16-bit mono WAV file.</returns>
    public static byte[] Render(int strikes, double volume)
    {
        var mix = new float[(int)(Duration(strikes) * SampleRate)];
        PlayMelody(mix, HourPhrases);
        for (var i = 0; i < strikes; i++)
        {
            var at = StrikesStart + i * StrikeGap;
            Strike(mix, at, E4, 0.8);
            Strike(mix, at + 0.012, C4, 0.6);
            Strike(mix, at + PongDelay, C4, 0.7);
            Strike(mix, at + PongDelay + 0.012, G3, 0.9);
        }
        AddCase(mix);
        return ToWav(mix, volume);
    }

    private static void Strike(float[] mix, double at, double pitch, double level)
    {
        var start = (int)(at * SampleRate);
        var count = Math.Min(mix.Length - start, (int)(Tail * SampleRate));
        foreach (var (ratio, loudness, fade) in Partials)
        {
            var step = Math.Tau * pitch * ratio / SampleRate;
            for (var i = 0; i < count; i++)
            {
                var t = (double)i / SampleRate;
                // The last half second fades to nothing, so that no note ends in a click.
                var end = Math.Min(1, (double)(count - i) / (SampleRate / 2));
                mix[start + i] += (float)(level * loudness * Attack(t) * Math.Exp(-t / fade) * end * Math.Sin(step * i));
            }
        }
        // The soft hammer's knock, carried by the wooden case: a short low thud.
        for (var i = 0; i < Math.Min(count, SampleRate / 5); i++)
        {
            var t = (double)i / SampleRate;
            mix[start + i] += (float)(level * 0.16 * Attack(t) * Math.Exp(-t / 0.03) * Math.Sin(Math.Tau * 115 * t));
        }
    }

    /// <summary>A felt-soft start: the note swells over 7 ms instead of clicking in.</summary>
    private static double Attack(double t) => t >= 0.007 ? 1 : 0.5 - 0.5 * Math.Cos(Math.PI * t / 0.007);

    /// <summary>The wooden case: a few short echoes that lose their treble each time round.</summary>
    private static void AddCase(float[] mix)
    {
        (float[] Line, float Feedback)[] echoes =
        [
            (new float[1309], 0.74f), (new float[1636], 0.71f), (new float[1812], 0.69f), (new float[1927], 0.67f),
        ];
        var soft = new float[echoes.Length];
        for (var i = 0; i < mix.Length; i++)
        {
            var dry = mix[i];
            for (var e = 0; e < echoes.Length; e++)
            {
                var (line, feedback) = echoes[e];
                var slot = i % line.Length;
                var echo = line[slot];
                soft[e] += 0.18f * (echo - soft[e]);
                line[slot] = dry + feedback * soft[e];
                mix[i] += 0.09f * echo;
            }
        }
        // The echo outlasts the notes a little, so fade it out too.
        for (var i = 0; i < SampleRate / 2; i++) mix[^(i + 1)] *= i / (SampleRate / 2f);
    }

    private static byte[] ToWav(float[] mix, double volume)
    {
        var peak = mix.Max(Math.Abs);
        var scale = 0.9 * short.MaxValue * volume / peak;
        using var stream = new MemoryStream(44 + mix.Length * 2);
        using var w = new BinaryWriter(stream);
        w.Write("RIFF"u8); w.Write(36 + mix.Length * 2); w.Write("WAVEfmt "u8);
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(SampleRate); w.Write(SampleRate * 2);
        w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(mix.Length * 2);
        foreach (var sample in mix) w.Write((short)(sample * scale));
        w.Flush();
        return stream.ToArray();
    }
}
