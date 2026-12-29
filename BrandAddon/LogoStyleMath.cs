using System;

namespace FleaUI.Brands;

// Pure layout/mask math, also exercised outside Unity by the style checks.
internal static class LogoStyleMath
{
    internal const float CatalogLogoScale = 1.20f;
    internal static string ResolveMask(bool monochrome, LogoRenderMode global, LogoRenderMode individual, string profile)
    {
        if (!monochrome) return "Color";
        var mode = individual == LogoRenderMode.Auto ? global : individual;
        return mode == LogoRenderMode.Color ? "Color" : mode == LogoRenderMode.Silhouette ? "Alpha"
            : mode == LogoRenderMode.Details ? "Grayscale" : mode == LogoRenderMode.DarkInk ? "DarkInk"
            : mode == LogoRenderMode.LightInk ? "LightInk" : profile;
    }
    internal static byte Shade(byte r, byte g, byte b, string mask, float floor = .35f)
    {
        if (mask != "Grayscale") return 255;
        var luminance = (.2126f * r + .7152f * g + .0722f * b) / 255f;
        floor = Math.Max(0, Math.Min(.75f, floor));
        return (byte)Math.Round(255 * (floor + (1 - floor) * luminance));
    }
    internal static byte Ink(byte r, byte g, byte b, byte alpha, string mask, float threshold = 0f)
    {
        var luminance = (.2126f * r + .7152f * g + .0722f * b) / 255f;
        var factor = mask == "DarkInk" ? 1f - luminance : mask == "LightInk" ? luminance : 1f;
        if (mask == "DarkInk" || mask == "LightInk")
        {
            threshold = Math.Max(0, Math.Min(.9f, threshold));
            factor = Math.Max(0, (factor - threshold) / (1 - threshold));
        }
        return (byte)Math.Round(alpha * factor);
    }

    internal static void Fit(float width, float height, float coverage, float maxWidth, float maxHeight,
        float adjustment, out float fittedWidth, out float fittedHeight)
    {
        fittedWidth = fittedHeight = 0f;
        if (width <= 0 || height <= 0 || maxWidth <= 0 || maxHeight <= 0) return;
        var fit = Math.Min(maxWidth / width, maxHeight / height);
        // Ink area balances compact symbols against long wordmarks. Never enlarge beyond the slot.
        var inkArea = width * height * fit * fit * Math.Max(.01f, coverage);
        var target = maxWidth * maxHeight * .18f;
        var mass = Math.Max(.72f, Math.Min(1f, (float)Math.Sqrt(target / inkArea)));
        var scale = fit * Math.Min(1f, mass * Math.Max(.5f, Math.Min(1.5f, adjustment)));
        fittedWidth = width * scale;
        fittedHeight = height * scale;
    }
}

internal sealed class LogoStyleProfile
{
    public float Scale = 1f;
    // Alpha: shape-only; DarkInk/LightInk: preserve negative space in boxed artwork.
    // Grayscale keeps internal photographic/medallion shading without retaining brand colors.
    public string Mask = "Alpha";
    public float ShadeFloor = .35f;
    // Top-left normalized rectangles. Only explicitly reviewed small slogans are excluded.
    public float[][] CompactExclusions = Array.Empty<float[]>();
    public float[]? CompactCrop = null;
    public float InkThreshold = 0f;
}

public enum LogoRenderMode { Auto, Color, Silhouette, Details, DarkInk, LightInk }

internal sealed class LogoOverride
{
    public LogoRenderMode Mode { get; set; } = LogoRenderMode.Auto;
    public float Scale { get; set; } = 1f;
    public float DetailScale { get; set; } = 1f;
    public bool? Compact { get; set; }
}
