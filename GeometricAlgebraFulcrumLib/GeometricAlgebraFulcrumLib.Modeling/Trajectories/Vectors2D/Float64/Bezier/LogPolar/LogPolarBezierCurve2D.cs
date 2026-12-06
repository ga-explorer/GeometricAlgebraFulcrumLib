using System.Diagnostics;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Bernstein;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Bounding.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;

namespace GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier.LogPolar;

public sealed class LogPolarBezierCurve2D :
    Float64Path2D,
    IFloat64BoundedShape2D
{
    public static LogPolarBezierCurve2D FromPolygon(IReadOnlyList<LogPolarScalingRotor2D> controlPolygon, double tolerance = Float64Utils.DefaultTolerance)
    {
        var degree = controlPolygon.Count - 1;

        if (degree < 0)
            throw new ArgumentException();

        var scalingFactorLog = new double[degree + 1];
        var rotationAngle = new double[degree + 1];

        var i = 0;
        foreach (var p in controlPolygon)
        {
            scalingFactorLog[i] = p.ScalingFactorLog;
            rotationAngle[i] = p.TurnAngle.RadiansValue;

            i++;
        }

        return new LogPolarBezierCurve2D(
            BernsteinPolynomial.Create(scalingFactorLog),
            BernsteinPolynomial.Create(rotationAngle),
            false,
            tolerance
        );
    }

    public static LogPolarBezierCurve2D Create(BernsteinPolynomial scalingFactorLog, BernsteinPolynomial rotationAngle, double tolerance = Float64Utils.DefaultTolerance)
    {
        return new LogPolarBezierCurve2D(
            scalingFactorLog, 
            rotationAngle, 
            false, 
            tolerance
        );
    }

    
    public double Tolerance { get; }
    
    /// <summary>
    /// Bernstein polynomial for the natural logarithm of the scaling factor
    /// </summary>
    public BernsteinPolynomial L { get; }

    /// <summary>
    /// Bernstein polynomial for the 1st derivative of the natural logarithm of
    /// the scaling factor
    /// </summary>
    public BernsteinPolynomial LDt { get; }

    /// <summary>
    /// Bernstein polynomial for the 2nd derivative of the natural logarithm of
    /// the scaling factor
    /// </summary>
    public BernsteinPolynomial LDt2 { get; }

    /// <summary>
    /// Approximate Bernstein polynomial for the scaling factor
    /// </summary>
    public BernsteinPolynomial ExpL { get; }

    /// <summary>
    /// Bernstein polynomial for the rotation angle in radians
    /// </summary>
    public BernsteinPolynomial A { get; }

    /// <summary>
    /// Bernstein polynomial for the 1st derivative of the rotation angle
    /// </summary>
    public BernsteinPolynomial ADt { get; }

    /// <summary>
    /// Bernstein polynomial for the 2nd derivative of the rotation angle
    /// </summary>
    public BernsteinPolynomial ADt2 { get; }

    /// <summary>
    /// Approximate Bernstein polynomial for the cos of the rotation angle
    /// </summary>
    public BernsteinPolynomial CosA { get; }

    /// <summary>
    /// Approximate Bernstein polynomial for the sin of the rotation angle
    /// </summary>
    public BernsteinPolynomial SinA { get; }

    /// <summary>
    /// Approximate Bernstein polynomial for the x component of the curve
    /// </summary>
    public BernsteinPolynomial X { get; }

    /// <summary>
    /// Approximate Bernstein polynomial for the y component of the curve
    /// </summary>
    public BernsteinPolynomial Y { get; }

    /// <summary>
    /// Approximate Bernstein polynomial for the 1st derivative of the x component of the curve
    /// </summary>
    public BernsteinPolynomial XDt { get; }

    /// <summary>
    /// Approximate Bernstein polynomial for the 1st derivative of the y component of the curve
    /// </summary>
    public BernsteinPolynomial YDt { get; }

    /// <summary>
    /// Approximate Bernstein polynomial for the 2nd derivative of the x component of the curve
    /// </summary>
    public BernsteinPolynomial XDt2 { get; }

    /// <summary>
    /// Approximate Bernstein polynomial for the 2nd derivative of the y component of the curve
    /// </summary>
    public BernsteinPolynomial YDt2 { get; }

    public bool IntersectionTestsEnabled
        => true;


    private LogPolarBezierCurve2D(BernsteinPolynomial scalingFactorLog, BernsteinPolynomial rotationAngle, bool isPeriodic = false, double tolerance = Float64Utils.DefaultTolerance)
        : base(Float64ScalarRange.ZeroToOne, isPeriodic)
    {
        Tolerance = tolerance;
            
        (L, A) = BernsteinPolynomial.SimplifyToEqualDegree(
            scalingFactorLog,
            rotationAngle,
            tolerance
        );
        
        (LDt, ADt) = BernsteinPolynomial.SimplifyToEqualDegree(
            L.Derivative(),
            A.Derivative(),
            tolerance
        );

        (LDt2, ADt2) = BernsteinPolynomial.SimplifyToEqualDegree(
            LDt.Derivative(),
            ADt.Derivative(),
            tolerance
        );
        
        ExpL = L.Exp().Simplify(tolerance);
        CosA = A.Cos().Simplify(tolerance);
        SinA = A.Sin().Simplify(tolerance);

        (X, Y) = BernsteinPolynomial.SimplifyToEqualDegree(
            ExpL * CosA,
            ExpL * SinA,
            tolerance
        );

        (XDt, YDt) = BernsteinPolynomial.SimplifyToEqualDegree(
            ExpL * (LDt * CosA - ADt * SinA),
            ExpL * (LDt * SinA + ADt * CosA),
            tolerance
        );

        var term1 = LDt2 + LDt.Square() - ADt.Square();
        var term2 = ADt2 + 2 * LDt * ADt;

        (XDt2, YDt2) = BernsteinPolynomial.SimplifyToEqualDegree(
            ExpL * (term1 * CosA - term2 * SinA),
            ExpL * (term1 * SinA + term2 * CosA),
            tolerance
        );

    }
    

    public override bool IsValid()
    {
        throw new NotImplementedException();
    }

    
    public double GetScalingFactor(double t)
    {
        return LogPolarScalingRotor2D.ClampScalingFactor(L.GetValue(t).Exp());
    }
        
    public double GetScalingFactorLog(double t)
    {
        return L.GetValue(t);
    }

    public LinFloat64TurnAngle GetTurnAngle(double t)
    {
        return LinFloat64TurnAngle.FromRadians(A.GetValue(t));
    }

    public LogPolarScalingRotor2D GetLogPolarScalingRotor(double t)
    {
        return LogPolarScalingRotor2D.FromLogPolar(
            L.GetValue(t),
            A.GetValue(t)
        );
    }

    public override LinFloat64Vector2D GetValue(double t)
    {
        var scalingFactor =
            LogPolarScalingRotor2D.ClampScalingFactor(L.GetValue(t).Exp());

        var (angleCos, angleSin) =
            LinFloat64TurnAngle.FromRadians(A.GetValue(t));

        return LinFloat64Vector2D.Create(
            scalingFactor * angleCos,
            scalingFactor * angleSin
        );
    }
    
    public override LinFloat64Vector2D GetDerivative1Value(double t)
    {
        var l = L.GetValue(t);
        var lDt = LDt.GetValue(t);

        var a = A.GetValue(t);
        var aDt = ADt.GetValue(t);

        var r = l.Exp();
        var (aCos, aSin) =
            LinFloat64TurnAngle.FromRadians(a);

        var xDt = r * (lDt * aCos - aDt * aSin);
        var yDt = r * (lDt * aSin + aDt * aCos);

        return LinFloat64Vector2D.Create(xDt, yDt);
    }

    public override LinFloat64Vector2D GetDerivative2Value(double t)
    {
        var l = L.GetValue(t);
        var lDt = LDt.GetValue(t);
        var lDt2 = LDt2.GetValue(t);

        var a = A.GetValue(t);
        var aDt = ADt.GetValue(t);
        var aDt2 = ADt2.GetValue(t);

        var r = l.Exp();
        var (aCos, aSin) =
            LinFloat64TurnAngle.FromRadians(a);

        // (l'' + l'^2 − θ'^2)
        var term1 = lDt2 + lDt * lDt - aDt * aDt;

        // (2 l' θ' + θ'')
        var term2 = 2.0 * lDt * aDt + aDt2;

        var xDt2 = r * (term1 * aCos - term2 * aSin);
        var yDt2 = r * (term1 * aSin + term2 * aCos);

        return LinFloat64Vector2D.Create(xDt2, yDt2);
    }

    public double GetCurvature(double t)
    {
        // Log-radius and derivatives
        var l    = L.GetValue(t);
        var lDt  = LDt.GetValue(t);
        var lDt2 = LDt2.GetValue(t);

        // Angle and derivatives
        var a    = A.GetValue(t);
        var aDt  = ADt.GetValue(t);
        var aDt2 = ADt2.GetValue(t);

        var r = l.Exp();
        var (aCos, aSin) = LinFloat64TurnAngle.FromRadians(a);

        // ---------- First derivatives ----------
        var xDt = r * (lDt * aCos - aDt * aSin);
        var yDt = r * (lDt * aSin + aDt * aCos);

        // ---------- Second derivatives ----------
        var term1 = lDt2 + lDt * lDt - aDt * aDt;   // (u'' + u'^2 − θ'^2)
        var term2 = 2.0 * lDt * aDt + aDt2;         // (2u'θ' + θ'')

        var xDt2 = r * (term1 * aCos - term2 * aSin);
        var yDt2 = r * (term1 * aSin + term2 * aCos);

        // ---------- Stable curvature ----------
        var speed2 = xDt * xDt + yDt * yDt;

        // Threshold for very small speed^2
        if (speed2 < Tolerance)
        {
            // Velocity is almost zero -> curvature undefined.
            // Safe fallback returning zero prevents NaN blow-up.
            return 0.0;
        }

        var speed = Math.Sqrt(speed2);
        var denom = speed2 * speed;       // = |v|^3, numerically stable

        var cross = xDt * yDt2 - yDt * xDt2;

        return cross / denom;
    }
    
    public override Float64Path2D ToFinitePath()
    {
        return IsFinite
            ? this
            : new LogPolarBezierCurve2D(
                L, 
                A, 
                false, 
                Tolerance
            );
    }

    public override Float64Path2D ToPeriodicPath()
    {
        return IsPeriodic
            ? this
            : new LogPolarBezierCurve2D(
                L, 
                A, 
                true, 
                Tolerance
            );
    }
    
    public IReadOnlyList<LogPolarScalingRotor2D> GetControlScalingRotors()
    {
        Debug.Assert(L.Degree == A.Degree);

        return (L.Degree + 1).GetRange(i =>
            LogPolarScalingRotor2D.FromLogPolar(
                L.Coeffs[i],
                A.Coeffs[i]
            )
        ).ToArray();
    }

    
    public Float64BoundingBox2D GetBoundingBox()
    {
        return GetBoundingBox(Float64Utils.DefaultTolerance);
    }

    public Float64BoundingBox2D GetBoundingBox(double tolerance)
    {
        var (xMin, xMax) = X.GetMinMaxValues(tolerance);
        var (yMin, yMax) = Y.GetMinMaxValues(tolerance);

        return Float64BoundingBox2D.Containing(xMin, yMin, xMax, yMax);
    }

    public Float64BoundingBoxComposer2D GetBoundingBoxComposer()
    {
        return GetBoundingBox().GetBoundingBoxComposer();
    }


    public Float64Polyline2D ToAdaptivePolyline(SamplingOptions? samplingOptions = null)
    {
        samplingOptions ??= new SamplingOptions();

        return new Float64Polyline2D(
            GetAdaptiveTimeSamples(samplingOptions).Select(GetPoint)
        );
    }

    public Float64Polyline2D ToUniformTimePolyline(int sampleCount)
    {
        if (sampleCount < 2)
            throw new ArgumentException("Sample count must be at least 2", nameof(sampleCount));

        return new Float64Polyline2D(
            GetUniformTimeSamples(sampleCount).Select(GetPoint)
        );
    }

    public Float64Polyline2D ToUniformArcLengthPolyline(int sampleCount)
    {
        if (sampleCount < 2)
            throw new ArgumentException("Sample count must be at least 2", nameof(sampleCount));

        return new Float64Polyline2D(
            GetUniformArcLengthTimeSamples(sampleCount).Select(GetPoint)
        );
    }


    public IReadOnlyList<double> FindCuspTimeValues(double tolerance = Float64Utils.DefaultTolerance)
    {
        // Root sets for u'(t) and a'(t)
        var uDtRoots = LDt.FindRoots(tolerance);
        var aDtRoots = ADt.FindRoots(tolerance);

        // A cusp occurs when both derivatives vanish at (approximately) the same t.
        var cuspTimes = new List<double>();

        foreach (var ru in uDtRoots)
        {
            foreach (var ra in aDtRoots)
            {
                if (ru.IsNearEqual(ra, 2 * tolerance)) 
                    cuspTimes.Add(0.5 * (ru + ra));
            }
        }

        return cuspTimes;
    }
    
    public bool HasCusps(double tolerance = Float64Utils.DefaultTolerance)
    {
        // Root sets for u'(t) and a'(t)
        var uDtRoots = LDt.FindRoots(tolerance);
        var aDtRoots = ADt.FindRoots(tolerance);

        // A cusp occurs when both derivatives vanish at (approximately) the same t.
        foreach (var ru in uDtRoots)
        {
            foreach (var ra in aDtRoots)
            {
                if (ru.IsNearEqual(ra, 2 * tolerance)) 
                    return true;
            }
        }

        return false;
    }
    
    public bool HasLoops(SamplingOptions? samplingOptions = null)
    {
        return ToAdaptivePolyline(samplingOptions).HasSelfIntersection();
    }


    public double GetMinDistanceToPoint(double px, double py, int samples = 20, double tolerance = Float64Utils.DefaultTolerance, int maxIter = 50)
    {
        var minDistSq = double.PositiveInfinity;

        // --- Endpoints ---
        {
            var (x0, y0) = GetValue(MinTime);
            var dx0 = x0 - px;
            var dy0 = y0 - py;
            minDistSq = Math.Min(minDistSq, dx0*dx0 + dy0*dy0);

            var (x1, y1) = GetValue(MaxTime);
            var dx1 = x1 - px;
            var dy1 = y1 - py;
            minDistSq = Math.Min(minDistSq, dx1*dx1 + dy1*dy1);
        }

        // --- Interior Newton iterations (multi-start sampling) ---
        for (var k = 0; k <= samples; k++)
        {
            var t = (double)k / samples;

            for (var iter = 0; iter < maxIter; iter++)
            {
                var (xt, yt) = GetValue(t);
                var (xDt, yDt) = GetDerivative1Value(t);

                var fx = xt - px;
                var fy = yt - py;

                var f = fx * xDt + fy * yDt; // derivative of squared distance

                if (Math.Abs(f) < tolerance)
                    break;

                var (xDt2, yDt2) = GetDerivative2Value(t);
                
                var df = xDt*xDt + yDt*yDt + fx*xDt2 + fy*yDt2;

                if (Math.Abs(df) > 1e-14)
                {
                    var newton = t - f / df;

                    if (newton is >= 0.0 and <= 1.0)
                        t = newton;
                    else
                        break;
                }
                else break;
            }

            // Evaluate distance candidate
            var (xs, ys) = GetValue(t);
            var dx = xs - px;
            var dy = ys - py;
            minDistSq = Math.Min(minDistSq, dx*dx + dy*dy);
        }

        return Math.Sqrt(minDistSq);
    }

    public double GetMinDistanceToLineSegment(double ax, double ay, double bx, double by, int samples = 20, double tolerance = Float64Utils.DefaultTolerance, int maxIter = 50)
    {
        var minDistSq = double.PositiveInfinity;

        var dx = bx - ax;
        var dy = by - ay;
        var dd = dx*dx + dy*dy;

        // --- Endpoints A and B vs curve ---
        minDistSq = Math.Min(minDistSq,
            Math.Pow(GetMinDistanceToPoint(ax, ay, samples, tolerance, maxIter), 2));

        minDistSq = Math.Min(minDistSq,
            Math.Pow(GetMinDistanceToPoint(bx, by, samples, tolerance, maxIter), 2));

        // --- Curve interior vs segment interior ---
        for (var k = 0; k <= samples; k++)
        {
            var t = (double)k / samples;

            for (var iter = 0; iter < maxIter; iter++)
            {
                var (xt, yt) = GetValue(t);
                var (xDt, yDt) = GetDerivative1Value(t);

                // Projection of P(t) onto segment AB
                var vx = xt - ax;
                var vy = yt - ay;

                var u = (vx*dx + vy*dy) / dd;
                u = Math.Clamp(u, 0.0, 1.0);

                var qx = ax + u * dx;
                var qy = ay + u * dy;

                // Newton residual
                var fx = xt - qx;
                var fy = yt - qy;

                var f = fx*xDt + fy*yDt;

                if (Math.Abs(f) < tolerance)
                    break;

                var (xDt2, yDt2) = GetDerivative2Value(t);
                
                var d2 = xDt*xDt + yDt*yDt + fx*xDt2 + fy*yDt2;

                if (Math.Abs(d2) > 1e-14)
                {
                    var newton = t - f / d2;
                    if (newton is >= 0 and <= 1) t = newton;
                    else break;
                }
                else break;
            }

            // Final candidate distance
            var (xt2, yt2) = GetValue(t);
            
            var vx2 = xt2 - ax;
            var vy2 = yt2 - ay;
            var u2 = (vx2*dx + vy2*dy) / dd;
            u2 = Math.Clamp(u2, 0.0, 1.0);

            var qx2 = ax + u2 * dx;
            var qy2 = ay + u2 * dy;

            var dx2 = xt2 - qx2;
            var dy2 = yt2 - qy2;

            minDistSq = Math.Min(minDistSq, dx2*dx2 + dy2*dy2);
        }

        return Math.Sqrt(minDistSq);
    }

}