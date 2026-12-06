using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;

/// <summary>
/// Defines the contract for all float64 angle types in the linear algebra framework.
/// This interface replaces the former abstract record ILinFloat64Angle to enable
/// efficient readonly record struct implementations.
/// </summary>
public interface ILinFloat64Angle :
    ILinFloat64PolarVector2D,
    IComparable<ILinFloat64Angle>,
    IComparable
{
    // -------------------------------------------------------------------------
    // Directional properties (must be implemented by each struct)
    // -------------------------------------------------------------------------

    bool IsClockWise { get; }

    bool IsCounterClockWise { get; }

    // -------------------------------------------------------------------------
    // Core trigonometric properties
    // -------------------------------------------------------------------------

    double SinValue { get; }

    double CosValue { get; }

    double TanValue { get; }

    double RadiansValue { get; }

    double DegreesValue { get; }
    
    // -------------------------------------------------------------------------
    // Trigonometric values
    // -------------------------------------------------------------------------

    double Cos();

    double Sin();

    double Tan();

    double Sec();

    double Csc();

    double Cot();

    double CosSquared();

    double SinSquared();

    double TanSquared();

    double SecSquared();

    double CscSquared();

    double CotSquared();

    // -------------------------------------------------------------------------
    // Rational Trigonometry
    // -------------------------------------------------------------------------

    double RtSpread();

    double RtCross();

    double RtTwist();
    
    // -------------------------------------------------------------------------
    // Unit conversions
    // -------------------------------------------------------------------------

    double Radians();

    double Degrees();

    double ArcRatio();

    // -------------------------------------------------------------------------
    // Quadrant
    // -------------------------------------------------------------------------

    int QuadrantIndex();

    double GetComponent(int index);
    
    // -------------------------------------------------------------------------
    // Classification predicates
    // -------------------------------------------------------------------------
    
    bool IsZero(double tolerance = Float64Utils.DefaultTolerance);
    
    bool IsFull(double tolerance = Float64Utils.DefaultTolerance);

    bool IsZeroOrFull(double tolerance = Float64Utils.DefaultTolerance);
    
    bool IsRight(double tolerance = Float64Utils.DefaultTolerance);
    
    bool IsStraight(double tolerance = Float64Utils.DefaultTolerance);
    
    bool IsAcute(double tolerance = Float64Utils.DefaultTolerance);
    
    bool IsObtuse(double tolerance = Float64Utils.DefaultTolerance);
    
    bool IsReflex(double tolerance = Float64Utils.DefaultTolerance);


    LinFloat64PolarAngle ToPolarAngle();

}

public interface ILinFloat64Angle<out TAngle> :
    ILinFloat64Angle where TAngle : ILinFloat64Angle<TAngle>
{
    // -------------------------------------------------------------------------
    // Geometric transformation methods (must be implemented by each struct)
    // -------------------------------------------------------------------------
    
    TAngle NegativeAngle();

    TAngle OppositeAngle();

    TAngle RadiansAdd(double radians);

    TAngle RadiansSubtract(double radians);

    TAngle RadiansTimes(double scalingFactor);

    TAngle RadiansDivide(double scalingFactor);
}