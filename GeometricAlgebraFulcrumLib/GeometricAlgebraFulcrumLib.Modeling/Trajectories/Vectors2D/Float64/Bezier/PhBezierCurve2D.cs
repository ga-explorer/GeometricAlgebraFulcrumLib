// =============================================================================================
//  PhBezierCurve2D.cs
// ---------------------------------------------------------------------------------------------
//  Planar Pythagorean-Hodograph (PH) Bezier curves.
//
//  MATHEMATICAL CORE
//  -----------------
//  A planar parametric curve r(t) = (x(t), y(t)) is a *Pythagorean-Hodograph* curve when
//  its hodograph r'(t) = (x'(t), y'(t)) satisfies the Pythagorean condition
//
//        x'(t)^2 + y'(t)^2 = sigma(t)^2 ,     sigma(t) a polynomial in t ,
//
//  i.e. the parametric speed |r'(t)| = sigma(t) is itself a polynomial, so the arc length
//
//        s(t) = S0 + Integral_0^t sigma(tau) dtau
//
//  is available EXACTLY (no numerical quadrature) as a polynomial.
//
//  This class uses the standard generator (pre-image) representation: with real
//  polynomials u(t), v(t), w(t),
//
//        x'(t) = w(t) * ( u(t)^2 - v(t)^2 )
//        y'(t) = w(t) * ( 2 * u(t) * v(t) )
//
//  which in complex (Gauss) form reads   x' + i*y' = w * (u + i*v)^2 .  Expanding,
//
//        x'(t)^2 + y'(t)^2 = w(t)^2 * ( u(t)^2 + v(t)^2 )^2 ,
//
//  hence   sigma(t) = w(t) * ( u(t)^2 + v(t)^2 )   (for w >= 0 on [0,1]).
//
//  DEGREE STRUCTURE: with deg(u) = deg(v) = m and deg(w) = k,
//        deg(hodograph) = 2m + k ,        deg(curve) = 2m + k + 1 .
//  With constant w (k = 0): m = 1 -> cubic PH, m = 2 -> quintic PH, m = 3 -> septic PH.
//
//  DERIVED QUANTITIES (all precomputed EXACTLY in the constructor, in Bernstein form):
//        speed              sigma(t)  = w * (u^2 + v^2)
//        arc length         s(t)      = S0 + Integral sigma
//        curvature          kappa(t)  = 2 (u v' - v u') / [ w (u^2 + v^2)^2 ]
//        bending energy     dE/dt     = kappa^2 * sigma = 4 (u v' - v u')^2 / [ w (u^2+v^2)^3 ]
//
//  CLOSURE PROPERTIES: PH curves are closed under similarities (rotation, uniform scaling,
//  translation, reflection). The similarity acts on the generators: rotation by theta acts
//  on (u, v) as rotation by theta/2 (complex square-root trick), and uniform scaling by
//  lambda multiplies w by lambda. See MapUsing / ScaleBy / ReflectOnX. PH curves are NOT
//  closed under general affine or projective transformations.
//
//    FILE ORGANIZATION
//    -----------------
//    §1   Nested types (SamplingOptions, GeneratorData)
//    §2   Static construction - random generation
//    §3   Static construction - PH approximation of ordinary Bezier curves
//    §4   Static construction - Hermite-constrained randomized search (C1 / C2)
//    §5   Static construction - C2 corner blending (line-joining transitions)
//    §6   Instance state and precomputed derived polynomials (properties)
//    §7   Constructor, validation, and path-mode conversion
//    §8   Point / derivative evaluation
//    §9   Arc-length queries and arc-length parameterization
//    §10  Differential geometry (curvature, bending energy)
//    §11  Bezier representation and mass properties (control points, centroid)
//    §12  Similarity transformations
//    §13  Shape analysis (cusps, loops) [includes an incomplete commented FindLoops draft]
//    §14  Hermite constraint enforcement (end points / end derivatives / mid point / polyline)
//    §15  Subdivision (interval restriction and splitting)
//    §16  Tessellation and sampling (adaptive, uniform-time, uniform-arc-length)
//    §17  Distance computations (point, line segment, curve-curve)
//    §18  Bounding boxes (tight box, box composer, box fitting)
// =============================================================================================

using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Bernstein;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.AffineMaps.Space2D;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Bounding.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using System.Diagnostics;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using static GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier.PhBezierCurve2DRefitter;
// ReSharper disable InconsistentNaming

namespace GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier;

/// <summary>
/// A planar Pythagorean-Hodograph (PH) Bezier curve in Bernstein form.
/// The curve is stored through its generator (pre-image) polynomials u(t), v(t), w(t)
/// (see <see cref="GeneratorData"/>) from which the hodograph is built as
///     x'(t) = w(t) * (u(t)^2 - v(t)^2),   y'(t) = w(t) * (2 u(t) v(t)).
/// This guarantees the Pythagorean condition
///     x'(t)^2 + y'(t)^2 = [ w(t) * (u(t)^2 + v(t)^2) ]^2 ,
/// so the parametric speed and the arc length are EXACT polynomials.
/// All derived quantities (coordinates, 1st/2nd derivatives, speed, arc length, curvature,
/// bending-energy density) are precomputed exactly in the constructor; evaluation never
/// uses numerical differentiation or numerical quadrature.
/// </summary>
/// <remarks>
/// The class is immutable after construction (all derived state is computed eagerly in
/// the constructor) and is therefore safe for concurrent read access.
/// The parameter domain is the unit interval [0, 1] (see <see cref="Float64Path2D"/>).
/// PH curves are closed under similarity transformations (see <see cref="MapUsing"/>);
/// they are NOT closed under general affine or projective maps.
/// </remarks>
public sealed class PhBezierCurve2D :
    Float64Path2D,
    IPhBezierCurve,
    IFloat64BoundedShape2D
{
    // =========================================================================================
    // §1. NESTED TYPES
    // =========================================================================================

    // -----------------------------------------------------------------------------------------
    // §1.1  Adaptive sampling options
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// Adaptive sampling options controlling tessellation of this curve into polylines
    /// (used e.g. by <see cref="HasLoops"/> via ToAdaptivePolyline). Inherits all defaults
    /// from <see cref="Float64AdaptiveSamplingOptions"/> (MinLevel, MaxLevel, MaxChordError,
    /// MaxAngleRadians, ...). Currently a pure extension point reserved for future
    /// PH-specific sampling options.
    /// The 'new' keyword hides an identically-named nested type inherited from the base class.
    /// </summary>
    public new sealed class SamplingOptions :
        Float64AdaptiveSamplingOptions
    {
        // keep defaults; user can set MinLevel/MaxLevel/MaxChordError/MaxAngleRadians etc.
        // Add any PH-specific options here if needed later
    }

    // -----------------------------------------------------------------------------------------
    // §1.2  GeneratorData — the PH "pre-image" data defining a curve
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// Immutable container for the PH generator (pre-image) data that uniquely determines
    /// a planar PH curve:
    ///     x'(t) = W(t) * (U(t)^2 - V(t)^2)
    ///     y'(t) = W(t) * (2 * U(t) * V(t))
    /// with integration constants P0 = r(0) (initial point) and S0 = s(0) (initial arc
    /// length; usually 0).
    /// This type is a pure data holder: all constraint/derivation logic below is implemented
    /// functionally — every operation returns a NEW <see cref="GeneratorData"/> and never
    /// mutates the existing one.
    /// </summary>
    public sealed class GeneratorData
    {
        /// <summary>
        /// Pre-image polynomial u(t) — the "real part" of the complex square root of the
        /// (w-scaled) hodograph. Together with <see cref="V"/> it encodes both the tangent
        /// direction (angle 2*atan2(v,u)) and part of the speed of the curve.
        /// </summary>
        public required BernsteinPolynomial U { get; init; }

        /// <summary>
        /// Pre-image polynomial v(t) — the "imaginary part" of the complex square root of
        /// the (w-scaled) hodograph.
        /// </summary>
        public required BernsteinPolynomial V { get; init; }

        /// <summary>
        /// Speed-modulation polynomial w(t). For w(t) >= 0 on [0,1] the parametric speed is
        /// sigma(t) = w(t) * (u^2 + v^2)(t). Keep w strictly positive (e.g. all Bernstein
        /// coefficients positive, which by the non-negativity of the basis on [0,1]
        /// guarantees w > 0 there) for a regular, forward-moving curve.
        /// </summary>
        public required BernsteinPolynomial W { get; init; }

        /// <summary>
        /// Initial point r(0) = (x(0), y(0)) — the integration constant of the hodograph.
        /// </summary>
        public required LinFloat64Vector2D P0 { get; init; }

        /// <summary>
        /// Initial arc-length value s(0) — the integration constant of the speed polynomial.
        /// Usually 0; non-zero values simply offset all arc-length measurements.
        /// </summary>
        public required double S0 { get; init; }


        /// <summary>
        /// Deconstructs the generator data into its five components
        /// (u, v, w, p0, s0) — enables the tuple syntax used throughout this file.
        /// </summary>
        public void Deconstruct(out BernsteinPolynomial u, out BernsteinPolynomial v, out BernsteinPolynomial w, out LinFloat64Vector2D p0, out double s0)
        {
            u = U;
            v = V;
            w = W;
            p0 = P0;
            s0 = S0;
        }


        // -------------------------------------------------------------------------------------
        // §1.3  GeneratorData — derived polynomial queries (hodograph and its derivative)
        // -------------------------------------------------------------------------------------

        /// <summary>
        /// Computes the hodograph (first-derivative) polynomials
        ///     x'(t) = w (u^2 - v^2),     y'(t) = 2 w u v ,
        /// simplified to a common Bernstein degree (so that e.g. control-point extraction
        /// and equal-degree arithmetic are well-defined).
        /// </summary>
        /// <param name="tolerance">Coefficient-magnitude tolerance used by the simplifier.</param>
        /// <returns>The pair (x'(t), y'(t)) as equal-degree Bernstein polynomials.</returns>
        public Pair<BernsteinPolynomial> GetTangentPolynomials(double tolerance = Float64Utils.DefaultTolerance)
        {
            return BernsteinPolynomial.SimplifyToEqualDegree(
                W * (U * U - V * V),
                2 * W * U * V,
                tolerance
            );
        }

        /// <summary>
        /// Computes the second-derivative polynomials x''(t), y''(t) by exact symbolic
        /// differentiation of the hodograph polynomials, again simplified to a common degree.
        /// </summary>
        /// <param name="tolerance">Coefficient-magnitude tolerance used by the simplifier.</param>
        /// <returns>The pair (x''(t), y''(t)) as equal-degree Bernstein polynomials.</returns>
        public Pair<BernsteinPolynomial> GetAccelerationPolynomials(double tolerance = Float64Utils.DefaultTolerance)
        {
            var (xDt, yDt) =
                GetTangentPolynomials(tolerance);

            return BernsteinPolynomial.SimplifyToEqualDegree(
                xDt.Derivative(),
                yDt.Derivative(),
                tolerance
            );
        }

        /// <summary>
        /// Computes BOTH the hodograph pair (x', y') and the acceleration pair (x'', y'')
        /// in one call, each pair simplified to a common degree. Used by the DEBUG
        /// verification blocks of the constraint-setting methods below.
        /// </summary>
        /// <param name="tolerance">Coefficient-magnitude tolerance used by the simplifier.</param>
        /// <returns>A nested pair ((x', y'), (x'', y'')).</returns>
        public Pair<Pair<BernsteinPolynomial>> GetTangentAccelerationPolynomials(double tolerance = Float64Utils.DefaultTolerance)
        {
            var (xDt, yDt) =
                GetTangentPolynomials(tolerance);

            var (xDt2, yDt2) =
                BernsteinPolynomial.SimplifyToEqualDegree(
                    xDt.Derivative(),
                    yDt.Derivative(),
                    tolerance
                );

            return new Pair<Pair<BernsteinPolynomial>>(
                (xDt, yDt),
                (xDt2, yDt2)
            );
        }


        // -------------------------------------------------------------------------------------
        // §1.4  GeneratorData — Hermite (end-constraint) enforcement
        //
        //  All methods in this group return a NEW GeneratorData whose generators satisfy
        //  prescribed end derivatives. The mathematical background:
        //
        //  TANGENT CONSTRAINT: write the target tangent as T = r (cos(phi), sin(phi)) with
        //  r = |T|, phi = atan2(Ty, Tx). Since
        //      r' = w (u^2 - v^2, 2 u v) = w (u^2 + v^2) (cos 2psi, sin 2psi),
        //  with psi = atan2(v, u), the constraint r'(endpoint) = T is solved exactly by the
        //  *complex square root* of T / w:
        //      u = sqrt(r / w) * cos(phi / 2),     v = sqrt(r / w) * sin(phi / 2).
        //  Because a Bernstein polynomial interpolates its first and last coefficient
        //  (p(0) = c0, p(1) = cn), assigning these values to the end coefficients of U and V
        //  enforces the constraint exactly.
        //
        //  ACCELERATION CONSTRAINT: differentiating the hodograph gives
        //      x'' = w' (u^2 - v^2) + 2 w (u u' - v v')
        //      y'' = 2 w' u v      + 2 w (u' v + u v')
        //  which, at an endpoint where u, v, w, w' are already known from the tangent step,
        //  is a LINEAR 2x2 system in (u', v'):
        //      [ 2wu   -2wv ] [u']   [ ax - w' (u^2 - v^2) ]
        //      [ 2wv    2wu ] [v'] = [ ay - 2 w' u v       ]
        //  The matrix is 2w * [[u, -v], [v, u]] — a scaled complex multiplication by (u + iv)
        //  — with determinant 4 w^2 (u^2 + v^2) and the closed-form solution
        //      u' = (  u*bx + v*by) / (2 w (u^2 + v^2))
        //      v' = ( -v*bx + u*by) / (2 w (u^2 + v^2)).
        //  The Bernstein endpoint-derivative relations
        //      p'(0) = n (c1 - c0)   =>   c1     = c0     + p'(0) / n
        //      p'(1) = n (cn - c[n-1])  =>  c[n-1] = cn     - p'(1) / n
        //  then convert the solved (u', v') values into the second/next-to-last coefficients.
        // -------------------------------------------------------------------------------------

        /// <summary>
        /// Returns a new <see cref="GeneratorData"/> whose generators satisfy the
        /// first-order Hermite (end-tangent) constraints
        ///     r'(0) = tangent0 ,     r'(1) = tangent1
        /// (both the direction AND the magnitude of each tangent vector are matched).
        /// Only the first/last Bernstein coefficients of U and V are modified; the interior
        /// shape of the generators and all of W are inherited unchanged.
        /// </summary>
        /// <param name="tangent0">Required hodograph value at t = 0.</param>
        /// <param name="tangent1">Required hodograph value at t = 1.</param>
        /// <returns>New generator data satisfying the constraints.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when deg(U) or deg(V) is below 2, or when |w(0)| or |w(1)| is below the
        /// default tolerance (the square-root division r/w would be numerically unstable).
        /// </exception>
        public GeneratorData SetEndDerivatives(LinFloat64Vector2D tangent0, LinFloat64Vector2D tangent1)
        {
            var (u, v, w, p0, s0) = this;

            // Degree >= 2 is required so that both end coefficients can be set
            // while at least one interior degree of freedom remains.
            if (u.Degree < 2 || v.Degree < 2)
                throw new InvalidOperationException("Generator polynomials must have degree ≥ 2 for tangent constraints");

            var uCoefArray = u.Coeffs.ToArray();
            var vCoefArray = v.Coeffs.ToArray();

            // Manipulate u, v coefficients to satisfy tangent constraints
            var w0 = w.GetValue(0);
            var w1 = w.GetValue(1);

            // Enhanced numerical stability checks:
            // (u, v) = sqrt(T / w) divides by the end values of w — reject tiny |w|.
            if (Math.Abs(w0) < Float64Utils.DefaultTolerance)
                throw new InvalidOperationException($"w(0) is too small (|w(0)| = {Math.Abs(w0)}) for stable tangent constraint");
            if (Math.Abs(w1) < Float64Utils.DefaultTolerance)
                throw new InvalidOperationException($"w(1) is too small (|w(1)| = {Math.Abs(w1)}) for stable tangent constraint");

            // --- Start tangent: (u0, v0) = sqrt(r0 / w0) * (cos(phi0/2), sin(phi0/2)) ---
            var r0 = tangent0.L2Norm();
            var phi0 = Math.Atan2(tangent0.Y, tangent0.X);
            var u0 = Math.Sqrt(Math.Max(0, r0 / w0)) * Math.Cos(phi0 / 2);   // Max(0,·) clamps roundoff-induced negatives
            var v0 = Math.Sqrt(Math.Max(0, r0 / w0)) * Math.Sin(phi0 / 2);

            // --- End tangent: (u1, v1) = sqrt(r1 / w1) * (cos(phi1/2), sin(phi1/2)) ---
            var r1 = tangent1.L2Norm();
            var phi1 = Math.Atan2(tangent1.Y, tangent1.X);
            var u1 = Math.Sqrt(Math.Max(0, r1 / w1)) * Math.Cos(phi1 / 2);
            var v1 = Math.Sqrt(Math.Max(0, r1 / w1)) * Math.Sin(phi1 / 2);

            // Bernstein endpoint-interpolation: p(0) = c0, p(1) = cn.
            uCoefArray[0] = u0;
            uCoefArray[^1] = u1;

            vCoefArray[0] = v0;
            vCoefArray[^1] = v1;

            // Construct new Bernstein polynomials
            u = BernsteinPolynomial.Create(uCoefArray);
            v = BernsteinPolynomial.Create(vCoefArray);

            var genData =
                new GeneratorData
                {
                    U = u,
                    V = v,
                    W = w,
                    P0 = p0,
                    S0 = s0
                };

#if DEBUG
            // Verification: recompute the hodograph from the modified generators and
            // check that its endpoint values reproduce the requested tangents.
            {
                var (xDt, yDt) =
                    genData.GetTangentPolynomials();

                var t0 = LinFloat64Vector2D.Create(xDt.GetValue(0), yDt.GetValue(0));
                var t1 = LinFloat64Vector2D.Create(xDt.GetValue(1), yDt.GetValue(1));

                // Use more lenient tolerance for tangent verification
                var tangentTolerance = 1e-6;
                Debug.Assert(t0.IsNearEqual(tangent0, tangentTolerance),
                    $"Tangent0 constraint violated: expected {tangent0}, got {t0}");
                Debug.Assert(t1.IsNearEqual(tangent1, tangentTolerance),
                    $"Tangent1 constraint violated: expected {tangent1}, got {t1}");
            }
#endif

            return genData;
        }

        /// <summary>
        /// Returns a new <see cref="GeneratorData"/> whose generators satisfy the
        /// second-order Hermite (end-tangent AND end-acceleration) constraints
        ///     r'(0) = tangent0 ,  r''(0) = acceleration0 ,
        ///     r'(1) = tangent1 ,  r''(1) = acceleration1 .
        /// The first/last TWO Bernstein coefficients of U and V are modified (end values
        /// from the tangent constraints, second/next-to-last values from the acceleration
        /// constraints via p1 = p0 + p'(0)/n and c[n-1] = cn - p'(1)/n); W is inherited
        /// unchanged.
        /// </summary>
        /// <param name="tangent0">Required hodograph value at t = 0.</param>
        /// <param name="tangent1">Required hodograph value at t = 1.</param>
        /// <param name="acceleration0">Required second derivative at t = 0.</param>
        /// <param name="acceleration1">Required second derivative at t = 1.</param>
        /// <returns>New generator data satisfying the constraints.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when deg(U) or deg(V) is below 3, or when |w(0)| or |w(1)| is too small.
        /// </exception>
        /// <remarks>
        /// Note on degrees of freedom: this method fixes 8 of the generator coefficients
        /// (the first two and last two of each of U and V). With deg(U) = deg(V) = 3 the
        /// constraints determine the generators completely; higher degrees leave
        /// 2*(m - 3) free interior coefficients per generator pair for further shaping.
        /// </remarks>
        public GeneratorData SetEndDerivatives(LinFloat64Vector2D tangent0, LinFloat64Vector2D tangent1, LinFloat64Vector2D acceleration0, LinFloat64Vector2D acceleration1)
        {
            var (u, v, w, p0, s0) = this;

            // Degree >= 3 is required so that the first TWO and last TWO coefficients
            // can be set independently.
            if (u.Degree < 3 || v.Degree < 3)
                throw new InvalidOperationException("Generator polynomials must have degree ≥ 3 for acceleration constraints");

            var uCoefArray = u.Coeffs.ToArray();
            var vCoefArray = v.Coeffs.ToArray();
            var n = u.Degree;

            // Enhanced numerical stability checks
            var w0 = w.GetValue(0);
            var w1 = w.GetValue(1);

            if (Math.Abs(w0) < Float64Utils.DefaultTolerance)
                throw new InvalidOperationException($"w(0) is too small (|w(0)| = {Math.Abs(w0)}) for stable acceleration constraint");
            if (Math.Abs(w1) < Float64Utils.DefaultTolerance)
                throw new InvalidOperationException($"w(1) is too small (|w(1)| = {Math.Abs(w1)}) for stable acceleration constraint");

            // --- Tangent enforcement: complex square root of T/w at both ends ---
            var r0 = tangent0.L2Norm();
            var phi0 = Math.Atan2(tangent0.Y, tangent0.X);
            var u0 = Math.Sqrt(Math.Max(0, r0 / w0)) * Math.Cos(phi0 / 2);
            var v0 = Math.Sqrt(Math.Max(0, r0 / w0)) * Math.Sin(phi0 / 2);

            var r1 = tangent1.L2Norm();
            var phi1 = Math.Atan2(tangent1.Y, tangent1.X);
            var u1 = Math.Sqrt(Math.Max(0, r1 / w1)) * Math.Cos(phi1 / 2);
            var v1 = Math.Sqrt(Math.Max(0, r1 / w1)) * Math.Sin(phi1 / 2);

            uCoefArray[0] = u0;
            vCoefArray[0] = v0;
            uCoefArray[^1] = u1;
            vCoefArray[^1] = v1;

            // --- Acceleration enforcement: solve the 2x2 linear systems for (u', v') ---
            var wDt = w.Derivative();
            var acc0 = wDt.GetValue(0);   // w'(0)
            var acc1 = wDt.GetValue(1);   // w'(1)

            var (u0P, v0P) = SolveUvPrime(u0, v0, w0, acc0, acceleration0.X, acceleration0.Y);
            var (u1P, v1P) = SolveUvPrime(u1, v1, w1, acc1, acceleration1.X, acceleration1.Y);

            // Set inner control coefficients with bounds checking:
            //   p'(0) = n (c1 - c0)  =>  c1     = c0 + p'(0)/n
            //   p'(1) = n (cn - c[n-1]) => c[n-1] = cn - p'(1)/n
            uCoefArray[1] = u0 + u0P / n;
            vCoefArray[1] = v0 + v0P / n;

            uCoefArray[^2] = u1 - u1P / n;
            vCoefArray[^2] = v1 - v1P / n;

            // Construct new polynomials
            u = BernsteinPolynomial.Create(uCoefArray);
            v = BernsteinPolynomial.Create(vCoefArray);

            var genData = new GeneratorData
            {
                U = u,
                V = v,
                W = w,
                P0 = p0,
                S0 = s0
            };

#if DEBUG
            // Verification: recompute (x', y') and (x'', y'') from the modified
            // generators and check both the tangent and the acceleration endpoints.
            {
                var ((xDt, yDt), (xDt2, yDt2)) = genData.GetTangentAccelerationPolynomials();

                var t0 = LinFloat64Vector2D.Create(xDt.GetValue(0), yDt.GetValue(0));
                var t1 = LinFloat64Vector2D.Create(xDt.GetValue(1), yDt.GetValue(1));
                var a0 = LinFloat64Vector2D.Create(xDt2.GetValue(0), yDt2.GetValue(0));
                var a1 = LinFloat64Vector2D.Create(xDt2.GetValue(1), yDt2.GetValue(1));

                var tangentTolerance = 1e-6;
                var accelerationTolerance = 1e-4;

                Debug.Assert(t0.IsNearEqual(tangent0, tangentTolerance),
                    $"Tangent0 constraint violated: expected {tangent0}, got {t0}");
                Debug.Assert(t1.IsNearEqual(tangent1, tangentTolerance),
                    $"Tangent1 constraint violated: expected {tangent1}, got {t1}");
                Debug.Assert(a0.IsNearEqual(acceleration0, accelerationTolerance),
                    $"Acceleration0 constraint violated: expected {acceleration0}, got {a0}");
                Debug.Assert(a1.IsNearEqual(acceleration1, accelerationTolerance),
                    $"Acceleration1 constraint violated: expected {acceleration1}, got {a1}");
            }
#endif

            return genData;

            // Enhanced helper local function with better numerical handling.
            // Solves the acceleration linear system for (u', v') at ONE endpoint:
            //
            //     [ 2wu   -2wv ] [u']   [ ax - w' (u^2 - v^2) ]      bx
            //     [ 2wv    2wu ] [v'] = [ ay - 2 w' u v        ]  =  by
            //
            // The system matrix is 2w * [[u, -v], [v, u]] (a scaled complex multiplication
            // by u + iv), so det = 4 w^2 (u^2 + v^2) and the closed-form solution is
            //     u' = (  u*bx + v*by) / (2 w (u^2 + v^2))
            //     v' = ( -v*bx + u*by) / (2 w (u^2 + v^2)).
            static (double uPrime, double vPrime) SolveUvPrime(double u, double v, double w, double wPrime, double ax, double ay)
            {
                // RHS of the linear system
                var bx = ax - wPrime * (u * u - v * v);
                var by = ay - 2.0 * wPrime * u * v;

                // Matrix coefficients with enhanced stability
                var det = 4.0 * w * w * (u * u + v * v);
                if (Math.Abs(det) < 1e-12)
                {
                    // Use pseudo-inverse for near-singular cases:
                    // when u^2 + v^2 is (nearly) zero the pre-image itself vanishes and
                    // (u', v') is essentially unconstrained — return (0, 0) in that case;
                    // otherwise evaluate the algebraically equivalent formula that avoids
                    // forming det = 4 w^2 (u^2+v^2) explicitly.
                    var normSq = u * u + v * v;
                    if (normSq < 1e-14)
                        return (0, 0);

                    var uPrime = (u * bx + v * by) / (2.0 * w * normSq);
                    var vPrime = (-v * bx + u * by) / (2.0 * w * normSq);
                    return (uPrime, vPrime);
                }

                // Regular case: Cramer's rule on the 2x2 system.
                var uPrimeStable = (2.0 * w * (u * bx + v * by)) / det;
                var vPrimeStable = (2.0 * w * (-v * bx + u * by)) / det;
                return (uPrimeStable, vPrimeStable);
            }
        }


        /// <summary>
        /// Returns a new <see cref="GeneratorData"/> satisfying only the START tangent
        /// constraint r'(0) = tangent0. Only the first Bernstein coefficients of U and V
        /// are modified; everything else (including the end coefficients) is inherited.
        /// </summary>
        /// <param name="tangent0">Required hodograph value at t = 0.</param>
        /// <returns>New generator data satisfying the start-tangent constraint.</returns>
        public GeneratorData SetStartDerivative(LinFloat64Vector2D tangent0)
        {
            var (u, v, w, p0, s0) = this;

            if (u.Degree < 2 || v.Degree < 2)
                throw new InvalidOperationException("Generator polynomials must have degree ≥ 2 for tangent constraints");

            var uCoefArray = u.Coeffs.ToArray();
            var vCoefArray = v.Coeffs.ToArray();

            // Manipulate u, v coefficients to satisfy tangent constraints
            var w0 = w.GetValue(0);
            var w1 = w.GetValue(1);

            // Enhanced numerical stability checks
            if (Math.Abs(w0) < Float64Utils.DefaultTolerance)
                throw new InvalidOperationException($"w(0) is too small (|w(0)| = {Math.Abs(w0)}) for stable tangent constraint");
            if (Math.Abs(w1) < Float64Utils.DefaultTolerance)
                throw new InvalidOperationException($"w(1) is too small (|w(1)| = {Math.Abs(w1)}) for stable tangent constraint");

            // Start tangent: (u0, v0) = sqrt(r0 / w0) * (cos(phi0/2), sin(phi0/2))
            var r0 = tangent0.L2Norm();
            var phi0 = Math.Atan2(tangent0.Y, tangent0.X);
            var u0 = Math.Sqrt(Math.Max(0, r0 / w0)) * Math.Cos(phi0 / 2);
            var v0 = Math.Sqrt(Math.Max(0, r0 / w0)) * Math.Sin(phi0 / 2);

            uCoefArray[0] = u0;
            vCoefArray[0] = v0;

            // Construct new Bernstein polynomials
            u = BernsteinPolynomial.Create(uCoefArray);
            v = BernsteinPolynomial.Create(vCoefArray);

            var genData =
                new GeneratorData
                {
                    U = u,
                    V = v,
                    W = w,
                    P0 = p0,
                    S0 = s0
                };

#if DEBUG
            {
                var (xDt, yDt) =
                    genData.GetTangentPolynomials();

                var t0 = LinFloat64Vector2D.Create(xDt.GetValue(0), yDt.GetValue(0));

                // Use more lenient tolerance for tangent verification
                var tangentTolerance = 1e-6;

                Debug.Assert(t0.IsNearEqual(tangent0, tangentTolerance),
                    $"Tangent0 constraint violated: expected {tangent0}, got {t0}");
            }
#endif

            return genData;
        }

        /// <summary>
        /// Returns a new <see cref="GeneratorData"/> satisfying the START tangent AND
        /// START acceleration constraints
        ///     r'(0) = tangent0 ,     r''(0) = acceleration0 .
        /// The first TWO Bernstein coefficients of U and V are modified.
        /// </summary>
        /// <param name="tangent0">Required hodograph value at t = 0.</param>
        /// <param name="acceleration0">Required second derivative at t = 0.</param>
        /// <returns>New generator data satisfying the start constraints.</returns>
        public GeneratorData SetStartDerivatives(LinFloat64Vector2D tangent0, LinFloat64Vector2D acceleration0)
        {
            var (u, v, w, p0, s0) = this;

            if (u.Degree < 3 || v.Degree < 3)
                throw new InvalidOperationException("Generator polynomials must have degree ≥ 3 for acceleration constraints");

            var uCoefArray = u.Coeffs.ToArray();
            var vCoefArray = v.Coeffs.ToArray();
            var n = u.Degree;

            // Enhanced numerical stability checks
            var w0 = w.GetValue(0);
            var w1 = w.GetValue(1);

            if (Math.Abs(w0) < Float64Utils.DefaultTolerance)
                throw new InvalidOperationException($"w(0) is too small (|w(0)| = {Math.Abs(w0)}) for stable acceleration constraint");
            if (Math.Abs(w1) < Float64Utils.DefaultTolerance)
                throw new InvalidOperationException($"w(1) is too small (|w(1)| = {Math.Abs(w1)}) for stable acceleration constraint");

            // Tangent enforcement: complex square root of T/w at the start
            var r0 = tangent0.L2Norm();
            var phi0 = Math.Atan2(tangent0.Y, tangent0.X);
            var u0 = Math.Sqrt(Math.Max(0, r0 / w0)) * Math.Cos(phi0 / 2);
            var v0 = Math.Sqrt(Math.Max(0, r0 / w0)) * Math.Sin(phi0 / 2);

            uCoefArray[0] = u0;
            vCoefArray[0] = v0;

            // Acceleration enforcement: solve the 2x2 linear system for (u'(0), v'(0))
            var wDt = w.Derivative();
            var acc0 = wDt.GetValue(0);

            var (u0P, v0P) = SolveUvPrime(u0, v0, w0, acc0, acceleration0.X, acceleration0.Y);

            // Set inner control coefficients with bounds checking:
            //   p'(0) = n (c1 - c0)  =>  c1 = c0 + p'(0)/n
            uCoefArray[1] = u0 + u0P / n;
            vCoefArray[1] = v0 + v0P / n;

            // Construct new polynomials
            u = BernsteinPolynomial.Create(uCoefArray);
            v = BernsteinPolynomial.Create(vCoefArray);

            var genData = new GeneratorData
            {
                U = u,
                V = v,
                W = w,
                P0 = p0,
                S0 = s0
            };

#if DEBUG
            {
                var ((xDt, yDt), (xDt2, yDt2)) = genData.GetTangentAccelerationPolynomials();

                var t0 = LinFloat64Vector2D.Create(xDt.GetValue(0), yDt.GetValue(0));
                var a0 = LinFloat64Vector2D.Create(xDt2.GetValue(0), yDt2.GetValue(0));

                var tangentTolerance = 1e-6;
                var accelerationTolerance = 1e-4;

                Debug.Assert(t0.IsNearEqual(tangent0, tangentTolerance),
                    $"Tangent0 constraint violated: expected {tangent0}, got {t0}");

                Debug.Assert(a0.IsNearEqual(acceleration0, accelerationTolerance),
                    $"Acceleration0 constraint violated: expected {acceleration0}, got {a0}");
            }
#endif

            return genData;

            // Enhanced helper local function with better numerical handling.
            // Identical to the helper in the two-sided SetEndDerivatives overload —
            // solves the 2x2 acceleration system for (u', v') at one endpoint.
            static (double uPrime, double vPrime) SolveUvPrime(double u, double v, double w, double wPrime, double ax, double ay)
            {
                // RHS of the linear system
                var bx = ax - wPrime * (u * u - v * v);
                var by = ay - 2.0 * wPrime * u * v;

                // Matrix coefficients with enhanced stability
                var det = 4.0 * w * w * (u * u + v * v);
                if (Math.Abs(det) < 1e-12)
                {
                    // Use pseudo-inverse for near-singular cases
                    var normSq = u * u + v * v;
                    if (normSq < 1e-14)
                        return (0, 0);

                    var uPrime = (u * bx + v * by) / (2.0 * w * normSq);
                    var vPrime = (-v * bx + u * by) / (2.0 * w * normSq);
                    return (uPrime, vPrime);
                }

                var uPrimeStable = (2.0 * w * (u * bx + v * by)) / det;
                var vPrimeStable = (2.0 * w * (-v * bx + u * by)) / det;
                return (uPrimeStable, vPrimeStable);
            }
        }

    }

    // =========================================================================================
    // §2. STATIC CONSTRUCTION — RANDOM GENERATION
    // =========================================================================================

    /// <summary>
    /// Creates a PH curve from randomly generated Bernstein polynomials U, V, W.
    /// U and V coefficients are drawn uniformly from [-2, 2]; W coefficients from
    /// [0.25, 2]. Because the Bernstein basis is non-negative on [0,1], positive W
    /// coefficients guarantee w(t) > 0 on [0,1], hence a positive parametric speed
    /// sigma(t) = w (u^2 + v^2) (the curve is regular unless u and v vanish simultaneously).
    /// The curve starts at the origin (P0 = 0) with initial arc length S0 = 0.
    /// </summary>
    /// <param name="randGen">Random number generator.</param>
    /// <param name="uDegree">Degree of generator u.</param>
    /// <param name="vDegree">Degree of generator v.</param>
    /// <param name="wDegree">Degree of generator w.</param>
    /// <returns>A random, non-periodic PH curve of Bézier degree uDegree + vDegree + wDegree + 1
    /// (when all degrees equal m and w is used with degree m, degree 3m + 1 at most).</returns>
    public static PhBezierCurve2D CreateRandom(Random randGen, int uDegree, int vDegree, int wDegree)
    {
        // Random Bernstein coefficients: u, v symmetric around 0; w strictly positive.
        var u = BernsteinPolynomial.Create(randGen.GetFloat64Array1D(uDegree + 1, -2, 2));
        var v = BernsteinPolynomial.Create(randGen.GetFloat64Array1D(vDegree + 1, -2, 2));
        var w = BernsteinPolynomial.Create(randGen.GetFloat64Array1D(wDegree + 1, 0.25, 2));

        var genData =
            new GeneratorData
            {
                U = u,
                V = v,
                W = w,
                P0 = LinFloat64Vector2D.Zero,
                S0 = 0
            };

        return new PhBezierCurve2D(
            genData,
            false
        );
    }

    /// <summary>
    /// Creates a PH curve that (approximately) satisfies a start point p0, start tangent s0,
    /// start acceleration a0 and end point p1, using a randomized-initialize + numerical-refit
    /// strategy (the refit solver lives in <c>PhBezierCurve2DRefitter</c>, imported statically).
    ///
    /// Strategy:
    ///  1. draw random generator coefficients (u, v in [-10,10]; w in [0.1,10], kept positive);
    ///  2. run <c>RefitStartTangentAccelerationAndEndpoint</c> (Newton-type inner solver,
    ///     up to 300 iterations, tolerances 1e-8 endpoint/tangent, 1e-6 acceleration);
    ///  3. on non-convergence, perturb the INTERIOR generator coefficients with uniform
    ///     noise of amplitude 0.1 (keeping w positive via |c+noise| + 0.05) and retry,
    ///     up to maxRefitIterations outer attempts.
    /// The best-fit curve is returned even when the solver did not fully converge
    /// (success flag = false in that case).
    /// </summary>
    /// <param name="rand">Random number generator.</param>
    /// <param name="p0">Required start point r(0).</param>
    /// <param name="s0">Required start tangent r'(0).</param>
    /// <param name="a0">Required start acceleration r''(0).</param>
    /// <param name="p1">Required end point r(1).</param>
    /// <param name="degree">Generator degree (curve degree = 2*degree + wDegree + 1); default 5.</param>
    /// <param name="maxRefitIterations">Maximum number of noise-restart attempts (default 5).</param>
    /// <returns>(success, curve) — curve is the best-fit result; success reports exact convergence.</returns>
    /// <exception cref="ArgumentException">Thrown when degree is below 3
    /// (three generator coefficients per end are needed for point+tangent+acceleration control).</exception>
    public static (bool, PhBezierCurve2D) CreateRandomWithStartDerivativesAndEndpoint(
        Random rand,
        LinFloat64Vector2D p0,
        LinFloat64Vector2D s0,
        LinFloat64Vector2D a0,
        LinFloat64Vector2D p1,
        int degree = 5,
        int maxRefitIterations = 5
    )
    {
        if (degree < 3)
            throw new ArgumentException("Degree must be >= 3 for PH curve with second derivative control.");

        // Step 1️⃣ — Generate random initial generator polynomials
        var uCoeffs = rand.GetFloat64Array1D(degree + 1, -10, 10);
        var vCoeffs = rand.GetFloat64Array1D(degree + 1, -10, 10);
        var wCoeffs = rand.GetFloat64Array1D(degree + 1, 0.1, 10); // ensure positive W

        var uPoly = BernsteinPolynomial.Create(uCoeffs);
        var vPoly = BernsteinPolynomial.Create(vCoeffs);
        var wPoly = BernsteinPolynomial.Create(wCoeffs);

        var genData = new GeneratorData
        {
            U = uPoly,
            V = vPoly,
            W = wPoly,
            P0 = p0,
            S0 = 0
        };

        // Step 2️⃣ — Build the initial PH curve
        // (retained from the original implementation; the refit loop below operates
        //  directly on the generator data, so this curve itself is not used further)
        var baseCurve = new PhBezierCurve2D(genData, false);

        // Step 3️⃣ — Numerically refit to enforce endpoint while keeping start derivatives exact
        RefitResult refitResult = null!;
        var success = false;

        for (var attempt = 0; attempt < maxRefitIterations; attempt++)
        {
            refitResult = RefitStartTangentAccelerationAndEndpoint(
                generators: genData,
                p0: p0,
                p1: p1,
                s0: s0,
                a0: a0,
                endpointTolerance: 1e-8,
                tangentTolerance: 1e-8,
                accelTolerance: 1e-6,
                maxIterations: 300
            );

            if (refitResult.Converged)
            {
                success = true;
                break;
            }

            // Try again with small random noise on interior coefficients
            // (end coefficients are left untouched so the start constraints stay solvable)
            for (var i = 1; i < uCoeffs.Length - 1; i++)
                uCoeffs[i] += (rand.NextDouble() - 0.5) * 0.2;

            for (var i = 1; i < vCoeffs.Length - 1; i++)
                vCoeffs[i] += (rand.NextDouble() - 0.5) * 0.2;

            for (var i = 1; i < wCoeffs.Length - 1; i++)
                wCoeffs[i] = Math.Abs(wCoeffs[i] + (rand.NextDouble() - 0.5) * 0.2) + 0.05;

            genData = new GeneratorData
            {
                U = BernsteinPolynomial.Create(uCoeffs),
                V = BernsteinPolynomial.Create(vCoeffs),
                W = BernsteinPolynomial.Create(wCoeffs),
                P0 = p0,
                S0 = 0
            };
        }

        if (!success)
            Debug.WriteLine("⚠️ Warning: Curve did not converge perfectly, but best fit returned.");

        // Step 4️⃣ — Return the refitted final curve
        var finalCurve = new PhBezierCurve2D(refitResult.Generators, false);

        Debug.WriteLine($"✅ Random PH curve generated. {refitResult}");

        return (success, finalCurve);
    }


    // =========================================================================================
    // §3. STATIC CONSTRUCTION — PH APPROXIMATION OF ORDINARY BEZIER CURVES
    // =========================================================================================

    /// <summary>
    /// Approximates a general 2D Bézier curve with a Pythagorean Hodograph (PH) curve.
    /// </summary>
    /// <param name="controlPoints">The control points of the input Bézier curve.</param>
    /// <param name="generatorDegree">
    /// The degree of the generating polynomials u(t), v(t). 
    /// The resulting PH curve will have degree 2*m + 1. 
    /// (e.g., m=2 yields a degree 5 PH curve).
    /// </param>
    /// <param name="sampleCount">Number of samples for the Least Squares fit (use approx 20-50).</param>
    /// <returns>A new PhBezierCurve2D approximating the shape and matching the endpoints.</returns>
    /// <remarks>
    /// Heuristic degree bump: if the requested generator degree is smaller than the polygon
    /// degree (controlPoints.Count - 1), it is raised to controlPoints.Count, ensuring
    /// enough degrees of freedom for a faithful fit.
    /// </remarks>
    public static PhBezierCurve2D FromBezierControlPoints(IReadOnlyList<LinFloat64Vector2D> controlPoints, int generatorDegree = -1, int sampleCount = 50)
    {
        // Ensure the generator degree is at least the Bézier polygon degree (+1).
        if (generatorDegree < controlPoints.Count - 1)
            generatorDegree = controlPoints.Count;

        var bezierCurve =
            BezierCurve2D.FromPolygon(controlPoints, false);

        return FromBezier(bezierCurve, generatorDegree, sampleCount);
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
    /// <remarks>
    /// ALGORITHM (hodograph pre-image fitting):
    ///  1. Sample the target hodograph (x'(t), y'(t)) at Chebyshev nodes of [0,1].
    ///  2. Extract the pointwise "pre-image" (u, v) by taking the complex square root
    ///     of x' + i*y' (with w = 1):
    ///         u = sqrt((sigma + x') / 2),   v = sign(y') * sqrt((sigma - x') / 2),
    ///     where sigma = sqrt(x'^2 + y'^2). The sign ambiguity of the square root is
    ///     resolved per sample by choosing the branch closest to the previous sample
    ///     (sign continuity / branch-cut avoidance).
    ///  3. Least-squares fit U(t), V(t) of the requested degree through the samples.
    ///  4. Build the PH curve with W = 1 and P0 = (0,0).
    ///  5. Recover the correct rigid placement (rotation + uniform scale + translation)
    ///     by a least-squares similarity alignment (Procrustes/Kabsch-type) of the PH
    ///     samples onto the Bézier samples, applied exactly via <see cref="MapUsing"/>.
    ///     This simultaneously fixes the integration constant (translation) and any
    ///     systematic speed/scale mismatch.
    /// The result is exact (a PH curve) whenever the input hodograph admits an exact
    /// polynomial pre-image; otherwise it is the best least-squares PH surrogate.
    /// </remarks>
    public static PhBezierCurve2D FromBezier(BezierCurve2D bezierCurve, int generatorDegree = -1, int sampleCount = 50)
    {
        // Heuristic degree bump: generators get at least twice the Bézier degree,
        // a generous allowance for representing the (square-rooted) hodograph.
        if (generatorDegree < 2 * bezierCurve.Degree)
            generatorDegree = 2 * bezierCurve.Degree;

        // Exact hodograph polynomials of the input Bézier curve.
        var dX = bezierCurve.XDt;
        var dY = bezierCurve.YDt;

        // Sample the "Pre-image" curve (u, v)
        // We need u,v such that: x' = u^2 - v^2, y' = 2uv
        // This is equivalent to finding the complex square root of (x' + iy')
        
        var tValues = GenerateChebyshevNodes(sampleCount);
        var uSamples = new double[sampleCount];
        var vSamples = new double[sampleCount];

        // Track previous (u, v) to enforce sign continuity
        double prevU = 0;
        double prevV = 0;

        for (var i = 0; i < sampleCount; i++)
        {
            var t = tValues[i];
            var xDt = dX.GetValue(t);
            var yDt = dY.GetValue(t);

            // Calculate magnitude of derivative (speed)
            var sigma = Math.Sqrt(xDt * xDt + yDt * yDt);

            // Solve (u + iv)^2 = x' + iy'
            // u = sqrt((sigma + x') / 2)
            // v = sign(y') * sqrt((sigma - x') / 2)
            
            var u = Math.Sqrt((sigma + xDt) / 2.0);
            var v = Math.Sqrt(Math.Max(0, (sigma - xDt) / 2.0)); // Max(0,...) prevents -0.000... noise

            if (yDt < 0) v = -v;

            // Handle Branch Cuts (Sign Continuity)
            // The solution (u,v) is unique up to a sign factor +/- 1.
            // We want the solution "closest" to the previous sample to ensure smoothness.
            if (i > 0)
            {
                // Squared Euclidean distance of (+u,+v) and (-u,-v) to the previous sample
                var distPos = (u - prevU) * (u - prevU) + (v - prevV) * (v - prevV);
                var distNeg = (-u - prevU) * (-u - prevU) + (-v - prevV) * (-v - prevV);

                // Flip the branch when the negated root is closer to the previous sample.
                if (distNeg < distPos)
                {
                    u = -u;
                    v = -v;
                }
            }

            uSamples[i] = u;
            vSamples[i] = v;

            prevU = u;
            prevV = v;
        }

        // Least Squares Fit for U(t) and V(t)
        // W(t) is kept as constant 1 for standard polynomial PH curves
        var polyU = BernsteinPolynomial.FitFromSamples(tValues, uSamples, generatorDegree);
        var polyV = BernsteinPolynomial.FitFromSamples(tValues, vSamples, generatorDegree);
        var polyW = BernsteinPolynomial.Constant(1.0);

        // Create Initial PH Curve
        // Start point P0 is temporarily (0,0); we will fix it in the next step.
        var genData = new GeneratorData
        {
            U = polyU,
            V = polyV,
            W = polyW,
            P0 = LinFloat64Vector2D.Zero,
            S0 = 0
        };
        
        // Use default tolerance or one from Float64Utils
        var phCurve = new PhBezierCurve2D(genData, false);

        // Align curves (Scale/Rotate/Translate)
        // This maps the PH curve in least-squares sense.
        // This implicitly handles the integration constant and scales the 'speed' 
        // to match the physical distance of the input curve.

        // Best-fit similarity (rotation + uniform scale + translation) mapping the
        // PH sample points onto the Bézier sample points; centroids are supplied for
        // the translation term. This is a Procrustes/Kabsch-type closed-form solution.
        var map = Float64SimilarityAffineMap2D.FromLeastSquares(
            tValues.Select(phCurve.GetValue).ToArray(),
            phCurve.GetCentroid(),
            tValues.Select(bezierCurve.GetValue).ToArray(),
            bezierCurve.GetCentroid()
        );

        // This method (from your provided file) calculates the Similarity Affine Map
        // and returns a new transformed curve.
        return phCurve.MapUsing(map);

        // Generates Chebyshev nodes in range [0, 1] for stable polynomial interpolation.
        // Chebyshev–Gauss nodes (roots of the Chebyshev polynomial T_n) mapped from
        // [-1, 1] to [0, 1]; they cluster near the endpoints, which minimizes the
        // Runge phenomenon and conditions the least-squares design matrix well.
        double[] GenerateChebyshevNodes(int count)
        {
            var nodes = new double[count];
            for (var i = 0; i < count; i++)
            {
                // Standard Chebyshev nodes on [-1, 1]: cos((2k-1)/(2n)*PI)
                // Mapped to [0, 1]: 0.5 * (1 + x)
                // Note: We reverse index i to get points ordered 0 -> 1
            
                var term = Math.Cos(Math.PI * (2 * (count - 1 - i) + 1) / (2.0 * count));
                nodes[i] = 0.5 * (1.0 + term);
            }
            return nodes;
        }
    }

    // =========================================================================================
    // §4. STATIC CONSTRUCTION — HERMITE-CONSTRAINED RANDOMIZED SEARCH (C1 / C2)
    //
    //  PH Hermite interpolation is a non-convex, multi-branch problem (classically it has
    //  several discrete solution families). Instead of enumerating branches, these methods
    //  use Monte-Carlo search: draw random generators, project them onto the requested
    //  end constraints (SetEndPoints — defined in the truncated remainder of this file),
    //  and accept only curves that are free of cusps and self-intersections.
    //  Up to 100 trials; on failure the returned curve reference is null.
    // =========================================================================================

    /// <summary>
    /// Attempts to construct a C¹ PH curve connecting point0 to point1 with prescribed
    /// end tangents tangent0, tangent1 (direction AND magnitude matched).
    /// Uses randomized search (up to 100 trials); candidate curves are rejected when the
    /// constraint projection fails or when the curve has cusps or self-intersections.
    /// </summary>
    /// <param name="randGen">Random number generator.</param>
    /// <param name="degree">Common degree used for the u, v, w generators.</param>
    /// <param name="point0">Required start point.</param>
    /// <param name="point1">Required end point.</param>
    /// <param name="tangent0">Required start tangent r'(0).</param>
    /// <param name="tangent1">Required end tangent r'(1).</param>
    /// <returns>(true, curve) on success; (false, null) when all trials fail.</returns>
    public static (bool, PhBezierCurve2D) TryCreateC1(Random randGen, int degree, LinFloat64Vector2D point0, LinFloat64Vector2D point1, LinFloat64Vector2D tangent0, LinFloat64Vector2D tangent1)
    {
        PhBezierCurve2D phCurve = null!;
        var foundCurve = false;
        var trialCount = 100;
        while (!foundCurve && trialCount > 0)
        {
            // Random generators -> project onto (position, tangent) Hermite data.
            // SetEndPoints returns (success, curve, message); the message is discarded.
            (foundCurve, phCurve, _) = 
                CreateRandom(randGen, degree, degree, degree)
                    .SetEndPoints(
                        point0, 
                        point1, 
                        tangent0, 
                        tangent1
                    );

            trialCount--;
            
            // Quality gates: reject cusp-bearing or self-intersecting candidates.
            if (!foundCurve || phCurve.HasCusps() || phCurve.HasLoops())
            {
                foundCurve = false;
                continue;
            }

            return (true, phCurve);
        }

        return (false, phCurve);
    }

    /// <summary>
    /// Attempts to construct a C² PH curve connecting point0 to point1 with prescribed
    /// end tangents AND end accelerations. Same Monte-Carlo strategy as
    /// <see cref="TryCreateC1"/> (up to 100 trials, cusp/loop rejection).
    /// </summary>
    /// <param name="randGen">Random number generator.</param>
    /// <param name="degree">Common degree used for the u, v, w generators (must be ≥ 3).</param>
    /// <param name="point0">Required start point.</param>
    /// <param name="point1">Required end point.</param>
    /// <param name="tangent0">Required start tangent r'(0).</param>
    /// <param name="tangent1">Required end tangent r'(1).</param>
    /// <param name="acceleration0">Required start acceleration r''(0).</param>
    /// <param name="acceleration1">Required end acceleration r''(1).</param>
    /// <returns>(true, curve) on success; (false, null) when all trials fail.</returns>
    public static (bool, PhBezierCurve2D) TryCreateC2(Random randGen, int degree, LinFloat64Vector2D point0, LinFloat64Vector2D point1, LinFloat64Vector2D tangent0, LinFloat64Vector2D tangent1, LinFloat64Vector2D acceleration0, LinFloat64Vector2D acceleration1)
    {
        PhBezierCurve2D phCurve = null!;
        var foundCurve = false;
        var trialCount = 100;
        while (!foundCurve && trialCount > 0)
        {
            // Random generators -> project onto (position, tangent, acceleration) Hermite data.
            (foundCurve, phCurve, _) = 
                CreateRandom(randGen, degree, degree, degree)
                .SetEndPoints(
                    point0, 
                    point1, 
                    tangent0, 
                    tangent1, 
                    acceleration0, 
                    acceleration1
                );

            trialCount--;
            
            if (!foundCurve || phCurve.HasCusps() || phCurve.HasLoops())
            {
                foundCurve = false;
                continue;
            }

            return (true, phCurve);
        }

        return (false, phCurve);
    }

    // =========================================================================================
    // §5. STATIC CONSTRUCTION — C2 CORNER BLENDING (LINE-JOINING TRANSITIONS)
    //
    //  Constructs a C² PH transition curve that "rounds" a corner where two straight
    //  segments meet: the curve leaves the first segment and enters the second segment
    //  with matched tangent AND curvature (the segments being straight, curvature 0 at
    //  both ends of the transition).
    // =========================================================================================

    /// <summary>
    /// Attempts to construct a C² corner-blending PH curve for a canonical corner of the
    /// given interior angle. The canonical corner is built with vertex at the origin:
    ///     p0 = sideLength * (1, 0),   p1 = (0, 0),   p2 = sideLength * (cos a, sin a),
    /// i.e. the transition runs from p0, around the vertex p1, to p2, with unit travel
    /// tangents tangent0 = unit(p1 - p0) and tangent1 = unit(p2 - p1).
    /// An interior guidance point pointMid = p1 + ((p0 - p1) + (p2 - p1)) / 5 (a point
    /// inside the corner wedge at 1/5 of the leg-vector sum) steers the shape.
    /// Reflex angles (greater than 180°) are handled by solving the mirrored non-reflex
    /// corner (360° - angle) and reflecting the resulting curve back across the x-axis
    /// (reflection of a PH curve is exactly a PH curve — see <see cref="ReflectOnX"/>).
    /// </summary>
    /// <param name="randGen">Random number generator.</param>
    /// <param name="degree">Common degree used for the u, v, w generators.</param>
    /// <param name="angle">Interior corner angle (0° to 360°; angles above 180° trigger the reflection trick).</param>
    /// <param name="sideLength">Leg length of the canonical corner (default 1).</param>
    /// <returns>(true, curve) on success; (false, null) when all trials fail.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the corrected angle does not
    /// land in [0°, 180°] after the reflection normalization.</exception>
    public static (bool, PhBezierCurve2D) TryJoinLinesC2(Random randGen, int degree, LinFloat64PolarAngle angle, double sideLength = 1)
    {
        // Reflex corner: solve the mirrored (non-reflex) problem instead, and remember
        // to reflect the final curve back across the x-axis.
        var reflectResult = angle.DegreesValue > 180;

        var correctedAngle = reflectResult ? angle.NegativeAngle() : angle; 

        // The construction below is only valid for non-reflex interior angles.
        if (!(correctedAngle.DegreesValue >= 0 && correctedAngle.DegreesValue <= 180))
            throw new InvalidOperationException();

        // Canonical corner: vertex p1 at the origin, incoming leg from p0, outgoing leg to p2.
        var p0 = sideLength * LinFloat64Vector2D.E1;
        var p1 = LinFloat64Vector2D.Zero;
        var p2 = p1 + sideLength * correctedAngle.ToLinVector2D();

        // Unit travel tangents along the two legs (pointing through the corner).
        var tangent0 =
            (p1 - p0).ToUnitLinVector2D(false);
        
        var tangent1 =
            (p2 - p1).ToUnitLinVector2D(false);

        // Transition endpoints along the legs (currently fixed at the leg extremes;
        // the commented-out random values indicate an alternative random placement).
        var t0 = 0d; //randGen.GetFloat64()
        var t1 = 1d; //randGen.GetFloat64()

        var point0 =
            t0.Lerp(p0, p1);

        var point1 =
            t1.Lerp(p1, p2);

        // Interior guidance point inside the corner wedge:
        // vertex + (leg1 vector + leg2 vector) / 5 — roughly along the angle bisector.
        var pointMid =
            p1 + ((p0 - p1) + (p2 - p1)) / 5;

        PhBezierCurve2D phCurve = null!;
        var foundCurve = false;
        var trialCount = 100;
        while (!foundCurve && trialCount > 0)
        {
            // Random generators -> C² line-joining projection with interior guidance point.
            // JoinLinesC2 returns (success, curve, message).
            (foundCurve, phCurve, var msg) =
                CreateRandom(randGen, degree, degree, degree)
                    .JoinLinesC2(
                        point0,
                        point1,
                        pointMid,
                        tangent0,
                        tangent1
                    );

            //Console.WriteLine(msg);
            
            trialCount--;

            // Quality gates: constraint failure, cusps, or loops all cause rejection.
            if (!foundCurve || phCurve.HasCusps() || phCurve.HasLoops())
            {
                foundCurve = false;
                continue;
            }

            // Mirror the solution back for reflex corners (exact PH operation).
            if (reflectResult) 
                phCurve = phCurve.ReflectOnX();

            return (true, phCurve);
        }

        return (false, phCurve);
    }

    /// <summary>
    /// Attempts to construct a C² corner-blending PH curve for a corner given by three
    /// points: the corner VERTEX is <paramref name="p2"/>, with adjacent points
    /// <paramref name="p1"/> and <paramref name="p3"/> on the two legs. The method builds
    /// the canonical unit corner for the angle between (p1 - p2) and (p3 - p2), then maps
    /// the result back into place with the similarity
    ///     scale      = min(|p1-p2|, |p3-p2|)   (transition spans equal lengths on both legs),
    ///     rotation   = angle from +x axis to (p1 - p2),
    ///     translation = p2,
    /// so the blended transition starts at distance minLength along the first leg and ends
    /// at distance minLength along the second leg.
    /// </summary>
    /// <param name="randGen">Random number generator.</param>
    /// <param name="degree">Common degree used for the u, v, w generators.</param>
    /// <param name="p1">Point on the first (incoming) leg.</param>
    /// <param name="p2">The corner vertex (middle point).</param>
    /// <param name="p3">Point on the second (outgoing) leg.</param>
    /// <returns>(true, curve) on success; (false, null) when all trials fail.</returns>
    public static (bool, PhBezierCurve2D) TryJoinLinesC2(Random randGen, int degree, LinFloat64Vector2D p1, LinFloat64Vector2D p2, LinFloat64Vector2D p3)
    {
        // Leg vectors pointing from the vertex toward the two outer points.
        var u12 = p1 - p2;
        var u32 = p3 - p2;

        // The transition spans the shorter of the two leg lengths.
        var minLength = Math.Min(u12.L2Norm(), u32.L2Norm());
        var sideLength = 1d;

        // Canonical construction for the interior angle between the legs.
        var (found, curve) = 
            TryJoinLinesC2(randGen, degree, u12.GetAngleCCw(u32), sideLength);

        if (found)
        {
            // Map the canonical (unit, origin-vertex) corner back to the user's corner:
            // uniform scale by minLength, rotation aligning +x with the first leg,
            // translation moving the vertex onto p2. Exact similarity on PH generators.
            curve = curve.MapUsing(
                Float64SimilarityAffineMap2D.Create(
                    minLength / sideLength,
                    LinFloat64Vector2D.E1.GetAngleCCw(u12),
                    p2
                )
            );

            return (true, curve);
        }

        return (false, curve);
    }

    // =========================================================================================
    // §6. INSTANCE STATE AND PRECOMPUTED DERIVED POLYNOMIALS (PROPERTIES)
    //
    //  All derived quantities below are computed EXACTLY, once, in the constructor.
    //  Notation: rho = u^2 + v^2, Delta = u v' - v u'.
    // =========================================================================================

    /// <summary>Coefficient-magnitude tolerance used by all simplification operations
    /// of this instance (also used as the root-finding / inversion tolerance).</summary>
    public double Tolerance { get; }

    /// <summary>The generator (pre-image) data defining this curve — see
    /// <see cref="GeneratorData"/>.</summary>
    public GeneratorData Generators { get; }
    
    /// <summary>The Bézier degree of the curve, i.e. deg(X) (= deg(Y), enforced by
    /// equal-degree simplification). With deg(u)=deg(v)=m and deg(w)=k this is 2m+k+1.</summary>
    public int Degree 
        => X.Degree;


    /// <summary>Coordinate polynomial x(t) in Bernstein form (degree = <see cref="Degree"/>).</summary>
    public BernsteinPolynomial X { get; }

    /// <summary>Coordinate polynomial y(t) in Bernstein form (degree = <see cref="Degree"/>).</summary>
    public BernsteinPolynomial Y { get; }


    /// <summary>Hodograph component x'(t) = w (u^2 - v^2).</summary>
    public BernsteinPolynomial XDt { get; }

    /// <summary>Hodograph component y'(t) = 2 w u v.</summary>
    public BernsteinPolynomial YDt { get; }


    /// <summary>Second-derivative component x''(t).</summary>
    public BernsteinPolynomial XDt2 { get; }

    /// <summary>Second-derivative component y''(t).</summary>
    public BernsteinPolynomial YDt2 { get; }


    /// <summary>Arc-length polynomial s(t) = S0 + Integral_0^t sigma, exact.</summary>
    public BernsteinPolynomial S { get; }

    /// <summary>Speed polynomial sigma(t) = w (u^2 + v^2), exact (non-negative for w >= 0).</summary>
    public BernsteinPolynomial SDt { get; }


    /// <summary>Signed curvature as a rational Bernstein function:
    /// kappa(t) = 2 (u v' - v u') / [ w (u^2 + v^2)^2 ].</summary>
    public RationalBernsteinPolynomial Kappa1 { get; }

    /// <summary>Bending-energy density (with respect to the parameter t) as a rational
    /// Bernstein function: dE/dt = kappa^2 * sigma = 4 (u v' - v u')^2 / [ w (u^2+v^2)^3 ].</summary>
    public RationalBernsteinPolynomial EnergyDensity { get; }


    /// <summary>x(MinTime) — x-coordinate of the start point.</summary>
    public double X0
        => X.GetValue(MinTime);

    /// <summary>x(MaxTime) — x-coordinate of the end point.</summary>
    public double X1
        => X.GetValue(MaxTime);

    /// <summary>y(MinTime) — y-coordinate of the start point.</summary>
    public double Y0
        => Y.GetValue(MinTime);

    /// <summary>y(MaxTime) — y-coordinate of the end point.</summary>
    public double Y1
        => Y.GetValue(MaxTime);

    /// <summary>s(MinTime) — accumulated arc length at the start (equals Generators.S0).</summary>
    public double S0
        => S.GetValue(MinTime);

    /// <summary>s(MaxTime) — accumulated arc length at the end.</summary>
    public double S1
        => S.GetValue(MaxTime);


    /// <summary>Enables bounding-box based culling in shape-intersection tests
    /// (member of <see cref="IFloat64BoundedShape2D"/>).</summary>
    public bool IntersectionTestsEnabled
        => true;


    // =========================================================================================
    // §7. CONSTRUCTOR, VALIDATION, AND PATH-MODE CONVERSION
    // =========================================================================================

    /// <summary>
    /// Constructs a PH curve from generator data, precomputing ALL derived quantities
    /// exactly (hodograph, second derivative, coordinates, speed, arc length, curvature,
    /// bending-energy density) in Bernstein form.
    /// </summary>
    /// <param name="generators">Generator (pre-image) polynomials and integration constants.</param>
    /// <param name="isPeriodic">Periodicity flag forwarded to the base path class.
    /// (A polynomial curve cannot be genuinely closed-smooth; the flag only affects
    /// range/semantics bookkeeping of the base class.)</param>
    /// <param name="tolerance">Non-negative, finite tolerance for coefficient simplification.</param>
    /// <exception cref="ArgumentException">Thrown when the tolerance is NaN/infinite/negative.</exception>
    /// <remarks>
    /// The exact identities realized here (rho = u^2 + v^2):
    ///     X'  = XDt = w (u^2 - v^2),        Y'  = YDt = 2 w u v,
    ///     X'' = XDt2 = (XDt)',              Y'' = YDt2 = (YDt)',
    ///     X   = Integral(XDt) + x0,         Y   = Integral(YDt) + y0,
    ///     SDt = w rho,                      S   = Integral(SDt) + s0,
    ///     Kappa1        = 2 (u v' - v u') / (w rho^2),
    ///     EnergyDensity = 4 (u v' - v u')^2 / (w rho^3).
    /// Adding a constant c to a Bernstein polynomial is realized by adding c to every
    /// coefficient (valid because the Bernstein basis sums to 1 on [0,1]).
    /// </remarks>
    public PhBezierCurve2D(GeneratorData generators, bool isPeriodic, double tolerance = Float64Utils.DefaultTolerance)
        : base(Float64ScalarRange.ZeroToOne, isPeriodic)
    {
        if (!double.IsFinite(tolerance) || tolerance < 0)
            throw new ArgumentException("Tolerance must be finite and non-negative", nameof(tolerance));

        Tolerance = tolerance;
        Generators = generators;

        // Deconstruct: generators, integration constants for position and arc length.
        var (uGen, vGen, wGen, (x0, y0), s0) =
            generators;

        // Precompute squares and sums
        // rho = u^2 + v^2 and its powers rho^2, rho^3 (needed by curvature / energy).
        var u2 = uGen.Square();
        var v2 = vGen.Square();
        var u2v2Sum = (u2 + v2).Simplify(tolerance);
        var u2v2SumSquared = u2v2Sum.Square();
        var u2v2SumCubed = u2v2Sum * u2v2SumSquared;

        // Derivatives
        // Hodograph: (x', y') = (w (u^2 - v^2), 2 w u v), simplified to a common degree
        // so the pair can be treated as a single Bézier curve later on.
        (XDt, YDt) = BernsteinPolynomial.SimplifyToEqualDegree(
            wGen * (u2 - v2),
            2 * wGen * uGen * vGen,
            tolerance
        );

        // Second derivatives: exact symbolic differentiation of the hodograph.
        (XDt2, YDt2) = BernsteinPolynomial.SimplifyToEqualDegree(
            XDt.Derivative(),
            YDt.Derivative(),
            tolerance
        );

        // Integrals with initial conditions
        // Coordinates: antiderivative of the hodograph plus the initial point (x0, y0).
        (X, Y) = BernsteinPolynomial.SimplifyToEqualDegree(
            XDt.Integral().Add(x0),
            YDt.Integral().Add(y0),
            tolerance
        );

        // Speed sigma = w rho, and arc length s(t) = s0 + Integral(sigma) — both exact.
        SDt = (wGen * u2v2Sum).Simplify(tolerance);
        S = SDt.Integral().Add(s0).Simplify(tolerance);

        // Curvature
        // Delta = u v' - v u' (numerator building block):
        var uDt = uGen.Derivative();
        var vDt = vGen.Derivative();
        var uvDt = uGen * vDt - vGen * uDt;

        // kappa = 2 Delta / (w rho^2) as a rational Bernstein function.
        Kappa1 = new RationalBernsteinPolynomial(
            2 * uvDt,
            wGen * u2v2SumSquared,
            tolerance
        );

        // dE/dt = kappa^2 sigma = 4 Delta^2 / (w rho^3) as a rational Bernstein function.
        EnergyDensity = new RationalBernsteinPolynomial(
            uvDt.Square().Times(4),
            wGen * u2v2SumCubed,
            tolerance
        );
    }


    /// <summary>
    /// Comprehensive validity check:
    ///  1. X and Y must share the same degree (guaranteed by construction, verified here);
    ///  2. all Bernstein coefficients of X and Y must be finite (no NaN/Infinity);
    ///  3. the arc length must be non-decreasing along the curve (sampled at up to 10
    ///     uniform parameters, tolerance-bounded), i.e. the speed never becomes negative.
    /// The whole check is exception-safe: any thrown exception yields false.
    /// </summary>
    /// <returns>True when the curve passes all checks.</returns>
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

    /// <summary>
    /// Returns this curve if it is already finite (non-periodic); otherwise returns a new
    /// PhBezierCurve2D wrapping the same generators with periodicity disabled.
    /// </summary>
    public override Float64Path2D ToFinitePath()
    {
        return IsFinite
            ? this
            : new PhBezierCurve2D(Generators, false, Tolerance);
    }

    /// <summary>
    /// Returns this curve if it is already periodic; otherwise returns a new
    /// PhBezierCurve2D wrapping the same generators with periodicity enabled.
    /// </summary>
    public override Float64Path2D ToPeriodicPath()
    {
        return IsPeriodic
            ? this
            : new PhBezierCurve2D(Generators, true, Tolerance);
    }


    // =========================================================================================
    // §8. POINT / DERIVATIVE EVALUATION
    //
    //  All evaluations use the PRECOMPUTED exact polynomial forms — no numerical
    //  differentiation and no quadrature anywhere. Out-of-range parameters are clamped
    //  to [MinTime, MaxTime] = [0, 1].
    // =========================================================================================

    /// <summary>Evaluates the curve point r(t) = (X(t), Y(t)).</summary>
    /// <param name="t">Parameter, clamped to [0, 1].</param>
    public override LinFloat64Vector2D GetValue(double t)
    {
        t = TimeRange.Clamp(t);
        return LinFloat64Vector2D.Create(
            X.GetValue(t),
            Y.GetValue(t)
        );
    }

    /// <summary>Evaluates the hodograph r'(t) = (X'(t), Y'(t)) — exact.</summary>
    /// <param name="t">Parameter, clamped to [0, 1].</param>
    public override LinFloat64Vector2D GetDerivative1Value(double t)
    {
        t = TimeRange.Clamp(t);
        return LinFloat64Vector2D.Create(
            XDt.GetValue(t),
            YDt.GetValue(t)
        );
    }

    /// <summary>Evaluates the acceleration r''(t) = (X''(t), Y''(t)) — exact.</summary>
    /// <param name="t">Parameter, clamped to [0, 1].</param>
    public override LinFloat64Vector2D GetDerivative2Value(double t)
    {
        t = TimeRange.Clamp(t);
        return LinFloat64Vector2D.Create(
            XDt2.GetValue(t),
            YDt2.GetValue(t)
        );
    }
    
    // =========================================================================================
    // §9. ARC-LENGTH QUERIES AND ARC-LENGTH PARAMETERIZATION
    // =========================================================================================

    /// <summary>
    /// Total arc length over the whole parameter range:
    /// L = s(MaxTime) - s(MinTime) = Integral_0^1 sigma(t) dt — exact (polynomial).
    /// </summary>
    public override double GetArcLength()
    {
        return S.GetValue(MaxTime) - S.GetValue(MinTime);
    }

    /// <summary>
    /// Accumulated arc length s(t) = S(t) INCLUDING the S0 constant
    /// (equals the length measured from the curve start when S0 = 0).
    /// Exact polynomial evaluation.
    /// </summary>
    /// <param name="t">Parameter, clamped to [0, 1].</param>
    public override double GetArcLength(double t)
    {
        t = TimeRange.Clamp(t);
        return S.GetValue(t);
    }
    
    /// <summary>
    /// Arc length of the sub-arc [tMin, tMax]:
    /// |s(tMax) - s(tMin)| — the S0 constant cancels. Exact.
    /// </summary>
    /// <param name="tMin">Lower parameter, clamped to [0, 1].</param>
    /// <param name="tMax">Upper parameter, clamped to [0, 1].</param>
    public override double GetArcLength(double tMin, double tMax)
    {
        tMin = TimeRange.Clamp(tMin);
        tMax = TimeRange.Clamp(tMax);

        return Math.Abs(S.GetValue(tMax) - S.GetValue(tMin));
    }

    /// <summary>
    /// Parametric speed sigma(t) = w (u^2 + v^2)(t) — exact polynomial evaluation
    /// (non-negative everywhere provided w >= 0 on [0,1]).
    /// </summary>
    /// <param name="t">Parameter, clamped to [0, 1].</param>
    public override double GetArcSpeed(double t)
    {
        t = TimeRange.Clamp(t);
        return SDt.GetValue(t);
    }

    // =========================================================================================
    // §10. DIFFERENTIAL GEOMETRY (CURVATURE, BENDING ENERGY)
    // =========================================================================================

    /// <summary>
    /// Signed curvature at parameter t:
    ///     kappa(t) = 2 (u v' - v u') / [ w (u^2 + v^2)^2 ] = (x'y'' - y'x'') / sigma^3 ,
    /// evaluated exactly from the precomputed rational Bernstein form. The formula assumes
    /// w(t) >= 0 (guaranteed by the standard constructors of this class).
    /// </summary>
    /// <param name="t">Parameter, clamped to [0, 1].</param>
    public double GetCurvature(double t)
    {
        t = TimeRange.Clamp(t);
        return Kappa1.EvaluateAt(t);
    }

    /// <summary>
    /// Bending-energy density with respect to the PARAMETER t:
    ///     dE/dt = kappa(t)^2 * sigma(t) = 4 (u v' - v u')^2 / [ w (u^2 + v^2)^3 ] ,
    /// evaluated exactly from the precomputed rational Bernstein form.
    /// (With respect to arc length the density is kappa^2; ds = sigma dt supplies the
    /// speed factor.)
    /// </summary>
    /// <param name="t">Parameter, clamped to [0, 1].</param>
    public double GetEnergyDensity(double t)
    {
        t = TimeRange.Clamp(t);
        return EnergyDensity.EvaluateAt(t);
    }

    /// <summary>
    /// Bending energy accumulated from the start of the curve up to parameter t:
    ///     E(t) = Integral_0^t kappa^2 ds = Integral_0^t (dE/dtau) dtau ,
    /// computed by the rational-Bernstein integration routine.
    /// </summary>
    /// <param name="t">Parameter, clamped to [0, 1].</param>
    public double GetEnergy(double t)
    {
        t = TimeRange.Clamp(t);
        return EnergyDensity.Integrate(MinTime, t);
    }

    /// <summary>
    /// Maximum absolute curvature over [0, 1].
    ///
    /// Algorithm: the extrema of the rational function kappa(t) can only occur at the
    /// interval endpoints or at roots of kappa'(t). DerivativeNumerator() yields the
    /// polynomial numerator N'D - N D' of the derivative of the rational function;
    /// its real roots (found with the Bernstein root isolator at the instance tolerance)
    /// are collected together with the endpoints, |kappa| is evaluated at each finite
    /// candidate, and the maximum is returned. Any failure yields double.NaN (with a
    /// diagnostic Debug message on exception).
    /// </summary>
    /// <returns>max |kappa(t)| over [0,1], or NaN when it cannot be determined.</returns>
    public double GetMaxCurvature()
    {
        try
        {
            // Stationary points of kappa: roots of the derivative's numerator polynomial.
            var kappa1DtRoots = Kappa1.DerivativeNumerator().FindRoots(Tolerance);

            // Include endpoints
            var candidateTimes = new List<double> { MinTime, MaxTime };
            candidateTimes.AddRange(kappa1DtRoots.Where(t => t > MinTime + Tolerance && t < MaxTime - Tolerance));

            // Evaluate |kappa| at all candidates; skip non-finite values.
            var kValues = candidateTimes
                .Select(t =>
                {
                    try { return Math.Abs(GetCurvature(t)); }
                    catch { return double.NaN; }
                })
                .Where(k => double.IsFinite(k))
                .ToArray();

            if (kValues.Length == 0)
                return double.NaN;

            return kValues.Max();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error computing max curvature: {ex.Message}");
            return double.NaN;
        }
    }

    /// <summary>
    /// Total bending energy over the whole curve: E(MaxTime) = Integral_0^1 kappa^2 ds.
    /// This is the classical Euler-Bernoulli elastic energy functional minimized by
    /// "minimum-energy" curve design.
    /// </summary>
    public double GetMaxEnergy()
    {
        return GetEnergy(MaxTime);
    }


    // =========================================================================================
    // §9 (continued). ARC-LENGTH PARAMETERIZATION — TIME <-> LENGTH CONVERSION
    // =========================================================================================

    /// <summary>
    /// Expose convenience conversion using exact S(t)
    /// </summary>
    /// <param name="t"></param>
    /// <returns></returns>
    public double TimeToLength(double t)
    {
        return GetArcLength(t);
    }

    /// <summary>
    /// Map length (distance from time 0) to time t.
    /// Performs Newton iterations to refine inside leaf.
    /// length input is clamped to [0, TotalLength].
    /// </summary>
    public double LengthToTime(double length)
    {
        return ArcLengthToParameterRobust(length, maxIterations: 50, tolerance: Tolerance);
    }

    /// <summary>
    /// Enhanced arc length to parameter conversion with fallback to bisection.
    ///
    /// Inverts the MONOTONE map s(t) = S(t) - S0 (non-decreasing because sigma >= 0)
    /// with a safeguarded Newton-Raphson iteration:
    ///     Newton step:   t &lt;- t - (s(t) - L) / sigma(t)
    /// The step is accepted only when it stays inside the current bracket [t0, t1] AND
    /// strictly reduces the residual error; otherwise the bracket is bisected. Because
    /// e(t) = s(t) - L is monotone, bisection alone converges (linearly); Newton provides
    /// quadratic convergence near the root whenever sigma(t) is safely away from zero
    /// (near cusps sigma -> 0 and the Newton step degenerates, hence the safeguard).
    /// </summary>
    /// <param name="targetLength">Target arc length measured from the start; clamped to [0, L].</param>
    /// <param name="maxIterations">Iteration budget (default 50 in <see cref="LengthToTime"/>).</param>
    /// <param name="tolerance">Absolute residual tolerance on the arc length.</param>
    /// <returns>Parameter t with s(t) ≈ targetLength.</returns>
    private double ArcLengthToParameterRobust(double targetLength, int maxIterations, double tolerance)
    {
        var totalLength = S1 - S0;
        targetLength = Math.Clamp(targetLength, 0, totalLength);

        // Trivial endpoints.
        if (Math.Abs(targetLength) < tolerance) return MinTime;
        if (Math.Abs(targetLength - totalLength) < tolerance) return MaxTime;

        // Initial guess using linear interpolation in arc length
        // (arc-length-proportional parameter guess), and the initial bisection bracket
        // covering the whole domain.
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

            // Fall back to bisection: shrink the bracket around the sign of the error.
            if (error > 0)
                t1 = t;
            else
                t0 = t;

            t = 0.5 * (t0 + t1);
        }

        return t;
    }


    // =========================================================================================
    // §11. BEZIER REPRESENTATION AND MASS PROPERTIES
    // =========================================================================================

    /// <summary>
    /// Returns the Bézier control points of this curve. Since X and Y are equal-degree
    /// Bernstein polynomials, r(t) = (X(t), Y(t)) is EXACTLY the Bézier curve whose
    /// i-th control point is (X.Coeffs[i], Y.Coeffs[i]).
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
    /// Computes the arc-length–weighted centroid (center of mass)
    /// of this 2D Pythagorean Hodograph curve.
    /// 
    /// The centroid is defined as:
    /// C = (1 / L) ∫ r(t) |r'(t)| dt
    /// 
    /// For PH curves, |r'(t)| is an exact polynomial, so the result
    /// is computed exactly using Bernstein arithmetic.
    /// </summary>
    /// <remarks>
    /// NOTE ON THE ACTIVE IMPLEMENTATION: the code below averages `sampleCount` positions
    /// sampled UNIFORMLY IN THE PARAMETER t (a parameter-uniform mean, not the
    /// arc-length-weighted mean of the summary above). The exact arc-length-weighted
    /// centroid — computable in closed form for PH curves because r(t)*sigma(t) is a
    /// polynomial — is retained in the commented block below for reference.
    /// </remarks>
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

        //// Speed polynomial: s'(t) = |r'(t)|
        //// For PH curves this is exact and already available

        //// Total arc length
        //var length = S1 - S0;

        //if (Math.Abs(length) < Float64Utils.DefaultTolerance)
        //    return (GetValue(0) + GetValue(1)) / 2;

        //// Compute moments x(t) * s'(t) and y(t) * s'(t)
        //var xs = X * SDt;
        //var ys = Y * SDt;
        
        //var xsInt = xs.Integral();
        //var ysInt = ys.Integral();

        //var cx = (xsInt.GetValue(1.0) - xsInt.GetValue(0.0)) / length;
        //var cy = (ysInt.GetValue(1.0) - ysInt.GetValue(0.0)) / length;

        //return LinFloat64Vector2D.Create(cx, cy);
    }


    // =========================================================================================
    // §12. SIMILARITY TRANSFORMATIONS
    //
    //  PH curves are CLOSED under similarities: the transformed curve is again an exact
    //  PH curve of the same degree, obtained by transforming the GENERATORS. The key fact
    //  (complex square-root trick): if  x' + i y' = w (u + i v)^2  and the map rotates the
    //  plane by theta and scales it by lambda, then
    //      lambda e^{i theta} (x' + i y') = (lambda w) * ( e^{i theta/2} (u + i v) )^2 ,
    //  so the new generators are (u, v) rotated by theta/2 and w scaled by lambda.
    //  Translation affects only P0; arc lengths scale by lambda.
    // =========================================================================================

    /// <summary>
    /// Reflects the curve across the x-axis: (x, y) -> (x, -y).
    /// Since conj(u + i v)^2 = conj((u + i v)^2), the exact generator transform is
    /// (u, v, w) -> (u, -v, w) with P0 reflected as well; S0 is unchanged (reflections
    /// preserve arc length).
    /// </summary>
    public PhBezierCurve2D ReflectOnX()
    {
        var generators = new GeneratorData
        {
            U = Generators.U,
            V = -Generators.V,           // negate v: y' = 2 w u v flips sign, x' unchanged
            W = Generators.W,
            P0 = Generators.P0.ReflectOnX(),
            S0 = S0
        };

        return new PhBezierCurve2D(generators, IsPeriodic, Tolerance);
    }
    
    /// <summary>
    /// Uniformly scales the curve about the origin by the given factor.
    /// The exact generator transform is w -> scalingFactor * w (the whole scale is
    /// absorbed into w); P0 and S0 scale linearly.
    /// </summary>
    /// <param name="scalingFactor">Scale factor (must be a valid finite number).</param>
    /// <exception cref="InvalidOperationException">Thrown for non-finite scale factors.</exception>
    public PhBezierCurve2D ScaleBy(double scalingFactor)
    {
        if (!scalingFactor.IsValid())
            throw new InvalidOperationException("Invalid similarity map");

        var generators = new GeneratorData
        {
            U = Generators.U,
            V = Generators.V,
            W = scalingFactor * Generators.W,   // scale absorbed entirely into w
            P0 = scalingFactor * Generators.P0,
            S0 = scalingFactor * S0
        };

        return new PhBezierCurve2D(generators, IsPeriodic, Tolerance);
    }

    /// <summary>
    /// Applies an arbitrary similarity map (rotation + uniform scale + translation,
    /// possibly composed with a reflection) EXACTLY: the result is a new PH curve of the
    /// same degree whose generators are the transformed generators.
    ///
    /// Generator action (theta = map rotation angle, lambda = map scale factor):
    ///  - orientation-preserving:  (u', v') = R(theta/2) (u, v),  w' = lambda w
    ///      (because lambda e^{i theta} (u+iv)^2 = lambda w (e^{i theta/2}(u+iv))^2)
    ///  - orientation-reversing:   (u', v') = R(theta/2) (u, -v), w' = lambda w
    ///      (because e^{i theta} conj((u+iv)^2) = (e^{i theta/2} conj(u+iv))^2)
    /// P0 is mapped by the affine map; S0 scales by lambda. Note that the full scale
    /// factor is absorbed into w — the commented-out sqrtScale split (sqrt(lambda) on
    /// (u,v) and sqrt(lambda) on w) is an equivalent alternative.
    /// </summary>
    /// <param name="map">The similarity map to apply.</param>
    /// <exception cref="InvalidOperationException">Thrown for degenerate maps (scale ≈ 0).</exception>
    public PhBezierCurve2D MapUsing(Float64SimilarityAffineMap2D map)
    {
        if (map.IsDegenerate)
            throw new InvalidOperationException("Degenerate similarity map (scale ≈ 0)");

        //var scale = map.ScalingFactor;
        //var sqrtScale = Math.Sqrt(scale);
        // Half-angle rotation: rotations of the plane act on the pre-image by HALF the angle.
        var halfAngle = map.RotationAngle.HalfDirectedAngle();
        var halfAngleCos = halfAngle.CosValue;
        var halfAngleSin = halfAngle.SinValue;

        // Apply scaled rotation (and reflection if needed) to (U, V)
        BernsteinPolynomial newU, newV;

        if (!map.HasReflection)
        {
            // Orientation-preserving: (u',v') = sqrt(scale) * (c*u - s*v, s*u + c*v)
            newU = halfAngleCos * Generators.U - halfAngleSin * Generators.V;
            newV = halfAngleSin * Generators.U + halfAngleCos * Generators.V;
        }
        else
        {
            // Orientation-reversing: (u',v') = sqrt(scale) * (c*u + s*v, s*u - c*v)
            newU = halfAngleCos * Generators.U + halfAngleSin * Generators.V;
            newV = halfAngleSin * Generators.U - halfAngleCos * Generators.V;
        }

        // The entire uniform scale is absorbed into w.
        var newW = map.ScalingFactor * Generators.W;

        // Apply affine map to P0
        var newP0 = map.MapPoint(Generators.P0);

        // S0 scales linearly
        var newS0 = map.ScalingFactor * S0;

        var generators = new GeneratorData
        {
            U = newU,
            V = newV,
            W = newW,
            P0 = newP0,
            S0 = newS0
        };

        return new PhBezierCurve2D(generators, IsPeriodic, Tolerance);
    }

    // =========================================================================================
    // §13. SHAPE ANALYSIS (CUSPS, LOOPS)
    // =========================================================================================

    /// <summary>
    /// Finds all cusp parameters of the curve.
    ///
    /// A cusp is a parameter where the speed vanishes: sigma(t) = 0. Since
    /// x'^2 + y'^2 = sigma^2, this is equivalent to x'(t) = 0 AND y'(t) = 0 simultaneously.
    /// The implementation isolates the real roots of XDt and of YDt separately (Bernstein
    /// root isolation) and matches root pairs that coincide within 2 * tolerance
    /// (the doubled tolerance accounts for the root finder's own uncertainty); each
    /// matched pair is averaged into one cusp parameter.
    /// </summary>
    /// <param name="tolerance">Root-matching tolerance.</param>
    /// <returns>List of approximate cusp parameters in [0, 1].</returns>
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

    /// <summary>
    /// Returns true when the curve has at least one cusp (a parameter where both hodograph
    /// components vanish simultaneously — see <see cref="FindCuspTimeValues"/>).
    /// This is an early-exit variant of the same common-root matching.
    /// </summary>
    /// <param name="tolerance">Root-matching tolerance.</param>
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

    /// <summary>
    /// Returns true when the curve self-intersects (has a loop).
    /// The test tessellates the curve into an adaptive polyline (chord-error and angle
    /// bounded — see <see cref="SamplingOptions"/>) and runs a segment self-intersection
    /// test on the polyline. This is an approximation-based test; tangential
    /// self-touchings below the sampling accuracy may be missed.
    /// </summary>
    /// <param name="samplingOptions">Optional adaptive sampling options (defaults when null).</param>
    public bool HasLoops(SamplingOptions? samplingOptions = null)
    {
        return ToAdaptivePolyline(samplingOptions).HasSelfIntersection();
    }
    
    /// <summary>
    /// Returns a new PH curve whose END POINTS are exactly point0 and point1.
    ///
    /// The unique similarity that maps the current start/end chord (r(0) -> r(1)) onto the
    /// target chord (point0 -> point1) is constructed (scale = |target chord| / |current
    /// chord|, rotation = angle between the chords, translation aligning the starts) and
    /// applied EXACTLY via <see cref="MapUsing"/>. Since a similarity maps the chord ends
    /// onto the chord ends, the position constraints hold to machine precision.
    /// NOTE: the tangents of the result are the current tangents scaled/rotated by the
    /// map — this overload does NOT preserve or prescribe tangent data.
    /// </summary>
    /// <param name="point0">Required start point.</param>
    /// <param name="point1">Required end point.</param>
    /// <returns>A new curve with r(0) = point0 and r(1) = point1 (exactly).</returns>
    /// <exception cref="ArgumentException">Thrown when the two points coincide within
    /// <see cref="Tolerance"/> (the chord-to-chord similarity would be degenerate).</exception>
    public PhBezierCurve2D SetEndPoints(LinFloat64Vector2D point0, LinFloat64Vector2D point1)
    {
        // Enhanced validation
        if (point0.IsNearEqual(point1, Tolerance))
            throw new ArgumentException("Start and end points are too close");

        // Map the new curve to satisfy position constraints at end points:
        // similarity carrying the current chord onto the target chord.
        var lineSegment1 = Float64LineSegment2D.Create(GetPoint(0), GetPoint(1));
        var lineSegment2 = Float64LineSegment2D.Create(point0, point1);

        var affineMap = Float64SimilarityAffineMap2D.FromLineSegments(
            lineSegment1,
            lineSegment2
        );

        // Exact generator-level similarity transform (see §12).
        var curve = MapUsing(affineMap);

#if DEBUG
        // Verification: the mapped curve must reproduce the requested end points.
        {
            var p0 = curve.GetPoint(0);
            var p1 = curve.GetPoint(1);

            var positionTolerance = 1e-8;
            Debug.Assert(p0.IsNearEqual(point0, positionTolerance),
                $"Position0 constraint violated: expected {point0}, got {p0}");
            Debug.Assert(p1.IsNearEqual(point1, positionTolerance),
                $"Position1 constraint violated: expected {point1}, got {p1}");
        }
#endif

        return curve;
    }

    /// <summary>
    /// Returns a new curve (approximately) satisfying the full C¹ Hermite data
    ///     r(0) = point0,  r(1) = point1,  r'(0) = tangent0,  r'(1) = tangent1
    /// using the three-step pattern of §14: exact tangent projection on the generators,
    /// exact chord similarity for the positions, numerical refit restoring the tangents.
    /// </summary>
    /// <param name="point0">Required start point.</param>
    /// <param name="point1">Required end point.</param>
    /// <param name="tangent0">Required start tangent (magnitude included).</param>
    /// <param name="tangent1">Required end tangent (magnitude included).</param>
    /// <returns>(Success, Curve, Message): on success the new curve; on failure the
    /// ORIGINAL unmodified curve, with a diagnostic message. Success requires
    /// position error &lt; 1e-6 and tangent error &lt; 1e-4.</returns>
    public (bool Success, PhBezierCurve2D Curve, string Message) SetEndPoints(
        LinFloat64Vector2D point0,
        LinFloat64Vector2D point1,
        LinFloat64Vector2D tangent0,
        LinFloat64Vector2D tangent1)
    {
        // Enhanced input validation (soft failures — no exceptions on bad data)
        if (point0.IsNearEqual(point1, Tolerance))
            return (false, this, "Start and end points are too close");

        if (tangent0.L2Norm() < Tolerance)
            return (false, this, "Tangent0 vector is too small");

        if (tangent1.L2Norm() < Tolerance)
            return (false, this, "Tangent1 vector is too small");

        try
        {
            // Step 1: Manipulate generator polynomial coefficients to satisfy
            // tangent constraints at end points (exact half-angle square roots, §1.4)
            var genData = Generators.SetEndDerivatives(tangent0, tangent1);

            var curve = new PhBezierCurve2D(
                genData,
                IsPeriodic,
                Tolerance
            );

            // Step 2: Map the new curve to satisfy position constraints at end points.
            // The chord similarity fixes the positions exactly, but multiplies the
            // hodograph by (scalingFactor, rotationAngle) — the tangents set in step 1
            // are now off by exactly that factor.
            var lineSegment1 = Float64LineSegment2D.Create(curve.GetPoint(0), curve.GetPoint(1));
            var lineSegment2 = Float64LineSegment2D.Create(point0, point1);

            var affineMap = Float64SimilarityAffineMap2D.FromLineSegments(
                lineSegment1,
                lineSegment2
            );

            curve = curve.MapUsing(affineMap);

            // Step 3: Iteratively adjust free parameters of the new curve to re-align
            // tangents with required constraints while keeping position constraints
            // nearly satisfied. The INVERSE similarity (1/scale, -rotation) is supplied
            // so the refit re-imposes the ORIGINAL tangent values on the mapped curve.
            var res = RefitEndpointTangentTransformGeneralNumerical(
                curve.Generators,
                curve.GetPoint(0),
                curve.GetPoint(1),
                1 / affineMap.ScalingFactor,
                affineMap.RotationAngle.NegativeAngle().RadiansValue
            );

            curve = new PhBezierCurve2D(
                res.Generators,
                IsPeriodic,
                Tolerance
            );

            // Enhanced validation of results: measure the residual errors of the final
            // curve against the RAW requested data (positions and tangent vectors).
            var finalP0 = curve.GetPoint(0);
            var finalP1 = curve.GetPoint(1);
            var finalT0 = curve.GetTangentVector(0);
            var finalT1 = curve.GetTangentVector(1);

            var positionError = Math.Max(
                (finalP0 - point0).L2Norm(),
                (finalP1 - point1).L2Norm()
            );

            var tangentError = Math.Max(
                (finalT0 - tangent0).L2Norm(),
                (finalT1 - tangent1).L2Norm()
            );

            var success = positionError < 1e-6 && tangentError < 1e-4;
            var message = success
                ? "Success"
                : $"Position error: {positionError:E3}, Tangent error: {tangentError:E3}";

            return (success, curve, message);
        }
        catch (Exception ex)
        {
            return (false, this, $"Failed to set endpoints: {ex.Message}");
        }
    }

    /// <summary>
    /// Returns a new curve (approximately) satisfying the full C² Hermite data
    ///     r(0) = point0,  r(1) = point1,
    ///     r'(0) = tangent0,  r'(1) = tangent1,
    ///     r''(0) = acceleration0,  r''(1) = acceleration1.
    /// Pipeline: first the C¹ overload of <see cref="SetEndPoints"/> (positions +
    /// tangents), then a refit (<c>RefitEndpointTangentAccelerationTransformGeneralNumerical</c>)
    /// that enforces the complete C² end data. The transform parameters are the identity
    /// (1, 0) because the incoming curve is already placed in the target frame and the
    /// full derivative data is passed explicitly.
    /// </summary>
    /// <returns>(Success, Curve, Message) with acceptance thresholds 1e-6 (position),
    /// 1e-4 (tangent), 1e-2 (acceleration). On failure the ORIGINAL curve is returned.</returns>
    public (bool Success, PhBezierCurve2D Curve, string Message) SetEndPoints(
        LinFloat64Vector2D point0,
        LinFloat64Vector2D point1,
        LinFloat64Vector2D tangent0,
        LinFloat64Vector2D tangent1,
        LinFloat64Vector2D acceleration0,
        LinFloat64Vector2D acceleration1)
    {
        // Step 1: C¹ data first (positions + tangents); its outcome flag is deliberately
        // ignored — the resulting curve is merely the initial iterate for the C² refit.
        var (_, curve, _) = SetEndPoints(point0, point1, tangent0, tangent1);

        try
        {
            // Step 2: refit the full C² end data (identity transform parameters).
            var res = RefitEndpointTangentAccelerationTransformGeneralNumerical(
                curve.Generators,
                curve.GetPoint(0),
                curve.GetPoint(1),
                1,
                0,
                tangent0,
                tangent1,
                acceleration0,
                acceleration1
            );

            curve = new PhBezierCurve2D(
                res.Generators,
                IsPeriodic,
                Tolerance
            );

            // Enhanced validation of results: residuals against the raw C² data.
            var finalP0 = curve.GetPoint(0);
            var finalP1 = curve.GetPoint(1);
            var finalT0 = curve.GetTangentVector(0);
            var finalT1 = curve.GetTangentVector(1);
            var finalA0 = curve.GetAccelerationVector(0);
            var finalA1 = curve.GetAccelerationVector(1);

            var positionError = Math.Max(
                (finalP0 - point0).L2Norm(),
                (finalP1 - point1).L2Norm()
            );

            var tangentError = Math.Max(
                (finalT0 - tangent0).L2Norm(),
                (finalT1 - tangent1).L2Norm()
            );

            var accelerationError = Math.Max(
                (finalA0 - acceleration0).L2Norm(),
                (finalA1 - acceleration1).L2Norm()
            );

            var success = positionError < 1e-6 && tangentError < 1e-4 && accelerationError < 1e-2;
            var message = success
                ? $"Success with Position error: {positionError:E3}, Tangent error: {tangentError:E3}, Acceleration error: {accelerationError:E3}"
                : $"Failed with Position error: {positionError:E3}, Tangent error: {tangentError:E3}, Acceleration error: {accelerationError:E3}";

            return (success, curve, message);
        }
        catch (Exception ex)
        {
            return (false, this, $"Failed to set endpoints: {ex.Message}");
        }
    }

    /// <summary>
    /// Returns a new curve (approximately) satisfying
    ///     r(0) = point0,  r(1) = point1,  r'(0) = tangent0,  r'(1) = tangent1,
    ///     r''(0) = acceleration0   (START acceleration only; the end acceleration is free).
    /// Pipeline: C¹ overload first, then the six-argument refitter overload
    /// (<c>RefitEndpointTangentAccelerationTransformGeneralNumerical</c>) enforcing the
    /// positions, both tangents and the start acceleration.
    /// </summary>
    /// <returns>(Success, Curve, Message) with thresholds 1e-6 / 1e-4 / 1e-2;
    /// on failure the ORIGINAL curve is returned.</returns>
    public (bool Success, PhBezierCurve2D Curve, string Message) SetEndPoints(
        LinFloat64Vector2D point0,
        LinFloat64Vector2D point1,
        LinFloat64Vector2D tangent0,
        LinFloat64Vector2D tangent1,
        LinFloat64Vector2D acceleration0)
    {
        // Step 1: C¹ data (positions + tangents) as the initial iterate.
        var (_, curve, _) = SetEndPoints(point0, point1, tangent0, tangent1);

        try
        {
            // Step 2: refit enforcing positions, both tangents AND the start acceleration.
            var res = RefitEndpointTangentAccelerationTransformGeneralNumerical(
                curve.Generators,
                curve.GetPoint(0),
                curve.GetPoint(1),
                tangent0,
                tangent1,
                acceleration0
            );

            curve = new PhBezierCurve2D(
                res.Generators,
                IsPeriodic,
                Tolerance
            );

            // Enhanced validation of results: positions, tangents, START acceleration.
            var finalP0 = curve.GetPoint(0);
            var finalP1 = curve.GetPoint(1);
            var finalT0 = curve.GetTangentVector(0);
            var finalT1 = curve.GetTangentVector(1);
            var finalA0 = curve.GetAccelerationVector(0);
            var finalA1 = curve.GetAccelerationVector(1);

            var positionError = Math.Max(
                (finalP0 - point0).L2Norm(),
                (finalP1 - point1).L2Norm()
            );

            var tangentError = Math.Max(
                (finalT0 - tangent0).L2Norm(),
                (finalT1 - tangent1).L2Norm()
            );

            var accelerationError =
                (finalA0 - acceleration0).L2Norm();

            var success = positionError < 1e-6 && tangentError < 1e-4 && accelerationError < 1e-2;
            var message = success
                ? "Success"
                : $"Position error: {positionError:E3}, Tangent error: {tangentError:E3}, Acceleration error: {accelerationError:E3}";

            return (success, curve, message);
        }
        catch (Exception ex)
        {
            return (false, this, $"Failed to set endpoints: {ex.Message}");
        }
    }

    /// <summary>
    /// Returns a new curve (approximately) satisfying
    ///     r(0) = point0,  r(1) = point1,  r'(0) = tangent0
    /// (positions plus START tangent only; the end tangent is free).
    /// Same three-step pattern as the C¹ <see cref="SetEndPoints"/> overload, but the
    /// derivative projection uses <see cref="GeneratorData.SetStartDerivative"/> (only
    /// the first generator coefficients are modified).
    /// </summary>
    /// <returns>(Success, Curve, Message) with thresholds 1e-6 (position) and
    /// 1e-4 (start tangent); on failure the ORIGINAL curve is returned.</returns>
    public (bool Success, PhBezierCurve2D Curve, string Message) SetStartPoint(
        LinFloat64Vector2D point0,
        LinFloat64Vector2D point1,
        LinFloat64Vector2D tangent0)
    {
        // Enhanced input validation
        if (point0.IsNearEqual(point1, Tolerance))
            return (false, this, "Start and end points are too close");

        if (tangent0.L2Norm() < Tolerance)
            return (false, this, "Tangent0 vector is too small");

        try
        {
            // Step 1: Manipulate generator polynomial coefficients to satisfy
            // the START tangent constraint (exact, §1.4)
            var genData = Generators.SetStartDerivative(tangent0);

            var curve = new PhBezierCurve2D(
                genData,
                IsPeriodic,
                Tolerance
            );

            // Step 2: chord similarity for the positions (tangents distorted by the map).
            var lineSegment1 = Float64LineSegment2D.Create(curve.GetPoint(0), curve.GetPoint(1));
            var lineSegment2 = Float64LineSegment2D.Create(point0, point1);

            var affineMap = Float64SimilarityAffineMap2D.FromLineSegments(
                lineSegment1,
                lineSegment2
            );

            curve = curve.MapUsing(affineMap);

            // Step 3: numerical refit with the inverse similarity parameters, restoring
            // the ORIGINAL start tangent while keeping the positions.
            var res = RefitEndpointTangentTransformGeneralNumerical(
                curve.Generators,
                curve.GetPoint(0),
                curve.GetPoint(1),
                1 / affineMap.ScalingFactor,
                affineMap.RotationAngle.NegativeAngle().RadiansValue
            );

            curve = new PhBezierCurve2D(
                res.Generators,
                IsPeriodic,
                Tolerance
            );

            // Enhanced validation of results: positions and START tangent only.
            var finalP0 = curve.GetPoint(0);
            var finalP1 = curve.GetPoint(1);
            var finalT0 = curve.GetTangentVector(0);

            var positionError = Math.Max(
                (finalP0 - point0).L2Norm(),
                (finalP1 - point1).L2Norm()
            );

            var tangentError = (finalT0 - tangent0).L2Norm();

            var success = positionError < 1e-6 && tangentError < 1e-4;
            var message = success
                ? "Success"
                : $"Position error: {positionError:E3}, Tangent error: {tangentError:E3}";

            return (success, curve, message);
        }
        catch (Exception ex)
        {
            return (false, this, $"Failed to set endpoints: {ex.Message}");
        }
    }

    /// <summary>
    /// Returns a new curve (approximately) satisfying
    ///     r(0) = point0,  r(1) = point1,  r'(0) = tangent0,  r''(0) = acceleration0
    /// (positions, start tangent and start acceleration; end derivative data is free).
    /// Pipeline: the start-tangent overload first, then the refitter
    /// <c>RefitEndpointTangentAccelerationTransformGeneralNumerical1</c> (note the
    /// trailing '1' — a distinct refitter entry point).
    /// </summary>
    /// <returns>(Success, Curve, Message) with thresholds 1e-6 / 1e-4 / 1e-2;
    /// on failure the ORIGINAL curve is returned.</returns>
    public (bool Success, PhBezierCurve2D Curve, string Message) SetStartPoint(
        LinFloat64Vector2D point0,
        LinFloat64Vector2D point1,
        LinFloat64Vector2D tangent0,
        LinFloat64Vector2D acceleration0)
    {
        // Step 1: positions + start tangent as the initial iterate.
        var (_, curve, _) = SetStartPoint(point0, point1, tangent0);

        try
        {
            // Step 2: refit enforcing positions, start tangent AND start acceleration.
            var res = RefitEndpointTangentAccelerationTransformGeneralNumerical1(
                curve.Generators,
                curve.GetPoint(0),
                curve.GetPoint(1),
                tangent0,
                acceleration0
            );

            curve = new PhBezierCurve2D(
                res.Generators,
                IsPeriodic,
                Tolerance
            );

            // Enhanced validation of results: positions, start tangent, start acceleration.
            var finalP0 = curve.GetPoint(0);
            var finalP1 = curve.GetPoint(1);
            var finalT0 = curve.GetTangentVector(0);
            var finalA0 = curve.GetAccelerationVector(0);

            var positionError = Math.Max(
                (finalP0 - point0).L2Norm(),
                (finalP1 - point1).L2Norm()
            );

            var tangentError =
                (finalT0 - tangent0).L2Norm();

            var accelerationError =
                (finalA0 - acceleration0).L2Norm();

            var success = positionError < 1e-6 && tangentError < 1e-4 && accelerationError < 1e-2;
            var message = success
                ? "Success"
                : $"Position error: {positionError:E3}, Tangent error: {tangentError:E3}, Acceleration error: {accelerationError:E3}";

            return (success, curve, message);
        }
        catch (Exception ex)
        {
            return (false, this, $"Failed to set endpoints: {ex.Message}");
        }
    }

    /// <summary>
    /// Constructs a C² line-joining (corner-blending) transition curve:
    ///     r(0) = point0,  r(1) = point1,  r(0.5) ≈ pointMid,
    ///     r'(0) = tangent0,  r'(1) = tangent1,
    ///     r''(0) = r''(1) = 0.
    ///
    /// MATHEMATICS: joining a STRAIGHT segment with parametric C² continuity forces the
    /// blend's end acceleration to vanish (a straight segment has zero second derivative,
    /// so the shared second derivative at the junction is 0 — this also makes the end
    /// curvature zero, since kappa ∝ r' × r''). The interior guidance point pointMid
    /// (validated at t = 0.5) steers the shape of the transition around the corner.
    ///
    /// Pipeline: C¹ <see cref="SetEndPoints"/> first, then
    /// <c>RefitToPoints</c> enforcing positions, tangents, ZERO end accelerations and
    /// passage through pointMid.
    /// </summary>
    /// <param name="point0">Transition start point (on the first line).</param>
    /// <param name="point1">Transition end point (on the second line).</param>
    /// <param name="pointMid">Interior guidance point (enforced near t = 0.5).</param>
    /// <param name="tangent0">Unit travel tangent along the first line.</param>
    /// <param name="tangent1">Unit travel tangent along the second line.</param>
    /// <returns>(Success, Curve, Message) with thresholds 1e-6 / 1e-4 / 1e-2;
    /// on failure the ORIGINAL curve is returned.</returns>
    public (bool Success, PhBezierCurve2D Curve, string Message) JoinLinesC2(
        LinFloat64Vector2D point0,
        LinFloat64Vector2D point1,
        LinFloat64Vector2D pointMid,
        LinFloat64Vector2D tangent0,
        LinFloat64Vector2D tangent1
    )
    {
        // C² junction with straight lines => zero end accelerations.
        var acceleration0 = LinFloat64Vector2D.Zero;
        var acceleration1 = LinFloat64Vector2D.Zero;

        // Step 1: C¹ data (positions + tangents) as the initial iterate.
        var (_, curve, _) = SetEndPoints(point0, point1, tangent0, tangent1);

        try
        {
            // Step 2: refit to positions, tangents, zero end accelerations AND the
            // interior guidance point.
            var res = RefitToPoints(
                curve.Generators,
                curve.GetPoint(0),
                curve.GetPoint(1),
                pointMid,
                tangent0,
                tangent1,
                acceleration0,
                acceleration1
            );

            curve = new PhBezierCurve2D(
                res.Generators,
                IsPeriodic,
                Tolerance
            );

            // Enhanced validation of results: positions (including the mid point at
            // t = 0.5), tangents, and the zero end accelerations.
            var finalP0 = curve.GetPoint(0);
            var finalP1 = curve.GetPoint(1);
            var finalPMid = curve.GetPoint(0.5);
            var finalT0 = curve.GetTangentVector(0);
            var finalT1 = curve.GetTangentVector(1);
            var finalA0 = curve.GetAccelerationVector(0);
            var finalA1 = curve.GetAccelerationVector(1);

            var positionError = Math.Max(Math.Max(
                (finalP0 - point0).L2Norm(),
                (finalP1 - point1).L2Norm()
            ), (finalPMid - pointMid).L2Norm());

            var tangentError = Math.Max(
                (finalT0 - tangent0).L2Norm(),
                (finalT1 - tangent1).L2Norm()
            );

            var accelerationError = Math.Max(
                (finalA0 - acceleration0).L2Norm(),
                (finalA1 - acceleration1).L2Norm()
            );

            var success = positionError < 1e-6 && tangentError < 1e-4 && accelerationError < 1e-2;
            var message = success
                ? $"Success with Position error: {positionError:E3}, Tangent error: {tangentError:E3}, Acceleration error: {accelerationError:E3}"
                : $"Failed with Position error: {positionError:E3}, Tangent error: {tangentError:E3}, Acceleration error: {accelerationError:E3}";

            return (success, curve, message);
        }
        catch (Exception ex)
        {
            return (false, this, $"Failed to set endpoints: {ex.Message}");
        }
    }

    /// <summary>
    /// Refits this curve to FOLLOW a polyline: the result (approximately) reproduces the
    /// polyline's shape, matches its end points and end tangents, and reproduces its
    /// signed AREA signature within tolerance.
    ///
    /// VALIDATION MODEL: the reference area is the area between the ordinary Bézier curve
    /// built from the polyline AS CONTROL POLYGON and the polygon itself
    /// (GetAreaBetweenCurveAndControlPolygon). The candidate curve is tessellated
    /// adaptively and the area between that polyline and the INPUT polyline is computed
    /// (GetArea with position tolerance); success requires
    ///     |referenceArea - candidateArea| &lt; maxAreaError   AND
    ///     endpoint position error &lt; maxPositionError.
    /// </summary>
    /// <param name="polyLine">The polyline to follow (its first/last vertices and vertex
    /// tangents supply the end constraints).</param>
    /// <param name="maxPositionError">Acceptance threshold for endpoint positions (default 1e-5).</param>
    /// <param name="maxAreaError">Acceptance threshold for the area mismatch (default 1e-3).</param>
    /// <returns>(Success, Curve, Message); on failure the ORIGINAL curve is returned.</returns>
    public (bool Success, PhBezierCurve2D Curve, string Message) FollowPolyline(Float64Polyline2D polyLine, double maxPositionError = 1e-5, double maxAreaError = 1e-3)
    {
        // Reference area signature: area between the Bézier curve interpolating the
        // polyline (as control polygon) and the polygon itself.
        var bezierArea =
            BezierCurve2D
                .FromPolygon(polyLine)
                .GetAreaBetweenCurveAndControlPolygon();

        // End constraints taken from the polyline's first/last vertices and their
        // (vertex) tangent vectors.
        var n = polyLine.Count;
        var point0 = polyLine.GetVertexPoint(0);
        var point1 = polyLine.GetVertexPoint(n - 1);
        var tangent0 = polyLine.GetVertexTangentVector(0);
        var tangent1 = polyLine.GetVertexTangentVector(n - 1);


        try
        {
            // Numerical refit of this curve's generators onto the polyline, with the
            // reference area and both acceptance thresholds.
            var res =
                this.RefitToPolyline(polyLine, bezierArea, maxPositionError, maxAreaError);

            var curve = new PhBezierCurve2D(
                res.Generators,
                IsPeriodic,
                Tolerance
            );

            // Enhanced validation of results: endpoint positions...
            var finalP0 = curve.GetPoint(0);
            var finalP1 = curve.GetPoint(1);

            var positionError = Math.Max(
                (finalP0 - point0).L2Norm(),
                (finalP1 - point1).L2Norm()
            );

            // ...and the area between the result's adaptive polyline and the input polyline.
            var finalArea =
                curve.ToAdaptivePolyline().GetArea(polyLine, maxPositionError);

            var areaError = Math.Abs(bezierArea - finalArea);

            var success =
                areaError < maxAreaError &&
                positionError < maxPositionError;

            var message = success
                ? $"Success with area error = {areaError:E3}, position error = {positionError:E3}"
                : $"Failed with area error: {areaError:E3}, position error: {positionError:E3}";

            return (success, curve, message);
        }
        catch (Exception ex)
        {
            return (false, this, $"Failed to set endpoints: {ex.Message}");
        }
    }

    // =========================================================================================
    // §15. SUBDIVISION
    //
    //  Bernstein subdivision (de Casteljau) applied DIRECTLY to the generators: the
    //  sub-curve r([t0, t1]) reparameterized to [0, 1] is again an EXACT PH curve of the
    //  SAME degree, with generators u|[t0,t1], v|[t0,t1], w|[t0,t1] (each extracted in
    //  Bernstein form) and integration constants
    //      P0 = r(t0),      S0 = s(t0),
    //  so arc-length bookkeeping of the piece continues from the parent curve.
    // =========================================================================================

    /// <summary>
    /// Returns the sub-curve over the parameter interval [t0, t1], reparameterized to
    /// [0, 1]. The result is an exact PH curve of the same degree (generator restriction
    /// via Bernstein subdivision), starting at r(t0) with arc-length offset s(t0).
    /// The result is always non-periodic.
    /// </summary>
    /// <param name="t0">Start of the sub-interval.</param>
    /// <param name="t1">End of the sub-interval.</param>
    public PhBezierCurve2D Subdivide(double t0, double t1)
    {
        return new PhBezierCurve2D(
            new GeneratorData()
            {
                U = Generators.U.Subdivide(t0, t1),
                V = Generators.V.Subdivide(t0, t1),
                W = Generators.W.Subdivide(t0, t1),
                P0 = GetPoint(t0),
                S0 = GetArcLength(t0)
            },
            false,
            Tolerance
        );
    }

    /// <summary>
    /// Splits the curve at parameter t into two exact PH curves of the same degree:
    /// the first represents r([0, t]) and the second r([t, 1]), both reparameterized to
    /// [0, 1]. The pieces join with full C^∞ continuity at the split (they are
    /// restrictions of the same polynomial curve), and the second piece's arc-length
    /// constant continues from the first (S0 = s(t)).
    /// </summary>
    /// <param name="t">Split parameter.</param>
    /// <returns>The pair (left sub-curve, right sub-curve), both non-periodic.</returns>
    public (PhBezierCurve2D, PhBezierCurve2D) Subdivide(double t)
    {
        // de Casteljau split of each generator at t.
        var (u1, u2) = Generators.U.Subdivide(t);
        var (v1, v2) = Generators.V.Subdivide(t);
        var (w1, w2) = Generators.W.Subdivide(t);

        // Integration constants: first piece starts at r(0)/s(0), second at r(t)/s(t).
        var p1 = GetPoint(0);
        var s1 = GetArcLength(0);

        var p2 = GetPoint(t);
        var s2 = GetArcLength(t);

        var curve1 = new PhBezierCurve2D(
            new GeneratorData { U = u1, V = v1, W = w1, P0 = p1, S0 = s1 },
            false,
            Tolerance
        );

        var curve2 = new PhBezierCurve2D(
            new GeneratorData { U = u2, V = v2, W = w2, P0 = p2, S0 = s2 },
            false,
            Tolerance
        );

        return (curve1, curve2);
    }

    // =========================================================================================
    // §16. TESSELLATION AND SAMPLING
    //
    //  Three polyline exports (adaptive / uniform-time / uniform-arc-length) built on
    //  three parameter-sample generators. The ADAPTIVE sampler is cusp-aware and uses
    //  the EXACT arc-length polynomial for its flatness test — a capability unique to
    //  PH curves (ordinary curves must estimate the arc length numerically).
    // =========================================================================================

    /// <summary>
    /// Tessellates the curve into an ADAPTIVE polyline: sample parameters from
    /// <see cref="GetAdaptiveTimeSamples"/> (cusp-aware, chord-error and tangent-angle
    /// bounded) mapped through the curve point evaluation.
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
    /// Tessellates the curve into a polyline with sampleCount points at UNIFORM PARAMETER
    /// spacing over [0, 1] (base-class GetUniformTimeSamples).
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
    /// Tessellates the curve into a polyline with sampleCount points at UNIFORM ARC-LENGTH
    /// spacing — samples are exactly equidistant along the curve (up to the inversion
    /// tolerance), thanks to the exact PH arc-length polynomial
    /// (see <see cref="GetUniformArcLengthTimeSamples"/>).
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

    /// <summary>
    /// Computes the ADAPTIVE sample parameters over [0, 1].
    ///
    /// Algorithm: the exact cusp parameters (see <see cref="FindCuspTimeValues"/>) are
    /// forced as breakpoints (so no sample segment straddles a cusp, where the tangent
    /// flips discontinuously), together with t = 1. Each cusp-free interval is then
    /// refined by <see cref="SubdivideRecursive"/> (level counter reset per interval),
    /// which adds parameters until every accepted segment satisfies the flatness and
    /// tangent-angle criteria of the sampling options. The SortedSet deduplicates and
    /// orders the parameters.
    /// </summary>
    /// <param name="samplingOptions">Adaptive sampling criteria.</param>
    /// <returns>Sorted, deduplicated list of sample parameters in [0, 1].</returns>
    public IReadOnlyList<double> GetAdaptiveTimeSamples(SamplingOptions samplingOptions)
    {
        // Forced breakpoints: cusps, plus the interval end t = 1 (t = 0 is the loop start).
        var cuspTimeValues = FindCuspTimeValues().ToList();
        cuspTimeValues.Add(1);

        var parameters = new SortedSet<double> { 0.0, 1.0 };

        // Refine each cusp-free interval [t0, t1] independently (level restarts at 0).
        var t0 = 0d;
        foreach (var t1 in cuspTimeValues)
        {
            SubdivideRecursive(samplingOptions, 0, t0, t1, parameters);
            t0 = t1;
        }

        return parameters.ToArray();
    }

    /// <summary>
    /// Recursive adaptive refinement of the interval [t0, t1].
    ///
    /// ACCEPT/REFINE CRITERIA (all evaluated with EXACT quantities):
    ///  - degenerate guard: chord or exact arc length below 1e-14  -> accept;
    ///  - arc/chord flatness: (segLength - chord) / chord &lt;= RelativeChordError, where
    ///    segLength = s(t1) - s(t0) is the EXACT arc length (PH advantage);
    ///  - tangent turn: angle between the unit end tangents &lt;= FrameAngleDifference
    ///    (and, when subdividing, the same bound for each half at the midpoint);
    ///  - diminishing returns: if the chord gain from splitting,
    ///    (leftChord + rightChord - chord) / chord, is below RelativeChordImprovement
    ///    and the midpoint angles are fine -> accept the segment as-is;
    ///  - limits: never subdivide beyond MaxDepth or below ParameterSpan; always
    ///    subdivide at least to MinDepth.
    /// Accepted segment ends are added to the shared parameter set.
    /// </summary>
    /// <param name="samplingOptions">Adaptive sampling criteria.</param>
    /// <param name="level">Current recursion depth.</param>
    /// <param name="t0">Interval start.</param>
    /// <param name="t1">Interval end.</param>
    /// <param name="parameters">Shared, sorted output parameter set.</param>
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
    /// Resample the curve into equally spaced points in arc length.
    /// </summary>
    /// <returns>The parameter values at the sample points</returns>
    /// <remarks>
    /// PH-specialized override of the base-class method: the target arc lengths form a
    /// linear range over the EXACT arc-length polynomial values [S(MinTime), S(MaxTime)],
    /// and each is inverted with the safeguarded Newton–bisection solver
    /// (<see cref="ArcLengthToParameterRobust"/>, 20 iterations) — giving (numerically)
    /// exact uniform-arc-length samples without any generic numerical quadrature.
    /// </remarks>
    /// <exception cref="ArgumentException">Thrown when sampleCount &lt; 2.</exception>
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

    // =========================================================================================
    // §17. DISTANCE COMPUTATIONS
    //
    //  All methods minimize the SQUARED distance (smooth in the parameters) with
    //  safeguarded Newton iterations seeded by a uniform multi-start grid, and always
    //  include the domain endpoints as candidates. Exact precomputed polynomials
    //  (X, Y, XDt, YDt, XDt2, YDt2) supply all function/derivative values.
    // =========================================================================================

    /// <summary>
    /// Compute minimum distance between this PH curve and a point (px, py).
    /// Uses Newton–Raphson with multi-start sampling and bisection fallback.
    /// </summary>
    /// <remarks>
    /// OBJECTIVE: D(t) = |r(t) - p|^2 with
    ///     f  = D'(t)/2 = (r - p) · r',
    ///     df = D''(t)/2 = |r'|^2 + (r - p) · r''.
    /// Newton step t &lt;- t - f/df, accepted only while it stays inside [0, 1] (an
    /// out-of-bounds step aborts that start). Multi-start over samples + 1 uniform
    /// starting points plus the two endpoints guarantees that every local minimum basin
    /// is sampled; the smallest squared distance found is returned.
    /// </remarks>
    /// <param name="px">x-coordinate of the query point.</param>
    /// <param name="py">y-coordinate of the query point.</param>
    /// <param name="samples">Number of uniform starting points (default 20).</param>
    /// <param name="tolerance">Convergence tolerance on f (default 1e-12 scale).</param>
    /// <param name="maxIter">Newton iteration budget per start (default 50).</param>
    public double GetMinDistanceToPoint(double px, double py, int samples = 20, double tolerance = Float64Utils.DefaultTolerance, int maxIter = 50)
    {
        var minDistSq = double.PositiveInfinity;

        // 1. Endpoints
        var dx0 = X.GetValue(0.0) - px;
        var dy0 = Y.GetValue(0.0) - py;
        minDistSq = Math.Min(minDistSq, dx0 * dx0 + dy0 * dy0);

        var dx1 = X.GetValue(1.0) - px;
        var dy1 = Y.GetValue(1.0) - py;
        minDistSq = Math.Min(minDistSq, dx1 * dx1 + dy1 * dy1);

        // 2. Interior candidates with enhanced sampling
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

                var f = fx * xdt + fy * ydt; // derivative of squared distance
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

            // Evaluate distance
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
    /// objective is the piecewise-smooth D(t) = |r(t) - q(t)|^2 (interior projection vs.
    /// endpoint projection active sets). The Newton iteration uses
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

        // 1. Endpoints A, B vs curve
        minDistSq = Math.Min(minDistSq, Math.Pow(GetMinDistanceToPoint(ax, ay), 2));
        minDistSq = Math.Min(minDistSq, Math.Pow(GetMinDistanceToPoint(bx, by), 2));

        // 2. this vs segment interior
        for (var k = 0; k <= samples; k++)
        {
            var t = (double)k / samples;

            for (var iter = 0; iter < maxIter; iter++)
            {
                var xt = X.GetValue(t);
                var yt = Y.GetValue(t);
                var xdt = XDt.GetValue(t);
                var ydt = YDt.GetValue(t);

                // Projection of r(t) onto AB
                var vx = xt - ax;
                var vy = yt - ay;
                var u = (vx * dx + vy * dy) / dd;
                u = Math.Max(0.0, Math.Min(1.0, u));
                var qx = ax + u * dx;
                var qy = ay + u * dy;

                // Residual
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

            // Final distance candidate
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
    ///     f  = (1/2) ∂D/∂t = (r1 - r2) · r1',     t &lt;- clamp(t - f / |r1'|^2),
    ///     g  = (1/2) ∂D/∂s = -(r1 - r2) · r2',    s &lt;- clamp(s - g / |r2'|^2).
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

    /// <summary>
    /// Construct squared distance function between two PH curves
    /// as a rational bivariate Bernstein polynomial.
    /// </summary>
    /// <remarks>
    /// EXACT construction: X(t) and Y(t) are embedded as bivariate Bernstein
    /// polynomials constant in s (FromT), curve2's X2(s), Y2(s) as polynomials constant
    /// in t (FromS); then
    ///     D(t, s) = (X(t) - X2(s))^2 + (Y(t) - Y2(s))^2
    /// is formed by exact bivariate Bernstein arithmetic, wrapped as a rational function
    /// with constant unit denominator (the PH case is purely polynomial).
    /// </remarks>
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

        // Wrap into rational form (denominator = 1 for polynomial PH curves)
        var denom = new BernsteinPolynomial2D(0, 0, new[,] { { 1.0 } });

        return new RationalBernsteinPolynomial2D(sum, denom);
    }

    // =========================================================================================
    // §18. BOUNDING BOXES
    //
    //  The tight axis-aligned bounding box follows from EXACT min/max computation of the
    //  Bernstein coordinate polynomials (subdivision-based, tolerance-controlled). Box
    //  FITTING is exact when the required map is a similarity (uniform scale) and
    //  approximate (via Bézier re-fitting) for anisotropic boxes, which would destroy
    //  the Pythagorean structure.
    // =========================================================================================

    /// <summary>
    /// Tight axis-aligned bounding box at the default tolerance
    /// (see <see cref="GetBoundingBox(double)"/>).
    /// </summary>
    public Float64BoundingBox2D GetBoundingBox()
    {
        return GetBoundingBox(Float64Utils.DefaultTolerance);
    }

    /// <summary>
    /// Tight axis-aligned bounding box: the exact minimum/maximum of the Bernstein
    /// polynomials X(t) and Y(t) over [0, 1] (computed by the subdivision-based
    /// Bernstein min/max routine within the given tolerance) form the box corners.
    /// The box is tight up to the tolerance — no control-polygon hull slack.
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
    /// Returns a new PH curve fitted into the target bounding box box2.
    ///
    /// The axis-aligned affine map x -> sx*x + tx, y -> sy*y + ty carrying the current
    /// bounding box onto box2 is obtained from the box API:
    ///  - UNIFORM case (sx ≈ sy within 1e-7): the map is a similarity (uniform scale +
    ///    translation, no rotation) — applied EXACTLY on the generators via
    ///    <see cref="MapUsing"/>, preserving the PH structure to machine precision.
    ///  - ANISOTROPIC case (sx ≠ sy): a non-uniform scaling destroys the Pythagorean
    ///    property, so the control points are transformed per-axis, the result is built
    ///    as an ORDINARY Bézier curve, and a PH curve is re-fitted to it via
    ///    <see cref="FromBezier"/> (approximate; accuracy governed by generatorDegree
    ///    and sampleCount).
    /// </summary>
    /// <param name="box2">Target bounding box.</param>
    /// <param name="generatorDegree">Generator degree for the anisotropic re-fit (-1 = auto).</param>
    /// <param name="sampleCount">Sample count for the anisotropic re-fit (default 50).</param>
    public PhBezierCurve2D SetBoundingBox(Float64BoundingBox2D box2, int generatorDegree = -1, int sampleCount = 50)
    {
        // Per-axis affine map (scales + translations) from the current box onto box2.
        var ((sx, sy), (tx, ty)) = 
            GetBoundingBox().GetMapTo(box2);

        if (sx.IsNearEqual(sy, 1e-7))
        {
            // Uniform scale: exact similarity transform on the PH generators.
            return MapUsing(
                Float64SimilarityAffineMap2D.ScalingTranslation(sx, tx, ty)
            );
        }

        // Anisotropic scale: PH structure lost — transform the control points per-axis,
        // rebuild an ordinary Bézier curve, and approximate it by a new PH curve.
        var controlPoints =
            GetControlPoints().Select(p => 
                LinFloat64Vector2D.Create(
                    sx * p.X + tx,
                    sy * p.Y + ty
                )
            ).ToArray();

        var bezierCurve = 
            BezierCurve2D.FromPolygon(controlPoints, IsPeriodic, Tolerance);

        return FromBezier(bezierCurve, generatorDegree, sampleCount);
    }
}