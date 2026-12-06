using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space4D;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;

/// <summary>
/// A polar angle stored as cos/sin pair with canonical range [0, 2π).
/// Implemented as a readonly record struct for zero-allocation performance.
/// The radians value is computed on demand from the stored cos/sin values.
/// </summary>
public readonly record struct LinFloat64PolarAngle :
    ILinFloat64Angle<LinFloat64PolarAngle>,
    IComparable<LinFloat64PolarAngle>
{
    // Precomputed constants for common angles
    private static readonly double Cos45 = Math.Sqrt(0.5);
    private static readonly double Sin45 = Math.Sqrt(0.5);
    private static readonly double Cos30 = Math.Sqrt(0.75);
    private static readonly double Sin30 = 0.5;
    private static readonly double Cos60 = 0.5;
    private static readonly double Sin60 = Math.Sqrt(0.75);

    // -------------------------------------------------------------------------
    // Predefined constants
    // -------------------------------------------------------------------------
    
    public static LinFloat64PolarAngle Angle0 { get; } = FromCosSin(1, 0);
    
    public static LinFloat64PolarAngle Angle30 { get; } = FromCosSin(Cos30, Sin30);
    
    public static LinFloat64PolarAngle Angle45 { get; } = FromCosSin(Cos45, Sin45);
    
    public static LinFloat64PolarAngle Angle60 { get; } = FromCosSin(Cos60, Sin60);
    
    public static LinFloat64PolarAngle Angle90 { get; } = FromCosSin(0, 1);
    
    public static LinFloat64PolarAngle Angle120 { get; } = FromCosSin(-Cos60, Sin60);
    
    public static LinFloat64PolarAngle Angle135 { get; } = FromCosSin(-Cos45, Sin45);
    
    public static LinFloat64PolarAngle Angle150 { get; } = FromCosSin(-Cos30, Sin30);
    
    public static LinFloat64PolarAngle Angle180 { get; } = FromCosSin(-1, 0);
    
    public static LinFloat64PolarAngle Angle210 { get; } = FromCosSin(-Cos30, -Sin30);
    
    public static LinFloat64PolarAngle Angle225 { get; } = FromCosSin(-Cos45, -Sin45);
    
    public static LinFloat64PolarAngle Angle240 { get; } = FromCosSin(-Cos60, -Sin60);
    
    public static LinFloat64PolarAngle Angle270 { get; } = FromCosSin(0, -1);
    
    public static LinFloat64PolarAngle Angle300 { get; } = FromCosSin(Cos60, -Sin60);
    
    public static LinFloat64PolarAngle Angle315 { get; } = FromCosSin(Cos45, -Sin45);
    
    public static LinFloat64PolarAngle Angle330 { get; } = FromCosSin(Cos30, -Sin30);
    
    public static LinFloat64PolarAngle Angle360 => Angle0;

    // -------------------------------------------------------------------------
    // Factory methods
    // -------------------------------------------------------------------------
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromDegrees(int angleInDegrees)
    {
        return new LinFloat64PolarAngle(angleInDegrees.DegreesToRadians());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromDegrees(double angleInDegrees)
    {
        return new LinFloat64PolarAngle(angleInDegrees.DegreesToRadians());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromDegrees(IFloat64Scalar angleInDegrees)
    {
        return FromDegrees(angleInDegrees.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromRadians(double angleInRadians)
    {
        return new LinFloat64PolarAngle(angleInRadians);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromRadians(IFloat64Scalar angleInRadians)
    {
        return new LinFloat64PolarAngle(angleInRadians.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromCosSin(double angleCos, double angleSin)
    {
        return new LinFloat64PolarAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromCos(double angleCos)
    {
        var angleSin = angleCos.CosToRadiansSin();
        return new LinFloat64PolarAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromCos(IFloat64Scalar angleCos)
    {
        return FromCos(angleCos.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromSin(double angleSin)
    {
        var angleCos = angleSin.SinToRadiansCos();
        return new LinFloat64PolarAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromSin(IFloat64Scalar angleSin)
    {
        return FromSin(angleSin.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromTan(double angleTan)
    {
        var (angleCos, angleSin) = angleTan.TanToRadiansCosSin();
        return new LinFloat64PolarAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromTan(IFloat64Scalar angleTan)
    {
        return FromTan(angleTan.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromTanSquared(double angleTanSquared)
    {
        var (angleCos, angleSin) = angleTanSquared.TanSquaredToRadiansCosSin();
        return new LinFloat64PolarAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromTanSquared(IFloat64Scalar angleTanSquared)
    {
        return FromTanSquared(angleTanSquared.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle HalfAngleFromCosSin(double doubleAngleCos, double doubleAngleSin)
    {
        var (angleCos, angleSin) = doubleAngleCos.CosToHalfRadiansCosSin();
        if (doubleAngleSin < 0) angleCos = -angleCos;
        return new LinFloat64PolarAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle HalfAngleFromCos(double doubleAngleCos)
    {
        var (angleCos, angleSin) = doubleAngleCos.CosToHalfRadiansCosSin();
        return new LinFloat64PolarAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle HalfAngleFromCos(IFloat64Scalar doubleAngleCos)
    {
        return HalfAngleFromCos(doubleAngleCos.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle HalfAngleFromSin(double doubleAngleSin)
    {
        var (angleCos, angleSin) = doubleAngleSin.SinToHalfRadiansCosSin();
        return new LinFloat64PolarAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle HalfAngleFromSin(IFloat64Scalar doubleAngleSin)
    {
        return HalfAngleFromSin(doubleAngleSin.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle DoubleAngleFromCosSin(double halfAngleCos, double halfAngleSin)
    {
        var angleCos = 2 * halfAngleCos * halfAngleCos - 1;
        var angleSin = 2 * halfAngleCos * halfAngleSin;
        
        // MODIFIED: Prevent magnitude drift in polynomial expansions
        return FromVector(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle DoubleAngleFromCos(double halfAngleCos)
    {
        var (angleCos, angleSin) = halfAngleCos.CosToDoubleRadiansCosSin();
        return new LinFloat64PolarAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle DoubleAngleFromCos(IFloat64Scalar halfAngleCos)
    {
        return DoubleAngleFromCos(halfAngleCos.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle DoubleAngleFromSin(double halfAngleSin)
    {
        var (angleCos, angleSin) = halfAngleSin.SinToDoubleRadiansCosSin();
        return new LinFloat64PolarAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle DoubleAngleFromSin(IFloat64Scalar halfAngleSin)
    {
        return DoubleAngleFromSin(halfAngleSin.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle DoubleAngleFromTan(double halfAngleTan)
    {
        var (angleCos, angleSin) = halfAngleTan.TanToDoubleRadiansCosSin();
        return new LinFloat64PolarAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle DoubleAngleFromTan(IFloat64Scalar halfAngleTan)
    {
        return DoubleAngleFromTan(halfAngleTan.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle TripleAngleFromCosSin(double thirdAngleCos, double thirdAngleSin)
    {
        var angleCos = thirdAngleCos.CosToTripleRadiansCos();
        var angleSin = thirdAngleSin.SinToTripleRadiansSin();
        
        // Prevent magnitude drift 
        return FromVector(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle TripleAngleFromCos(double thirdAngleCos)
    {
        var (angleCos, angleSin) = thirdAngleCos.CosToTripleRadiansCosSin();
        return new LinFloat64PolarAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle TripleAngleFromCos(IFloat64Scalar thirdAngleCos)
    {
        return TripleAngleFromCos(thirdAngleCos.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle TripleAngleFromSin(double thirdAngleSin)
    {
        var (angleCos, angleSin) = thirdAngleSin.SinToTripleRadiansCosSin();
        return new LinFloat64PolarAngle(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle TripleAngleFromSin(IFloat64Scalar thirdAngleSin)
    {
        return TripleAngleFromSin(thirdAngleSin.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromVector(double x, double y)
    {
        var r = double.Hypot(x, y);
        Debug.Assert(r.IsValid() && r.IsFinite());
        return r.IsZero() ? Angle0 : new LinFloat64PolarAngle(x / r, y / r);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromVector(Float64Scalar x, Float64Scalar y)
    {
        return FromVector(x.ScalarValue, y.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromVector(IFloat64Scalar x, IFloat64Scalar y)
    {
        return FromVector(x.ScalarValue, y.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromVector(IPair<double> vector)
    {
        return FromVector(vector.Item1, vector.Item2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromUnitVectors(IPair<double> v1, IPair<double> v2)
    {
        // Use both dot and cross product to preserve 2D orientation
        var cosAngle = v1.Item1 * v2.Item1 + v1.Item2 * v2.Item2;
        var sinAngle = v1.Item1 * v2.Item2 - v1.Item2 * v2.Item1;
	
        // MODIFIED: Normalizes the resultant trigonometric pair against precision drift
        return FromVector(cosAngle, sinAngle);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromUnitVectors(ITriplet<double> v1, ITriplet<double> v2)
    {
        return FromCos(v1.VectorDot(v2).Clamp(-1d, 1d));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle FromUnitVectors(IQuad<double> v1, IQuad<double> v2)
    {
        return FromCos(v1.VectorDot(v2).Clamp(-1d, 1d));
    }


    // -------------------------------------------------------------------------
    // Operators (concrete overloads to avoid boxing through ILinFloat64Angle)
    // -------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle operator -(LinFloat64PolarAngle a1)
    {
        return new LinFloat64PolarAngle(a1.CosValue, -a1.SinValue);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle operator +(double a1, LinFloat64PolarAngle a2)
    {
        var a1Cos = Math.Cos(a1);
        var a1Sin = Math.Sin(a1);
        var a2Cos = a2.CosValue;
        var a2Sin = a2.SinValue;
        var angleCos = a1Cos * a2Cos - a1Sin * a2Sin;
        var angleSin = a1Sin * a2Cos + a1Cos * a2Sin;
	
        // Use FromVector to maintain unit length stability
        return FromVector(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle operator +(IFloat64Scalar a1, LinFloat64PolarAngle a2)
    {
        return a1.ScalarValue + a2;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle operator +(LinFloat64PolarAngle a1, double a2)
    {
        var a1Cos = a1.CosValue;
        var a1Sin = a1.SinValue;
        var a2Cos = Math.Cos(a2);
        var a2Sin = Math.Sin(a2);
        var angleCos = a1Cos * a2Cos - a1Sin * a2Sin;
        var angleSin = a1Sin * a2Cos + a1Cos * a2Sin;
        
        return FromVector(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle operator +(LinFloat64PolarAngle a1, IFloat64Scalar a2)
    {
        return a1 + a2.ScalarValue;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle operator +(LinFloat64PolarAngle a1, ILinFloat64Angle a2)
    {
        var a1Cos = a1.CosValue;
        var a1Sin = a1.SinValue;
        var a2Cos = a2.CosValue;
        var a2Sin = a2.SinValue;
        var angleCos = a1Cos * a2Cos - a1Sin * a2Sin;
        var angleSin = a1Sin * a2Cos + a1Cos * a2Sin;
        
        return FromVector(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle operator +(ILinFloat64Angle a1, LinFloat64PolarAngle a2)
    {
        return a2 + a1;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle operator +(LinFloat64PolarAngle a1, LinFloat64PolarAngle a2)
    {
        var a1Cos = a1.CosValue;
        var a1Sin = a1.SinValue;
        var a2Cos = a2.CosValue;
        var a2Sin = a2.SinValue;
        var angleCos = a1Cos * a2Cos - a1Sin * a2Sin;
        var angleSin = a1Sin * a2Cos + a1Cos * a2Sin;
        
        return FromVector(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle operator +(LinFloat64PolarAngle a1, LinFloat64DirectedAngle a2)
    {
        return a1 + a2.RadiansValue;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle operator +(LinFloat64DirectedAngle a1, LinFloat64PolarAngle a2)
    {
        return a2 + a1.RadiansValue;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle operator -(double a1, LinFloat64PolarAngle a2)
    {
        var a1Cos = Math.Cos(a1);
        var a1Sin = Math.Sin(a1);
        var a2Cos = a2.CosValue;
        var a2Sin = a2.SinValue;
        var angleCos = a1Cos * a2Cos + a1Sin * a2Sin;
        var angleSin = a1Sin * a2Cos - a1Cos * a2Sin;
        
        return FromVector(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle operator -(IFloat64Scalar a1, LinFloat64PolarAngle a2)
    {
        return a1.ScalarValue - a2;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle operator -(LinFloat64PolarAngle a1, double a2)
    {
        var a1Cos = a1.CosValue;
        var a1Sin = a1.SinValue;
        var a2Cos = Math.Cos(a2);
        var a2Sin = Math.Sin(a2);
        var angleCos = a1Cos * a2Cos + a1Sin * a2Sin;
        var angleSin = a1Sin * a2Cos - a1Cos * a2Sin;
        
        return FromVector(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle operator -(LinFloat64PolarAngle a1, IFloat64Scalar a2)
    {
        return a1 - a2.ScalarValue;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle operator -(LinFloat64PolarAngle a1, ILinFloat64Angle a2)
    {
        var a1Cos = a1.CosValue;
        var a1Sin = a1.SinValue;
        var a2Cos = a2.CosValue;
        var a2Sin = a2.SinValue;
        var angleCos = a1Cos * a2Cos + a1Sin * a2Sin;
        var angleSin = a1Sin * a2Cos - a1Cos * a2Sin;
        
        return FromVector(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle operator -(ILinFloat64Angle a1, LinFloat64PolarAngle a2)
    {
        var a1Cos = a1.CosValue;
        var a1Sin = a1.SinValue;
        var a2Cos = a2.CosValue;
        var a2Sin = a2.SinValue;
        var angleCos = a1Cos * a2Cos + a1Sin * a2Sin;
        var angleSin = a1Sin * a2Cos - a1Cos * a2Sin;
        
        return FromVector(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle operator -(LinFloat64PolarAngle a1, LinFloat64PolarAngle a2)
    {
        var a1Cos = a1.CosValue;
        var a1Sin = a1.SinValue;
        var a2Cos = a2.CosValue;
        var a2Sin = a2.SinValue;
        var angleCos = a1Cos * a2Cos + a1Sin * a2Sin;
        var angleSin = a1Sin * a2Cos - a1Cos * a2Sin;
        
        return FromVector(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle operator -(LinFloat64PolarAngle a1, LinFloat64DirectedAngle a2)
    {
        return a1 - a2.RadiansValue;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle operator -(LinFloat64DirectedAngle a1, LinFloat64PolarAngle a2)
    {
        return a1.RadiansValue - a2;
    }


    // -------------------------------------------------------------------------
    // Core properties (interface implementation)
    // -------------------------------------------------------------------------

    public double CosValue { get; }

    public double SinValue { get; }

    public double TanValue => SinValue / CosValue;

    public double RadiansValue
    {
        get
        {
            var angle = Math.Atan2(SinValue, CosValue);

            return angle >= 0 ? angle : angle + Math.Tau;
        }
    }

    public double DegreesValue => RadiansValue * LinFloat64AngleExtensions.RadianToDegreeFactor;

    public bool IsClockWise => false;

    public bool IsCounterClockWise => true;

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

    public LinFloat64PolarAngle PolarAngle => this;
    
    // -------------------------------------------------------------------------
    // Constructors (private - use factory methods)
    // -------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private LinFloat64PolarAngle(double radians)
    {
        CosValue = Math.Cos(radians);
        SinValue = Math.Sin(radians);

        Debug.Assert(IsValid());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private LinFloat64PolarAngle(double angleCos, double angleSin)
    {
        CosValue = angleCos;
        SinValue = angleSin;

        Debug.Assert(IsValid());
    }

    // -------------------------------------------------------------------------
    // Validation
    // -------------------------------------------------------------------------
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsValid()
    {
        return CosValue.IsValid() &&
               SinValue.IsValid() &&
               (CosValue * CosValue + SinValue * SinValue).IsNearOne();
    }

    // -------------------------------------------------------------------------
    // Classification predicates
    // -------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsZero(double tolerance = Float64Utils.DefaultTolerance)
    {
        return CosValue.IsNearOne(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsFull(double tolerance = Float64Utils.DefaultTolerance)
    {
        return false;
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
        return (CosValue * CosValue + SinValue * SinValue).IsNearOne();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNearUnitVector(double tolerance = Float64Utils.DefaultTolerance)
    {
        return (CosValue * CosValue + SinValue * SinValue).IsNearOne(tolerance);
    }

    // -------------------------------------------------------------------------
    // Geometric transformations (interface implementation)
    // -------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64TurnAngle ToTurnAngle()
    {
        return LinFloat64TurnAngle.CCw(this);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64TurnAngle ToCCwTurnAngle()
    {
        return LinFloat64TurnAngle.CCw(this);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64TurnAngle ToCwTurnAngle()
    {
        return LinFloat64TurnAngle.Cw(this);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64PolarAngle ToPolarAngle()
    {
        return this;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64PolarAngle NegativeAngle()
    {
        return new LinFloat64PolarAngle(CosValue, -SinValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64PolarAngle OppositeAngle()
    {
        return new LinFloat64PolarAngle(-CosValue, -SinValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64PolarAngle RadiansAdd(double angle2)
    {
        var a2Cos = Math.Cos(angle2);
        var a2Sin = Math.Sin(angle2);
        var angleCos = CosValue * a2Cos - SinValue * a2Sin;
        var angleSin = SinValue * a2Cos + CosValue * a2Sin;
        
        return FromVector(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64PolarAngle RadiansSubtract(double angle2)
    {
        var a2Cos = Math.Cos(angle2);
        var a2Sin = Math.Sin(angle2);
        var angleCos = CosValue * a2Cos + SinValue * a2Sin;
        var angleSin = SinValue * a2Cos - CosValue * a2Sin;
        
        return FromVector(angleCos, angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64PolarAngle RadiansTimes(double scalingFactor)
    {
        if (scalingFactor == 0d) return Angle0;
        if (scalingFactor == 1d) return this;
        if (scalingFactor == -1d) return NegativeAngle();
        if (scalingFactor == 2d) return DoubleAngleFromCosSin(CosValue, SinValue);
        if (scalingFactor == 0.5d) return HalfAngleFromCosSin(CosValue, SinValue);

        return FromRadians(RadiansValue * scalingFactor);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64PolarAngle RadiansDivide(double scalingFactor)
    {
        // Removed DivideByZeroException. Let IEEE 754 natively return Infinity.
        if (scalingFactor == 1d) return this;
        if (scalingFactor == -1d) return NegativeAngle();
        if (scalingFactor == 2d) return HalfAngleFromCosSin(CosValue, SinValue);
        if (scalingFactor == 0.5d) return DoubleAngleFromCosSin(CosValue, SinValue);

        return FromRadians(RadiansValue / scalingFactor);
    }

    // -------------------------------------------------------------------------
    // Comparison
    // -------------------------------------------------------------------------
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CompareTo(LinFloat64PolarAngle other)
    {
        // Quadrant-based comparison avoids Atan2
        var q1 = QuadrantIndex();
        var q2 = other.QuadrantIndex();
        if (q1 != q2) return q1.CompareTo(q2);

        // Same quadrant: compare using cross-product (sin of difference)
        var cross = SinValue * other.CosValue - CosValue * other.SinValue;
        return cross.CompareTo(0);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CompareTo(object? obj)
    {
        return obj is LinFloat64PolarAngle other
            ? CompareTo(other)
            : throw new ArgumentException($"Object must be of type {nameof(LinFloat64PolarAngle)}");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CompareTo(ILinFloat64Angle? other)
    {
        if (other is null) return 1;
        if (other is LinFloat64PolarAngle polar) return CompareTo(polar);
        return RadiansValue.CompareTo(other.RadiansValue);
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
        return CosValue >= 0 
            ? SinValue >= 0 ? 0 : 3 
            : SinValue >= 0 ? 1 : 2;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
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
    // Formatting
    // -------------------------------------------------------------------------
    
    public override string ToString()
    {
        return $"{DegreesValue:G5} degrees";
    }
}