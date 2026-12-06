// =============================================================================================
//  PhBezierCurve2DRefitter.cs
// ---------------------------------------------------------------------------------------------
//  Numerical (Levenberg-Marquardt) refitters for planar Pythagorean-Hodograph curves.
//
//  ROLE IN THE PH PIPELINE
//  -----------------------
//  PhBezierCurve2D provides EXACT algebraic machinery for end-DERIVATIVE data (complex
//  square-root tangent projection; 2x2 linear acceleration solve) and an EXACT similarity
//  mapping for end POSITIONS - but the two cannot be imposed simultaneously in closed
//  form: the chord similarity that fixes the end points multiplies the whole hodograph
//  by (lambda, theta), disturbing the derivative data laid down algebraically. This
//  class closes the gap: after the algebraic steps, the ENDPOINT generator coefficients
//  are fixed so the end TANGENTS are exact (see the lemmas below), and the FREE INTERIOR
//  Bernstein coefficients are adjusted by nonlinear least squares (MathNet
//  Levenberg-Marquardt) until the remaining constraints (end positions, end
//  accelerations, mid point, polyline shape + area) hold to tolerance.
//
//  KEY STRUCTURAL LEMMA (endpoint-coefficient dependence)
//  -----------------------------------------------------
//  With generators u, v, w in Bernstein form and the complex pre-image z = u + i v:
//        r'(t) = w(t) * z(t)^2                       (complex notation).
//  By Bernstein endpoint interpolation (p(0) = c0, p(1) = cn) and endpoint derivatives
//  (p'(0) = n(c1 - c0), p'(1) = n(cn - c[n-1])):
//        r(0)  = P0                                 - exact by construction,
//        r(1)  = P0 + Integral_0^1 r' dt            - depends on ALL coefficients,
//        r'(0) = w(0) * z(0)^2                      - ONLY endpoint coefficients,
//        r'(1) = w(1) * z(1)^2                      - ONLY endpoint coefficients,
//        r''(0), r''(1)                             - endpoint + 2nd/penultimate
//                                                      coefficients (c1 / c[n-1]).
//  CONSEQUENCES:
//   * Fixing endpoint coefficients fixes the end tangents EXACTLY; tangent residuals
//     in the least-squares problems are CONSTANTS (their Jacobian rows are identically
//     zero). They are ~0 whenever the incoming generators already realize the desired
//     tangents - which the SetEndPoints C1 pipeline guarantees.
//   * End positions (through the integral) and end accelerations (through c1/c[n-1])
//     remain adjustable via the interior coefficients.
//   * EXCEPTION: RefitStartTangentAccelerationAndEndpoint does NOT pre-impose the
//     start tangent on its incoming generators - its start-tangent residual is a
//     constant floor that LM cannot reduce (see the reference doc, Known Issues #2).
//
//  PRE-IMAGE SIMILARITY LEMMA (used by the transform-aware refitters)
//  ------------------------------------------------------------------
//  Replacing an endpoint pre-image z_e by alpha * z_e (with the endpoint w_e unchanged)
//  multiplies the end tangent by alpha^2:
//        r'_new = w_e * (alpha * z_e)^2 = alpha^2 * r'_old .
//  With alpha = sqrt(lambda) * e^{i theta/2} the end tangent is multiplied by the FULL
//  similarity lambda * e^{i theta}. Two usages in this file:
//   * §3 receives the INVERSE parameters (1/lambda, -theta) from SetEndPoints step 3:
//     endpoint pre-images z -> sqrt(1/lambda) e^{-i theta/2} z, with w endpoints kept
//     at their MAPPED values (lambda * w_orig), restore the ORIGINAL end tangents
//     exactly:  lambda*w * (1/lambda) * z_orig^2 = w * z_orig^2 = the step-1 tangent.
//   * §4a applies alpha = sqrt(lambda) e^{i theta/2} FORWARD (end tangents multiplied
//     by lambda e^{i theta}); its actual caller passes the identity (1, 0), leaving
//     the endpoint pre-images unchanged.
//
//  COMMON NUMERICAL ARCHITECTURE (shared by every refitter)
//  --------------------------------------------------------
//   1. PARAMETER VECTOR: selected INTERIOR Bernstein coefficients (u: 1..deg-1,
//      v: 1..deg-1, w: 1..deg-1) - EXCEPT RefitToPolyline, which parameterizes ALL
//      coefficients (endpoints included, so end tangents are NOT preserved there).
//   2. RESIDUAL MODEL r(theta) in R^m: rebuild the full coefficient arrays (endpoint
//      slots fixed), form the PH hodograph by EXACT Bernstein algebra, integrate for
//      positions, and stack the differences (achieved - desired).
//   3. MathNet OBJECTIVE: ObjectiveFunction.NonlinearModel(model, jacobian, xData,
//      yData) with ZERO dummy observation vectors - MathNet minimizes
//      ||model(p,x) - y||^2, so with y = 0 the model output IS the residual vector.
//   4. SOLVER: LevenbergMarquardtMinimizer with NUMERICAL forward-difference Jacobians
//      (eps = 1e-8, relative step; (n+1) residual evaluations per Jacobian).
//   5. OUTER LOOP: up to maxRefinementIterations (default 8) LM re-runs; converged when
//      the total residual L2 norm <= endpointTolerance (default 1e-7).
//   6. RECONSTRUCTION: write optimized values back into the coefficient arrays, build
//      Bernstein polynomials, return GeneratorData + diagnostics in a RefitResult.
//
//  NOTE: PhBezierCurve2D imports this class via 'using static'. The class is complete:
//  every refitter referenced by PhBezierCurve2D is implemented (§2-§6, §9); §7 holds
//  disabled drafts only; §8 is a live-but-unused diagnostics helper (§7 callers only).
//
//  FILE ORGANIZATION (original order kept - it was already grouped)
//  ----------------------------------------------------------------
//   §1  RefitResult - result DTO
//   §2  Start-data refitter (RefitStartTangentAccelerationAndEndpoint) - 6 residuals
//   §3  C1 transform refitter (RefitEndpointTangentTransformGeneralNumerical) - 2 residuals
//   §4  C2 refitters (RefitEndpointTangentAccelerationTransformGeneralNumerical)
//       - §4a: 10 residuals (with similarity), §4b: 8 residuals (start acceleration)
//   §5  Multi-point refitter (RefitToPoints) - 12 residuals
//   §6  Polyline refitter (RefitToPolyline, extension method) - 7 residuals
//       (end position, both end tangents, area signature)
//   §7  Disabled draft refitters (commented out) - alternative C2 implementations with
//       adaptive tolerances, weighted/normalized residuals and diagnostics
//   §8  Constraint-residual diagnostics helper (ComputeConstraintResiduals)
//   §9  Start-data C2 refitter (RefitEndpointTangentAccelerationTransformGeneralNumerical1)
//       - 6 residuals (start tangent + start acceleration only)
//
//  NOTE: PhBezierCurve2D imports this class via 'using static'. The method
//  RefitEndpointTangentAccelerationTransformGeneralNumerical1 (called by
//  PhBezierCurve2D.SetStartPoint) is expected in the truncated tail.
// =============================================================================================

using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.Optimization;
using System.Diagnostics;
using System.Numerics;
using GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Bernstein;
// ReSharper disable InconsistentNaming

namespace GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier;

/// <summary>
/// Static factory of numerical (Levenberg-Marquardt) refitters that adjust the interior
/// Bernstein coefficients of PH curve generators so that end-data constraints not
/// solvable in closed form (end positions, end accelerations, mid points, polyline
/// shape/area) hold to tolerance, while the endpoint coefficients keep the end tangents
/// exact. Consumed by <see cref="PhBezierCurve2D"/> via 'using static'.
/// </summary>
public static class PhBezierCurve2DRefitter
{
    // =========================================================================================
    // §1. REFITRESULT - RESULT DTO
    // =========================================================================================

    /// <summary>
    /// Outcome of a refit: the optimized generator data plus convergence diagnostics.
    /// </summary>
    /// <remarks>
    /// SEMANTICS CAVEATS (see the reference document, Known Issues):
    /// <list type="bullet">
    /// <item><b>FinalPositionResidual</b> is the TOTAL L2 norm of the whole residual
    /// vector in §3-§6 (tangent/acceleration/area components included), not a pure
    /// position error; §3-§6 have no separate tangent/acceleration residual reporting
    /// (§3 hardcodes 0 for those).</item>
    /// <item><b>FinalAreaResidual</b> is the only MUTABLE property (set;) - populated by
    /// the (truncated) polyline refitter; all other refitters leave it at 0.</item>
    /// <item><b>Converged</b> reflects the LM exit condition / tolerance test, NOT the
    /// satisfaction of every constraint (constant residual floors - e.g. unenforceable
    /// tangents - do not prevent convergence).</item>
    /// </list>
    /// </remarks>
    public class RefitResult
    {
        /// <summary>The optimized generator polynomials (with P0 set to the target start
        /// point and S0 inherited from the input).</summary>
        public required PhBezierCurve2D.GeneratorData Generators { get; init; }

        /// <summary>True when the solver exited via its convergence criterion (§2) or the
        /// total residual reached the endpoint tolerance (§3-§6).</summary>
        public bool Converged { get; init; }

        /// <summary>Iteration count (§2: the LM solver's own count; §3-§6: the outer
        /// refinement loop counter - note the off-by-one when the loop exhausts).</summary>
        public int Iterations { get; init; }

        /// <summary>Final position residual norm (see the class remarks on what this
        /// actually contains per method).</summary>
        public double FinalPositionResidual { get; init; }

        /// <summary>Final tangent residual norm (populated only by §2; 0 elsewhere).</summary>
        public double FinalTangentResidual { get; init; }

        /// <summary>Final acceleration residual norm (populated only by §2; 0 elsewhere).</summary>
        public double FinalAccelerationResidual { get; init; }

        /// <summary>Final area residual (populated only by the polyline refitter §6;
        /// mutable because it is computed after the main result fields).</summary>
        public double FinalAreaResidual { get; set; }

        /// <inheritdoc/>
        public override string ToString()
            => $"Converged={Converged}, Iter={Iterations}, PosRes={FinalPositionResidual:E3}, TanRes={FinalTangentResidual:E3}, AccRes={FinalAccelerationResidual:E3}, AreaRes={FinalAreaResidual:E3}";
    }

    // =========================================================================================
    // §2. START-DATA REFITTER - RefitStartTangentAccelerationAndEndpoint (6 residuals)
    //
    //  CONSTRAINTS: fixed start point p0 (integration constant, exact), free end point
    //  p1, desired start tangent s0, desired start acceleration a0.
    //
    //  RESIDUAL VECTOR (6 components):
    //      r = [ p1Est - p1 (2),  s0Est - s0 (2),  a0Est - a0 (2) ]
    //  computed from the trial generators by EXACT Bernstein algebra:
    //      x' = w(u^2 - v^2),  y' = 2wuv,  x'' = (x')',  y'' = (y')',
    //      x  = p0.X + Integral(x'),  y = p0.Y + Integral(y').
    //
    //  PARAMETERS: ALL interior coefficients of u, v, w (indices 1..deg-1). The endpoint
    //  coefficients are kept at their INCOMING values (not re-derived) - hence, by the
    //  structural lemma, the START TANGENT residual is a CONSTANT of the optimization:
    //  only the end position (all coefficients) and the start acceleration (via c1) are
    //  adjustable. Callers that need the start tangent enforced should pre-apply
    //  GeneratorData.SetStartDerivatives (the current caller,
    //  PhBezierCurve2D.CreateRandomWithStartDerivativesAndEndpoint, does NOT).
    //
    //  NOTE: the endpointTolerance / tangentTolerance / accelTolerance parameters are
    //  accepted but NEVER USED - convergence is judged solely by the LM exit condition.
    // =========================================================================================

    /// <summary>
    /// Refits the interior generator coefficients so that the curve (starting exactly at
    /// <paramref name="p0"/>) reaches <paramref name="p1"/> with start tangent
    /// <paramref name="s0"/> and start acceleration <paramref name="a0"/> - the latter
    /// enforced in the least-squares sense only (see the section banner for the
    /// structural caveat on the tangent).
    /// </summary>
    /// <param name="generators">Incoming generator data (endpoint coefficients are kept).</param>
    /// <param name="p0">Target start point (used as the integration constant - exact).</param>
    /// <param name="p1">Target end point (least-squares).</param>
    /// <param name="s0">Desired start tangent r'(0).</param>
    /// <param name="a0">Desired start acceleration r''(0).</param>
    /// <param name="endpointTolerance">UNUSED (kept for API symmetry).</param>
    /// <param name="tangentTolerance">UNUSED.</param>
    /// <param name="accelTolerance">UNUSED.</param>
    /// <param name="maxIterations">LM iteration budget (default 500; the PhBezierCurve2D
    /// caller passes 300).</param>
    public static RefitResult RefitStartTangentAccelerationAndEndpoint(
        PhBezierCurve2D.GeneratorData generators,
        LinFloat64Vector2D p0,
        LinFloat64Vector2D p1,
        LinFloat64Vector2D s0, // start tangent (derivative)
        LinFloat64Vector2D a0, // start acceleration
        double endpointTolerance = 1e-7,
        double tangentTolerance = 1e-7,
        double accelTolerance = 1e-6,
        int maxIterations = 500
    )
    {
        var uGen = generators.U;
        var vGen = generators.V;
        var wGen = generators.W;

        // Free parameters: all INTERIOR coefficients, tagged by owning polynomial.
        var paramIndices = new List<(char PolyType, int Index)>();
        for (var i = 1; i < uGen.Degree; i++) paramIndices.Add(('u', i));
        for (var i = 1; i < vGen.Degree; i++) paramIndices.Add(('v', i));
        for (var i = 1; i < wGen.Degree; i++) paramIndices.Add(('w', i));

        // Initial guess: the incoming interior coefficient values.
        var initialParams = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(paramIndices.Count, i =>
        {
            var (polyType, idx) = paramIndices[i];
            return polyType switch
            {
                'u' => uGen.Coeffs[idx],
                'v' => vGen.Coeffs[idx],
                'w' => wGen.Coeffs[idx],
                _ => 0.0
            };
        });

        // ZERO dummy observation vectors (length = residual count): with y = 0 the
        // "model output" passed to MathNet IS the residual vector.
        var xData = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(6);
        var yData = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(6);

        var objective = ObjectiveFunction.NonlinearModel(
            ResidualModel, ResidualJacobian, xData, yData
        );

        var solver = new LevenbergMarquardtMinimizer(
            gradientTolerance: 1e-12,
            functionTolerance: 1e-12,
            maximumIterations: maxIterations
        );

        var result = solver.FindMinimum(objective, initialParams);
        var bestParams = result.MinimizingPoint;

        // build final coefficients
        var uCoeffs = uGen.Coeffs.ToArray();
        var vCoeffs = vGen.Coeffs.ToArray();
        var wCoeffs = wGen.Coeffs.ToArray();

        for (var p = 0; p < paramIndices.Count; p++)
        {
            var (polyType, idx) = paramIndices[p];
            var val = bestParams[p];
            switch (polyType)
            {
                case 'u': uCoeffs[idx] = val; break;
                case 'v': vCoeffs[idx] = val; break;
                case 'w': wCoeffs[idx] = val; break;
            }
        }

        var uFinal = BernsteinPolynomial.Create(uCoeffs);
        var vFinal = BernsteinPolynomial.Create(vCoeffs);
        var wFinal = BernsteinPolynomial.Create(wCoeffs);

        // Final residual evaluation for the per-group diagnostics.
        var residuals = ResidualModel(bestParams, xData);

        return new RefitResult
        {
            Generators = new PhBezierCurve2D.GeneratorData
            {
                U = uFinal,
                V = vFinal,
                W = wFinal,
                P0 = p0,
                S0 = generators.S0
            },
            Converged = result.ReasonForExit == ExitCondition.Converged,
            Iterations = result.Iterations,
            FinalPositionResidual = Math.Sqrt(residuals[0] * residuals[0] + residuals[1] * residuals[1]),
            FinalTangentResidual = Math.Sqrt(residuals[2] * residuals[2] + residuals[3] * residuals[3]),
            FinalAccelerationResidual = Math.Sqrt(residuals[4] * residuals[4] + residuals[5] * residuals[5])
        };

        // ==========================
        // Local Helper Functions
        // ==========================

        // Residual model r(p) in R^6: [end position (2), start tangent (2), start
        // acceleration (2)]. The start point is exact by construction (integration
        // constant p0). Rebuilds the full coefficient arrays (endpoints at incoming
        // values) on every evaluation.
        MathNet.Numerics.LinearAlgebra.Vector<double> ResidualModel(
            MathNet.Numerics.LinearAlgebra.Vector<double> p,
            MathNet.Numerics.LinearAlgebra.Vector<double> _)
        {
            var uC = (double[])uGen.Coeffs.ToArray();
            var vC = (double[])vGen.Coeffs.ToArray();
            var wC = (double[])wGen.Coeffs.ToArray();

            for (var i = 0; i < paramIndices.Count; i++)
            {
                var (polyType, idx) = paramIndices[i];
                var val = p[i];
                switch (polyType)
                {
                    case 'u': uC[idx] = val; break;
                    case 'v': vC[idx] = val; break;
                    case 'w': wC[idx] = val; break;
                }
            }

            var u = BernsteinPolynomial.Create(uC);
            var v = BernsteinPolynomial.Create(vC);
            var w = BernsteinPolynomial.Create(wC);

            // PH derivatives
            var xPrime = w * (u.Square() - v.Square());
            var yPrime = w * (u * v * 2.0);

            var xSecond = xPrime.Derivative();
            var ySecond = yPrime.Derivative();

            var xPoly = xPrime.Integral().Add(p0.X);
            var yPoly = yPrime.Integral().Add(p0.Y);

            var p1Est = LinFloat64Vector2D.Create(xPoly.GetValue(1.0), yPoly.GetValue(1.0));
            var s0Est = LinFloat64Vector2D.Create(xPrime.GetValue(0.0), yPrime.GetValue(0.0));
            var a0Est = LinFloat64Vector2D.Create(xSecond.GetValue(0.0), ySecond.GetValue(0.0));

            var r = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(6);
            r[0] = p1Est.X - p1.X;
            r[1] = p1Est.Y - p1.Y;
            r[2] = s0Est.X - s0.X;
            r[3] = s0Est.Y - s0.Y;
            r[4] = a0Est.X - a0.X;
            r[5] = a0Est.Y - a0.Y;

            return r;
        }

        // Numerical Jacobian (6 x n) by FORWARD finite differences with a relative step
        // dp = max(|p_j| * eps, eps), eps = 1e-8. Cost: (n+1) residual evaluations.
        Matrix<double> ResidualJacobian(MathNet.Numerics.LinearAlgebra.Vector<double> p, MathNet.Numerics.LinearAlgebra.Vector<double> x)
        {
            const double eps = 1e-8;
            var n = p.Count;
            var f0 = ResidualModel(p, x);
            var J = Matrix<double>.Build.Dense(6, n);

            for (var j = 0; j < n; j++)
            {
                var pPert = p.Clone();
                var dp = Math.Max(Math.Abs(p[j]) * eps, eps);
                pPert[j] += dp;
                var f1 = ResidualModel(pPert, x);
                for (var i = 0; i < 6; i++)
                    J[i, j] = (f1[i] - f0[i]) / dp;
            }
            return J;
        }
    }

    // =========================================================================================
    // §3. C1 TRANSFORM REFITTER - RefitEndpointTangentTransformGeneralNumerical (2 residuals)
    //
    //  THE STEP-3 SOLVER of PhBezierCurve2D.SetEndPoints (C1) and SetStartPoint(T0).
    //  Called with the INVERSE similarity (1/lambda, -theta) of the chord map applied in
    //  step 2. Endpoint treatment (pre-image similarity lemma):
    //      z0_target = z0_mapped * sqrt(1/lambda) * e^{-i theta/2},
    //      zN_target = zN_mapped * sqrt(1/lambda) * e^{-i theta/2},
    //      w endpoints kept at their MAPPED values (lambda * w_orig),
    //  which restores the ORIGINAL end tangents EXACTLY (lambda * (1/lambda) = 1).
    //
    //  RESIDUAL VECTOR (2 components): [ p1Est - p1 ] only - the outer LM loop adjusts
    //  the interior coefficients so the END POSITION stays at p1 while the (fixed)
    //  endpoint coefficients keep the restored tangents.
    //
    //  PARAMETERS: interior coefficients; with adjustAllInteriorCoeffs = false a
    //  "smart" subset (u/v interiors only when their degree >= maxDegree - 1; w always).
    //  CAVEAT: in that branch, interior indices NOT selected are silently ZEROED
    //  (the target arrays are never seeded from the incoming coefficients).
    //
    //  Known quirks: the "early termination if no significant improvement" test
    //  compares finalPosRes against ITSELF (0.9 * finalPosRes) and therefore never
    //  fires for positive residuals; u/v values are clamped to [-10, 10] and w to
    //  [0.01, inf) only AFTER optimization (the reported residual is pre-clamp).
    // =========================================================================================

    /// <summary>
    /// C¹ refit used as step 3 of the SetEndPoints pipeline: fixes the endpoint
    /// generator coefficients so the end tangents are the pre-map (requested) values
    /// (via the inverse half-rotation-scale on the pre-image), then adjusts the interior
    /// coefficients by LM so the end position remains at <paramref name="p1"/>.
    /// </summary>
    /// <param name="generators">Generators of the (already similarity-mapped) curve.</param>
    /// <param name="p0">Target start point (integration constant).</param>
    /// <param name="p1">Target end point (the only residual).</param>
    /// <param name="scalingFactor">Inverse map scale 1/lambda (must be > 0).</param>
    /// <param name="rotateAngleTheta">Inverse map rotation -theta [radians].</param>
    /// <param name="adjustAllInteriorCoeffs">True: all interiors are parameters; false:
    /// "smart" subset (see the section banner for the zeroing caveat).</param>
    /// <param name="endpointTolerance">Convergence threshold on the position residual norm.</param>
    /// <param name="maxRefinementIterations">Outer LM re-run budget (default 8).</param>
    /// <param name="lmMaxIterations">Per-run LM iteration budget (default 500).</param>
    public static RefitResult RefitEndpointTangentTransformGeneralNumerical(
        PhBezierCurve2D.GeneratorData generators,
        LinFloat64Vector2D p0,
        LinFloat64Vector2D p1,
        double scalingFactor,
        double rotateAngleTheta,
        bool adjustAllInteriorCoeffs = true,
        double endpointTolerance = 1e-7,
        int maxRefinementIterations = 8,
        int lmMaxIterations = 500
    )
    {
        if (scalingFactor <= 0)
            throw new ArgumentException("Scaling factor must be positive.", nameof(scalingFactor));

        // Enhanced initialization with better starting point
        // alpha = sqrt(1/lambda) * e^{-i theta/2}: the INVERSE pre-image similarity factor.
        var sqrtS = Math.Sqrt(scalingFactor);
        var halfAngle = rotateAngleTheta / 2.0;
        var complexRotHalf = Complex.FromPolarCoordinates(sqrtS, halfAngle);

        var uGen = generators.U;
        var vGen = generators.V;
        var wGen = generators.W;

        // Transformed endpoint values for u,v (complex multiply)
        var z0 = GetZ0(uGen, vGen);
        var zN = GetZN(uGen, vGen);
        var z0P = z0 * complexRotHalf;
        var zNP = zN * complexRotHalf;

        // Enhanced W polynomial endpoint handling
        // (w endpoints kept at their incoming - i.e. MAPPED, lambda-scaled - values;
        //  together with the (1/lambda) pre-image factor this restores the original
        //  tangents exactly.)
        var w0P = generators.W.Coeffs[0];
        var wNP = generators.W.Coeffs[wGen.Degree];

        var uDegree = uGen.Degree;
        var vDegree = vGen.Degree;
        var wDegree = wGen.Degree;

        // Target coefficient arrays: endpoints set, interiors default 0 (all interiors
        // are parameters in the default branch, so the zeros are overwritten).
        var uTarget = new double[uDegree + 1];
        var vTarget = new double[vDegree + 1];
        var wTarget = new double[wDegree + 1];

        // Set transformed endpoints
        uTarget[0] = z0P.Real;
        vTarget[0] = z0P.Imaginary;
        uTarget[uDegree] = zNP.Real;
        vTarget[vDegree] = zNP.Imaginary;

        wTarget[0] = w0P;
        wTarget[wDegree] = wNP;

        // Enhanced parameter selection with degree validation
        var paramIndices = new List<(char PolyType, int Index)>();

        if (adjustAllInteriorCoeffs)
        {
            for (var i = 1; i < uDegree; i++) paramIndices.Add(('u', i));
            for (var i = 1; i < vDegree; i++) paramIndices.Add(('v', i));
            for (var i = 1; i < wDegree; i++) paramIndices.Add(('w', i));
        }
        else
        {
            // Smart parameter selection based on polynomial degrees
            // Prioritize higher degree polynomials for better control
            // NOTE: indices NOT selected here stay ZERO in uTarget/vTarget (never
            // seeded from the incoming coefficients) - see the section banner.
            var maxDegree = Math.Max(Math.Max(uDegree, vDegree), wDegree);
            for (var i = 1; i < uDegree; i++)
                if (uDegree >= maxDegree - 1) paramIndices.Add(('u', i));
            for (var i = 1; i < vDegree; i++)
                if (vDegree >= maxDegree - 1) paramIndices.Add(('v', i));
            for (var i = 1; i < wDegree; i++)
                paramIndices.Add(('w', i)); // Always include W coefficients
        }

        // Enhanced initial parameter estimation
        // Warm start in the "split-scale" convention: u,v interiors scaled by
        // sqrt(1/lambda), w interiors by 1/lambda (relative to the MAPPED values).
        var initialParams = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(paramIndices.Count);
        for (var p = 0; p < paramIndices.Count; p++)
        {
            var (polyType, idx) = paramIndices[p];
            var currentValue = polyType switch
            {
                'u' => uGen.Coeffs[idx],
                'v' => vGen.Coeffs[idx],
                'w' => wGen.Coeffs[idx],
                _ => throw new InvalidOperationException($"Unknown polynomial type: {polyType}")
            };

            // Apply intelligent scaling to initial parameters
            var scaledValue = polyType switch
            {
                'u' or 'v' => currentValue * sqrtS, // Scale U,V by sqrt(scale)
                'w' => currentValue * scalingFactor, // Scale W by full scale
                _ => currentValue
            };

            initialParams[p] = scaledValue;
        }

        var current = initialParams.Clone();
        var converged = false;
        var finalPosRes = double.PositiveInfinity;
        var iterCount = 0;

        // Zero dummy observations (length = residual count 2).
        var xData = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(2);
        var yData = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(2);

        // Enhanced optimization loop with progress tracking
        for (iterCount = 1; iterCount <= maxRefinementIterations; iterCount++)
        {
            try
            {
                var obj = ObjectiveFunction.NonlinearModel(
                    EndpointResidualModel,
                    EndpointResidualJacobian,
                    xData,
                    yData
                );

                var solver = new LevenbergMarquardtMinimizer(
                    gradientTolerance: 1e-12,
                    functionTolerance: 1e-12,
                    maximumIterations: lmMaxIterations
                );

                var result = solver.FindMinimum(obj, current);
                current = result.MinimizingPoint.Clone();

                var resVec = EndpointResidualModel(current, xData);
                finalPosRes = resVec.L2Norm();

                if (finalPosRes <= endpointTolerance)
                {
                    converged = true;
                    break;
                }

                // Early termination if no significant improvement
                // NOTE: dead code - compares finalPosRes with 0.9 * ITSELF, which is
                // false for every positive residual (see Known Issues #4).
                if (iterCount > 1 && finalPosRes > 0.9 * finalPosRes)
                    break;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Refinement iteration {iterCount} failed: {ex.Message}");
                break;
            }
        }

        // Reconstruct final polynomials with validation
        var uFinalCoeffs = (double[])uTarget.Clone();
        var vFinalCoeffs = (double[])vTarget.Clone();
        var wFinalCoeffs = (double[])wTarget.Clone();

        for (var p = 0; p < paramIndices.Count; p++)
        {
            var (polyType, idx) = paramIndices[p];
            var val = current[p];

            // Apply bounds checking for stability
            // NOTE: clamping happens only HERE (after optimization) - the LM iterate
            // itself is unbounded, so a clamped value may degrade the (already
            // reported, pre-clamp) residual.
            var boundedVal = polyType switch
            {
                'u' or 'v' => Math.Clamp(val, -10.0, 10.0), // Reasonable bounds for U,V
                'w' => Math.Max(val, 0.01), // W must be positive
                _ => val
            };

            switch (polyType)
            {
                case 'u': uFinalCoeffs[idx] = boundedVal; break;
                case 'v': vFinalCoeffs[idx] = boundedVal; break;
                case 'w': wFinalCoeffs[idx] = boundedVal; break;
            }
        }

        var uFinal = BernsteinPolynomial.Create(uFinalCoeffs);
        var vFinal = BernsteinPolynomial.Create(vFinalCoeffs);
        var wFinal = BernsteinPolynomial.Create(wFinalCoeffs);

        return new RefitResult
        {
            Generators = new PhBezierCurve2D.GeneratorData()
            {
                U = uFinal,
                V = vFinal,
                W = wFinal,
                P0 = p0,
                S0 = generators.S0
            },
            Converged = converged,
            Iterations = iterCount,
            FinalPositionResidual = finalPosRes,
            FinalTangentResidual = 0, // Not computed in this method
            FinalAccelerationResidual = 0
        };

        // Local helper functions

        // Endpoint pre-image z(0) = u(0) + i v(0) (Bernstein endpoint interpolation:
        // the value at t = 0 is the first coefficient).
        Complex GetZ0(BernsteinPolynomial u, BernsteinPolynomial v)
            => new Complex(u.Coeffs[0], v.Coeffs[0]);

        // Endpoint pre-image z(1) = u(1) + i v(1) (last coefficients).
        Complex GetZN(BernsteinPolynomial u, BernsteinPolynomial v)
        {
            var uN = u.Coeffs[u.Degree];
            var vN = v.Coeffs[v.Degree];
            return new Complex(uN, vN);
        }

        // Residual model r(p) in R^2: end-position error only. The endpoint
        // coefficients (fixed in uTarget/vTarget/wTarget) keep the restored tangents
        // exact; the interior parameters move the end position.
        MathNet.Numerics.LinearAlgebra.Vector<double> EndpointResidualModel(MathNet.Numerics.LinearAlgebra.Vector<double> paramVec, MathNet.Numerics.LinearAlgebra.Vector<double> x)
        {
            var uCoeffs = (double[])uTarget.Clone();
            var vCoeffs = (double[])vTarget.Clone();
            var wCoeffs = (double[])wTarget.Clone();

            for (var p = 0; p < paramIndices.Count; p++)
            {
                var (polyType, idx) = paramIndices[p];
                var val = paramVec[p];
                switch (polyType)
                {
                    case 'u': uCoeffs[idx] = val; break;
                    case 'v': vCoeffs[idx] = val; break;
                    case 'w': wCoeffs[idx] = val; break;
                }
            }

            var uNew = BernsteinPolynomial.Create(uCoeffs);
            var vNew = BernsteinPolynomial.Create(vCoeffs);
            var wNew = BernsteinPolynomial.Create(wCoeffs);

            var xPrime = wNew * (uNew.Square() - vNew.Square());
            var yPrime = (wNew * (uNew * vNew)).Times(2.0);

            var xPoly = xPrime.Integral().Add(p0.X);
            var yPoly = yPrime.Integral().Add(p0.Y);

            var p1EstX = xPoly.GetValue(1.0);
            var p1EstY = yPoly.GetValue(1.0);

            var r = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(2);
            r[0] = p1EstX - p1.X;
            r[1] = p1EstY - p1.Y;
            return r;
        }

        // Numerical Jacobian (2 x n) by forward differences, dp = max(|p_j|*eps, eps).
        Matrix<double> EndpointResidualJacobian(MathNet.Numerics.LinearAlgebra.Vector<double> p, MathNet.Numerics.LinearAlgebra.Vector<double> x)
        {
            const int nResiduals = 2;
            const double eps = 1e-8;
            var nParams = p.Count;
            var jac = Matrix<double>.Build.Dense(nResiduals, nParams);

            var f0 = EndpointResidualModel(p, x);
            for (var j = 0; j < nParams; j++)
            {
                var pPert = p.Clone();
                var dp = Math.Max(Math.Abs(p[j]) * eps, eps);
                pPert[j] += dp;
                var f1 = EndpointResidualModel(pPert, x);

                for (var i = 0; i < nResiduals; i++)
                    jac[i, j] = (f1[i] - f0[i]) / dp;
            }

            return jac;
        }
    }

    // =========================================================================================
    // §4a. C2 REFITTER WITH SIMILARITY - 10 residuals
    //
    //  The step-3 solver of PhBezierCurve2D.SetEndPoints(p0, p1, T0, T1, A0, A1): the
    //  actual caller passes the IDENTITY transform (1, 0), so the endpoint pre-images
    //  are kept unchanged. In general, alpha = sqrt(lambda) e^{i theta/2} is applied
    //  FORWARD to the endpoint pre-images with w endpoints unchanged - by the pre-image
    //  lemma the end tangents are then multiplied by the FULL similarity
    //  lambda e^{i theta}.
    //
    //  RESIDUAL VECTOR (10 components):
    //      [ p1 (2), T0 (2), T1 (2), A0 (2), A1 (2) ].
    //  By the structural lemma the TANGENT components are CONSTANTS (endpoints fixed -
    //  their Jacobian rows are zero); the incoming curve from the C1 pipeline already
    //  realizes the desired tangents, so those constants are ~0. The accelerations
    //  (via c1 / c[n-1]) and the end position (all coefficients) are adjustable.
    //
    //  NOTE: FinalPositionResidual carries the TOTAL L2 norm of all 10 components.
    //  NOTE: adjustAllInteriorCoeffs is effectively IGNORED here (both branches
    //  assemble the same full interior index set).
    // =========================================================================================

    /// <summary>
    /// C² refit: fixes the endpoint coefficients (pre-image transformed by
    /// sqrt(scalingFactor)·e^{i·rotateAngleTheta/2}; w endpoints unchanged) and adjusts
    /// the interior coefficients by LM so that end position, both end tangents and both
    /// end accelerations match the desired data in the least-squares sense.
    /// </summary>
    /// <param name="generators">Incoming generator data.</param>
    /// <param name="p0">Target start point (integration constant - exact).</param>
    /// <param name="p1">Target end point.</param>
    /// <param name="scalingFactor">Similarity scale applied to the endpoint pre-images
    /// (the PhBezierCurve2D caller passes 1).</param>
    /// <param name="rotateAngleTheta">Similarity rotation [radians] (caller passes 0).</param>
    /// <param name="desiredT0">Desired tangent r'(0).</param>
    /// <param name="desiredT1">Desired tangent r'(1).</param>
    /// <param name="desiredA0">Desired acceleration r''(0).</param>
    /// <param name="desiredA1">Desired acceleration r''(1).</param>
    /// <param name="adjustAllInteriorCoeffs">Effectively ignored (both branches identical).</param>
    /// <param name="endpointTolerance">Convergence threshold on the total residual norm.</param>
    /// <param name="maxRefinementIterations">Outer LM re-run budget (default 8).</param>
    /// <param name="lmMaxIterations">Per-run LM iteration budget (default 500).</param>
    public static RefitResult RefitEndpointTangentAccelerationTransformGeneralNumerical(
        PhBezierCurve2D.GeneratorData generators,
        LinFloat64Vector2D p0, // target start point (after map)
        LinFloat64Vector2D p1, // target end point (after map)
        double scalingFactor,
        double rotateAngleTheta,
        LinFloat64Vector2D desiredT0, // desired tangent at t=0 after mapping
        LinFloat64Vector2D desiredT1, // desired tangent at t=1 after mapping
        LinFloat64Vector2D desiredA0, // desired acceleration at t=0 after mapping
        LinFloat64Vector2D desiredA1, // desired acceleration at t=1 after mapping
        bool adjustAllInteriorCoeffs = true,
        double endpointTolerance = 1e-7,
        int maxRefinementIterations = 8,
        int lmMaxIterations = 500
    )
    {
        if (scalingFactor <= 0)
            throw new ArgumentException("scalingFactor must be positive.");

        // compute complex half-rotation/scale factor (applies to z = u + i v)
        // alpha = sqrt(lambda) e^{i theta/2} - FORWARD transform of the endpoint
        // pre-images (end tangents get the full lambda e^{i theta} factor).
        var sqrtS = Math.Sqrt(scalingFactor);
        var halfAngle = rotateAngleTheta / 2.0;
        var complexRotHalf = Complex.FromPolarCoordinates(sqrtS, halfAngle);

        var uGen = generators.U;
        var vGen = generators.V;
        var wGen = generators.W;

        var z0 = GetZ0(uGen, vGen);
        var zN = GetZN(uGen, vGen);
        var z0P = z0 * complexRotHalf;
        var zNP = zN * complexRotHalf;

        // w endpoints (kept as-is scaled by scale? previous code kept the same)
        var w0P = wGen.Coeffs[0];
        var wNP = wGen.Coeffs[wGen.Degree];

        // Prepare coefficient arrays with fixed endpoints
        var uDegree = uGen.Degree;
        var vDegree = vGen.Degree;
        var wDegree = wGen.Degree;

        var uTarget = new double[uDegree + 1];
        var vTarget = new double[vDegree + 1];
        var wTarget = new double[wDegree + 1];

        uTarget[0] = z0P.Real;
        vTarget[0] = z0P.Imaginary;
        uTarget[uDegree] = zNP.Real;
        vTarget[vDegree] = zNP.Imaginary;

        wTarget[0] = w0P;
        wTarget[wDegree] = wNP;

        // assemble paramIndices like other refitters (interior coefficients)
        var paramIndices = new List<(char poly, int idx)>();
        if (adjustAllInteriorCoeffs)
        {
            for (var i = 1; i <= Math.Max(0, uDegree - 1); i++) paramIndices.Add(('u', i));
            for (var i = 1; i <= Math.Max(0, vDegree - 1); i++) paramIndices.Add(('v', i));
            for (var i = 1; i <= Math.Max(0, wDegree - 1); i++) paramIndices.Add(('w', i));
        }
        else
        {
            // same default behavior (you can refine selection)
            for (var i = 1; i <= Math.Max(0, uDegree - 1); i++) paramIndices.Add(('u', i));
            for (var i = 1; i <= Math.Max(0, vDegree - 1); i++) paramIndices.Add(('v', i));
            for (var i = 1; i <= Math.Max(0, wDegree - 1); i++) paramIndices.Add(('w', i));
        }

        // build initial parameter vector from current interior coefficients
        var initialParams = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(paramIndices.Count);
        for (var p = 0; p < paramIndices.Count; p++)
        {
            var (poly, idx) = paramIndices[p];
            initialParams[p] = poly switch
            {
                'u' => uGen.Coeffs[idx],
                'v' => vGen.Coeffs[idx],
                'w' => wGen.Coeffs[idx],
                _ => throw new InvalidOperationException()
            };
        }

        var current = initialParams.Clone();
        var converged = false;
        var finalRes = double.PositiveInfinity;
        var iterCount = 0;

        // LM outer loop
        // Zero dummy observations (length = residual count 10).
        var xData = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(10); // dummy
        for (iterCount = 1; iterCount <= maxRefinementIterations; iterCount++)
        {
            // objective with numerical jacobian wrapper
            var obj = ObjectiveFunction.NonlinearModel(
                EndpointResidualModel,
                EndpointResidualJacobian,
                xData,
                xData
            );

            var solver = new LevenbergMarquardtMinimizer(
                gradientTolerance: 1e-14,
                functionTolerance: 1e-14,
                maximumIterations: lmMaxIterations
            );

            NonlinearMinimizationResult result;
            try
            {
                result = solver.FindMinimum(obj, current);
            }
            catch
            {
                break;
            }

            current = result.MinimizingPoint.Clone();

            var resVec = EndpointResidualModel(current, xData);
            finalRes = resVec.L2Norm();

            if (finalRes <= endpointTolerance)
            {
                converged = true;
                break;
            }
        }

        // Reconstruct final polynomials
        var uFinalCoeffs = (double[])uTarget.Clone();
        var vFinalCoeffs = (double[])vTarget.Clone();
        var wFinalCoeffs = (double[])wTarget.Clone();

        for (var p = 0; p < paramIndices.Count; p++)
        {
            var (poly, idx) = paramIndices[p];
            var val = current[p];
            switch (poly)
            {
                case 'u': uFinalCoeffs[idx] = val; break;
                case 'v': vFinalCoeffs[idx] = val; break;
                case 'w': wFinalCoeffs[idx] = val; break;
            }
        }

        var uFinal = BernsteinPolynomial.Create(uFinalCoeffs);
        var vFinal = BernsteinPolynomial.Create(vFinalCoeffs);
        var wFinal = BernsteinPolynomial.Create(wFinalCoeffs);

        // NOTE: FinalPositionResidual = the TOTAL L2 norm of all 10 residual
        // components (tangents and accelerations included), not a pure position error.
        return new RefitResult
        {
            Generators = new PhBezierCurve2D.GeneratorData()
            {
                U = uFinal,
                V = vFinal,
                W = wFinal,
                P0 = p0,
                S0 = generators.S0
            },
            Converged = converged,
            Iterations = iterCount,
            FinalPositionResidual = finalRes
        };

        // Transform endpoint complex z values using half-rotation-scale
        Complex GetZ0(BernsteinPolynomial u, BernsteinPolynomial v)
            => new Complex(u.Coeffs[0], v.Coeffs[0]);

        Complex GetZN(BernsteinPolynomial u, BernsteinPolynomial v)
            => new Complex(u.Coeffs[u.Degree], v.Coeffs[v.Degree]);

        // -----------------------
        // Local helper models
        // -----------------------
        // Residual model: returns 10-vector
        // order: [posDiff.x, posDiff.y,
        //         t0Diff.x, t0Diff.y,
        //         t1Diff.x, t1Diff.y,
        //         a0Diff.x, a0Diff.y,
        //         a1Diff.x, a1Diff.y]
        // (t0/t1 components are CONSTANTS w.r.t. the parameters - see the banner.)
        MathNet.Numerics.LinearAlgebra.Vector<double> EndpointResidualModel(MathNet.Numerics.LinearAlgebra.Vector<double> paramVec, MathNet.Numerics.LinearAlgebra.Vector<double> _)
        {
            // Reconstruct full coefficient arrays
            var uCoeffs = (double[])uTarget.Clone();
            var vCoeffs = (double[])vTarget.Clone();
            var wCoeffs = (double[])wTarget.Clone();

            for (var p = 0; p < paramIndices.Count; p++)
            {
                var (poly, idx) = paramIndices[p];
                var val = paramVec[p];
                switch (poly)
                {
                    case 'u': uCoeffs[idx] = val; break;
                    case 'v': vCoeffs[idx] = val; break;
                    case 'w': wCoeffs[idx] = val; break;
                }
            }

            var uNew = BernsteinPolynomial.Create(uCoeffs);
            var vNew = BernsteinPolynomial.Create(vCoeffs);
            var wNew = BernsteinPolynomial.Create(wCoeffs);

            // x', y'
            var xPrime = wNew * (uNew.Square() - vNew.Square());
            var yPrime = (wNew * (uNew * vNew)).Times(2.0);

            // positions: integrate and add p0
            var xPoly = xPrime.Integral().Add(p0.X);
            var yPoly = yPrime.Integral().Add(p0.Y);

            var p1EstX = xPoly.GetValue(1.0);
            var p1EstY = yPoly.GetValue(1.0);

            // tangents: evaluate x', y' at endpoints
            var t0x = xPrime.GetValue(0.0);
            var t0y = yPrime.GetValue(0.0);
            var t1x = xPrime.GetValue(1.0);
            var t1y = yPrime.GetValue(1.0);

            // accelerations: derivatives of x', y' (i.e. x'', y'')
            var xPrimeDt = xPrime.Derivative();
            var yPrimeDt = yPrime.Derivative();

            var a0x = xPrimeDt.GetValue(0.0);
            var a0y = yPrimeDt.GetValue(0.0);
            var a1x = xPrimeDt.GetValue(1.0);
            var a1y = yPrimeDt.GetValue(1.0);

            var r = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(10);

            // position residuals (end point p1)
            r[0] = p1EstX - p1.X;
            r[1] = p1EstY - p1.Y;

            // tangent residuals (we expect tangents to match desiredT0/T1)
            r[2] = t0x - desiredT0.X;
            r[3] = t0y - desiredT0.Y;

            r[4] = t1x - desiredT1.X;
            r[5] = t1y - desiredT1.Y;

            // acceleration residuals
            r[6] = a0x - desiredA0.X;
            r[7] = a0y - desiredA0.Y;

            r[8] = a1x - desiredA1.X;
            r[9] = a1y - desiredA1.Y;

            return r;
        }

        // Numerical Jacobian by finite differences (10 x nParams)
        Matrix<double> EndpointResidualJacobian(MathNet.Numerics.LinearAlgebra.Vector<double> p, MathNet.Numerics.LinearAlgebra.Vector<double> _)
        {
            const int nResiduals = 10;
            const double eps = 1e-8;
            var nParams = p.Count;
            var jac = Matrix<double>.Build.Dense(nResiduals, nParams);

            var f0 = EndpointResidualModel(p, null);
            for (var j = 0; j < nParams; j++)
            {
                var pPert = p.Clone();
                var dp = Math.Abs(p[j]) * eps + eps;
                pPert[j] += dp;
                var f1 = EndpointResidualModel(pPert, null);

                for (var i = 0; i < nResiduals; i++)
                    jac[i, j] = (f1[i] - f0[i]) / dp;
            }

            return jac;
        }
    }

    // =========================================================================================
    // §4b. C2 REFITTER, START-ACCELERATION OVERLOAD - 8 residuals
    //
    //  The step-2 solver of PhBezierCurve2D.SetEndPoints(p0, p1, T0, T1, A0): same
    //  architecture as §4a but WITHOUT similarity arguments (endpoint pre-images kept
    //  at their incoming values - identity transform) and WITHOUT the end acceleration
    //  A1 (only the START acceleration is enforced).
    //
    //  RESIDUAL VECTOR (8 components): [ p1 (2), T0 (2), T1 (2), A0 (2) ].
    //  Same structural caveat: the tangent components are constants.
    //  NOTE: the local helper comments still say "10-vector" / "10 x nParams" - stale
    //  copy-paste from §4a (the code correctly uses 8).
    // =========================================================================================

    /// <summary>
    /// C² refit (start-acceleration variant): endpoint coefficients fixed at their
    /// incoming values; interior coefficients adjusted by LM to match the end position,
    /// both end tangents (constants, ~0 for pipeline input) and the START acceleration.
    /// </summary>
    /// <param name="generators">Incoming generator data.</param>
    /// <param name="p0">Target start point (integration constant - exact).</param>
    /// <param name="p1">Target end point.</param>
    /// <param name="desiredT0">Desired tangent r'(0).</param>
    /// <param name="desiredT1">Desired tangent r'(1).</param>
    /// <param name="desiredA0">Desired start acceleration r''(0) (end acceleration free).</param>
    /// <param name="adjustAllInteriorCoeffs">Effectively ignored (both branches identical).</param>
    /// <param name="endpointTolerance">Convergence threshold on the total residual norm.</param>
    /// <param name="maxRefinementIterations">Outer LM re-run budget (default 8).</param>
    /// <param name="lmMaxIterations">Per-run LM iteration budget (default 500).</param>
    public static RefitResult RefitEndpointTangentAccelerationTransformGeneralNumerical(
        PhBezierCurve2D.GeneratorData generators,
        LinFloat64Vector2D p0, // target start point (after map)
        LinFloat64Vector2D p1, // target end point (after map)
        LinFloat64Vector2D desiredT0, // desired tangent at t=0 after mapping
        LinFloat64Vector2D desiredT1, // desired tangent at t=1 after mapping
        LinFloat64Vector2D desiredA0, // desired acceleration at t=0 after mapping
        bool adjustAllInteriorCoeffs = true,
        double endpointTolerance = 1e-7,
        int maxRefinementIterations = 8,
        int lmMaxIterations = 500
    )
    {
        // compute complex half-rotation/scale factor (applies to z = u + i v)
        // IDENTITY transform: the endpoint pre-images are kept unchanged.
        var uGen = generators.U;
        var vGen = generators.V;
        var wGen = generators.W;

        var z0 = GetZ0(uGen, vGen);
        var zN = GetZN(uGen, vGen);
        var z0P = z0;
        var zNP = zN;

        // w endpoints (kept as-is scaled by scale? previous code kept the same)
        var w0P = wGen.Coeffs[0];
        var wNP = wGen.Coeffs[wGen.Degree];

        // Prepare coefficient arrays with fixed endpoints
        var uDegree = uGen.Degree;
        var vDegree = vGen.Degree;
        var wDegree = wGen.Degree;

        var uTarget = new double[uDegree + 1];
        var vTarget = new double[vDegree + 1];
        var wTarget = new double[wDegree + 1];

        uTarget[0] = z0P.Real;
        vTarget[0] = z0P.Imaginary;
        uTarget[uDegree] = zNP.Real;
        vTarget[vDegree] = zNP.Imaginary;

        wTarget[0] = w0P;
        wTarget[wDegree] = wNP;

        // assemble paramIndices like other refitters (interior coefficients)
        var paramIndices = new List<(char poly, int idx)>();
        if (adjustAllInteriorCoeffs)
        {
            for (var i = 1; i <= Math.Max(0, uDegree - 1); i++) paramIndices.Add(('u', i));
            for (var i = 1; i <= Math.Max(0, vDegree - 1); i++) paramIndices.Add(('v', i));
            for (var i = 1; i <= Math.Max(0, wDegree - 1); i++) paramIndices.Add(('w', i));
        }
        else
        {
            // same default behavior (you can refine selection)
            for (var i = 1; i <= Math.Max(0, uDegree - 1); i++) paramIndices.Add(('u', i));
            for (var i = 1; i <= Math.Max(0, vDegree - 1); i++) paramIndices.Add(('v', i));
            for (var i = 1; i <= Math.Max(0, wDegree - 1); i++) paramIndices.Add(('w', i));
        }

        // build initial parameter vector from current interior coefficients
        var initialParams = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(paramIndices.Count);
        for (var p = 0; p < paramIndices.Count; p++)
        {
            var (poly, idx) = paramIndices[p];
            initialParams[p] = poly switch
            {
                'u' => uGen.Coeffs[idx],
                'v' => vGen.Coeffs[idx],
                'w' => wGen.Coeffs[idx],
                _ => throw new InvalidOperationException()
            };
        }

        var current = initialParams.Clone();
        var converged = false;
        var finalRes = double.PositiveInfinity;
        var iterCount = 0;

        // LM outer loop
        // Zero dummy observations (length = residual count 8).
        var xData = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(8); // dummy
        for (iterCount = 1; iterCount <= maxRefinementIterations; iterCount++)
        {
            // objective with numerical jacobian wrapper
            var obj = ObjectiveFunction.NonlinearModel(
                EndpointResidualModel,
                EndpointResidualJacobian,
                xData,
                xData
            );

            var solver = new LevenbergMarquardtMinimizer(
                gradientTolerance: 1e-14,
                functionTolerance: 1e-14,
                maximumIterations: lmMaxIterations
            );

            NonlinearMinimizationResult result;
            try
            {
                result = solver.FindMinimum(obj, current);
            }
            catch
            {
                break;
            }

            current = result.MinimizingPoint.Clone();

            var resVec = EndpointResidualModel(current, xData);
            finalRes = resVec.L2Norm();

            if (finalRes <= endpointTolerance)
            {
                converged = true;
                break;
            }
        }

        // Reconstruct final polynomials
        var uFinalCoeffs = (double[])uTarget.Clone();
        var vFinalCoeffs = (double[])vTarget.Clone();
        var wFinalCoeffs = (double[])wTarget.Clone();

        for (var p = 0; p < paramIndices.Count; p++)
        {
            var (poly, idx) = paramIndices[p];
            var val = current[p];
            switch (poly)
            {
                case 'u': uFinalCoeffs[idx] = val; break;
                case 'v': vFinalCoeffs[idx] = val; break;
                case 'w': wFinalCoeffs[idx] = val; break;
            }
        }

        var uFinal = BernsteinPolynomial.Create(uFinalCoeffs);
        var vFinal = BernsteinPolynomial.Create(vFinalCoeffs);
        var wFinal = BernsteinPolynomial.Create(wFinalCoeffs);

        return new RefitResult
        {
            Generators = new PhBezierCurve2D.GeneratorData()
            {
                U = uFinal,
                V = vFinal,
                W = wFinal,
                P0 = p0,
                S0 = generators.S0
            },
            Converged = converged,
            Iterations = iterCount,
            FinalPositionResidual = finalRes
        };

        // Transform endpoint complex z values using half-rotation-scale
        Complex GetZ0(BernsteinPolynomial u, BernsteinPolynomial v)
            => new Complex(u.Coeffs[0], v.Coeffs[0]);

        Complex GetZN(BernsteinPolynomial u, BernsteinPolynomial v)
            => new Complex(u.Coeffs[u.Degree], v.Coeffs[v.Degree]);

        // -----------------------
        // Local helper models
        // -----------------------
        // Residual model: returns 10-vector      <-- STALE COMMENT: actually 8 (see §4a)
        // order: [posDiff.x, posDiff.y,
        //         t0Diff.x, t0Diff.y,
        //         t1Diff.x, t1Diff.y,
        //         a0Diff.x, a0Diff.y]            <-- no a1 components in this overload
        MathNet.Numerics.LinearAlgebra.Vector<double> EndpointResidualModel(MathNet.Numerics.LinearAlgebra.Vector<double> paramVec, MathNet.Numerics.LinearAlgebra.Vector<double> _)
        {
            // Reconstruct full coefficient arrays
            var uCoeffs = (double[])uTarget.Clone();
            var vCoeffs = (double[])vTarget.Clone();
            var wCoeffs = (double[])wTarget.Clone();

            for (var p = 0; p < paramIndices.Count; p++)
            {
                var (poly, idx) = paramIndices[p];
                var val = paramVec[p];
                switch (poly)
                {
                    case 'u': uCoeffs[idx] = val; break;
                    case 'v': vCoeffs[idx] = val; break;
                    case 'w': wCoeffs[idx] = val; break;
                }
            }

            var uNew = BernsteinPolynomial.Create(uCoeffs);
            var vNew = BernsteinPolynomial.Create(vCoeffs);
            var wNew = BernsteinPolynomial.Create(wCoeffs);

            // x', y'
            var xPrime = wNew * (uNew.Square() - vNew.Square());
            var yPrime = (wNew * (uNew * vNew)).Times(2.0);

            // positions: integrate and add p0
            var xPoly = xPrime.Integral().Add(p0.X);
            var yPoly = yPrime.Integral().Add(p0.Y);

            var p1EstX = xPoly.GetValue(1.0);
            var p1EstY = yPoly.GetValue(1.0);

            // tangents: evaluate x', y' at endpoints
            var t0x = xPrime.GetValue(0.0);
            var t0y = yPrime.GetValue(0.0);
            var t1x = xPrime.GetValue(1.0);
            var t1y = yPrime.GetValue(1.0);

            // accelerations: derivatives of x', y' (i.e. x'', y'')
            var xPrimeDt = xPrime.Derivative();
            var yPrimeDt = yPrime.Derivative();

            var a0x = xPrimeDt.GetValue(0.0);
            var a0y = yPrimeDt.GetValue(0.0);

            var r = 
                MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(8);

            // position residuals (end point p1)
            r[0] = p1EstX - p1.X;
            r[1] = p1EstY - p1.Y;

            // tangent residuals (we expect tangents to match desiredT0/T1)
            r[2] = t0x - desiredT0.X;
            r[3] = t0y - desiredT0.Y;

            r[4] = t1x - desiredT1.X;
            r[5] = t1y - desiredT1.Y;

            // acceleration residuals
            r[6] = a0x - desiredA0.X;
            r[7] = a0y - desiredA0.Y;

            return r;
        }

        // Numerical Jacobian by finite differences (10 x nParams)   <-- STALE: 8 x n
        Matrix<double> EndpointResidualJacobian(MathNet.Numerics.LinearAlgebra.Vector<double> p, MathNet.Numerics.LinearAlgebra.Vector<double> _)
        {
            const int nResiduals = 8;
            const double eps = 1e-8;
            var nParams = p.Count;
            var jac = Matrix<double>.Build.Dense(nResiduals, nParams);

            var f0 = EndpointResidualModel(p, null);
            for (var j = 0; j < nParams; j++)
            {
                var pPert = p.Clone();
                var dp = Math.Abs(p[j]) * eps + eps;
                pPert[j] += dp;
                var f1 = EndpointResidualModel(pPert, null);

                for (var i = 0; i < nResiduals; i++)
                    jac[i, j] = (f1[i] - f0[i]) / dp;
            }

            return jac;
        }
    }

    // =========================================================================================
    // §5. MULTI-POINT REFITTER - RefitToPoints (12 residuals)
    //
    //  The solver behind PhBezierCurve2D.JoinLinesC2: enforces positions (start exact
    //  via P0, end p1 AND the interior guidance point pMid evaluated at t = 0.5), both
    //  end tangents (constants, ~0 for pipeline input) and both end accelerations
    //  (JoinLinesC2 passes ZERO accelerations - the C2 straight-line junction
    //  condition, which also forces zero end curvature).
    //
    //  RESIDUAL VECTOR (12 components):
    //      [ pMid (2), p1 (2), T0 (2), T1 (2), A0 (2), A1 (2) ].
    //
    //  ENDPOINT TREATMENT: incoming coefficient values kept (identity).
    //  PARAMETERS: all interior coefficients of u, v, w.
    //
    //  PERFORMANCE NOTE: the residual model constructs a FULL PhBezierCurve2D per
    //  evaluation (the constructor computes all ten derived polynomial/rational forms,
    //  of which only point/tangent/acceleration evaluations are used) - much heavier
    //  than the direct Bernstein algebra of the other refitters, and this runs
    //  (n+1) times per Jacobian inside LM.
    // =========================================================================================

    /// <summary>
    /// Refits the interior generator coefficients so that the curve passes through
    /// <paramref name="pMid"/> (enforced at t = 0.5) and <paramref name="p1"/>, with the
    /// prescribed end tangents and end accelerations (least-squares; the tangents are
    /// structural constants - see the section banner).
    /// </summary>
    /// <param name="generators">Incoming generator data (endpoints kept).</param>
    /// <param name="p0">Target start point (integration constant - exact).</param>
    /// <param name="p1">Target end point.</param>
    /// <param name="pMid">Target mid-point (evaluated at parameter t = 0.5).</param>
    /// <param name="desiredT0">Desired tangent r'(0).</param>
    /// <param name="desiredT1">Desired tangent r'(1).</param>
    /// <param name="desiredA0">Desired acceleration r''(0) (zero for line joins).</param>
    /// <param name="desiredA1">Desired acceleration r''(1) (zero for line joins).</param>
    /// <param name="endpointTolerance">Convergence threshold on the total residual norm.</param>
    /// <param name="maxRefinementIterations">Outer LM re-run budget (default 8).</param>
    /// <param name="lmMaxIterations">Per-run LM iteration budget (default 500).</param>
    public static RefitResult RefitToPoints(
        PhBezierCurve2D.GeneratorData generators,
        LinFloat64Vector2D p0, // target start point
        LinFloat64Vector2D p1, // target end point
        LinFloat64Vector2D pMid, // target mid-point
        LinFloat64Vector2D desiredT0, // desired tangent at t=0 after mapping
        LinFloat64Vector2D desiredT1, // desired tangent at t=1 after mapping
        LinFloat64Vector2D desiredA0, // desired acceleration at t=0 after mapping
        LinFloat64Vector2D desiredA1, // desired acceleration at t=1 after mapping
        double endpointTolerance = 1e-7,
        int maxRefinementIterations = 8,
        int lmMaxIterations = 500
    )
    {
        var uGen = generators.U;
        var vGen = generators.V;
        var wGen = generators.W;

        // Prepare coefficient arrays with fixed endpoints
        var uDegree = uGen.Degree;
        var vDegree = vGen.Degree;
        var wDegree = wGen.Degree;

        var uTarget = new double[uDegree + 1];
        var vTarget = new double[vDegree + 1];
        var wTarget = new double[wDegree + 1];
        
        uTarget[0] = uGen.Coeffs[0];
        vTarget[0] = vGen.Coeffs[0];
        wTarget[0] = wGen.Coeffs[0];

        uTarget[uDegree] = uGen.Coeffs[uDegree];
        vTarget[vDegree] = vGen.Coeffs[vDegree];
        wTarget[wDegree] = wGen.Coeffs[wDegree];

        // assemble paramIndices like other refitters (interior coefficients)
        var paramIndices = new List<(char poly, int idx)>();
        
        for (var i = 1; i <= Math.Max(0, uDegree - 1); i++) 
            paramIndices.Add(('u', i));

        for (var i = 1; i <= Math.Max(0, vDegree - 1); i++) 
            paramIndices.Add(('v', i));

        for (var i = 1; i <= Math.Max(0, wDegree - 1); i++) 
            paramIndices.Add(('w', i));
        

        // build initial parameter vector from current interior coefficients
        var initialParams = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(paramIndices.Count);
        for (var p = 0; p < paramIndices.Count; p++)
        {
            var (poly, idx) = paramIndices[p];
            initialParams[p] = poly switch
            {
                'u' => uGen.Coeffs[idx],
                'v' => vGen.Coeffs[idx],
                'w' => wGen.Coeffs[idx],
                _ => throw new InvalidOperationException()
            };
        }

        var current = initialParams.Clone();
        var converged = false;
        var finalRes = double.PositiveInfinity;
        var iterCount = 0;

        // LM outer loop
        // Zero dummy observations (length = residual count 12).
        var xData = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(12); // dummy
        for (iterCount = 1; iterCount <= maxRefinementIterations; iterCount++)
        {
            // objective with numerical jacobian wrapper
            var obj = ObjectiveFunction.NonlinearModel(
                EndpointResidualModel,
                EndpointResidualJacobian,
                xData,
                xData
            );

            var solver = new LevenbergMarquardtMinimizer(
                gradientTolerance: 1e-14,
                functionTolerance: 1e-14,
                maximumIterations: lmMaxIterations
            );

            NonlinearMinimizationResult result;
            try
            {
                result = solver.FindMinimum(obj, current);
            }
            catch
            {
                break;
            }

            current = result.MinimizingPoint.Clone();

            var resVec = EndpointResidualModel(current, xData);
            finalRes = resVec.L2Norm();

            if (finalRes <= endpointTolerance)
            {
                converged = true;
                break;
            }
        }

        // Reconstruct final polynomials
        var uFinalCoeffs = (double[])uTarget.Clone();
        var vFinalCoeffs = (double[])vTarget.Clone();
        var wFinalCoeffs = (double[])wTarget.Clone();

        for (var p = 0; p < paramIndices.Count; p++)
        {
            var (poly, idx) = paramIndices[p];
            var val = current[p];
            switch (poly)
            {
                case 'u': uFinalCoeffs[idx] = val; break;
                case 'v': vFinalCoeffs[idx] = val; break;
                case 'w': wFinalCoeffs[idx] = val; break;
            }
        }

        var uFinal = BernsteinPolynomial.Create(uFinalCoeffs);
        var vFinal = BernsteinPolynomial.Create(vFinalCoeffs);
        var wFinal = BernsteinPolynomial.Create(wFinalCoeffs);

        return new RefitResult
        {
            Generators = new PhBezierCurve2D.GeneratorData()
            {
                U = uFinal,
                V = vFinal,
                W = wFinal,
                P0 = p0,
                S0 = generators.S0
            },
            Converged = converged,
            Iterations = iterCount,
            FinalPositionResidual = finalRes
        };

        // -----------------------
        // Local helper models
        // -----------------------
        // Residual model: returns 10-vector      <-- STALE COMMENT: actually 12
        // order: [midDiff.x, midDiff.y,
        //         posDiff.x, posDiff.y,
        //         t0Diff.x, t0Diff.y,
        //         t1Diff.x, t1Diff.y,
        //         a0Diff.x, a0Diff.y,
        //         a1Diff.x, a1Diff.y]
        // NOTE: builds a full PhBezierCurve2D per evaluation (heavy - see the banner).
        MathNet.Numerics.LinearAlgebra.Vector<double> EndpointResidualModel(MathNet.Numerics.LinearAlgebra.Vector<double> paramVec, MathNet.Numerics.LinearAlgebra.Vector<double> _)
        {
            // Reconstruct full coefficient arrays
            var uCoeffs = (double[])uTarget.Clone();
            var vCoeffs = (double[])vTarget.Clone();
            var wCoeffs = (double[])wTarget.Clone();

            for (var p = 0; p < paramIndices.Count; p++)
            {
                var (poly, idx) = paramIndices[p];
                var val = paramVec[p];
                switch (poly)
                {
                    case 'u': uCoeffs[idx] = val; break;
                    case 'v': vCoeffs[idx] = val; break;
                    case 'w': wCoeffs[idx] = val; break;
                }
            }

            var uNew = BernsteinPolynomial.Create(uCoeffs);
            var vNew = BernsteinPolynomial.Create(vCoeffs);
            var wNew = BernsteinPolynomial.Create(wCoeffs);

            var curveNew = new PhBezierCurve2D(
                new PhBezierCurve2D.GeneratorData()
                {
                    U = uNew, V = vNew, W = wNew, P0 = p0, S0 = 0
                }, 
                false
            );

            var (pMidEstX, pMidEstY) = curveNew.GetPoint(0.5);
            var (p1EstX, p1EstY) = curveNew.GetPoint(1.0);
            
            var (t0x, t0y) = curveNew.GetDerivative1Value(0.0);
            var (t1x, t1y) = curveNew.GetDerivative1Value(1.0);
            
            var (a0x, a0y) = curveNew.GetDerivative2Value(0.0);
            var (a1x, a1y) = curveNew.GetDerivative2Value(1.0);

            var r = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(12);

            // position residuals (end point p1)
            r[0] = pMidEstX - pMid.X;
            r[1] = pMidEstY - pMid.Y;

            r[2] = p1EstX - p1.X;
            r[3] = p1EstY - p1.Y;

            // tangent residuals (we expect tangents to match desiredT0/T1)
            r[4] = t0x - desiredT0.X;
            r[5] = t0y - desiredT0.Y;

            r[6] = t1x - desiredT1.X;
            r[7] = t1y - desiredT1.Y;

            // acceleration residuals
            r[8] = a0x - desiredA0.X;
            r[9] = a0y - desiredA0.Y;

            r[10] = a1x - desiredA1.X;
            r[11] = a1y - desiredA1.Y;

            return r;
        }

        // Numerical Jacobian by finite differences (10 x nParams)   <-- STALE: 12 x n
        Matrix<double> EndpointResidualJacobian(MathNet.Numerics.LinearAlgebra.Vector<double> p, MathNet.Numerics.LinearAlgebra.Vector<double> _)
        {
            const int nResiduals = 12;
            const double eps = 1e-8;
            var nParams = p.Count;
            var jac = Matrix<double>.Build.Dense(nResiduals, nParams);

            var f0 = EndpointResidualModel(p, null);
            for (var j = 0; j < nParams; j++)
            {
                var pPert = p.Clone();
                var dp = Math.Abs(p[j]) * eps + eps;
                pPert[j] += dp;
                var f1 = EndpointResidualModel(pPert, null);

                for (var i = 0; i < nResiduals; i++)
                    jac[i, j] = (f1[i] - f0[i]) / dp;
            }

            return jac;
        }
    }

    // =========================================================================================
    // §6. POLYLINE REFITTER - RefitToPolyline (extension method) - 7 residuals
    //
    //  The solver behind PhBezierCurve2D.FollowPolyline: refits the curve to FOLLOW a
    //  polyline, matching its end points, end tangents and its AREA SIGNATURE (the
    //  bezierArea reference value) within the given error tolerances.
    //
    //  PIPELINE:
    //   1. End constraints from the polyline's first/last vertices and vertex tangents;
    //      the original S0 is captured for the result.
    //   2. C1 PRE-STAGE: the incoming curve runs through the full SetEndPoints pipeline
    //      (exact tangent projection + chord similarity + §3 interior refit); the LM
    //      below operates on the RESULTING generators.
    //   3. PARAMETERS: ALL coefficients of u, v, w (indices 0..degree - ENDPOINTS
    //      INCLUDED) - the only refitter in which the end tangents are genuine decision
    //      variables rather than structural constants (Lemma 1 does not apply). Coherent
    //      for shape-following, but LM may trade away the exact tangents the pre-stage
    //      just established (FollowPolyline validates position and area only).
    //   4. RESIDUAL VECTOR (7 components):
    //         [ p1 (2), T0 (2), T1 (2), area (1) ],
    //      the area component being
    //         bezierArea - Area(curve's adaptive tessellation vs. the input polyline),
    //      computed with a hard-coded position tolerance of 1e-5.
    //   5. CONVERGENCE: position norm of components [0..1] <= maxPositionError AND
    //      |resVec[2]| <= maxAreaError - the second test is an INDEXING BUG (remnant of
    //      an earlier 3-component design): the area residual lives at index 6; resVec[2]
    //      is the START-TANGENT-X component. See the annotation at the convergence
    //      check and Known Issues in the reference document.
    //   6. RECONSTRUCTION: P0 = polyline start point, S0 = original S0;
    //      FinalAreaResidual carries the (buggy) value through its mutable setter.
    //
    //  COST: the residual evaluation builds a FULL PhBezierCurve2D, an ADAPTIVE
    //  TESSELLATION of it, and a polyline-area computation - by far the heaviest
    //  evaluation in the family - and it runs (n+1) times per finite-difference
    //  Jacobian with n = 3(d+1) parameters. Moreover the tessellation knot set changes
    //  DISCRETELY with the coefficients, so the area component is only piecewise
    //  smooth: its forward-difference Jacobian entries can be noisy near tessellation
    //  changes.
    //
    //  AREA-MEASURE CAVEAT: the reference bezierArea comes from
    //  BezierCurve2D.GetAreaBetweenCurveAndControlPolygon (origin-dependent in general -
    //  see the BezierCurve2D reference, §11.3), while the candidate value is a
    //  tessellated polyline-vs-polyline area; a systematic offset is possible when the
    //  polyline endpoints are not origin-collinear.
    // =========================================================================================

    /// <summary>
    /// Refits this curve to follow the given polyline, matching its end points, end
    /// tangents and the reference area signature <paramref name="bezierArea"/> within
    /// the given tolerances. Extension method on <see cref="PhBezierCurve2D"/>. See the
    /// section banner for the pipeline, residual structure, cost model, area-measure
    /// caveat, and the indexing bug in the convergence test.
    /// </summary>
    /// <param name="curve">The curve to refit (receiver of the extension method).</param>
    /// <param name="polyLine">The polyline to follow.</param>
    /// <param name="bezierArea">Reference area signature (from
    /// BezierCurve2D.GetAreaBetweenCurveAndControlPolygon of the polyline).</param>
    /// <param name="maxPositionError">Position acceptance threshold (default 1e-5).</param>
    /// <param name="maxAreaError">Area acceptance threshold (default 1e-3).</param>
    /// <param name="maxRefinementIterations">Outer LM re-run budget (default 8).</param>
    /// <param name="lmMaxIterations">Per-run LM iteration budget (default 500).</param>
    public static RefitResult RefitToPolyline(
        this PhBezierCurve2D curve,
        Float64Polyline2D polyLine,
        double bezierArea,
        double maxPositionError = 1e-5,
        double maxAreaError = 1e-3,
        int maxRefinementIterations = 8,
        int lmMaxIterations = 500
    )
    {
        // End constraints from the polyline's first/last vertices and vertex tangents.
        var n = polyLine.Count;
        var point0 = polyLine.GetVertexPoint(0);
        var point1 = polyLine.GetVertexPoint(n - 1);
        var tangent0 = polyLine.GetVertexTangentVector(0);
        var tangent1 = polyLine.GetVertexTangentVector(n - 1);
        var s0 = curve.Generators.S0;

        // Pre-stage: full C1 SetEndPoints pipeline (exact tangents + chord similarity
        // + §3 interior refit); the LM below operates on the resulting generators.
        var (_, phCurve, _) = curve.SetEndPoints(
            point0, 
            point1,
            tangent0, 
            tangent1
        );

        // compute complex half-rotation/scale factor (applies to z = u + i v)
        var uGen = phCurve.Generators.U;
        var vGen = phCurve.Generators.V;
        var wGen = phCurve.Generators.W;

        // Prepare coefficient arrays with fixed endpoints
        // (Pure SCRATCH arrays: unlike the other refitters they are never seeded and no
        //  endpoint slots are set - every index 0..degree is a parameter below, so the
        //  zeros are always overwritten. Correct, but fragile if the parameter set is
        //  ever restricted.)
        var uDegree = uGen.Degree;
        var vDegree = vGen.Degree;
        var wDegree = wGen.Degree;
        
        var uTarget = new double[uDegree + 1];
        var vTarget = new double[vDegree + 1];
        var wTarget = new double[wDegree + 1];

        // assemble paramIndices like other refitters (interior coefficients)
        // NOTE: the original comment is misleading - indices 0..degree are included,
        // i.e. ENDPOINT coefficients are parameters here (see the section banner).
        var paramIndices = new List<(char poly, int idx)>();
        
        for (var i = 0; i <= uDegree; i++) 
            paramIndices.Add(('u', i));

        for (var i = 0; i <= vDegree; i++) 
            paramIndices.Add(('v', i));

        for (var i = 0; i <= wDegree; i++) 
            paramIndices.Add(('w', i));

        // build initial parameter vector from current interior coefficients
        // (here: from ALL coefficients of the C1-staged generators)
        var initialParams = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(paramIndices.Count);
        for (var p = 0; p < paramIndices.Count; p++)
        {
            var (poly, idx) = paramIndices[p];
            initialParams[p] = poly switch
            {
                'u' => uGen.Coeffs[idx],
                'v' => vGen.Coeffs[idx],
                'w' => wGen.Coeffs[idx],
                _ => throw new InvalidOperationException()
            };
        }

        var current = initialParams.Clone();
        var converged = false;
        var finalPositionRes = double.PositiveInfinity;
        var finalAreaRes = double.PositiveInfinity;
        var iterCount = 0;

        // LM outer loop
        // Zero dummy observations (length = residual count 7).
        var xData = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(7); // dummy
        for (iterCount = 1; iterCount <= maxRefinementIterations; iterCount++)
        {
            // objective with numerical jacobian wrapper
            var obj = ObjectiveFunction.NonlinearModel(
                EndpointResidualModel,
                EndpointResidualJacobian,
                xData,
                xData
            );

            var solver = new LevenbergMarquardtMinimizer(
                gradientTolerance: 1e-14,
                functionTolerance: 1e-14,
                maximumIterations: lmMaxIterations
            );

            NonlinearMinimizationResult result;
            try
            {
                result = solver.FindMinimum(obj, current);
            }
            catch
            {
                break;
            }

            current = result.MinimizingPoint.Clone();

            // ---------------------- CONVERGENCE TEST ----------------------
            // INDEXING BUG on the area line: resVec[2] is the START-TANGENT-X residual
            // component (r[2] = t0EstX - tangent0.X, see the model below); the AREA
            // residual lives at index 6. The line is a remnant of an earlier
            // 3-component residual design [posDiff.x, posDiff.y, area] in which index 2
            // WAS the area (the stale "returns 3-vector" comments in the local helpers
            // are further remnants). Consequences:
            //   * the test below actually checks |start-tangent-x error| <= maxAreaError;
            //   * FinalAreaResidual reports that same wrong quantity.
            // Intended code:  finalAreaRes = Math.Abs(resVec[6]);
            // FollowPolyline's independent post-hoc area validation (performed on the
            // returned curve) is the effective safety net.
            var resVec = EndpointResidualModel(current, xData);
            finalPositionRes = resVec.SubVector(0, 2).L2Norm();
            finalAreaRes = Math.Abs(resVec[2]);

            if (finalPositionRes <= maxPositionError && finalAreaRes <= maxAreaError)
            {
                converged = true;
                break;
            }
        }

        // Reconstruct final polynomials
        // (uTarget/vTarget/wTarget are pure scratch - every index is overwritten.)
        var uFinalCoeffs = (double[])uTarget.Clone();
        var vFinalCoeffs = (double[])vTarget.Clone();
        var wFinalCoeffs = (double[])wTarget.Clone();

        for (var p = 0; p < paramIndices.Count; p++)
        {
            var (poly, idx) = paramIndices[p];
            var val = current[p];
            switch (poly)
            {
                case 'u': uFinalCoeffs[idx] = val; break;
                case 'v': vFinalCoeffs[idx] = val; break;
                case 'w': wFinalCoeffs[idx] = val; break;
            }
        }

        var uFinal = BernsteinPolynomial.Create(uFinalCoeffs);
        var vFinal = BernsteinPolynomial.Create(vFinalCoeffs);
        var wFinal = BernsteinPolynomial.Create(wFinalCoeffs);

        // P0 = polyline start point; S0 = the ORIGINAL curve's S0 (captured above);
        // FinalAreaResidual set via its mutable setter with the (buggy) value.
        return new RefitResult
        {
            Generators = new PhBezierCurve2D.GeneratorData()
            {
                U = uFinal,
                V = vFinal,
                W = wFinal,
                P0 = point0,
                S0 = s0
            },
            Converged = converged,
            Iterations = iterCount,
            FinalPositionResidual = finalPositionRes,
            FinalAreaResidual = finalAreaRes
        };

        // -----------------------
        // Local helper models
        // -----------------------
        // Residual model: returns 3-vector      <-- STALE COMMENT: actually 7 components
        // order: [posDiff.x, posDiff.y, area]   <-- STALE: actual order below (remnants
        //                                           of the earlier 3-component design)
        // Builds a FULL PhBezierCurve2D per evaluation (see the section banner for the
        // cost model and the area-component smoothness caveat).
        MathNet.Numerics.LinearAlgebra.Vector<double> EndpointResidualModel(MathNet.Numerics.LinearAlgebra.Vector<double> paramVec, MathNet.Numerics.LinearAlgebra.Vector<double> _)
        {
            // Reconstruct full coefficient arrays
            var uCoeffs = (double[])uTarget.Clone();
            var vCoeffs = (double[])vTarget.Clone();
            var wCoeffs = (double[])wTarget.Clone();

            for (var p = 0; p < paramIndices.Count; p++)
            {
                var (poly, idx) = paramIndices[p];
                var val = paramVec[p];
                switch (poly)
                {
                    case 'u': uCoeffs[idx] = val; break;
                    case 'v': vCoeffs[idx] = val; break;
                    case 'w': wCoeffs[idx] = val; break;
                }
            }

            var uNew = BernsteinPolynomial.Create(uCoeffs);
            var vNew = BernsteinPolynomial.Create(vCoeffs);
            var wNew = BernsteinPolynomial.Create(wCoeffs);

            var curveNew = new PhBezierCurve2D(
                new PhBezierCurve2D.GeneratorData
                {
                    U = uNew, V = vNew, W = wNew, P0 = point0, S0 = s0
                }, 
                false
            );

            // positions
            var (p1EstX, p1EstY) = curveNew.GetPoint(1.0);
            var (t0EstX, t0EstY) = curveNew.GetTangentVector(0.0);
            var (t1EstX, t1EstY) = curveNew.GetTangentVector(1.0);

            // area
            // Reference area minus the tessellated area between the candidate curve's
            // adaptive polyline and the INPUT polyline (hard-coded 1e-5 position
            // tolerance). Signed; consumed at index 6 - see the convergence-check
            // indexing bug above.
            var area = 
                bezierArea -
                curveNew.ToAdaptivePolyline().GetArea(polyLine, 1e-5);

            var r = 
                MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(7);

            // position residuals (end point p1)
            r[0] = p1EstX - point1.X;
            r[1] = p1EstY - point1.Y;

            // tangent residuals (end point p0)
            r[2] = t0EstX - tangent0.X;
            r[3] = t0EstY - tangent0.Y;

            // tangent residuals (end point p1)
            r[4] = t1EstX - tangent1.X;
            r[5] = t1EstY - tangent1.Y;

            // acceleration residuals
            // (misleading original label - this is the AREA residual)
            r[6] = area;

            return r;
        }

        // Numerical Jacobian by finite differences (3 x nParams)   <-- STALE: 7 x n
        Matrix<double> EndpointResidualJacobian(MathNet.Numerics.LinearAlgebra.Vector<double> p, MathNet.Numerics.LinearAlgebra.Vector<double> _)
        {
            const int nResiduals = 7;
            const double eps = 1e-8;
            var nParams = p.Count;
            var jac = Matrix<double>.Build.Dense(nResiduals, nParams);

            var f0 = EndpointResidualModel(p, null);
            for (var j = 0; j < nParams; j++)
            {
                var pPert = p.Clone();
                var dp = Math.Abs(p[j]) * eps + eps;
                pPert[j] += dp;
                var f1 = EndpointResidualModel(pPert, null);

                for (var i = 0; i < nResiduals; i++)
                    jac[i, j] = (f1[i] - f0[i]) / dp;
            }

            return jac;
        }
    }

    // =========================================================================================
    // §7. DISABLED DRAFT REFITTERS (COMMENTED OUT - PRESERVED VERBATIM)
    //
    //  Two alternative implementations of the §4a signature (identical parameter lists -
    //  uncommenting either would create a compile-time duplicate of the live method).
    //  Experimental features vs. the live §4a:
    //   * adaptive LM tolerances per outer iteration (draft 1: tolerance derived from
    //     the current residual; tighter defaults 1e-8 / 15 outer / 1000 LM iterations);
    //   * weighted, scale-normalized residuals (draft 1: weights 1.0 / 0.8 / 0.6 with
    //     per-group length-scale normalization; draft 2: plain weights 1.0 / 0.5 / 0.1);
    //   * acceleration-aware "smart" parameter subsets in the non-default branch
    //     (coefficients 1,2 and the last two per polynomial - the ones that drive the
    //     endpoint accelerations via p'(0) = n(c1-c0), p'(1) = n(cn - c[n-1]));
    //   * degree validation (u,v >= 3, w >= 2);
    //   * post-optimization clamping (u,v in [-3,3] / [-5,5]; w >= 0.005 / 0.001);
    //   * honest per-group residual reporting via ComputeConstraintResiduals (§8).
    //  KNOWN DEFECTS carried over from §3: the dead self-comparison stagnation check
    //  (finalRes > 0.95 * finalRes); post-hoc clamping after the residual is reported.
    //  They also reference EvaluateAt / .ScalarValue APIs unused by the live code.
    // =========================================================================================

    //public static RefitResult RefitEndpointTangentAccelerationTransformGeneralNumerical(
    //    PhBezierCurve2D.GeneratorData generators,
    //    LinFloat64Vector2D p0,
    //    LinFloat64Vector2D p1,
    //    double scalingFactor,
    //    double rotateAngleTheta,
    //    LinFloat64Vector2D desiredT0,
    //    LinFloat64Vector2D desiredT1,
    //    LinFloat64Vector2D desiredA0,
    //    LinFloat64Vector2D desiredA1,
    //    bool adjustAllInteriorCoeffs = true,
    //    double endpointTolerance = 1e-8, // Tighter tolerance
    //    int maxRefinementIterations = 15,
    //    int lmMaxIterations = 1000
    //)
    //{
    //    if (scalingFactor <= 0)
    //        throw new ArgumentException("Scaling factor must be positive.", nameof(scalingFactor));

    //    // Enhanced initialization with better scaling
    //    var sqrtS = Math.Sqrt(scalingFactor);
    //    var halfAngle = rotateAngleTheta / 2.0;
    //    var complexRotHalf = Complex.FromPolarCoordinates(sqrtS, halfAngle);

    //    var uGen = generators.U;
    //    var vGen = generators.V;
    //    var wGen = generators.W;

    //    // Enhanced degree validation
    //    if (uGen.Degree < 3 || vGen.Degree < 3 || wGen.Degree < 2)
    //        throw new InvalidOperationException(
    //            "U and V polynomials must have degree ≥ 3, W must have degree ≥ 2 for acceleration constraints");

    //    var z0 = GetZ0(uGen, vGen);
    //    var zN = GetZN(uGen, vGen);
    //    var z0P = z0 * complexRotHalf;
    //    var zNP = zN * complexRotHalf;

    //    var w0P = wGen.Coeffs[0];
    //    var wNP = wGen.Coeffs[wGen.Degree];

    //    var uDegree = uGen.Degree;
    //    var vDegree = vGen.Degree;
    //    var wDegree = wGen.Degree;

    //    var uTarget = new double[uDegree + 1];
    //    var vTarget = new double[vDegree + 1];
    //    var wTarget = new double[wDegree + 1];

    //    uTarget[0] = z0P.Real;
    //    vTarget[0] = z0P.Imaginary;
    //    uTarget[uDegree] = zNP.Real;
    //    vTarget[vDegree] = zNP.Imaginary;

    //    wTarget[0] = w0P;
    //    wTarget[wDegree] = wNP;

    //    // IMPROVED: Better parameter selection for acceleration constraints
    //    var paramIndices = new List<(char PolyType, int Index)>();

    //    if (adjustAllInteriorCoeffs)
    //    {
    //        // Include all interior coefficients but prioritize acceleration-sensitive ones
    //        for (var i = 1; i < uDegree; i++)
    //            paramIndices.Add(('u', i));
    //        for (var i = 1; i < vDegree; i++)
    //            paramIndices.Add(('v', i));
    //        for (var i = 1; i < wDegree; i++)
    //            paramIndices.Add(('w', i));
    //    }
    //    else
    //    {
    //        // SMART SELECTION: Focus on coefficients that most affect acceleration
    //        // For acceleration, we need control over the first 3 coefficients (0,1,2) and last 3 coefficients

    //        // U polynomial: coefficients 0,1,2 affect initial acceleration
    //        for (var i = 1; i <= Math.Min(2, uDegree - 1); i++)
    //            paramIndices.Add(('u', i));
    //        // U polynomial: coefficients near the end affect final acceleration  
    //        for (var i = Math.Max(1, uDegree - 2); i < uDegree; i++)
    //            if (!paramIndices.Any(p => p.PolyType == 'u' && p.Index == i))
    //                paramIndices.Add(('u', i));

    //        // V polynomial: same strategy
    //        for (var i = 1; i <= Math.Min(2, vDegree - 1); i++)
    //            paramIndices.Add(('v', i));
    //        for (var i = Math.Max(1, vDegree - 2); i < vDegree; i++)
    //            if (!paramIndices.Any(p => p.PolyType == 'v' && p.Index == i))
    //                paramIndices.Add(('v', i));

    //        // W polynomial: critical for acceleration throughout
    //        for (var i = 1; i < wDegree; i++)
    //            paramIndices.Add(('w', i));
    //    }

    //    // IMPROVED: Better initial parameter estimation with acceleration awareness
    //    var initialParams = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(paramIndices.Count);
    //    for (var p = 0; p < paramIndices.Count; p++)
    //    {
    //        var (polyType, idx) = paramIndices[p];
    //        var currentValue = polyType switch
    //        {
    //            'u' => uGen.Coeffs[idx],
    //            'v' => vGen.Coeffs[idx],
    //            'w' => wGen.Coeffs[idx],
    //            _ => throw new InvalidOperationException()
    //        };

    //        // Enhanced scaling strategy
    //        var scaledValue = polyType switch
    //        {
    //            'u' or 'v' => currentValue * sqrtS,
    //            'w' => currentValue * scalingFactor, // W scales with full scaling factor
    //            _ => currentValue
    //        };

    //        initialParams[p] = scaledValue;
    //    }

    //    var current = initialParams.Clone();
    //    var converged = false;
    //    var finalRes = double.PositiveInfinity;
    //    var iterCount = 0;

    //    // IMPROVED: Use adaptive weights based on constraint importance
    //    var xData = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(10);

    //    for (iterCount = 1; iterCount <= maxRefinementIterations; iterCount++)
    //    {
    //        try
    //        {
    //            var obj = ObjectiveFunction.NonlinearModel(
    //                EndpointResidualModel,
    //                EndpointResidualJacobian,
    //                xData,
    //                xData
    //            );

    //            // IMPROVED: Adaptive tolerance based on iteration
    //            var currentTolerance = Math.Max(endpointTolerance, finalRes * 0.1);

    //            var solver = new LevenbergMarquardtMinimizer(
    //                gradientTolerance: currentTolerance * 0.1,
    //                functionTolerance: currentTolerance,
    //                maximumIterations: lmMaxIterations
    //            );

    //            var result = solver.FindMinimum(obj, current);
    //            current = result.MinimizingPoint.Clone();

    //            var resVec = EndpointResidualModel(current, xData);
    //            finalRes = resVec.L2Norm();

    //            if (finalRes <= endpointTolerance)
    //            {
    //                converged = true;
    //                break;
    //            }

    //            // IMPROVED: Early termination if stuck
    //            if (iterCount > 3 && finalRes > 0.95 * finalRes)
    //            {
    //                Debug.WriteLine($"Terminating early - insufficient improvement at iteration {iterCount}");
    //                break;
    //            }
    //        }
    //        catch (Exception ex)
    //        {
    //            Debug.WriteLine($"Acceleration refinement iteration {iterCount} failed: {ex.Message}");
    //            break;
    //        }
    //    }

    //    // Reconstruct final polynomials with enhanced validation
    //    var uFinalCoeffs = (double[])uTarget.Clone();
    //    var vFinalCoeffs = (double[])vTarget.Clone();
    //    var wFinalCoeffs = (double[])wTarget.Clone();

    //    for (var p = 0; p < paramIndices.Count; p++)
    //    {
    //        var (polyType, idx) = paramIndices[p];
    //        var val = current[p];

    //        // IMPROVED: Tighter bounds for stability
    //        var boundedVal = polyType switch
    //        {
    //            'u' or 'v' => Math.Clamp(val, -3.0, 3.0), // Tighter bounds for U,V
    //            'w' => Math.Max(val, 0.005), // Stricter positivity for W with higher minimum
    //            _ => val
    //        };

    //        switch (polyType)
    //        {
    //            case 'u': uFinalCoeffs[idx] = boundedVal; break;
    //            case 'v': vFinalCoeffs[idx] = boundedVal; break;
    //            case 'w': wFinalCoeffs[idx] = boundedVal; break;
    //        }
    //    }

    //    var uFinal = BernsteinPolynomial.Create(uFinalCoeffs);
    //    var vFinal = BernsteinPolynomial.Create(vFinalCoeffs);
    //    var wFinal = BernsteinPolynomial.Create(wFinalCoeffs);

    //    // Compute final residuals for diagnostics
    //    var finalCurve = new PhBezierCurve2D.GeneratorData
    //    {
    //        U = uFinal,
    //        V = vFinal,
    //        W = wFinal,
    //        P0 = p0,
    //        S0 = generators.S0
    //    };

    //    var (posRes, tanRes, accRes) = ComputeConstraintResiduals(finalCurve, p1, desiredT0, desiredT1, desiredA0, desiredA1);

    //    return new RefitResult
    //    {
    //        Generators = finalCurve,
    //        Converged = converged,
    //        Iterations = iterCount,
    //        FinalPositionResidual = posRes,
    //        FinalTangentResidual = tanRes,
    //        FinalAccelerationResidual = accRes
    //    };

    //    // Local helper functions
    //    Complex GetZ0(BernsteinPolynomial u, BernsteinPolynomial v)
    //        => new Complex(u.Coeffs[0], v.Coeffs[0]);

    //    Complex GetZN(BernsteinPolynomial u, BernsteinPolynomial v)
    //        => new Complex(u.Coeffs[u.Degree], v.Coeffs[v.Degree]);

    //    MathNet.Numerics.LinearAlgebra.Vector<double> EndpointResidualModel(
    //        MathNet.Numerics.LinearAlgebra.Vector<double> paramVec,
    //        MathNet.Numerics.LinearAlgebra.Vector<double> _)
    //    {
    //        var uCoeffs = (double[])uTarget.Clone();
    //        var vCoeffs = (double[])vTarget.Clone();
    //        var wCoeffs = (double[])wTarget.Clone();

    //        for (var p = 0; p < paramIndices.Count; p++)
    //        {
    //            var (polyType, idx) = paramIndices[p];
    //            var val = paramVec[p];
    //            switch (polyType)
    //            {
    //                case 'u': uCoeffs[idx] = val; break;
    //                case 'v': vCoeffs[idx] = val; break;
    //                case 'w': wCoeffs[idx] = val; break;
    //            }
    //        }

    //        var uNew = BernsteinPolynomial.Create(uCoeffs);
    //        var vNew = BernsteinPolynomial.Create(vCoeffs);
    //        var wNew = BernsteinPolynomial.Create(wCoeffs);

    //        // Compute curve properties
    //        var xPrime = wNew * (uNew.Square() - vNew.Square());
    //        var yPrime = (wNew * (uNew * vNew)).Times(2.0);

    //        var xPoly = xPrime.Integral().Add(p0.X);
    //        var yPoly = yPrime.Integral().Add(p0.Y);

    //        var p1EstX = xPoly.EvaluateAt(1.0);
    //        var p1EstY = yPoly.EvaluateAt(1.0);

    //        // Tangents
    //        var t0x = xPrime.EvaluateAt(0.0);
    //        var t0y = yPrime.EvaluateAt(0.0);
    //        var t1x = xPrime.EvaluateAt(1.0);
    //        var t1y = yPrime.EvaluateAt(1.0);

    //        // Accelerations - IMPROVED: More stable computation
    //        var xPrimeDt = xPrime.Derivative();
    //        var yPrimeDt = yPrime.Derivative();

    //        var a0x = xPrimeDt.EvaluateAt(0.0);
    //        var a0y = yPrimeDt.EvaluateAt(0.0);
    //        var a1x = xPrimeDt.EvaluateAt(1.0);
    //        var a1y = yPrimeDt.EvaluateAt(1.0);

    //        // IMPROVED: Adaptive weighting based on constraint importance
    //        // Position is most critical, but acceleration needs stronger weighting
    //        var positionWeight = 1.0;
    //        var tangentWeight = 0.8;
    //        var accelerationWeight = 0.6; // Increased from 0.1 to 0.6

    //        // IMPROVED: Normalize residuals by expected scales
    //        var positionScale = Math.Max(1.0, (p1 - p0).L2Norm().ScalarValue);
    //        var tangentScale = Math.Max(1.0, Math.Max(desiredT0.L2Norm().ScalarValue, desiredT1.L2Norm().ScalarValue));
    //        var accelerationScale = Math.Max(1.0, Math.Max(desiredA0.L2Norm().ScalarValue, desiredA1.L2Norm().ScalarValue));

    //        var r = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(10);

    //        // Position residuals (normalized)
    //        r[0] = (positionWeight / positionScale) * (p1EstX - p1.X);
    //        r[1] = (positionWeight / positionScale) * (p1EstY - p1.Y);

    //        // Tangent residuals (normalized)
    //        r[2] = (tangentWeight / tangentScale) * (t0x - desiredT0.X);
    //        r[3] = (tangentWeight / tangentScale) * (t0y - desiredT0.Y);
    //        r[4] = (tangentWeight / tangentScale) * (t1x - desiredT1.X);
    //        r[5] = (tangentWeight / tangentScale) * (t1y - desiredT1.Y);

    //        // Acceleration residuals (normalized) - IMPROVED: Higher weighting
    //        r[6] = (accelerationWeight / accelerationScale) * (a0x - desiredA0.X);
    //        r[7] = (accelerationWeight / accelerationScale) * (a0y - desiredA0.Y);
    //        r[8] = (accelerationWeight / accelerationScale) * (a1x - desiredA1.X);
    //        r[9] = (accelerationWeight / accelerationScale) * (a1y - desiredA1.Y);

    //        return r;
    //    }

    //    Matrix<double> EndpointResidualJacobian(
    //        MathNet.Numerics.LinearAlgebra.Vector<double> p,
    //        MathNet.Numerics.LinearAlgebra.Vector<double> _)
    //    {
    //        const int nResiduals = 10;
    //        // IMPROVED: Adaptive epsilon for finite differences
    //        var baseEpsilon = 1e-8;
    //        var nParams = p.Count;
    //        var jac = Matrix<double>.Build.Dense(nResiduals, nParams);

    //        var f0 = EndpointResidualModel(p, null);

    //        for (var j = 0; j < nParams; j++)
    //        {
    //            // IMPROVED: Better epsilon selection for numerical stability
    //            var epsilon = Math.Max(Math.Abs(p[j]) * baseEpsilon, baseEpsilon);
    //            var pPert = p.Clone();
    //            pPert[j] += epsilon;
    //            var f1 = EndpointResidualModel(pPert, null);

    //            for (var i = 0; i < nResiduals; i++)
    //                jac[i, j] = (f1[i] - f0[i]) / epsilon;
    //        }

    //        return jac;
    //    }
    //}

    //// Enhanced version for tangent and acceleration constraints
    //public static RefitResult RefitEndpointTangentAccelerationTransformGeneralNumerical(
    //    PhBezierCurve2D.GeneratorData generators,
    //    LinFloat64Vector2D p0,
    //    LinFloat64Vector2D p1,
    //    double scalingFactor,
    //    double rotateAngleTheta,
    //    LinFloat64Vector2D desiredT0,
    //    LinFloat64Vector2D desiredT1,
    //    LinFloat64Vector2D desiredA0,
    //    LinFloat64Vector2D desiredA1,
    //    bool adjustAllInteriorCoeffs = true,
    //    double endpointTolerance = 1e-6, // Tighter tolerance for more constraints
    //    int maxRefinementIterations = 12, // More iterations for harder problem
    //    int lmMaxIterations = 500
    //)
    //{
    //    if (scalingFactor <= 0)
    //        throw new ArgumentException("Scaling factor must be positive.", nameof(scalingFactor));

    //    // Enhanced initialization with constraint-aware parameter selection
    //    var sqrtS = Math.Sqrt(scalingFactor);
    //    var halfAngle = rotateAngleTheta / 2.0;
    //    var complexRotHalf = Complex.FromPolarCoordinates(sqrtS, halfAngle);

    //    var uGen = generators.U;
    //    var vGen = generators.V;
    //    var wGen = generators.W;

    //    // Validate polynomial degrees for acceleration constraints
    //    if (uGen.Degree < 3 || vGen.Degree < 3)
    //        throw new InvalidOperationException("U and V polynomials must have degree ≥ 3 for acceleration constraints");

    //    var z0 = GetZ0(uGen, vGen);
    //    var zN = GetZN(uGen, vGen);
    //    var z0P = z0 * complexRotHalf;
    //    var zNP = zN * complexRotHalf;

    //    var w0P = wGen.Coeffs[0];
    //    var wNP = wGen.Coeffs[wGen.Degree];

    //    var uDegree = uGen.Degree;
    //    var vDegree = vGen.Degree;
    //    var wDegree = wGen.Degree;

    //    var uTarget = new double[uDegree + 1];
    //    var vTarget = new double[vDegree + 1];
    //    var wTarget = new double[wDegree + 1];

    //    uTarget[0] = z0P.Real;
    //    vTarget[0] = z0P.Imaginary;
    //    uTarget[uDegree] = zNP.Real;
    //    vTarget[vDegree] = zNP.Imaginary;

    //    wTarget[0] = w0P;
    //    wTarget[wDegree] = wNP;

    //    // Enhanced parameter selection for acceleration constraints
    //    var paramIndices = new List<(char PolyType, int Index)>();

    //    // For acceleration constraints, we need more degrees of freedom
    //    if (adjustAllInteriorCoeffs)
    //    {
    //        for (var i = 1; i < uDegree; i++) paramIndices.Add(('u', i));
    //        for (var i = 1; i < vDegree; i++) paramIndices.Add(('v', i));
    //        for (var i = 1; i < wDegree; i++) paramIndices.Add(('w', i));
    //    }
    //    else
    //    {
    //        // Smart selection: include coefficients that most affect acceleration
    //        for (var i = 1; i <= 2 && i < uDegree; i++) paramIndices.Add(('u', i));
    //        for (var i = 1; i <= 2 && i < vDegree; i++) paramIndices.Add(('v', i));
    //        for (var i = 1; i < wDegree; i++) paramIndices.Add(('w', i));
    //        for (var i = uDegree - 2; i < uDegree && i > 2; i++) paramIndices.Add(('u', i));
    //        for (var i = vDegree - 2; i < vDegree && i > 2; i++) paramIndices.Add(('v', i));
    //    }

    //    // Enhanced initial parameter estimation with constraint awareness
    //    var initialParams = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(paramIndices.Count);
    //    for (var p = 0; p < paramIndices.Count; p++)
    //    {
    //        var (polyType, idx) = paramIndices[p];
    //        var currentValue = polyType switch
    //        {
    //            'u' => uGen.Coeffs[idx],
    //            'v' => vGen.Coeffs[idx],
    //            'w' => wGen.Coeffs[idx],
    //            _ => throw new InvalidOperationException()
    //        };

    //        // Apply constraint-aware scaling
    //        var scaledValue = polyType switch
    //        {
    //            'u' or 'v' => currentValue * sqrtS,
    //            'w' => currentValue * scalingFactor,
    //            _ => currentValue
    //        };

    //        initialParams[p] = scaledValue;
    //    }

    //    var current = initialParams.Clone();
    //    var converged = false;
    //    var finalRes = double.PositiveInfinity;
    //    var iterCount = 0;

    //    // Enhanced optimization with weighted residuals
    //    var xData = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(10);

    //    for (iterCount = 1; iterCount <= maxRefinementIterations; iterCount++)
    //    {
    //        try
    //        {
    //            var obj = ObjectiveFunction.NonlinearModel(
    //                EndpointResidualModel,
    //                EndpointResidualJacobian,
    //                xData,
    //                xData
    //            );

    //            var solver = new LevenbergMarquardtMinimizer(
    //                gradientTolerance: 1e-12,
    //                functionTolerance: 1e-12,
    //                maximumIterations: lmMaxIterations
    //            );

    //            var result = solver.FindMinimum(obj, current);
    //            current = result.MinimizingPoint.Clone();

    //            var resVec = EndpointResidualModel(current, xData);
    //            finalRes = resVec.L2Norm();

    //            if (finalRes <= endpointTolerance)
    //            {
    //                converged = true;
    //                break;
    //            }
    //        }
    //        catch (Exception ex)
    //        {
    //            Debug.WriteLine($"Acceleration refinement iteration {iterCount} failed: {ex.Message}");
    //            break;
    //        }
    //    }

    //    // Reconstruct final polynomials with enhanced validation
    //    var uFinalCoeffs = (double[])uTarget.Clone();
    //    var vFinalCoeffs = (double[])vTarget.Clone();
    //    var wFinalCoeffs = (double[])wTarget.Clone();

    //    for (var p = 0; p < paramIndices.Count; p++)
    //    {
    //        var (polyType, idx) = paramIndices[p];
    //        var val = current[p];

    //        var boundedVal = polyType switch
    //        {
    //            'u' or 'v' => Math.Clamp(val, -5.0, 5.0), // Tighter bounds for stability
    //            'w' => Math.Max(val, 0.001), // Stricter positivity for W
    //            _ => val
    //        };

    //        switch (polyType)
    //        {
    //            case 'u': uFinalCoeffs[idx] = boundedVal; break;
    //            case 'v': vFinalCoeffs[idx] = boundedVal; break;
    //            case 'w': wFinalCoeffs[idx] = boundedVal; break;
    //        }
    //    }

    //    var uFinal = BernsteinPolynomial.Create(uFinalCoeffs);
    //    var vFinal = BernsteinPolynomial.Create(vFinalCoeffs);
    //    var wFinal = BernsteinPolynomial.Create(wFinalCoeffs);

    //    // Compute final residuals for diagnostics
    //    var finalCurve = new PhBezierCurve2D.GeneratorData
    //    {
    //        U = uFinal, V = vFinal, W = wFinal, P0 = p0, S0 = generators.S0
    //    };

    //    var (posRes, tanRes, accRes) = ComputeConstraintResiduals(finalCurve, p1, desiredT0, desiredT1, desiredA0, desiredA1);

    //    return new RefitResult
    //    {
    //        Generators = finalCurve,
    //        Converged = converged,
    //        Iterations = iterCount,
    //        FinalPositionResidual = posRes,
    //        FinalTangentResidual = tanRes,
    //        FinalAccelerationResidual = accRes
    //    };

    //    // Local helper functions
    //    Complex GetZ0(BernsteinPolynomial u, BernsteinPolynomial v)
    //        => new Complex(u.Coeffs[0], v.Coeffs[0]);

    //    Complex GetZN(BernsteinPolynomial u, BernsteinPolynomial v)
    //        => new Complex(u.Coeffs[u.Degree], v.Coeffs[v.Degree]);

    //    MathNet.Numerics.LinearAlgebra.Vector<double> EndpointResidualModel(MathNet.Numerics.LinearAlgebra.Vector<double> paramVec, MathNet.Numerics.LinearAlgebra.Vector<double> _)
    //    {
    //        var uCoeffs = (double[])uTarget.Clone();
    //        var vCoeffs = (double[])vTarget.Clone();
    //        var wCoeffs = (double[])wTarget.Clone();

    //        for (var p = 0; p < paramIndices.Count; p++)
    //        {
    //            var (polyType, idx) = paramIndices[p];
    //            var val = paramVec[p];
    //            switch (polyType)
    //            {
    //                case 'u': uCoeffs[idx] = val; break;
    //                case 'v': vCoeffs[idx] = val; break;
    //                case 'w': wCoeffs[idx] = val; break;
    //            }
    //        }

    //        var uNew = BernsteinPolynomial.Create(uCoeffs);
    //        var vNew = BernsteinPolynomial.Create(vCoeffs);
    //        var wNew = BernsteinPolynomial.Create(wCoeffs);

    //        // Compute curve properties
    //        var xPrime = wNew * (uNew.Square() - vNew.Square());
    //        var yPrime = (wNew * (uNew * vNew)).Times(2.0);

    //        var xPoly = xPrime.Integral().Add(p0.X);
    //        var yPoly = yPrime.Integral().Add(p0.Y);

    //        var p1EstX = xPoly.EvaluateAt(1.0);
    //        var p1EstY = yPoly.EvaluateAt(1.0);

    //        // Tangents
    //        var t0x = xPrime.EvaluateAt(0.0);
    //        var t0y = yPrime.EvaluateAt(0.0);
    //        var t1x = xPrime.EvaluateAt(1.0);
    //        var t1y = yPrime.EvaluateAt(1.0);

    //        // Accelerations
    //        var xPrimeDt = xPrime.Derivative();
    //        var yPrimeDt = yPrime.Derivative();

    //        var a0x = xPrimeDt.EvaluateAt(0.0);
    //        var a0y = yPrimeDt.EvaluateAt(0.0);
    //        var a1x = xPrimeDt.EvaluateAt(1.0);
    //        var a1y = yPrimeDt.EvaluateAt(1.0);

    //        // Weighted residuals - position constraints are most important
    //        var r = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(10);
    //        var positionWeight = 1.0;
    //        var tangentWeight = 0.5;
    //        var accelerationWeight = 0.1;

    //        // Position residuals
    //        r[0] = positionWeight * (p1EstX - p1.X);
    //        r[1] = positionWeight * (p1EstY - p1.Y);

    //        // Tangent residuals
    //        r[2] = tangentWeight * (t0x - desiredT0.X);
    //        r[3] = tangentWeight * (t0y - desiredT0.Y);
    //        r[4] = tangentWeight * (t1x - desiredT1.X);
    //        r[5] = tangentWeight * (t1y - desiredT1.Y);

    //        // Acceleration residuals
    //        r[6] = accelerationWeight * (a0x - desiredA0.X);
    //        r[7] = accelerationWeight * (a0y - desiredA0.Y);
    //        r[8] = accelerationWeight * (a1x - desiredA1.X);
    //        r[9] = accelerationWeight * (a1y - desiredA1.Y);

    //        return r;
    //    }

    //    Matrix<double> EndpointResidualJacobian(MathNet.Numerics.LinearAlgebra.Vector<double> p, MathNet.Numerics.LinearAlgebra.Vector<double> _)
    //    {
    //        const int nResiduals = 10;
    //        const double eps = 1e-8;
    //        var nParams = p.Count;
    //        var jac = Matrix<double>.Build.Dense(nResiduals, nParams);

    //        var f0 = EndpointResidualModel(p, null);
    //        for (var j = 0; j < nParams; j++)
    //        {
    //            var pPert = p.Clone();
    //            var dp = Math.Max(Math.Abs(p[j]) * eps, eps);
    //            pPert[j] += dp;
    //            var f1 = EndpointResidualModel(pPert, null);

    //            for (var i = 0; i < nResiduals; i++)
    //                jac[i, j] = (f1[i] - f0[i]) / dp;
    //        }

    //        return jac;
    //    }
    //}

    // =========================================================================================
    // §8. CONSTRAINT-RESIDUAL DIAGNOSTICS HELPER
    //
    //  Exact-Bernstein evaluation of the end-data residuals of a generator set against
    //  targets: end-position norm, MAX end-tangent norm, MAX end-acceleration norm.
    //  Referenced ONLY by the commented §7 drafts - currently LIVE BUT UNUSED.
    // =========================================================================================

    // Helper method to compute constraint residuals for diagnostics
    /// <summary>
    /// Computes (position, tangent, acceleration) residual norms of the given generator
    /// data against the target end data — end position by direct norm; tangents and
    /// accelerations as the MAXIMUM of the two endpoint norms. Pure exact Bernstein
    /// evaluation (no curve construction). Currently used only by the §7 drafts.
    /// </summary>
    private static (double PositionResidual, double TangentResidual, double AccelerationResidual)
        ComputeConstraintResiduals(
            PhBezierCurve2D.GeneratorData generators,
            LinFloat64Vector2D p1,
            LinFloat64Vector2D desiredT0,
            LinFloat64Vector2D desiredT1,
            LinFloat64Vector2D desiredA0,
            LinFloat64Vector2D desiredA1)
    {
        var u = generators.U;
        var v = generators.V;
        var w = generators.W;

        // Exact hodograph from the generators.
        var xPrime = w * (u.Square() - v.Square());
        var yPrime = (w * (u * v)).Times(2.0);

        // Position at t=1: integrate the hodograph from the stored start point.
        var xPoly = xPrime.Integral().Add(generators.P0.X);
        var yPoly = yPrime.Integral().Add(generators.P0.Y);

        // Position at t=1
        var p1Est = LinFloat64Vector2D.Create(xPoly.GetValue(1.0), yPoly.GetValue(1.0));
        var posResidual = (p1Est - p1).L2Norm();

        // Tangents
        var t0 = LinFloat64Vector2D.Create(xPrime.GetValue(0.0), yPrime.GetValue(0.0));
        var t1 = LinFloat64Vector2D.Create(xPrime.GetValue(1.0), yPrime.GetValue(1.0));
        var tanResidual = Math.Max(
            (t0 - desiredT0).L2Norm(),
            (t1 - desiredT1).L2Norm()
        );

        // Accelerations
        var xPrimeDt = xPrime.Derivative();
        var yPrimeDt = yPrime.Derivative();
        var a0 = LinFloat64Vector2D.Create(xPrimeDt.GetValue(0.0), yPrimeDt.GetValue(0.0));
        var a1 = LinFloat64Vector2D.Create(xPrimeDt.GetValue(1.0), yPrimeDt.GetValue(1.0));
        var accResidual = Math.Max(
            (a0 - desiredA0).L2Norm(),
            (a1 - desiredA1).L2Norm()
        );

        return (posResidual, tanResidual, accResidual);
    }


    
    // =========================================================================================
    // §9. START-DATA C2 REFITTER - RefitEndpointTangentAccelerationTransformGeneralNumerical1
    //     (6 residuals)
    //
    //  The step-2 solver of PhBezierCurve2D.SetStartPoint(point0, point1, tangent0,
    //  acceleration0). Same architecture as §4b, but enforcing ONLY the START tangent
    //  and START acceleration (no T1 / A1 components).
    //
    //  RESIDUAL VECTOR (6 components): [ p1 (2), T0 (2), A0 (2) ].
    //  ENDPOINT TREATMENT: identity (incoming endpoint coefficients kept) - by Lemma 1
    //  the T0 residual is a CONSTANT; the caller's §3 pre-stage has already restored
    //  the start tangent exactly, so that constant is ~0. The start acceleration is
    //  adjustable via the c1 interior coefficients; the end position via everything.
    //
    //  FinalPositionResidual again carries the TOTAL L2 norm of all 6 components.
    //  Stale local comments ("10-vector", "10 x nParams") retained from §4a.
    // =========================================================================================

    /// <summary>
    /// C² refit (start-data variant, distinguished from the §4 family by the trailing
    /// "1" in the name): endpoint coefficients fixed at their incoming values; interior
    /// coefficients adjusted by LM to match the end position, the START tangent
    /// (structural constant, ≈ 0 for pipeline input) and the START acceleration.
    /// </summary>
    /// <param name="generators">Incoming generator data.</param>
    /// <param name="p0">Target start point (integration constant - exact).</param>
    /// <param name="p1">Target end point.</param>
    /// <param name="desiredT0">Desired tangent r'(0).</param>
    /// <param name="desiredA0">Desired start acceleration r''(0) (end data free).</param>
    /// <param name="adjustAllInteriorCoeffs">Effectively ignored (both branches identical).</param>
    /// <param name="endpointTolerance">Convergence threshold on the total residual norm.</param>
    /// <param name="maxRefinementIterations">Outer LM re-run budget (default 8).</param>
    /// <param name="lmMaxIterations">Per-run LM iteration budget (default 500).</param>
    public static RefitResult RefitEndpointTangentAccelerationTransformGeneralNumerical1(
        PhBezierCurve2D.GeneratorData generators,
        LinFloat64Vector2D p0, // target start point (after map)
        LinFloat64Vector2D p1, // target end point (after map)
        LinFloat64Vector2D desiredT0, // desired tangent at t=0 after mapping
        LinFloat64Vector2D desiredA0, // desired acceleration at t=0 after mapping
        bool adjustAllInteriorCoeffs = true,
        double endpointTolerance = 1e-7,
        int maxRefinementIterations = 8,
        int lmMaxIterations = 500
    )
    {
        // compute complex half-rotation/scale factor (applies to z = u + i v)
        // IDENTITY transform: the endpoint pre-images are kept unchanged (the comment
        // above is a copy-paste remnant - no similarity is applied in this method).
        var uGen = generators.U;
        var vGen = generators.V;
        var wGen = generators.W;

        var z0 = GetZ0(uGen, vGen);
        var zN = GetZN(uGen, vGen);
        var z0P = z0;
        var zNP = zN;

        // w endpoints (kept as-is scaled by scale? previous code kept the same)
        var w0P = wGen.Coeffs[0];
        var wNP = wGen.Coeffs[wGen.Degree];

        // Prepare coefficient arrays with fixed endpoints
        var uDegree = uGen.Degree;
        var vDegree = vGen.Degree;
        var wDegree = wGen.Degree;

        var uTarget = new double[uDegree + 1];
        var vTarget = new double[vDegree + 1];
        var wTarget = new double[wDegree + 1];

        uTarget[0] = z0P.Real;
        vTarget[0] = z0P.Imaginary;
        uTarget[uDegree] = zNP.Real;
        vTarget[vDegree] = zNP.Imaginary;

        wTarget[0] = w0P;
        wTarget[wDegree] = wNP;

        // assemble paramIndices like other refitters (interior coefficients)
        var paramIndices = new List<(char poly, int idx)>();
        if (adjustAllInteriorCoeffs)
        {
            for (var i = 1; i <= Math.Max(0, uDegree - 1); i++) paramIndices.Add(('u', i));
            for (var i = 1; i <= Math.Max(0, vDegree - 1); i++) paramIndices.Add(('v', i));
            for (var i = 1; i <= Math.Max(0, wDegree - 1); i++) paramIndices.Add(('w', i));
        }
        else
        {
            // same default behavior (you can refine selection)
            for (var i = 1; i <= Math.Max(0, uDegree - 1); i++) paramIndices.Add(('u', i));
            for (var i = 1; i <= Math.Max(0, vDegree - 1); i++) paramIndices.Add(('v', i));
            for (var i = 1; i <= Math.Max(0, wDegree - 1); i++) paramIndices.Add(('w', i));
        }

        // build initial parameter vector from current interior coefficients
        var initialParams = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(paramIndices.Count);
        for (var p = 0; p < paramIndices.Count; p++)
        {
            var (poly, idx) = paramIndices[p];
            initialParams[p] = poly switch
            {
                'u' => uGen.Coeffs[idx],
                'v' => vGen.Coeffs[idx],
                'w' => wGen.Coeffs[idx],
                _ => throw new InvalidOperationException()
            };
        }

        var current = initialParams.Clone();
        var converged = false;
        var finalRes = double.PositiveInfinity;
        var iterCount = 0;

        // LM outer loop
        // Zero dummy observations (length = residual count 6).
        var xData = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(6); // dummy
        for (iterCount = 1; iterCount <= maxRefinementIterations; iterCount++)
        {
            // objective with numerical jacobian wrapper
            var obj = ObjectiveFunction.NonlinearModel(
                EndpointResidualModel,
                EndpointResidualJacobian,
                xData,
                xData
            );

            var solver = new LevenbergMarquardtMinimizer(
                gradientTolerance: 1e-14,
                functionTolerance: 1e-14,
                maximumIterations: lmMaxIterations
            );

            NonlinearMinimizationResult result;
            try
            {
                result = solver.FindMinimum(obj, current);
            }
            catch
            {
                break;
            }

            current = result.MinimizingPoint.Clone();

            var resVec = EndpointResidualModel(current, xData);
            finalRes = resVec.L2Norm();

            if (finalRes <= endpointTolerance)
            {
                converged = true;
                break;
            }
        }

        // Reconstruct final polynomials
        var uFinalCoeffs = (double[])uTarget.Clone();
        var vFinalCoeffs = (double[])vTarget.Clone();
        var wFinalCoeffs = (double[])wTarget.Clone();

        for (var p = 0; p < paramIndices.Count; p++)
        {
            var (poly, idx) = paramIndices[p];
            var val = current[p];
            switch (poly)
            {
                case 'u': uFinalCoeffs[idx] = val; break;
                case 'v': vFinalCoeffs[idx] = val; break;
                case 'w': wFinalCoeffs[idx] = val; break;
            }
        }

        var uFinal = BernsteinPolynomial.Create(uFinalCoeffs);
        var vFinal = BernsteinPolynomial.Create(vFinalCoeffs);
        var wFinal = BernsteinPolynomial.Create(wFinalCoeffs);

        // FinalPositionResidual = the TOTAL L2 norm of all 6 residual components.
        return new RefitResult
        {
            Generators = new PhBezierCurve2D.GeneratorData()
            {
                U = uFinal,
                V = vFinal,
                W = wFinal,
                P0 = p0,
                S0 = generators.S0
            },
            Converged = converged,
            Iterations = iterCount,
            FinalPositionResidual = finalRes
        };

        // Transform endpoint complex z values using half-rotation-scale
        Complex GetZ0(BernsteinPolynomial u, BernsteinPolynomial v)
            => new Complex(u.Coeffs[0], v.Coeffs[0]);

        Complex GetZN(BernsteinPolynomial u, BernsteinPolynomial v)
            => new Complex(u.Coeffs[u.Degree], v.Coeffs[v.Degree]);

        // -----------------------
        // Local helper models
        // -----------------------
        // Residual model: returns 10-vector      <-- STALE COMMENT: actually 6
        // order: [posDiff.x, posDiff.y,
        //         t0Diff.x, t0Diff.y,
        //         a0Diff.x, a0Diff.y]            <-- no t1/a1 components in this method
        MathNet.Numerics.LinearAlgebra.Vector<double> EndpointResidualModel(MathNet.Numerics.LinearAlgebra.Vector<double> paramVec, MathNet.Numerics.LinearAlgebra.Vector<double> _)
        {
            // Reconstruct full coefficient arrays
            var uCoeffs = (double[])uTarget.Clone();
            var vCoeffs = (double[])vTarget.Clone();
            var wCoeffs = (double[])wTarget.Clone();

            for (var p = 0; p < paramIndices.Count; p++)
            {
                var (poly, idx) = paramIndices[p];
                var val = paramVec[p];
                switch (poly)
                {
                    case 'u': uCoeffs[idx] = val; break;
                    case 'v': vCoeffs[idx] = val; break;
                    case 'w': wCoeffs[idx] = val; break;
                }
            }

            var uNew = BernsteinPolynomial.Create(uCoeffs);
            var vNew = BernsteinPolynomial.Create(vCoeffs);
            var wNew = BernsteinPolynomial.Create(wCoeffs);

            // x', y'
            var xPrime = wNew * (uNew.Square() - vNew.Square());
            var yPrime = (wNew * (uNew * vNew)).Times(2.0);

            // positions: integrate and add p0
            var xPoly = xPrime.Integral().Add(p0.X);
            var yPoly = yPrime.Integral().Add(p0.Y);

            var p1EstX = xPoly.GetValue(1.0);
            var p1EstY = yPoly.GetValue(1.0);

            // tangents: evaluate x', y' at endpoints
            // (only the START tangent is consumed - no t1 components in this model)
            var t0x = xPrime.GetValue(0.0);
            var t0y = yPrime.GetValue(0.0);

            // accelerations: derivatives of x', y' (i.e. x'', y'')
            var xPrimeDt = xPrime.Derivative();
            var yPrimeDt = yPrime.Derivative();

            var a0x = xPrimeDt.GetValue(0.0);
            var a0y = yPrimeDt.GetValue(0.0);

            var r = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(6);

            // position residuals (end point p1)
            r[0] = p1EstX - p1.X;
            r[1] = p1EstY - p1.Y;

            // tangent residuals (we expect tangents to match desiredT0/T1)
            r[2] = t0x - desiredT0.X;
            r[3] = t0y - desiredT0.Y;

            // acceleration residuals
            r[4] = a0x - desiredA0.X;
            r[5] = a0y - desiredA0.Y;

            return r;
        }

        // Numerical Jacobian by finite differences (10 x nParams)   <-- STALE: 6 x n
        Matrix<double> EndpointResidualJacobian(MathNet.Numerics.LinearAlgebra.Vector<double> p, MathNet.Numerics.LinearAlgebra.Vector<double> _)
        {
            const int nResiduals = 6;
            const double eps = 1e-8;
            var nParams = p.Count;
            var jac = Matrix<double>.Build.Dense(nResiduals, nParams);

            var f0 = EndpointResidualModel(p, null);
            for (var j = 0; j < nParams; j++)
            {
                var pPert = p.Clone();
                var dp = Math.Abs(p[j]) * eps + eps;
                pPert[j] += dp;
                var f1 = EndpointResidualModel(pPert, null);

                for (var i = 0; i < nResiduals; i++)
                    jac[i, j] = (f1[i] - f0[i]) / dp;
            }

            return jac;
        }
    }
}