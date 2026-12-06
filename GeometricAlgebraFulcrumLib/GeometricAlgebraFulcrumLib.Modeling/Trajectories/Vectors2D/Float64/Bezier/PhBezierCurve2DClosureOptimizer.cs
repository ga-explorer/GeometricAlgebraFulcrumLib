using GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Bernstein;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.Optimization;

namespace GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier;

public static class PhBezierCurve2DClosureOptimizer
{
    public sealed record Result(
        BernsteinPolynomial U,
        BernsteinPolynomial V,
        BernsteinPolynomial W,
        double ClosureResidualNorm,
        int Iterations,
        ExitCondition ExitCondition
    );

    public static Result Optimize(
        BernsteinPolynomial u0,
        BernsteinPolynomial v0,
        BernsteinPolynomial w0,
        int k,
        double targetLength = 1.0,
        int maxIterations = 100,
        double tolerance = 1e-12
    )
    {
        var degree = u0.Degree;

        // ------------------------------------------------------------
        // 1. Identify Free Indices
        // ------------------------------------------------------------
        var freeAll = BernsteinPolynomial
            .GetPeriodicFreeCoefficientIndices(degree, k)
            .ToArray();

        // For V, we fix v[0]=0 to remove rigid body rotation/translation ambiguity
        // (This assumes the shape can be rotated to satisfy v(0)=0)
        var freeV = freeAll.Where(i => i != 0).ToArray();

        var nu = freeAll.Length;
        var nv = freeV.Length;
        var nw = freeAll.Length;
        var paramCount = nu + nv + nw;

        // ------------------------------------------------------------
        // 2. Precompute Effective Basis Functions
        //    (These account for the 'tail' changes required by periodicity)
        // ------------------------------------------------------------
        var uBases = PrecomputeBases(degree, k, freeAll, forceZeroIndex0: false);
        var vBases = PrecomputeBases(degree, k, freeV, forceZeroIndex0: true);
        var wBases = PrecomputeBases(degree, k, freeAll, forceZeroIndex0: false); // Same structure as U

        // ------------------------------------------------------------
        // 3. Initial Parameter Vector
        // ------------------------------------------------------------
        var p0 = Vector<double>.Build.Dense(paramCount);
        // We project the initial guess onto the basis parameters
        // (Simple extraction works because free coefficients are direct copies)
        CopyParams(u0, freeAll, p0, 0);
        CopyParams(v0, freeV, p0, nu);
        CopyParams(w0, freeAll, p0, nu + nv);

        // ------------------------------------------------------------
        // 4. Optimization Setup
        // ------------------------------------------------------------
        var observedX = Vector<double>.Build.Dense(2, 0.0); // Target: Residuals = 0
        var observedY = Vector<double>.Build.Dense(2, 0.0);

        var objective = ObjectiveFunction.NonlinearModel(
            Model,
            Jacobian,
            observedX,
            observedY
        );

        var solver = new LevenbergMarquardtMinimizer(
            maximumIterations: maxIterations,
            gradientTolerance: tolerance,
            stepTolerance: tolerance,
            functionTolerance: tolerance
        );

        var solution = solver.FindMinimum(objective, p0);

        // ------------------------------------------------------------
        // 5. Build Result
        // ------------------------------------------------------------
        RebuildFromBases(
            solution.MinimizingPoint, uBases, vBases, wBases, targetLength,
            out var uFinal, out var vFinal, out var wFinal, out _
        );

        var closureNorm = solution.ModelInfoAtMinimum.ModelValues.L2Norm();

        return new Result(
            uFinal,
            vFinal,
            wFinal,
            closureNorm,
            solution.Iterations,
            solution.ReasonForExit
        );

        // ============================================================
        // Local Functions
        // ============================================================

        Vector<double> Model(Vector<double> p, Vector<double> _)
        {
            RebuildFromBases(
                p, uBases, vBases, wBases, targetLength, 
                out var u, 
                out var v, 
                out var w, 
                out var _
            );

            var xPrime = w * (u.Square() - v.Square());
            var yPrime = w * (2.0 * u * v);

            return Vector<double>.Build.DenseOfArray([
                xPrime.Integral().GetValue(1.0),
                yPrime.Integral().GetValue(1.0)
            ]);
        }

        Matrix<double> Jacobian(Vector<double> p, Vector<double> _)
        {
            RebuildFromBases(p, uBases, vBases, wBases, targetLength,
                out var u, out var v, out var w, out var lambda);

            // Current state
            var uSq = u.Square();
            var vSq = v.Square();
            var uv2 = 2.0 * u * v;
            
            // Derivatives of raw components w.r.t basis functions
            // x'_raw = w_raw * (u^2 - v^2)
            // L_raw  = integral( w_raw * (u^2 + v^2) )
            
            // Factor for arc-length constraint chain rule:
            // Grad(Residual) = lambda * [ Grad(R_raw) - (R / L_target) * Grad(L_raw) ]
            var xRes = (w * (uSq - vSq)).Integral().GetValue(1.0);
            var yRes = (w * uv2).Integral().GetValue(1.0);
            
            var factorX = xRes / targetLength;
            var factorY = yRes / targetLength;

            var J = Matrix<double>.Build.Dense(2, paramCount);
            var col = 0;

            // --- u parameters ---
            // d(u)/dp = uBases[i]
            // d(x'_raw)/du = w_raw * 2u * B_i
            // d(L_raw)/du  = w_raw * 2u * B_i
            var wRaw_2u = (w / lambda) * (2.0 * u); 

            foreach (var B in uBases)
            {
                var termCommon = (wRaw_2u * B).Integral().GetValue(1.0);
                
                // Scale by lambda for final gradient
                var termX = lambda * termCommon;
                var termY = lambda * ( (w / lambda) * (2.0 * v) * B ).Integral().GetValue(1.0);
                var termL = lambda * termCommon; // L_raw deriv is same form as x_raw deriv for u

                J[0, col] = termX - factorX * termL;
                J[1, col] = termY - factorY * termL;
                col++;
            }

            // --- v parameters ---
            // d(v)/dp = vBases[i]
            var wRaw_2v = (w / lambda) * (2.0 * v);
            var wRaw_m2v = (w / lambda) * (-2.0 * v); // for x'

            foreach (var B in vBases)
            {
                var termX = lambda * (wRaw_m2v * B).Integral().GetValue(1.0);
                var termY = lambda * ( (w / lambda) * (2.0 * u) * B ).Integral().GetValue(1.0);
                var termL = lambda * (wRaw_2v * B).Integral().GetValue(1.0);

                J[0, col] = termX - factorX * termL;
                J[1, col] = termY - factorY * termL;
                col++;
            }

            // --- w parameters ---
            // d(w_raw)/dp = wBases[i]
            var rawTermX = uSq - vSq;
            var rawTermY = uv2;
            var rawTermL = uSq + vSq;

            foreach (var B in wBases)
            {
                var termX = lambda * (B * rawTermX).Integral().GetValue(1.0);
                var termY = lambda * (B * rawTermY).Integral().GetValue(1.0);
                var termL = lambda * (B * rawTermL).Integral().GetValue(1.0);

                J[0, col] = termX - factorX * termL;
                J[1, col] = termY - factorY * termL;
                col++;
            }

            return J;
        }
    }

    // =====================================================================
    // Helper Methods
    // =====================================================================

    private static BernsteinPolynomial[] PrecomputeBases(
        int degree, int k, int[] freeIndices, bool forceZeroIndex0)
    {
        var bases = new BernsteinPolynomial[freeIndices.Length];
        var unknownStart = degree - k;

        for (var i = 0; i < freeIndices.Length; i++)
        {
            var activeIdx = freeIndices[i];
            var coeffs = new double[degree + 1];
            
            // "One-hot" vector for the free parameter
            coeffs[activeIdx] = 1.0;
            if (forceZeroIndex0) coeffs[0] = 0.0;

            // Solve for dependent coefficients to satisfy periodicity
            BernsteinPolynomial.ComposePeriodicConstraintSystem(
                degree, k, coeffs, unknownStart, out var A, out var rhs);
            
            var sol = A.Solve(rhs);
            for (var j = 0; j <= k; j++)
                coeffs[unknownStart + j] = sol[j];

            bases[i] = BernsteinPolynomial.Create(coeffs);
        }
        return bases;
    }

    private static void RebuildFromBases(
        Vector<double> p,
        BernsteinPolynomial[] uBases,
        BernsteinPolynomial[] vBases,
        BernsteinPolynomial[] wBases,
        double targetLength,
        out BernsteinPolynomial u,
        out BernsteinPolynomial v,
        out BernsteinPolynomial w,
        out double lambda)
    {
        // Linear combination of basis polynomials
        // u = sum( p[i] * uBase[i] )
        u = LinearCombine(p, 0, uBases);
        v = LinearCombine(p, uBases.Length, vBases);
        var wRaw = LinearCombine(p, uBases.Length + vBases.Length, wBases);

        // Arc-length normalization
        var speedRaw = wRaw * (u.Square() + v.Square());
        var rawLength = speedRaw.Integral().GetValue(1.0);
        
        if (rawLength < 1e-14) rawLength = 1e-14;
        
        lambda = targetLength / rawLength;
        w = wRaw * lambda;
    }

    private static BernsteinPolynomial LinearCombine(
        Vector<double> p, int offset, BernsteinPolynomial[] bases)
    {
        // Start with zero polynomial
        var acc = BernsteinPolynomial.Constant(0.0).RaiseDegree(bases[0].Degree);
        
        for (var i = 0; i < bases.Length; i++)
        {
            var val = p[offset + i];
            if (val != 0)
                acc = acc + (bases[i] * val);
        }
        return acc;
    }

    private static void CopyParams(BernsteinPolynomial source, int[] freeIndices, Vector<double> dest, int offset)
    {
        for (var i = 0; i < freeIndices.Length; i++)
            dest[offset + i] = source.Coeffs[freeIndices[i]];
    }
}
