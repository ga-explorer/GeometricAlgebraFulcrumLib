using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Bernstein;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Bounding.Float64;
using System.Diagnostics;

namespace GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier.LogPolar
{
    public sealed class LogPolarPhBezierCurve2D :
        Float64Path2D,
        ILogPolarPhBezierCurve,
        IFloat64BoundedShape2D
    {
        public new sealed class SamplingOptions :
            Float64AdaptiveSamplingOptions
        {
            // keep defaults; user can set MinLevel/MaxLevel/MaxChordError/MaxAngleRadians etc.
            // Add any PH-specific options here if needed later
        }

        public sealed class GeneratorData
        {
            public required BernsteinPolynomial U { get; init; }

            public required BernsteinPolynomial V { get; init; }

            public required BernsteinPolynomial W { get; init; }

            public required LogPolarScalingRotor2D P0 { get; init; }

            public required double S0 { get; init; }


            public void Deconstruct(out BernsteinPolynomial u, out BernsteinPolynomial v, out BernsteinPolynomial w, out LogPolarScalingRotor2D p0, out double s0)
            {
                u = U;
                v = V;
                w = W;
                p0 = P0;
                s0 = S0;
            }


        }


        /// <summary>
        /// Approximates a general 2D Bézier curve with a Pythagorean Hodograph (PH) curve.
        /// </summary>
        /// <param name="bezierCurve">The control points of the input Bézier curve.</param>
        /// <param name="generatorDegree">
        /// The degree of the generating polynomials u(t), v(t). 
        /// The resulting PH curve will have degree 2*m + 1. 
        /// (e.g., m=2 yields a degree 5 PH curve).
        /// </param>
        /// <param name="sampleCount">Number of samples for the Least Squares fit (use approx 20-50).</param>
        /// <returns>A new PhBezierCurve2D approximating the shape and matching the endpoints.</returns>
        public static LogPolarPhBezierCurve2D FromBezier(LogPolarBezierCurve2D bezierCurve, int generatorDegree = -1, int sampleCount = 50)
        {
            var c1 = BezierCurve2D.Create(bezierCurve.L, bezierCurve.A);
            var c2 = PhBezierCurve2D.FromBezier(c1, generatorDegree, sampleCount);

            //var tValues = 0d.GetLinearRange(1d, 1024).ToArray();
            //var rmsError = Math.Sqrt(
            //    tValues.Sum(t => (c1.GetValue(t) - c2.GetValue(t)).L2NormSquared()) / tValues.Length
            //);

            var genData = new GeneratorData
            {
                U = c2.Generators.U,
                V = c2.Generators.V,
                W = c2.Generators.W,
                P0 = bezierCurve.GetLogPolarScalingRotor(0),
                S0 = 0
            };

            return new LogPolarPhBezierCurve2D(genData, bezierCurve.IsPeriodic, bezierCurve.Tolerance);
        }


        public GeneratorData Generators { get; }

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

        /// <summary>
        /// Approximate Bernstein polynomial for the arc-length of the curve
        /// </summary>
        public BernsteinPolynomial S { get; }

        /// <summary>
        /// Approximate Bernstein polynomial for the arc speed of the curve
        /// (1st derivative of arc-length)
        /// </summary>
        public BernsteinPolynomial SDt { get; }

        /// <summary>
        /// Approximate rational Bernstein polynomial for the bending energy density
        /// of the curve
        /// </summary>
        public RationalBernsteinPolynomial EnergyDensity 
        {
            get
            {
                field ??= ComputeEnergyDensity();

                return field;
            }
        }

        /// <summary>
        /// Approximate rational Bernstein polynomial for the curvature of the curve
        /// </summary>
        public RationalBernsteinPolynomial Kappa1 { get; }

        public bool IntersectionTestsEnabled
            => true;


        public double X0
            => X.GetValue(MinTime);

        public double X1
            => X.GetValue(MaxTime);

        public double Y0
            => Y.GetValue(MinTime);

        public double Y1
            => Y.GetValue(MaxTime);

        public double S0
            => Generators.S0;

        public double S1
            => GetArcLength(MaxTime);


        public LogPolarPhBezierCurve2D(GeneratorData generators, bool isPeriodic, double tolerance = Float64Utils.DefaultTolerance)
            : base(Float64ScalarRange.ZeroToOne, isPeriodic)
        {
            if (!double.IsFinite(tolerance) || tolerance < 0)
                throw new ArgumentException("Tolerance must be finite and non-negative", nameof(tolerance));

            Tolerance = tolerance;
            Generators = generators;

            var (uGen, vGen, wGen, p0, s0) =
                generators;

            // Precompute squares and sums
            var u2 = uGen.Square();
            var v2 = vGen.Square();
            var alpha = (u2 - v2).Simplify(tolerance);
            var beta = (uGen * vGen).Simplify(tolerance);
            var gamma = (u2 + v2).Simplify(tolerance);
            var gamma2 = gamma.Square();
            var gamma3 = gamma * gamma2;

            // Derivatives
            (LDt, ADt) = BernsteinPolynomial.SimplifyToEqualDegree(
                wGen * alpha,
                2 * wGen * beta,
                tolerance
            );

            (LDt2, ADt2) = BernsteinPolynomial.SimplifyToEqualDegree(
                LDt.Derivative(),
                ADt.Derivative(),
                tolerance
            );

            // Integrals with initial conditions
            (L, A) = BernsteinPolynomial.SimplifyToEqualDegree(
                LDt.Integral().Add(p0.ScalingFactorLog),
                ADt.Integral().Add(p0.TurnAngle.RadiansValue),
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

            SDt = (ExpL * wGen * gamma).Simplify(tolerance);
            S = SDt.Integral().Add(s0).Simplify(tolerance);

            // Curvature and energy density
            var alphaDt = alpha.Derivative();
            var betaDt = beta.Derivative();

            var alphaBetaSkew = alpha * betaDt - alphaDt * beta;
            var kappa1Numerator = alphaBetaSkew + wGen * beta * gamma2;
            var kappa1Denominator = ExpL * wGen * gamma3;

            Kappa1 = new RationalBernsteinPolynomial(
                kappa1Numerator,
                kappa1Denominator,
                tolerance
            );
        }

        private RationalBernsteinPolynomial ComputeEnergyDensity()
        {
            var (uGen, vGen, wGen, _, _) =
                Generators;

            // Precompute squares and sums
            var u2 = uGen.Square();
            var v2 = vGen.Square();
            var alpha = (u2 - v2).Simplify(Tolerance);
            var beta = (uGen * vGen).Simplify(Tolerance);
            var gamma = (u2 + v2).Simplify(Tolerance);
            var gamma2 = gamma.Square();
            var gamma3 = gamma * gamma2;

            var alphaDt = alpha.Derivative();
            var betaDt = beta.Derivative();

            var alphaBetaSkew = alpha * betaDt - alphaDt * beta;
            var kappa1Numerator = alphaBetaSkew + wGen * beta * gamma2;
            var kappa1Denominator = ExpL * wGen * gamma3;

            return new RationalBernsteinPolynomial(
                kappa1Numerator.Square(),
                kappa1Denominator * gamma2,
                Tolerance
            );
        }


        public override bool IsValid()
        {
            // Enhanced validation with comprehensive checks
            try
            {
                // Check polynomial degrees are consistent
                if (X.Degree != Y.Degree) return false;

                // Check for NaN or infinite values in coefficients
                if (X.Coeffs.Any(c => !double.IsFinite(c))) return false;
                if (Y.Coeffs.Any(c => !double.IsFinite(c))) return false;

                // Check arc length is non-decreasing
                var sampleCount = Math.Min(10, X.Degree + 1);
                var prevLength = S0;
                for (var i = 1; i <= sampleCount; i++)
                {
                    var t = (double)i / sampleCount;
                    var currentLength = GetArcLength(t);
                    if (currentLength < prevLength - Tolerance) return false;
                    prevLength = currentLength;
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        public override Float64Path2D ToFinitePath()
        {
            return IsFinite
                ? this
                : new LogPolarPhBezierCurve2D(Generators, false, Tolerance);
        }

        public override Float64Path2D ToPeriodicPath()
        {
            return IsPeriodic
                ? this
                : new LogPolarPhBezierCurve2D(Generators, true, Tolerance);
        }


        public double GetScalingFactor(double t)
        {
            return L.GetValue(t).Exp();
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
                L.GetValue(t).Exp();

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

        public override double GetArcLength()
        {
            // This is approximated
            return S.GetValue(MaxTime) - S.GetValue(MinTime);
        }

        public override double GetArcLength(double t)
        {
            t = TimeRange.Clamp(t);

            // This is approximated
            return S.GetValue(t);
        }

        public override double GetArcLength(double tMin, double tMax)
        {
            tMin = TimeRange.Clamp(tMin);
            tMax = TimeRange.Clamp(tMax);

            return Math.Abs(S.GetValue(tMax) - S.GetValue(tMin));
        }

        public override double GetArcSpeed(double t)
        {
            t = TimeRange.Clamp(t);

            // This is near-exact
            var expL = L.GetValue(t).Exp();
            var gamma =
                Generators.U.GetValue(t).Square() +
                Generators.V.GetValue(t).Square();

            return expL * Generators.W.GetValue(t) * gamma;

            // This is approximated
            //return SDt.GetValue(t);
        }

        public double GetCurvature(double t)
        {
            t = TimeRange.Clamp(t);

            // Log-radius and derivatives
            var l = L.GetValue(t);
            var lDt = LDt.GetValue(t);
            var lDt2 = LDt2.GetValue(t);

            // Angle and derivatives
            var a = A.GetValue(t);
            var aDt = ADt.GetValue(t);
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

            // This is approximate
            //return Kappa1.EvaluateAt(t);
        }

        public double GetEnergyDensity(double t)
        {
            t = TimeRange.Clamp(t);

            // This is approximate
            return EnergyDensity.EvaluateAt(t);
        }

        public double GetEnergy(double t)
        {
            t = TimeRange.Clamp(t);

            // This is approximate
            return EnergyDensity.Integrate(MinTime, t);
        }

        public double GetMaxCurvature()
        {
            try
            {
                var kappa1DtRoots =
                    Kappa1.DerivativeNumerator().FindRoots(Tolerance);

                // Include endpoints
                var candidateTimes = new List<double> { MinTime, MaxTime };

                candidateTimes.AddRange(
                    kappa1DtRoots.Where(t =>
                        t > MinTime + Tolerance && t < MaxTime - Tolerance
                    )
                );

                var kValues = candidateTimes
                    .Select(t =>
                    {
                        try { return Math.Abs(GetCurvature(t)); }
                        catch { return double.NaN; }
                    })
                    .Where(double.IsFinite)
                    .ToArray();

                return kValues.Length == 0 ? double.NaN : kValues.Max();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error computing max curvature: {ex.Message}");
                return double.NaN;
            }
        }

        public double GetMaxEnergy()
        {
            return GetEnergy(MaxTime);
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


        public IReadOnlyList<double> FindCuspTimeValues(double tolerance = Float64Utils.DefaultTolerance)
        {
            // Root intervals for x'(t) and y'(t)
            var xRoots = XDt.FindRoots(tolerance);
            var yRoots = YDt.FindRoots(tolerance);

            // Merge intervals that overlap (both derivatives vanish)
            var cuspTimes = new List<double>();

            foreach (var rx in xRoots)
                foreach (var ry in yRoots)
                {
                    if (rx.IsNearEqual(ry, 2 * tolerance))
                        cuspTimes.Add(0.5 * (rx + ry));
                }

            return cuspTimes;
        }

        public bool HasCusps(double tolerance = Float64Utils.DefaultTolerance)
        {
            // Root intervals for x'(t) and y'(t)
            var xRoots = XDt.FindRoots(tolerance);
            var yRoots = YDt.FindRoots(tolerance);

            // Merge intervals that overlap (both derivatives vanish)
            foreach (var rx in xRoots)
                foreach (var ry in yRoots)
                {
                    if (rx.IsNearEqual(ry, 2 * tolerance))
                        return true;
                }

            return false;
        }

        public bool HasLoops(SamplingOptions? samplingOptions = null)
        {
            return ToAdaptivePolyline(samplingOptions).HasSelfIntersection();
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


        public IReadOnlyList<double> GetAdaptiveTimeSamples(SamplingOptions samplingOptions)
        {
            var cuspTimeValues = FindCuspTimeValues().ToList();
            cuspTimeValues.Add(1);

            var parameters = new SortedSet<double> { 0.0, 1.0 };

            var t0 = 0d;
            foreach (var t1 in cuspTimeValues)
            {
                SubdivideRecursive(samplingOptions, 0, t0, t1, parameters);
                t0 = t1;
            }

            return parameters.ToArray();
        }

        private void SubdivideRecursive(SamplingOptions samplingOptions, int level, double t0, double t1, SortedSet<double> parameters)
        {
            var p0 = GetPoint(t0);
            var p1 = GetPoint(t1);

            var chord = (p1 - p0).L2Norm();
            var s0 = S.GetValue(t0);
            var s1 = S.GetValue(t1);
            var segLength = s1 - s0;

            // Handle degenerate segments
            if (chord < 1e-14 || segLength < 1e-14)
            {
                parameters.Add(t0);
                parameters.Add(t1);
                return;
            }

            var u0 = GetTangentVector(t0).VectorDivideByENorm();
            var u1 = GetTangentVector(t1).VectorDivideByENorm();

            var dotEnd = Math.Clamp(u0.X * u1.X + u0.Y * u1.Y, -1.0, 1.0);
            var angleEnd = Math.Acos(dotEnd);

            var tooSmallParam = Math.Abs(t1 - t0) <= samplingOptions.ParameterSpan;
            var levelReached = level >= samplingOptions.MaxDepth;
            var minLevelNeeded = level < samplingOptions.MinDepth;
            var arcChordGood = (segLength - chord) / chord <= samplingOptions.RelativeChordError;
            var angleGood = angleEnd <= samplingOptions.FrameAngleDifference.RadiansValue;

            if (minLevelNeeded || !levelReached && !(arcChordGood && angleGood) && !tooSmallParam)
            {
                // Subdivide further
                var tm = 0.5 * (t0 + t1);

                var pm = GetPoint(tm);
                var um = GetTangentVector(tm).VectorDivideByENorm();

                // Midpoint tangent angle checks
                var dotMid = Math.Clamp(u0.X * um.X + u0.Y * um.Y, -1.0, 1.0);
                var midAngle0 = Math.Acos(dotMid);

                dotMid = Math.Clamp(um.X * u1.X + um.Y * u1.Y, -1.0, 1.0);
                var midAngle1 = Math.Acos(dotMid);

                var angleBad =
                    midAngle0 > samplingOptions.FrameAngleDifference.RadiansValue ||
                    midAngle1 > samplingOptions.FrameAngleDifference.RadiansValue;

                // Chord improvement test
                var leftChord = (pm - p0).L2Norm();
                var rightChord = (p1 - pm).L2Norm();
                var totalChildChord = leftChord + rightChord;
                var improvement = totalChildChord - chord;
                var relativeImprovement = improvement / chord;

                if (!angleBad && relativeImprovement < samplingOptions.RelativeChordImprovement)
                {
                    parameters.Add(t0);
                    parameters.Add(t1);
                    return;
                }

                SubdivideRecursive(samplingOptions, level + 1, t0, tm, parameters);
                SubdivideRecursive(samplingOptions, level + 1, tm, t1, parameters);
                return;
            }

            parameters.Add(t0);
            parameters.Add(t1);
        }

        /// <summary>
        /// Enhanced arc length to parameter conversion with fallback to bisection
        /// </summary>
        private double ArcLengthToParameterRobust(double targetLength, int maxIterations, double tolerance)
        {
            var totalLength = S1 - S0;
            targetLength = Math.Clamp(targetLength, 0, totalLength);

            if (Math.Abs(targetLength) < tolerance) return MinTime;
            if (Math.Abs(targetLength - totalLength) < tolerance) return MaxTime;

            // Initial guess using linear interpolation in arc length
            var t0 = MinTime;
            var t1 = MaxTime;
            var t = MinTime + (targetLength / totalLength) * (MaxTime - MinTime);

            // Newton-Raphson with fallback to bisection
            for (var iter = 0; iter < maxIterations; iter++)
            {
                var currentLength = GetArcLength(t) - S0;
                var error = currentLength - targetLength;

                if (Math.Abs(error) < tolerance)
                    return t;

                var speed = GetArcSpeed(t);

                // Use Newton step if derivative is sufficiently large
                if (Math.Abs(speed) > tolerance)
                {
                    var newtonStep = t - error / speed;

                    // Check if Newton step is within bounds and reduces error
                    if (newtonStep >= MinTime && newtonStep <= MaxTime)
                    {
                        var newError = Math.Abs(GetArcLength(newtonStep) - S0 - targetLength);
                        if (newError < Math.Abs(error))
                        {
                            t = newtonStep;
                            continue;
                        }
                    }
                }

                // Fall back to bisection
                if (error > 0)
                    t1 = t;
                else
                    t0 = t;

                t = 0.5 * (t0 + t1);
            }

            return t;
        }

        /// <summary>
        /// Resample the curve into equally spaced points in arc length.
        /// </summary>
        /// <returns>The parameter values at the sample points</returns>
        public override IReadOnlyList<double> GetUniformArcLengthTimeSamples(int sampleCount)
        {
            if (sampleCount < 2)
                throw new ArgumentException("Sample count must be at least 2", nameof(sampleCount));

            var arcSamples =
                S.GetValue(MinTime).GetLinearRange(
                    S.GetValue(MaxTime),
                    sampleCount,
                    IsPeriodic
                ).ToArray();

            // Invert arc length → parameters using robust method
            return arcSamples.Select(s => ArcLengthToParameterRobust(s, maxIterations: 20, tolerance: Tolerance)).ToArray();
        }

    }
}
