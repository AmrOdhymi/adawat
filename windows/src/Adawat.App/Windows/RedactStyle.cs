using System.Windows.Media;
using Adawat.Core.Images;

namespace Adawat.App.Windows;

/// <summary>One redaction box's own look: a pixelated blur with its strength, or a solid colour.</summary>
public sealed class RedactStyle
{
    public bool Blur;
    public Rgb Color = new(0, 0, 0);
    public double Strength = 0.5;

    public RedactStyle Copy() => new() { Blur = Blur, Color = Color, Strength = Strength };

    public static System.Windows.Media.Color ToColor(Rgb color) =>
        System.Windows.Media.Color.FromRgb((byte)Math.Round(color.R * 255), (byte)Math.Round(color.G * 255), (byte)Math.Round(color.B * 255));
}
