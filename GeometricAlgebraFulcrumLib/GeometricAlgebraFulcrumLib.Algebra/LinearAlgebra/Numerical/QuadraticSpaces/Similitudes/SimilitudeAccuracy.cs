using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes
{
    /// <summary>
    /// Error-free transforms (EFTs) and compensated summation primitives for the similitude and bivector kernels.
    /// They recover close to full double-precision accuracy in dot products, reflection chains, and bivector updates,
    /// by carrying the rounding error of each floating-point operation in a separate term.
    /// Requires <see cref="Math.FusedMultiplyAdd(double, double, double)"/> (.NET 6 or later).
    /// </summary>
    internal static class SimilitudeAccuracy
    {
        /// <summary>
        /// The largest number of doubles for which temporary buffers are stack-allocated. Larger buffers go on the heap.
        /// </summary>
        internal const int MaxStackallocDoubles = 512;

        /// <summary>
        /// Knuth's error-free addition. Returns (s, e) with s = fl(a + b) and e the exact rounding error, so that
        /// a + b = s + e holds exactly in real arithmetic, for finite inputs that do not overflow. No ordering of
        /// the operands is required, and no FMA is used.
        /// </summary>
        /// <param name="a">The first summand.</param>
        /// <param name="b">The second summand.</param>
        /// <returns>The rounded sum s and the rounding error e.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static (double s, double e) TwoSum(double a, double b)
        {
            // Rounded sum s = fl(a + b).
            var s  = a + b;

            // bv is the part of s that comes from b; (s − bv) is the part that comes from a.
            var bv = s - a;

            // The error e is the rounding error of a plus the rounding error of b.
            var e  = (a - (s - bv)) + (b - bv);
            return (s, e);
        }

        /// <summary>
        /// Dekker's error-free multiplication, in its fused multiply-add form. Returns (p, e) with p = fl(a·b) and
        /// e = a·b − p exactly, so that a·b = p + e holds exactly in real arithmetic, barring underflow.
        /// </summary>
        /// <param name="a">The first factor.</param>
        /// <param name="b">The second factor.</param>
        /// <returns>The rounded product p and the rounding error e.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static (double p, double e) TwoProduct(double a, double b)
        {
            // Rounded product p = fl(a·b).
            var p = a * b;

            // The fused operation computes a·b − p with a single rounding, which gives the exact error e.
            var e = Math.FusedMultiplyAdd(a, b, -p);
            return (p, e);
        }

        /// <summary>
        /// Compensated dot product Σ aᵢ·bᵢ, following Ogita, Rump and Oishi's Dot2 algorithm. The result is as accurate
        /// as a dot product evaluated in twice the working precision.
        /// </summary>
        /// <param name="a">The first vector.</param>
        /// <param name="b">The second vector, of the same length.</param>
        /// <returns>The dot product, with compensation for rounding.</returns>
        public static double CompensatedDot(ReadOnlySpan<double> a, ReadOnlySpan<double> b)
        {
            var sum = 0.0;
            var comp = 0.0;

            // Each product is split exactly into p and pe, and each partial sum into s and se. Both error terms
            // are accumulated in comp, which is added back at the end.
            for (var i = 0; i < a.Length; i++)
            {
                var (p, pe) = TwoProduct(a[i], b[i]);
                var (s, se) = TwoSum(sum, p);
                sum = s;
                comp += pe + se;
            }

            return sum + comp;
        }

        /// <summary>
        /// Compensated dot product of two sub-arrays, Σ a[aOff+i]·b[bOff+i] for i from 0 to n−1. It gives the same result
        /// bit for bit as the span overload.
        /// </summary>
        /// <param name="a">The first array.</param>
        /// <param name="aOff">Offset of the first element within <paramref name="a"/>.</param>
        /// <param name="b">The second array.</param>
        /// <param name="bOff">Offset of the first element within <paramref name="b"/>.</param>
        /// <param name="n">The number of terms.</param>
        public static double CompensatedDot(double[] a, int aOff, double[] b, int bOff, int n)
            => CompensatedDot(a.AsSpan(aOff, n), b.AsSpan(bOff, n));

        /// <summary>
        /// Applies the versor V = R₀R₁⋯R_{k−1} to the vector x in place, multiplied by the scale. The reflections are
        /// applied in the order R_{k−1} first and R₀ last. Each reflection is Rᵣx = x − 2·⟨x, nᵣ⟩/⟨nᵣ, nᵣ⟩·nᵣ, where
        /// ⟨x, nᵣ⟩ = xᵀ·coNormalᵣ and coNormalᵣ = M·nᵣ. The normals and co-normals are column-major n×k arrays.
        /// The rounding error of each update is carried in <paramref name="err"/> and added back before the next dot
        /// product. A reflection is skipped only when its compensated dot product is exactly zero.
        /// </summary>
        /// <param name="x">The vector, updated in place.</param>
        /// <param name="err">Scratch buffer of the same length as x, used to carry rounding errors.</param>
        /// <param name="normals">The reflection normals nᵣ, column-major.</param>
        /// <param name="coNormals">The co-normals M·nᵣ, column-major.</param>
        /// <param name="normsSq">The squared norms ⟨nᵣ, nᵣ⟩.</param>
        /// <param name="scale">The overall scale factor s.</param>
        public static void ApplyVersorInPlace(
            Span<double> x,
            Span<double> err,
            ReadOnlySpan<double> normals,
            ReadOnlySpan<double> coNormals,
            ReadOnlySpan<double> normsSq,
            double scale)
        {
            var dim = x.Length;
            err.Clear();

            // Process the reflections from the last to the first, so that R_{k−1} acts first.
            for (var r = normsSq.Length - 1; r >= 0; r--)
            {
                var offset = r * dim;

                // Fold the carried rounding errors back into x before forming the next dot product.
                for (var j = 0; j < dim; j++)
                {
                    x[j] += err[j];
                    err[j] = 0.0;
                }

                // ⟨x, nᵣ⟩ = xᵀ·(M·nᵣ), evaluated with compensation. A zero value means the reflection does nothing.
                var dot = CompensatedDot(x, coNormals.Slice(offset, dim));
                if (dot == 0.0)
                    continue;

                // Coefficient τ = −2⟨x, nᵣ⟩/⟨nᵣ, nᵣ⟩, then x ← x + τ·nᵣ. The product and sum errors go into err.
                var tau = -2.0 * dot / normsSq[r];
                var normal = normals.Slice(offset, dim);

                for (var j = 0; j < dim; j++)
                {
                    var (p, pe) = TwoProduct(tau, normal[j]);
                    var (s, se) = TwoSum(x[j], p);
                    x[j] = s;
                    err[j] += pe + se;
                }
            }

            // Apply the scale and add the remaining rounding errors. The scale is skipped when it equals one.
            if (!scale.IsOne())
            {
                for (var j = 0; j < dim; j++)
                    x[j] = (x[j] + err[j]) * scale;
            }
            else
            {
                for (var j = 0; j < dim; j++)
                    x[j] += err[j];
            }
        }

        /// <summary>
        /// Makes a dense column-major square matrix exactly skew-symmetric in place. The diagonal is set to zero, and
        /// each pair (i, j) with i &lt; j is replaced by its average (Cᵢⱼ − Cⱼᵢ)/2, with the mirror entry set to its negative.
        /// </summary>
        /// <param name="values">The column-major matrix entries, modified in place.</param>
        /// <param name="dim">The matrix dimension.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void EnforceSkewSymmetry(double[] values, int dim)
        {
            for (var j = 0; j < dim; j++)
            {
                values[j * dim + j] = 0.0;
                for (var i = 0; i < j; i++)
                {
                    var avg = 0.5 * (values[j * dim + i] - values[i * dim + j]);
                    values[j * dim + i] = avg;
                    values[i * dim + j] = -avg;
                }
            }
        }

        /// <summary>
        /// Neumaier's improved Kahan summation: adds one value x to a running compensated sum. The pair (sum, c) holds
        /// the rounded running sum and the accumulated rounding compensation. The final value sum + c has error of order
        /// n·ε, against order n²·ε for naïve accumulation, where ε is the machine epsilon.
        /// </summary>
        /// <param name="sum">The running rounded sum, updated in place.</param>
        /// <param name="c">The accumulated compensation, updated in place.</param>
        /// <param name="x">The value to add.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void NeumaierAdd(ref double sum, ref double c, double x)
        {
            // Rounded sum t = fl(sum + x).
            var t = sum + x;

            // The rounding error of the addition is added to c. The branch subtracts the smaller operand from the larger,
            // which keeps the error term exact. The two branches give the same error term, and only the subtraction order differs.
            c += Math.Abs(sum) >= Math.Abs(x)
                ? (sum - t) + x
                : (x  - t) + sum;

            // Store the new running sum.
            sum = t;
        }

        /// <summary>
        /// Maps a bivector coefficient matrix by a similitude, in place: B ← s²·V·B·Vᵀ, where V is the versor
        /// R₀⋯R_{k−1} acting with the last reflection applied first. For each reflection, with p = C·(M·n) and
        /// c = −2/⟨n,n⟩, the update is C ← C + c·(p·nᵀ − n·pᵀ), which equals R·C·Rᵀ with R = I − 2n·nᵀM/⟨n,n⟩.
        /// The product p is accumulated with compensation. Only the strict upper triangle is updated and then mirrored,
        /// so the result stays exactly skew-symmetric and the update costs half as many operations.
        /// </summary>
        /// <param name="bValues">The bivector coefficients, column-major dim×dim, updated in place.</param>
        /// <param name="dim">The space dimension.</param>
        /// <param name="normals">The reflection normals, column-major.</param>
        /// <param name="coNormals">The co-normals M·nᵣ, column-major.</param>
        /// <param name="normsSq">The squared norms ⟨nᵣ, nᵣ⟩.</param>
        /// <param name="scale">The similitude scale s; the coefficients are multiplied by s².</param>
        public static void MapBivectorInPlace(
            double[] bValues,
            int dim,
            ReadOnlySpan<double> normals,
            ReadOnlySpan<double> coNormals,
            ReadOnlySpan<double> normsSq,
            double scale)
        {
            // Start from an exactly skew matrix.
            EnforceSkewSymmetry(bValues, dim);

            Span<double> p = dim <= MaxStackallocDoubles ? stackalloc double[dim] : new double[dim];
            Span<double> pComp = dim <= MaxStackallocDoubles ? stackalloc double[dim] : new double[dim];

            // Apply the reflections from the last to the first, matching the vector kernel.
            for (var r = normsSq.Length - 1; r >= 0; r--)
            {
                var offset = r * dim;
                var normal = normals.Slice(offset, dim);
                var coNormal = coNormals.Slice(offset, dim);
                var c = -2.0 / normsSq[r];

                p.Clear();
                pComp.Clear();

                // p = C·(M·n), accumulated column by column. Each product and each partial sum is split exactly,
                // and the error terms go into pComp.
                for (var j = 0; j < dim; j++)
                {
                    var coNj = coNormal[j];
                    if (coNj == 0.0) continue;

                    var column = bValues.AsSpan(j * dim, dim);
                    for (var i = 0; i < dim; i++)
                    {
                        var (prod, prodErr) = TwoProduct(column[i], coNj);
                        var (s, se) = TwoSum(p[i], prod);
                        p[i] = s;
                        pComp[i] += prodErr + se;
                    }
                }

                // Add the compensation to p, and record whether p is zero. A zero p means the reflection leaves C unchanged.
                var isZero = true;
                for (var i = 0; i < dim; i++)
                {
                    p[i] += pComp[i];
                    if (p[i] != 0.0) isZero = false;
                }

                if (isZero)
                    continue;

                // For i &lt; j: Cᵢⱼ ← Cᵢⱼ + c·(pᵢ·nⱼ − nᵢ·pⱼ). The mirror entry Cⱼᵢ is set to the negative.
                for (var j = 1; j < dim; j++)
                {
                    var colOff = j * dim;
                    var cpj = c * p[j];
                    var cnj = c * normal[j];

                    for (var i = 0; i < j; i++)
                    {
                        var updated = bValues[colOff + i] + (cnj * p[i] - cpj * normal[i]);
                        bValues[colOff + i] = updated;
                        bValues[i * dim + j] = -updated;
                    }
                }
            }

            // Scale every coefficient by s², because a bivector is quadratic in the similitude scale.
            var s2 = scale * scale;
            if (!s2.IsOne())
            {
                for (var idx = 0; idx < dim * dim; idx++)
                    bValues[idx] *= s2;
            }
        }
    }
}
