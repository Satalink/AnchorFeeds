using System.Globalization;

namespace AnchorFeeds.Services;

/// <summary>
/// Theme-aware color math used to compose skins without hardcoding palettes.
/// </summary>
public static class ColorMath
{
    public readonly record struct Rgba(byte A, byte R, byte G, byte B);

    public static Rgba Parse(string hex)
    {
        var value = hex.Trim();
        if (value.StartsWith('#'))
        {
            value = value[1..];
        }

        if (value.Length == 6)
        {
            value = "FF" + value;
        }

        if (value.Length != 8 ||
            !uint.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var packed))
        {
            throw new InvalidDataException($"Color '{hex}' is not a hex color.");
        }

        return new Rgba(
            (byte)(packed >> 24),
            (byte)(packed >> 16),
            (byte)(packed >> 8),
            (byte)packed);
    }

    public static string ToHex(Rgba color) =>
        $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";

    public static double RelativeLuminance(Rgba color)
    {
        static double Channel(byte value)
        {
            var normalized = value / 255d;
            return normalized <= 0.03928
                ? normalized / 12.92
                : Math.Pow((normalized + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(color.R)) + (0.7152 * Channel(color.G)) + (0.0722 * Channel(color.B));
    }

    public static double ContrastRatio(Rgba first, Rgba second)
    {
        var lighter = Math.Max(RelativeLuminance(first), RelativeLuminance(second));
        var darker = Math.Min(RelativeLuminance(first), RelativeLuminance(second));
        return (lighter + 0.05) / (darker + 0.05);
    }

    public static Rgba Mix(Rgba from, Rgba toward, double amount)
    {
        var t = Math.Clamp(amount, 0, 1);
        return new Rgba(
            (byte)Math.Round(from.A + ((toward.A - from.A) * t)),
            (byte)Math.Round(from.R + ((toward.R - from.R) * t)),
            (byte)Math.Round(from.G + ((toward.G - from.G) * t)),
            (byte)Math.Round(from.B + ((toward.B - from.B) * t)));
    }

    public static Rgba EnsureContrast(Rgba foreground, Rgba background, double minimum)
    {
        if (ContrastRatio(foreground, background) >= minimum)
        {
            return foreground;
        }

        var toward = RelativeLuminance(background) < 0.45
            ? new Rgba(255, 255, 255, 255)
            : new Rgba(255, 16, 18, 22);
        var adjusted = foreground;
        for (var step = 1; step <= 12; step++)
        {
            adjusted = Mix(foreground, toward, step / 12d);
            if (ContrastRatio(adjusted, background) >= minimum)
            {
                return adjusted;
            }
        }

        return toward;
    }

    public static bool IsLight(Rgba color) => RelativeLuminance(color) >= 0.45;

    public static Rgba WithOpacity(Rgba color, double opacity)
    {
        var alpha = (byte)Math.Round(Math.Clamp(opacity, 0, 1) * 255);
        return color with { A = alpha };
    }

    public static string WithOpacity(string hex, double opacity) =>
        ToHex(WithOpacity(Parse(hex), opacity));
}
