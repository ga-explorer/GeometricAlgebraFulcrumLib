using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;

namespace GeometricAlgebraFulcrumLib.Modeling.Trajectories;

public class Float64AdaptiveSamplingOptions
{
    /// <summary>
    /// Minimum subdivision tree depth
    /// </summary>
    public int MinDepth
    {
        get;
        set
        {
            if (value < 0)
                throw new ArgumentOutOfRangeException(nameof(value), "Value must be >= 0");

            field = value;
        }
    } = 4;

    /// <summary>
    /// Maximum subdivision tree depth
    /// </summary>
    public int MaxDepth
    {
        get;
        set
        {
            if (value is < 2 or > 30)
                throw new ArgumentOutOfRangeException(nameof(value), "Value must be >= 2 and <= 30");

            field = value;
        }
    } = 12;

    /// <summary>
    /// Maximum angle between edge frames of a leaf node
    /// </summary>
    public ILinFloat64Angle FrameAngleDifference
    {
        get;
        set
        {
            if (value.DegreesValue is <= 0 or > 180)
                throw new ArgumentOutOfRangeException(nameof(value), "Value must be > 0 and <= 180 degrees");

            field = value;
        }
    } = LinFloat64PolarAngle.FromDegrees(3);

    /// <summary>
    /// Avoid tiny parameter spans
    /// </summary>
    public double ParameterSpan
    {
        get;
        set
        {
            if (double.IsNaN(value) || value < 0)
                throw new ArgumentOutOfRangeException(nameof(value), "Value must be > 0");

            field = value;
        }
    } = 1e-8;

    /// <summary>
    /// Relative difference tolerance (arcLength - chord) / chord 
    /// </summary>
    public double RelativeChordError
    {
        get;
        set
        {
            if (double.IsNaN(value) || value < 0)
                throw new ArgumentOutOfRangeException(nameof(value), "Value must be > 0");

            field = value;
        }
    } = 1e-4;

    /// <summary>
    /// Relative arc/chord-length improvement required to subdivide.
    /// </summary>
    public double RelativeChordImprovement
    {
        get;
        set
        {
            if (double.IsNaN(value) || value < 0)
                throw new ArgumentOutOfRangeException(nameof(value), "Value must be > 0");

            field = value;
        }
    } = 1e-3;

    /// <summary>
    /// Heuristic for initial dictionary/list sizing
    /// </summary>
    public int ExpectedLeaves 
        => 1 << Math.Min(8, MaxDepth);
}