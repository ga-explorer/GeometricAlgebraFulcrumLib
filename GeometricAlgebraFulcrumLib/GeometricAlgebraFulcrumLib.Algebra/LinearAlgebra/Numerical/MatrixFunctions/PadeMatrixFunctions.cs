using System.Numerics;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

// ReSharper disable InconsistentNaming

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions
{
    using ComplexMatrix = Matrix<Complex>;
    using RealMatrix = Matrix<double>;

    /// <summary>
    /// Matrix exponential, logarithm and square root of real and complex square matrices via Padé approximation.
    /// <list type="bullet">
    /// <item><description>e^A: scaling and squaring with the [m/m] Padé approximant rₘ(A) = Q(A)⁻¹·P(A), m ∈ {3, 5, 7, 9, 13}.</description></item>
    /// <item><description>log(A): inverse scaling and squaring (repeated square roots) followed by a Padé approximant of log(I + X).</description></item>
    /// <item><description>√A: coupled Newton iteration for the square root and its inverse after a 1-norm scaling.</description></item>
    /// </list>
    /// The scalar coefficient tables are computed once (static constructor) and shared by the real and complex code paths.
    /// </summary>
    public static class PadeMatrixFunctions
    {
        /// <summary>
        /// Options controlling Padé degree selection, scaling, convergence and preprocessing.
        /// All settings are shared by the real and complex overloads.
        /// </summary>
        public sealed class PadeConfig
        {
            /// <summary>
            /// Upper bound on the Padé degree m. Only m ∈ {3, 5, 7, 9, 13} have coefficient tables, so the value should be one of those (default 13).
            /// </summary>
            public int MaxDegree { get; set; } = 13;

            /// <summary>
            /// Relative convergence tolerance for the √A Newton iteration: stop once ‖Yₖ₊₁ − Yₖ‖₁ / ‖Yₖ₊₁‖₁ ≤ Tolerance (default 1e-15).
            /// Exp and Log do not consult this value.
            /// </summary>
            public double Tolerance { get; set; } = 1e-15;

            /// <summary>
            /// Threshold intended for the scaling-step selection (default 0).
            /// No algorithm in this class reads this property: degree and scaling are always chosen from the built-in θₘ tables.
            /// </summary>
            public double ScalingThreshold { get; set; } = 0.0;

            /// <summary>
            /// Cap on the number of square roots taken by LogViaPade and on the number of Newton iterations performed by SqrtViaPade (default 100).
            /// </summary>
            public int MaxScalingIterations { get; set; } = 100;

            /// <summary>
            /// Enables the trace shift σ = tr(A)/n for symmetric (real) or Hermitian (complex) input in ExpViaPade, where e^A = e^σ·e^(A − σI) (default false).
            /// Log and Sqrt never apply a shift because log(A − σI) ≠ log(A) − σI in general.
            /// </summary>
            public bool EnablePreprocessing { get; set; } = false;
        }

        /// <summary>
        /// Outcome of a Padé matrix function evaluation: the resulting matrix, the degree and scaling actually used,
        /// a rough error estimate and the number of matrix multiplications performed.
        /// </summary>
        public sealed class PadeResult<T> where T : struct, INumberBase<T>, IAdditionOperators<T, T, T>, IMultiplyOperators<T, T, T>, ISubtractionOperators<T, T, T>
        {
            /// <summary>
            /// The computed matrix function f(A), of the same order as the input.
            /// </summary>
            public required Matrix<T> Result { get; init; }

            /// <summary>
            /// Padé degree m used by Exp and Log; 0 for Sqrt, which uses no Padé approximant.
            /// </summary>
            public int DegreeUsed { get; init; }

            /// <summary>
            /// Exp: s with A ← A/2ˢ followed by s squarings.
            /// Log: number of square roots s, so that log(A) = 2ˢ·log(A^(1/2ˢ)).
            /// Sqrt: number of Newton iterations performed.
            /// </summary>
            public int ScalingParameter { get; init; }

            /// <summary>
            /// Rough backward-error scale ‖A‖₁·ε with ε = 2.22e-16 (machine epsilon); exactly 0 for Sqrt.
            /// </summary>
            public double EstimatedError { get; init; }

            /// <summary>
            /// Matrix multiplications counted: Exp and Log report πₘ + s (for Log this excludes the inversions inside each square root);
            /// Sqrt reports two per Newton iteration (one per inversion).
            /// </summary>
            public int MatrixMultiplications { get; init; }
        }

        /// <summary>
        /// Coefficient tables for eˣ keyed by degree m: P = (p₀, …, pₘ) and Q = (q₀, …, qₘ) of the [m/m] Padé approximant P(x)/Q(x) ≈ eˣ with
        /// pₖ = (m!·(2m − k)!)/((2m)!·k!·(m − k)!) and qₖ = (−1)ᵏ·pₖ. Filled by the static constructor.
        /// </summary>
        private static readonly Dictionary<int, (double[] P, double[] Q)> ExpCoeffs = new();
        
        /// <summary>
        /// Coefficient tables for log(1+x)/x keyed by degree m: P and Q of the [m/m] Padé approximant P(x)/Q(x), where
        /// qⱼ = binom(m, j)·∏ᵢ₌₀..ʲ⁻¹ (m + 1 − i)/(2m + 1 − i) and P(x) is the degree-m truncation of A(x)·Q(x),
        /// A(x) = Σₖ (−1)ᵏ·xᵏ/(k + 1). Filled by the static constructor.
        /// </summary>
        private static readonly Dictionary<int, (double[] P, double[] Q)> LogCoeffs = new();

        /// <summary>
        /// Precomputes the [m/m] Padé coefficient tables for eˣ and log(1+x)/x for every supported degree m ∈ {3, 5, 7, 9, 13}
        /// from exact closed-form formulas (no factorials are formed, no linear systems are solved).
        /// </summary>
        static PadeMatrixFunctions()
        {
            // The only degrees with hand-unrolled evaluators (EvaluatePadeExp) and θₘ entries.
            int[] degrees = [3, 5, 7, 9, 13];
            foreach (int m in degrees)
            {
                // eˣ: the [m/m] Padé approximant is P(x)/Q(x) with
                //   pₖ = (m!·(2m − k)!) / ((2m)!·k!·(m − k)!),   qₖ = (−1)ᵏ·pₖ,   k = 0..m,
                // i.e. Q(x) = P(−x). Computed k by k with ExactExpCoefficient.
                var pExp = new double[m + 1];
                var qExp = new double[m + 1];
                for (int k = 0; k <= m; k++)
                {
                    double c = ExactExpCoefficient(m, k);
                    pExp[k] = c;
                    qExp[k] = (k % 2 == 0) ? c : -c;
                }
                ExpCoeffs[m] = (pExp, qExp);

                // log(1+x)/x: the [m/m] Padé approximant is P(x)/Q(x).
                // 1. Denominator Q(x) = Σⱼ qⱼ·xʲ with qⱼ = binom(m, j)·∏ᵢ₌₀..ʲ⁻¹ (m + 1 − i)/(2m + 1 − i).
                var pLog = new double[m + 1];
                var qLog = new double[m + 1];
                
                for (int j = 0; j <= m; j++)
                {
                    qLog[j] = ExactLogDenominatorCoefficient(m, j);
                }
                
                // 2. Numerator P(x): truncation to degree m of A(x)·Q(x), where the Taylor series of log(1+x)/x is
                //    A(x) = Σₖ (−1)ᵏ·xᵏ/(k + 1), hence pₖ = Σᵢ₌₀..ᵏ a₍ₖ₋ᵢ₎·qᵢ.
                for (int k = 0; k <= m; k++)
                {
                    double sum = 0.0;
                    for (int i = 0; i <= k; i++)
                    {
                        // a₍ₖ₋ᵢ₎ = (−1)⁽ᵏ⁻ⁱ⁾/(k − i + 1): coefficient of x⁽ᵏ⁻ⁱ⁾ in A(x).
                        double a_ki = ((k - i) % 2 == 0 ? 1.0 : -1.0) / (k - i + 1.0);
                        sum += a_ki * qLog[i];
                    }
                    pLog[k] = sum;
                }
                
                LogCoeffs[m] = (pLog, qLog);
            }
        }

        /// <summary>
        /// Computes the exact coefficient qⱼ of the denominator Q(x) = Σⱼ qⱼ·xʲ of the [m/m] Padé approximant of log(1+x)/x:
        /// qⱼ = binom(m, j)·binom(m + 1, j)/binom(2m + 1, j) = binom(m, j)·∏ᵢ₌₀..ʲ⁻¹ (m + 1 − i)/(2m + 1 − i), with q₀ = 1.
        /// The factors are accumulated as running products so that no factorial is formed and nothing overflows.
        /// </summary>
        /// <param name="m">Padé degree.</param>
        /// <param name="j">Coefficient index, 0 ≤ j ≤ m.</param>
        /// <returns>The denominator coefficient qⱼ.</returns>
        private static double ExactLogDenominatorCoefficient(int m, int j)
        {
            if (j == 0) return 1.0;
            
            // Running product, started at 1.
            double result = 1.0;
            
            // binom(m, j) = ∏ᵢ₌₁..ʲ (m − i + 1)/i.
            for (int i = 1; i <= j; i++)
            {
                result = result * (m - i + 1) / i;
            }
            
            // ∏ᵢ₌₀..ʲ⁻¹ (m + 1 − i)/(2m + 1 − i) = (m + 1)!·(2m + 1 − j)! / ((m + 1 − j)!·(2m + 1)!).
            for (int i = 0; i < j; i++)
            {
                result = result * (m + 1 - i) / (2.0 * m + 1.0 - i);
            }
            
            return result;
        }

        /// <summary>
        /// Computes the exact coefficient pₖ of the numerator of the [m/m] Padé approximant P(x)/Q(x) ≈ eˣ:
        /// pₖ = (m!·(2m − k)!) / ((2m)!·k!·(m − k)!), evaluated as [∏ᵢ₌₀..ᵏ⁻¹ 1/(2m − i)]·binom(m, k) so that no factorial is formed and nothing overflows.
        /// p₀ = 1.
        /// </summary>
        /// <param name="m">Padé degree.</param>
        /// <param name="k">Coefficient index, 0 ≤ k ≤ m.</param>
        /// <returns>The numerator coefficient pₖ (the denominator has qₖ = (−1)ᵏ·pₖ).</returns>
        private static double ExactExpCoefficient(int m, int k)
        {
            // (2m − k)!/(2m)! = ∏ᵢ₌₀..ᵏ⁻¹ 1/(2m − i).
            double result = 1.0;
            for (int i = 0; i < k; i++) result /= (2.0 * m - i);
            
            // binom(m, k) = m!/(k!·(m − k)!) = ∏ᵢ₌₁..ᵏ (m − i + 1)/i.
            double binom = 1.0;
            for (int i = 1; i <= k; i++) binom = binom * (m - i + 1) / i;
            
            // pₖ = (2m − k)!/(2m)! · binom(m, k).
            return result * binom;
        }

        /// <summary>
        /// Computes the [m/m] Padé approximant P(x)/Q(x) (Q₀ = 1) of a scalar Taylor series a(x) = Σₙ aₙ·xⁿ.
        /// The denominator coefficients q₁..qₘ solve the m×m Hankel system H·q = −a expressing that the coefficients of
        /// x⁽ᵐ⁺¹⁾..x⁽²ᵐ⁾ in a(x)·Q(x) vanish; the system is solved in the least-squares sense via SVD.
        /// The numerator is then P(x) = truncation of a(x)·Q(x) to degree m.
        /// </summary>
        /// <param name="a">Taylor coefficients a₀, a₁, …; at least 2m + 1 entries are required (indices beyond the array length are treated as 0).</param>
        /// <param name="m">Degree of both the numerator and the denominator polynomial.</param>
        /// <returns>(P, Q) of length m + 1 each, with Q[0] = 1.</returns>
        /// <exception cref="System.IndexOutOfRangeException">When a has fewer than 2m + 1 entries.</exception>
        private static (double[] P, double[] Q) ComputePadeCoefficients(double[] a, int m)
        {
            // Padé condition: coefficients of x⁽ᵐ⁺¹⁾..x⁽²ᵐ⁾ in a(x)·Q(x) vanish, i.e. for n = m + 1 + i, i = 0..m − 1,
            //   Σⱼ₌₀..ᵐ a₍ₙ₋ⱼ₎·qⱼ = 0.  With q₀ = 1 this is the m×m Hankel system H·q = −a with
            //   H[i, j−1] = a[m + 1 + i − j]  and right-hand side −a[m + 1 + i].
            var A = DenseMatrix.Create(m, m, 0.0);
            var b = DenseVector.Create(m, 0.0);
            
            for (int i = 0; i < m; i++)
            {
                // Equation for the coefficient of xⁿ with n = m + 1 + i.
                int eqIdx = m + 1 + i;
                b[i] = -a[eqIdx];
                
                for (int j = 1; j <= m; j++)
                {
                    // H[i, j−1] = a[m + 1 + i − j]; missing Taylor coefficients act as 0.
                    int aIdx = eqIdx - j;
                    if (aIdx >= 0 && aIdx < a.Length)
                    {
                        A[i, j - 1] = a[aIdx];
                    }
                }
            }

            // Minimum-norm least-squares solution of H·q = −a; SVD keeps the solve stable for an ill-conditioned Hankel matrix.
            var qVec = A.Svd().Solve(b);

            // Q(x) = 1 + q₁·x + … + qₘ·xᵐ.
            var Q = new double[m + 1];
            Q[0] = 1.0;
            for (int j = 1; j <= m; j++) Q[j] = qVec[j - 1];

            // P(x) = truncation to degree m of a(x)·Q(x):  pᵢ = Σⱼ₌₀..ⁱ aᵢ₋ⱼ·qⱼ.
            var P = new double[m + 1];
            for (int i = 0; i <= m; i++)
            {
                double sum = 0.0;
                for (int j = 0; j <= i; j++)
                {
                    int aIdx = i - j;
                    if (aIdx >= 0 && aIdx < a.Length)
                    {
                        sum += a[aIdx] * Q[j];
                    }
                }
                P[i] = sum;
            }

            return (P, Q);
        }

        /// <summary>
        /// Computes e^A for a square real matrix by scaling and squaring with a [m/m] Padé approximant:
        /// A ← A/2ˢ, rₘ(A/2ˢ) ≈ e^(A/2ˢ), then s squarings.
        /// </summary>
        /// <param name="matrix">Square real matrix A.</param>
        /// <param name="config">Optional settings; null selects the defaults (MaxDegree 13, no preprocessing).</param>
        /// <returns>e^A together with the degree, scaling parameter s, error estimate and multiplication count.</returns>
        /// <exception cref="ArgumentException">When matrix is not square.</exception>
        /// <exception cref="NotSupportedException">When config.MaxDegree is not one of 3, 5, 7, 9, 13.</exception>
        public static PadeResult<double> ExpViaPade(this RealMatrix matrix, PadeConfig? config = null)
            => ExpImpl(matrix, config);

        /// <summary>
        /// Computes e^A for a square complex matrix by scaling and squaring with a [m/m] Padé approximant:
        /// A ← A/2ˢ, rₘ(A/2ˢ) ≈ e^(A/2ˢ), then s squarings.
        /// </summary>
        /// <param name="matrix">Square complex matrix A.</param>
        /// <param name="config">Optional settings; null selects the defaults (MaxDegree 13, no preprocessing).</param>
        /// <returns>e^A together with the degree, scaling parameter s, error estimate and multiplication count.</returns>
        /// <exception cref="ArgumentException">When matrix is not square.</exception>
        /// <exception cref="NotSupportedException">When config.MaxDegree is not one of 3, 5, 7, 9, 13.</exception>
        public static PadeResult<Complex> ExpViaPade(this ComplexMatrix matrix, PadeConfig? config = null)
            => ExpImpl(matrix, config);

        /// <summary>
        /// Computes log(A) for a square real matrix by inverse scaling and squaring: s square roots until ‖A^(1/2ˢ) − I‖₁ &lt; 0.5,
        /// then log(A) ≈ 2ˢ·log(I + X) with X = A^(1/2ˢ) − I approximated by the Padé formula X·P(X)·Q(X)⁻¹.
        /// Convergence of the square roots requires A to have no real eigenvalues ≤ 0.
        /// </summary>
        /// <param name="matrix">Square real matrix A.</param>
        /// <param name="config">Optional settings; null selects the defaults (MaxDegree 13, no preprocessing).</param>
        /// <returns>log(A) together with the degree, number of square roots s, error estimate and multiplication count.</returns>
        /// <exception cref="ArgumentException">When matrix is not square.</exception>
        /// <exception cref="System.Collections.Generic.KeyNotFoundException">When config.MaxDegree is not one of 3, 5, 7, 9, 13.</exception>
        public static PadeResult<double> LogViaPade(this RealMatrix matrix, PadeConfig? config = null)
            => LogImpl(matrix, config);

        /// <summary>
        /// Computes log(A) for a square complex matrix by inverse scaling and squaring: s square roots until ‖A^(1/2ˢ) − I‖₁ &lt; 0.5,
        /// then log(A) ≈ 2ˢ·log(I + X) with X = A^(1/2ˢ) − I approximated by the Padé formula X·P(X)·Q(X)⁻¹.
        /// </summary>
        /// <param name="matrix">Square complex matrix A.</param>
        /// <param name="config">Optional settings; null selects the defaults (MaxDegree 13, no preprocessing).</param>
        /// <returns>log(A) (principal branch) together with the degree, number of square roots s, error estimate and multiplication count.</returns>
        /// <exception cref="ArgumentException">When matrix is not square.</exception>
        /// <exception cref="System.Collections.Generic.KeyNotFoundException">When config.MaxDegree is not one of 3, 5, 7, 9, 13.</exception>
        public static PadeResult<Complex> LogViaPade(this ComplexMatrix matrix, PadeConfig? config = null)
            => LogImpl(matrix, config);

        /// <summary>
        /// Computes √A (principal square root) for a square real matrix with the coupled Newton iteration
        /// Yₖ₊₁ = ½(Yₖ + Zₖ⁻¹), Zₖ₊₁ = ½(Zₖ + Yₖ⁻¹) started from Y₀ = A/‖A‖₁, Z₀ = I, and a final rescaling by √‖A‖₁.
        /// Convergence requires A to have no real eigenvalues ≤ 0.
        /// </summary>
        /// <param name="matrix">Square real matrix A.</param>
        /// <param name="config">Optional settings; null selects the defaults (MaxDegree 13, no preprocessing).</param>
        /// <returns>√A together with the number of Newton iterations (ScalingParameter) and the multiplication count.</returns>
        /// <exception cref="ArgumentException">When matrix is not square.</exception>
        public static PadeResult<double> SqrtViaPade(this RealMatrix matrix, PadeConfig? config = null)
            => SqrtImpl(matrix, config);

        /// <summary>
        /// Computes √A (principal square root) for a square complex matrix with the coupled Newton iteration
        /// Yₖ₊₁ = ½(Yₖ + Zₖ⁻¹), Zₖ₊₁ = ½(Zₖ + Yₖ⁻¹) started from Y₀ = A/‖A‖₁, Z₀ = I, and a final rescaling by √‖A‖₁.
        /// Convergence requires A to have no eigenvalues on the closed negative real axis.
        /// </summary>
        /// <param name="matrix">Square complex matrix A.</param>
        /// <param name="config">Optional settings; null selects the defaults (MaxDegree 13, no preprocessing).</param>
        /// <returns>√A together with the number of Newton iterations (ScalingParameter) and the multiplication count.</returns>
        /// <exception cref="ArgumentException">When matrix is not square.</exception>
        public static PadeResult<Complex> SqrtViaPade(this ComplexMatrix matrix, PadeConfig? config = null)
            => SqrtImpl(matrix, config);

        /// <summary>
        /// Scaling and squaring for e^A of a real matrix:
        /// e^A = e^σ·(e^((A − σI)/2ˢ))^(2ˢ) with a [m/m] Padé approximant rₘ ≈ e^((A − σI)/2ˢ);
        /// σ is the optional trace shift, s the scaling parameter and m the Padé degree.
        /// </summary>
        /// <param name="matrix">Square real matrix A.</param>
        /// <param name="config">Configuration; null selects the defaults.</param>
        /// <returns>e^A together with degree, s, error estimate and multiplication count πₘ + s.</returns>
        /// <exception cref="ArgumentException">When matrix is not square.</exception>
        /// <exception cref="NotSupportedException">When config.MaxDegree is not one of 3, 5, 7, 9, 13.</exception>
        private static PadeResult<double> ExpImpl(RealMatrix matrix, PadeConfig? config)
        {
            // Default configuration when none is supplied; non-square input is rejected.
            config ??= new PadeConfig();
            ValidateSquare(matrix);

            // Optional preprocessing: for symmetric/Hermitian A shift the trace, σ = tr(A)/n, so that e^A = e^σ·e^(A − σI).
            var (scaled, shift) = Preprocess(matrix, config);
            // ‖A − σI‖₁ is the norm the degree/scaling selection works against.
            double norm1 = scaled.L1Norm();

            // Smallest degree m with ‖A‖₁ ≤ θₘ (Higham thresholds); otherwise m = min(13, MaxDegree) with
            // s = ⌈log₂(‖A‖₁/θₘ)⌉ plus safety squarings for large norms.
            var (degree, s) = SelectParameters(norm1, config, FunctionType.Exp);

            // Scaling: A ← A/2ˢ so that ‖A‖₁ ≤ θₘ (no division when s = 0).
            var A = s > 0 ? scaled / double.Pow(double.CreateChecked(2), double.CreateChecked(s)) : scaled;

            // Padé evaluation rₘ(A) = Q(A)⁻¹·P(A) ≈ e^A for the scaled matrix.
            var R = EvaluatePadeExp(A, degree);

            // Undo the scaling: s squarings R ← R², since (e^(A/2ˢ))^(2ˢ) = e^A exactly for the exponential.
            for (int i = 0; i < s; i++) R *= R;

            // Undo the shift: e^A = e^σ·e^(A − σI).
            if (config.EnablePreprocessing && shift != 0d)
                R *= double.Exp(shift);

            // Cost: πₘ multiplications for the Padé evaluation plus s squarings.
            int mults = PiM(degree) + s;
            // Rough backward-error scale ‖A‖₁·ε with ε = 2.22e-16.
            double err = EstimateError(matrix, R);

            return new PadeResult<double>
            {
                Result = R,
                DegreeUsed = degree,
                ScalingParameter = s,
                EstimatedError = err,
                MatrixMultiplications = mults
            };
        }

        /// <summary>
        /// Scaling and squaring for e^A of a complex matrix:
        /// e^A = e^σ·(e^((A − σI)/2ˢ))^(2ˢ) with a [m/m] Padé approximant rₘ ≈ e^((A − σI)/2ˢ);
        /// σ is the optional trace shift, s the scaling parameter and m the Padé degree.
        /// </summary>
        /// <param name="matrix">Square complex matrix A.</param>
        /// <param name="config">Configuration; null selects the defaults.</param>
        /// <returns>e^A together with degree, s, error estimate and multiplication count πₘ + s.</returns>
        /// <exception cref="ArgumentException">When matrix is not square.</exception>
        /// <exception cref="NotSupportedException">When config.MaxDegree is not one of 3, 5, 7, 9, 13.</exception>
        private static PadeResult<Complex> ExpImpl(ComplexMatrix matrix, PadeConfig? config)
        {
            // Default configuration when none is supplied; non-square input is rejected.
            config ??= new PadeConfig();
            ValidateSquare(matrix);

            // Optional preprocessing: for symmetric/Hermitian A shift the trace, σ = tr(A)/n, so that e^A = e^σ·e^(A − σI).
            var (scaled, shift) = Preprocess(matrix, config);
            // ‖A − σI‖₁ is the norm the degree/scaling selection works against.
            double norm1 = scaled.L1Norm();

            // Smallest degree m with ‖A‖₁ ≤ θₘ (Higham thresholds); otherwise m = min(13, MaxDegree) with
            // s = ⌈log₂(‖A‖₁/θₘ)⌉ plus safety squarings for large norms.
            var (degree, s) = SelectParameters(norm1, config, FunctionType.Exp);

            // Scaling: A ← A/2ˢ so that ‖A‖₁ ≤ θₘ (no division when s = 0).
            var A = s > 0 ? scaled / Complex.Pow(Complex.CreateChecked(2), Complex.CreateChecked(s)) : scaled;

            // Padé evaluation rₘ(A) = Q(A)⁻¹·P(A) ≈ e^A for the scaled matrix.
            var R = EvaluatePadeExp(A, degree);

            // Undo the scaling: s squarings R ← R², since (e^(A/2ˢ))^(2ˢ) = e^A exactly for the exponential.
            for (int i = 0; i < s; i++) R *= R;

            // Undo the shift: e^A = e^σ·e^(A − σI).
            if (config.EnablePreprocessing && shift != Complex.Zero)
                R *= Complex.Exp(shift);

            // Cost: πₘ multiplications for the Padé evaluation plus s squarings.
            int mults = PiM(degree) + s;
            // Rough backward-error scale ‖A‖₁·ε with ε = 2.22e-16.
            double err = EstimateError(matrix, R);

            return new PadeResult<Complex>
            {
                Result = R,
                DegreeUsed = degree,
                ScalingParameter = s,
                EstimatedError = err,
                MatrixMultiplications = mults
            };
        }

        /// <summary>
        /// Inverse scaling and squaring for log(A) of a real matrix:
        /// take s square roots until ‖A^(1/2ˢ) − I‖₁ &lt; 0.5, put X = A^(1/2ˢ) − I, approximate
        /// log(I + X) ≈ X·P(X)·Q(X)⁻¹ with the [m/m] Padé approximant of log(1+x)/x, and scale by 2ˢ.
        /// No trace shift is applied because log(A − σI) ≠ log(A) − σI in general.
        /// </summary>
        /// <param name="matrix">Square real matrix A.</param>
        /// <param name="config">Configuration; null selects the defaults.</param>
        /// <returns>log(A) together with degree, s, error estimate and multiplication count.</returns>
        /// <exception cref="ArgumentException">When matrix is not square.</exception>
        /// <exception cref="System.Collections.Generic.KeyNotFoundException">When config.MaxDegree is not one of 3, 5, 7, 9, 13.</exception>
        private static PadeResult<double> LogImpl(RealMatrix matrix, PadeConfig? config)
        {
            // Default configuration when none is supplied; non-square input is rejected.
            config ??= new PadeConfig();
            ValidateSquare(matrix);

            // Inverse scaling and squaring: no trace shift (see summary); current starts as A and s = 0.
            var current = matrix.Clone();
            int s = 0;
            
            // Loop invariant: current = A^(1/2ˢ). Stop once ‖current − I‖₁ < 0.5, the largest ‖X‖₁ for which
            // the degree-13 log Padé approximant is accepted; MaxScalingIterations bounds the loop.
            while (s < config.MaxScalingIterations)
            {
                var diff = current - RealMatrix.Build.DenseIdentity(current.RowCount);
                if (diff.L1Norm() < 0.5) break;
            // current ← √current = A^(1/2ˢ⁺¹) via the Newton iteration in SqrtImpl.
                current = SqrtImpl(current, config).Result;
                s++;
            }

            // X = A^(1/2ˢ) − I, so log(A^(1/2ˢ)) = log(I + X).
            var X = current - RealMatrix.Build.DenseIdentity(current.RowCount);
            // Degree from ‖X‖₁: thresholds (0.01, 0.05, 0.15, 0.30) select degrees (3, 5, 7, 9), anything larger selects 13.
            var degree = SelectDegree(X.L1Norm(), config, FunctionType.Log);
            // log(I + X) ≈ X·P(X)·Q(X)⁻¹.
            var R = EvaluatePadeLog(X, degree);

            // Undo the square roots: log(A) = 2ˢ·log(A^(1/2ˢ)).
            R *= double.Pow(2.0, s);

            // Cost: πₘ for the Padé evaluation plus s; the inversions inside each square root are not included.
            int mults = PiM(degree) + s;
            // Rough backward-error scale ‖A‖₁·ε with ε = 2.22e-16.
            double err = EstimateError(matrix, R); 

            return new PadeResult<double>
            {
                Result = R,
                DegreeUsed = degree,
                ScalingParameter = s,
                EstimatedError = err,
                MatrixMultiplications = mults
            };
        }

        /// <summary>
        /// Inverse scaling and squaring for log(A) of a complex matrix:
        /// take s square roots until ‖A^(1/2ˢ) − I‖₁ &lt; 0.5, put X = A^(1/2ˢ) − I, approximate
        /// log(I + X) ≈ X·P(X)·Q(X)⁻¹ with the [m/m] Padé approximant of log(1+x)/x, and scale by 2ˢ.
        /// No trace shift is applied because log(A − σI) ≠ log(A) − σI in general.
        /// </summary>
        /// <param name="matrix">Square complex matrix A.</param>
        /// <param name="config">Configuration; null selects the defaults.</param>
        /// <returns>log(A) together with degree, s, error estimate and multiplication count.</returns>
        /// <exception cref="ArgumentException">When matrix is not square.</exception>
        /// <exception cref="System.Collections.Generic.KeyNotFoundException">When config.MaxDegree is not one of 3, 5, 7, 9, 13.</exception>
        private static PadeResult<Complex> LogImpl(ComplexMatrix matrix, PadeConfig? config)
        {
            // Default configuration when none is supplied; non-square input is rejected.
            config ??= new PadeConfig();
            ValidateSquare(matrix);

            // Inverse scaling and squaring: no trace shift (see summary); current starts as A and s = 0.
            var current = matrix.Clone();
            int s = 0;
            
            // Loop invariant: current = A^(1/2ˢ). Stop once ‖current − I‖₁ < 0.5, the largest ‖X‖₁ for which
            // the degree-13 log Padé approximant is accepted; MaxScalingIterations bounds the loop.
            while (s < config.MaxScalingIterations)
            {
                var diff = current - ComplexMatrix.Build.DenseIdentity(current.RowCount);
                if (diff.L1Norm() < 0.5) break;
            // current ← √current = A^(1/2ˢ⁺¹) via the Newton iteration in SqrtImpl.
                current = SqrtImpl(current, config).Result;
                s++;
            }

            // X = A^(1/2ˢ) − I, so log(A^(1/2ˢ)) = log(I + X).
            var X = current - ComplexMatrix.Build.DenseIdentity(current.RowCount);
            // Degree from ‖X‖₁: thresholds (0.01, 0.05, 0.15, 0.30) select degrees (3, 5, 7, 9), anything larger selects 13.
            var degree = SelectDegree(X.L1Norm(), config, FunctionType.Log);
            // log(I + X) ≈ X·P(X)·Q(X)⁻¹.
            var R = EvaluatePadeLog(X, degree);

            // Undo the square roots: log(A) = 2ˢ·log(A^(1/2ˢ)).
            R *= Complex.Pow(2.0, s);

            // Cost: πₘ for the Padé evaluation plus s; the inversions inside each square root are not included.
            int mults = PiM(degree) + s;
            // Rough backward-error scale ‖A‖₁·ε with ε = 2.22e-16.
            double err = EstimateError(matrix, R); 

            return new PadeResult<Complex>
            {
                Result = R,
                DegreeUsed = degree,
                ScalingParameter = s,
                EstimatedError = err,
                MatrixMultiplications = mults
            };
        }

        /// <summary>
        /// Principal square root of a real matrix by the coupled Newton iteration
        /// (Newton–Schulz type, Denman–Beavers form) Yₖ₊₁ = ½(Yₖ + Zₖ⁻¹), Zₖ₊₁ = ½(Zₖ + Yₖ⁻¹),
        /// started from Y₀ = A/‖A‖₁ and Z₀ = I; the iterates converge quadratically to √(A/‖A‖₁) and its inverse,
        /// and the result is rescaled by √‖A‖₁. Convergence requires A to have no real eigenvalues ≤ 0.
        /// DegreeUsed is 0 (no Padé approximant), ScalingParameter is the number of iterations and EstimatedError is 0.
        /// </summary>
        /// <param name="matrix">Square real matrix A.</param>
        /// <param name="config">Configuration; null selects the defaults.</param>
        /// <returns>√A together with the iteration count and the multiplication count (two per iteration).</returns>
        /// <exception cref="ArgumentException">When matrix is not square.</exception>
        private static PadeResult<double> SqrtImpl(RealMatrix matrix, PadeConfig? config)
        {
            // Default configuration when none is supplied; non-square input is rejected.
            config ??= new PadeConfig();
            ValidateSquare(matrix);

            // ‖A‖₁; the zero matrix is its own square root.
            double norm = matrix.L1Norm();
            if (norm == 0.0) 
                return new PadeResult<double> { Result = matrix, DegreeUsed = 0, ScalingParameter = 0, EstimatedError = 0, MatrixMultiplications = 0 };

            int n = matrix.RowCount;

            // Norm scaling: Y₀ = A/‖A‖₁ has eigenvalues inside the unit disk, which is needed for the iteration to converge;
            // the scaling is undone at the end by multiplying with √‖A‖₁ = √scale.
            double scale = norm;
            double sqrtScale = Math.Sqrt(scale);
            // Start values Y₀ = A/‖A‖₁ and Z₀ = I; Zₖ converges to the inverse of Yₖ.
            var Y = matrix / scale;
            var Z = RealMatrix.Build.DenseIdentity(n);

            double tol = config.Tolerance;
            int maxIter = config.MaxScalingIterations; 
            int iter = 0;
            int mults = 0; 

            // Stopping rule: relative change ‖Yₖ₊₁ − Yₖ‖₁/‖Yₖ₊₁‖₁ ≤ Tolerance, or MaxScalingIterations iterations.
            while (iter < maxIter)
            {
            // Coupled Newton iteration: one step, two inversions (counted as two matrix multiplications),
                //   Yₖ₊₁ = ½(Yₖ + Zₖ⁻¹),   Zₖ₊₁ = ½(Zₖ + Yₖ⁻¹).
                var Y_inv = Y.Inverse();
                var Z_inv = Z.Inverse();
                mults += 2; 

                var Y_next = 0.5 * (Y + Z_inv);
                var Z_next = 0.5 * (Z + Y_inv);

            // Relative change of Y between consecutive iterates; 0 when Yₖ₊₁ = 0.
                double yNextNorm = Y_next.L1Norm();
                double diff = yNextNorm > 0 ? (Y_next - Y).L1Norm() / yNextNorm : 0.0;

                Y = Y_next;
                Z = Z_next;
                iter++;

            // Quadratic convergence: accept Yₖ₊₁ once the relative change is within Tolerance.
                if (diff <= tol) 
                    break;
            }

            // Rescale: √(A/‖A‖₁)·√‖A‖₁ = √A.
            Y *= sqrtScale;

            // Result: no Padé degree, iteration count in ScalingParameter, no error estimate.
            return new PadeResult<double>
            {
                Result = Y,
                DegreeUsed = 0,
                ScalingParameter = iter, 
                EstimatedError = 0.0,
                MatrixMultiplications = mults
            };
        }

        /// <summary>
        /// Principal square root of a complex matrix by the coupled Newton iteration
        /// (Newton–Schulz type, Denman–Beavers form) Yₖ₊₁ = ½(Yₖ + Zₖ⁻¹), Zₖ₊₁ = ½(Zₖ + Yₖ⁻¹),
        /// started from Y₀ = A/‖A‖₁ and Z₀ = I; the iterates converge quadratically to √(A/‖A‖₁) and its inverse,
        /// and the result is rescaled by √‖A‖₁. Convergence requires A to have no eigenvalues on the closed negative real axis.
        /// DegreeUsed is 0 (no Padé approximant), ScalingParameter is the number of iterations and EstimatedError is 0.
        /// </summary>
        /// <param name="matrix">Square complex matrix A.</param>
        /// <param name="config">Configuration; null selects the defaults.</param>
        /// <returns>√A together with the iteration count and the multiplication count (two per iteration).</returns>
        /// <exception cref="ArgumentException">When matrix is not square.</exception>
        private static PadeResult<Complex> SqrtImpl(ComplexMatrix matrix, PadeConfig? config)
        {
            // Default configuration when none is supplied; non-square input is rejected.
            config ??= new PadeConfig();
            ValidateSquare(matrix);

            // ‖A‖₁; the zero matrix is its own square root.
            double norm = matrix.L1Norm();
            if (norm == 0.0) 
                return new PadeResult<Complex> { Result = matrix, DegreeUsed = 0, ScalingParameter = 0, EstimatedError = 0, MatrixMultiplications = 0 };

            int n = matrix.RowCount;

            // Norm scaling: Y₀ = A/‖A‖₁ has eigenvalues inside the unit disk, which is needed for the iteration to converge;
            // the scaling is undone at the end by multiplying with √‖A‖₁ = √scale.
            double scale = norm;
            double sqrtScale = Math.Sqrt(scale);
            // Start values Y₀ = A/‖A‖₁ and Z₀ = I; Zₖ converges to the inverse of Yₖ.
            var Y = matrix / Complex.CreateChecked(scale);
            var Z = ComplexMatrix.Build.DenseIdentity(n);

            double tol = config.Tolerance;
            int maxIter = config.MaxScalingIterations; 
            int iter = 0;
            int mults = 0; 

            // Stopping rule: relative change ‖Yₖ₊₁ − Yₖ‖₁/‖Yₖ₊₁‖₁ ≤ Tolerance, or MaxScalingIterations iterations.
            while (iter < maxIter)
            {
            // Coupled Newton iteration: one step, two inversions (counted as two matrix multiplications),
                //   Yₖ₊₁ = ½(Yₖ + Zₖ⁻¹),   Zₖ₊₁ = ½(Zₖ + Yₖ⁻¹).
                var Y_inv = Y.Inverse();
                var Z_inv = Z.Inverse();
                mults += 2; 

                var Y_next = (Y + Z_inv) / Complex.CreateChecked(2.0);
                var Z_next = (Z + Y_inv) / Complex.CreateChecked(2.0);

            // Relative change of Y between consecutive iterates; 0 when Yₖ₊₁ = 0.
                double yNextNorm = Y_next.L1Norm();
                double diff = yNextNorm > 0 ? (Y_next - Y).L1Norm() / yNextNorm : 0.0;

                Y = Y_next;
                Z = Z_next;
                iter++;

            // Quadratic convergence: accept Yₖ₊₁ once the relative change is within Tolerance.
                if (diff <= tol) 
                    break;
            }

            // Rescale: √(A/‖A‖₁)·√‖A‖₁ = √A.
            Y *= Complex.CreateChecked(sqrtScale);

            // Result: no Padé degree, iteration count in ScalingParameter, no error estimate.
            return new PadeResult<Complex>
            {
                Result = Y,
                DegreeUsed = 0,
                ScalingParameter = iter, 
                EstimatedError = 0.0,
                MatrixMultiplications = mults
            };
        }

        /// <summary>
        /// Evaluates the [m/m] Padé approximant rₘ(A) = Q(A)⁻¹·P(A) ≈ e^A using the odd/even split.
        /// Because qₖ = (−1)ᵏ·pₖ, with U = Σ pₖ·Aᵏ over odd k and V = Σ pₖ·Aᵏ over even k we have
        /// P(A) = V + U and Q(A) = V − U, hence rₘ(A) = (V − U)⁻¹·(V + U), which needs a single linear solve.
        /// Powers A², A⁴, A⁶, A⁸ are precomputed; the m = 13 case uses the A⁶-factored form to reduce multiplications.
        /// </summary>
        /// <param name="A">Real matrix (already scaled by the caller).</param>
        /// <param name="m">Padé degree; one of 3, 5, 7, 9, 13.</param>
        /// <returns>rₘ(A) ≈ e^A.</returns>
        /// <exception cref="NotSupportedException">When m is not one of 3, 5, 7, 9, 13.</exception>
        private static RealMatrix EvaluatePadeExp(RealMatrix A, int m)
        {
            // Precomputed coefficient tables pₖ (and qₖ, which the odd/even split makes unnecessary to read).
            var coeffs = ExpCoeffs[m];
            var I = RealMatrix.Build.DenseIdentity(A.RowCount);
            // Even powers A², A⁴, A⁶, A⁸ shared by U and V.
            var A2 = A * A;
            var A4 = A2 * A2;
            var A6 = A4 * A2;
            var A8 = A4 * A4;

            // b = (p₀, …, pₘ) numerator coefficients; c = (q₀, …, qₘ) denominator coefficients (qₖ = (−1)ᵏ·pₖ, unused below).
            var b = coeffs.P;
            var c = coeffs.Q;

            RealMatrix U, V;

            // U collects the odd powers of A, V the even powers, in Horner form over A²;
            // for m = 13 the high-degree block is factored through A⁶ to save multiplications.
            switch (m)
            {
                case 3:
                    U = A * (b[3] * A2 + b[1] * I);
                    V = b[2] * A2 + b[0] * I;
                    break;
                case 5:
                    U = A * (b[5] * A4 + b[3] * A2 + b[1] * I);
                    V = b[4] * A4 + b[2] * A2 + b[0] * I;
                    break;
                case 7:
                    U = A * (b[7] * A6 + b[5] * A4 + b[3] * A2 + b[1] * I);
                    V = b[6] * A6 + b[4] * A4 + b[2] * A2 + b[0] * I;
                    break;
                case 9:
                    U = A * (b[9] * A8 + b[7] * A6 + b[5] * A4 + b[3] * A2 + b[1] * I);
                    V = b[8] * A8 + b[6] * A6 + b[4] * A4 + b[2] * A2 + b[0] * I;
                    break;
                case 13:
                    U = A * (A6 * (b[13] * A6 + b[11] * A4 + b[9] * A2 + b[7] * I)
                           + b[5] * A4 + b[3] * A2 + b[1] * I);
                    V = A6 * (b[12] * A6 + b[10] * A4 + b[8] * A2 + b[6] * I)
                       + b[4] * A4 + b[2] * A2 + b[0] * I;
                    break;
                default:
                    throw new NotSupportedException($"Exp Padé degree {m} not supported.");
            }

            // rₘ(A) = (V − U)⁻¹·(V + U) = Q(A)⁻¹·P(A), obtained as a linear solve with right-hand side V + U.
            return (V - U).Solve(V + U);
        }

        /// <summary>
        /// Evaluates the [m/m] Padé approximant rₘ(A) = Q(A)⁻¹·P(A) ≈ e^A using the odd/even split.
        /// Because qₖ = (−1)ᵏ·pₖ, with U = Σ pₖ·Aᵏ over odd k and V = Σ pₖ·Aᵏ over even k we have
        /// P(A) = V + U and Q(A) = V − U, hence rₘ(A) = (V − U)⁻¹·(V + U), which needs a single linear solve.
        /// Powers A², A⁴, A⁶, A⁸ are precomputed; the m = 13 case uses the A⁶-factored form to reduce multiplications.
        /// </summary>
        /// <param name="A">Complex matrix (already scaled by the caller).</param>
        /// <param name="m">Padé degree; one of 3, 5, 7, 9, 13.</param>
        /// <returns>rₘ(A) ≈ e^A.</returns>
        /// <exception cref="NotSupportedException">When m is not one of 3, 5, 7, 9, 13.</exception>
        private static ComplexMatrix EvaluatePadeExp(ComplexMatrix A, int m)
        {
            // Precomputed coefficient tables pₖ (and qₖ, which the odd/even split makes unnecessary to read).
            var coeffs = ExpCoeffs[m];
            var I = ComplexMatrix.Build.DenseIdentity(A.RowCount);
            // Even powers A², A⁴, A⁶, A⁸ shared by U and V.
            var A2 = A * A;
            var A4 = A2 * A2;
            var A6 = A4 * A2;
            var A8 = A4 * A4;

            // b = (p₀, …, pₘ) numerator coefficients; c = (q₀, …, qₘ) denominator coefficients (qₖ = (−1)ᵏ·pₖ, unused below).
            var b = coeffs.P;
            var c = coeffs.Q;

            ComplexMatrix U, V;

            // U collects the odd powers of A, V the even powers, in Horner form over A²;
            // for m = 13 the high-degree block is factored through A⁶ to save multiplications.
            switch (m)
            {
                case 3:
                    U = A * (b[3] * A2 + b[1] * I);
                    V = b[2] * A2 + b[0] * I;
                    break;
                case 5:
                    U = A * (b[5] * A4 + b[3] * A2 + b[1] * I);
                    V = b[4] * A4 + b[2] * A2 + b[0] * I;
                    break;
                case 7:
                    U = A * (b[7] * A6 + b[5] * A4 + b[3] * A2 + b[1] * I);
                    V = b[6] * A6 + b[4] * A4 + b[2] * A2 + b[0] * I;
                    break;
                case 9:
                    U = A * (b[9] * A8 + b[7] * A6 + b[5] * A4 + b[3] * A2 + b[1] * I);
                    V = b[8] * A8 + b[6] * A6 + b[4] * A4 + b[2] * A2 + b[0] * I;
                    break;
                case 13:
                    U = A * (A6 * (b[13] * A6 + b[11] * A4 + b[9] * A2 + b[7] * I)
                             + b[5] * A4 + b[3] * A2 + b[1] * I);
                    V = A6 * (b[12] * A6 + b[10] * A4 + b[8] * A2 + b[6] * I)
                        + b[4] * A4 + b[2] * A2 + b[0] * I;
                    break;
                default:
                    throw new NotSupportedException($"Exp Padé degree {m} not supported.");
            }

            // rₘ(A) = (V − U)⁻¹·(V + U) = Q(A)⁻¹·P(A), obtained as a linear solve with right-hand side V + U.
            return (V - U).Solve(V + U);
        }

        /// <summary>
        /// Evaluates the [m/m] Padé approximant of log(I + X) for X = A^(1/2ˢ) − I:
        /// log(I + X) ≈ X·P(X)·Q(X)⁻¹, with P(X) = Σᵢ pᵢ·Xⁱ and Q(X) = Σᵢ qᵢ·Xⁱ built from the precomputed powers of X.
        /// P(X) and Q(X) are polynomials in X, so they commute and X·Q(X)⁻¹·P(X) equals X·P(X)·Q(X)⁻¹.
        /// </summary>
        /// <param name="X">Real matrix X = A^(1/2ˢ) − I with ‖X‖₁ &lt; 0.5.</param>
        /// <param name="m">Padé degree; one of 3, 5, 7, 9, 13.</param>
        /// <returns>X·Q(X)⁻¹·P(X) ≈ log(I + X).</returns>
        /// <exception cref="System.Collections.Generic.KeyNotFoundException">When m is not one of 3, 5, 7, 9, 13.</exception>
        private static RealMatrix EvaluatePadeLog(RealMatrix X, int m)
        {
            var coeffs = LogCoeffs[m];
            int n = X.RowCount;
            // Powers I, X, X², …, Xᵐ.
            var XPowers = PrecomputePowers(X, m);

            // Accumulate P(X) and Q(X) coefficient by coefficient (zero coefficients skipped).
            var P = RealMatrix.Build.Dense(n, n);
            var Q = RealMatrix.Build.Dense(n, n);

            for (int i = 0; i <= m; i++)
            {
                if (coeffs.P[i] != 0.0) P += coeffs.P[i] * XPowers[i];
                if (coeffs.Q[i] != 0.0) Q += coeffs.Q[i] * XPowers[i];
            }

            // Q(X)⁻¹·P(X) as a linear solve, then the leading factor X: X·Q(X)⁻¹·P(X) ≈ log(I + X).
            return X * Q.Solve(P);
        }

        /// <summary>
        /// Evaluates the [m/m] Padé approximant of log(I + X) for X = A^(1/2ˢ) − I:
        /// log(I + X) ≈ X·P(X)·Q(X)⁻¹, with P(X) = Σᵢ pᵢ·Xⁱ and Q(X) = Σᵢ qᵢ·Xⁱ built from the precomputed powers of X.
        /// P(X) and Q(X) are polynomials in X, so they commute and X·Q(X)⁻¹·P(X) equals X·P(X)·Q(X)⁻¹.
        /// </summary>
        /// <param name="X">Complex matrix X = A^(1/2ˢ) − I with ‖X‖₁ &lt; 0.5.</param>
        /// <param name="m">Padé degree; one of 3, 5, 7, 9, 13.</param>
        /// <returns>X·Q(X)⁻¹·P(X) ≈ log(I + X).</returns>
        /// <exception cref="System.Collections.Generic.KeyNotFoundException">When m is not one of 3, 5, 7, 9, 13.</exception>
        private static ComplexMatrix EvaluatePadeLog(ComplexMatrix X, int m)
        {
            var coeffs = LogCoeffs[m];
            int n = X.RowCount;
            // Powers I, X, X², …, Xᵐ.
            var XPowers = PrecomputePowers(X, m);

            // Accumulate P(X) and Q(X) coefficient by coefficient (zero coefficients skipped).
            var P = ComplexMatrix.Build.Dense(n, n);
            var Q = ComplexMatrix.Build.Dense(n, n);

            for (int i = 0; i <= m; i++)
            {
                if (coeffs.P[i] != 0.0) P += Complex.CreateChecked(coeffs.P[i]) * XPowers[i];
                if (coeffs.Q[i] != 0.0) Q += Complex.CreateChecked(coeffs.Q[i]) * XPowers[i];
            }

            // Q(X)⁻¹·P(X) as a linear solve, then the leading factor X: X·Q(X)⁻¹·P(X) ≈ log(I + X).
            return X * Q.Solve(P);
        }

        /// <summary>
        /// Returns the matrix powers (I, X, X², …, Xᵐ) using m − 1 matrix multiplications.
        /// </summary>
        /// <param name="X">Real matrix.</param>
        /// <param name="m">Highest power required.</param>
        /// <returns>Array of length m + 1 with result[i] = Xⁱ.</returns>
        private static RealMatrix[] PrecomputePowers(RealMatrix X, int m)
        {
            // powers[i] = Xⁱ = powers[i − 1]·X.
            var powers = new RealMatrix[m + 1];
            powers[0] = RealMatrix.Build.DenseIdentity(X.RowCount);
            if (m >= 1) powers[1] = X;
            for (int i = 2; i <= m; i++) powers[i] = powers[i - 1] * X;
            return powers;
        }

        /// <summary>
        /// Returns the matrix powers (I, X, X², …, Xᵐ) using m − 1 matrix multiplications.
        /// </summary>
        /// <param name="X">Complex matrix.</param>
        /// <param name="m">Highest power required.</param>
        /// <returns>Array of length m + 1 with result[i] = Xⁱ.</returns>
        private static ComplexMatrix[] PrecomputePowers(ComplexMatrix X, int m)
        {
            // powers[i] = Xⁱ = powers[i − 1]·X.
            var powers = new ComplexMatrix[m + 1];
            powers[0] = ComplexMatrix.Build.DenseIdentity(X.RowCount);
            if (m >= 1) powers[1] = X;
            for (int i = 2; i <= m; i++) powers[i] = powers[i - 1] * X;
            return powers;
        }

        /// <summary>
        /// Identifies the matrix function whose degree/scaling rule is being selected.
        /// </summary>
        private enum FunctionType
        {
            /// <summary>e^A, evaluated by scaling and squaring.</summary>
            Exp,

            /// <summary>log(A), evaluated by inverse scaling and squaring.</summary>
            Log,

            /// <summary>√A, evaluated by the coupled Newton iteration (no degree selection).</summary>
            Sqrt
        }

        /// <summary>
        /// Chooses the Padé degree and the scaling parameter s for a matrix with 1-norm norm.
        /// Exp: the smallest m ∈ {3, 5, 7, 9, 13}, m ≤ MaxDegree, with norm ≤ θₘ (Higham thresholds, no scaling);
        /// otherwise m = min(13, MaxDegree) with s from ComputeScaling(norm, θₘ).
        /// Log/Sqrt: the same search over the thresholds (0.01, 0.05, 0.15, 0.30, 0.5) for degrees (3, 5, 7, 9, 13),
        /// always with s = 0, since Log reduces the norm by square roots rather than by scaling.
        /// </summary>
        /// <param name="norm">Matrix 1-norm ‖A‖₁.</param>
        /// <param name="config">Supplies MaxDegree.</param>
        /// <param name="func">Function being evaluated.</param>
        /// <returns>(degree, scaling).</returns>
        private static (int degree, int scaling) SelectParameters(double norm, PadeConfig config, FunctionType func)
        {
            if (func == FunctionType.Exp)
            {
                // Higham θₘ thresholds indexed by degree: θ₃ = 1.5e-2, θ₅ = 2.5e-1, θ₇ = 9.5e-1, θ₉ = 2.8, θ₁₃ = 5.4.
                // ‖A‖₁ ≤ θₘ guarantees backward error of rₘ(A) at the level of the unit roundoff without scaling.
                double[] thetaM = [0, 3.7e-8, 5.3e-4, 1.5e-2, 8.5e-2, 2.5e-1, 5.4e-1, 9.5e-1, 1.5, 2.1, 2.8, 3.6, 4.5, 5.4
                ];
                int[] candidateDegrees = [3, 5, 7, 9, 13];
                // Smallest admissible degree whose θₘ covers norm: no scaling needed.
                foreach (int m in candidateDegrees)
                {
                    if (m > config.MaxDegree) break;
                    if (norm <= thetaM[m])
                        return (m, 0);
                }
                // norm exceeds every admissible θₘ: take the highest admissible degree and scale with s = ⌈log₂(norm/θₘ)⌉ (+ safety).
                int deg = Math.Min(13, config.MaxDegree);
                int s = ComputeScaling(norm, thetaM[deg]);
                return (deg, s);
            }
            else
            {
                // Log/Sqrt branch (LogImpl currently calls SelectDegree directly and SqrtImpl uses no degree):
                // thresholds (0.01, 0.05, 0.15, 0.30, 0.5) for degrees (3, 5, 7, 9, 13).
                int[] candidateDegrees = [3, 5, 7, 9, 13];
                double[] thetaOther = [0.01, 0.05, 0.15, 0.30, 0.5];
                for (int i = 0; i < candidateDegrees.Length; i++)
                {
                    if (candidateDegrees[i] > config.MaxDegree) break;
                    if (norm <= thetaOther[i])
                        return (candidateDegrees[i], 0);
                }
                return (Math.Min(13, config.MaxDegree), 0); 
            }
        }

        /// <summary>
        /// Selects the Padé degree for log(I + X) from ‖X‖₁ using the Log thresholds:
        /// 3 for norm ≤ 0.01, 5 for norm ≤ 0.05, 7 for norm ≤ 0.15, 9 for norm ≤ 0.30, otherwise 13;
        /// every value is capped at min(13, MaxDegree). These are the thresholds of the Log/Sqrt branch of SelectParameters.
        /// The parameter func is accepted for symmetry with SelectParameters but not used.
        /// </summary>
        /// <param name="norm">1-norm ‖X‖₁.</param>
        /// <param name="config">Supplies MaxDegree.</param>
        /// <param name="func">Function being evaluated (unused).</param>
        /// <returns>The Padé degree.</returns>
        private static int SelectDegree(double norm, PadeConfig config, FunctionType func)
        {
            int maxM = Math.Min(13, config.MaxDegree);
            if (norm <= 0.01) return Math.Min(3, maxM);
            if (norm <= 0.05) return Math.Min(5, maxM);
            if (norm <= 0.15) return Math.Min(7, maxM);
            if (norm <= 0.30) return Math.Min(9, maxM);
            return maxM;
        }

        /// <summary>
        /// Smallest scaling parameter s = ⌈log₂(norm/θ)⌉ with norm/2ˢ ≤ θ, with extra safety squarings for large norms
        /// (+2 when norm exceeds 50, +1 when norm exceeds 10) to compensate the rounding introduced by the squaring phase.
        /// </summary>
        /// <param name="norm">Matrix 1-norm.</param>
        /// <param name="theta">Threshold θₘ of the chosen degree.</param>
        /// <returns>max(s, 0).</returns>
        private static int ComputeScaling(double norm, double theta)
        {
            // Already within θ: no scaling.
            if (norm <= theta) return 0;
            // s = ⌈log₂(norm/θ)⌉.
            int s = (int)Math.Ceiling(Math.Log2(norm / theta));
            // Extra safety squarings (+2 for norm > 50, +1 for norm > 10).
            if (norm > 50) s += 2;
            else if (norm > 10) s += 1;
            return Math.Max(s, 0);
        }

        /// <summary>
        /// Number of matrix multiplications needed to evaluate the degree-m Padé approximant rₘ(A) in EvaluatePadeExp
        /// (even powers of A plus the Horner products, excluding the linear solve):
        /// π₃ = 2, π₅ = 3, π₇ = 4, π₉ = 5, π₁₃ = 7.
        /// </summary>
        /// <param name="m">Padé degree.</param>
        /// <returns>πₘ, or 0 for an unsupported degree.</returns>
        private static int PiM(int m) => m switch
        {
            3 => 2,
            5 => 3,
            7 => 4,
            9 => 5,
            13 => 7,
            _ => 0
        };

        /// <summary>
        /// Throws when the matrix is not square.
        /// </summary>
        /// <param name="matrix">Matrix to check.</param>
        /// <exception cref="ArgumentException">When matrix is not square.</exception>
        private static void ValidateSquare(RealMatrix matrix)
        {
            if (!matrix.IsSquare())
                throw new ArgumentException("Matrix must be square.");
        }

        /// <summary>
        /// Throws when the matrix is not square.
        /// </summary>
        /// <param name="matrix">Matrix to check.</param>
        /// <exception cref="ArgumentException">When matrix is not square.</exception>
        private static void ValidateSquare(ComplexMatrix matrix)
        {
            if (!matrix.IsSquare())
                throw new ArgumentException("Matrix must be square.");
        }

        /// <summary>
        /// Trace-shift preprocessing for e^A: for a symmetric matrix returns (A − σI, σ) with σ = tr(A)/n,
        /// which is exact because e^A = e^σ·e^(A − σI) and lowers ‖A‖₁ (hence s) when the eigenvalues lie away from 0.
        /// When preprocessing is disabled or A is not symmetric, returns (A, 0); the input is never modified.
        /// </summary>
        /// <param name="matrix">Square real matrix A.</param>
        /// <param name="config">Supplies EnablePreprocessing.</param>
        /// <returns>(A − σI, σ) for symmetric A, otherwise (A, 0).</returns>
        private static (RealMatrix matrix, double shift) Preprocess(RealMatrix matrix, PadeConfig config)
        {
            // Preprocessing disabled: pass a copy through unchanged with σ = 0.
            if (!config.EnablePreprocessing)
                return (matrix.Clone(), 0d);

            var n = matrix.RowCount;
            
            // Symmetry test: every entry of the lower triangle must match its transpose within the absolute tolerance 1e-12.
            bool symmetric = true;
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j <= i; j++)
                {
                    if (Math.Abs(matrix[i, j] - matrix[j, i]) > 1e-12)
                    {
                        symmetric = false;
                        break;
                    }
                }
                if (!symmetric) break;
            }

            // Not symmetric: no shift (the shift is applied to symmetric inputs only, whose real eigenvalues are centred by it).
            if (!symmetric)
                return (matrix.Clone(), 0d);

            // σ = tr(A)/n (mean eigenvalue), then A − σI on a copy.
            double trace = 0d;
            for (int i = 0; i < n; i++) trace += matrix[i, i];
            double shift = trace / n;
            
            var result = matrix.Clone();
            for (int i = 0; i < n; i++) result[i, i] -= shift;
            
            return (result, shift);
        }

        /// <summary>
        /// Trace-shift preprocessing for e^A: for a Hermitian matrix returns (A − σI, σ) with σ = tr(A)/n,
        /// which is exact because e^A = e^σ·e^(A − σI) and lowers ‖A‖₁ (hence s) when the eigenvalues lie away from 0.
        /// When preprocessing is disabled or A is not Hermitian, returns (A, 0); the input is never modified.
        /// </summary>
        /// <param name="matrix">Square complex matrix A.</param>
        /// <param name="config">Supplies EnablePreprocessing.</param>
        /// <returns>(A − σI, σ) for Hermitian A, otherwise (A, 0).</returns>
        private static (ComplexMatrix matrix, Complex shift) Preprocess(ComplexMatrix matrix, PadeConfig config)
        {
            // Preprocessing disabled: pass a copy through unchanged with σ = 0.
            if (!config.EnablePreprocessing)
                return (matrix.Clone(), Complex.Zero);

            var n = matrix.RowCount;
            
            // Hermitian test: |A[i,j] − conj(A[j,i])| must not exceed the absolute tolerance 1e-12 in the lower triangle.
            bool hermitian = true;
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j <= i; j++)
                {
                    if (Complex.Abs(matrix[i, j] - Complex.Conjugate(matrix[j, i])) > 1e-12)
                    {
                        hermitian = false;
                        break;
                    }
                }
                if (!hermitian) break;
            }

            // Not Hermitian: no shift.
            if (!hermitian)
                return (matrix.Clone(), Complex.Zero);

            // σ = tr(A)/n, then A − σI on a copy.
            Complex trace = Complex.Zero;
            for (int i = 0; i < n; i++) trace += matrix[i, i];
            Complex shift = trace / Complex.CreateChecked(n);
            
            var result = matrix.Clone();
            for (int i = 0; i < n; i++) result[i, i] -= shift;
            
            return (result, shift);
        }

        /// <summary>
        /// Rough backward-error estimate ‖A‖₁·ε with ε = 2.22e-16 (machine epsilon of double).
        /// The computed result is not used; the value only indicates the magnitude at which rounding effects are expected.
        /// </summary>
        /// <param name="orig">The input real matrix A.</param>
        /// <param name="result">The computed matrix (unused).</param>
        /// <returns>‖A‖₁·ε.</returns>
        private static double EstimateError(RealMatrix orig, RealMatrix result)
        {
            // ε = 2⁻⁵² ≈ 2.22e-16.
            double normA = orig.L1Norm();
            double eps = 2.22e-16;
            return normA * eps;
        }

        /// <summary>
        /// Rough backward-error estimate ‖A‖₁·ε with ε = 2.22e-16 (machine epsilon of double).
        /// The computed result is not used; the value only indicates the magnitude at which rounding effects are expected.
        /// </summary>
        /// <param name="orig">The input complex matrix A.</param>
        /// <param name="result">The computed matrix (unused).</param>
        /// <returns>‖A‖₁·ε.</returns>
        private static double EstimateError(ComplexMatrix orig, ComplexMatrix result)
        {
            // ε = 2⁻⁵² ≈ 2.22e-16.
            double normA = orig.L1Norm();
            double eps = 2.22e-16;
            return normA * eps;
        }

    }
}