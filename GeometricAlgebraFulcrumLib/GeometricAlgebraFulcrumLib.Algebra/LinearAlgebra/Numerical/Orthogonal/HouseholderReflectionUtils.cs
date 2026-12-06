using System.Buffers;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Processors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Orthogonal;

using RealDenseMatrix = DenseMatrix;
using RealMatrix = Matrix<double>;
using RealVector = Vector<double>;

/// <summary>
/// Static utilities for Householder reflections: building reflection matrices
/// H = I − 2·v·vᵀ (dense or sparse, from basis vectors or general vectors), computing
/// normalized Householder vectors, QR-style factorization and reduction to upper Hessenberg
/// form, tridiagonalization of (near-)symmetric and (near-)skew-symmetric matrices, and
/// alignment of orthonormal frames.
/// </summary>
public static class HouseholderReflectionUtils
{
    /// <summary>
    /// Builds the dense Householder matrix of the basis-vector reflection eᵢ → −eᵢ for
    /// i = <paramref name="basisVectorIndex"/>: a diagonal matrix with −1 at (i, i) and
    /// +1 elsewhere on the diagonal.
    /// </summary>
    /// <param name="basisVectorIndex">Index of the basis vector to reflect.</param>
    /// <param name="size">Dimension of the square matrix.</param>
    /// <returns>A size×size diagonal matrix equal to I − 2·eᵢ·eᵢᵀ.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static DenseMatrix ToDenseHouseholderMatrix(this int basisVectorIndex, int size)
    {
        // H = I − 2·eᵢ·eᵢᵀ is diagonal: −1 at position (i, i), +1 on the rest of the diagonal
        return DenseMatrix.CreateDiagonal(
            size, 
            size, 
            i => i == basisVectorIndex ? -1 : 1
        );
    }
    
    /// <summary>
    /// Builds the sparse Householder matrix of the basis-vector reflection eᵢ → −eᵢ for
    /// i = <paramref name="basisVectorIndex"/>: the identity with a single stored entry
    /// changed from +1 to −1 at (i, i).
    /// </summary>
    /// <param name="basisVectorIndex">Index of the basis vector to reflect.</param>
    /// <param name="size">Dimension of the square matrix.</param>
    /// <returns>A size×size sparse diagonal matrix equal to I − 2·eᵢ·eᵢᵀ.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SparseMatrix ToSparseHouseholderMatrix(this int basisVectorIndex, int size)
    {
        // Sparse version of the same reflection: only the (i, i) entry differs from the identity
        return SparseMatrix.CreateDiagonal(
            size, 
            size, 
            i => i == basisVectorIndex ? -1 : 1
        );
    }

    /// <summary>
    /// Builds the dense Householder matrix H = I − 2·v·vᵀ of the unit vector v (reflection
    /// in the hyperplane orthogonal to v). For a general (non-unit) v the normalized form
    /// H = I − 2·v·vᵀ/‖v‖² is produced instead.
    /// </summary>
    /// <param name="v">Generating vector of the reflection.</param>
    /// <param name="assumeUnitVector">When true, v is assumed to satisfy ‖v‖ = 1 and the
    /// normalization by ‖v‖² is skipped.</param>
    /// <returns>The n×n matrix H = I − 2·v·vᵀ/‖v‖² (or I − 2·v·vᵀ for a unit vector).</returns>
    /// <remarks>The matrix is assembled column by column directly into the column-major
    /// storage, without forming v·vᵀ explicitly.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static DenseMatrix ToDenseHouseholderMatrix(this RealVector v, bool assumeUnitVector = false)
    {
        var n = v.Count;
        var result = new DenseMatrix(n);
        var resultSpan = result.Values.AsSpan(); 
        
        // Reflection coefficient: 2 for a unit vector, otherwise 2/‖v‖²
        var scalar = assumeUnitVector ? 2d : 2d / v.L2NormSquared();
        
        // Expose v as a span without copying when it is already densely stored
        ReadOnlySpan<double> vSpan = v switch
        {
            DenseVector dv => dv.Values.AsSpan(),
            _ => v.ToArray().AsSpan()
        };

        // Column j of H starts with the rank-1 part −(2/‖v‖²)·vⱼ·v …
        for (var j = 0; j < n; j++)
        {
            var vj = vSpan[j];
            var factor = scalar * vj;
            
            var colBce = resultSpan.Slice(j * n, n);
            var vBce = vSpan.Slice(0, n);
            
            for (var i = 0; i < n; i++)
                colBce[i] = -factor * vBce[i];
                
            // … then eⱼ is added on top, giving H[j, j] = 1 − (2/‖v‖²)·vⱼ²
            colBce[j] += 1d; 
        }

        return result;
    }
    
    
    /// <summary>
    /// Computes the normalized Householder vector v with ‖v‖ = 1 such that the reflection
    /// H = I − 2·v·vᵀ maps the tail x[startIndex+1..] of x onto its first axis: the first
    /// tail component x₀ survives with flipped-to-negative magnitude and every entry below
    /// it is annihilated. The direction is v ∝ x + sign(x₀)·‖x‖·e₀, with the sign chosen so
    /// that no cancellation occurs in v₀; tail entries are scaled by max|xᵢ| to avoid
    /// overflow when squaring.
    /// </summary>
    /// <param name="xVector">Input vector x.</param>
    /// <param name="startIndex">Index after which the tail x[startIndex+1..] is considered;
    /// entries of x at or above startIndex are untouched.</param>
    /// <param name="tolerance">Threshold, compared with max|xᵢ| of the tail and with ‖v‖,
    /// below which the tail is treated as already eliminated.</param>
    /// <returns>(success, householderVector). Success is false and the vector is zero when
    /// there is no tail to eliminate, when the tail is below tolerance, or when the
    /// resulting direction is degenerate. On success the returned vector satisfies ‖v‖ = 1
    /// and is supported on indices startIndex+1..n−1; the exact action on the tail is
    /// Hx = −sign(x₀)·‖x‖·e₀.</returns>
    public static (bool success, RealVector householderVector) ComputeHouseholderVector(this IReadOnlyList<double> xVector, int startIndex, double tolerance = Float64Utils.DefaultTolerance)
    {
        var n = xVector.Count;
        
        if (startIndex >= n - 1 || n - startIndex - 1 <= 0) 
            return (false, DenseVector.Create(n, 0d)); 

        ReadOnlySpan<double> xSpan = xVector switch
        {
            double[] arr => arr.AsSpan(),
            _ => xVector.ToArray().AsSpan()
        };

        // Operate on the tail x[startIndex+1..]; entries of x at or above startIndex are untouched
        var xSubSlice = xSpan.Slice(startIndex + 1);
            
        // Scaling factor max|xᵢ| of the tail: the norm is computed on scaled entries to avoid overflow
        var maxVal = 0d;
        for (var i = 0; i < xSubSlice.Length; i++) 
        {
            var absVal = Math.Abs(xSubSlice[i]);
            if (absVal > maxVal) maxVal = absVal;
        }

        // The whole tail is below tolerance — nothing to eliminate, report failure
        if (maxVal < tolerance)
            return (false, DenseVector.Create(n, 0d)); 
            
        // ‖x‖ = max|xᵢ|·√∑(xᵢ/max|xᵢ|)² of the tail, computed via scaled squares
        var xSubNormSq = 0d;
        for (var i = 0; i < xSubSlice.Length; i++) 
        {
            var val = xSubSlice[i] / maxVal;
            xSubNormSq += val * val;
        }
        var xNorm = maxVal * Math.Sqrt(xSubNormSq);
            
        var householderVector = new DenseVector(n);
        var hSubSlice = householderVector.Values.AsSpan().Slice(startIndex + 1);
        
        // v ∝ x + sign(x₀)·‖x‖·e₀ — the sign choice guarantees no cancellation in v₀
        var x0 = xSubSlice[0];
        var sign = x0 >= 0d ? 1d : -1d;
        var v0 = x0 + sign * xNorm;
        
        // ‖x + sign(x₀)·‖x‖·e₀‖ = √(2·‖x‖·(‖x‖ + |x₀|))
        var vNorm = Math.Sqrt(2d * xNorm * (xNorm + Math.Abs(x0)));

        // Degenerate direction — the tail cannot be mapped safely onto the first axis
        if (vNorm < tolerance) 
            return (false, DenseVector.Create(n, 0d));
            
        // Normalize so that ‖v‖ = 1; only indices startIndex+1..n−1 are populated
        var invVNorm = 1.0d / vNorm; 
        hSubSlice[0] = v0 * invVNorm;
        for (var i = 1; i < xSubSlice.Length; i++) 
            hSubSlice[i] = xSubSlice[i] * invVNorm;

        return (true, householderVector);
    }

    
    /// <summary>
    /// Machine epsilon ε = 2.220446049250313e-16 = 2⁻⁵² for IEEE-754 double precision,
    /// used to derive orthogonality tolerances.
    /// </summary>
    private const double MachineEpsilon = 2.220446049250313e-16;

    /// <summary>
    /// Computes a QR-style Householder factorization of a square matrix A: a sequence of
    /// Householder reflections H₀, H₁, …, H_{k−1} with A = H₀·H₁⋯H_{k−1}·R and R upper
    /// triangular, so Q = H₀·H₁⋯H_{k−1} is orthogonal with det(Q) = ±1. One reflection per
    /// column k annihilates the entries of A below the diagonal of that column.
    /// </summary>
    /// <param name="matrix">Square matrix A to factorize.</param>
    /// <param name="tolerance">Relative zero threshold: entries with |Aᵢⱼ| ≤
    /// tolerance·max|Aᵢⱼ| are treated as zero.</param>
    /// <returns>The factorization results holding R and the full-length Householder vectors.</returns>
    /// <remarks>Columns whose sub-diagonal part is already below the threshold are skipped;
    /// the rank-1 update A ← Hₖ·A is applied column-block-wise with unit stride. The final
    /// clean-up zeroes entries below the threshold.</remarks>
    public static HouseholderFactorizationResults GetHouseholderFactorization(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        var n = matrix.RowCount;
        if (matrix.ColumnCount != n)
            throw new ArgumentException("Matrix must be square.", nameof(matrix));

        var householderVectors = new List<RealVector>(n);

        var finalMatrix = DenseMatrix.OfMatrix(matrix);
        var finalSpan = finalMatrix.Values.AsSpan();

        // All zero tests are relative to max|Aᵢⱼ| of the input
        var scale = MaxAbsFinite(finalMatrix.Values, nameof(matrix));
        var zeroThreshold = tolerance * scale;

        var vBuffer = ArrayPool<double>.Shared.Rent(n);

        try
        {
            var vSpan = vBuffer.AsSpan(0, n);

            // Eliminate the entries of column k below the diagonal
            for (var k = 0; k < n - 1; k++)
            {
                // Column k from the diagonal down: A[k..n−1, k]
                var kColSlice = finalSpan.Slice(k * n + k, n - k);
                // Scaling factor max|xᵢ| of the column: squares are computed on scaled entries to avoid overflow
                var maxVal = 0d;

                for (var i = 0; i < kColSlice.Length; i++)
                {
                    var absVal = Math.Abs(kColSlice[i]);
                    if (absVal > maxVal) maxVal = absVal;
                }

                // Sub-diagonal part already below threshold — no reflection for this column
                if (maxVal <= zeroThreshold)
                    continue;

                // ‖x‖ = max|xᵢ|·√∑(xᵢ/max|xᵢ|)² of the column
                var xNormSq = 0d;
                for (var i = 0; i < kColSlice.Length; i++)
                {
                    var val = kColSlice[i] / maxVal;
                    xNormSq += val * val;
                }
                var xNorm = maxVal * Math.Sqrt(xNormSq);

                // v ∝ x + sign(x₀)·‖x‖·e₀ — the sign choice avoids cancellation in v₀
                var x0 = kColSlice[0];
                var sign = x0 >= 0d ? 1d : -1d;
                var v0 = x0 + sign * xNorm;

                // ‖x + sign(x₀)·‖x‖·e₀‖ = √(2·‖x‖·(‖x‖ + |x₀|))
                var vNorm = Math.Sqrt(2d * xNorm * (xNorm + Math.Abs(x0)));

                // Normalize v onto the indices k..n−1 so that ‖v‖ = 1
                vSpan.Clear();
                var vSlice = vSpan.Slice(k);
                var invVNorm = 1.0d / vNorm;

                vSlice[0] = v0 * invVNorm;
                for (var i = 1; i < kColSlice.Length; i++)
                    vSlice[i] = kColSlice[i] * invVNorm;

                var vecV = new DenseVector(n);
                vSpan.CopyTo(vecV.Values.AsSpan());
                householderVectors.Add(vecV);

                // Exact action on the eliminated column: Hx = −sign(x₀)·‖x‖·e₀, tail zeroed
                kColSlice[0] = -sign * xNorm;
                for (var i = 1; i < kColSlice.Length; i++)
                    kColSlice[i] = 0d;

                var len = vSlice.Length;

                // Apply Hₖ to the remaining columns: A ← Hₖ·A as column ← column − 2·(vᵀ·column)·v
                for (var j = k + 1; j < n; j++)
                {
                    var jColSlice = finalSpan.Slice(j * n + k, len);

                    var dot = 0d;
                    for (var i = 0; i < len; i++)
                        dot += vSlice[i] * jColSlice[i];

                    if (dot == 0d) continue;
                    dot *= 2d;

                    for (var i = 0; i < len; i++)
                        jColSlice[i] -= dot * vSlice[i];
                }
            }
        }
        finally
        {
            ArrayPool<double>.Shared.Return(vBuffer);
        }

        finalMatrix.RemoveSmallScalars(zeroThreshold);

        return new HouseholderFactorizationResults(matrix, finalMatrix, householderVectors, tolerance);
    }

    /// <summary>
    /// Reduces a square matrix A to upper Hessenberg form Hₑss = Qᵀ·A·Q by Householder
    /// similarity transforms A ← Hₖ·A·Hₖ, one reflection per column k annihilating the
    /// entries below the first sub-diagonal. With H = H₀·H₁⋯H_{k−1} the result satisfies
    /// A = H·Hₑss·Hᵀ and H is orthogonal with det(H) = ±1.
    /// </summary>
    /// <param name="matrix">Square matrix A to reduce.</param>
    /// <param name="tolerance">Relative zero threshold: entries with |Aᵢⱼ| ≤
    /// tolerance·max|Aᵢⱼ| are treated as zero.</param>
    /// <returns>(hessenbergMatrix, householderVectors): the reduced matrix and the Householder
    /// vectors, each stored as a sparse geometric-algebra vector of the Euclidean
    /// processor, supported on the active index range.</returns>
    /// <remarks>The left update A ← Hₖ·A is a rank-1 column update; the right update
    /// A ← A·Hₖ uses the rank-2 form p = A·v, A ← A − 2·p·vᵀ. Zero tests are relative to
    /// max|Aᵢⱼ| of the input.</remarks>
    public static (RealMatrix hessenbergMatrix, List<XGaFloat64Vector> householderVectors)
        ToUpperHessenbergForm(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        var n = matrix.RowCount;
        if (matrix.ColumnCount != n)
            throw new ArgumentException("Matrix must be square.", nameof(matrix));

        var hessenbergMatrix = DenseMatrix.OfMatrix(matrix);
        var spanA = hessenbergMatrix.Values.AsSpan();
        var householderVectors = new List<XGaFloat64Vector>(n);
        var processor = XGaFloat64Processor.Euclidean;

        // All zero tests are relative to max|Aᵢⱼ| of the input
        var zeroThreshold = tolerance * MaxAbsFinite(hessenbergMatrix.Values, nameof(matrix));

        var vBuffer = ArrayPool<double>.Shared.Rent(n);
        var pBuffer = ArrayPool<double>.Shared.Rent(n);

        try
        {
            var v = vBuffer.AsSpan(0, n);
            var p = pBuffer.AsSpan(0, n);

            // Eliminate the entries of column k below the first sub-diagonal (rows k+2..n−1)
            for (var k = 0; k < n - 2; k++)
            {
                // Scaling by max|A[k+1..n−1, k]| avoids overflow when squaring
                var maxVal = 0d;
                for (var i = k + 1; i < n; i++)
                {
                    var absVal = Math.Abs(spanA[k * n + i]);
                    if (absVal > maxVal) maxVal = absVal;
                }

                // Sub-diagonal column already below threshold — skip this step
                if (maxVal <= zeroThreshold) continue;

                // ‖x‖ = max|xᵢ|·√∑(xᵢ/max|xᵢ|)² of the sub-diagonal column A[k+1..n−1, k]
                var xNormSq = 0d;
                for (var i = k + 1; i < n; i++)
                {
                    var val = spanA[k * n + i] / maxVal;
                    xNormSq += val * val;
                }
                var xNorm = maxVal * Math.Sqrt(xNormSq);

                // v ∝ x + sign(x₀)·‖x‖·e₀ — no cancellation by the sign choice
                var x0 = spanA[k * n + k + 1];
                var sign = x0 >= 0d ? 1d : -1d;
                var v0 = x0 + sign * xNorm;

                // ‖v‖ = √(2·‖x‖·(‖x‖ + |x₀|)); v is normalized to ‖v‖ = 1 below
                var vNorm = Math.Sqrt(2d * xNorm * (xNorm + Math.Abs(x0)));

                var invVNorm = 1.0d / vNorm;
                v.Clear();
                v[k + 1] = v0 * invVNorm;
                for (var i = k + 2; i < n; i++)
                    v[i] = spanA[k * n + i] * invVNorm;

                // Store v as a sparse GA vector supported on the indices k+1..n−1
                var composer = processor.CreateVectorComposer();
                for (var i = k + 1; i < n; i++)
                    if (v[i] != 0d)
                        composer.SetVectorTerm(i, v[i]);

                householderVectors.Add(composer.GetVector());

                // Left update A ← Hₖ·A on columns k..n−1 (rows k+1..n−1): column ← column − 2·(vᵀ·column)·v
                for (var j = k; j < n; j++)
                {
                    var dot = 0d;
                    for (var i = k + 1; i < n; i++)
                        dot += v[i] * spanA[j * n + i];

                    if (dot == 0d) continue;
                    dot *= 2d;

                    for (var i = k + 1; i < n; i++)
                        spanA[j * n + i] -= dot * v[i];
                }

                // Exact action on the eliminated column: Hx = −sign(x₀)·‖x‖·e₀, tail zeroed
                spanA[k * n + k + 1] = -sign * xNorm;
                for (var i = k + 2; i < n; i++)
                    spanA[k * n + i] = 0d;

                // Right update A ← A·Hₖ in rank-2 form: first p = A·v …
                p.Clear();
                for (var j = k + 1; j < n; j++)
                {
                    var vj = v[j];
                    for (var i = 0; i < n; i++)
                        p[i] += spanA[j * n + i] * vj;
                }

                // … then A ← A − 2·p·vᵀ, touching all rows of the active columns
                for (var j = k + 1; j < n; j++)
                {
                    var vj2 = 2d * v[j];
                    for (var i = 0; i < n; i++)
                        spanA[j * n + i] -= p[i] * vj2;
                }
            }
        }
        finally
        {
            ArrayPool<double>.Shared.Return(vBuffer);
            ArrayPool<double>.Shared.Return(pBuffer);
        }

        hessenbergMatrix.RemoveSmallScalars(zeroThreshold);
        return (hessenbergMatrix, householderVectors);
    }

    /// <summary>
    /// Aligns an orthonormal source frame with a target frame by composing Householder
    /// reflections, matching the columns one by one. For each pair (source column x,
    /// target column y) the method first orthogonalizes both columns against the already
    /// matched target columns (Gram–Schmidt) and then either reflects through the
    /// hyperplane orthogonal to n₋ = x − α·y (with α = ‖x‖/‖y‖), or — when n₋ is too small
    /// to serve as a safe normal — through the hyperplane orthogonal to n₊ = x + α·y
    /// followed by a reflection through the hyperplane orthogonal to y, which undoes the
    /// extra sign flip; both routes map x onto α·y.
    /// </summary>
    /// <param name="sourceBasis">n×k source frame with (numerically) orthonormal columns;
    /// reflected in place onto the target directions.</param>
    /// <param name="targetBasis">Target frame with the same number of rows and orthonormal
    /// columns; only the first min(k, targetBasis.ColumnCount) columns are matched.</param>
    /// <param name="zeroTolerance">Absolute threshold under which a column or a residual
    /// after Gram–Schmidt is considered zero and the pair is skipped.</param>
    /// <returns>(alignedBasis, isometryMatrix): the aligned source frame and a matrix whose
    /// column i holds the unit normal of the reflection stored at index
    /// reflections.Count−1−i, i.e. the normals appear in reverse application order; the
    /// product of the corresponding Householder maps H = I − 2·n·nᵀ sends the source frame
    /// onto the aligned frame (det = ±1).</returns>
    /// <remarks>The local function <c>Reflect</c> applies I − 2·n·nᵀ/‖n‖² to every column of
    /// the working basis and records the unit normal n/‖n‖. Pairs that cannot be matched
    /// (zero or co-linear residuals) are skipped silently.</remarks>
    public static (RealMatrix alignedBasis, RealMatrix isometryMatrix) AlignOrthonormalFrame(this RealMatrix sourceBasis, RealMatrix targetBasis, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        ArgumentNullException.ThrowIfNull(sourceBasis);
        ArgumentNullException.ThrowIfNull(targetBasis);

        var n = sourceBasis.RowCount;
        if (targetBasis.RowCount != n)
            throw new ArgumentException("Source and target frames must have the same number of rows.", nameof(targetBasis));

        var k = sourceBasis.ColumnCount;
        var alignCount = Math.Min(k, targetBasis.ColumnCount);

        var basis = DenseMatrix.OfMatrix(sourceBasis);
        var basisValues = basis.Values;
        var targetValues = targetBasis.AsColumnMajorArray() ?? targetBasis.ToColumnMajorArray();

        var reflections = new List<double[]>(2 * alignCount);
        var zeroSq = zeroTolerance * zeroTolerance;
        var alignTolerance = 8.0 * MachineEpsilon * Math.Max(1, n);

        // Squared norms ‖yᵢ‖² of the target columns, used by the Gram–Schmidt projections
        var targetColNormSq = new double[alignCount];
        for (var i = 0; i < alignCount; i++)
            targetColNormSq[i] = DotProduct(targetValues.AsSpan(i * n, n), targetValues.AsSpan(i * n, n));

        // Scratch buffers: current source column x, target column y, candidate normals diff/sum
        var x = new double[n];
        var y = new double[n];
        var diff = new double[n];
        var sum = new double[n];

        // Match source column j with target column j
        for (var j = 0; j < alignCount; j++)
        {
            Array.Copy(basisValues, j * n, x, 0, n);
            Array.Copy(targetValues, j * n, y, 0, n);

            // Gram–Schmidt: strip the components of x and y along the already matched target columns
            for (var i = 0; i < j; i++)
            {
                var yiNormSq = targetColNormSq[i];
                if (yiNormSq <= zeroSq)
                    continue;

                var target = targetValues.AsSpan(i * n, n);
                var factorX = DotProduct(x, target) / yiNormSq;
                var factorY = DotProduct(y, target) / yiNormSq;

                for (var r = 0; r < n; r++)
                {
                    x[r] -= factorX * target[r];
                    y[r] -= factorY * target[r];
                }
            }

            var xNormSq = DotProduct(x, x);
            var yNormSq = DotProduct(y, y);

            // Degenerate residual after Gram–Schmidt — this pair cannot be matched
            if (xNormSq <= zeroSq || yNormSq <= zeroSq)
                continue;

            // Rescale y so that ‖α·y‖ = ‖x‖; the reflectors below then map x onto α·y
            var alpha = Math.Sqrt(xNormSq / yNormSq);

            // Candidate normals: n₋ = x − α·y (direct match) and n₊ = x + α·y (flip, then fix)
            var diffNormSq = 0.0;
            var sumNormSq = 0.0;
            for (var r = 0; r < n; r++)
            {
                var yScaled = alpha * y[r];
                var d = x[r] - yScaled;
                var s = x[r] + yScaled;
                diff[r] = d;
                sum[r] = s;
                diffNormSq += d * d;
                sumNormSq += s * s;
            }

            // x ≈ α·y already — the pair is aligned, no reflection needed
            if (Math.Sqrt(diffNormSq) <= alignTolerance * Math.Sqrt(xNormSq))
                continue;

            // Prefer the better-conditioned normal: n₋ when ‖n₋‖ ≥ ‖n₊‖ …
            if (diffNormSq >= sumNormSq)
            {
                Reflect(diff, diffNormSq);
            }
            else
            {
                // … otherwise reflect through n₊ and then through y to undo the sign flip
                Reflect(sum, sumNormSq);
                Reflect(y, yNormSq);
            }
        }

        // Columns of the isometry are the unit normals, in reverse application order
        var isometryMatrix = new DenseMatrix(n, reflections.Count);
        for (var i = 0; i < reflections.Count; i++)
            Array.Copy(reflections[reflections.Count - 1 - i], 0, isometryMatrix.Values, i * n, n);

        return (basis, isometryMatrix);

        // Local function: applies the reflection H = I − 2·n·nᵀ/‖n‖² with the given normal to
        // every column of the working basis and records the unit normal n/‖n‖ for the isometry.
        void Reflect(double[] normal, double normalSq)
        {
            // H·c = c − 2·(nᵀ·c/‖n‖²)·n for each basis column c
            var tau = -2.0 / normalSq;

            for (var c = 0; c < k; c++)
            {
                var column = basisValues.AsSpan(c * n, n);
                var dot = DotProduct(normal, column);
                if (dot == 0.0) continue;

                var factor = tau * dot;
                for (var r = 0; r < n; r++)
                    column[r] += factor * normal[r];
            }

            // Record the unit normal n/‖n‖ for later reconstruction of the isometry
            var inv = 1.0 / Math.Sqrt(normalSq);
            var unit = new double[n];
            for (var r = 0; r < n; r++)
                unit[r] = normal[r] * inv;

            reflections.Add(unit);
        }
    }

    /// <summary>
    /// Plain dot product s = ∑ᵢ aᵢ·bᵢ of two equally long spans.
    /// </summary>
    /// <param name="a">First operand.</param>
    /// <param name="b">Second operand.</param>
    /// <returns>The value aᵀ·b.</returns>
    private static double DotProduct(ReadOnlySpan<double> a, ReadOnlySpan<double> b)
    {
        var s = 0.0;
        for (var i = 0; i < a.Length; i++)
            s += a[i] * b[i];

        return s;
    }

    /// <summary>
    /// Returns max|valuesᵢ| and rejects non-finite entries.
    /// </summary>
    /// <param name="values">Values to scan.</param>
    /// <param name="parameterName">Parameter name used in the exception on NaN/∞ input.</param>
    /// <returns>The largest absolute value, or 0 for an empty array.</returns>
    /// <exception cref="ArgumentException">Thrown when any entry is NaN or infinite.</exception>
    private static double MaxAbsFinite(double[] values, string parameterName)
    {
        var max = 0.0;
        foreach (var value in values)
        {
            if (!double.IsFinite(value))
                throw new ArgumentException("Matrix contains NaN or infinity.", parameterName);

            var a = Math.Abs(value);
            if (a > max) max = a;
        }

        return max;
    }
    
    
    /// <summary>
    /// Reduces a general square matrix to upper Hessenberg form with Householder similarity
    /// transforms A ← H·A·H, one reflection per column annihilating the entries below the
    /// first sub-diagonal; the result satisfies A = H₀·H₁⋯H_{k−1}·R·H_{k−1}⋯H₁·H₀ with R the
    /// reduced matrix. Near-symmetric and near-skew-symmetric inputs (deviation from
    /// ½(A ± Aᵀ) within tolerance·max|Aᵢⱼ|) are dispatched to the exact tridiagonalization
    /// kernels, which exploit the structure. Zero tests and the final clean-up are relative
    /// to max|Aᵢⱼ|.
    /// </summary>
    /// <param name="matrix">Square matrix A to reduce.</param>
    /// <param name="tolerance">Relative threshold for the symmetry/skew-symmetry routing and
    /// for treating entries as zero (relative to max|Aᵢⱼ|).</param>
    /// <returns>The reduction results holding the reduced matrix and the full-length
    /// Householder vectors.</returns>
    public static HouseholderReductionResults GetHouseholderReduction(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        var n = matrix.RowCount;
        if (matrix.ColumnCount != n)
            throw new ArgumentException("Matrix must be square.", nameof(matrix));

        // (near-)symmetric and (near-)skew-symmetric inputs go to the structured tridiagonal kernels
        if (matrix.IsNearSymmetric(tolerance))
            return matrix.GetSymmetricHouseholderReduction(tolerance);

        if (matrix.IsSkewSymmetric(tolerance))
            return matrix.GetSkewSymmetricHouseholderReduction(tolerance);

        var householderVectors = new List<RealVector>(Math.Max(0, n - 2));

        var reducedMatrix = DenseMatrix.OfMatrix(matrix);
        var reducedSpan = reducedMatrix.Values.AsSpan();
        var zeroThreshold = tolerance * MaxAbsFinite(reducedMatrix.Values, nameof(matrix));

        if (n > 2)
        {
            var vBuffer = ArrayPool<double>.Shared.Rent(n);
            var pBuffer = ArrayPool<double>.Shared.Rent(n);

            try
            {
                var vSpan = vBuffer.AsSpan(0, n);
                var pSpan = pBuffer.AsSpan(0, n);

                // Step: eliminate A[start..n−1, step] below the sub-diagonal, start = step + 1
                for (var step = 0; step < n - 2; step++)
                {
                    var start = step + 1;
                    var len = n - start;
                    var x = reducedSpan.Slice(step * n + start, len);     // the column A[start..n−1, step] to eliminate

                    // nothing to eliminate below the sub-diagonal — zero the tail and move on
                    var tailMax = 0d;
                    for (var i = 1; i < len; i++)
                        tailMax = Math.Max(tailMax, Math.Abs(x[i]));

                    if (tailMax <= zeroThreshold)
                    {
                        x.Slice(1).Clear();
                        continue;
                    }

                    var maxVal = Math.Max(tailMax, Math.Abs(x[0]));
                    var xNormSq = 0d;
                    for (var i = 0; i < len; i++)
                    {
                        var val = x[i] / maxVal;
                        xNormSq += val * val;
                    }
                    var xNorm = maxVal * Math.Sqrt(xNormSq);

                    // v ∝ x + sign(x₀)·‖x‖·e₀ — no cancellation by the sign choice
                    var x0 = x[0];
                    var sign = x0 >= 0d ? 1d : -1d;

                    // ‖x + sign(x₀)·‖x‖·e₀‖ = √(2·‖x‖·(‖x‖ + |x₀|)) > 0 — v can always be normalized here
                    var invVNorm = 1d / Math.Sqrt(2d * xNorm * (xNorm + Math.Abs(x0)));

                    // v is normalized to ‖v‖ = 1 and supported on start..n−1
                    vSpan.Clear();
                    var v = vSpan.Slice(start, len);
                    v[0] = (x0 + sign * xNorm) * invVNorm;
                    for (var i = 1; i < len; i++)
                        v[i] = x[i] * invVNorm;

                    // exact action on the eliminated column: Hx = −sign(x₀)·‖x‖·e₀
                    x[0] = -sign * xNorm;
                    x.Slice(1).Clear();

                    // 1) left update: A ← H·A on columns start..n−1 (rows start..n−1):
                    //    column ← column − 2·(vᵀ·column)·v, unit stride
                    for (var j = start; j < n; j++)
                    {
                        var column = reducedSpan.Slice(j * n + start, len);

                        var dot = 0d;
                        for (var i = 0; i < len; i++)
                            dot += v[i] * column[i];

                        if (dot == 0d) continue;
                        dot *= 2d;

                        for (var i = 0; i < len; i++)
                            column[i] -= dot * v[i];
                    }

                    // 2) right update in rank-2 form: p = A·v, then A −= 2·p·vᵀ
                    //    (columns start..n−1, all rows)
                    pSpan.Clear();
                    for (var j = start; j < n; j++)
                    {
                        var vj = vSpan[j];
                        var column = reducedSpan.Slice(j * n, n);
                        for (var i = 0; i < n; i++)
                            pSpan[i] += column[i] * vj;
                    }

                    for (var j = start; j < n; j++)
                    {
                        var vj2 = 2d * vSpan[j];
                        var column = reducedSpan.Slice(j * n, n);
                        for (var i = 0; i < n; i++)
                            column[i] -= pSpan[i] * vj2;
                    }

                    // store the full-length Householder vector for later reconstruction
                    var vecV = new DenseVector(n);
                    vSpan.CopyTo(vecV.Values);
                    householderVectors.Add(vecV);
                }
            }
            finally
            {
                ArrayPool<double>.Shared.Return(vBuffer);
                ArrayPool<double>.Shared.Return(pBuffer);
            }
        }

        reducedMatrix.RemoveSmallScalars(zeroThreshold);

        return new HouseholderReductionResults(matrix, reducedMatrix, householderVectors, tolerance);
    }

    /// <summary>
    /// Householder tridiagonalization of a near-symmetric matrix. The input is first
    /// projected exactly onto its symmetric part ½(A + Aᵀ); the kernel then reduces that
    /// matrix to tridiagonal form T = Hᵀ·A·H with H = H₀·H₁⋯H_{k−1} orthogonal, using the
    /// symmetric rank-2 update in O(4n³/3) flops with unit-stride access to the lower
    /// triangle.
    /// </summary>
    /// <param name="matrix">Square (near-)symmetric matrix A.</param>
    /// <param name="tolerance">Relative threshold for the symmetry test and for zeroing
    /// entries of the reduced matrix (relative to max|Aᵢⱼ|).</param>
    /// <returns>The reduction results holding the tridiagonal matrix and the full-length
    /// Householder vectors.</returns>
    /// <remarks>The symmetry condition is asserted in debug builds.</remarks>
    public static HouseholderReductionResults GetSymmetricHouseholderReduction(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        var n = matrix.RowCount;
        if (matrix.ColumnCount != n)
            throw new ArgumentException("Matrix must be square.", nameof(matrix));

        Debug.Assert(matrix.IsNearSymmetric(tolerance));

        var reducedMatrix = DenseMatrix.OfMatrix(matrix);
        var a = reducedMatrix.Values;
        var zeroThreshold = tolerance * MaxAbsFinite(a, nameof(matrix));

        // Exact projection onto the symmetric part ½(A + Aᵀ), then tridiagonal reduction
        ProjectOntoSymmetricPart(a, n, skew: false);
        var householderVectors = TridiagonalizeInPlace(a, n, skew: false, zeroThreshold);

        reducedMatrix.RemoveSmallScalars(zeroThreshold);
        return new HouseholderReductionResults(matrix, reducedMatrix, householderVectors, tolerance);
    }

    /// <summary>
    /// Householder tridiagonalization of a near-skew-symmetric matrix. The input is first
    /// projected exactly onto its skew part ½(A − Aᵀ) (diagonal zeroed); the kernel then
    /// reduces that matrix to tridiagonal form T = Hᵀ·A·H with H = H₀·H₁⋯H_{k−1}
    /// orthogonal, using the skew-symmetric rank-2 update.
    /// </summary>
    /// <param name="matrix">Square (near-)skew-symmetric matrix A.</param>
    /// <param name="tolerance">Relative threshold for the skew-symmetry test and for zeroing
    /// entries of the reduced matrix (relative to max|Aᵢⱼ|).</param>
    /// <returns>The reduction results holding the tridiagonal matrix and the full-length
    /// Householder vectors.</returns>
    /// <remarks>The skew-symmetry condition is asserted in debug builds.</remarks>
    public static HouseholderReductionResults GetSkewSymmetricHouseholderReduction(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        var n = matrix.RowCount;
        if (matrix.ColumnCount != n)
            throw new ArgumentException("Matrix must be square.", nameof(matrix));

        Debug.Assert(matrix.IsSkewSymmetric(tolerance));

        var reducedMatrix = DenseMatrix.OfMatrix(matrix);
        var a = reducedMatrix.Values;
        var zeroThreshold = tolerance * MaxAbsFinite(a, nameof(matrix));

        // Exact projection onto the skew part ½(A − Aᵀ), then tridiagonal reduction
        ProjectOntoSymmetricPart(a, n, skew: true);
        var householderVectors = TridiagonalizeInPlace(a, n, skew: true, zeroThreshold);

        reducedMatrix.RemoveSmallScalars(zeroThreshold);
        return new HouseholderReductionResults(matrix, reducedMatrix, householderVectors, tolerance);
    }

    /// <summary>
    /// Reduces a skew-symmetric matrix A to tridiagonal form T = Hᵀ·A·H with
    /// H = H₀·H₁⋯H_{k−1} the product of the returned Householder reflections. T is
    /// skew-symmetric with zero diagonal: only the sub/super-diagonal pairs survive, with
    /// T[i, i+1] = −T[i+1, i].
    /// </summary>
    /// <param name="matrix">Square skew-symmetric matrix A.</param>
    /// <param name="tolerance">Relative threshold for the skew-symmetry test and for zeroing
    /// entries (relative to max|Aᵢⱼ|); sub-diagonal pairs with |T[i+1, i]| below it are
    /// treated as zero.</param>
    /// <returns>(TridiagonalMatrix, HouseholderVectors): the reconstructed skew-symmetric
    /// tridiagonal matrix and the full-length Householder vectors whose reflections generate
    /// H.</returns>
    /// <remarks>The skew-symmetry condition is asserted in debug builds. The reduction runs
    /// on the exact skew part ½(A − Aᵀ) of the input.</remarks>
    public static (RealMatrix TridiagonalMatrix, RealVector[] HouseholderVectors)
        SkewSymmetricToTridiagonal(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        var n = matrix.RowCount;
        if (matrix.ColumnCount != n)
            throw new ArgumentException("Matrix must be square.", nameof(matrix));

        Debug.Assert(matrix.IsSkewSymmetric(tolerance));

        var a = matrix is DenseMatrix denseMatrix
            ? (double[])denseMatrix.Values.Clone()
            : matrix.ToColumnMajorArray();

        var zeroThreshold = tolerance * MaxAbsFinite(a, nameof(matrix));

        // Exact projection onto the skew part ½(A − Aᵀ), then tridiagonal reduction
        ProjectOntoSymmetricPart(a, n, skew: true);
        var householderVectors = TridiagonalizeInPlace(a, n, skew: true, zeroThreshold);

        // Rebuild the result from the surviving sub-diagonal: T[i+1, i] = −T[i, i+1]
        var tridiagonalMatrix = RealDenseMatrix.Create(n, n, 0d);
        for (var i = 0; i < n - 1; i++)
        {
            var subDiagonal = a[i * n + i + 1];      // lower entry A[i+1, i] of the reduced matrix
            if (Math.Abs(subDiagonal) <= zeroThreshold)
                continue;

            tridiagonalMatrix[i + 1, i] = subDiagonal;
            tridiagonalMatrix[i, i + 1] = -subDiagonal;
        }

        return (tridiagonalMatrix, householderVectors.ToArray());
    }

    /// <summary>
    /// In-place projection of a column-major n×n array onto its symmetric part
    /// A ← ½(A + Aᵀ), or onto its skew part A ← ½(A − Aᵀ) with a zero diagonal when
    /// <paramref name="skew"/> is true.
    /// </summary>
    /// <param name="a">Column-major storage of the n×n matrix, modified in place.</param>
    /// <param name="n">Dimension of the matrix.</param>
    /// <param name="skew">Selects the skew part ½(A − Aᵀ) instead of ½(A + Aᵀ).</param>
    private static void ProjectOntoSymmetricPart(double[] a, int n, bool skew)
    {
        for (var j = 0; j < n; j++)
        {
            if (skew)
                a[j * n + j] = 0d;

            for (var i = j + 1; i < n; i++)
            {
                // a[j·n + i] stores A[i, j] (lower), a[i·n + j] stores A[j, i] (upper)
                var lower = skew
                    ? 0.5 * (a[j * n + i] - a[i * n + j])
                    : 0.5 * (a[j * n + i] + a[i * n + j]);

                a[j * n + i] = lower;
                a[i * n + j] = skew ? -lower : lower;
            }
        }
    }

    /// <summary>
    /// Householder tridiagonalization kernel operating in place on a column-major n×n array
    /// that is exactly symmetric or exactly skew-symmetric. Only the lower triangle is read
    /// and updated (unit stride); the upper triangle is rebuilt from the lower one at the
    /// end. One reflection per column k annihilates A[k+2..n−1, k], leaving a tridiagonal
    /// matrix.
    /// <para>Symmetric case: with ‖v‖ = 1, p = 2·A₂₂·v and w = p − (vᵀp)·v the similarity
    /// update is exact as H·A₂₂·H = A₂₂ − v·wᵀ − w·vᵀ.</para>
    /// <para>Skew case: vᵀ·A₂₂·v = 0 identically, so with w = 2·A₂₂·v the update is
    /// H·A₂₂·H = A₂₂ + v·wᵀ − w·vᵀ.</para>
    /// </summary>
    /// <param name="a">Column-major storage of the exactly (skew-)symmetric matrix; modified
    /// in place and left tridiagonal on return.</param>
    /// <param name="n">Dimension of the matrix.</param>
    /// <param name="skew">True for the skew-symmetric rank-2 update, false for the symmetric one.</param>
    /// <param name="zeroThreshold">Entries with |Aᵢⱼ| ≤ zeroThreshold are treated as zero.</param>
    /// <returns>The full-length Householder vectors v with ‖v‖ = 1, one per performed step.</returns>
    /// <remarks>Cost is O(4n³/3) flops for the symmetric variant. Steps whose sub-diagonal
    /// tail is already below the threshold are skipped.</remarks>
    private static List<RealVector> TridiagonalizeInPlace(double[] a, int n, bool skew, double zeroThreshold)
    {
        var householderVectors = new List<RealVector>(Math.Max(0, n - 2));

        if (n > 2)
        {
            var vBuffer = ArrayPool<double>.Shared.Rent(n);
            var wBuffer = ArrayPool<double>.Shared.Rent(n);

            try
            {
                var v = vBuffer.AsSpan(0, n);
                var w = wBuffer.AsSpan(0, n);

                for (var k = 0; k < n - 2; k++)
                {
                    var len = n - k - 1;
                    var x = a.AsSpan(k * n + k + 1, len);        // the sub-diagonal column A[k+1..n−1, k]

                    // skip the step when the tail below the sub-diagonal is already zero
                    var tailMax = 0d;
                    for (var i = 1; i < len; i++)
                        tailMax = Math.Max(tailMax, Math.Abs(x[i]));

                    if (tailMax <= zeroThreshold)
                    {
                        x.Slice(1).Clear();
                        continue;
                    }

                    // scale by max|xᵢ| before squaring: ‖x‖ = max|xᵢ|·√∑(xᵢ/max|xᵢ|)²
                    var maxVal = Math.Max(tailMax, Math.Abs(x[0]));
                    var normSq = 0d;
                    for (var i = 0; i < len; i++)
                    {
                        var val = x[i] / maxVal;
                        normSq += val * val;
                    }
                    var xNorm = maxVal * Math.Sqrt(normSq);

                    // v ∝ x + sign(x₀)·‖x‖·e₀ with ‖v‖ = √(2·‖x‖·(‖x‖ + |x₀|)) — the sign choice avoids cancellation
                    var x0 = x[0];
                    var sign = x0 >= 0d ? 1d : -1d;
                    var invVNorm = 1d / Math.Sqrt(2d * xNorm * (xNorm + Math.Abs(x0)));

                    // v is supported on k+1..n−1 and normalized to ‖v‖ = 1
                    v.Clear();
                    v[k + 1] = (x0 + sign * xNorm) * invVNorm;
                    for (var i = 1; i < len; i++)
                        v[k + 1 + i] = x[i] * invVNorm;

                    // w = A₂₂·v from the lower triangle only, column by column (dsymv-style)
                    w.Clear();
                    for (var j = k + 1; j < n; j++)
                    {
                        var column = a.AsSpan(j * n, n);
                        var vj = v[j];
                        var acc = skew ? 0d : column[j] * vj;

                        for (var i = j + 1; i < n; i++)
                        {
                            var aij = column[i];     // entry A[i, j] with i > j (lower triangle)
                            w[i] += aij * vj;
                            acc += aij * v[i];       // uses A[j, i] = ±A[i, j] from (skew-)symmetry
                        }

                        w[j] += skew ? -acc : acc;
                    }

                    // w becomes p = 2·A₂₂·v (the factor 2 is applied here)
                    for (var i = k + 1; i < n; i++)
                        w[i] *= 2d;

                    if (skew)
                    {
                        // H·A₂₂·H = A₂₂ + v·wᵀ − w·vᵀ with w = 2·A₂₂·v (vᵀA₂₂v = 0 for skew A₂₂)
                        for (var j = k + 1; j < n; j++)
                        {
                            var column = a.AsSpan(j * n, n);
                            var vj = v[j];
                            var wj = w[j];

                            for (var i = j + 1; i < n; i++)
                                column[i] += v[i] * wj - w[i] * vj;
                        }
                    }
                    else
                    {
                        // c = vᵀ·p, then w ← p − (vᵀp)·v so that H·A₂₂·H = A₂₂ − v·wᵀ − w·vᵀ exactly
                        var c = 0d;
                        for (var i = k + 1; i < n; i++)
                            c += v[i] * w[i];

                        for (var i = k + 1; i < n; i++)
                            w[i] -= c * v[i];

                        for (var j = k + 1; j < n; j++)
                        {
                            var column = a.AsSpan(j * n, n);
                            var vj = v[j];
                            var wj = w[j];

                            for (var i = j; i < n; i++)
                                column[i] -= v[i] * wj + w[i] * vj;
                        }
                    }

                    // exact action on the eliminated column: Hx = −sign(x₀)·‖x‖·e₀, tail zeroed
                    x[0] = -sign * xNorm;
                    x.Slice(1).Clear();

                    // store the full-length Householder vector for later reconstruction
                    var vecV = new DenseVector(n);
                    v.CopyTo(vecV.Values);
                    householderVectors.Add(vecV);
                }
            }
            finally
            {
                ArrayPool<double>.Shared.Return(vBuffer);
                ArrayPool<double>.Shared.Return(wBuffer);
            }
        }

        // rebuild the upper triangle from the lower one: A[j, i] = ±A[i, j]
        for (var j = 0; j < n; j++)
        {
            if (skew)
                a[j * n + j] = 0d;

            for (var i = j + 1; i < n; i++)
                a[i * n + j] = skew ? -a[j * n + i] : a[j * n + i];
        }

        return householderVectors;
    }
    
    
    /// <summary>
    /// Console demo: Householder factorization of a random 5×5 dense matrix. Prints the
    /// original matrix, the Householder vectors, the upper-triangular factor R, the
    /// reconstructed matrix, and the reconstruction error.
    /// </summary>
    public static void FactorizationExample1()
    {
        const int n = 5;

        // random 5×5 dense matrix (fixed seed)
        var rand = new Random(1);
        var matrixQ = rand.GetMathNetRealDenseMatrix(n);

        Console.WriteLine("Original matrix Q:");
        Console.WriteLine(matrixQ.ToString());

        // QR-style factorization: A = H₀·H₁⋯H_{k−1}·R
        var result = 
            matrixQ.GetHouseholderFactorization();

        Console.WriteLine($"\nFactorized into {result.GetHouseholderVectorsCount()} Householder reflections:");

        foreach (var v in result.GetHouseholderVectors())
            Console.WriteLine("   " + v.ToString());
        
        Console.WriteLine("Resultant matrix R:");
        Console.WriteLine(result.FinalMatrix.ToString());

        // reconstruct A from R and the Householder reflections, then measure ‖A − Ã‖
        var matrixR = result.ReconstructMatrix(); 

        Console.WriteLine("Reconstructed matrix:");
        Console.WriteLine(matrixR.ToString());

        var error = (matrixQ - matrixR).L2Norm();
        Console.WriteLine($"Reconstruction error: {error}");
    }
    
    /// <summary>
    /// Console demo: Householder factorization of a random 5×5 symmetric dense matrix.
    /// Prints the original matrix, the factor R, the Householder vectors, the
    /// reconstructed matrix, and the reconstruction error.
    /// </summary>
    public static void FactorizationExample2()
    {
        const int n = 5;

        // random 5×5 symmetric matrix (fixed seed)
        var rand = new Random(1);
        var matrixQ = rand.GetMathNetRealSymmetricDenseMatrix(n);

        Console.WriteLine("Original matrix Q:");
        Console.WriteLine(matrixQ.ToString());
        
        // QR-style factorization: A = H₀·H₁⋯H_{k−1}·R
        var result = 
            matrixQ.GetHouseholderFactorization();
        
        Console.WriteLine("Resultant matrix R:");
        Console.WriteLine(result.FinalMatrix.ToString());

        Console.WriteLine($"\nFactorized into {result.GetHouseholderVectorsCount()} Householder reflections:");

        foreach (var v in result.GetHouseholderVectors())
            Console.WriteLine("   " + v.ToString());

        // reconstruct A from R and the Householder reflections, then measure ‖A − Ã‖
        var matrixR = result.ReconstructMatrix(); 

        Console.WriteLine("Reconstructed matrix:");
        Console.WriteLine(matrixR.ToString());

        var error = (matrixQ - matrixR).L2Norm();
        Console.WriteLine($"Reconstruction error: {error}");
    }
    
    /// <summary>
    /// Console demo: Householder factorization of a random 5×5 skew-symmetric dense
    /// matrix. Prints the original matrix, the factor R, the Householder vectors, the
    /// reconstructed matrix, and the reconstruction error.
    /// </summary>
    public static void FactorizationExample3()
    {
        const int n = 5;

        // random 5×5 skew-symmetric matrix (fixed seed)
        var rand = new Random(1);
        var matrixQ = rand.GetMathNetRealSkewSymmetricDenseMatrix(n);
        
        Console.WriteLine("Original matrix Q:");
        Console.WriteLine(matrixQ.ToString());
        
        // QR-style factorization: A = H₀·H₁⋯H_{k−1}·R
        var result = 
            matrixQ.GetHouseholderFactorization();
        
        Console.WriteLine("Resultant matrix R:");
        Console.WriteLine(result.FinalMatrix.ToString());

        Console.WriteLine($"\nFactorized into {result.GetHouseholderVectorsCount()} Householder reflections:");

        foreach (var v in result.GetHouseholderVectors())
            Console.WriteLine("   " + v.ToString());

        // reconstruct A from R and the Householder reflections, then measure ‖A − Ã‖
        var matrixR = result.ReconstructMatrix(); 

        Console.WriteLine("Reconstructed matrix:");
        Console.WriteLine(matrixR.ToString());

        var error = (matrixQ - matrixR).L2Norm();
        Console.WriteLine($"Reconstruction error: {error}");
    }

    /// <summary>
    /// Console demo: Householder factorization of a random 5×5 orthogonal matrix with a
    /// tightened tolerance of 1e-10. Prints the original matrix, the Householder vectors,
    /// the factor R, the reconstructed matrix, and the reconstruction error; the
    /// orthogonality of the factorized result is asserted.
    /// </summary>
    public static void FactorizationExample4()
    {
        const int n = 5;

        // random 5×5 orthogonal matrix (fixed seed)
        var rand = new Random(1);
        var matrixQ = rand.GetMathNetOrthogonalMatrix(n);

        Console.WriteLine("Original orthogonal matrix Q:");
        Console.WriteLine(matrixQ.ToString());

        // QR-style factorization with a tightened tolerance: A = H₀·H₁⋯H_{k−1}·R
        var result = 
            matrixQ.GetHouseholderFactorization(1e-10);
        
        // the factorized result must remain orthogonal
        Debug.Assert(result.IsOrthogonal());

        Console.WriteLine($"\nFactorized into {result.GetHouseholderVectorsCount()} Householder reflections:");

        foreach (var v in result.GetHouseholderVectors())
            Console.WriteLine("   " + v.ToString());

        // reconstruct A from R and the Householder reflections, then measure ‖A − Ã‖
        var matrixR = result.ReconstructMatrix(); 

        Console.WriteLine("Reconstructed matrix:");
        Console.WriteLine(matrixR.ToString());

        var error = (matrixQ - matrixR).L2Norm();
        Console.WriteLine($"Reconstruction error: {error}");
    }
    

    /// <summary>
    /// Console demo: Householder reduction of a random 5×5 dense matrix. Prints the
    /// original matrix, the Householder vectors, the reduced (upper Hessenberg) matrix,
    /// the reconstructed matrix, and the reconstruction error.
    /// </summary>
    public static void ReductionExample1()
    {
        const int n = 5;

        // random 5×5 dense matrix (fixed seed)
        var rand = new Random(1);
        var matrixQ = rand.GetMathNetRealDenseMatrix(n);

        Console.WriteLine("Original matrix Q:");
        Console.WriteLine(matrixQ.ToString());

        // reduction to upper Hessenberg form: A = H₀·H₁⋯H_{k−1}·R·H_{k−1}⋯H₁·H₀
        var result = 
            matrixQ.GetHouseholderReduction();

        Console.WriteLine($"\nReduced using {result.HouseholderVectors.Count} Householder reflections:");

        foreach (var v in result.HouseholderVectors)
            Console.WriteLine("   " + v.ToString());
        
        Console.WriteLine("Reduced matrix R:");
        Console.WriteLine(result.ReducedMatrix.ToString());

        // reconstruct A from the reduced matrix and the reflections, then measure ‖A − Ã‖
        var matrixR = result.ReconstructMatrix(); 

        Console.WriteLine("Reconstructed matrix:");
        Console.WriteLine(matrixR.ToString());

        var error = (matrixQ - matrixR).L2Norm();
        Console.WriteLine($"Reconstruction error: {error}");
    }
    
    /// <summary>
    /// Console demo: Householder reduction of a random 5×5 symmetric matrix; the
    /// near-symmetric input is dispatched to the exact tridiagonalization kernel. Prints
    /// the original matrix, the Householder vectors, the reduced (tridiagonal) matrix, the
    /// reconstructed matrix, and the reconstruction error.
    /// </summary>
    public static void ReductionExample2()
    {
        const int n = 5;

        // random 5×5 symmetric matrix (fixed seed)
        var rand = new Random(1);
        var matrixQ = rand.GetMathNetRealSymmetricDenseMatrix(n);

        Console.WriteLine("Original matrix Q:");
        Console.WriteLine(matrixQ.ToString());

        // dispatched to the symmetric tridiagonalization kernel
        var result = 
            matrixQ.GetHouseholderReduction();

        Console.WriteLine($"\nReduced using {result.HouseholderVectors.Count} Householder reflections:");

        foreach (var v in result.HouseholderVectors)
            Console.WriteLine("   " + v.ToString());
        
        Console.WriteLine("Reduced matrix R:");
        Console.WriteLine(result.ReducedMatrix.ToString());

        // reconstruct A from the reduced matrix and the reflections, then measure ‖A − Ã‖
        var matrixR = result.ReconstructMatrix(); 

        Console.WriteLine("Reconstructed matrix:");
        Console.WriteLine(matrixR.ToString());

        var error = (matrixQ - matrixR).L2Norm();
        Console.WriteLine($"Reconstruction error: {error}");
    }
    
    /// <summary>
    /// Console demo: Householder reduction of a random 5×5 skew-symmetric matrix; the
    /// near-skew-symmetric input is dispatched to the exact skew tridiagonalization
    /// kernel. Prints the original matrix, the Householder vectors, the reduced
    /// (tridiagonal) matrix, the reconstructed matrix, and the reconstruction error.
    /// </summary>
    public static void ReductionExample3()
    {
        const int n = 5;

        // random 5×5 skew-symmetric matrix (fixed seed)
        var rand = new Random(1);
        var matrixQ = rand.GetMathNetRealSkewSymmetricDenseMatrix(n);

        Console.WriteLine("Original matrix Q:");
        Console.WriteLine(matrixQ.ToString());

        // dispatched to the skew-symmetric tridiagonalization kernel
        var result = 
            matrixQ.GetHouseholderReduction();

        Console.WriteLine($"\nReduced using {result.HouseholderVectors.Count} Householder reflections:");

        foreach (var v in result.HouseholderVectors)
            Console.WriteLine("   " + v.ToString());
        
        Console.WriteLine("Reduced matrix R:");
        Console.WriteLine(result.ReducedMatrix.ToString());

        // reconstruct A from the reduced matrix and the reflections, then measure ‖A − Ã‖
        var matrixR = result.ReconstructMatrix(); 

        Console.WriteLine("Reconstructed matrix:");
        Console.WriteLine(matrixR.ToString());

        var error = (matrixQ - matrixR).L2Norm();
        Console.WriteLine($"Reconstruction error: {error}");
    }
    
    /// <summary>
    /// Console demo: Householder reduction of a random 5×5 orthogonal matrix. Prints the
    /// original matrix, the Householder vectors, the reduced matrix, the reconstructed
    /// matrix, and the reconstruction error.
    /// </summary>
    public static void ReductionExample4()
    {
        const int n = 5;

        // random 5×5 orthogonal matrix (fixed seed)
        var rand = new Random(1);
        var matrixQ = rand.GetMathNetOrthogonalMatrix(n);

        Console.WriteLine("Original matrix Q:");
        Console.WriteLine(matrixQ.ToString());

        // reduction of an already orthogonal matrix
        var result = 
            matrixQ.GetHouseholderReduction();

        Console.WriteLine($"\nReduced using {result.HouseholderVectors.Count} Householder reflections:");

        foreach (var v in result.HouseholderVectors)
            Console.WriteLine("   " + v.ToString());
        
        Console.WriteLine("Reduced matrix R:");
        Console.WriteLine(result.ReducedMatrix.ToString());

        // reconstruct A from the reduced matrix and the reflections, then measure ‖A − Ã‖
        var matrixR = result.ReconstructMatrix(); 

        Console.WriteLine("Reconstructed matrix:");
        Console.WriteLine(matrixR.ToString());

        var error = (matrixQ - matrixR).L2Norm();
        Console.WriteLine($"Reconstruction error: {error}");
    }
    
}
