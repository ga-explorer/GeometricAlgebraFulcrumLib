using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Tuples;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;

public static class LinFloat64Vector2DComposerUtils
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64VectorComposer2D ToMutableTuple2D(this IPair<double> vector)
    {
        return new LinFloat64VectorComposer2D(vector.Item1, vector.Item2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D XyToLinVector2D(this ITriplet<double> vector)
    {
        return LinFloat64Vector2D.Create(vector.Item1, vector.Item2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D YxToLinVector2D(this ITriplet<double> vector)
    {
        return LinFloat64Vector2D.Create(vector.Item2, vector.Item1);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D XzToLinVector2D(this ITriplet<double> vector)
    {
        return LinFloat64Vector2D.Create(vector.Item1, vector.Item3);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D ZxToLinVector2D(this ITriplet<double> vector)
    {
        return LinFloat64Vector2D.Create(vector.Item3, vector.Item1);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D YzToLinVector2D(this ITriplet<double> vector)
    {
        return LinFloat64Vector2D.Create(vector.Item2, vector.Item3);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D ZyToLinVector2D(this ITriplet<double> vector)
    {
        return LinFloat64Vector2D.Create(vector.Item3, vector.Item2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D ToLinVector2D(this IntTuple3D vector)
    {
        return LinFloat64Vector2D.Create(
            vector.ItemX,
            vector.ItemY
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D ToLinVector2D(this IQuad<double> vector)
    {
        return LinFloat64Vector2D.Create(vector.Item1, vector.Item2);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D ToLinVector2D(this IPair<int> vector)
    {
        return LinFloat64Vector2D.Create(
            vector.Item1,
            vector.Item2
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D ToLinVector2D(this IPair<long> vector)
    {
        return LinFloat64Vector2D.Create(
            vector.Item1,
            vector.Item2
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D ToLinVector2D(this IPair<float> vector)
    {
        return LinFloat64Vector2D.Create(
            vector.Item1,
            vector.Item2
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D ToLinVector2D(this IPair<double> vector)
    {
        return vector is LinFloat64Vector2D v 
            ? v 
            : LinFloat64Vector2D.Create(
               vector.Item1,
               vector.Item2
            );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D ToLinVector2D<T>(this IPair<T> vector, Func<T, double> scalarMapping)
    {
        return LinFloat64Vector2D.Create(
            scalarMapping(vector.Item1),
            scalarMapping(vector.Item2)
        );
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<LinFloat64Vector2D> ToLinVector2DSequence(this IEnumerable<IPair<double>> vectorList)
    {
        return vectorList.Select(v => v.ToLinVector2D());
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IReadOnlyList<LinFloat64Vector2D> ToLinVector2DList(this IReadOnlyList<IPair<double>> vectorList)
    {
        return vectorList.Select(v => v.ToLinVector2D()).ToArray();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D[] ToLinVector2DList(this IPair<double>[] vectorList)
    {
        return vectorList.Select(v => v.ToLinVector2D()).ToArray();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D RealPartToLinVector2D(this IPair<Complex> vector)
    {
        return LinFloat64Vector2D.Create(
            vector.Item1.Real,
            vector.Item2.Real
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D ImaginaryPartToLinVector2D(this IPair<Complex> vector)
    {
        return LinFloat64Vector2D.Create(
            vector.Item1.Imaginary,
            vector.Item2.Imaginary
        );
    }

    /// <summary>
    /// Returns a unit vector from the given one. If the length of the given vector is near zero
    /// it's returned as-is
    /// </summary>
    /// <param name="vector"></param>
    /// <param name="zeroAsSymmetric"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D ToUnitLinVector2D(this IPair<double> vector, bool zeroAsSymmetric = true)
    {
        var s = vector.L2Norm();

        if (s.IsZero())
            return zeroAsSymmetric
                ? LinFloat64Vector2D.UnitSymmetric
                : LinFloat64Vector2D.Zero;

        s = 1.0d / s;
        return LinFloat64Vector2D.Create(vector.Item1 * s, vector.Item2 * s);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D ToUnitLinVector2D(double vectorX, double vectorY, bool zeroAsSymmetric = true)
    {
        var s = LinFloat64Vector2DUtils.L2Norm(vectorX, vectorY);

        if (s.IsZero())
            return zeroAsSymmetric
                ? LinFloat64Vector2D.UnitSymmetric
                : LinFloat64Vector2D.Zero;

        s = 1.0d / s;
        return LinFloat64Vector2D.Create(vectorX * s, vectorY * s);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D ToLinVector2D(this Complex complexNumber)
    {
        return LinFloat64Vector2D.Create(
            complexNumber.Real,
            complexNumber.Imaginary
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D ToLinVector2D(this ILinFloat64PolarVector2D polarPosition)
    {
        return LinFloat64Vector2D.Create(
            polarPosition.R * polarPosition.PolarAngle.CosValue,
            polarPosition.R * polarPosition.PolarAngle.SinValue
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D ToLinVector2D(this ILinFloat64PolarVector2D polarPosition, Float64Scalar scalingFactor)
    {
        return LinFloat64Vector2D.Create(
            scalingFactor * polarPosition.R * polarPosition.PolarAngle.CosValue,
            scalingFactor * polarPosition.R * polarPosition.PolarAngle.SinValue
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarVector2D ToLinPolarVector2D(this Complex complexNumber)
    {
        return new LinFloat64PolarVector2D(
            complexNumber.Magnitude,
            complexNumber.GetPhaseAsPolarAngle()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarVector2D ToLinPolarVector2D(this IPair<double> point)
    {
        return new LinFloat64PolarVector2D(
            point.L2Norm(),
            LinFloat64PolarAngle.FromVector(point)
        );
    }

    public static LinFloat64Vector2D ToLinVector2D(this IEnumerable<double> scalarList)
    {
        var scalarArray = new double[2];

        var i = 0;
        foreach (var scalar in scalarList)
            scalarArray[i++] = scalar;

        return LinFloat64Vector2D.Create(
            scalarArray[0],
            scalarArray[1]
        );
    }

}