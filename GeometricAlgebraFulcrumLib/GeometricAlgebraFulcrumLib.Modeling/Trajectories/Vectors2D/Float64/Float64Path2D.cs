using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.AffineMaps.Space1D;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.AffineMaps.Space2D;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Basic;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Mapped;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Frames.Space2D;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.AffineMaps;
// ReSharper disable InvalidXmlDocComment

namespace GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64
{
    /// <summary>
    ///   <para>
    ///     Abstract base class for parametric 2D curves <c>r(t) = (x(t), y(t))</c>
    ///     sampled at <c>double</c> precision, where <c>t</c> belongs to a finite or
    ///     periodic time range <see cref="TimeRange"/>.
    ///   </para>
    ///   <para>
    ///     The class is the central abstraction for 2D trajectory modeling in the
    ///     GeometricAlgebraFulcrumLib library. Concrete subclasses provide the
    ///     actual evaluation logic via the (inherited) <c>GetValue</c> method;
    ///     this base class layers on top of it:
    ///   </para>
    ///   <list type="bullet">
    ///     <item>Numerical first- and second-order differentiation with boundary-aware
    ///           finite differences and a MathNet fallback for interior points.</item>
    ///     <item>Conversion to a pair of scalar signals (the X and Y components).</item>
    ///     <item>Value-range discovery with memoization.</item>
    ///     <item>Arc-speed <c>‖r'(t)‖</c> and arc-length integration via either
    ///           5- or 7-point Gauss-Legendre quadrature or adaptive Simpson's rule.</item>
    ///     <item>Inverse arc-length-to-time mapping via Newton-Raphson with a bisection
    ///           fallback.</item>
    ///     <item>Frenet-Serret local frame computation for curvature-aware analysis.</item>
    ///     <item>Adaptive time sampling driven by chord-error and tangent-angle
    ///           criteria, plus uniform-time and uniform-arc-length sampling.</item>
    ///     <item>A rich set of time-domain and value-domain affine transformations
    ///           that automatically compose when applied in sequence.</item>
    ///   </list>
    ///   <para>
    ///     <b>Design notes.</b> The class is <c>abstract</c>; instantiation requires
    ///     a concrete subclass. The primary-constructor parameters
    ///     <paramref name="timeRange"/> and <paramref name="isPeriodic"/> are
    ///     forwarded to the <see cref="Float64Trajectory{T}"/> base class which
    ///     provides the canonical <c>TimeRange</c>, <c>IsPeriodic</c>,
    ///     <c>MinTime</c>, <c>MaxTime</c>, <c>MidTime</c> and time-clamping
    ///     infrastructure.
    ///   </para>
    /// </summary>
    public abstract class Float64Path2D(Float64ScalarRange timeRange, bool isPeriodic) :
        Float64Trajectory<LinFloat64Vector2D>(timeRange, isPeriodic)
    {
        // =====================================================================
        //                          NESTED TYPES
        // =====================================================================

        #region Nested Types

        /// <summary>
        ///   <para>
        ///     Configurable options that govern both adaptive sampling and numerical
        ///     arc-length integration for a <see cref="Float64Path2D"/>.
        ///   </para>
        ///   <para>
        ///     Inherits from <see cref="Float64AdaptiveSamplingOptions"/> which supplies
        ///     the geometric subdivision criteria (max depth, min depth, parameter span,
        ///     relative chord error, frame angle difference, relative chord improvement).
        ///     This subclass adds two integration-specific knobs:
        ///   </para>
        ///   <list type="bullet">
        ///     <item><see cref="IntegrationMode"/>: selects the quadrature scheme
        ///           used by <see cref="GetArcLengthNumerical"/>.</item>
        ///     <item><see cref="MaxSimpsonRecursionDepth"/>: caps the recursion depth
        ///           of the adaptive Simpson integrator (default 15).</item>
        ///   </list>
        /// </summary>
        public sealed class SamplingOptions :
            Float64AdaptiveSamplingOptions
        {
            /// <summary>
            ///   <para>
            ///     The quadrature rule to use for numerical arc-length integration.
            ///   </para>
            ///   <para>
            ///     <b>Default.</b> <see cref="Float64IntegrationMode.GaussLegendre7"/> —
            ///     7-point Gauss-Legendre, exact for polynomials of degree up to 13.
            ///     This is the right balance of accuracy and cost for typical smooth
            ///     trajectories where <c>‖r'(t)‖</c> is well-approximated by a
            ///     low-degree polynomial on the integration subinterval.
            ///   </para>
            /// </summary>
            public Float64IntegrationMode IntegrationMode { get; set; }
                = Float64IntegrationMode.GaussLegendre7;

            /// <summary>
            ///   <para>
            ///     Maximum recursion depth for the adaptive Simpson integrator.
            ///   </para>
            ///   <para>
            ///     Each subdivision halves the subinterval; depth <c>d</c> permits
            ///     up to <c>2^d</c> subintervals in the worst case. A value of
            ///     <c>15</c> allows up to <c>32768</c> subintervals — far more than
            ///     is typically required, providing a generous safety margin.
            ///   </para>
            /// </summary>
            public int MaxSimpsonRecursionDepth { get; set; } = 15;
        }

        #endregion

        // =====================================================================
        //              TRAJECTORY-CONVERSION IMPLEMENTATION
        // =====================================================================

        #region Trajectory Conversion

        /// <summary>
        ///   <para>
        ///     Converts this trajectory to its finite (non-periodic) form.
        ///   </para>
        ///   <para>
        ///     Implements the <see cref="IFloat64Trajectory"/>-level contract by
        ///     delegating to the strongly-typed <see cref="ToFinitePath"/>.
        ///   </para>
        /// </summary>
        /// <returns>A finite <see cref="Float64Path2D"/> equivalent to this instance.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override IFloat64Trajectory ToFinite()
        {
            return ToFinitePath();
        }

        /// <summary>
        ///   <para>
        ///     Converts this trajectory to its periodic form.
        ///   </para>
        ///   <para>
        ///     Implements the <see cref="IFloat64Trajectory"/>-level contract by
        ///     delegating to the strongly-typed <see cref="ToPeriodicPath"/>.
        ///   </para>
        /// </summary>
        /// <returns>A periodic <see cref="Float64Path2D"/> equivalent to this instance.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override IFloat64Trajectory ToPeriodic()
        {
            return ToPeriodicPath();
        }

        /// <summary>
        ///   <para>
        ///     Returns a finite (non-periodic) version of this path. Subclasses
        ///     determine how the conversion is performed (e.g., by clamping the
        ///     time range or by re-wrapping a periodic signal).
        ///   </para>
        /// </summary>
        /// <returns>A finite <see cref="Float64Path2D"/>.</returns>
        public abstract Float64Path2D ToFinitePath();

        /// <summary>
        ///   <para>
        ///     Returns a periodic version of this path. Subclasses determine how
        ///     the conversion is performed (e.g., by extending the time range or
        ///     by repeating the trajectory).
        ///   </para>
        /// </summary>
        /// <returns>A periodic <see cref="Float64Path2D"/>.</returns>
        public abstract Float64Path2D ToPeriodicPath();

        #endregion

        // =====================================================================
        //          SCALAR-COMPONENT DECOMPOSITION & VALUE-RANGE
        // =====================================================================

        #region Scalar Components & Value Range

        /// <summary>
        ///   <para>
        ///     Decomposes this 2D path into a pair of scalar signals representing
        ///     the X and Y components.
        ///   </para>
        ///   <para>
        ///     Each scalar signal is constructed in either "finite" or "periodic"
        ///     mode to match the periodicity of this path. The signals carry
        ///     their first and second derivatives as closures over the
        ///     corresponding components of <see cref="GetDerivative1Value"/>
        ///     and <see cref="GetDerivative2Value"/>; this enables downstream
        ///     consumers (e.g., scalar value-range finders) to use analytic
        ///     derivatives when available.
        ///   </para>
        /// </summary>
        /// <returns>A pair of scalar signals (X component first, Y second).</returns>
        public virtual Pair<Float64ScalarSignal> GetScalarComponents()
        {
            // ---- Finite (non-periodic) path: wrap each component as a finite signal. ----
            if (IsFinite)
                return new Pair<Float64ScalarSignal>(
                    Float64ScalarSignal.FiniteComputed(
                        TimeRange,
                        t => GetValue(t).Item1,
                        t => GetDerivative1Value(t).Item1,
                        t => GetDerivative2Value(t).Item1
                    ),

                    Float64ScalarSignal.FiniteComputed(
                        TimeRange,
                        t => GetValue(t).Item2,
                        t => GetDerivative1Value(t).Item2,
                        t => GetDerivative2Value(t).Item2
                    )
                );

            // ---- Periodic path: wrap each component as a periodic signal. ----
            return new Pair<Float64ScalarSignal>(
                Float64ScalarSignal.PeriodicComputed(
                    TimeRange,
                    t => GetValue(t).Item1,
                    t => GetDerivative1Value(t).Item1,
                    t => GetDerivative2Value(t).Item1
                ),

                Float64ScalarSignal.PeriodicComputed(
                    TimeRange,
                    t => GetValue(t).Item2,
                    t => GetDerivative1Value(t).Item2,
                    t => GetDerivative2Value(t).Item2
                )
            );
        }

        /// <summary>
        ///   <para>
        ///     Lazily-computed cache of the value range (bounding box) of this path.
        ///   </para>
        ///   <para>
        ///     <b>Null</b> until the first call to <see cref="GetValueRange"/>,
        ///     after which it holds the cached result so subsequent calls are O(1).
        ///   </para>
        /// </summary>
        private Pair<Float64ScalarRange>? _valueRange;

        /// <summary>
        ///   <para>
        ///     Computes the value range (the X and Y bounding intervals) of this
        ///     path over its entire <see cref="TimeRange"/> by delegating to the
        ///     scalar components' value-range finders.
        ///   </para>
        ///   <para>
        ///     <b>Note.</b> This method always recomputes; for a cached result use
        ///     <see cref="GetValueRange"/>.
        ///   </para>
        /// </summary>
        /// <returns>A pair of scalar ranges (X range, Y range).</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual Pair<Float64ScalarRange> FindValueRange()
        {
            var (s1, s2) =
                GetScalarComponents();

            return new Pair<Float64ScalarRange>(
                s1.GetValueRange(),
                s2.GetValueRange()
            );
        }

        /// <summary>
        ///   <para>
        ///     Computes the value range of this path over the sub-interval
        ///     <c>[<paramref name="minTime"/>, <paramref name="maxTime"/>]</c>.
        ///   </para>
        ///   <para>
        ///     <b>Note.</b> No periodicity wrapping is applied; the caller is
        ///     responsible for ensuring the sub-interval lies within
        ///     <see cref="TimeRange"/>.
        ///   </para>
        /// </summary>
        /// <param name="minTime">Lower bound of the sub-interval.</param>
        /// <param name="maxTime">Upper bound of the sub-interval.</param>
        /// <returns>A pair of scalar ranges (X range, Y range) on the sub-interval.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual Pair<Float64ScalarRange> FindValueRange(double minTime, double maxTime)
        {
            var (s1, s2) =
                GetScalarComponents();

            return new Pair<Float64ScalarRange>(
                s1.FindValueRange(minTime, maxTime),
                s2.FindValueRange(minTime, maxTime)
            );
        }

        /// <summary>
        ///   <para>
        ///     Returns the cached value range of this path, computing and storing
        ///     it on first access.
        ///   </para>
        ///   <para>
        ///     Uses the null-coalescing-assignment operator so the cache is
        ///     populated exactly once across the lifetime of the instance.
        ///     Thread-safety is <b>not</b> guaranteed — concurrent first-access
        ///     may compute the range twice (the redundant result is discarded).
        ///   </para>
        /// </summary>
        /// <returns>The cached pair of scalar ranges (X range, Y range).</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Pair<Float64ScalarRange> GetValueRange()
        {
            _valueRange ??= FindValueRange();

            return _valueRange;
        }

        #endregion

        // =====================================================================
        //                  NUMERICAL DIFFERENTIATION
        // =====================================================================

        #region Numerical Differentiation

        /// <summary>
        ///   <para>
        ///     Numerically approximates the first derivative <c>r'(t)</c> at the
        ///     parameter <paramref name="t"/>.
        ///   </para>
        ///   <para>
        ///     <b>Boundary handling.</b> Near the path's time endpoints (within
        ///     <c>16·ε</c> of <see cref="MinTime"/> or <see cref="MaxTime"/>),
        ///     forward or backward finite differences are used to avoid sampling
        ///     outside the valid range. The step size <c>ε = 2^-39 ≈ 1.82e-12</c>
        ///     is chosen so that <c>ε²</c> (the second-order truncation error)
        ///     is near the limit of <c>double</c> precision and so that
        ///     <c>16·ε</c> is still comfortably below the typical trajectory scale.
        ///   </para>
        ///   <para>
        ///     <b>Interior handling.</b> For interior points, the method delegates
        ///     to <c>MathNet.Numerics.Differentiate.Derivative</c>, which uses a
        ///     high-precision central-difference formula with Richardson
        ///     extrapolation. This produces derivatives accurate to roughly
        ///     <c>O(ε²)</c> for smooth inputs.
        ///   </para>
        ///   <para>
        ///     <b>Periodic paths.</b> For periodic paths, <c>t</c> is clamped into
        ///     <c>[<see cref="MinTime"/>, <see cref="MaxTime"/>]</c> and never
        ///     falls through to the boundary branches (the period wrap handles
        ///     the equivalent of "off-the-end" samples).
        ///   </para>
        /// </para>
        /// </summary>
        /// <param name="t">The parameter value at which to evaluate the derivative.</param>
        /// <returns>The numerically-approximated first derivative vector.</returns>
        public LinFloat64Vector2D GetDerivative1ValueNumerical(double t)
        {
            // Finite paths reject out-of-range t with a zero vector. This is
            // a deliberate design choice that lets callers blindly probe beyond
            // the trajectory's domain without throwing.
            if (IsFinite && !TimeRange.Contains(t))
                return LinFloat64Vector2D.Zero;

            // ε is chosen near sqrt(machine-epsilon) so the truncation error of
            // the finite-difference quotient O(ε²) and the round-off error
            // O(1/ε) roughly balance.
            var epsilon = Math.Pow(2, -39); // Near 1.82e-12

            t = this.ClampTime(t);

            // ---- Forward difference near the left endpoint. ----
            // Used to avoid sampling at t - ε which would fall below MinTime.
            if (t < MinTime + 16 * epsilon)
                return (GetValue(t + epsilon) - GetValue(t)) / epsilon;

            // ---- Backward difference near the right endpoint. ----
            // Used to avoid sampling at t + ε which would exceed MaxTime.
            if (t > MaxTime - 16 * epsilon)
                return (GetValue(t) - GetValue(t - epsilon)) / epsilon;

            // ---- Interior: use MathNet's central-difference with Richardson extrapolation. ----
            var x = MathNet.Numerics.Differentiate.Derivative(
                t1 => GetValue(t1).Item1, t, 1
            );

            var y = MathNet.Numerics.Differentiate.Derivative(
                t1 => GetValue(t1).Item2, t, 1
            );

            return LinFloat64Vector2D.Create(x, y);
        }

        /// <summary>
        ///   <para>
        ///     Numerically approximates the second derivative <c>r''(t)</c> at
        ///     the parameter <paramref name="t"/> by applying a second
        ///     finite-difference pass over the (already numerical) first derivative.
        ///   </para>
        ///   <para>
        ///     <b>Accuracy note.</b> Because the first derivative is itself a
        ///     numerical approximation, the second derivative loses roughly one
        ///     order of precision. For applications requiring high-accuracy
        ///     second derivatives (e.g., curvature analysis), subclasses should
        ///     override <see cref="GetDerivative2Value"/> to provide an analytic
        ///     formula.
        ///   </para>
        /// </summary>
        /// <param name="t">The parameter value.</param>
        /// <returns>The numerically-approximated second derivative vector.</returns>
        public LinFloat64Vector2D GetDerivative2ValueNumerical(double t)
        {
            if (IsFinite && !TimeRange.Contains(t))
                return LinFloat64Vector2D.Zero;

            var epsilon = Math.Pow(2, -39); // Near 1.82e-12

            t = this.ClampTime(t);

            // Forward difference near left endpoint.
            if (t < MinTime + 16 * epsilon)
                return (GetDerivative1Value(t + epsilon) - GetDerivative1Value(t)) / epsilon;

            // Backward difference near right endpoint.
            if (t > MaxTime - 16 * epsilon)
                return (GetDerivative1Value(t) - GetDerivative1Value(t - epsilon)) / epsilon;

            // Interior: central difference on the (numerical) first derivative.
            var x = MathNet.Numerics.Differentiate.Derivative(
                t1 => GetDerivative1Value(t1).Item1, t, 1
            );

            var y = MathNet.Numerics.Differentiate.Derivative(
                t1 => GetDerivative1Value(t1).Item2, t, 1
            );

            return LinFloat64Vector2D.Create(x, y);
        }

        /// <summary>
        ///   <para>
        ///     Returns the first derivative of this path at <paramref name="t"/>.
        ///   </para>
        ///   <para>
        ///     The default implementation falls back to the numerical approximation
        ///     in <see cref="GetDerivative1ValueNumerical"/>. Subclasses that have
        ///     access to a closed-form derivative should override this method to
        ///     provide the analytic result — both for accuracy and to avoid the
        ///     cost of repeated numerical differentiation in inner loops.
        ///   </para>
        /// </summary>
        /// <param name="t">The parameter value.</param>
        /// <returns>The first-derivative vector at <paramref name="t"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual LinFloat64Vector2D GetDerivative1Value(double t)
        {
            return GetDerivative1ValueNumerical(t);
        }

        /// <summary>
        ///   <para>
        ///     Returns the second derivative of this path at <paramref name="t"/>.
        ///   </para>
        ///   <para>
        ///     The default implementation falls back to the numerical approximation
        ///     in <see cref="GetDerivative2ValueNumerical"/>. Subclasses that have
        ///     access to a closed-form second derivative should override this
        ///     method for accuracy and performance.
        ///   </para>
        /// </summary>
        /// <param name="t">The parameter value.</param>
        /// <returns>The second-derivative vector at <paramref name="t"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual LinFloat64Vector2D GetDerivative2Value(double t)
        {
            return GetDerivative2ValueNumerical(t);
        }

        /// <summary>
        ///   <para>
        ///     Builds a derived path whose values are the difference between the
        ///     (possibly analytic) first derivative returned by
        ///     <see cref="GetDerivative1Value"/> and the purely numerical
        ///     approximation returned by <see cref="GetDerivative1ValueNumerical"/>.
        ///   </para>
        ///   <para>
        ///     <b>Use case.</b> Sanity-checking subclasses that override
        ///     <see cref="GetDerivative1Value"/> with an analytic formula. A
        ///     correct analytic implementation should produce an error signal
        ///     whose magnitude is at the level of the numerical noise
        ///     (<c>~1e-10</c> for the default step size).
        ///   </para>
        /// </summary>
        /// <returns>A finite path representing the first-derivative error.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D GetDerivative1ErrorSignal()
        {
            return Float64ComputedPath2D.Finite(
                TimeRange,
                t => GetDerivative1Value(t) - GetDerivative1ValueNumerical(t)
            );
        }

        /// <summary>
        ///   <para>
        ///     Builds a derived path whose values are the difference between the
        ///     (possibly analytic) second derivative returned by
        ///     <see cref="GetDerivative2Value"/> and the purely numerical
        ///     approximation returned by <see cref="GetDerivative2ValueNumerical"/>.
        ///   </para>
        ///   <para>
        ///     Useful for validating analytic second-derivative overrides.
        ///   </para>
        /// </summary>
        /// <returns>A finite path representing the second-derivative error.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D GetDerivative2ErrorSignal()
        {
            return Float64ComputedPath2D.Finite(
                TimeRange,
                t => GetDerivative2Value(t) - GetDerivative2ValueNumerical(t)
            );
        }

        #endregion

        // =====================================================================
        //                  PARAMETER-CURVE MAPPING
        // =====================================================================

        #region Mapped Parameter Curve

        /// <summary>
        ///   <para>
        ///     Returns a new path equivalent to <c>r(τ⁻¹(t))</c> where
        ///     <c>τ</c> is the supplied 1D affine map. This effectively
        ///     re-parameterizes the trajectory by applying an affine change
        ///     of variable to its parameter.
        ///   </para>
        ///   <para>
        ///     <b>Typical use cases.</b>
        ///   </para>
        ///   <list type="bullet">
        ///     <item>Reversing the trajectory direction
        ///           (<see cref="NegativeTime"/>, <see cref="FlipTimeRange"/>).</item>
        ///     <item>Scaling the time axis
        ///           (<see cref="ScaleTimeBy"/>, <see cref="ScaleTimeUsing"/>).</item>
        ///     <item>Translating the time axis
        ///           (<see cref="OffsetTimeBy"/>, <see cref="OffsetTimeUsing"/>).</item>
        ///     <item>Remapping the entire time range to a target interval
        ///           (<see cref="MapTimeRangeTo(Float64ScalarRange)"/>,
        ///            <see cref="MapTimeRangeTo(double, double)"/>).</item>
        ///   </list>
        ///   <para>
        ///     The result is a <see cref="Float64AffineMappedTimePath2D"/> that
        ///     references this path as its base; no copying of curve data occurs.
        ///   </para>
        /// </summary>
        /// <param name="timeMap">The 1D affine map applied to the parameter.</param>
        /// <returns>A parameter-mapped path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64AffineMappedTimePath2D GetMappedParameterCurve(Float64AffineMap1D timeMap)
        {
            return Float64AffineMappedTimePath2D.Create(this, timeMap);
        }

        #endregion

        // =====================================================================
        //              GEOMETRIC ACCESSORS (POINT, TANGENT, ACCELERATION)
        // =====================================================================

        #region Geometric Accessors

        /// <summary>
        ///   <para>
        ///     Returns the position vector <c>r(t)</c> on the curve at the
        ///     parameter <paramref name="t"/>.
        ///   </para>
        ///   <para>
        ///     This is a semantic alias for <see cref="GetValue"/>; the
        ///     "point" terminology is preferred when the path is interpreted
        ///     geometrically as a curve rather than as a generic trajectory.
        ///   </para>
        /// </summary>
        /// <param name="t">The parameter value.</param>
        /// <returns>The position vector at <paramref name="t"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public LinFloat64Vector2D GetPoint(double t)
        {
            return GetValue(t);
        }

        /// <summary>
        ///   <para>
        ///     Returns the tangent vector <c>r'(t)</c> at <paramref name="t"/>.
        ///   </para>
        ///   <para>
        ///     This is a semantic alias for <see cref="GetDerivative1Value"/>
        ///     that emphasises the geometric meaning (velocity).
        ///   </para>
        /// </summary>
        /// <param name="t">The parameter value.</param>
        /// <returns>The tangent (velocity) vector at <paramref name="t"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public LinFloat64Vector2D GetTangentVector(double t)
        {
            return GetDerivative1Value(t);
        }

        /// <summary>
        ///   <para>
        ///     Returns the unit tangent vector <c>r'(t) / ‖r'(t)‖</c> at
        ///     <paramref name="t"/>.
        ///   </para>
        ///   <para>
        ///     <b>Note.</b> At points where <c>r'(t) = 0</c> (cusp or stationary
        ///     point) the result is undefined; callers should ensure the path
        ///     is regular (has non-vanishing derivative) before relying on this.
        ///   </para>
        /// </summary>
        /// <param name="t">The parameter value.</param>
        /// <returns>The unit tangent vector at <paramref name="t"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public LinFloat64Vector2D GetUnitTangentVector(double t)
        {
            return GetDerivative1Value(t).ToUnitLinVector2D();
        }

        /// <summary>
        ///   <para>
        ///     Returns the acceleration vector <c>r''(t)</c> at <paramref name="t"/>.
        ///   </para>
        ///   <para>
        ///     This is a semantic alias for <see cref="GetDerivative2Value"/>
        ///     that emphasises the geometric meaning (acceleration).
        ///   </para>
        /// </summary>
        /// <param name="t">The parameter value.</param>
        /// <returns>The acceleration vector at <paramref name="t"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public LinFloat64Vector2D GetAccelerationVector(double t)
        {
            return GetDerivative2Value(t);
        }

        #endregion

        // =====================================================================
        //          ARC SPEED, LOCAL FRAME & MULTI-SAMPLE ACCESS
        // =====================================================================

        #region Arc Speed & Local Frame

        /// <summary>
        ///   <para>
        ///     Returns the arc speed <c>‖r'(t)‖</c> at <paramref name="t"/>.
        ///   </para>
        ///   <para>
        ///     The arc speed is the magnitude of the tangent vector and represents
        ///     the instantaneous rate of change of arc length with respect to the
        ///     parameter: <c>ds/dt = ‖r'(t)‖</c>. It is the integrand of all
        ///     arc-length computations in this class.
        ///   </para>
        ///   <para>
        ///     <b>Default implementation.</b> The base implementation delegates
        ///     to <see cref="GetDerivative1Value"/> and computes its
        ///     <c>L2Norm</c>. Subclasses with a cheaper analytic form for the
        ///     arc speed (e.g., for unit-speed curves where it is identically 1)
        ///     should override this method.
        ///   </para>
        /// </summary>
        /// <param name="t">The parameter value.</param>
        /// <returns>The arc speed <c>‖r'(t)‖</c>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual double GetArcSpeed(double t)
        {
            return GetDerivative1Value(t).L2Norm();
        }

        /// <summary>
        ///   <para>
        ///     Returns the local frame of this path at <paramref name="t"/>: a
        ///     <see cref="Float64Path2DLocalFrame"/> containing the parameter
        ///     value, the position, and the (un-normalized) tangent vector.
        ///   </para>
        ///   <para>
        ///     <b>Note.</b> This is a "minimal" frame — for the proper Frenet-Serret
        ///     frame with curvature information, use
        ///     <see cref="GetFrenetSerretFrame"/> or
        ///     <see cref="GetFrenetSerretAffineFrame"/>.
        ///   </para>
        /// </summary>
        /// <param name="t">The parameter value.</param>
        /// <returns>The local frame at <paramref name="t"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual Float64Path2DLocalFrame GetFrame(double t)
        {
            return Float64Path2DLocalFrame.Create(
                t,
                GetValue(t),
                GetDerivative1Value(t)
            );
        }

        /// <summary>
        ///   <para>
        ///     Enumerates local frames at each parameter value in
        ///     <paramref name="parameterValueList"/>.
        ///   </para>
        ///   <para>
        ///     <b>Lazy.</b> The result is an <see cref="IEnumerable{T}"/> built
        ///     via LINQ <see cref="Enumerable.Select{TSource, TResult}(IEnumerable{TSource}, Func{TSource, TResult})"/>,
        ///     so frames are constructed on demand as the caller iterates.
        ///   </para>
        /// </summary>
        /// <param name="parameterValueList">The parameter values at which to sample.</param>
        /// <returns>A lazily-evaluated sequence of local frames.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IEnumerable<Float64Path2DLocalFrame> GetFrames(IEnumerable<double> parameterValueList)
        {
            return parameterValueList.Select(
                t =>
                    Float64Path2DLocalFrame.Create(
                        t,
                        GetValue(t),
                        GetDerivative1Value(t)
                    )
            );
        }

        /// <summary>
        ///   <para>
        ///     Enumerates position vectors at each parameter value in
        ///     <paramref name="tList"/>.
        ///   </para>
        /// </summary>
        /// <param name="tList">The parameter values at which to sample.</param>
        /// <returns>A lazily-evaluated sequence of position vectors.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IEnumerable<LinFloat64Vector2D> GetPoints(IEnumerable<double> tList)
        {
            return tList.Select(GetValue);
        }

        /// <summary>
        ///   <para>
        ///     Materializes position vectors at each parameter value in
        ///     <paramref name="tList"/> into a fresh array.
        ///   </para>
        ///   <para>
        ///     <b>Note.</b> The <c>params</c>-array overload eagerly allocates,
        ///     unlike the <see cref="GetPoints(IEnumerable{double})"/> overload
        ///     which is lazy. Use the lazy form for streaming consumers, and the
        ///     array form when the results must be indexed repeatedly.
        ///   </para>
        /// </summary>
        /// <param name="tList">The parameter values at which to sample.</param>
        /// <returns>A new array of position vectors.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public LinFloat64Vector2D[] GetPoints(params double[] tList)
        {
            return tList.Select(GetValue).ToArray();
        }

        #endregion

        // =====================================================================
        //                  ARC-LENGTH COMPUTATION
        // =====================================================================

        #region Arc-Length Computation

        /// <summary>
        ///   <para>
        ///     Returns the total arc length of the path over its full
        ///     <see cref="TimeRange"/>.
        ///   </para>
        ///   <para>
        ///     Equivalent to <c>GetArcLength(MinTime, MaxTime)</c>.
        ///   </para>
        /// </summary>
        /// <returns>The total arc length.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual double GetArcLength()
        {
            return GetArcLength(MinTime, MaxTime);
        }

        /// <summary>
        ///   <para>
        ///     Returns the arc length of the path from <see cref="MinTime"/>
        ///     to <paramref name="t"/>.
        ///   </para>
        ///   <para>
        ///     Equivalent to <c>GetArcLength(MinTime, t)</c>.
        ///   </para>
        /// </summary>
        /// <param name="t">The end parameter (exclusive of the start).</param>
        /// <returns>The arc length over <c>[MinTime, t]</c>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual double GetArcLength(double t)
        {
            return GetArcLength(MinTime, t);
        }

        /// <summary>
        ///   <para>
        ///     Returns the arc length of the path over the interval
        ///     <c>[<paramref name="tMin"/>, <paramref name="tMax"/>]</c>.
        ///   </para>
        ///   <para>
        ///     The default implementation delegates to
        ///     <see cref="GetArcLengthNumerical"/> with default options. Subclasses
        ///     that have access to a closed-form arc length (e.g., line segments,
        ///     circular arcs) should override this method.
        ///   </para>
        ///   <para>
        ///     <b>Mathematical definition.</b>
        ///   </para>
        ///   <para>
        ///     <c>L(tMin, tMax) = ∫_{tMin}^{tMax} ‖r'(t)‖ dt</c>
        ///   </para>
        /// </summary>
        /// <param name="tMin">The lower limit of integration.</param>
        /// <param name="tMax">The upper limit of integration.</param>
        /// <returns>The arc length over <c>[tMin, tMax]</c>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual double GetArcLength(double tMin, double tMax)
        {
            return GetArcLengthNumerical(tMin, tMax);
        }

        /// <summary>
        ///   <para>
        ///     Computes the time-to-arc-length mapping at parameter
        ///     <paramref name="t"/> via numerical integration.
        ///   </para>
        ///   <para>
        ///     Equivalent to <c>GetArcLengthNumerical(MinTime, t)</c>. Provided
        ///     as a semantic alias to clarify call sites that perform the
        ///     forward direction of the length-time inversion problem.
        ///   </para>
        /// </summary>
        /// <param name="t">The parameter value at which to evaluate.</param>
        /// <returns>The arc length from <see cref="MinTime"/> to <paramref name="t"/>.</returns>
        public double TimeToLengthNumerical(double t)
        {
            return GetArcLengthNumerical(MinTime, t);
        }

        /// <summary>
        ///   <para>
        ///     Inverts the time-to-arc-length mapping: given a target arc length
        ///     <paramref name="s"/>, returns the parameter value <c>t</c> such
        ///     that <c>L(MinTime, t) = s</c>.
        ///   </para>
        ///   <para>
        ///     <b>Algorithm.</b>
        ///   </para>
        ///   <list type="number">
        ///     <item>Compute the total arc length <c>L_total</c> over the full
        ///           time range. Trivial cases (s ≤ 0 or s ≥ L_total) short-circuit
        ///           to the corresponding endpoint.</item>
        ///     <item>Initial guess: linear interpolation in parameter space
        ///           assuming constant speed — <c>t = MinTime + (s / L_total) · (MaxTime - MinTime)</c>.</item>
        ///     <item><b>Newton-Raphson refinement.</b> At each iteration:
        ///           <list type="bullet">
        ///             <item>Compute the current residual <c>f = L(t) - s</c>.</item>
        ///             <item>Compute the slope <c>f' = ds/dt = ‖r'(t)‖ = <see cref="GetArcSpeed"/>(t)</c>.</item>
        ///             <item>Update <c>t ← t - f / f'</c>.</item>
        ///             <item>Clamp into <c>[MinTime, MaxTime]</c> to guard against
        ///                   overshoot.</item>
        ///             <item>Stop when <c>|f| &lt; tolerance</c> or when the step
        ///                   <c>|Δt| &lt; tolerance</c>.</item>
        ///           </list>
        ///           If the speed drops below <c>1e-14</c> (near-zero derivative),
        ///           Newton-Raphson cannot proceed and the method falls back to
        ///           bisection.
        ///     </item>
        ///     <item><b>Bisection fallback.</b> Halves the bracket
        ///           <c>[MinTime, MaxTime]</c> until the bracket width falls below
        ///           the tolerance. Guaranteed to converge, but slow
        ///           (~log2((MaxTime - MinTime) / tolerance) iterations).</item>
        ///   </list>
        ///   <para>
        ///     <b>Tolerance.</b> <c>1e-9</c> on the residual and on the step.
        ///   </para>
        ///   <para>
        ///     <b>Iteration cap.</b> 50 Newton-Raphson iterations before the
        ///     bisection fallback.
        ///   </para>
        /// </summary>
        /// <param name="s">The target arc length (must lie in
        /// <c>[0, L_total]</c>).</param>
        /// <returns>The parameter <c>t</c> at which the path has arc length
        /// <paramref name="s"/> from <see cref="MinTime"/>.</returns>
        /// <exception cref="InvalidOperationException">Not thrown; reserved
        /// for future use.</exception>
        public double LengthToTimeNumerical(double s)
        {
            // ---- Step 1: compute total arc length. ----
            var totalLength =
                TimeToLengthNumerical(MaxTime);

            // ---- Trivial endpoints. ----
            if (s <= 0)
                return MinTime;

            if (s >= totalLength)
                return MaxTime;

            // ---- Step 2: linear-map initial guess (assumes constant speed). ----
            var t = MinTime + (s / totalLength) * (MaxTime - MinTime);

            const int maxIterations = 50;
            const double tolerance = 1e-9;

            // ---- Step 3: Newton-Raphson refinement. ----
            // Converges quadratically when ‖r'(t)‖ is bounded away from zero.
            for (var i = 0; i < maxIterations; i++)
            {
                var lengthAtT = TimeToLengthNumerical(t);
                var f = lengthAtT - s;

                // Residual small enough — accept.
                if (Math.Abs(f) < tolerance)
                    return t;

                var speed = GetArcSpeed(t);
                // Near-stationary point: Newton-Raphson divides by ~0.
                // Fall through to bisection.
                if (speed <= 1e-14)
                    break; // Can't divide by near-zero slope

                var delta = f / speed;
                t -= delta;

                // Clamp inside valid domain to prevent escape.
                if (t < MinTime) t = MinTime;
                if (t > MaxTime) t = MaxTime;

                // Step small enough — accept.
                if (Math.Abs(delta) < tolerance)
                    return t;
            }

            // ---- Step 4: bisection fallback (guaranteed convergence). ----
            double low = MinTime, high = MaxTime;
            while (high - low > tolerance)
            {
                var mid = 0.5 * (low + high);
                var lengthAtMid = TimeToLengthNumerical(mid);

                if (lengthAtMid < s)
                    low = mid;
                else
                    high = mid;
            }

            return 0.5 * (low + high);
        }

        /// <summary>
        ///   <para>
        ///     Numerically integrates the arc length of the path over
        ///     <c>[<paramref name="tMin"/>, <paramref name="tMax"/>]</c>.
        ///   </para>
        ///   <para>
        ///     <b>Dispatch.</b> Selects the quadrature rule based on
        ///     <see cref="Float64ArcLengthNumericalOptions.IntegrationMode"/>:
        ///   </para>
        ///   <list type="bullet">
        ///     <item><see cref="Float64IntegrationMode.GaussLegendre5"/>:
        ///           5-point Gauss-Legendre (exact for polynomials of degree ≤ 9).</item>
        ///     <item><see cref="Float64IntegrationMode.GaussLegendre7"/>:
        ///           7-point Gauss-Legendre (exact for polynomials of degree ≤ 13).</item>
        ///     <item>Any other value: adaptive Simpson's rule with the
        ///           configured relative chord error and recursion-depth cap.</item>
        ///   </list>
        ///   <para>
        ///     <b>Empty interval.</b> Returns <c>0.0</c> immediately when
        ///     <c><paramref name="tMax"/> ≤ <paramref name="tMin"/></c>.
        ///   </para>
        /// </summary>
        /// <param name="tMin">Lower integration limit.</param>
        /// <param name="tMax">Upper integration limit.</param>
        /// <param name="options">Optional configuration; if <c>null</c>, default
        /// options are used.</param>
        /// <returns>The arc length over the interval.</returns>
        public double GetArcLengthNumerical(double tMin, double tMax, Float64ArcLengthNumericalOptions? options = null)
        {
            // Empty or inverted interval: arc length is zero by definition.
            if (tMax <= tMin) return 0.0;

            // Default options if none supplied.
            options ??= new Float64ArcLengthNumericalOptions();

            return options.IntegrationMode switch
            {
                Float64IntegrationMode.GaussLegendre5 => GaussLegendreIntegrate(tMin, tMax, 5),
                Float64IntegrationMode.GaussLegendre7 => GaussLegendreIntegrate(tMin, tMax, 7),
                _ => ComputeArcLengthAdaptiveSimpson(tMin, tMax, options.RelativeChordError, options.MaxSimpsonRecursionDepth)
            };
        }

        /// <summary>
        ///   <para>
        ///     Computes the Simpson's-rule estimate of
        ///     <c>∫_{tMin}^{tMax} ‖r'(t)‖ dt</c> given the integrand values at
        ///     the endpoints <paramref name="fa"/>, <paramref name="fb"/> and
        ///     the midpoint <paramref name="fm"/>.
        ///   </para>
        ///   <para>
        ///     <b>Formula.</b>
        ///   </para>
        ///   <para>
        ///     <c>S(tMin, tMax) = (tMax - tMin) · (f(a) + 4·f(m) + f(b)) / 6</c>
        ///   </para>
        ///   <para>
        ///     Simpson's rule is exact for polynomials of degree ≤ 3 and is the
        ///     building block of the adaptive Simpson integrator in
        ///     <see cref="AdaptiveSimpsonRecursive"/>.
        ///   </para>
        /// </summary>
        /// <param name="tMin">Lower limit.</param>
        /// <param name="tMax">Upper limit.</param>
        /// <param name="fa">Integrand at <paramref name="tMin"/>.</param>
        /// <param name="fm">Integrand at the midpoint.</param>
        /// <param name="fb">Integrand at <paramref name="tMax"/>.</param>
        /// <returns>The Simpson's-rule estimate.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static double SimpsonEstimate(double tMin, double tMax, double fa, double fm, double fb)
        {
            return (tMax - tMin) * (fa + 4.0 * fm + fb) / 6.0;
        }

        /// <summary>
        ///   <para>
        ///     Entry point for the adaptive Simpson integrator. Samples the
        ///     integrand at the endpoints and midpoint, computes the initial
        ///     Simpson estimate, and dispatches to the recursive subdivision
        ///     routine <see cref="AdaptiveSimpsonRecursive"/>.
        ///   </para>
        /// </summary>
        /// <param name="tMin">Lower limit.</param>
        /// <param name="tMax">Upper limit.</param>
        /// <param name="tol">Relative chord-error tolerance.</param>
        /// <param name="maxDepth">Maximum recursion depth.</param>
        /// <returns>The adaptively-refined integral estimate.</returns>
        private double ComputeArcLengthAdaptiveSimpson(double tMin, double tMax, double tol, int maxDepth)
        {
            // Sample the integrand at the endpoints and midpoint.
            var fa = GetArcSpeed(tMin);
            var fb = GetArcSpeed(tMax);
            var m = 0.5 * (tMin + tMax);
            var fm = GetArcSpeed(m);

            // Initial coarse estimate over the whole interval.
            var s = SimpsonEstimate(tMin, tMax, fa, fm, fb);

            // Begin recursive subdivision.
            return AdaptiveSimpsonRecursive(tMin, tMax, fa, fm, fb, s, tol, maxDepth);
        }

        /// <summary>
        ///   <para>
        ///     Recursively refines the Simpson estimate by subdividing the
        ///     interval whenever the local error estimate exceeds the tolerance.
        ///   </para>
        ///   <para>
        ///     <b>Error estimate.</b> The difference <c>|s2 - s|</c> between
        ///     the coarse estimate <c>s</c> and the sum of the two half-interval
        ///     estimates <c>s2 = sLeft + sRight</c> provides a local error proxy.
        ///     If <c>err ≤ 15 · tol</c> or the recursion depth is exhausted,
        ///     the Richardson-extrapolated value <c>s2 + (s2 - s) / 15</c> is
        ///     returned. The factor 15 reflects the standard 4th-order
        ///     asymptotic accuracy of Simpson's rule.
        ///   </para>
        ///   <para>
        ///     <b>Subdivision.</b> When refinement is required, the routine
        ///     recurses on both halves with halved tolerance
        ///     (<c>tol · 0.5</c>) and decremented depth.
        ///   </para>
        /// </summary>
        /// <param name="tMin">Lower limit of the current subinterval.</param>
        /// <param name="tMax">Upper limit of the current subinterval.</param>
        /// <param name="fa">Integrand at <paramref name="tMin"/>.</param>
        /// <param name="fm">Integrand at the midpoint of the current subinterval.</param>
        /// <param name="fb">Integrand at <paramref name="tMax"/>.</param>
        /// <param name="s">Coarse Simpson estimate over the current subinterval.</param>
        /// <param name="tol">Tolerance for the current subinterval.</param>
        /// <param name="depth">Remaining recursion depth.</param>
        /// <returns>The refined integral estimate over the current subinterval.</returns>
        private double AdaptiveSimpsonRecursive(double tMin, double tMax, double fa, double fm, double fb, double s, double tol, int depth)
        {
            // ---- Compute the two half-interval Simpson estimates. ----
            var m = 0.5 * (tMin + tMax);
            var lm = 0.5 * (tMin + m);
            var rm = 0.5 * (m + tMax);

            var flm = GetArcSpeed(lm);
            var frm = GetArcSpeed(rm);

            var sLeft = SimpsonEstimate(tMin, m, fa, flm, fm);
            var sRight = SimpsonEstimate(m, tMax, fm, frm, fb);

            // Combined estimate of the two halves.
            var s2 = sLeft + sRight;

            // ---- Local error proxy: |s2 - s|. ----
            // The factor 15 comes from the O(h^4) asymptotic leading error
            // of Simpson's rule. When the proxy is below the (scaled) tolerance,
            // we accept the result and apply Richardson extrapolation
            // (s2 + (s2 - s) / 15) to cancel the leading error term.
            var err = Math.Abs(s2 - s);
            if (err <= 15.0 * tol || depth <= 0)
                return s2 + (s2 - s) / 15.0;

            // ---- Otherwise: subdivide both halves with halved tolerance. ----
            var left = AdaptiveSimpsonRecursive(tMin, m, fa, flm, fm, sLeft, tol * 0.5, depth - 1);
            var right = AdaptiveSimpsonRecursive(m, tMax, fm, frm, fb, sRight, tol * 0.5, depth - 1);

            return left + right;
        }

        /// <summary>
        ///   <para>
        ///     Computes the integral of <c>‖r'(t)‖</c> over
        ///     <c>[<paramref name="tMin"/>, <paramref name="tMax"/>]</c> using
        ///     Gauss-Legendre quadrature of the requested order.
        ///   </para>
        ///   <para>
        ///     <b>Supported orders.</b>
        ///   </para>
        ///   <list type="bullet">
        ///     <item><c>order = 5</c>: 5-point Gauss-Legendre, exact for
        ///           polynomials of degree ≤ 9.</item>
        ///     <item><c>order = 7</c>: 7-point Gauss-Legendre, exact for
        ///           polynomials of degree ≤ 13.</item>
        ///   </list>
        ///   <para>
        ///     <b>Domain remap.</b> The tabulated nodes and weights are defined
        ///     on the reference interval <c>[-1, 1]</c>. The standard affine
        ///     remap to <c>[<paramref name="tMin"/>, <paramref name="tMax"/>]</c>
        ///     is:
        ///   </para>
        ///   <para>
        ///     <c>t = c1 · x + c2</c>, with <c>c1 = (tMax - tMin) / 2</c> and
        ///     <c>c2 = (tMax + tMin) / 2</c>.
        ///   </para>
        ///   <para>
        ///     The integral transforms as <c>∫ f dt = c1 · Σ w_i · f(t_i)</c>.
        ///   </para>
        ///   <para>
        ///     <b>Performance.</b> Fixed-order quadrature requires a fixed number
        ///     of integrand evaluations (5 or 7), making it suitable for tight
        ///     inner loops where the integrand is well-approximated by a low-degree
        ///     polynomial. For non-smooth integrands (e.g., paths with sharp
        ///     curvature changes) the adaptive Simpson variant is preferred.
        ///   </para>
        /// </summary>
        /// <param name="tMin">Lower limit.</param>
        /// <param name="tMax">Upper limit.</param>
        /// <param name="order">Quadrature order (5 or 7).</param>
        /// <returns>The integral estimate.</returns>
        private double GaussLegendreIntegrate(double tMin, double tMax, int order)
        {
            // ---- Affine remap coefficients: [-1,1] -> [tMin, tMax]. ----
            var c1 = 0.5 * (tMax - tMin);
            var c2 = 0.5 * (tMax + tMin);

            var sum = 0.0;
            if (order == 5)
            {
                // 5-point Gauss-Legendre nodes (on [-1, 1]) and weights.
                // Symmetric pairs are listed separately for clarity; only the
                // non-negative side is unique.
                double[] x = [0.0, -0.5384693101056831, 0.5384693101056831, -0.9061798459386640, 0.9061798459386640];
                double[] w = [0.5688888888888889, 0.4786286704993665, 0.4786286704993665, 0.2369268850561891, 0.2369268850561891];

                for (var i = 0; i < 5; i++)
                {
                    var t = c1 * x[i] + c2;
                    sum += w[i] * GetArcSpeed(t);
                }
            }
            else // 7
            {
                // 7-point Gauss-Legendre nodes (on [-1, 1]) and weights.
                double[] x = [0.0, -0.4058451513773972, 0.4058451513773972, -0.7415311855993945, 0.7415311855993945, -0.9491079123427585, 0.9491079123427585];
                double[] w = [0.4179591836734694, 0.3818300505051189, 0.3818300505051189, 0.2797053914892766, 0.2797053914892766, 0.1294849661688697, 0.1294849661688697];

                for (var i = 0; i < 7; i++)
                {
                    var t = c1 * x[i] + c2;
                    sum += w[i] * GetArcSpeed(t);
                }
            }

            // The Jacobian of the affine remap is c1.
            return c1 * sum;
        }

        #endregion

        // =====================================================================
        //              FRENET-SERRET LOCAL FRAMES
        // =====================================================================

        #region Frenet-Serret Frames

        /// <summary>
        ///   <para>
        ///     Computes the Frenet-Serret local frame of this path at
        ///     <paramref name="t"/> (the 2D specialization of the Frenet-Serret
        ///     apparatus from classical differential geometry).
        ///   </para>
        ///   <para>
        ///     <b>Definition.</b> For a regular parametric curve <c>r(t)</c>
        ///     with <c>s</c> the arc-length parameter:
        ///   </para>
        ///   <list type="bullet">
        ///     <item><c>T = dr/ds</c> — the unit tangent.</item>
        ///     <item><c>N</c> — the unit normal (the 90°-rotation of T in 2D).</item>
        ///     <item><c>κ = dT/ds</c> — the scalar curvature.</item>
        ///   </list>
        ///   <para>
        ///     This implementation builds a <em>minimal</em> frame containing
        ///     just the position and the unit tangent; for the full Frenet
        ///     frame with the normal vector, use
        ///     <see cref="GetFrenetSerretAffineFrame"/>.
        ///   </para>
        ///   <para>
        ///     <b>References.</b>
        ///     <see href="https://en.wikipedia.org/wiki/Frenet%E2%80%93Serret_formulas"/>.
        ///   </para>
        /// </summary>
        /// <param name="t">The parameter value.</param>
        /// <returns>A local frame containing the position and unit tangent.</returns>
        public Float64Path2DLocalFrame GetFrenetSerretFrame(double t)
        {
            // Position on the curve.
            var origin = GetValue(t);

            // First derivative in parameter-space, then convert to arc-length-derivative.
            var vDt1 = GetDerivative1Value(t);
            var sDt1 = LinFloat64Vector2DUtils.L2Norm(vDt1);
            var vDs1 = vDt1 / sDt1; // T = r'(t) / ‖r'(t)‖

            return Float64Path2DLocalFrame.Create(
                t,
                origin,
                vDs1
            );
        }

        /// <summary>
        ///   <para>
        ///     Computes the full Frenet-Serret affine frame at <paramref name="t"/>,
        ///     including the unit normal vector derived from the second derivative.
        ///   </para>
        ///   <para>
        ///     <b>Algorithm.</b>
        ///   </para>
        ///   <list type="number">
        ///     <item>Compute <c>v_{t'} = r'(t)</c> (parameter derivative) and
        ///           <c>v_{t''} = r''(t)</c>.</item>
        ///     <item>Compute the arc-speed <c>s_{t'} = ‖r'(t)‖</c>.</item>
        ///     <item>Compute <c>s_{t''} = (r' · r'') / ‖r'‖</c> — the projection
        ///           of the second derivative onto the tangent direction,
        ///           representing the tangential component of acceleration
        ///           in arc-length coordinates.</item>
        ///     <item>Convert derivatives to the arc-length parameterization:
        ///           <list type="bullet">
        ///             <item><c>v_{s'} = r' / ‖r'‖ = T</c> (unit tangent).</item>
        ///             <item><c>v_{s''} = (‖r'‖ · r'' − s_{t''} · r') / ‖r'‖³</c>
        ///                   (this is <c>dT/ds</c>, the curvature vector).</item>
        ///           </list>
        ///     </item>
        ///     <item>Take <c>e1 = v_{s'}</c> as the tangent basis vector.</item>
        ///     <item>Take the normal basis vector <c>e2</c> as the unit vector
        ///           in the direction of <c>v_{s''}</c> orthogonalized against
        ///           <c>e1</c> (i.e., subtract the projection onto <c>e1</c>,
        ///           then normalize).</item>
        ///   </list>
        ///   <para>
        ///     <b>Note.</b> The 2D Frenet frame's <c>N</c> is uniquely
        ///     determined up to sign convention; this implementation uses the
        ///     "leftward" convention (positive curvature turns left).
        ///   </para>
        ///   <para>
        ///     <b>References.</b>
        ///     <see href="https://en.wikipedia.org/wiki/Frenet%E2%80%93Serret_formulas"/>.
        ///   </para>
        /// </summary>
        /// <param name="t">The parameter value.</param>
        /// <returns>A 2D affine frame with tangent and normal basis vectors.</returns>
        public LinFloat64AffineFrame2D GetFrenetSerretAffineFrame(double t)
        {
            var origin = GetValue(t);

            var vDt1 = GetDerivative1Value(t);
            var vDt2 = GetDerivative2Value(t);

            // Arc-speed and its parameter-derivative.
            var sDt1 = LinFloat64Vector2DUtils.L2Norm(vDt1);
            var sDt2 = vDt1.VectorDot(vDt2) / sDt1;

            // Convert to arc-length derivatives via the chain rule.
            var vDs1 = vDt1 / sDt1;
            var vDs2 = (sDt1 * vDt2 - sDt2 * vDt1) / sDt1.Cube();

            // Tangent basis vector.
            var e1 = vDs1;

            // Normal basis vector: orthogonalize vDs2 against e1, then normalize.
            var e2 = (vDs2 - vDs2.ProjectOnUnitVector(vDs1)).ToUnitLinVector2D();

            return LinFloat64AffineFrame2D.Create(origin, e1, e2);
        }

        #endregion

        // =====================================================================
        //                      ADAPTIVE SAMPLING
        // =====================================================================

        #region Adaptive Sampling

        /// <summary>
        ///   <para>
        ///     Produces a list of parameter values that subdivide this path's
        ///     time range into a piecewise-linear approximation meeting the
        ///     geometric criteria defined in <paramref name="options"/>.
        ///   </para>
        ///   <para>
        ///     <b>Algorithm.</b> Recursive binary subdivision starting from the
        ///     full <c>[MinTime, MaxTime]</c> interval. At each level, the
        ///     routine computes:
        ///   </para>
        ///   <list type="bullet">
        ///     <item><b>Chord error</b> — the relative difference between the
        ///           true arc length of the sub-interval and the straight-line
        ///           (chord) distance between its endpoints. This captures how
        ///           much the curve deviates from a linear interpolant.</item>
        ///     <item><b>Tangent-angle difference</b> — the angle between the
        ///           unit tangent vectors at the two endpoints. This captures
        ///           how much the curve "turns" over the sub-interval.</item>
        ///   </list>
        ///   <para>
        ///     A sub-interval is accepted (no further subdivision) if any of
        ///     the following hold:
        ///   </para>
        ///   <list type="bullet">
        ///     <item>The chord error and tangent angle are both within their
        ///           respective tolerances.</item>
        ///     <item>The parameter span is below the configured minimum.</item>
        ///     <item>The maximum recursion depth has been reached.</item>
        ///   </list>
        ///   <para>
        ///     <b>Convergence-improvement check.</b> When subdivision is
        ///     otherwise warranted, the routine also computes the relative
        ///     improvement in chord approximation obtained by adding the
        ///     midpoint: <c>(leftChord + rightChord − chord) / chord</c>.
        ///     If this is below <see cref="Float64AdaptiveSamplingOptions.RelativeChordImprovement"/>,
        ///     subdivision is abandoned (the midpoint does not help), and the
        ///     current endpoints are accepted instead.
        ///   </para>
        ///   <para>
        ///     <b>Output.</b> Parameter values are collected into a
        ///     <see cref="SortedSet{T}"/> to ensure uniqueness and ascending
        ///     order, then materialized into an array.
        ///   </para>
        /// </summary>
        /// <param name="options">Sampling configuration; if <c>null</c>,
        /// default options are used.</param>
        /// <returns>A sorted list of parameter values.</returns>
        public IReadOnlyList<double> GetAdaptiveTimeSamples(SamplingOptions? options = null)
        {
            // Seed the parameter set with the trajectory's endpoints.
            var parameters = new SortedSet<double>
            {
                TimeRange.MinValue,
                TimeRange.MaxValue
            };

            options ??= new SamplingOptions();

            // Begin recursive subdivision from the full time range.
            SubdivideRecursive(options, 0, TimeRange.MinValue, TimeRange.MaxValue, parameters);

            return parameters.ToArray();
        }

        /// <summary>
        ///   <para>
        ///     Recursive subdivision worker for <see cref="GetAdaptiveTimeSamples"/>.
        ///   </para>
        ///   <para>
        ///     <b>Acceptance criteria.</b> A sub-interval <c>[t0, t1]</c> is
        ///     accepted (endpoints added to <paramref name="parameters"/>,
        ///     no further subdivision) if any of the following is true:
        ///   </para>
        ///   <list type="bullet">
        ///     <item>The recursion depth is still below the minimum required
        ///           depth (<see cref="Float64AdaptiveSamplingOptions.MinDepth"/>)
        ///           — at least the minimum number of levels is always
        ///           explored regardless of geometric quality.</item>
        ///     <item>The chord and tangent-angle criteria are both satisfied.</item>
        ///     <item>The maximum recursion depth is reached.</item>
        ///     <item>The parameter span is below the configured minimum
        ///           (<see cref="Float64AdaptiveSamplingOptions.ParameterSpan"/>).</item>
        ///   </list>
        ///   <para>
        ///     <b>Subdivision abandonment.</b> When subdivision would otherwise
        ///     proceed, the routine checks whether adding the midpoint
        ///     meaningfully improves the chord approximation. If the relative
        ///     improvement is below the configured threshold, the current
        ///     endpoints are accepted and subdivision is abandoned — this
        ///     prevents infinite subdivision near linear sub-segments.
        ///   </para>
        /// </summary>
        /// <param name="options">Sampling configuration.</param>
        /// <param name="level">Current recursion depth.</param>
        /// <param name="t0">Lower bound of the current sub-interval.</param>
        /// <param name="t1">Upper bound of the current sub-interval.</param>
        /// <param name="parameters">Accumulator for accepted parameter values.</param>
        private void SubdivideRecursive(SamplingOptions options, int level, double t0, double t1, SortedSet<double> parameters)
        {
            // ---- Sample endpoints, midpoint, and tangent directions. ----
            var p0 = GetPoint(t0);
            var p1 = GetPoint(t1);

            var chord = (p1 - p0).L2Norm();
            var segLength = GetArcLength(t0, t1);

            var u0 = GetUnitTangentVector(t0);
            var u1 = GetUnitTangentVector(t1);

            // Tangent-angle difference, clamped to [-1, 1] before acos to
            // protect against floating-point excursions.
            var dot = Math.Clamp(u0.X * u1.X + u0.Y * u1.Y, -1.0, 1.0);
            var angle = Math.Acos(dot);

            // ---- Acceptance criteria. ----
            var tooSmallParam = Math.Abs(t1 - t0) <= options.ParameterSpan;
            var levelReached = level >= options.MaxDepth;
            var minLevelNeeded = level < options.MinDepth;
            var arcChordGood = chord < 1e-14 || (segLength - chord) / chord <= options.RelativeChordError;
            var angleGood = angle <= options.FrameAngleDifference.RadiansValue;

            // ---- Decide whether to subdivide. ----
            // Subdivide if (a) we haven't reached the minimum depth, OR
            // (b) we haven't hit the depth cap, AND we haven't satisfied
            //     the geometric criteria, AND the interval is still wide enough.
            if (minLevelNeeded || !levelReached && !(arcChordGood && angleGood) && !tooSmallParam)
            {
                // Sample the midpoint and compute the two child chord lengths.
                var tm = 0.5 * (t0 + t1);
                var pm = GetPoint(tm);

                var leftChord = (pm - p0).L2Norm();
                var rightChord = (p1 - pm).L2Norm();
                var totalChildChord = leftChord + rightChord;
                var improvement = totalChildChord - chord;
                var relativeImprovement = chord > 1e-14 ? improvement / chord : 0.0;

                // If adding the midpoint does not meaningfully improve the
                // chord approximation, abandon subdivision and accept the
                // current endpoints. This is the linear-sub-segment guard.
                if (relativeImprovement < options.RelativeChordImprovement)
                {
                    parameters.Add(t0);
                    parameters.Add(t1);
                    return;
                }

                // Otherwise recurse on both halves with incremented depth.
                SubdivideRecursive(options, level + 1, t0, tm, parameters);
                SubdivideRecursive(options, level + 1, tm, t1, parameters);
                return;
            }

            // ---- Accept the interval endpoints. ----
            parameters.Add(t0);
            parameters.Add(t1);
        }

        #endregion

        // =====================================================================
        //                  UNIFORM SAMPLING
        // =====================================================================

        #region Uniform Sampling

        /// <summary>
        ///   <para>
        ///     Produces a uniform-in-parameter sampling of this path's time
        ///     range. The samples are evenly spaced in <c>t</c>, not in arc length.
        ///   </para>
        ///   <para>
        ///     <b>Periodic handling.</b> If <see cref="IsPeriodic"/> is <c>true</c>,
        ///     the linear range is generated such that the last sample is the
        ///     start of the next period (i.e., it equals <see cref="MaxTime"/>
        ///     modulo the period); otherwise the last sample is exactly
        ///     <see cref="MaxTime"/>.
        ///   </para>
        /// </summary>
        /// <param name="sampleCount">Number of samples to produce (must be ≥ 1).</param>
        /// <returns>An array of <paramref name="sampleCount"/> parameter values.</returns>
        public IReadOnlyList<double> GetUniformTimeSamples(int sampleCount)
        {
            return MinTime.GetLinearRange(
                MaxTime,
                sampleCount,
                IsPeriodic
            ).ToArray();
        }

        /// <summary>
        ///   <para>
        ///     Produces a uniform-in-arc-length sampling of this path: the
        ///     arc-length gaps between consecutive samples are constant.
        ///   </para>
        ///   <para>
        ///     <b>Algorithm.</b>
        ///   </para>
        ///   <list type="number">
        ///     <item>Compute the total arc length <c>L</c> and the per-sample
        ///           arc-length step <c>Δs = L / (sampleCount - 1)</c>.</item>
        ///     <item>The first and last samples are <see cref="MinTime"/> and
        ///           <see cref="MaxTime"/> respectively (guaranteeing full
        ///           coverage of the time range).</item>
        ///     <item>For each interior sample <c>i ∈ [1, sampleCount - 2]</c>,
        ///           the target arc length is <c>s_i = i · Δs</c>. The
        ///           corresponding parameter value <c>t_i</c> is found by
        ///           binary-search inversion of the arc-length function:
        ///           <list type="bullet">
        ///             <item>Maintain a bracket <c>[tLow, tHigh]</c> initialized
        ///                   to the full time range.</item>
        ///             <item>At each iteration, compute the midpoint
        ///                   <c>tMid = (tLow + tHigh) / 2</c> and the arc length
        ///                   <c>L(MinTime, tMid)</c>.</item>
        ///             <item>If <c>L &lt; s_i</c>, move the lower bracket up;
        ///                   otherwise move the upper bracket down.</item>
        ///             <item>Stop after 40 iterations (sufficient for ~1e-12
        ///                   precision given typical time-range scales).</item>
        ///           </list>
        ///     </item>
        ///   </list>
        ///   <para>
        ///     <b>Cost.</b> For <c>N</c> samples, the method performs
        ///     <c>O(N · 40)</c> arc-length integrations, each of which is
        ///     <c>O(quadrature-points)</c>. This is significantly more expensive
        ///     than <see cref="GetUniformTimeSamples"/>, but produces
        ///     geometrically uniform spacing — essential for animation
        ///     timing and arc-length-parameterized rendering.
        ///   </para>
        /// </summary>
        /// <param name="sampleCount">Number of samples (must be ≥ 2).</param>
        /// <returns>An array of parameter values with uniform arc-length spacing.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown if
        /// <paramref name="sampleCount"/> is less than 2.</exception>
        public virtual IReadOnlyList<double> GetUniformArcLengthTimeSamples(int sampleCount)
        {
            if (sampleCount < 2)
                throw new ArgumentOutOfRangeException(nameof(sampleCount), "Sample count must be >= 2");

            var parameters = new List<double>(sampleCount);

            // ---- Total arc length and per-sample step. ----
            var totalLength = GetArcLength(TimeRange.MinValue, TimeRange.MaxValue);
            var ds = totalLength / (sampleCount - 1);

            // First sample is the start of the time range.
            parameters.Add(TimeRange.MinValue);

            // ---- Interior samples via binary-search inversion. ----
            for (var i = 1; i < sampleCount - 1; i++)
            {
                var targetLength = i * ds;

                // Binary search inversion of arc length.
                // 40 iterations gives precision ~2^(-40) of the time range,
                // which is below double precision for any realistic scale.
                var tLow = TimeRange.MinValue;
                var tHigh = TimeRange.MaxValue;
                var tMid = tLow;

                for (var iter = 0; iter < 40; iter++) // ~1e-12 precision
                {
                    tMid = 0.5 * (tLow + tHigh);
                    var len = GetArcLength(TimeRange.MinValue, tMid);

                    if (len < targetLength)
                        tLow = tMid;
                    else
                        tHigh = tMid;
                }

                parameters.Add(tMid);
            }

            // Last sample is the end of the time range.
            parameters.Add(TimeRange.MaxValue);

            return parameters;
        }

        #endregion

        // =====================================================================
        //                  TIME-DOMAIN AFFINE TRANSFORMATIONS
        // =====================================================================

        #region Time-Domain Transformations

        /// <summary>
        ///   <para>
        ///     Returns a new path with the time parameter negated:
        ///     <c>r_new(t) = r(-t)</c>.
        ///   </para>
        ///   <para>
        ///     <b>Effect.</b> Reverses the trajectory's traversal direction.
        ///     The time range is correspondingly reflected.
        ///   </para>
        /// </summary>
        /// <returns>A path with negated time parameter.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D NegativeTime()
        {
            var timeMap = Float64AffineMap1D.CreateScale((Float64Scalar)(-1));

            return MapTimeUsing(timeMap);
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path with the time parameter scaled by
        ///     <paramref name="timeScaling"/>: <c>r_new(t) = r(t / timeScaling)</c>.
        ///   </para>
        ///   <para>
        ///     <b>Effect.</b> Compresses (<c>scaling &gt; 1</c>) or expands
        ///     (<c>0 &lt; scaling &lt; 1</c>) the time axis. Negative values
        ///     reverse the direction with simultaneous scaling.
        ///   </para>
        /// </summary>
        /// <param name="timeScaling">The scale factor applied to the parameter.</param>
        /// <returns>A time-scaled path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D ScaleTimeBy(double timeScaling)
        {
            var timeMap = Float64AffineMap1D.CreateScale((Float64Scalar)timeScaling);

            return MapTimeUsing(timeMap);
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path with the time parameter scaled so that the
        ///     input time <paramref name="inTime"/> maps to the output time
        ///     <paramref name="outTime"/>.
        ///   </para>
        ///   <para>
        ///     Equivalent to <see cref="ScaleTimeBy"/>(<paramref name="outTime"/> / <paramref name="inTime"/>)
        ///     but expressed in terms of a desired input/output mapping.
        ///   </para>
        /// </summary>
        /// <param name="inTime">A reference input time.</param>
        /// <param name="outTime">The corresponding desired output time.</param>
        /// <returns>A time-scaled path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D ScaleTimeUsing(double inTime, double outTime)
        {
            return ScaleTimeBy(outTime / inTime);
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path with the time parameter shifted by
        ///     <paramref name="timeOffset"/>: <c>r_new(t) = r(t - timeOffset)</c>.
        ///   </para>
        ///   <para>
        ///     <b>Zero-offset short-circuit.</b> If <paramref name="timeOffset"/>
        ///     is zero, the original path is returned unchanged — no
        ///     <see cref="Float64AffineMappedTimePath2D"/> wrapper is allocated.
        ///   </para>
        /// </summary>
        /// <param name="timeOffset">The time shift (positive shifts forward).</param>
        /// <returns>A time-shifted path (or this path if no shift is requested).</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D OffsetTimeBy(double timeOffset)
        {
            if (timeOffset.IsZero())
                return this;

            return MapTimeUsing(
                Float64AffineMap1D.Create(
                    Float64Scalar.One,
                    timeOffset
                )
            );
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path with the time parameter shifted so that
        ///     <paramref name="inTime"/> maps to <paramref name="outTime"/>.
        ///   </para>
        ///   <para>
        ///     Equivalent to <see cref="OffsetTimeBy"/>(<paramref name="outTime"/> - <paramref name="inTime"/>).
        ///   </para>
        /// </summary>
        /// <param name="inTime">A reference input time.</param>
        /// <param name="outTime">The corresponding desired output time.</param>
        /// <returns>A time-shifted path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D OffsetTimeUsing(double inTime, double outTime)
        {
            return OffsetTimeBy(outTime - inTime);
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path whose time range is shifted so that its
        ///     minimum time equals <paramref name="outTimeMin"/>.
        ///   </para>
        /// </summary>
        /// <param name="outTimeMin">The desired new minimum time.</param>
        /// <returns>A time-shifted path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D OffsetTimeMinTo(double outTimeMin)
        {
            return OffsetTimeBy(outTimeMin - MinTime);
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path whose time range is shifted so that its
        ///     maximum time equals <paramref name="outTimeMax"/>.
        ///   </para>
        /// </summary>
        /// <param name="outTimeMax">The desired new maximum time.</param>
        /// <returns>A time-shifted path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D OffsetTimeMaxTo(double outTimeMax)
        {
            return OffsetTimeBy(outTimeMax - MaxTime);
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path whose time range is shifted so that its
        ///     midpoint time equals <paramref name="outTimeMid"/>.
        ///   </para>
        /// </summary>
        /// <param name="outTimeMid">The desired new midpoint time.</param>
        /// <returns>A time-shifted path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D OffsetTimeMidTo(double outTimeMid)
        {
            return OffsetTimeBy(outTimeMid - MidTime);
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path with an arbitrary 1D affine map applied to
        ///     the time parameter: <c>r_new(t) = r(τ⁻¹(t))</c> where
        ///     <c>τ</c> is <paramref name="affineMap"/>.
        ///   </para>
        ///   <para>
        ///     <b>Identity short-circuit.</b> If <paramref name="affineMap"/>
        ///     is the identity, the original path is returned unchanged.
        ///   </para>
        ///   <para>
        ///     <b>Composition optimization.</b> If this path is already a
        ///     <see cref="Float64AffineMappedTimePath2D"/> (i.e., a previously
        ///     time-mapped path), the new affine map is composed with the
        ///     existing one and a single wrapper is returned. This prevents
        ///     deep nesting of wrappers when many time transformations are
        ///     chained — keeping evaluation cost <c>O(1)</c> regardless of the
        ///     number of chained transformations.
        ///   </para>
        /// </summary>
        /// <param name="affineMap">The affine map to apply to the time parameter.</param>
        /// <returns>The time-mapped path (possibly this path itself).</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D MapTimeUsing(Float64AffineMap1D affineMap)
        {
            if (affineMap.IsIdentity())
                return this;

            // Composition: collapse chained time-maps into a single wrapper.
            if (this is Float64AffineMappedTimePath2D affineScalar)
                return Float64AffineMappedTimePath2D.Create(
                    affineScalar.BasePath,
                    affineMap * affineScalar.TimeMap
                );

            return Float64AffineMappedTimePath2D.Create(
                this,
                affineMap
            );
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path with the time parameter remapped via the
        ///     unique 1D affine map that sends <paramref name="inTime1"/> to
        ///     <paramref name="outTime1"/> and <paramref name="inTime2"/> to
        ///     <paramref name="outTime2"/>.
        ///   </para>
        /// </summary>
        /// <param name="inTime1">First source time.</param>
        /// <param name="inTime2">Second source time.</param>
        /// <param name="outTime1">First destination time.</param>
        /// <param name="outTime2">Second destination time.</param>
        /// <returns>A time-mapped path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D MapTimeUsing(double inTime1, double inTime2, double outTime1, double outTime2)
        {
            var timeMap = Float64AffineMap1D.CreateFromRanges(inTime1, inTime2, outTime1, outTime2);

            return MapTimeUsing(timeMap);
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path whose time range is remapped to the target
        ///     <paramref name="timeRange"/>.
        ///   </para>
        ///   <para>
        ///     <b>Identity short-circuit.</b> If the source and target ranges
        ///     are equal, the original path is returned unchanged.
        ///   </para>
        /// </summary>
        /// <param name="timeRange">The desired output time range.</param>
        /// <returns>A time-remapped path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D MapTimeRangeTo(Float64ScalarRange timeRange)
        {
            if (TimeRange.Equals(timeRange))
                return this;

            var (outTime1, outTime2) = timeRange;

            return MapTimeUsing(
                MinTime,
                MaxTime,
                outTime1,
                outTime2
            );
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path whose time range is remapped to the target
        ///     interval <c>[<paramref name="outTime1"/>, <paramref name="outTime2"/>]</c>.
        ///   </para>
        ///   <para>
        ///     <b>Identity short-circuit.</b> If the source range equals the
        ///     target range, the original path is returned unchanged.
        ///   </para>
        /// </summary>
        /// <param name="outTime1">Lower bound of the target range.</param>
        /// <param name="outTime2">Upper bound of the target range.</param>
        /// <returns>A time-remapped path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D MapTimeRangeTo(double outTime1, double outTime2)
        {
            if (TimeRange.Equals(outTime1, outTime2))
                return this;

            return MapTimeUsing(
                MinTime,
                MaxTime,
                outTime1,
                outTime2
            );
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path with its time range reversed:
        ///     <c>r_new(MinTime) = r(MaxTime)</c> and vice versa.
        ///   </para>
        ///   <para>
        ///     <b>Effect.</b> The trajectory is traversed in the opposite
        ///     direction. The time range itself is unchanged.
        ///   </para>
        /// </summary>
        /// <returns>A time-reversed path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D FlipTimeRange()
        {
            return MapTimeUsing(
                MinTime,
                MaxTime,
                MaxTime,
                MinTime
            );
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path with the sub-interval
        ///     <c>[<paramref name="time1"/>, <paramref name="time2"/>]</c>
        ///     reversed (i.e., the segment is traversed backwards).
        ///   </para>
        /// </summary>
        /// <param name="time1">Lower bound of the sub-interval to reverse.</param>
        /// <param name="time2">Upper bound of the sub-interval to reverse.</param>
        /// <returns>A path with the specified sub-interval reversed.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D FlipTimeRange(double time1, double time2)
        {
            return MapTimeUsing(
                time1,
                time2,
                time2,
                time1
            );
        }

        #endregion

        // =====================================================================
        //              VALUE-DOMAIN AFFINE TRANSFORMATIONS
        // =====================================================================

        #region Value-Domain Transformations

        /// <summary>
        ///   <para>
        ///     Returns a new path with all values negated:
        ///     <c>r_new(t) = -r(t)</c>.
        ///   </para>
        ///   <para>
        ///     <b>Effect.</b> Reflects the trajectory through the origin.
        ///   </para>
        /// </summary>
        /// <returns>A path with negated values.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D Negative()
        {
            var valueMap = Float64InvertibleAffineMap2D.Create().ReflectOrigin();

            return MapUsing(valueMap);
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path with all values scaled component-wise by
        ///     <paramref name="valueScaling"/>: <c>r_new(t) = r(t) ⊙ valueScaling</c>
        ///     where ⊙ denotes component-wise multiplication.
        ///   </para>
        /// </summary>
        /// <param name="valueScaling">The per-component scale factors.</param>
        /// <returns>A value-scaled path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D ScaleBy(LinFloat64Vector2D valueScaling)
        {
            var valueMap = Float64InvertibleAffineMap2D.Create().Scale(valueScaling);

            return MapUsing(valueMap);
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path with values scaled so that the input value
        ///     <paramref name="inValue"/> maps to the output value
        ///     <paramref name="outValue"/>, component-wise.
        ///   </para>
        /// </summary>
        /// <param name="inValue">A reference input value.</param>
        /// <param name="outValue">The corresponding desired output value.</param>
        /// <returns>A value-scaled path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D ScaleUsing(LinFloat64Vector2D inValue, LinFloat64Vector2D outValue)
        {
            return ScaleBy(
                LinFloat64Vector2D.Create(
                    outValue.Item1 / inValue.Item1,
                    outValue.Item2 / inValue.Item2
                )
            );
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path with all values translated by
        ///     <paramref name="valueOffset"/>: <c>r_new(t) = r(t) + valueOffset</c>.
        ///   </para>
        /// </summary>
        /// <param name="valueOffset">The translation vector.</param>
        /// <returns>A value-translated path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D OffsetBy(LinFloat64Vector2D valueOffset)
        {
            var valueMap = Float64InvertibleAffineMap2D.Create().Translate(valueOffset);

            return MapUsing(valueMap);
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path with values translated so that the input value
        ///     <paramref name="inValue"/> maps to the output value
        ///     <paramref name="outValue"/>.
        ///   </para>
        /// </summary>
        /// <param name="inValue">A reference input value.</param>
        /// <param name="outValue">The corresponding desired output value.</param>
        /// <returns>A value-translated path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D OffsetUsing(LinFloat64Vector2D inValue, LinFloat64Vector2D outValue)
        {
            return OffsetBy(outValue - inValue);
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path whose value-range lower corner is translated
        ///     to <paramref name="outValueMin"/>.
        ///   </para>
        ///   <para>
        ///     <b>Note.</b> "Min" here means the corner of the bounding box
        ///     formed by taking the per-component minima — not a pointwise
        ///     minimum on the trajectory.
        ///   </para>
        /// </summary>
        /// <param name="outValueMin">The desired new lower corner of the value range.</param>
        /// <returns>A value-translated path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D OffsetMinTo(LinFloat64Vector2D outValueMin)
        {
            return OffsetBy(outValueMin - GetValueRange().GetMinVector2D());
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path whose value-range upper corner is translated
        ///     to <paramref name="outValueMax"/>.
        ///   </para>
        /// </summary>
        /// <param name="outValueMax">The desired new upper corner of the value range.</param>
        /// <returns>A value-translated path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D OffsetMaxTo(LinFloat64Vector2D outValueMax)
        {
            return OffsetBy(outValueMax - GetValueRange().GetMaxVector2D());
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path whose value-range midpoint is translated to
        ///     <paramref name="outValueMid"/>.
        ///   </para>
        /// </summary>
        /// <param name="outValueMid">The desired new midpoint of the value range.</param>
        /// <returns>A value-translated path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D OffsetMidTo(LinFloat64Vector2D outValueMid)
        {
            return OffsetBy(outValueMid - GetValueRange().GetMidVector2D());
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path with an arbitrary 2D affine map applied to
        ///     the values: <c>r_new(t) = A · r(t) + b</c> where <c>(A, b)</c>
        ///     is the affine map <paramref name="affineMap"/>.
        ///   </para>
        ///   <para>
        ///     <b>Identity short-circuit.</b> If <paramref name="affineMap"/>
        ///     is the identity, the original path is returned unchanged.
        ///   </para>
        ///   <para>
        ///     <b>Composition optimization.</b> If this path is already a
        ///     <see cref="Float64AffineMappedPath2D"/> (i.e., a previously
        ///     value-mapped path), the new affine map is composed with the
        ///     existing one and a single wrapper is returned. This prevents
        ///     deep nesting of wrappers when many value transformations are
        ///     chained — keeping evaluation cost <c>O(1)</c> regardless of the
        ///     number of chained transformations.
        ///   </para>
        /// </summary>
        /// <param name="affineMap">The 2D affine map to apply to the values.</param>
        /// <returns>The value-mapped path (possibly this path itself).</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D MapUsing(IFloat64AffineMap2D affineMap)
        {
            if (affineMap.IsIdentity())
                return this;

            // Composition: collapse chained value-maps into a single wrapper.
            if (this is Float64AffineMappedPath2D affineScalar)
                return Float64AffineMappedPath2D.Create(
                    affineScalar.BasePath,
                    affineScalar.AffineMap.TransformUsing(affineMap)
                );

            return Float64AffineMappedPath2D.Create(
                this,
                affineMap
            );
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path with values remapped so that the per-component
        ///     input ranges <paramref name="inValueRange"/> are linearly
        ///     transformed to the per-component output ranges
        ///     <paramref name="outValueRange"/>.
        ///   </para>
        ///   <para>
        ///     <b>Effect.</b> The bounding box of the trajectory is mapped to
        ///     a new bounding box; the per-component linear transforms may
        ///     include reflections if an output range is "flipped" relative
        ///     to its input.
        ///   </para>
        /// </summary>
        /// <param name="inValueRange">Pair of input scalar ranges (X, Y).</param>
        /// <param name="outValueRange">Pair of output scalar ranges (X, Y).</param>
        /// <returns>A value-remapped path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D MapUsing(IPair<Float64ScalarRange> inValueRange, IPair<Float64ScalarRange> outValueRange)
        {
            var valueMap = Float64ScaleTranslateAffineMap2D.CreateFromRanges(
                inValueRange,
                outValueRange
            );

            return MapUsing(valueMap);
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path with values remapped by the unique 2D
        ///     affine map that sends the two source points
        ///     (<paramref name="inValue1"/>, <paramref name="inValue2"/>) to
        ///     the two destination points
        ///     (<paramref name="outValue1"/>, <paramref name="outValue2"/>).
        ///   </para>
        /// </summary>
        /// <param name="inValue1">First source value.</param>
        /// <param name="inValue2">Second source value.</param>
        /// <param name="outValue1">First destination value.</param>
        /// <param name="outValue2">Second destination value.</param>
        /// <returns>A value-remapped path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D MapUsing(LinFloat64Vector2D inValue1, LinFloat64Vector2D inValue2, LinFloat64Vector2D outValue1, LinFloat64Vector2D outValue2)
        {
            var valueMap = Float64ScaleTranslateAffineMap2D.CreateFromRanges(
                inValue1,
                inValue2,
                outValue1,
                outValue2
            );

            return MapUsing(valueMap);
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path whose value range is remapped to the target
        ///     per-component ranges <paramref name="valueRange"/>.
        ///   </para>
        ///   <para>
        ///     <b>Use case.</b> Normalizing a trajectory to fit a target
        ///     viewport or display box.
        ///   </para>
        /// </summary>
        /// <param name="valueRange">Target per-component ranges (X, Y).</param>
        /// <returns>A value-remapped path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D MapRangeTo(Pair<Float64ScalarRange> valueRange)
        {
            return MapUsing(
                GetValueRange(),
                valueRange
            );
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path whose value range is remapped so that the
        ///     bounding box defined by <see cref="GetValueRange"/> is mapped
        ///     to the box with corners <paramref name="outValue1"/> and
        ///     <paramref name="outValue2"/>.
        ///   </para>
        /// </summary>
        /// <param name="outValue1">First corner of the target box.</param>
        /// <param name="outValue2">Second corner of the target box.</param>
        /// <returns>A value-remapped path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D MapRangeTo(LinFloat64Vector2D outValue1, LinFloat64Vector2D outValue2)
        {
            var (inValue1, inValue2) =
                GetValueRange().GetMinMaxVector2D();

            return MapUsing(
                inValue1,
                inValue2,
                outValue1,
                outValue2
            );
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path with its value range reflected: the
        ///     component-wise min and max of the bounding box are swapped.
        ///   </para>
        ///   <para>
        ///     <b>Effect.</b> The trajectory is reflected through the midpoint
        ///     of its own bounding box, in both X and Y directions.
        ///   </para>
        /// </summary>
        /// <returns>A value-reflected path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D FlipRange()
        {
            var (valueMin, valueMax) =
                GetValueRange().GetMinMaxVector2D();

            return MapUsing(
                valueMin,
                valueMax,
                valueMax,
                valueMin
            );
        }

        /// <summary>
        ///   <para>
        ///     Returns a new path with the value sub-range
        ///     <c>[<paramref name="value1"/>, <paramref name="value2"/>]</c>
        ///     reflected.
        ///   </para>
        /// </summary>
        /// <param name="value1">First corner of the sub-range to reflect.</param>
        /// <param name="value2">Second corner of the sub-range to reflect.</param>
        /// <returns>A value-reflected path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float64Path2D FlipRange(LinFloat64Vector2D value1, LinFloat64Vector2D value2)
        {
            return MapUsing(
                value1,
                value2,
                value2,
                value1
            );
        }

        #endregion
    }
}
