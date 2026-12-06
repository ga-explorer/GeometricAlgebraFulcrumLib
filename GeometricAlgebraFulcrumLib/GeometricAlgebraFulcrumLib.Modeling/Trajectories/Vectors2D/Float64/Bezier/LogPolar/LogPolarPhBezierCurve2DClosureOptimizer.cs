//using GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Bernstein;
//using MathNet.Numerics.LinearAlgebra;
//using MathNet.Numerics.Optimization;
//using System;
//using System.Linq;

//namespace GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier.LogPolar
//{
//    public static class PhBezierLogPolarCurve2DClosureOptimizer
//    {
//        public sealed record Result(
//            BernsteinPolynomial U,
//            BernsteinPolynomial V,
//            BernsteinPolynomial W,
//            double ClosureResidualNorm,
//            int Iterations,
//            ExitCondition ExitCondition,
//            double TargetDeltaA
//        );

//        /// <summary>
//        /// Optimizes a log-polar PH curve to ensure P(0) = P(1) while maintaining C^k continuity.
//        /// P(t) = (exp(L)cos(A), exp(L)sin(A)).
//        /// Enforces Delta L = 0 and Delta A = 2*pi*k.
//        /// </summary>
//        /// <param name="targetWindingNumber">If null, estimated from initial curve.</param>
//        /// <param name="targetLength">Target 'log-length' (length in L-A plane).</param>
//        public static Result Optimize(
//            BernsteinPolynomial u0,
//            BernsteinPolynomial v0,
//            BernsteinPolynomial w0,
//            int k,
//            int? targetWindingNumber = null,
//            double targetLength = 1.0,
//            int maxIterations = 100,
//            double tolerance = 1e-12
//        )
//        {
//            var degree = u0.Degree;

//            // ------------------------------------------------------------
//            // 1. Identify Free Indices
//            // ------------------------------------------------------------
//            var freeAll = BernsteinPolynomial
//                .GetPeriodicFreeCoefficientIndices(degree, k)
//                .ToArray();

//            // Fix v[0] = 0 for stability/redundancy removal
//            var freeV = freeAll.Where(i => i != 0).ToArray();

//            var nu = freeAll.Length;
//            var nv = freeV.Length;
//            var nw = freeAll.Length;
//            var paramCount = nu + nv + nw;

//            // ------------------------------------------------------------
//            // 2. Precompute Effective Basis Functions (ENFORCES C^k CONTINUITY)
//            // ------------------------------------------------------------
//            var uBases = PrecomputeBases(degree, k, freeAll, forceZeroIndex0: false);
//            var vBases = PrecomputeBases(degree, k, freeV, forceZeroIndex0: true);
//            var wBases = PrecomputeBases(degree, k, freeAll, forceZeroIndex0: false);

//            // ------------------------------------------------------------
//            // 3. Initial Parameter Vector & Winding Number
//            // ------------------------------------------------------------
//            var p0 = Vector<double>.Build.Dense(paramCount);
//            CopyParams(u0, freeAll, p0, 0);
//            CopyParams(v0, freeV, p0, nu);
//            CopyParams(w0, freeAll, p0, nu + nv);

//            // Determine target Delta A (Winding Number * 2PI)
//            double targetDeltaA;
//            if (targetWindingNumber.HasValue)
//            {
//                targetDeltaA = targetWindingNumber.Value * 2.0 * Math.PI;
//            }
//            else
//            {
//                // Estimate winding number from initial curve
//                var dA_poly = 2.0 * w0 * u0 * v0;
//                var currentDeltaA = dA_poly.Integral().GetValue(1.0);
//                var winding = (int)Math.Round(currentDeltaA / (2.0 * Math.PI));
//                targetDeltaA = winding * 2.0 * Math.PI;
//            }

//            // ------------------------------------------------------------
//            // 4. Optimization Setup
//            // ------------------------------------------------------------
//            // Model: [Delta L, Delta A - TargetDeltaA] -> Target: [0, 0]
//            var observed = Vector<double>.Build.Dense(2, 0.0);

//            var objective = ObjectiveFunction.NonlinearModel(
//                Model,
//                Jacobian,
//                observed,
//                observed
//            );

//            var solver = new LevenbergMarquardtMinimizer(
//                maximumIterations: maxIterations,
//                gradientTolerance: tolerance,
//                stepTolerance: tolerance,
//                functionTolerance: tolerance
//            );

//            var solution = solver.FindMinimum(objective, p0);

//            // ------------------------------------------------------------
//            // 5. Build Result
//            // ------------------------------------------------------------
//            RebuildFromBases(
//                solution.MinimizingPoint, uBases, vBases, wBases, targetLength,
//                out var uFinal, out var vFinal, out var wFinal, out _
//            );

//            var closureNorm = solution.ModelInfoAtMinimum.ModelValues.L2Norm();

//            return new Result(
//                uFinal,
//                vFinal,
//                wFinal,
//                closureNorm,
//                solution.Iterations,
//                solution.ReasonForExit,
//                targetDeltaA
//            );

//            // ============================================================
//            // Local Functions
//            // ============================================================

//            Vector<double> Model(Vector<double> p, Vector<double> _)
//            {
//                // Ensures C^k continuity via RebuildFromBases
//                RebuildFromBases(p, uBases, vBases, wBases, targetLength,
//                    out var u, 
//                    out var v, 
//                    out var w, 
//                    out var _
//                );

//                // L' = w(u^2 - v^2)
//                // A' = 2wuv
//                var lPrime = w * (u.Square() - v.Square());
//                var aPrime = w * (2.0 * u * v);

//                var deltaL = lPrime.Integral().GetValue(1.0);
//                var deltaA = aPrime.Integral().GetValue(1.0);

//                return Vector<double>.Build.DenseOfArray([
//                    deltaL,                 // Residual 1: Delta L
//                    deltaA - targetDeltaA   // Residual 2: Delta A
//                ]);
//            }

//            Matrix<double> Jacobian(Vector<double> p, Vector<double> _)
//            {
//                // Ensures C^k continuity via Precomputed Bases
//                RebuildFromBases(p, uBases, vBases, wBases, targetLength,
//                    out var u, out var v, out var w, out var lambda);

//                var uSq = u.Square();
//                var vSq = v.Square();
//                var uv2 = 2.0 * u * v;

//                // Final values (already scaled by lambda)
//                var termRawL = (w / lambda) * (uSq - vSq);
//                var termRawA = (w / lambda) * uv2;

//                var valL = lambda * termRawL.Integral().GetValue(1.0);
//                var valA = lambda * termRawA.Integral().GetValue(1.0);

//                // Chain rule factors for constrained length (L is targetLength)
//                var factorL = valL / targetLength;
//                var factorA = valA / targetLength;

//                var J = Matrix<double>.Build.Dense(2, paramCount);
//                var col = 0;

//                // --- u parameters ---
//                var wRaw_2u = (w / lambda) * (2.0 * u);
//                var wRaw_2v = (w / lambda) * (2.0 * v);

//                foreach (var B in uBases)
//                {
//                    var termCommon = (wRaw_2u * B).Integral().GetValue(1.0); // For L_raw' and Len_raw
                    
//                    var gradRawL = termCommon;
//                    var gradRawA = (wRaw_2v * B).Integral().GetValue(1.0);
//                    var gradRawLen = termCommon;

//                    J[0, col] = lambda * (gradRawL - factorL * gradRawLen);
//                    J[1, col] = lambda * (gradRawA - factorA * gradRawLen);
//                    col++;
//                }

//                // --- v parameters ---
//                var wRaw_m2v = (w / lambda) * (-2.0 * v);

//                foreach (var B in vBases)
//                {
//                    var gradRawL = (wRaw_m2v * B).Integral().GetValue(1.0);
//                    var gradRawA = (wRaw_2u * B).Integral().GetValue(1.0);
//                    var gradRawLen = (wRaw_2v * B).Integral().GetValue(1.0);

//                    J[0, col] = lambda * (gradRawL - factorL * gradRawLen);
//                    J[1, col] = lambda * (gradRawA - factorA * gradRawLen);
//                    col++;
//                }

//                // --- w parameters ---
//                var rawPolyL = uSq - vSq;
//                var rawPolyA = uv2;
//                var rawPolyLen = uSq + vSq;

//                foreach (var B in wBases)
//                {
//                    var gradRawL = (B * rawPolyL).Integral().GetValue(1.0);
//                    var gradRawA = (B * rawPolyA).Integral().GetValue(1.0);
//                    var gradRawLen = (B * rawPolyLen).Integral().GetValue(1.0);

//                    J[0, col] = lambda * (gradRawL - factorL * gradRawLen);
//                    J[1, col] = lambda * (gradRawA - factorA * gradRawLen);
//                    col++;
//                }

//                return J;
//            }
//        }

//        // =====================================================================
//        // C^k Continuity Helper Methods
//        // =====================================================================

//        /// <summary>
//        /// Precomputes the effective basis functions that satisfy the C^k periodic constraint
//        /// for a unit perturbation of each free coefficient.
//        /// </summary>
//        private static BernsteinPolynomial[] PrecomputeBases(
//            int degree, int k, int[] freeIndices, bool forceZeroIndex0)
//        {
//            var bases = new BernsteinPolynomial[freeIndices.Length];
//            var unknownStart = degree - k;

//            for (int i = 0; i < freeIndices.Length; i++)
//            {
//                var activeIdx = freeIndices[i];
//                var coeffs = new double[degree + 1];

//                // "One-hot" perturbation of the free parameter
//                coeffs[activeIdx] = 1.0;
//                if (forceZeroIndex0) coeffs[0] = 0.0;

//                // Solve for dependent coefficients to satisfy periodicity
//                BernsteinPolynomial.ComposePeriodicConstraintSystem(
//                    degree, k, coeffs, unknownStart, out var A, out var rhs);

//                var sol = A.Solve(rhs);
//                for (var j = 0; j <= k; j++)
//                    coeffs[unknownStart + j] = sol[j];

//                bases[i] = BernsteinPolynomial.Create(coeffs);
//            }
//            return bases;
//        }

//        /// <summary>
//        /// Rebuilds u, v, w from the parameter vector p using the precomputed C^k bases.
//        /// </summary>
//        private static void RebuildFromBases(
//            Vector<double> p,
//            BernsteinPolynomial[] uBases,
//            BernsteinPolynomial[] vBases,
//            BernsteinPolynomial[] wBases,
//            double targetLength,
//            out BernsteinPolynomial u,
//            out BernsteinPolynomial v,
//            out BernsteinPolynomial w,
//            out double lambda)
//        {
//            // Reconstruct raw polynomials using C^k bases
//            u = LinearCombine(p, 0, uBases);
//            v = LinearCombine(p, uBases.Length, vBases);
//            var wRaw = LinearCombine(p, uBases.Length + vBases.Length, wBases);

//            // Apply arc-length normalization factor lambda
//            var speedRaw = wRaw * (u.Square() + v.Square());
//            var rawLength = speedRaw.Integral().GetValue(1.0);

//            if (rawLength < 1e-14) rawLength = 1e-14;

//            lambda = targetLength / rawLength;
//            w = wRaw * lambda;
//        }

//        /// <summary>
//        /// Computes a linear combination of effective basis polynomials.
//        /// </summary>
//        private static BernsteinPolynomial LinearCombine(
//            Vector<double> p, int offset, BernsteinPolynomial[] bases)
//        {
//            if (bases.Length == 0)
//                return BernsteinPolynomial.Constant(0.0);

//            var acc = BernsteinPolynomial.Constant(0.0).RaiseDegree(bases[0].Degree);
//            for (int i = 0; i < bases.Length; i++)
//            {
//                var val = p[offset + i];
//                if (val != 0)
//                    acc = acc + (bases[i] * val);
//            }
//            return acc;
//        }

//        /// <summary>
//        /// Copies free coefficients from a source polynomial to the parameter vector.
//        /// </summary>
//        private static void CopyParams(BernsteinPolynomial source, int[] freeIndices, Vector<double> dest, int offset)
//        {
//            for (int i = 0; i < freeIndices.Length; i++)
//                dest[offset + i] = source.Coeffs[freeIndices[i]];
//        }
//    }
//}

////using GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Bernstein;
////using MathNet.Numerics.LinearAlgebra;
////using MathNet.Numerics.Optimization;

////namespace GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier.LogPolar;

////public static class PhBezierLogPolarCurve2DClosureOptimizer
////{
////    public sealed record Result(
////        BernsteinPolynomial U,
////        BernsteinPolynomial V,
////        BernsteinPolynomial W,
////        double ClosureResidualNorm,
////        int Iterations,
////        ExitCondition ExitCondition,
////        double TargetDeltaA
////    );

////    /// <summary>
////    /// Optimizes a log-polar PH curve to ensure P(0) = P(1).
////    /// P(t) = (exp(L)cos(A), exp(L)sin(A)).
////    /// Enforces Delta L = 0 and Delta A = 2*pi*k.
////    /// </summary>
////    /// <param name="targetWindingNumber">If null, estimated from initial curve.</param>
////    /// <param name="targetLength">Target 'log-length' (length in L-A plane).</param>
////    public static Result Optimize(
////        BernsteinPolynomial u0,
////        BernsteinPolynomial v0,
////        BernsteinPolynomial w0,
////        int k,
////        int? targetWindingNumber = null,
////        double targetLength = 1.0,
////        int maxIterations = 100,
////        double tolerance = 1e-12
////    )
////    {
////        var degree = u0.Degree;

////        // ------------------------------------------------------------
////        // 1. Identify Free Indices
////        // ------------------------------------------------------------
////        // We assume index 0 of V is fixed to 0 to remove rigid translation in (L,A) space,
////        // which corresponds to a scaling/rotation in physical space.
////        // Actually, in PH curves, fixing v[0] removes integration constant ambiguity? 
////        // No, u, v, w define derivatives. 
////        // Fixing v[0] removes a degree of freedom in the "shape" of the derivative hodograph 
////        // that might be redundant or to stabilize the solver. We keep the pattern.
        
////        var freeAll = BernsteinPolynomial
////            .GetPeriodicFreeCoefficientIndices(degree, k)
////            .ToArray();

////        var freeV = freeAll.Where(i => i != 0).ToArray();

////        var nu = freeAll.Length;
////        var nv = freeV.Length;
////        var nw = freeAll.Length;
////        var paramCount = nu + nv + nw;

////        // ------------------------------------------------------------
////        // 2. Precompute Effective Basis Functions
////        // ------------------------------------------------------------
////        var uBases = PrecomputeBases(degree, k, freeAll, forceZeroIndex0: false);
////        var vBases = PrecomputeBases(degree, k, freeV, forceZeroIndex0: true);
////        var wBases = PrecomputeBases(degree, k, freeAll, forceZeroIndex0: false);

////        // ------------------------------------------------------------
////        // 3. Initial Parameter Vector & Winding Number
////        // ------------------------------------------------------------
////        var p0 = Vector<double>.Build.Dense(paramCount);
////        CopyParams(u0, freeAll, p0, 0);
////        CopyParams(v0, freeV, p0, nu);
////        CopyParams(w0, freeAll, p0, nu + nv);

////        // Determine target Delta A (Winding Number * 2PI)
////        double targetDeltaA;
////        if (targetWindingNumber.HasValue)
////        {
////            targetDeltaA = targetWindingNumber.Value * 2.0 * Math.PI;
////        }
////        else
////        {
////            // Integrate initial guess to find current Delta A
////            var dA_poly = 2.0 * w0 * u0 * v0;
////            var currentDeltaA = dA_poly.Integral().GetValue(1.0);
////            var winding = (int)Math.Round(currentDeltaA / (2.0 * Math.PI));
////            targetDeltaA = winding * 2.0 * Math.PI;
////        }

////        // ------------------------------------------------------------
////        // 4. Optimization Setup
////        // ------------------------------------------------------------
////        // We want Residuals = 0.
////        // R1: Delta L (should be 0)
////        // R2: Delta A - TargetDeltaA (should be 0)
////        var observed = Vector<double>.Build.Dense(2, 0.0);

////        var objective = ObjectiveFunction.NonlinearModel(
////            Model,
////            Jacobian,
////            observed,
////            observed
////        );

////        var solver = new LevenbergMarquardtMinimizer(
////            maximumIterations: maxIterations,
////            gradientTolerance: tolerance,
////            stepTolerance: tolerance,
////            functionTolerance: tolerance
////        );

////        var solution = solver.FindMinimum(objective, p0);

////        // ------------------------------------------------------------
////        // 5. Build Result
////        // ------------------------------------------------------------
////        RebuildFromBases(
////            solution.MinimizingPoint, uBases, vBases, wBases, targetLength,
////            out var uFinal, out var vFinal, out var wFinal, out _
////        );

////        var closureNorm = solution.ModelInfoAtMinimum.ModelValues.L2Norm();

////        return new Result(
////            uFinal,
////            vFinal,
////            wFinal,
////            closureNorm,
////            solution.Iterations,
////            solution.ReasonForExit,
////            targetDeltaA
////        );

////        // ============================================================
////        // Local Functions
////        // ============================================================

////        Vector<double> Model(Vector<double> p, Vector<double> _)
////        {
////            RebuildFromBases(p, uBases, vBases, wBases, targetLength, 
////                out var u, out var v, out var w, out var _);

////            // L' = w(u^2 - v^2)
////            // A' = 2wuv
////            var lPrime = w * (u.Square() - v.Square());
////            var aPrime = w * (2.0 * u * v);

////            var deltaL = lPrime.Integral().GetValue(1.0);
////            var deltaA = aPrime.Integral().GetValue(1.0);

////            return Vector<double>.Build.DenseOfArray([
////                deltaL,                 // Target: 0
////                deltaA - targetDeltaA   // Target: 0
////            ]);
////        }

////        Matrix<double> Jacobian(Vector<double> p, Vector<double> _)
////        {
////            RebuildFromBases(p, uBases, vBases, wBases, targetLength,
////                out var u, out var v, out var w, out var lambda);

////            var uSq = u.Square();
////            var vSq = v.Square();
////            var uv2 = 2.0 * u * v;

////            // Compute RAW integrals (before lambda scaling)
////            // L_raw' = w_raw * (u^2 - v^2)
////            // A_raw' = w_raw * (2uv)
////            // LogLength_raw = Integral( w_raw * (u^2 + v^2) )
            
////            // Note: w = lambda * w_raw
////            // So FinalIntegral = lambda * RawIntegral
            
////            var termRawL = w / lambda * (uSq - vSq);
////            var termRawA = w / lambda * uv2;
            
////            var valL = lambda * termRawL.Integral().GetValue(1.0); // This is Delta L
////            var valA = lambda * termRawA.Integral().GetValue(1.0); // This is Delta A (NOT the residual)

////            // Chain rule factors for constrained length
////            // Grad(ModelVal) = lambda * [ Grad(RawVal) - (FinalVal / TargetLength) * Grad(RawLength) ]
////            // Note: We use FinalVal (valL, valA) here, not the residual (valA - target).
            
////            var factorL = valL / targetLength;
////            var factorA = valA / targetLength;

////            var J = Matrix<double>.Build.Dense(2, paramCount);
////            var col = 0;

////            // --- u parameters ---
////            // d(L_raw')/du = w_raw * 2u
////            // d(A_raw')/du = w_raw * 2v
////            // d(Len_raw)/du = w_raw * 2u (same as L)
            
////            var wRaw_2u = w / lambda * (2.0 * u);
////            var wRaw_2v = w / lambda * (2.0 * v);

////            foreach (var B in uBases)
////            {
////                var termCommon = (wRaw_2u * B).Integral().GetValue(1.0); // Used for L and Len
                
////                var gradRawL = termCommon;
////                var gradRawA = (wRaw_2v * B).Integral().GetValue(1.0);
////                var gradRawLen = termCommon;

////                J[0, col] = lambda * (gradRawL - factorL * gradRawLen);
////                J[1, col] = lambda * (gradRawA - factorA * gradRawLen);
////                col++;
////            }

////            // --- v parameters ---
////            // d(L_raw')/dv = w_raw * (-2v)
////            // d(A_raw')/dv = w_raw * 2u
////            // d(Len_raw)/dv = w_raw * 2v
            
////            var wRaw_m2v = w / lambda * (-2.0 * v);

////            foreach (var B in vBases)
////            {
////                var gradRawL = (wRaw_m2v * B).Integral().GetValue(1.0);
////                var gradRawA = (wRaw_2u * B).Integral().GetValue(1.0);
////                var gradRawLen = (wRaw_2v * B).Integral().GetValue(1.0);

////                J[0, col] = lambda * (gradRawL - factorL * gradRawLen);
////                J[1, col] = lambda * (gradRawA - factorA * gradRawLen);
////                col++;
////            }

////            // --- w parameters ---
////            // d(w_raw)/dp = B
////            // d(L_raw')/dw = B * (u^2 - v^2)
////            // d(A_raw')/dw = B * (2uv)
////            // d(Len_raw)/dw = B * (u^2 + v^2)

////            var rawPolyL = uSq - vSq;
////            var rawPolyA = uv2;
////            var rawPolyLen = uSq + vSq;

////            foreach (var B in wBases)
////            {
////                var gradRawL = (B * rawPolyL).Integral().GetValue(1.0);
////                var gradRawA = (B * rawPolyA).Integral().GetValue(1.0);
////                var gradRawLen = (B * rawPolyLen).Integral().GetValue(1.0);

////                J[0, col] = lambda * (gradRawL - factorL * gradRawLen);
////                J[1, col] = lambda * (gradRawA - factorA * gradRawLen);
////                col++;
////            }

////            return J;
////        }
////    }

////    // =====================================================================
////    // Helper Methods
////    // =====================================================================

////    private static BernsteinPolynomial[] PrecomputeBases(
////        int degree, int k, int[] freeIndices, bool forceZeroIndex0)
////    {
////        var bases = new BernsteinPolynomial[freeIndices.Length];
////        var unknownStart = degree - k;

////        for (int i = 0; i < freeIndices.Length; i++)
////        {
////            var activeIdx = freeIndices[i];
////            var coeffs = new double[degree + 1];
            
////            // "One-hot" perturbation
////            coeffs[activeIdx] = 1.0;
////            if (forceZeroIndex0) coeffs[0] = 0.0;

////            // Solve for dependent coefficients
////            BernsteinPolynomial.ComposePeriodicConstraintSystem(
////                degree, k, coeffs, unknownStart, out var A, out var rhs);
            
////            var sol = A.Solve(rhs);
////            for (var j = 0; j <= k; j++)
////                coeffs[unknownStart + j] = sol[j];

////            bases[i] = BernsteinPolynomial.Create(coeffs);
////        }
////        return bases;
////    }

////    private static void RebuildFromBases(
////        Vector<double> p,
////        BernsteinPolynomial[] uBases,
////        BernsteinPolynomial[] vBases,
////        BernsteinPolynomial[] wBases,
////        double targetLength,
////        out BernsteinPolynomial u,
////        out BernsteinPolynomial v,
////        out BernsteinPolynomial w,
////        out double lambda)
////    {
////        u = LinearCombine(p, 0, uBases);
////        v = LinearCombine(p, uBases.Length, vBases);
////        var wRaw = LinearCombine(p, uBases.Length + vBases.Length, wBases);

////        // Arc-length in (L,A) domain: Integral( w * (u^2 + v^2) )
////        var speedRaw = wRaw * (u.Square() + v.Square());
////        var rawLength = speedRaw.Integral().GetValue(1.0);
        
////        if (rawLength < 1e-14) rawLength = 1e-14;
        
////        lambda = targetLength / rawLength;
////        w = wRaw * lambda;
////    }

////    private static BernsteinPolynomial LinearCombine(
////        Vector<double> p, int offset, BernsteinPolynomial[] bases)
////    {
////        if (bases.Length == 0) 
////            return BernsteinPolynomial.Constant(0.0);

////        var acc = BernsteinPolynomial.Constant(0.0).RaiseDegree(bases[0].Degree);
////        for (int i = 0; i < bases.Length; i++)
////        {
////            var val = p[offset + i];
////            if (val != 0)
////                acc = acc + bases[i] * val;
////        }
////        return acc;
////    }

////    private static void CopyParams(BernsteinPolynomial source, int[] freeIndices, Vector<double> dest, int offset)
////    {
////        for (int i = 0; i < freeIndices.Length; i++)
////            dest[offset + i] = source.Coeffs[freeIndices[i]];
////    }
////}