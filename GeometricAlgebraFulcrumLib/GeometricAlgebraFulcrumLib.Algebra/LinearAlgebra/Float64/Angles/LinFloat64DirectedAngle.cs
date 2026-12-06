using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space4D;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;

/// <summary>
/// A directed angle stored as a single double radians value in the range [-2π, 2π].
/// Implemented as a readonly record struct for zero-allocation performance.
/// </summary>
public readonly record struct LinFloat64DirectedAngle :
    ILinFloat64Angle<LinFloat64DirectedAngle>,
    IComparable<LinFloat64DirectedAngle>
{
    // -------------------------------------------------------------------------
    // Predefined constants
    // -------------------------------------------------------------------------
    public static LinFloat64DirectedAngle Angle0 { get; } = new(LinFloat64AngleExtensions.Angle0Radians);
    
    public static LinFloat64DirectedAngle Angle30 { get; } = new(LinFloat64AngleExtensions.Angle30Radians);
    
    public static LinFloat64DirectedAngle Angle45 { get; } = new(LinFloat64AngleExtensions.Angle45Radians);
    
    public static LinFloat64DirectedAngle Angle60 { get; } = new(LinFloat64AngleExtensions.Angle60Radians);
    
    public static LinFloat64DirectedAngle Angle90 { get; } = new(LinFloat64AngleExtensions.Angle90Radians);
    
    public static LinFloat64DirectedAngle Angle120 { get; } = new(LinFloat64AngleExtensions.Angle120Radians);
    
    public static LinFloat64DirectedAngle Angle135 { get; } = new(LinFloat64AngleExtensions.Angle135Radians);
    
    public static LinFloat64DirectedAngle Angle150 { get; } = new(LinFloat64AngleExtensions.Angle150Radians);
    
    public static LinFloat64DirectedAngle Angle180 { get; } = new(LinFloat64AngleExtensions.Angle180Radians);
    
    public static LinFloat64DirectedAngle Angle210 { get; } = new(LinFloat64AngleExtensions.Angle210Radians);
    
    public static LinFloat64DirectedAngle Angle225 { get; } = new(LinFloat64AngleExtensions.Angle225Radians);
    
    public static LinFloat64DirectedAngle Angle240 { get; } = new(LinFloat64AngleExtensions.Angle240Radians);
    
    public static LinFloat64DirectedAngle Angle270 { get; } = new(LinFloat64AngleExtensions.Angle270Radians);
    
    public static LinFloat64DirectedAngle Angle300 { get; } = new(LinFloat64AngleExtensions.Angle300Radians);
    
    public static LinFloat64DirectedAngle Angle315 { get; } = new(LinFloat64AngleExtensions.Angle315Radians);
    
    public static LinFloat64DirectedAngle Angle330 { get; } = new(LinFloat64AngleExtensions.Angle330Radians);
    
    public static LinFloat64DirectedAngle Angle360 { get; } = new(LinFloat64AngleExtensions.Angle360Radians);

    public static LinFloat64DirectedAngle AngleMinus30 { get; } = new(-LinFloat64AngleExtensions.Angle30Radians);
    
    public static LinFloat64DirectedAngle AngleMinus45 { get; } = new(-LinFloat64AngleExtensions.Angle45Radians);
    
    public static LinFloat64DirectedAngle AngleMinus60 { get; } = new(-LinFloat64AngleExtensions.Angle60Radians);
    
    public static LinFloat64DirectedAngle AngleMinus90 { get; } = new(-LinFloat64AngleExtensions.Angle90Radians);
    
    public static LinFloat64DirectedAngle AngleMinus120 { get; } = new(-LinFloat64AngleExtensions.Angle120Radians);
    
    public static LinFloat64DirectedAngle AngleMinus135 { get; } = new(-LinFloat64AngleExtensions.Angle135Radians);
    
    public static LinFloat64DirectedAngle AngleMinus150 { get; } = new(-LinFloat64AngleExtensions.Angle150Radians);
    
    public static LinFloat64DirectedAngle AngleMinus180 { get; } = new(-LinFloat64AngleExtensions.Angle180Radians);
    
    public static LinFloat64DirectedAngle AngleMinus210 { get; } = new(-LinFloat64AngleExtensions.Angle210Radians);
    
    public static LinFloat64DirectedAngle AngleMinus225 { get; } = new(-LinFloat64AngleExtensions.Angle225Radians);
    
    public static LinFloat64DirectedAngle AngleMinus240 { get; } = new(-LinFloat64AngleExtensions.Angle240Radians);
    
    public static LinFloat64DirectedAngle AngleMinus270 { get; } = new(-LinFloat64AngleExtensions.Angle270Radians);
    
    public static LinFloat64DirectedAngle AngleMinus300 { get; } = new(-LinFloat64AngleExtensions.Angle300Radians);
    
    public static LinFloat64DirectedAngle AngleMinus315 { get; } = new(-LinFloat64AngleExtensions.Angle315Radians);
    
    public static LinFloat64DirectedAngle AngleMinus330 { get; } = new(-LinFloat64AngleExtensions.Angle330Radians);
    
    public static LinFloat64DirectedAngle AngleMinus360 { get; } = new(-LinFloat64AngleExtensions.Angle360Radians);

    // -------------------------------------------------------------------------
    // Operators (concrete overloads to avoid boxing through ILinFloat64Angle)
    // -------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator +(LinFloat64DirectedAngle angle1, LinFloat64PolarAngle angle2)
    {
        return angle1 + angle2.RadiansValue;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator +(LinFloat64PolarAngle angle1, LinFloat64DirectedAngle angle2)
    {
        return angle2 + angle1.RadiansValue;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator -(LinFloat64DirectedAngle angle1, LinFloat64PolarAngle angle2)
    {
        return angle1 - angle2.RadiansValue;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator -(LinFloat64PolarAngle angle1, LinFloat64DirectedAngle angle2)
    {
        return angle1.RadiansValue - angle2;
    }
    
    // -------------------------------------------------------------------------
    // Factory methods
    // -------------------------------------------------------------------------
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromDegrees(int angleInDegrees)
    {
        // % 360 strictly bounds the value to (-360, 360) preserving the sign.
        var degrees = angleInDegrees % 360;
        return new LinFloat64DirectedAngle(degrees * LinFloat64AngleExtensions.DegreeToRadianFactor);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromDegrees(double angleInDegrees)
    {
        var degrees = angleInDegrees % 360d;
        if (degrees == 0d) degrees = 0d; // Normalize -0.0 to +0.0
        return new LinFloat64DirectedAngle(degrees * LinFloat64AngleExtensions.DegreeToRadianFactor);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromDegrees(double angleInDegrees, LinAngleRange range)
    {
        var degrees = range.GetDegrees(angleInDegrees);
        return new LinFloat64DirectedAngle(degrees * LinFloat64AngleExtensions.DegreeToRadianFactor);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromRadians(double angleInRadians)
    {
        var radians = angleInRadians % LinFloat64AngleExtensions.PiTimes2;
        if (radians == 0d) radians = 0d; // Normalize -0.0 to +0.0
        return new LinFloat64DirectedAngle(radians);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromRadians(double angleInRadians, LinAngleRange range)
    {
        var radians = range.GetRadians(angleInRadians);
        return new LinFloat64DirectedAngle(radians);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromPolarAngle(LinFloat64PolarAngle polarAngle)
        => FromRadians(polarAngle.RadiansValue);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromTurnAngle(LinFloat64TurnAngle turnAngle)
        => FromRadians(turnAngle.RadiansValue);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle PositiveFromDegrees(double angleInDegrees)
    {
        var radians = LinAngleRange.Positive360.GetDegrees(angleInDegrees) * LinFloat64AngleExtensions.DegreeToRadianFactor;
        return new LinFloat64DirectedAngle(radians);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle NegativeFromDegrees(double angleInDegrees)
    {
        var radians = LinAngleRange.Negative360.GetDegrees(angleInDegrees) * LinFloat64AngleExtensions.DegreeToRadianFactor;
        return new LinFloat64DirectedAngle(radians);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle PositiveFromRadians(double angleInRadians)
    {
        var radians = LinAngleRange.Positive360.GetRadians(angleInRadians);
        return new LinFloat64DirectedAngle(radians);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle NegativeFromRadians(double angleInRadians)
    {
        var radians = LinAngleRange.Negative360.GetRadians(angleInRadians);
        return new LinFloat64DirectedAngle(radians);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromCosSin(double angleCos, double angleSin)
    {
        return new LinFloat64DirectedAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromCosSin(double angleCos, double angleSin, LinAngleRange range)
    {
        return new LinFloat64DirectedAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromCos(double angleCos)
    {
        var angleSin = angleCos.CosToRadiansSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromCos(double angleCos, LinAngleRange range)
    {
        var angleSin = angleCos.CosToRadiansSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromCos(IFloat64Scalar angleCos)
    {
        return FromCos(angleCos.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromCos(IFloat64Scalar angleCos, LinAngleRange range)
    {
        return FromCos(angleCos.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromSin(double angleSin)
    {
        var angleCos = angleSin.SinToRadiansCos();
        return new LinFloat64DirectedAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromSin(double angleSin, LinAngleRange range)
    {
        var angleCos = angleSin.SinToRadiansCos();
        return new LinFloat64DirectedAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromSin(IFloat64Scalar angleSin)
    {
        return FromSin(angleSin.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromSin(IFloat64Scalar angleSin, LinAngleRange range)
    {
        return FromSin(angleSin.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromTan(double angleTan)
    {
        var (angleCos, angleSin) = angleTan.TanToRadiansCosSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromTan(double angleTan, LinAngleRange range)
    {
        var (angleCos, angleSin) = angleTan.TanToRadiansCosSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromTan(IFloat64Scalar angleTan)
    {
        return FromTan(angleTan.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromTan(IFloat64Scalar angleTan, LinAngleRange range)
    {
        return FromTan(angleTan.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromTanSquared(double angleTanSquared)
    {
        var (angleCos, angleSin) = angleTanSquared.TanSquaredToRadiansCosSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromTanSquared(double angleTanSquared, LinAngleRange range)
    {
        var (angleCos, angleSin) = angleTanSquared.TanSquaredToRadiansCosSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromTanSquared(IFloat64Scalar angleTanSquared)
    {
        return FromTanSquared(angleTanSquared.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromTanSquared(IFloat64Scalar angleTanSquared, LinAngleRange range)
    {
        return FromTanSquared(angleTanSquared.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle HalfAngleFromCosSin(double doubleAngleCos, double doubleAngleSin)
    {
        var (angleCos, angleSin) = doubleAngleCos.CosToHalfRadiansCosSin();
        if (doubleAngleSin < 0) angleCos = -angleCos;
        return new LinFloat64DirectedAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle HalfAngleFromCosSin(double doubleAngleCos, double doubleAngleSin, LinAngleRange range)
    {
        var (angleCos, angleSin) = doubleAngleCos.CosToHalfRadiansCosSin();
        if (doubleAngleSin < 0) angleCos = -angleCos;
        return new LinFloat64DirectedAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle HalfAngleFromCos(double doubleAngleCos)
    {
        var (angleCos, angleSin) = doubleAngleCos.CosToHalfRadiansCosSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle HalfAngleFromCos(double doubleAngleCos, LinAngleRange range)
    {
        var (angleCos, angleSin) = doubleAngleCos.CosToHalfRadiansCosSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle HalfAngleFromCos(IFloat64Scalar doubleAngleCos)
    {
        return HalfAngleFromCos(doubleAngleCos.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle HalfAngleFromCos(IFloat64Scalar doubleAngleCos, LinAngleRange range)
    {
        return HalfAngleFromCos(doubleAngleCos.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle HalfAngleFromSin(double doubleAngleSin)
    {
        var (angleCos, angleSin) = doubleAngleSin.SinToHalfRadiansCosSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle HalfAngleFromSin(double doubleAngleSin, LinAngleRange range)
    {
        var (angleCos, angleSin) = doubleAngleSin.SinToHalfRadiansCosSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle HalfAngleFromSin(IFloat64Scalar doubleAngleSin)
    {
        return HalfAngleFromSin(doubleAngleSin.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle HalfAngleFromSin(IFloat64Scalar doubleAngleSin, LinAngleRange range)
    {
        return HalfAngleFromSin(doubleAngleSin.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DoubleAngleFromCosSin(double halfAngleCos, double halfAngleSin)
    {
        var angleCos = 2 * halfAngleCos * halfAngleCos - 1;
        var angleSin = 2 * halfAngleCos * halfAngleSin;
        return new LinFloat64DirectedAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DoubleAngleFromCosSin(double halfAngleCos, double halfAngleSin, LinAngleRange range)
    {
        var angleCos = 2 * halfAngleCos * halfAngleCos - 1;
        var angleSin = 2 * halfAngleCos * halfAngleSin;
        return new LinFloat64DirectedAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DoubleAngleFromCos(double halfAngleCos)
    {
        var (angleCos, angleSin) = halfAngleCos.CosToDoubleRadiansCosSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DoubleAngleFromCos(double halfAngleCos, LinAngleRange range)
    {
        var (angleCos, angleSin) = halfAngleCos.CosToDoubleRadiansCosSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DoubleAngleFromCos(IFloat64Scalar halfAngleCos)
    {
        return DoubleAngleFromCos(halfAngleCos.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DoubleAngleFromCos(IFloat64Scalar halfAngleCos, LinAngleRange range)
    {
        return DoubleAngleFromCos(halfAngleCos.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DoubleAngleFromSin(double halfAngleSin)
    {
        var (angleCos, angleSin) = halfAngleSin.SinToDoubleRadiansCosSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DoubleAngleFromSin(double halfAngleSin, LinAngleRange range)
    {
        var (angleCos, angleSin) = halfAngleSin.SinToDoubleRadiansCosSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DoubleAngleFromSin(IFloat64Scalar halfAngleSin)
    {
        return DoubleAngleFromSin(halfAngleSin.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DoubleAngleFromSin(IFloat64Scalar halfAngleSin, LinAngleRange range)
    {
        return DoubleAngleFromSin(halfAngleSin.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DoubleAngleFromTan(double halfAngleTan)
    {
        var (angleCos, angleSin) = halfAngleTan.TanToDoubleRadiansCosSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DoubleAngleFromTan(double halfAngleTan, LinAngleRange range)
    {
        var (angleCos, angleSin) = halfAngleTan.TanToDoubleRadiansCosSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DoubleAngleFromTan(IFloat64Scalar halfAngleTan)
    {
        return DoubleAngleFromTan(halfAngleTan.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DoubleAngleFromTan(IFloat64Scalar halfAngleTan, LinAngleRange range)
    {
        return DoubleAngleFromTan(halfAngleTan.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle TripleAngleFromCosSin(double thirdAngleCos, double thirdAngleSin)
    {
        var angleCos = thirdAngleCos.CosToTripleRadiansCos();
        var angleSin = thirdAngleSin.SinToTripleRadiansSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle TripleAngleFromCosSin(double thirdAngleCos, double thirdAngleSin, LinAngleRange range)
    {
        var angleCos = thirdAngleCos.CosToTripleRadiansCos();
        var angleSin = thirdAngleSin.SinToTripleRadiansSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle TripleAngleFromCos(double thirdAngleCos)
    {
        var (angleCos, angleSin) = thirdAngleCos.CosToTripleRadiansCosSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle TripleAngleFromCos(double thirdAngleCos, LinAngleRange range)
    {
        var (angleCos, angleSin) = thirdAngleCos.CosToTripleRadiansCosSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle TripleAngleFromCos(IFloat64Scalar thirdAngleCos)
    {
        return TripleAngleFromCos(thirdAngleCos.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle TripleAngleFromCos(IFloat64Scalar thirdAngleCos, LinAngleRange range)
    {
        return TripleAngleFromCos(thirdAngleCos.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle TripleAngleFromSin(double thirdAngleSin)
    {
        var (angleCos, angleSin) = thirdAngleSin.SinToTripleRadiansCosSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle TripleAngleFromSin(double thirdAngleSin, LinAngleRange range)
    {
        var (angleCos, angleSin) = thirdAngleSin.SinToTripleRadiansCosSin();
        return new LinFloat64DirectedAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle TripleAngleFromSin(IFloat64Scalar thirdAngleSin)
    {
        return TripleAngleFromSin(thirdAngleSin.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle TripleAngleFromSin(IFloat64Scalar thirdAngleSin, LinAngleRange range)
    {
        return TripleAngleFromSin(thirdAngleSin.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromVector(double x, double y)
    {
        var r = double.Hypot(x, y);
        Debug.Assert(r.IsValid() && r.IsFinite());
        return r.IsZero() ? Angle0 : new LinFloat64DirectedAngle(x / r, y / r);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromVector(double x, double y, LinAngleRange range)
    {
        var r = double.Hypot(x, y);
        Debug.Assert(r.IsValid() && r.IsFinite());
        return r.IsZero() ? Angle0 : new LinFloat64DirectedAngle(x / r, y / r, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromVector(Float64Scalar x, Float64Scalar y)
    {
        return FromVector(x.ScalarValue, y.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromVector(Float64Scalar x, Float64Scalar y, LinAngleRange range)
    {
        return FromVector(x.ScalarValue, y.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromVector(IFloat64Scalar x, IFloat64Scalar y)
    {
        return FromVector(x.ScalarValue, y.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromVector(IFloat64Scalar x, IFloat64Scalar y, LinAngleRange range)
    {
        return FromVector(x.ScalarValue, y.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromVector(IPair<double> vector)
    {
        return FromVector(vector.Item1, vector.Item2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromVector(IPair<double> vector, LinAngleRange range)
    {
        return FromVector(vector.Item1, vector.Item2, range);
    }

    /// <summary>
    /// Returns the directed angle from unit vector v1 to unit vector v2 in the range [-2π, 2π].
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromUnitVectors(IPair<double> v1, IPair<double> v2)
    {
        var dot = v1.Item1 * v2.Item1 + v1.Item2 * v2.Item2;
        var cross = v1.Item1 * v2.Item2 - v1.Item2 * v2.Item1;
        
        return FromRadians(Math.Atan2(cross, dot));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromUnitVectors(IPair<double> v1, IPair<double> v2, LinAngleRange range)
    {
        var dot = v1.Item1 * v2.Item1 + v1.Item2 * v2.Item2;
        var cross = v1.Item1 * v2.Item2 - v1.Item2 * v2.Item1;
        
        return FromRadians(Math.Atan2(cross, dot), range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromUnitVectors(ITriplet<double> v1, ITriplet<double> v2)
    {
        return FromCos(v1.VectorDot(v2).Clamp(-1d, 1d));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromUnitVectors(ITriplet<double> v1, ITriplet<double> v2, LinAngleRange range)
    {
        return FromCos(v1.VectorDot(v2).Clamp(-1d, 1d), range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromUnitVectors(IQuad<double> v1, IQuad<double> v2)
    {
        return FromCos(v1.VectorDot(v2).Clamp(-1d, 1d));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle FromUnitVectors(IQuad<double> v1, IQuad<double> v2, LinAngleRange range)
    {
        return FromCos(v1.VectorDot(v2).Clamp(-1d, 1d), range);
    }

    // -------------------------------------------------------------------------
    // Implicit conversions
    // -------------------------------------------------------------------------
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator double(LinFloat64DirectedAngle angle) 
        => angle.RadiansValue;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator LinFloat64DirectedAngle(double angleInRadians) 
        => FromRadians(angleInRadians);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static explicit operator LinFloat64PolarAngle(LinFloat64DirectedAngle angle)
        => angle.ToPolarAngle();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static explicit operator LinFloat64DirectedAngle(LinFloat64PolarAngle angle)
        => FromPolarAngle(angle);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static explicit operator LinFloat64TurnAngle(LinFloat64DirectedAngle angle)
        => angle.ToTurnAngle();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static explicit operator LinFloat64DirectedAngle(LinFloat64TurnAngle angle)
        => FromTurnAngle(angle);
    
    
    // -------------------------------------------------------------------------
    // Operators
    // -------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator +(LinFloat64DirectedAngle angle)
    {
        return angle;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator -(LinFloat64DirectedAngle angle)
    {
        return FromRadians(-angle.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator +(LinFloat64DirectedAngle angle1, Float64Scalar angleInRadians2)
    {
	    return FromRadians(angle1.RadiansValue + angleInRadians2.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator +(LinFloat64DirectedAngle angle1, ILinFloat64Angle angle2)
    {
        return FromRadians(angle1.RadiansValue + angle2.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator +(ILinFloat64Angle angle1, LinFloat64DirectedAngle angle2)
    {
        return FromRadians(angle1.RadiansValue + angle2.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator +(LinFloat64DirectedAngle angle1, LinFloat64DirectedAngle angle2)
    {
        return FromRadians(angle1.RadiansValue + angle2.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator +(LinFloat64DirectedAngle angle1, double angleInRadians2)
    {
        return FromRadians(angle1.RadiansValue + angleInRadians2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator +(double angleInRadians1, LinFloat64DirectedAngle angle2)
    {
        return FromRadians(angleInRadians1 + angle2.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator +(Float64Scalar angleInRadians1, LinFloat64DirectedAngle angle2)
    {
	    return FromRadians(angleInRadians1.ScalarValue + angle2.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator -(LinFloat64DirectedAngle angle1, ILinFloat64Angle angle2)
    {
        return FromRadians(angle1.RadiansValue - angle2.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator -(ILinFloat64Angle angle1, LinFloat64DirectedAngle angle2)
    {
        return FromRadians(angle1.RadiansValue - angle2.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator -(LinFloat64DirectedAngle angle1, LinFloat64DirectedAngle angle2)
    {
        return FromRadians(angle1.RadiansValue - angle2.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator -(LinFloat64DirectedAngle angle1, double angleInRadians2)
    {
        return FromRadians(angle1.RadiansValue - angleInRadians2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator -(double angleInRadians1, LinFloat64DirectedAngle angle2)
    {
        return FromRadians(angleInRadians1 - angle2.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator -(LinFloat64DirectedAngle angle1, Float64Scalar angleInRadians2)
    {
	    return FromRadians(angle1.RadiansValue - angleInRadians2.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator -(Float64Scalar angleInRadians1, LinFloat64DirectedAngle angle2)
    {
	    return FromRadians(angleInRadians1.ScalarValue - angle2.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator *(LinFloat64DirectedAngle angle, int number)
    {
        return FromRadians(angle.RadiansValue * number);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator *(LinFloat64DirectedAngle angle, double number)
    {
        return FromRadians(angle.RadiansValue * number);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator *(int number, LinFloat64DirectedAngle angle)
    {
        return FromRadians(number * angle.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator *(double number, LinFloat64DirectedAngle angle)
    {
        return FromRadians(number * angle.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator *(LinFloat64DirectedAngle angle, Float64Scalar number)
    {
	    return FromRadians(angle.RadiansValue * number.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator *(Float64Scalar number, LinFloat64DirectedAngle angle)
    {
	    return FromRadians(number.ScalarValue * angle.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator /(LinFloat64DirectedAngle angle, int number)
    {
	    return FromRadians(angle.RadiansValue / number);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator /(LinFloat64DirectedAngle angle, double number)
    {
	    return FromRadians(angle.RadiansValue / number);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle operator /(LinFloat64DirectedAngle angle, Float64Scalar number)
    {
        return FromRadians(angle.RadiansValue / number.ScalarValue);
    }

    // -------------------------------------------------------------------------
    // Core properties (interface implementation)
    // -------------------------------------------------------------------------
    
    public double RadiansValue { get; }

    public double ScalarValue => RadiansValue;
    
    public double DegreesValue => RadiansValue * LinFloat64AngleExtensions.RadianToDegreeFactor;

    public double CosValue => Math.Cos(RadiansValue);

    public double SinValue => Math.Sin(RadiansValue);

    public double TanValue => Math.Tan(RadiansValue);

    public bool IsClockWise => RadiansValue < 0;

    public bool IsCounterClockWise => RadiansValue >= 0;

    public int VSpaceDimensions => 2;

    public double this[int i]
    {
        get
        {
            return i switch
            {
                0 => CosValue,
                1 => SinValue,
                _ => throw new IndexOutOfRangeException(nameof(i))
            };
        }
    }

    public double Item1 => CosValue;

    public double Item2 => SinValue;

    public double X => CosValue;

    public double Y => SinValue;

    public double R => 1d;

    public LinFloat64PolarAngle PolarAngle => LinFloat64PolarAngle.FromCosSin(CosValue, SinValue);

    // -------------------------------------------------------------------------
    // Constructors (private - use factory methods)
    // -------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private LinFloat64DirectedAngle(double radians)
    {
        RadiansValue = radians;
        Debug.Assert(IsValid());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private LinFloat64DirectedAngle(double x, double y)
    {
    	RadiansValue = Math.Atan2(y, x);
    	Debug.Assert(IsValid());
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private LinFloat64DirectedAngle(double x, double y, LinAngleRange range)
    {
    	RadiansValue = range.GetRadians(Math.Atan2(y, x));
    	Debug.Assert(IsValid());
    }

    // -------------------------------------------------------------------------
    // Validation
    // -------------------------------------------------------------------------
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsValid()
    {
        return !RadiansValue.IsNaNOrInfinite() &&
               RadiansValue is >= -LinFloat64AngleExtensions.PiTimes2 and <= LinFloat64AngleExtensions.PiTimes2;
    }

    // -------------------------------------------------------------------------
    // Classification predicates
    // -------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsZero(double tolerance = Float64Utils.DefaultTolerance)
    {
        return RadiansValue.IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsFull(double tolerance = Float64Utils.DefaultTolerance)
    {
        return CosValue.IsNearOne(tolerance) && !RadiansValue.IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsZeroOrFull(double tolerance = Float64Utils.DefaultTolerance)
    {
        return CosValue.IsNearOne(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsRight(double tolerance = Float64Utils.DefaultTolerance)
    {
        return Math.Abs(Math.Abs(RadiansValue) - Math.PI / 2) <= tolerance;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsStraight(double tolerance = Float64Utils.DefaultTolerance)
    {
        return CosValue.IsNearMinusOne(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsAcute(double tolerance = Float64Utils.DefaultTolerance)
    {
        var absRadians = Math.Abs(RadiansValue);
        return absRadians > tolerance && absRadians < Math.PI / 2 - tolerance;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsObtuse(double tolerance = Float64Utils.DefaultTolerance)
    {
        var absRadians = Math.Abs(RadiansValue);
        return absRadians > Math.PI / 2 + tolerance && absRadians < Math.PI - tolerance;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsReflex(double tolerance = Float64Utils.DefaultTolerance)
    {
        var absRadians = Math.Abs(RadiansValue);
        return absRadians > Math.PI + tolerance && absRadians < LinFloat64AngleExtensions.PiTimes2 - tolerance;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsUnitVector()
    {
        var c = CosValue;
        var s = SinValue;
        return (c * c + s * s).IsNearOne();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNearUnitVector(double tolerance = Float64Utils.DefaultTolerance)
    {
        var c = CosValue;
        var s = SinValue;
        return (c * c + s * s).IsNearOne(tolerance);
    }

    // -------------------------------------------------------------------------
    // Geometric transformations (interface implementation)
    // -------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64PolarAngle ToPolarAngle() => LinFloat64PolarAngle.FromRadians(RadiansValue);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64TurnAngle ToTurnAngle() => LinFloat64TurnAngle.FromRadians(RadiansValue);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64DirectedAngle NegativeAngle()
    {
        return FromRadians(-RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64DirectedAngle OppositeAngle()
    {
        return FromRadians(RadiansValue + LinFloat64AngleExtensions.Pi);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64DirectedAngle RadiansAdd(double angle2)
    {
        return FromRadians(RadiansValue + angle2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64DirectedAngle RadiansSubtract(double angle2)
    {
        return FromRadians(RadiansValue - angle2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64DirectedAngle RadiansTimes(double scalingFactor)
    {
        return FromRadians(RadiansValue * scalingFactor);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64DirectedAngle RadiansDivide(double scalingFactor)
    {
        return FromRadians(RadiansValue / scalingFactor);
    }

    // -------------------------------------------------------------------------
    // Trigonometric values
    // -------------------------------------------------------------------------

    public double Cos()
    {
        return CosValue;
    }

    public double Sin()
    {
        return SinValue;
    }

    public double Tan()
    {
        return TanValue;
    }

    public double Sec()
    {
        return 1 / CosValue;
    }

    public double Csc()
    {
        return 1 / SinValue;
    }

    public double Cot()
    {
        return 1 / TanValue;
    }

    public double CosSquared()
    {
        return CosValue.Square();
    }

    public double SinSquared()
    {
        return SinValue.Square();
    }

    public double TanSquared()
    {
        return TanValue.Square();
    }

    public double SecSquared()
    {
        return (1 / CosValue).Square();
    }

    public double CscSquared()
    {
        return (1 / SinValue).Square();
    }

    public double CotSquared()
    {
        return (1 / TanValue).Square();
    }

    // -------------------------------------------------------------------------
    // Rational Trigonometry
    // -------------------------------------------------------------------------

    public double RtSpread()
    {
        return SinValue.Square();
    }

    public double RtCross()
    {
        return CosValue.Square();
    }

    public double RtTwist()
    {
        return TanValue.Square();
    }


    // -------------------------------------------------------------------------
    // Unit conversions
    // -------------------------------------------------------------------------
    
    public double Radians()
    {
        return RadiansValue;
    }

    public double Degrees()
    {
        return DegreesValue;
    }

    public double ArcRatio()
    {
        return RadiansValue / LinFloat64AngleExtensions.PiTimes2;
    }

    // -------------------------------------------------------------------------
    // Quadrant
    // -------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int QuadrantIndex()
    {
        var x = CosValue;
        var y = SinValue;

        return x >= 0 
            ? y >= 0 ? 0 : 3 
            : y >= 0 ? 1 : 2;
    }

    public double GetComponent(int index)
    {
        return index switch
        {
            0 => X,
            1 => Y,
            _ => 0d
        };
    }

    // -------------------------------------------------------------------------
    // Comparison
    // -------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CompareTo(LinFloat64DirectedAngle other)
    {
        return RadiansValue.CompareTo(other.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CompareTo(object? obj)
    {
        return obj is LinFloat64DirectedAngle other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(LinFloat64DirectedAngle)}");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CompareTo(ILinFloat64Angle? other)
    {
        if (other is null) return 1;
        return RadiansValue.CompareTo(other.RadiansValue);
    }

    // -------------------------------------------------------------------------
    // Formatting
    // -------------------------------------------------------------------------
    
    public override string ToString()
    {
        return $"{DegreesValue:G5} degrees";
    }
}