using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space4D;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;

/// <summary>
/// A turn angle that tracks full rotation cycles and direction (CW/CCW).
/// Stores a PolarAngle for the remainder, a cycle count, and direction.
/// Implemented as a readonly record struct for zero-allocation performance.
/// </summary>
public readonly record struct LinFloat64TurnAngle :
    ILinFloat64Angle<LinFloat64TurnAngle>,
    IComparable<LinFloat64TurnAngle>
{
    // -------------------------------------------------------------------------
    // Predefined constants
    // -------------------------------------------------------------------------
    public static LinFloat64TurnAngle Angle0 { get; } = LinFloat64PolarAngle.Angle0.ToTurnAngle();
    
    public static LinFloat64TurnAngle Angle30 { get; } = LinFloat64PolarAngle.Angle30.ToTurnAngle();
    
    public static LinFloat64TurnAngle Angle45 { get; } = LinFloat64PolarAngle.Angle45.ToTurnAngle();
    
    public static LinFloat64TurnAngle Angle60 { get; } = LinFloat64PolarAngle.Angle60.ToTurnAngle();
    
    public static LinFloat64TurnAngle Angle90 { get; } = LinFloat64PolarAngle.Angle90.ToTurnAngle();
    
    public static LinFloat64TurnAngle Angle120 { get; } = LinFloat64PolarAngle.Angle120.ToTurnAngle();
    
    public static LinFloat64TurnAngle Angle135 { get; } = LinFloat64PolarAngle.Angle135.ToTurnAngle();
    
    public static LinFloat64TurnAngle Angle150 { get; } = LinFloat64PolarAngle.Angle150.ToTurnAngle();
    
    public static LinFloat64TurnAngle Angle180 { get; } = LinFloat64PolarAngle.Angle180.ToTurnAngle();
    
    public static LinFloat64TurnAngle Angle210 { get; } = LinFloat64PolarAngle.Angle210.ToTurnAngle();
    
    public static LinFloat64TurnAngle Angle225 { get; } = LinFloat64PolarAngle.Angle225.ToTurnAngle();
    
    public static LinFloat64TurnAngle Angle240 { get; } = LinFloat64PolarAngle.Angle240.ToTurnAngle();
    
    public static LinFloat64TurnAngle Angle270 { get; } = LinFloat64PolarAngle.Angle270.ToTurnAngle();
    
    public static LinFloat64TurnAngle Angle300 { get; } = LinFloat64PolarAngle.Angle300.ToTurnAngle();
    
    public static LinFloat64TurnAngle Angle315 { get; } = LinFloat64PolarAngle.Angle315.ToTurnAngle();
    
    public static LinFloat64TurnAngle Angle330 { get; } = LinFloat64PolarAngle.Angle330.ToTurnAngle();
    
    public static LinFloat64TurnAngle Angle360 { get; } = Full(1);

    public static LinFloat64TurnAngle AngleMinus30 { get; } = LinFloat64PolarAngle.Angle30.ToCwTurnAngle();
    
    public static LinFloat64TurnAngle AngleMinus45 { get; } = LinFloat64PolarAngle.Angle45.ToCwTurnAngle();
    
    public static LinFloat64TurnAngle AngleMinus60 { get; } = LinFloat64PolarAngle.Angle60.ToCwTurnAngle();
    
    public static LinFloat64TurnAngle AngleMinus90 { get; } = LinFloat64PolarAngle.Angle90.ToCwTurnAngle();
    
    public static LinFloat64TurnAngle AngleMinus120 { get; } = LinFloat64PolarAngle.Angle120.ToCwTurnAngle();
    
    public static LinFloat64TurnAngle AngleMinus135 { get; } = LinFloat64PolarAngle.Angle135.ToCwTurnAngle();
    
    public static LinFloat64TurnAngle AngleMinus150 { get; } = LinFloat64PolarAngle.Angle150.ToCwTurnAngle();
    
    public static LinFloat64TurnAngle AngleMinus180 { get; } = LinFloat64PolarAngle.Angle180.ToCwTurnAngle();
    
    public static LinFloat64TurnAngle AngleMinus210 { get; } = LinFloat64PolarAngle.Angle210.ToCwTurnAngle();
    
    public static LinFloat64TurnAngle AngleMinus225 { get; } = LinFloat64PolarAngle.Angle225.ToCwTurnAngle();
    
    public static LinFloat64TurnAngle AngleMinus240 { get; } = LinFloat64PolarAngle.Angle240.ToCwTurnAngle();
    
    public static LinFloat64TurnAngle AngleMinus270 { get; } = LinFloat64PolarAngle.Angle270.ToCwTurnAngle();
    
    public static LinFloat64TurnAngle AngleMinus300 { get; } = LinFloat64PolarAngle.Angle300.ToCwTurnAngle();
    
    public static LinFloat64TurnAngle AngleMinus315 { get; } = LinFloat64PolarAngle.Angle315.ToCwTurnAngle();
    
    public static LinFloat64TurnAngle AngleMinus330 { get; } = LinFloat64PolarAngle.Angle330.ToCwTurnAngle();
    
    public static LinFloat64TurnAngle AngleMinus360 { get; } = Full(-1);

    // -------------------------------------------------------------------------
    // Factory methods
    // -------------------------------------------------------------------------
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle Full(long fullTurnCount)
    {
        return new LinFloat64TurnAngle(checked((int)fullTurnCount), LinFloat64PolarAngle.Angle0);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle CCw(LinFloat64PolarAngle angle)
    {
        return new LinFloat64TurnAngle(0, angle);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle CCw(LinFloat64PolarAngle angle, long fullTurnCount)
    {
        if (fullTurnCount < 0)
            throw new ArgumentOutOfRangeException(nameof(fullTurnCount), "Full turn count must be non-negative.");

        if (fullTurnCount == 0 && angle.IsZero())
            return Angle0;

        return new LinFloat64TurnAngle(checked((int)fullTurnCount), angle);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle Cw(LinFloat64PolarAngle angle)
    {
        return angle.IsZero()
            ? Angle0
            : new LinFloat64TurnAngle(-1, angle.NegativeAngle());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle Cw(LinFloat64PolarAngle angle, long fullTurnCount)
    {
        if (fullTurnCount < 0)
            throw new ArgumentOutOfRangeException(nameof(fullTurnCount), "Full turn count must be non-negative.");

        if (angle.IsZero())
            return new LinFloat64TurnAngle(checked((int)-fullTurnCount), LinFloat64PolarAngle.Angle0);

        return new LinFloat64TurnAngle(checked((int)(-fullTurnCount - 1)), angle.NegativeAngle());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromDegrees(double degrees)
    {
        if (!double.IsFinite(degrees))
            throw new ArgumentException("Value must be a finite number.", nameof(degrees));

        if (degrees.IsZero())
            return Angle0;

        return new LinFloat64TurnAngle(degrees * LinFloat64AngleExtensions.DegreeToRadianFactor);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromRadians(double radians)
    {
        if (!double.IsFinite(radians))
            throw new ArgumentException("Value must be a finite number.", nameof(radians));

        if (radians.IsZero())
            return Angle0;

        return new LinFloat64TurnAngle(radians);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle MinimalFromDegrees(double degrees)
    {
        if (!double.IsFinite(degrees))
            throw new ArgumentException("Value must be a finite number.", nameof(degrees));

        if (degrees.IsZero())
            return Angle0;

        var periodic = new PeriodicFloat64(degrees, 360d);
        var angle = periodic.Remainder == 0d
            ? LinFloat64PolarAngle.Angle0
            : LinFloat64PolarAngle.FromDegrees(periodic.Remainder * 360d);

        return new LinFloat64TurnAngle(0, angle);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle MinimalFromRadians(double radians)
    {
        if (!double.IsFinite(radians))
            throw new ArgumentException("Value must be a finite number.", nameof(radians));

        if (radians.IsZero())
            return Angle0;

        var periodic = new PeriodicFloat64(radians, Math.Tau);
        var angle = periodic.Remainder == 0d
            ? LinFloat64PolarAngle.Angle0
            : LinFloat64PolarAngle.FromRadians(periodic.Remainder * Math.Tau);

        return new LinFloat64TurnAngle(0, angle);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromCosSin(double angleCos, double angleSin)
    {
        return new LinFloat64TurnAngle(0, LinFloat64PolarAngle.FromCosSin(angleCos, angleSin));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromCosSin(double angleCos, double angleSin, LinAngleRange range)
    {
        return new LinFloat64TurnAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromCos(double angleCos)
    {
        var angleSin = angleCos.CosToRadiansSin();
        return new LinFloat64TurnAngle(0, LinFloat64PolarAngle.FromCosSin(angleCos, angleSin));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromCos(double angleCos, LinAngleRange range)
    {
        var angleSin = angleCos.CosToRadiansSin();
        return new LinFloat64TurnAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromCos(IFloat64Scalar angleCos)
    {
        return FromCos(angleCos.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromCos(IFloat64Scalar angleCos, LinAngleRange range)
    {
        return FromCos(angleCos.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromSin(double angleSin)
    {
        var angleCos = angleSin.SinToRadiansCos();
        return new LinFloat64TurnAngle(0, LinFloat64PolarAngle.FromCosSin(angleCos, angleSin));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromSin(double angleSin, LinAngleRange range)
    {
        var angleCos = angleSin.SinToRadiansCos();
        return new LinFloat64TurnAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromSin(IFloat64Scalar angleSin)
    {
        return FromSin(angleSin.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromSin(IFloat64Scalar angleSin, LinAngleRange range)
    {
        return FromSin(angleSin.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromTan(double angleTan)
    {
        var (angleCos, angleSin) = angleTan.TanToRadiansCosSin();
        return new LinFloat64TurnAngle(0, LinFloat64PolarAngle.FromCosSin(angleCos, angleSin));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromTan(double angleTan, LinAngleRange range)
    {
        var (angleCos, angleSin) = angleTan.TanToRadiansCosSin();
        return new LinFloat64TurnAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromTan(IFloat64Scalar angleTan)
    {
        return FromTan(angleTan.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromTan(IFloat64Scalar angleTan, LinAngleRange range)
    {
        return FromTan(angleTan.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromTanSquared(double angleTanSquared)
    {
        var (angleCos, angleSin) = angleTanSquared.TanSquaredToRadiansCosSin();
        return new LinFloat64TurnAngle(0, LinFloat64PolarAngle.FromCosSin(angleCos, angleSin));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromTanSquared(double angleTanSquared, LinAngleRange range)
    {
        var (angleCos, angleSin) = angleTanSquared.TanSquaredToRadiansCosSin();
        return new LinFloat64TurnAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromTanSquared(IFloat64Scalar angleTan)
    {
        return FromTanSquared(angleTan.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromTanSquared(IFloat64Scalar angleTan, LinAngleRange range)
    {
        return FromTanSquared(angleTan.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle HalfAngleFromCosSin(double doubleAngleCos, double doubleAngleSin)
    {
        var (angleCos, angleSin) = doubleAngleCos.CosToHalfRadiansCosSin();
        if (doubleAngleSin < 0) angleCos = -angleCos;
        return new LinFloat64TurnAngle(0, LinFloat64PolarAngle.FromCosSin(angleCos, angleSin));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle HalfAngleFromCosSin(double doubleAngleCos, double doubleAngleSin, LinAngleRange range)
    {
        var (angleCos, angleSin) = doubleAngleCos.CosToHalfRadiansCosSin();
        if (doubleAngleSin < 0) angleCos = -angleCos;
        return new LinFloat64TurnAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle HalfAngleFromCos(double doubleAngleCos)
    {
        var (angleCos, angleSin) = doubleAngleCos.CosToHalfRadiansCosSin();
        return new LinFloat64TurnAngle(0, LinFloat64PolarAngle.FromCosSin(angleCos, angleSin));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle HalfAngleFromCos(double doubleAngleCos, LinAngleRange range)
    {
        var (angleCos, angleSin) = doubleAngleCos.CosToHalfRadiansCosSin();
        return new LinFloat64TurnAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle HalfAngleFromCos(IFloat64Scalar halfAngleCos)
    {
        return HalfAngleFromCos(halfAngleCos.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle HalfAngleFromCos(IFloat64Scalar halfAngleCos, LinAngleRange range)
    {
        return HalfAngleFromCos(halfAngleCos.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle HalfAngleFromSin(double doubleAngleSin)
    {
        var (angleCos, angleSin) = doubleAngleSin.SinToHalfRadiansCosSin();
        return new LinFloat64TurnAngle(0, LinFloat64PolarAngle.FromCosSin(angleCos, angleSin));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle HalfAngleFromSin(double doubleAngleSin, LinAngleRange range)
    {
        var (angleCos, angleSin) = doubleAngleSin.SinToHalfRadiansCosSin();
        return new LinFloat64TurnAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle HalfAngleFromSin(IFloat64Scalar halfAngleSin)
    {
        return HalfAngleFromSin(halfAngleSin.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle HalfAngleFromSin(IFloat64Scalar halfAngleSin, LinAngleRange range)
    {
        return HalfAngleFromSin(halfAngleSin.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle DoubleAngleFromCosSin(double halfAngleCos, double halfAngleSin)
    {
        var angleCos = 2 * halfAngleCos * halfAngleCos - 1;
        var angleSin = 2 * halfAngleCos * halfAngleSin;
        return new LinFloat64TurnAngle(0, LinFloat64PolarAngle.FromCosSin(angleCos, angleSin));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle DoubleAngleFromCosSin(double halfAngleCos, double halfAngleSin, LinAngleRange range)
    {
        var angleCos = 2 * halfAngleCos * halfAngleCos - 1;
        var angleSin = 2 * halfAngleCos * halfAngleSin;
        return new LinFloat64TurnAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle DoubleAngleFromCos(double halfAngleCos)
    {
        var (angleCos, angleSin) = halfAngleCos.CosToDoubleRadiansCosSin();
        return new LinFloat64TurnAngle(0, LinFloat64PolarAngle.FromCosSin(angleCos, angleSin));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle DoubleAngleFromCos(double halfAngleCos, LinAngleRange range)
    {
        var (angleCos, angleSin) = halfAngleCos.CosToDoubleRadiansCosSin();
        return new LinFloat64TurnAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle DoubleAngleFromCos(IFloat64Scalar halfAngleCos)
    {
        return DoubleAngleFromCos(halfAngleCos.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle DoubleAngleFromCos(IFloat64Scalar halfAngleCos, LinAngleRange range)
    {
        return DoubleAngleFromCos(halfAngleCos.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle DoubleAngleFromSin(double halfAngleSin)
    {
        var (angleCos, angleSin) = halfAngleSin.SinToDoubleRadiansCosSin();
        return new LinFloat64TurnAngle(0, LinFloat64PolarAngle.FromCosSin(angleCos, angleSin));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle DoubleAngleFromSin(double halfAngleSin, LinAngleRange range)
    {
        var (angleCos, angleSin) = halfAngleSin.SinToDoubleRadiansCosSin();
        return new LinFloat64TurnAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle DoubleAngleFromSin(IFloat64Scalar halfAngleSin)
    {
        return DoubleAngleFromSin(halfAngleSin.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle DoubleAngleFromSin(IFloat64Scalar halfAngleSin, LinAngleRange range)
    {
        return DoubleAngleFromSin(halfAngleSin.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle DoubleAngleFromTan(double halfAngleTan)
    {
        var (angleCos, angleSin) = halfAngleTan.TanToDoubleRadiansCosSin();
        return new LinFloat64TurnAngle(0, LinFloat64PolarAngle.FromCosSin(angleCos, angleSin));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle DoubleAngleFromTan(double halfAngleTan, LinAngleRange range)
    {
        var (angleCos, angleSin) = halfAngleTan.TanToDoubleRadiansCosSin();
        return new LinFloat64TurnAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle DoubleAngleFromTan(IFloat64Scalar halfAngleTan)
    {
        return DoubleAngleFromTan(halfAngleTan.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle DoubleAngleFromTan(IFloat64Scalar halfAngleTan, LinAngleRange range)
    {
        return DoubleAngleFromTan(halfAngleTan.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle TripleAngleFromCosSin(double thirdAngleCos, double thirdAngleSin)
    {
        var angleCos = thirdAngleCos.CosToTripleRadiansCos();
        var angleSin = thirdAngleSin.SinToTripleRadiansSin();
        return new LinFloat64TurnAngle(0, LinFloat64PolarAngle.FromCosSin(angleCos, angleSin));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle TripleAngleFromCosSin(double thirdAngleCos, double thirdAngleSin, LinAngleRange range)
    {
        var angleCos = thirdAngleCos.CosToTripleRadiansCos();
        var angleSin = thirdAngleSin.SinToTripleRadiansSin();
        return new LinFloat64TurnAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle TripleAngleFromCos(double thirdAngleCos)
    {
        var (angleCos, angleSin) = thirdAngleCos.CosToTripleRadiansCosSin();
        return new LinFloat64TurnAngle(0, LinFloat64PolarAngle.FromCosSin(angleCos, angleSin));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle TripleAngleFromCos(double thirdAngleCos, LinAngleRange range)
    {
        var (angleCos, angleSin) = thirdAngleCos.CosToTripleRadiansCosSin();
        return new LinFloat64TurnAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle TripleAngleFromCos(IFloat64Scalar thirdAngleCos)
    {
        return TripleAngleFromCos(thirdAngleCos.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle TripleAngleFromCos(IFloat64Scalar thirdAngleCos, LinAngleRange range)
    {
        return TripleAngleFromCos(thirdAngleCos.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle TripleAngleFromSin(double thirdAngleSin)
    {
        var (angleCos, angleSin) = thirdAngleSin.SinToTripleRadiansCosSin();
        return new LinFloat64TurnAngle(0, LinFloat64PolarAngle.FromCosSin(angleCos, angleSin));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle TripleAngleFromSin(double thirdAngleSin, LinAngleRange range)
    {
        var (angleCos, angleSin) = thirdAngleSin.SinToTripleRadiansCosSin();
        return new LinFloat64TurnAngle(angleCos, angleSin, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle TripleAngleFromSin(IFloat64Scalar thirdAngleSin)
    {
        return TripleAngleFromSin(thirdAngleSin.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle TripleAngleFromSin(IFloat64Scalar thirdAngleSin, LinAngleRange range)
    {
        return TripleAngleFromSin(thirdAngleSin.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromVector(double x, double y)
    {
        var r = double.Hypot(x, y);
        Debug.Assert(r.IsValid() && r.IsFinite());
        return r.IsZero() ? Angle0 : new LinFloat64TurnAngle(x / r, y / r);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromVector(double x, double y, LinAngleRange range)
    {
        var r = double.Hypot(x, y);
        Debug.Assert(r.IsValid() && r.IsFinite());
        return r.IsZero() ? Angle0 : new LinFloat64TurnAngle(x / r, y / r, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromVector(Float64Scalar x, Float64Scalar y)
    {
        return FromVector(x.ScalarValue, y.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromVector(Float64Scalar x, Float64Scalar y, LinAngleRange range)
    {
        return FromVector(x.ScalarValue, y.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromVector(IFloat64Scalar x, IFloat64Scalar y)
    {
        return FromVector(x.ScalarValue, y.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromVector(IFloat64Scalar x, IFloat64Scalar y, LinAngleRange range)
    {
        return FromVector(x.ScalarValue, y.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromVector(IPair<double> vector)
    {
        return FromVector(vector.Item1, vector.Item2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromVector(IPair<double> vector, LinAngleRange range)
    {
        return FromVector(vector.Item1, vector.Item2, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromUnitVectors(ITriplet<double> v1, ITriplet<double> v2)
    {
        // Added clamping to prevent NaN on floating point drift
        return FromCos(v1.VectorDot(v2).Clamp(-1d, 1d));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromUnitVectors(ITriplet<double> v1, ITriplet<double> v2, LinAngleRange range)
    {
        // Added clamping to prevent NaN on floating point drift
        return FromCos(v1.VectorDot(v2).Clamp(-1d, 1d), range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromUnitVectors(IQuad<double> v1, IQuad<double> v2)
    {
        // Added clamping to prevent NaN on floating point drift
        return FromCos(v1.VectorDot(v2).Clamp(-1d, 1d));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromUnitVectors(IQuad<double> v1, IQuad<double> v2, LinAngleRange range)
    {
        // Added clamping to prevent NaN on floating point drift
        return FromCos(v1.VectorDot(v2).Clamp(-1d, 1d), range);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle FromUnitVectors(IPair<double> v1, IPair<double> v2, LinAngleRange range)
    {
        var cosAngle = v1.Item1 * v2.Item1 + v1.Item2 * v2.Item2;
        var sinAngle = v1.Item1 * v2.Item2 - v1.Item2 * v2.Item1;

        return new LinFloat64TurnAngle(cosAngle, sinAngle, range);
    }

    // -------------------------------------------------------------------------
    // Implicit conversions
    // -------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator double(LinFloat64TurnAngle angle)
    {
        return angle.RadiansValue;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator LinFloat64TurnAngle(double angleInRadians)
    {
        return FromRadians(angleInRadians);
    }

    // -------------------------------------------------------------------------
    // Operators
    // -------------------------------------------------------------------------
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator -(LinFloat64TurnAngle angle)
    {
        return new LinFloat64TurnAngle(-angle.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator +(LinFloat64TurnAngle angle1, ILinFloat64Angle angle2)
    {
        return FromRadians(angle1.RadiansValue + angle2.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator +(ILinFloat64Angle angle1, LinFloat64TurnAngle angle2)
    {
        return FromRadians(angle1.RadiansValue + angle2.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator +(LinFloat64TurnAngle angle1, LinFloat64TurnAngle angle2)
    {
        return FromRadians(angle1.RadiansValue + angle2.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator +(LinFloat64TurnAngle angle1, double angleInRadians2)
    {
        return FromRadians(angle1.RadiansValue + angleInRadians2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator +(LinFloat64TurnAngle angle1, Float64Scalar angleInRadians2)
    {
        return FromRadians(angle1.RadiansValue + angleInRadians2.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator +(double angleInRadians1, LinFloat64TurnAngle angle2)
    {
        return FromRadians(angleInRadians1 + angle2.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator +(Float64Scalar angleInRadians1, LinFloat64TurnAngle angle2)
    {
        return FromRadians(angleInRadians1.ScalarValue + angle2.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator -(LinFloat64TurnAngle angle1, ILinFloat64Angle angle2)
    {
        return FromRadians(angle1.RadiansValue - angle2.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator -(ILinFloat64Angle angle1, LinFloat64TurnAngle angle2)
    {
        return FromRadians(angle1.RadiansValue - angle2.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator -(LinFloat64TurnAngle angle1, LinFloat64TurnAngle angle2)
    {
        return FromRadians(angle1.RadiansValue - angle2.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator -(LinFloat64TurnAngle angle1, double angleInRadians2)
    {
        return FromRadians(angle1.RadiansValue - angleInRadians2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator -(LinFloat64TurnAngle angle1, Float64Scalar angleInRadians2)
    {
        return FromRadians(angle1.RadiansValue - angleInRadians2.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator -(double angleInRadians1, LinFloat64TurnAngle angle2)
    {
        return FromRadians(angleInRadians1 - angle2.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator -(Float64Scalar angleInRadians1, LinFloat64TurnAngle angle2)
    {
        return FromRadians(angleInRadians1.ScalarValue - angle2.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator *(LinFloat64TurnAngle angle, int number)
    {
        return FromRadians(angle.RadiansValue * number);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator *(LinFloat64TurnAngle angle, double number)
    {
        return FromRadians(angle.RadiansValue * number);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator *(LinFloat64TurnAngle angle, Float64Scalar number)
    {
        return FromRadians(angle.RadiansValue * number.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator *(int number, LinFloat64TurnAngle angle)
    {
        return FromRadians(number * angle.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator *(double number, LinFloat64TurnAngle angle)
    {
        return FromRadians(number * angle.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator *(Float64Scalar number, LinFloat64TurnAngle angle)
    {
        return FromRadians(number.ScalarValue * angle.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator /(LinFloat64TurnAngle angle, int number)
    {
        // MODIFIED: Removed explicit exception. Native double casting will handle IEEE 754 infinities.
        return FromRadians(angle.RadiansValue / number);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator /(LinFloat64TurnAngle angle, double number)
    {
        // MODIFIED: Removed explicit exception to preserve IEEE 754 standard compliance.
        return FromRadians(angle.RadiansValue / number);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle operator /(LinFloat64TurnAngle angle, Float64Scalar number)
    {
        // MODIFIED: Removed explicit exception.
        return FromRadians(angle.RadiansValue / number.ScalarValue);
    }

    // -------------------------------------------------------------------------
    // Core properties (interface implementation)
    // -------------------------------------------------------------------------

    public PeriodicFloat64 PeriodicRadiansValue { get; }
    
    // Caches Sin and Cos without redundant recalculations, ensuring alignment with domain needs.
    public LinFloat64PolarAngle PolarAngle { get; } 

    public long Cycles => PeriodicRadiansValue.Cycles;

    // A turn represents completely reconstructed ratio (Cycles + Remainder inside period logic natively accounts for this)
    public double Turns => PeriodicRadiansValue.Cycles + PeriodicRadiansValue.Remainder; 

    public bool IsCounterClockWise => RadiansValue >= 0;
    
    public bool IsClockWise => RadiansValue < 0;

    public double SinValue => PolarAngle.SinValue;

    public double CosValue => PolarAngle.CosValue;

    public double TanValue => PolarAngle.TanValue;

    public double RadiansValue => PeriodicRadiansValue.Value;

    public double DegreesValue => RadiansValue * LinFloat64AngleExtensions.RadianToDegreeFactor;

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

    public double ScalarValue => RadiansValue;

    // -------------------------------------------------------------------------
    // Constructors (private - use factory methods)
    // -------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private LinFloat64TurnAngle(double radiansValue)
    {
        PeriodicRadiansValue = new PeriodicFloat64(radiansValue, Math.Tau);
        PolarAngle = LinFloat64PolarAngle.FromRadians(PeriodicRadiansValue.Remainder * Math.Tau);
        
        Debug.Assert(IsValid());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private LinFloat64TurnAngle(int cycles, LinFloat64PolarAngle theta)
    {
        // Reconstruct safely against PeriodicFloat64 logic (Remainder should sit exactly normalized natively).
        PeriodicRadiansValue = new PeriodicFloat64(cycles, theta.RadiansValue / Math.Tau, Math.Tau);
        PolarAngle = theta;

        Debug.Assert(IsValid());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private LinFloat64TurnAngle(double x, double y)
        : this(0, LinFloat64PolarAngle.FromVector(x, y))
    {
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private LinFloat64TurnAngle(double x, double y, LinAngleRange range)
        // Ensure unambiguous standard coordinate ordering mapping for Atan2
        : this(0, range.GetPolarAngleFromRadians(Math.Atan2(y, x)))
    {
    }

    // -------------------------------------------------------------------------
    // Validation
    // -------------------------------------------------------------------------
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsValid()
    {
        return PeriodicRadiansValue.IsValid() && PolarAngle.IsValid();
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
        return CosValue.IsNearZero(tolerance) && SinValue.IsNearOne(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsStraight(double tolerance = Float64Utils.DefaultTolerance)
    {
        return CosValue.IsNearMinusOne(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsAcute(double tolerance = Float64Utils.DefaultTolerance)
    {
        return CosValue > tolerance && SinValue > tolerance;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsObtuse(double tolerance = Float64Utils.DefaultTolerance)
    {
        return CosValue < -tolerance && SinValue > tolerance;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsReflex(double tolerance = Float64Utils.DefaultTolerance)
    {
        return SinValue < -tolerance;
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
    public LinFloat64PolarAngle ToPolarAngle()
    {
        return PolarAngle;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64TurnAngle NegativeAngle()
    {
        return new LinFloat64TurnAngle(-RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64TurnAngle OppositeAngle()
    {
        return FromRadians(RadiansValue + Math.PI);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64TurnAngle RadiansAdd(double angle2)
    {
        return FromRadians(RadiansValue + angle2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64TurnAngle RadiansSubtract(double angle2)
    {
        return FromRadians(RadiansValue - angle2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64TurnAngle RadiansTimes(double scalingFactor)
    {
        return FromRadians(RadiansValue * scalingFactor);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64TurnAngle RadiansDivide(double scalingFactor)
    {
        // MODIFIED: Removed explicit exception.
        return FromRadians(RadiansValue / scalingFactor);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64TurnAngle AddTurns(long turnCount)
    {
        if (turnCount == 0)
            return this;

        var newCycles = checked(Cycles + turnCount);
        return new LinFloat64TurnAngle(checked((int)newCycles), PolarAngle);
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
        return PolarAngle.QuadrantIndex();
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
    public int CompareTo(LinFloat64TurnAngle other)
    {
        return RadiansValue.CompareTo(other.RadiansValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CompareTo(object? obj)
    {
        return obj is LinFloat64TurnAngle other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(LinFloat64TurnAngle)}");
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