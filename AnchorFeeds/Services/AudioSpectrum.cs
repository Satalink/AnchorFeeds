namespace AnchorFeeds.Services;

/// <summary>
/// Converts PCM frames into smoothed histogram bands for the playbar visualizer.
/// </summary>
public static class AudioSpectrum
{
    public const int DefaultBandCount = 28;
    public const int DefaultFftSize = 1024;
    public const float DefaultAttack = 0.55f;
    public const float DefaultDecay = 0.18f;
    public const float QuietBaseline = 0.04f;

    public static void Analyze(
        ReadOnlySpan<float> samples,
        int sampleRate,
        Span<float> bands)
    {
        if (bands.Length == 0)
        {
            return;
        }

        bands.Clear();
        if (samples.Length == 0 || sampleRate <= 0)
        {
            FillBaseline(bands);
            return;
        }

        var fftSize = DefaultFftSize;
        while (fftSize > samples.Length && fftSize > 64)
        {
            fftSize /= 2;
        }

        if (samples.Length < 64)
        {
            FillFromRms(samples, bands);
            return;
        }

        Span<float> real = fftSize <= 1024 ? stackalloc float[fftSize] : new float[fftSize];
        Span<float> imaginary = fftSize <= 1024 ? stackalloc float[fftSize] : new float[fftSize];
        var offset = Math.Max(0, samples.Length - fftSize);
        for (var i = 0; i < fftSize; i++)
        {
            var window = 0.5f * (1f - MathF.Cos(2f * MathF.PI * i / (fftSize - 1)));
            real[i] = samples[offset + i] * window;
        }

        Fft(real, imaginary);

        var nyquist = sampleRate / 2f;
        var minHz = 70f;
        var maxHz = Math.Min(8000f, nyquist);
        var logMin = MathF.Log(minHz);
        var logMax = MathF.Log(Math.Max(minHz + 1f, maxHz));
        var binCount = fftSize / 2;

        for (var band = 0; band < bands.Length; band++)
        {
            var startHz = MathF.Exp(logMin + (logMax - logMin) * band / bands.Length);
            var endHz = MathF.Exp(logMin + (logMax - logMin) * (band + 1) / bands.Length);
            var startBin = Math.Clamp((int)MathF.Floor(startHz / nyquist * binCount), 1, binCount - 1);
            var endBin = Math.Clamp((int)MathF.Ceiling(endHz / nyquist * binCount), startBin + 1, binCount);
            var energy = 0f;
            for (var bin = startBin; bin < endBin; bin++)
            {
                var magnitude = MathF.Sqrt(real[bin] * real[bin] + imaginary[bin] * imaginary[bin]) / fftSize;
                energy += magnitude;
            }

            var average = energy / (endBin - startBin);
            bands[band] = Math.Clamp(MathF.Pow(average * 18f, 0.65f), 0f, 1f);
        }

        LiftQuietBands(bands);
    }

    public static void AnalyzePeak(float peak, Span<float> bands)
    {
        peak = Math.Clamp(peak, 0f, 1f);
        if (peak <= 0.001f)
        {
            FillBaseline(bands);
            return;
        }

        for (var i = 0; i < bands.Length; i++)
        {
            var tilt = 0.62f + 0.38f * MathF.Sin((i + 1) * 0.55f);
            bands[i] = Math.Clamp(peak * tilt, QuietBaseline, 1f);
        }
    }

    public static void Smooth(
        Span<float> current,
        ReadOnlySpan<float> target,
        float attack = DefaultAttack,
        float decay = DefaultDecay)
    {
        var count = Math.Min(current.Length, target.Length);
        attack = Math.Clamp(attack, 0.01f, 1f);
        decay = Math.Clamp(decay, 0.01f, 1f);
        for (var i = 0; i < count; i++)
        {
            var next = target[i];
            var coefficient = next > current[i] ? attack : decay;
            current[i] += (next - current[i]) * coefficient;
            if (current[i] < QuietBaseline && next <= QuietBaseline)
            {
                current[i] = QuietBaseline;
            }
        }
    }

    public static bool IsSettled(ReadOnlySpan<float> bands, float epsilon = 0.008f)
    {
        foreach (var band in bands)
        {
            if (band > QuietBaseline + epsilon)
            {
                return false;
            }
        }

        return true;
    }

    public static void FillBaseline(Span<float> bands)
    {
        for (var i = 0; i < bands.Length; i++)
        {
            bands[i] = QuietBaseline;
        }
    }

    public static void Fft(Span<float> real, Span<float> imaginary)
    {
        var n = real.Length;
        if (n != imaginary.Length || n == 0 || (n & (n - 1)) != 0)
        {
            throw new ArgumentException("FFT length must be a matching power of two.");
        }

        var bits = (int)Math.Log2(n);
        for (var i = 0; i < n; i++)
        {
            var j = ReverseBits(i, bits);
            if (j > i)
            {
                (real[i], real[j]) = (real[j], real[i]);
                (imaginary[i], imaginary[j]) = (imaginary[j], imaginary[i]);
            }
        }

        for (var size = 2; size <= n; size *= 2)
        {
            var half = size / 2;
            var step = -2f * MathF.PI / size;
            for (var start = 0; start < n; start += size)
            {
                for (var k = 0; k < half; k++)
                {
                    var angle = step * k;
                    var wr = MathF.Cos(angle);
                    var wi = MathF.Sin(angle);
                    var even = start + k;
                    var odd = even + half;
                    var tr = wr * real[odd] - wi * imaginary[odd];
                    var ti = wr * imaginary[odd] + wi * real[odd];
                    real[odd] = real[even] - tr;
                    imaginary[odd] = imaginary[even] - ti;
                    real[even] += tr;
                    imaginary[even] += ti;
                }
            }
        }
    }

    private static void FillFromRms(ReadOnlySpan<float> samples, Span<float> bands)
    {
        var sum = 0f;
        foreach (var sample in samples)
        {
            sum += sample * sample;
        }

        var rms = MathF.Sqrt(sum / samples.Length);
        AnalyzePeak(Math.Clamp(rms * 3.2f, 0f, 1f), bands);
    }

    private static void LiftQuietBands(Span<float> bands)
    {
        for (var i = 0; i < bands.Length; i++)
        {
            if (bands[i] < QuietBaseline)
            {
                bands[i] = QuietBaseline;
            }
        }
    }

    private static int ReverseBits(int value, int bits)
    {
        var reversed = 0;
        for (var i = 0; i < bits; i++)
        {
            reversed = (reversed << 1) | (value & 1);
            value >>= 1;
        }

        return reversed;
    }
}
