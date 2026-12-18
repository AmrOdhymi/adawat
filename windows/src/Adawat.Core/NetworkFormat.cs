using System.Globalization;

namespace Adawat.Core;

/// <summary>
/// Formats the two taskbar speeds. NetBalancer documents decimal units (1 KB = 1000 bytes) and
/// counts whole frames; the user can switch to 1024-based KiB if they prefer the Windows convention.
/// </summary>
public static class NetworkFormat
{
    /// <summary>A speed such as <c>10.06 KB/s</c>, in the chosen unit and base.</summary>
    public static string Rate(double bytesPerSecond, RateUnit unit = RateUnit.Auto, ByteBase basis = ByteBase.Decimal)
    {
        var value = Math.Max(0, bytesPerSecond);
        var step = basis == ByteBase.Binary ? 1024.0 : 1000.0;
        var kilo = basis == ByteBase.Binary ? "KiB" : "KB";
        var mega = basis == ByteBase.Binary ? "MiB" : "MB";
        var giga = basis == ByteBase.Binary ? "GiB" : "GB";

        return unit switch
        {
            RateUnit.Bytes => value <= 0 ? "0 B/s" : value < 1 ? "<1 B/s" : $"{Whole(value)} B/s",
            RateUnit.Kilobytes => Tiny(value, step) ? $"<0.01 {kilo}/s" : $"{Number(value / step)} {kilo}/s",
            RateUnit.Megabytes => Tiny(value, step * step) ? $"<0.01 {mega}/s" : $"{Number(value / (step * step))} {mega}/s",
            _ when value <= 0 => "0 B/s",
            _ when value < 1 => "<1 B/s",
            _ when value < step => $"{Whole(value)} B/s",
            _ when value < step * step => $"{Number(value / step)} {kilo}/s",
            _ when value < step * step * step => $"{Number(value / (step * step))} {mega}/s",
            _ => $"{Number(value / (step * step * step))} {giga}/s",
        };
    }

    /// <summary>
    /// A compact taskbar speed such as <c>2.4K</c> or <c>0.4M</c>. The compact capsules show at
    /// most four characters plus the unit letter; the exact value stays in the tooltip.
    /// </summary>
    public static string CompactRate(double bytesPerSecond, RateUnit unit = RateUnit.Auto, ByteBase basis = ByteBase.Decimal)
    {
        var value = Math.Max(0, bytesPerSecond);
        var step = basis == ByteBase.Binary ? 1024.0 : 1000.0;

        return unit switch
        {
            RateUnit.Bytes => value <= 0 ? "0B" : value < 1 ? "<1B" : $"{Whole(value)}B",
            RateUnit.Kilobytes => TinyCompact(value, step) ? "<0.1K" : CompactNumber(value / step) + "K",
            RateUnit.Megabytes => TinyCompact(value, step * step) ? "<0.1M" : CompactNumber(value / (step * step)) + "M",
            _ when value <= 0 => "0B",
            _ when value < 1 => "<1B",
            _ when value < step => $"{Whole(value)}B",
            _ when value < step * step => CompactNumber(value / step) + "K",
            _ when value < step * step * step => CompactNumber(value / (step * step)) + "M",
            _ => CompactNumber(value / (step * step * step)) + "G",
        };
    }

    /// <summary>A compact storage speed fixed to megabytes, such as <c>12.3M</c>, independent of the network unit.</summary>
    public static string CompactMegabytes(double bytesPerSecond) =>
        CompactNumber(Math.Max(0, bytesPerSecond) / 1_000_000.0) + "M";

    /// <summary>A total such as <c>1.24 GB</c>, in the same base as the speeds.</summary>
    public static string Bytes(long bytes, ByteBase basis = ByteBase.Decimal)
    {
        if (bytes <= 0) return "0 B";
        var step = basis == ByteBase.Binary ? 1024.0 : 1000.0;
        string[] units = basis == ByteBase.Binary
            ? ["B", "KiB", "MiB", "GiB", "TiB", "PiB"]
            : ["B", "KB", "MB", "GB", "TB", "PB"];
        double value = bytes;
        var index = 0;
        while (value >= step && index < units.Length - 1) { value /= step; index++; }
        if (index == 0) return $"{bytes} B";
        return $"{Number(value)} {units[index]}";
    }

    /// <summary>At most four significant characters so the two taskbar lines stay the same width.</summary>
    private static string Number(double value)
    {
        var format = value >= 100 ? "0" : value >= 10 ? "0.0" : "0.00";
        return value.ToString(format, CultureInfo.InvariantCulture);
    }

    /// <summary>At most four characters plus the unit letter, matching the compact capsules.</summary>
    private static string CompactNumber(double value) =>
        value.ToString(value >= 100 ? "0" : "0.0", CultureInfo.InvariantCulture);

    private static string Whole(double value) =>
        Math.Round(value, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);

    // A tiny positive rate must not disappear as "0.00 KB/s" or "0.0K": say that it is below the
    // smallest number the unit can show instead, so even a few bytes per second remain visible.
    private static bool Tiny(double value, double divisor) => value > 0 && value / divisor < 0.005;

    private static bool TinyCompact(double value, double divisor) => value > 0 && value / divisor < 0.05;
}
