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
            RateUnit.Bytes => $"{Math.Round(value).ToString("0", CultureInfo.InvariantCulture)} B/s",
            RateUnit.Kilobytes => $"{Number(value / step)} {kilo}/s",
            RateUnit.Megabytes => $"{Number(value / (step * step))} {mega}/s",
            _ when value < step => $"{Math.Round(value).ToString("0", CultureInfo.InvariantCulture)} B/s",
            _ when value < step * step => $"{Number(value / step)} {kilo}/s",
            _ when value < step * step * step => $"{Number(value / (step * step))} {mega}/s",
            _ => $"{Number(value / (step * step * step))} {giga}/s",
        };
    }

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
}
