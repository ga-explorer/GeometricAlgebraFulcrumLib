// =============================================================================================
//  BezierCurve2D.cs
// ---------------------------------------------------------------------------------------------
//  Planar polynomial Bezier curves in Bernstein form.
//
//  REPRESENTATION
//  --------------
//  r(t) = (X(t), Y(t)),  t in [0, 1], where X, Y are Bernstein polynomials brought to a
//  COMMON degree n:
//      X(t) = sum_i cx_i B_{i,n}(t),    Y(t) = sum_i cy_i B_{i,n}(t),
//  i.e. the curve is EXACTLY the Bezier curve with control points P_i = (cx_i, cy_i).
//  The first and second Bernstein derivatives (hodograph and acceleration) are
//  precomputed in the constructor; the (approximate) polynomial speed SDt and its
//  integral S are computed lazily on first access.
//
//  KEY PROPERTIES OF BEZIER CURVES EXPLOITED HERE
//  ----------------------------------------------
//   * Endpoint interpolation:  r(0) = P0,  r(1) = Pn  (exact).
//   * End derivatives:         r'(0) = n (P1 - P0),   r'(1) = n (Pn - Pn-1).
//   * Hodograph theorem:       r'(t) is a Bezier curve of degree n-1 (here obtained via
//                              exact Bernstein differentiation of X and Y).
//   * AFFINE INVARIANCE:       applying ANY affine map to the control points applies it
//                              exactly to the curve (partition of unity). This makes
//                              SetBoundingBox EXACT for arbitrary axis-aligned affine
//                              maps — contrast with Pythagorean-hodograph curves, which
//                              are closed only under similarities.
//   * Convex hull containment: r(t) lies in the convex hull of its control points — the
//                              foundation of Bernstein root isolation and exact
//                              min/max computation (bounding boxes, cusps).
//
//  ARC LENGTH CAVEAT (the essential difference from PH curves)
//  -----------------------------------------------------------
//  The parametric speed  sigma(t) = sqrt(x'(t)^2 + y'(t)^2)  of a GENERAL Bezier curve
//  is NOT a polynomial (that is precisely the Pythagorean-hodograph property). The SDt
//  property below therefore stores the Bernstein-library polynomial square root of
//  x'^2 + y'^2 — exact only when the radicand is a perfect square (the PH case), and an
//  approximation otherwise. S = Integral(SDt) inherits that approximation. The
//  base-class arc-length query machinery is NOT overridden by this class.
//
//  FILE ORGANIZATION
//  -----------------
//   §1  Static factories
//   §2  Private constructor and derived-polynomial precomputation
//   §3  Instance state and derived polynomials (properties)
//   §4  Validation and path-mode conversion
//   §5  Point and derivative evaluation
//   §6  Bezier representation and mass properties
//   §7  Bounding boxes
//   §8  Tessellation and sampling
//   §9  Shape analysis (cusps, loops)
//   §10 Area between curve and control polygon
//   §11 Distance computations
// =============================================================================================

using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Bounding.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;
using System.Diagnostics;
using GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Bernstein;

namespace GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier;

/// <summary>
/// An immutable planar Bezier curve stored as a pair of equal-degree Bernstein
/// polynomials (X, Y) with precomputed exact first and second derivatives, plus lazily
/// computed (approximate) polynomial speed SDt and arc length S.
/// The parameter domain is the unit interval [0, 1]; evaluation outside that interval
/// extrapolates the underlying polynomial (parameters are NOT clamped here, unlike
/// <c>PhBezierCurve2D</c>).
/// Instances are created only through the static factories
/// <see cref="FromPolygon"/> and <see cref="Create"/> (the constructor is private).
/// </summary>
/// <remarks>
/// Because X and Y are Bernstein polynomials of a common degree, the coefficient pairs
/// (X.Coeffs[i], Y.Coeffs[i]) ARE the Bezier control points — see
/// <see cref="GetControlPoints"/>. Note that constructor-time simplification may prune
/// negligible leading coefficient pairs, so the stored <see cref="Degree"/> (and the
/// control point count) can be LOWER than the degree of the input polygon.
/// </remarks>
public sealed class BezierCurve2D :
    Float64Path2D,
    IFloat64BoundedShape2D
{
    // =========================================================================================
    // §1. STATIC FACTORIES
    // =========================================================================================

    /// <summary>
    /// Creates a Bezier curve from its control polygon: the polygon vertices become the
    /// Bernstein coefficient pairs, i.e. the i-th control point is used directly as the
    /// i-th pair (cx_i, cy_i) of the coordinate polynomials
    ///     X(t) = sum_i P_i.X * B_{i,n}(t),   Y(t) = sum_i P_i.Y * B_{i,n}(t).
    /// </summary>
    /// <param name="controlPolygon">Control points P_0 .. P_n (n = Count - 1; a single
    /// point yields a constant degree-0 curve).</param>
    /// <param name="isPeriodic">Periodicity flag forwarded to the base path class
    /// (a polynomial curve cannot be genuinely smoothly closed; the flag only affects
    /// base-class range/semantics bookkeeping).</param>
    /// <param name="tolerance">Coefficient-magnitude tolerance used by the
    /// equal-degree simplification of the constructor.</param>
    /// <exception cref="ArgumentException">Thrown when the polygon is empty.</exception>
    public static BezierCurve2D FromPolygon(IReadOnlyList<LinFloat64Vector2D> controlPolygon, bool isPeriodic = false, double tolerance = Float64Utils.DefaultTolerance)
    {
        var degree = controlPolygon.Count - 1;

        // Empty polygon => degree -1: reject. (Degree 0 — a single point — is accepted
        // and produces a constant curve.)
        if (degree < 0)
            throw new ArgumentException();

        // Split the control points into per-coordinate Bernstein coefficient arrays.
        var xCoefArray = new double[degree + 1];
        var yCoefArray = new double[degree + 1];

        var i = 0;
        foreach (var p in controlPolygon)
        {
            xCoefArray[i] = p.X;
            yCoefArray[i] = p.Y;

            i++;
        }

        return new BezierCurve2D(
            BernsteinPolynomial.Create(xCoefArray),
            BernsteinPolynomial.Create(yCoefArray),
            isPeriodic,
            tolerance
        );
    }

    /// <summary>
    /// Creates a Bezier curve directly from two Bernstein polynomials. The polynomials
    /// may have DIFFERENT degrees — the constructor equalizes them (degree elevation +
    /// tolerance-based pruning), so the resulting curve may have a lower common degree
    /// than max(deg x, deg y).
    /// </summary>
    /// <param name="x">x-coordinate polynomial.</param>
    /// <param name="y">y-coordinate polynomial.</param>
    /// <param name="isPeriodic">Periodicity flag forwarded to the base class.</param>
    /// <param name="tolerance">Coefficient-magnitude tolerance for simplification.</param>
    public static BezierCurve2D Create(BernsteinPolynomial x, BernsteinPolynomial y, bool isPeriodic = false, double tolerance = Float64Utils.DefaultTolerance)
    {
        return new BezierCurve2D(x, y, isPeriodic, tolerance);
    }

    // =========================================================================================
    // §2. PRIVATE CONSTRUCTOR AND DERIVED-POLYNOMIAL PRECOMPUTATION
    //
    //  Pipeline (all operations exact, in Bernstein form):
    //      (X,  Y )  <- SimplifyToEqualDegree(x, y)          common degree n
    //      (XDt,YDt) <- SimplifyToEqualDegree(X', Y')        hodograph, degree <= n-1
    //      (XDt2,YDt2) <- SimplifyToEqualDegree(XDt', YDt')  acceleration, degree <= n-2
    //  Each pair is equalized INDEPENDENTLY, so the three invariants
    //      X.Degree == Y.Degree,  XDt.Degree == YDt.Degree,  XDt2.Degree == YDt2.Degree
    //  all hold (a Debug.Assert in GetControlPoints relies on the first one).
    //  Note: unlike the PhBezierCurve2D constructor, the tolerance is NOT validated
    //  here (NaN/negative values are accepted and forwarded to the simplifier).
    // =========================================================================================

    /// <summary>
    /// Private constructor: precomputes the equalized coordinate polynomials and their
    /// exact first and second Bernstein derivatives. Use <see cref="FromPolygon"/> or
    /// <see cref="Create"/> to obtain instances.
    /// </summary>
    private BezierCurve2D(BernsteinPolynomial x, BernsteinPolynomial y, bool isPeriodic, double tolerance = Float64Utils.DefaultTolerance)
        : base(Float64ScalarRange.ZeroToOne, isPeriodic)
    {
        Tolerance = tolerance;

        // Coordinates: bring x, y to a common degree (elevation + pruning).
        (X, Y) = BernsteinPolynomial.SimplifyToEqualDegree(
            x,
            y,
            tolerance
        );

        // Hodograph: exact symbolic differentiation of the coordinates (the derivative
        // of a degree-n Bezier curve is a degree-(n-1) Bezier curve), equalized.
        (XDt, YDt) = BernsteinPolynomial.SimplifyToEqualDegree(
            X.Derivative(),
            Y.Derivative(),
            tolerance
        );

        // Acceleration: second exact symbolic differentiation, equalized.
        (XDt2, YDt2) = BernsteinPolynomial.SimplifyToEqualDegree(
            XDt.Derivative(),
            YDt.Derivative(),
            tolerance
        );
    }

    // =========================================================================================
    // §3. INSTANCE STATE AND DERIVED POLYNOMIALS (PROPERTIES)
    // =========================================================================================

    /// <summary>Coefficient-magnitude tolerance used by all simplification operations
    /// of this instance.</summary>
    public double Tolerance { get; }

    /// <summary>
    /// The (simplified, common) Bezier degree of the curve: deg(X) = deg(Y) = n.
    /// This may be LOWER than the input polygon degree when leading coefficient pairs
    /// were pruned as negligible during construction.
    /// </summary>
    public int Degree
        => X.Degree;

    /// <summary>x-coordinate polynomial X(t) in Bernstein form.</summary>
    public BernsteinPolynomial X { get; }

    /// <summary>y-coordinate polynomial Y(t) in Bernstein form.</summary>
    public BernsteinPolynomial Y { get; }

    /// <summary>Hodograph x-component x'(t) — exact Bernstein derivative of X.</summary>
    public BernsteinPolynomial XDt { get; }

    /// <summary>Hodograph y-component y'(t) — exact Bernstein derivative of Y.</summary>
    public BernsteinPolynomial YDt { get; }

    /// <summary>Acceleration x-component x''(t) — exact second derivative of X.</summary>
    public BernsteinPolynomial XDt2 { get; }

    /// <summary>Acceleration y-component y''(t) — exact second derivative of Y.</summary>
    public BernsteinPolynomial YDt2 { get; }

    /// <summary>
    /// Parametric speed sigma(t) = sqrt(x'(t)^2 + y'(t)^2), represented as a Bernstein
    /// polynomial via the library's polynomial square root of (XDt^2 + YDt^2).
    ///
    /// IMPORTANT: for a general Bezier curve the radicand is NOT a perfect polynomial
    /// square — that is exactly the Pythagorean-hodograph property — so this property is
    /// an APPROXIMATION (exact only for PH-like curves, e.g. straight lines). Polynomial
    /// square roots are also intrinsically hard to approximate near cusps, where the
    /// radicand approaches 0 (sqrt has unbounded slope there). This property is not
    /// wired into the base-class arc-length API; it is exposed for consumers directly.
    ///
    /// Lazily computed ONCE on first access and cached (C# 'field'-backed property);
    /// the initialization race is benign (idempotent value).
    /// </summary>
    public BernsteinPolynomial SDt
    {
        get
        {
            field ??= (XDt.Square() + YDt.Square()).Sqrt();

            return field;
        }
    }

    /// <summary>
    /// Arc length s(t) = Integral_0^t SDt — the exact Bernstein antiderivative of the
    /// (approximate) speed polynomial, with zero integration constant (s(0) = 0).
    /// Inherits the approximation quality of <see cref="SDt"/>; see the caveat there.
    /// Lazily computed on first access and cached.
    /// </summary>
    public BernsteinPolynomial S
    {
        get
        {
            field ??= SDt.Integral();

            return field;
        }
    }

    /// <summary>x-coordinate of the start point: X(MinTime) = X.Coeffs[0] (exact
    /// endpoint interpolation).</summary>
    public double X0
        => X.GetValue(MinTime);

    /// <summary>x-coordinate of the end point: X(MaxTime) = last X coefficient (exact).</summary>
    public double X1
        => X.GetValue(MaxTime);

    /// <summary>y-coordinate of the start point (exact).</summary>
    public double Y0
        => Y.GetValue(MinTime);

    /// <summary>y-coordinate of the end point (exact).</summary>
    public double Y1
        => Y.GetValue(MaxTime);

    /// <summary>Enables bounding-box based culling in shape-intersection tests
    /// (member of <see cref="IFloat64BoundedShape2D"/>).</summary>
    public bool IntersectionTestsEnabled
        => true;

    // =========================================================================================
    // §4. VALIDATION AND PATH-MODE CONVERSION
    // =========================================================================================

    /// <summary>
    /// NOT IMPLEMENTED — this override unconditionally throws
    /// <see cref="NotImplementedException"/>. It satisfies the base-class signature but
    /// performs no validation; callers must not invoke it (see the reference document,
    /// "Known Issues"). A reasonable future implementation would check for finite
    /// coefficients and, e.g., degree consistency.
    /// </summary>
    public override bool IsValid()
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// Returns this curve if it is already finite (non-periodic); otherwise returns a
    /// new BezierCurve2D wrapping the same X, Y polynomials with periodicity disabled.
    /// </summary>
    public override Float64Path2D ToFinitePath()
    {
        return IsFinite
            ? this
            : new BezierCurve2D(X, Y, false, Tolerance);
    }

    /// <summary>
    /// Returns this curve if it is already periodic; otherwise returns a new
    /// BezierCurve2D wrapping the same X, Y polynomials with periodicity enabled.
    /// </summary>
    public override Float64Path2D ToPeriodicPath()
    {
        return IsPeriodic
            ? this
            : new BezierCurve2D(X, Y, true, Tolerance);
    }

    // =========================================================================================
    // §5. POINT AND DERIVATIVE EVALUATION
    //
    //  All evaluations use the PRECOMPUTED exact polynomial forms — no numerical
    //  differentiation anywhere. NOTE: unlike PhBezierCurve2D, the parameter t is NOT
    //  clamped to [0, 1] here; parameters outside the unit interval simply extrapolate
    //  the underlying polynomial.
    // =========================================================================================

    /// <summary>Evaluates the curve point r(t) = (X(t), Y(t)).</summary>
    /// <param name="t">Parameter (NOT clamped; values outside [0, 1] extrapolate).</param>
    public override LinFloat64Vector2D GetValue(double t)
    {
        return LinFloat64Vector2D.Create(
            X.GetValue(t),
            Y.GetValue(t)
        );
    }

    /// <summary>Evaluates the hodograph r'(t) = (x'(t), y'(t)) — exact.</summary>
    /// <param name="t">Parameter (NOT clamped).</param>
    public override LinFloat64Vector2D GetDerivative1Value(double t)
    {
        return LinFloat64Vector2D.Create(
            XDt.GetValue(t),
            YDt.GetValue(t)
        );
    }

    /// <summary>Evaluates the acceleration r''(t) = (x''(t), y''(t)) — exact.</summary>
    /// <param name="t">Parameter (NOT clamped).</param>
    public override LinFloat64Vector2D GetDerivative2Value(double t)
    {
        return LinFloat64Vector2D.Create(
            XDt2.GetValue(t),
            YDt2.GetValue(t)
        );
    }

    // =========================================================================================
    // §6. BEZIER REPRESENTATION AND MASS PROPERTIES
    // =========================================================================================

    /// <summary>
    /// Returns the Bezier control points of this curve. Since X and Y are equal-degree
    /// Bernstein polynomials, r(t) is EXACTLY the Bezier curve whose i-th control point
    /// is the coefficient pair (X.Coeffs[i], Y.Coeffs[i]).
    /// NOTE: because of constructor-time simplification, the returned list may contain
    /// FEWER points than the polygon originally supplied to <see cref="FromPolygon"/>
    /// (negligible leading coefficient pairs are pruned).
    /// </summary>
    /// <returns>Control point list of length Degree + 1.</returns>
    public IReadOnlyList<LinFloat64Vector2D> GetControlPoints()
    {
        // Equal degree of X and Y is a constructor invariant (SimplifyToEqualDegree).
        Debug.Assert(X.Degree == Y.Degree);

        return (X.Degree + 1).GetRange(i =>
            LinFloat64Vector2D.Create(
                X.Coeffs[i],
                Y.Coeffs[i]
            )
        ).ToArray();
    }

    /// <summary>
    /// Computes the centroid of the curve as the mean of `sampleCount` positions sampled
    /// UNIFORMLY IN THE PARAMETER t over [0, 1] — a parameter-uniform centroid, not the
    /// arc-length-weighted center of mass. (Unlike the PH case, the arc-length-weighted
    /// centroid is not available in closed polynomial form here, since r(t)*sigma(t) is
    /// not a polynomial for a general Bezier curve.)
    /// </summary>
    /// <param name="sampleCount">Number of uniform parameter samples (default 1024).</param>
    public LinFloat64Vector2D GetCentroid(int sampleCount = 1024)
    {
        // Parameter-uniform mean of the curve position over [0, 1].
        return 0d.GetLinearRange(1d, sampleCount)
            .Select(GetValue)
            .Aggregate(
                LinFloat64Vector2D.Zero,
                (a, b) => a + b
            ) / sampleCount;
    }

    // =========================================================================================
    // §7. BOUNDING BOXES
    //
    //  The tight axis-aligned box follows from EXACT (subdivision-based,
    //  tolerance-controlled) min/max computation of the coordinate polynomials. Box
    //  FITTING is EXACT for any axis-aligned affine map — a consequence of the affine
    //  invariance of the Bezier form (map the control points, get the mapped curve).
    //  No similarity special-casing is needed here, in contrast to PhBezierCurve2D.
    // =========================================================================================

    /// <summary>
    /// Tight axis-aligned bounding box at the DEFAULT tolerance
    /// (Float64Utils.DefaultTolerance — note: not the instance <see cref="Tolerance"/>).
    /// </summary>
    public Float64BoundingBox2D GetBoundingBox()
    {
        return GetBoundingBox(Float64Utils.DefaultTolerance);
    }

    /// <summary>
    /// Tight axis-aligned bounding box: the exact minimum/maximum of the Bernstein
    /// polynomials X(t) and Y(t) over [0, 1] (subdivision-based Bernstein min/max within
    /// the given tolerance) form the box corners. The box is tight up to the tolerance —
    /// no control-polygon convex-hull slack.
    /// </summary>
    /// <param name="tolerance">Tolerance of the polynomial min/max computation.</param>
    public Float64BoundingBox2D GetBoundingBox(double tolerance)
    {
        var (xMin, xMax) = X.GetMinMaxValues(tolerance);
        var (yMin, yMax) = Y.GetMinMaxValues(tolerance);

        return Float64BoundingBox2D.Containing(xMin, yMin, xMax, yMax);
    }

    /// <summary>
    /// Returns a bounding-box COMPOSER (incrementally extendable box) initialized with
    /// the tight bounding box of this curve.
    /// </summary>
    public Float64BoundingBoxComposer2D GetBoundingBoxComposer()
    {
        return GetBoundingBox().GetBoundingBoxComposer();
    }

    /// <summary>
    /// Returns a new Bezier curve fitted exactly into the target bounding box box2.
    ///
    /// The axis-aligned affine map x -> sx*x + tx, y -> sy*y + ty carrying the current
    /// bounding box onto box2 (from the box API GetMapTo) is applied DIRECTLY to the
    /// control points. By the affine invariance of the Bezier form this is EXACT for
    /// ANY per-axis scales (uniform or not) — no re-fitting is ever required, unlike
    /// the PH sibling class which can only absorb similarities exactly.
    /// Periodicity flag and tolerance are preserved.
    /// </summary>
    /// <param name="box2">Target bounding box.</param>
    public BezierCurve2D SetBoundingBox(Float64BoundingBox2D box2)
    {
        // Per-axis affine map (scales + translations) from the current box onto box2.
        var ((sx, sy), (tx, ty)) =
            GetBoundingBox().GetMapTo(box2);

        // Affine invariance: mapping the control points maps the whole curve exactly.
        var controlPoints =
            GetControlPoints().Select(p =>
                LinFloat64Vector2D.Create(
                    sx * p.X + tx,
                    sy * p.Y + ty
                )
            ).ToArray();

        return FromPolygon(controlPoints, IsPeriodic, Tolerance);
    }

    // =========================================================================================
    // §8. TESSELLATION AND SAMPLING
    //
    //  Three polyline exports built on parameter-sample generators. The ADAPTIVE
    //  sampler (GetAdaptiveTimeSamples) and the uniform samplers are BASE-CLASS
    //  members here: this class does NOT provide the cusp-aware adaptive sampler that
    //  PhBezierCurve2D specializes. 'SamplingOptions' likewise denotes the nested
    //  SamplingOptions type inherited from Float64Path2D (this class declares no
    //  hiding subtype of its own). GetPoint(t) is the base-class accessor for GetValue.
    // =========================================================================================

    /// <summary>
    /// Tessellates the curve into an ADAPTIVE polyline: sample parameters from the
    /// (inherited) adaptive sampler, mapped through the curve point evaluation.
    /// </summary>
    /// <param name="samplingOptions">Adaptive sampling options (defaults when null).</param>
    public Float64Polyline2D ToAdaptivePolyline(SamplingOptions? samplingOptions = null)
    {
        samplingOptions ??= new SamplingOptions();

        return new Float64Polyline2D(
            GetAdaptiveTimeSamples(samplingOptions).Select(GetPoint)
        );
    }

    /// <summary>
    /// Tessellates the curve into a polyline with sampleCount points at UNIFORM
    /// PARAMETER spacing over [0, 1] (base-class GetUniformTimeSamples).
    /// </summary>
    /// <param name="sampleCount">Number of sample points (must be ≥ 2).</param>
    /// <exception cref="ArgumentException">Thrown when sampleCount &lt; 2.</exception>
    public Float64Polyline2D ToUniformTimePolyline(int sampleCount)
    {
        if (sampleCount < 2)
            throw new ArgumentException("Sample count must be at least 2", nameof(sampleCount));

        return new Float64Polyline2D(
            GetUniformTimeSamples(sampleCount).Select(GetPoint)
        );
    }

    /// <summary>
    /// Tessellates the curve into a polyline with sampleCount points at UNIFORM
    /// ARC-LENGTH spacing, using the BASE-CLASS inversion machinery
    /// (GetUniformArcLengthTimeSamples — generic numerical arc-length inversion; this
    /// class does not override it with a polynomial-based specialization).
    /// </summary>
    /// <param name="sampleCount">Number of sample points (must be ≥ 2).</param>
    /// <exception cref="ArgumentException">Thrown when sampleCount &lt; 2.</exception>
    public Float64Polyline2D ToUniformArcLengthPolyline(int sampleCount)
    {
        if (sampleCount < 2)
            throw new ArgumentException("Sample count must be at least 2", nameof(sampleCount));

        return new Float64Polyline2D(
            GetUniformArcLengthTimeSamples(sampleCount).Select(GetPoint)
        );
    }

    // =========================================================================================
    // §9. SHAPE ANALYSIS (CUSPS, LOOPS)
    // =========================================================================================

    /// <summary>
    /// Finds all cusp parameters of the curve.
    ///
    /// A cusp is a parameter where the hodograph vanishes: r'(t) = (0, 0). The
    /// implementation isolates the real roots of XDt and of YDt separately (Bernstein
    /// root isolation) and matches root pairs that coincide within 2 * tolerance (the
    /// doubled tolerance absorbs the root finder's own uncertainty); each matched pair
    /// is averaged into one cusp parameter.
    /// </summary>
    /// <param name="tolerance">Root-matching tolerance.</param>
    /// <returns>List of approximate cusp parameters in [0, 1].</returns>
    public IReadOnlyList<double> FindCuspTimeValues(double tolerance = Float64Utils.DefaultTolerance)
    {
        // Real roots of x'(t) and of y'(t) on [0, 1].
        var xRoots = XDt.FindRoots(tolerance);
        var yRoots = YDt.FindRoots(tolerance);

        var cuspTimes = new List<double>();

        // Common roots of both components = cusps.
        foreach (var rx in xRoots)
        {
            foreach (var ry in yRoots)
            {
                if (rx.IsNearEqual(ry, 2 * tolerance))
                    cuspTimes.Add(0.5 * (rx + ry));
            }
        }

        return cuspTimes;
    }

    /// <summary>
    /// Returns true when the curve has at least one cusp (a parameter where both
    /// hodograph components vanish simultaneously — see
    /// <see cref="FindCuspTimeValues"/>). Early-exit variant of the same common-root
    /// matching.
    /// </summary>
    /// <param name="tolerance">Root-matching tolerance.</param>
    public bool HasCusps(double tolerance = Float64Utils.DefaultTolerance)
    {
        var xRoots = XDt.FindRoots(tolerance);
        var yRoots = YDt.FindRoots(tolerance);

        foreach (var rx in xRoots)
        {
            foreach (var ry in yRoots)
            {
                if (rx.IsNearEqual(ry, 2 * tolerance))
                    return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Returns true when the curve self-intersects (has a loop).
    /// The test tessellates the curve into an adaptive polyline (via the INHERITED
    /// adaptive sampler — not the cusp-aware PH specialization) and runs a segment
    /// self-intersection test on the polyline. This is approximation-based;
    /// near-tangential self-touchings below the sampling accuracy may be missed.
    /// </summary>
    /// <param name="samplingOptions">Optional adaptive sampling options (defaults when null).</param>
    public bool HasLoops(SamplingOptions? samplingOptions = null)
    {
        return ToAdaptivePolyline(samplingOptions).HasSelfIntersection();
    }

    // =========================================================================================
    // §10. AREA BETWEEN CURVE AND CONTROL POLYGON
    //
    //  MATHEMATICS
    //  ----------
    //  Control polygon contribution — SHOELACE formula over the CLOSED polygon
    //  P0 -> P1 -> ... -> Pn -> P0 (the closing edge Pn -> P0 IS included):
    //      A_poly = 1/2 * sum_i (x_i * y_{i+1} - y_i * x_{i+1})   (cyclic indices).
    //
    //  Curve contribution — the "sector" integral of the curve with respect to the
    //  ORIGIN (the Green's-theorem integrand WITHOUT closing the contour):
    //      I_curve = 1/2 * Integral_0^1 ( x(t) y'(t) - y(t) x'(t) ) dt.
    //  For a Bernstein integrand of degree d with coefficients c_i, the integral over
    //  [0, 1] is computed EXACTLY as (sum_i c_i) / (d + 1), because every Bernstein
    //  basis function of degree d integrates to 1 / (d + 1) on [0, 1].
    //
    //  Returned value:  A = A_poly - I_curve.
    //
    //  GEOMETRIC INTERPRETATION (exact identities — see the reference document):
    //   * Closing the curve with the chord r(1) -> r(0) contributes the extra term
    //     1/2 * (x(1) y(0) - y(1) x(0)), hence
    //         I_curve = A_curveClosed - 1/2 (x(1) y(0) - y(1) x(0)),
    //     where A_curveClosed is the signed area enclosed by (curve + closing chord).
    //   * Therefore
    //         A = [A_poly - A_curveClosed] + 1/2 (x(1) y(0) - y(1) x(0))
    //           = A_between + 1/2 (Pn x P0),
    //     where A_between := A_poly - A_curveClosed is the signed area of the closed
    //     contour "open control polygon P0..Pn followed by the REVERSED curve" — the
    //     true, translation-INVARIANT signed area enclosed between the control polygon
    //     and the curve.
    //   * The extra term 1/2 (Pn x P0) depends on the ABSOLUTE placement of the curve
    //     (it is not translation-invariant). It vanishes — and this method becomes a
    //     pure "area between polygon and curve" — exactly when r(0) and r(1) are
    //     collinear with the origin; in particular for CLOSED curves (r(0) = r(1)) or
    //     when an endpoint is the origin. Callers needing the translation-invariant
    //     quantity can subtract 1/2 * (x(1) y(0) - y(1) x(0)) from the signed result.
    // =========================================================================================

    /// <summary>
    /// Computes a signed-area signature of the region spanned between the curve and its
    /// control polygon: the shoelace area of the CLOSED control polygon minus the
    /// origin-referenced sector integral of the curve (see the section banner for the
    /// full derivation and the translation-dependence caveat).
    /// This quantity is used by the PH refitting pipeline as an area signature of a
    /// polyline (a BezierCurve2D built FROM a polyline) to validate PH fits.
    /// </summary>
    /// <param name="signed">If true, returns the signed value; otherwise its absolute value.</param>
    /// <returns>The area value (signed or absolute per the flag).</returns>
    public double GetAreaBetweenCurveAndControlPolygon(bool signed = false)
    {
        var pts = GetControlPoints();
        var n = pts.Count;
        if (n < 2) return 0.0;

        // --- Closed control polygon area via the shoelace formula ---
        // Open edges P_i -> P_{i+1}:
        var polySum = 0.0;
        for (var i = 0; i < n - 1; i++)
        {
            polySum += pts[i].X * pts[i + 1].Y - pts[i].Y * pts[i + 1].X;
        }

        // Closing edge P_n -> P_0 (the polygon is treated as CLOSED):
        polySum += pts[n - 1].X * pts[0].Y - pts[n - 1].Y * pts[0].X;
        var polyAreaSigned = 0.5 * polySum;

        // --- Curve sector integral: 1/2 * Integral_0^1 (x y' - y x') dt ---
        // Exact Bernstein product; the integrand is the z-component of r(t) x r'(t).
        var integrand = X * YDt - Y * XDt;
        var deg = integrand.Degree;
        if (deg < 0)
        {
            // Integrand is the ZERO polynomial: r(t) and r'(t) are everywhere parallel,
            // i.e. the curve is a straight line through the origin (or a point at the
            // origin) — the swept sector area is EXACTLY zero, so the result is just
            // the closed-polygon area. (A straight line NOT through the origin yields
            // a non-zero constant integrand of degree 0 and takes the general branch.)
            var curveAreaSigned = 0.0;
            var areaSigned = polyAreaSigned - curveAreaSigned;
            return signed ? areaSigned : Math.Abs(areaSigned);
        }

        // Exact integral via the Bernstein identity
        //     Integral_0^1 p(t) dt = (sum of coefficients) / (degree + 1).
        var coeffSum = 0.0;
        var coeffs = integrand.Coeffs;
        for (var i = 0; i <= deg; i++)
            coeffSum += coeffs[i];

        var integralValue = coeffSum / (deg + 1);
        var curveAreaSignedHalf = 0.5 * integralValue;

        // Polygon area minus curve sector area (see the section banner for the exact
        // geometric meaning and the translation-dependence caveat).
        var totalSignedArea = polyAreaSigned - curveAreaSignedHalf;

        return signed ? totalSignedArea : Math.Abs(totalSignedArea);
    }

    // =========================================================================================
    // §11. DISTANCE COMPUTATIONS
    //
    //  All methods minimize the SQUARED distance (smooth in the parameter) with
    //  safeguarded Newton iterations seeded by a uniform multi-start grid; the domain
    //  endpoints are always included as candidates; all function/derivative values come
    //  from the exact precomputed polynomials. The curve-curve members are typed
    //  specifically against PhBezierCurve2D (the ordinary-Bezier / PH-curve pairing
    //  used e.g. by the PH refitting workflow); no Bezier<->Bezier overload exists in
    //  this file.
    // =========================================================================================

    /// <summary>
    /// Compute minimum distance between this PH curve and a point (px, py).
    /// Uses Newton–Raphson with multi-start sampling and bisection fallback.
    /// </summary>
    /// <remarks>
    /// OBJECTIVE: D(t) = |r(t) - p|^2 with
    ///     f  = D'(t)/2 = (r - p) · r',
    ///     df = D''(t)/2 = |r'|^2 + (r - p) · r''.
    /// Newton step t <- t - f/df, accepted only while it stays inside [0, 1] (an
    /// out-of-bounds step aborts that start). Multi-start over samples + 1 uniform
    /// starting points plus the two endpoints covers all local-minimum basins; the
    /// smallest squared distance found is returned.
    /// </remarks>
    /// <param name="px">x-coordinate of the query point.</param>
    /// <param name="py">y-coordinate of the query point.</param>
    /// <param name="samples">Number of uniform starting points (default 20).</param>
    /// <param name="tolerance">Convergence tolerance on f.</param>
    /// <param name="maxIter">Newton iteration budget per start (default 50).</param>
    public double GetMinDistanceToPoint(double px, double py, int samples = 20, double tolerance = Float64Utils.DefaultTolerance, int maxIter = 50)
    {
        var minDistSq = double.PositiveInfinity;

        // 1. Endpoints as guaranteed candidates.
        var dx0 = X.GetValue(0.0) - px;
        var dy0 = Y.GetValue(0.0) - py;
        minDistSq = Math.Min(minDistSq, dx0 * dx0 + dy0 * dy0);

        var dx1 = X.GetValue(1.0) - px;
        var dy1 = Y.GetValue(1.0) - py;
        minDistSq = Math.Min(minDistSq, dx1 * dx1 + dy1 * dy1);

        // 2. Interior candidates with multi-start Newton on f = 1/2 D'(t).
        for (var k = 0; k <= samples; k++)
        {
            var t = (double)k / samples;

            for (var iter = 0; iter < maxIter; iter++)
            {
                var xt = X.GetValue(t);
                var yt = Y.GetValue(t);
                var xdt = XDt.GetValue(t);
                var ydt = YDt.GetValue(t);

                var fx = xt - px;
                var fy = yt - py;

                var f = fx * xdt + fy * ydt;
                var df = xdt * xdt + ydt * ydt + fx * XDt2.GetValue(t) + fy * YDt2.GetValue(t);

                if (Math.Abs(f) < tolerance)
                    break; // converged

                if (Math.Abs(df) > 1e-14)
                {
                    var newton = t - f / df;

                    if (newton is >= 0 and <= 1)
                        t = newton;
                    else
                        break; // out of bounds, discard
                }
                else
                    break;
            }

            // Evaluate distance at the converged (or abandoned) parameter.
            var dx = X.GetValue(t) - px;
            var dy = Y.GetValue(t) - py;
            var distSq = dx * dx + dy * dy;

            minDistSq = Math.Min(minDistSq, distSq);
        }

        return Math.Sqrt(minDistSq);
    }

    /// <summary>
    /// Compute minimum distance between this 2D PH curve and a line segment AB.
    /// </summary>
    /// <remarks>
    /// For each curve parameter t the closest point ON THE SEGMENT is the clamped
    /// projection  q(t) = A + clamp(((r(t)-A)·d)/|d|^2, 0, 1) · d,  d = B - A, so the
    /// objective is the piecewise-smooth D(t) = |r(t) - q(t)|^2 (interior projection
    /// vs. endpoint-projection active sets). The Newton iteration uses
    ///     f  = (r - q) · r',      df ≈ |r'|^2 + (r - q) · r''
    /// (q treated as locally fixed — an active-set heuristic), with steps accepted only
    /// inside [0, 1]. Candidates: both segment endpoints against the curve (via
    /// <see cref="GetMinDistanceToPoint"/>), plus one multi-start Newton sweep for the
    /// curve-vs-segment-interior distance.
    /// </remarks>
    /// <param name="ax">x-coordinate of segment start A.</param>
    /// <param name="ay">y-coordinate of segment start A.</param>
    /// <param name="bx">x-coordinate of segment end B.</param>
    /// <param name="by">y-coordinate of segment end B.</param>
    /// <param name="samples">Number of uniform starting points (default 20).</param>
    /// <param name="tolerance">Convergence tolerance on f.</param>
    /// <param name="maxIter">Newton iteration budget per start (default 50).</param>
    public double GetMinDistanceToLineSegment(double ax, double ay, double bx, double by, int samples = 20, double tolerance = Float64Utils.DefaultTolerance, int maxIter = 50)
    {
        var minDistSq = double.PositiveInfinity;
        var dx = bx - ax;
        var dy = by - ay;
        var dd = dx * dx + dy * dy;

        // 1. Endpoints A, B vs curve.
        minDistSq = Math.Min(minDistSq, Math.Pow(GetMinDistanceToPoint(ax, ay), 2));
        minDistSq = Math.Min(minDistSq, Math.Pow(GetMinDistanceToPoint(bx, by), 2));

        // 2. this vs segment interior (multi-start Newton with clamped projection).
        for (var k = 0; k <= samples; k++)
        {
            var t = (double)k / samples;

            for (var iter = 0; iter < maxIter; iter++)
            {
                var xt = X.GetValue(t);
                var yt = Y.GetValue(t);
                var xdt = XDt.GetValue(t);
                var ydt = YDt.GetValue(t);

                // Projection of r(t) onto AB (clamped to the segment).
                var vx = xt - ax;
                var vy = yt - ay;
                var u = (vx * dx + vy * dy) / dd;
                u = Math.Max(0.0, Math.Min(1.0, u));
                var qx = ax + u * dx;
                var qy = ay + u * dy;

                // Residual against the projected point.
                var fx = xt - qx;
                var fy = yt - qy;
                var f = fx * xdt + fy * ydt;

                if (Math.Abs(f) < tolerance) break;

                var d2 = xdt * xdt + ydt * ydt
                                 + fx * XDt2.GetValue(t)
                                 + fy * YDt2.GetValue(t);

                if (Math.Abs(d2) > 1e-14)
                {
                    var newton = t - f / d2;
                    if (newton is >= 0 and <= 1) t = newton;
                    else break;
                }
                else break;
            }

            // Final distance candidate (projection recomputed at the final t).
            var xt2 = X.GetValue(t);
            var yt2 = Y.GetValue(t);
            var vx2 = xt2 - ax;
            var vy2 = yt2 - ay;
            var u2 = (vx2 * dx + vy2 * dy) / dd;
            u2 = Math.Max(0.0, Math.Min(1.0, u2));
            var qx2 = ax + u2 * dx;
            var qy2 = ay + u2 * dy;
            var dx2 = xt2 - qx2;
            var dy2 = yt2 - qy2;
            minDistSq = Math.Min(minDistSq, dx2 * dx2 + dy2 * dy2);
        }

        return Math.Sqrt(minDistSq);
    }

    /// <summary>
    /// Construct squared distance function between two PH curves
    /// as a rational bivariate Bernstein polynomial.
    /// </summary>
    /// <remarks>
    /// EXACT construction: X(t) and Y(t) are embedded as bivariate Bernstein
    /// polynomials constant in s (FromT), curve2's X(s), Y(s) as polynomials constant
    /// in t (FromS); then
    ///     D(t, s) = (X(t) - X2(s))^2 + (Y(t) - Y2(s))^2
    /// is formed by exact bivariate Bernstein arithmetic, wrapped as a rational function
    /// with constant unit denominator (the case at hand is purely polynomial).
    /// </remarks>
    /// <param name="curve2">The second curve (a PH Bezier curve).</param>
    public RationalBernsteinPolynomial2D GetDistanceSquaredFunction(PhBezierCurve2D curve2)
    {
        // X component
        var x1 = BernsteinPolynomial2D.FromT(X);
        var x2 = BernsteinPolynomial2D.FromS(curve2.X);
        var dx = x1 - x2;
        var sum = dx * dx;

        // Y component
        var y1 = BernsteinPolynomial2D.FromT(Y);
        var y2 = BernsteinPolynomial2D.FromS(curve2.Y);
        var dy = y1 - y2;
        sum += dy * dy;

        // Wrap into rational form (denominator = 1 for polynomial curves)
        var denom = new BernsteinPolynomial2D(0, 0, new[,] { { 1.0 } });

        return new RationalBernsteinPolynomial2D(sum, denom);
    }

    /// <summary>
    /// Compute minimum distance between this PH curve and another
    /// </summary>
    /// <param name="curve2"></param>
    /// <param name="grid"></param>
    /// <param name="maxIter"></param>
    /// <param name="tolerance"></param>
    /// <returns></returns>
    /// <remarks>
    /// Minimizes the EXACT bivariate squared-distance function D(t, s) = |r1(t) - r2(s)|^2
    /// (see <see cref="GetDistanceSquaredFunction"/>) by a DECOUPLED (diagonal-Hessian)
    /// Newton iteration from every node of a (grid+1) x (grid+1) uniform start grid plus
    /// the four corner pairs:
    ///     f  = (1/2) ∂D/∂t = (r1 - r2) · r1',     t <- clamp(t - f / |r1'|^2),
    ///     g  = (1/2) ∂D/∂s = -(r1 - r2) · r2',    s <- clamp(s - g / |r2'|^2).
    /// Each update is an exact line minimization along one parameter with the other held
    /// fixed (the mixed second derivative ∂²D/∂t∂s is ignored). Fixed points satisfy
    /// (r1 - r2) · r1' = 0 and (r1 - r2) · r2' = 0 — the feet of a common normal of the
    /// two curves — or lie on the domain boundary. The best (t, s) over all starts is
    /// returned together with the two closest points.
    /// </remarks>
    public CurveCurveDistanceResult GetMinDistanceToCurve(PhBezierCurve2D curve2, int grid = 10, int maxIter = 50, double tolerance = Float64Utils.DefaultTolerance)
    {
        var D = GetDistanceSquaredFunction(curve2);
        var minDistSq = double.PositiveInfinity;
        var tBest = 0.0;
        var sBest = 0.0;

        // Corner candidates (t, s) in {0, 1}^2.
        double[] ends = [0.0, 1.0];
        foreach (var t in ends)
            foreach (var s in ends)
            {
                var val = D.EvaluateAt(t, s);
                if (val < minDistSq)
                {
                    minDistSq = val;
                    tBest = t;
                    sBest = s;
                }
            }

        // Interior grid multistart with decoupled Newton (clamped steps).
        for (var i = 0; i <= grid; i++)
            for (var j = 0; j <= grid; j++)
            {
                var t = (double)i / grid;
                var s = (double)j / grid;

                for (var k = 0; k < maxIter; k++)
                {
                    var p1 = new[] { X.GetValue(t), Y.GetValue(t) };
                    var p2 = new[] { curve2.X.GetValue(s), curve2.Y.GetValue(s) };
                    var dr = new[] { p1[0] - p2[0], p1[1] - p2[1] };

                    var r1d = new[] { XDt.GetValue(t), YDt.GetValue(t) };
                    var r2d = new[] { curve2.XDt.GetValue(s), curve2.YDt.GetValue(s) };

                    var f = dr[0] * r1d[0] + dr[1] * r1d[1];
                    var g = -(dr[0] * r2d[0] + dr[1] * r2d[1]);

                    if (Math.Abs(f) < tolerance && Math.Abs(g) < tolerance) break;

                    var ft = r1d[0] * r1d[0] + r1d[1] * r1d[1];
                    var gs = r2d[0] * r2d[0] + r2d[1] * r2d[1];

                    if (ft > 1e-14) t = Math.Clamp(t - f / ft, 0.0, 1.0);
                    if (gs > 1e-14) s = Math.Clamp(s - g / gs, 0.0, 1.0);
                }

                var val2 = D.EvaluateAt(t, s);
                if (val2 < minDistSq)
                {
                    minDistSq = val2;
                    tBest = t;
                    sBest = s;
                }
            }

        var point1 = new[] { X.GetValue(tBest), Y.GetValue(tBest) };
        var point2 = new[] { curve2.X.GetValue(sBest), curve2.Y.GetValue(sBest) };

        return new CurveCurveDistanceResult(Math.Sqrt(minDistSq), tBest, sBest, point1, point2);
    }
}