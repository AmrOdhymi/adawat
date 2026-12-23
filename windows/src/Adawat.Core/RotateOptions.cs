namespace Adawat.Core;

/// <summary>How a picture or video is turned: the flips are applied first, then the clockwise angle in degrees.</summary>
public sealed record RotateOptions(double Angle = 90, bool FlipHorizontal = false, bool FlipVertical = false)
{
    /// <summary>The angle in degrees from 0 up to (but not including) 360.</summary>
    public double NormalizedAngle
    {
        get
        {
            var value = Angle % 360;
            return value < 0 ? value + 360 : value;
        }
    }

    public bool Flips => FlipHorizontal || FlipVertical;

    public bool IsIdentity => NormalizedAngle < 0.0001;

    public bool HasChanges => !IsIdentity || Flips;

    public bool IsQuarterTurn
    {
        get
        {
            var turns = NormalizedAngle / 90;
            return Math.Abs(turns - Math.Round(turns)) < 0.0001;
        }
    }
}
