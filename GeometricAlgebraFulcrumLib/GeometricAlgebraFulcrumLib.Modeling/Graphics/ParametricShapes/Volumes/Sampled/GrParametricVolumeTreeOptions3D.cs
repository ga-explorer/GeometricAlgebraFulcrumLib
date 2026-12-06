using System.Runtime.CompilerServices;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.ParametricShapes.Volumes.Sampled;

public sealed class GrParametricVolumeTreeOptions3D
{
    public double MaxEdgeFrameDistance
    {
        get;
        set
        {
            if (value <= 0)
                throw new ArgumentOutOfRangeException(nameof(value), "Value must be > 0");

            field = value;
        }
    } = 1e-5d;

    public int MaxLevelCount
    {
        get;
        set
        {
            if (value is < 2 or > 30)
                throw new ArgumentOutOfRangeException(nameof(value), "Value must be >= 2 and <= 30");

            field = value;
        }
    } = 10;

    public int MinLevelCount
    {
        get;
        set
        {
            if (value < 0)
                throw new ArgumentOutOfRangeException(nameof(value), "Value must be >= 0");

            field = value;
        }
    } = 3;

    public bool ForceBalancedTree { get; set; } = true;


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrParametricVolumeTreeOptions3D(double maxDistanceError, int minLevelCount, int maxLevelCount)
    {
        MaxEdgeFrameDistance = maxDistanceError;
        MinLevelCount = minLevelCount;
        MaxLevelCount = maxLevelCount;
    }
}