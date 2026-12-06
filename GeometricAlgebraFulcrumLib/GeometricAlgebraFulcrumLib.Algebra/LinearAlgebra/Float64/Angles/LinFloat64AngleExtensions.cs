using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Basis;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;

/// <summary>
/// Extension methods providing shared behavior for all ILinFloat64Angle implementations.
/// These methods replace the functionality previously provided by the abstract record
/// ILinFloat64Angle, enabling efficient value-type semantics via readonly record structs.
/// </summary>
public static class LinFloat64AngleExtensions
{
    // -------------------------------------------------------------------------
    // Constants (moved from abstract class)
    // -------------------------------------------------------------------------
    
    public const double Pi = Math.PI;
    public const double PiTimes2 = Math.Tau;
    public const double PiTimes4 = Math.PI * 4;
    public const double PiOver2 = Math.PI / 2;
    public const double DegreeToRadianFactor = Math.PI / 180d;
    public const double RadianToDegreeFactor = 180d / Math.PI;

    public const double Angle0Radians = 0d;
    public const double Angle30Radians = 30 * DegreeToRadianFactor;
    public const double Angle45Radians = 45 * DegreeToRadianFactor;
    public const double Angle60Radians = 60 * DegreeToRadianFactor;
    public const double Angle90Radians = 90 * DegreeToRadianFactor;
    public const double Angle120Radians = 120 * DegreeToRadianFactor;
    public const double Angle135Radians = 135 * DegreeToRadianFactor;
    public const double Angle150Radians = 150 * DegreeToRadianFactor;
    public const double Angle180Radians = 180 * DegreeToRadianFactor;
    public const double Angle210Radians = 210 * DegreeToRadianFactor;
    public const double Angle225Radians = 225 * DegreeToRadianFactor;
    public const double Angle240Radians = 240 * DegreeToRadianFactor;
    public const double Angle270Radians = 270 * DegreeToRadianFactor;
    public const double Angle300Radians = 300 * DegreeToRadianFactor;
    public const double Angle315Radians = 315 * DegreeToRadianFactor;
    public const double Angle330Radians = 330 * DegreeToRadianFactor;
    public const double Angle360Radians = 360 * DegreeToRadianFactor;

    // -------------------------------------------------------------------------
    // Equality & comparison
    // -------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsEqual(this ILinFloat64Angle angle1, ILinFloat64Angle angle2)
        => (angle1.RadiansValue - angle2.RadiansValue).IsZero();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNearEqual(this ILinFloat64Angle angle1, ILinFloat64Angle angle2, double tolerance = Float64Utils.DefaultTolerance)
        => (angle1.RadiansValue - angle2.RadiansValue).IsNearZero(tolerance);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsEqualPolar(this ILinFloat64Angle angle1, ILinFloat64Angle angle2)
    {
        // Cos/Sin checks inherently bypass the [0, 360] boundary float anomalies 
        return (angle1.CosValue - angle2.CosValue).IsZero() && 
               (angle1.SinValue - angle2.SinValue).IsZero();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNearEqualPolar(this ILinFloat64Angle angle1, ILinFloat64Angle angle2, double tolerance = Float64Utils.DefaultTolerance)
    {
        return (angle1.CosValue - angle2.CosValue).IsNearZero(tolerance) && 
               (angle1.SinValue - angle2.SinValue).IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsComplementary<T>(this ILinFloat64Angle<T> angle1, ILinFloat64Angle<T> angle2)
        where T : ILinFloat64Angle<T>
    {
        return angle1.RadiansAdd(angle2.RadiansValue).IsRight();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNearComplementary<T>(this ILinFloat64Angle<T> angle1, ILinFloat64Angle<T> angle2, double tolerance = Float64Utils.DefaultTolerance)
        where T : ILinFloat64Angle<T>
    {
        return angle1.RadiansAdd(angle2.RadiansValue).IsRight(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsSupplementary<T>(this ILinFloat64Angle<T> angle1, ILinFloat64Angle<T> angle2)
        where T : ILinFloat64Angle<T>
    {
        return angle1.RadiansAdd(angle2.RadiansValue).IsStraight();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNearSupplementary<T>(this ILinFloat64Angle<T> angle1, ILinFloat64Angle<T> angle2, double tolerance = Float64Utils.DefaultTolerance)
        where T : ILinFloat64Angle<T>
    {
        return angle1.RadiansAdd(angle2.RadiansValue).IsStraight(tolerance);
    }

    // -------------------------------------------------------------------------
    // Range conversions
    // -------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetRadians(this ILinFloat64Angle angle, LinAngleRange range)
        => range.GetRadians(angle.RadiansValue);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetDegrees(this ILinFloat64Angle angle, LinAngleRange range)
        => range.GetDegrees(angle.DegreesValue);

    // -------------------------------------------------------------------------
    // Half / Double / Triple angle operations
    // -------------------------------------------------------------------------
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle HalfPolarAngle(this ILinFloat64Angle angle)
        => LinFloat64PolarAngle.HalfAngleFromCosSin(angle.CosValue, angle.SinValue);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle HalfPolarAngle(this ILinFloat64Angle angle, LinAngleRange range)
    {
        var (cosValue, sinValue) = range.GetPolarAngleFromRadians(angle.RadiansValue);
        return LinFloat64PolarAngle.HalfAngleFromCosSin(cosValue, sinValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle HalfDirectedAngle(this ILinFloat64Angle angle)
        => LinFloat64DirectedAngle.FromRadians(angle.RadiansValue / 2);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle HalfDirectedAngle(this ILinFloat64Angle angle, LinAngleRange range)
    {
        var radiansValue = range.GetRadians(angle.RadiansValue);
        return LinFloat64DirectedAngle.FromRadians(radiansValue / 2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle DoublePolarAngle(this ILinFloat64Angle angle)
        => LinFloat64PolarAngle.DoubleAngleFromCosSin(angle.CosValue, angle.SinValue);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle DoublePolarAngle(this ILinFloat64Angle angle, LinAngleRange range)
    {
        var (cosValue, sinValue) = range.GetPolarAngleFromRadians(angle.RadiansValue);
        return LinFloat64PolarAngle.DoubleAngleFromCosSin(cosValue, sinValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DoubleDirectedAngle(this ILinFloat64Angle angle)
        => LinFloat64DirectedAngle.FromRadians(angle.RadiansValue * 2);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DoubleDirectedAngle(this ILinFloat64Angle angle, LinAngleRange range)
    {
        var radiansValue = range.GetRadians(angle.RadiansValue);
        return LinFloat64DirectedAngle.FromRadians(radiansValue * 2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle TriplePolarAngle(this ILinFloat64Angle angle)
        => LinFloat64PolarAngle.TripleAngleFromCosSin(angle.CosValue, angle.SinValue);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle TriplePolarAngle(this ILinFloat64Angle angle, LinAngleRange range)
    {
        var (cosValue, sinValue) = range.GetPolarAngleFromRadians(angle.RadiansValue);
        return LinFloat64PolarAngle.TripleAngleFromCosSin(cosValue, sinValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle TripleDirectedAngle(this ILinFloat64Angle angle)
        => LinFloat64DirectedAngle.FromRadians(angle.RadiansValue * 3);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle TripleDirectedAngle(this ILinFloat64Angle angle, LinAngleRange range)
    {
        var radiansValue = range.GetRadians(angle.RadiansValue);
        return LinFloat64DirectedAngle.FromRadians(radiansValue * 3);
    }

    // -------------------------------------------------------------------------
    // Conversions
    // -------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle ToDirectedAngle(this ILinFloat64Angle angle)
        => angle is LinFloat64DirectedAngle directed
            ? directed
            : LinFloat64DirectedAngle.FromRadians(angle.RadiansValue);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle ToDirectedAngle(this ILinFloat64Angle angle, LinAngleRange range)
        => LinFloat64DirectedAngle.FromRadians(angle.RadiansValue, range);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle ToPolarAngleInPeriodicRange(this ILinFloat64Angle angle, double maxRadians)
    {
        Debug.Assert(maxRadians is > 0d and <= PiTimes2);
        
        // Replaced complex truncation branching with pure O(1) modulo arithmetic
        var radians = angle.RadiansValue % maxRadians;
        if (radians < 0) 
            radians += maxRadians;
            
        return LinFloat64PolarAngle.FromRadians(radians);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarVector2D ToPolarVector2D(this ILinFloat64Angle angle)
        => new LinFloat64PolarVector2D(angle.ToPolarAngle());

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarVector2D ToPolarVector2D(this ILinFloat64Angle angle, double r)
        => new LinFloat64PolarVector2D(r, angle.ToPolarAngle());

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Complex ToComplexNumber(this ILinFloat64Angle angle)
        => new Complex(angle.CosValue, angle.SinValue);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Complex ToComplexNumber(this ILinFloat64Angle angle, double modulusValue)
        => new Complex(modulusValue * angle.CosValue, modulusValue * angle.SinValue);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Complex ToComplexConjugateNumber(this ILinFloat64Angle angle)
        => new Complex(angle.CosValue, -angle.SinValue);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Complex ToComplexConjugateNumber(this ILinFloat64Angle angle, double modulusValue)
        => new Complex(modulusValue * angle.CosValue, -modulusValue * angle.SinValue);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Quaternion ToQuaternion(this ILinFloat64Angle angle, ITriplet<double> axis)
        => LinFloat64Quaternion.CreateFromAxisAngle(axis, angle);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Quaternion ToQuaternion(this ILinFloat64Angle angle, LinBasisVector axis)
        => LinFloat64Quaternion.CreateFromAxisAngle(axis, angle);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SquareMatrix2 ToSquareMatrix2(this ILinFloat64Angle angle)
        => SquareMatrix2.CreateRotationMatrix2D(angle);

    // -------------------------------------------------------------------------
    // Rotation operations
    // -------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Pair<LinFloat64Vector2D> RotateBasisFrame2D(this ILinFloat64Angle angle)
        => new Pair<LinFloat64Vector2D>(
            angle.Rotate(LinFloat64Vector2D.E1),
            angle.Rotate(LinFloat64Vector2D.E2)
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D Rotate(this ILinFloat64Angle angle, double x, double y)
    {
        var cosValue = angle.CosValue;
        var sinValue = angle.SinValue;
        var x1 = x * cosValue - y * sinValue;
        var y1 = x * sinValue + y * cosValue;
        return LinFloat64Vector2D.Create(x1, y1);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D Rotate(this ILinFloat64Angle angle, LinBasisVector axis)
    {
        var cosValue = angle.CosValue;
        var sinValue = angle.SinValue;
        var (x, y) = axis.ToLinVector2D();
        var x1 = x * cosValue - y * sinValue;
        var y1 = x * sinValue + y * cosValue;
        return LinFloat64Vector2D.Create(x1, y1);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D Rotate(this ILinFloat64Angle angle, IPair<double> vector)
    {
        var cosValue = angle.CosValue;
        var sinValue = angle.SinValue;
        var x = vector.Item1;
        var y = vector.Item2;
        var x1 = x * cosValue - y * sinValue;
        var y1 = x * sinValue + y * cosValue;
        return LinFloat64Vector2D.Create(x1, y1);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Pair<LinFloat64Vector2D> Rotate(this ILinFloat64Angle angle, IPair<double> vector1, IPair<double> vector2)
        => new Pair<LinFloat64Vector2D>(angle.Rotate(vector1), angle.Rotate(vector2));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Triplet<LinFloat64Vector2D> Rotate(this ILinFloat64Angle angle, IPair<double> vector1, IPair<double> vector2, IPair<double> vector3)
        => new Triplet<LinFloat64Vector2D>(angle.Rotate(vector1), angle.Rotate(vector2), angle.Rotate(vector3));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IReadOnlyList<LinFloat64Vector2D> Rotate(this ILinFloat64Angle angle, params IPair<double>[] vectorArray)
    {
        var result = new LinFloat64Vector2D[vectorArray.Length];
        for (var i = 0; i < vectorArray.Length; i++)
            result[i] = angle.Rotate(vectorArray[i]);
        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<LinFloat64Vector2D> Rotate(this ILinFloat64Angle angle, IEnumerable<IPair<double>> vectorList)
        => vectorList.Select(angle.Rotate);

    // -------------------------------------------------------------------------
    // Deconstruction
    // -------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Deconstruct(this ILinFloat64Angle angle, out double angleCos, out double angleSin)
    {
        angleCos = angle.CosValue;
        angleSin = angle.SinValue;
    }
}