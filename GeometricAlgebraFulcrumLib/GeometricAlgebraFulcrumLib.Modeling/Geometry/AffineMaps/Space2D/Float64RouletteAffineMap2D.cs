using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.AffineMaps.Space2D;

[method: MethodImpl(MethodImplOptions.AggressiveInlining)]
public sealed record Float64RouletteAffineMap2D(
    LinFloat64Vector2D FixedFrameOrigin,
    LinFloat64Vector2D MovingFrameOrigin,
    LinFloat64DirectedAngle RotationAngle)
    :
        IFloat64AffineMap2D
{
    public bool SwapsHandedness
        => false;


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SquareMatrix3 GetSquareMatrix3()
    {
        return new SquareMatrix3(GetArray2D());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double[,] GetArray2D()
    {
        var (c1, c2) =
            RotationAngle.RotateBasisFrame2D();

        var c3 = MapPoint(LinFloat64Vector2D.Zero);

        return new double[,]
        {
            {c1.X, c2.X, c3.X},
            {c1.Y, c2.Y, c3.Y},
            {0d, 0d, 1d}
        };
    }

    public bool IsIdentity()
    {
        throw new NotImplementedException();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D MapPoint(ILinFloat64Vector2D point)
    {
        return FixedFrameOrigin +
               RotationAngle.Rotate(point - MovingFrameOrigin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D MapVector(ILinFloat64Vector2D vector)
    {
        return RotationAngle.Rotate(vector);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D MapNormal(ILinFloat64Vector2D normal)
    {
        return RotationAngle.Rotate(normal);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IFloat64AffineMap2D GetInverseAffineMap()
    {
        return new Float64RouletteAffineMap2D(
            MovingFrameOrigin,
            FixedFrameOrigin,
            -RotationAngle
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsValid()
    {
        return MovingFrameOrigin.IsValid() &&
               FixedFrameOrigin.IsValid() &&
               RotationAngle.IsValid();
    }
}