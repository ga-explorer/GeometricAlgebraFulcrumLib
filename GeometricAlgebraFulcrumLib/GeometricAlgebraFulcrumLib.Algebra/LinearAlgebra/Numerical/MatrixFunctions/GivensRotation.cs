using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;

using RealDenseMatrix = MathNet.Numerics.LinearAlgebra.Double.DenseMatrix;
using RealMatrix = Matrix<double>;
using RealSparseMatrix = MathNet.Numerics.LinearAlgebra.Double.SparseMatrix;
using RealVector = Vector<double>;

/// <summary>
/// A single plane (Givens) rotation in the plane spanned by the coordinate axes RowIndex = i and
/// ColIndex = j of ℝⁿ, parameterized by an angle θ. The associated rotation matrix G is the
/// identity except in the (i, j) block, where c = cos θ and s = sin θ:
/// G[i,i] = G[j,j] = c, G[i,j] = −s, G[j,i] = s — exactly the matrix returned by
/// <see cref="ToDenseMatrix"/>. The in-place methods <see cref="ApplyLeft(RealMatrix)"/> and
/// <see cref="ApplyRight(RealMatrix)"/> multiply by this same G from the left (G·A) and from the
/// right (A·G). G is orthogonal, so G⁻¹ = Gᵀ.
/// </summary>
public readonly record struct GivensRotation
{
    /// <summary>
    /// The rotation angle θ of the plane rotation.
    /// </summary>
    public LinFloat64PolarAngle Angle { get; }

    /// <summary>
    /// First index i of the rotation plane; satisfies G[i,i] = cos θ and G[i,j] = −sin θ.
    /// </summary>
    public int RowIndex { get; }

    /// <summary>
    /// Second index j of the rotation plane; satisfies G[j,j] = cos θ and G[j,i] = sin θ.
    /// </summary>
    public int ColIndex { get; }

    /// <summary>
    /// The cosine of the rotation angle: cos θ = Angle.CosValue.
    /// </summary>
    public double AngleCos => Angle.CosValue;

    /// <summary>
    /// The sine of the rotation angle: sin θ = Angle.SinValue.
    /// </summary>
    public double AngleSin => Angle.SinValue;


    /// <summary>
    /// Initializes a rotation in the plane (rowIndex, colIndex) with the given angle.
    /// </summary>
    /// <param name="rowIndex">First index i of the rotation plane.</param>
    /// <param name="colIndex">Second index j of the rotation plane.</param>
    /// <param name="rotationAngle">The rotation angle θ.</param>
    public GivensRotation(int rowIndex, int colIndex, LinFloat64PolarAngle rotationAngle)
    {
        RowIndex = rowIndex;
        ColIndex = colIndex;
        Angle = rotationAngle;
    }

    /// <summary>
    /// Initializes a rotation in the plane (rowIndex, colIndex) from the cosine and sine of θ.
    /// </summary>
    /// <param name="rowIndex">First index i of the rotation plane.</param>
    /// <param name="colIndex">Second index j of the rotation plane.</param>
    /// <param name="angleCos">The cosine of the rotation angle.</param>
    /// <param name="angleSin">The sine of the rotation angle.</param>
    public GivensRotation(int rowIndex, int colIndex, double angleCos, double angleSin)
    {
        RowIndex = rowIndex;
        ColIndex = colIndex;
        Angle = LinFloat64PolarAngle.FromCosSin(angleCos, angleSin);
    }

    /// <summary>
    /// Deconstructs the rotation into its plane indices and the cosine and sine of θ.
    /// </summary>
    /// <param name="rowIndex">Receives the first plane index i.</param>
    /// <param name="colIndex">Receives the second plane index j.</param>
    /// <param name="angleCos">Receives cos θ.</param>
    /// <param name="angleSin">Receives sin θ.</param>
    public void Deconstruct(out int rowIndex, out int colIndex, out double angleCos, out double angleSin)
    {
        rowIndex = RowIndex;
        colIndex = ColIndex;
        (angleCos, angleSin) = Angle;
    }

    /// <summary>
    /// Deconstructs the rotation into its plane indices and its angle.
    /// </summary>
    /// <param name="rowIndex">Receives the first plane index i.</param>
    /// <param name="colIndex">Receives the second plane index j.</param>
    /// <param name="angle">Receives the rotation angle θ.</param>
    public void Deconstruct(out int rowIndex, out int colIndex, out LinFloat64PolarAngle angle)
    {
        rowIndex = RowIndex;
        colIndex = ColIndex;
        angle = Angle;
    }


    /// <summary>
    /// Validates the rotation parameters: both plane indices must be non-negative and the stored
    /// cosine and sine must satisfy cos²θ + sin²θ = 1 within the given tolerance.
    /// </summary>
    /// <param name="tolerance">Tolerance compared against |cos²θ + sin²θ − 1|.</param>
    /// <returns>True if the indices are non-negative and cos²θ + sin²θ ≈ 1.</returns>
    public bool IsValid(double tolerance = Float64Utils.DefaultTolerance)
    {
        // cos²θ + sin²θ must equal 1 for a genuine rotation; the tolerance absorbs rounding.
        var normSquared = AngleCos * AngleCos + AngleSin * AngleSin;

        return RowIndex >= 0 && ColIndex >= 0 &&
               Math.Abs(normSquared - 1.0) < tolerance;
    }

    /// <summary>
    /// Checks whether the rotation is the identity within a tolerance, i.e. cos θ ≈ 1 and sin θ ≈ 0.
    /// </summary>
    /// <param name="tolerance">Tolerance compared against |cos θ − 1| and |sin θ|.</param>
    /// <returns>True if |cos θ − 1| &lt; tolerance and |sin θ| &lt; tolerance.</returns>
    public bool IsIdentity(double tolerance = Float64Utils.DefaultTolerance)
    {
        return Math.Abs(AngleCos - 1.0) < tolerance &&
               Math.Abs(AngleSin) < tolerance;
    }


    /// <summary>
    /// Builds the full size×size dense matrix G of the rotation: the identity except for
    /// G[RowIndex,RowIndex] = cos θ, G[RowIndex,ColIndex] = −sin θ,
    /// G[ColIndex,RowIndex] = sin θ, G[ColIndex,ColIndex] = cos θ.
    /// </summary>
    /// <param name="size">Dimension of the returned square matrix; must exceed both plane indices.</param>
    /// <returns>The dense rotation matrix G.</returns>
    /// <exception cref="ArgumentException">Thrown when RowIndex or ColIndex is ≥ size.</exception>
    public RealDenseMatrix ToDenseMatrix(int size)
    {
        if (RowIndex >= size || ColIndex >= size)
            throw new ArgumentException("Indices exceed matrix size");

        var result = RealDenseMatrix.Create(size, size, 0);

        // Identity with the 2×2 block [c −s; s c] placed at (RowIndex, ColIndex).
        result.At(RowIndex, RowIndex, AngleCos);
        result.At(RowIndex, ColIndex, -AngleSin);
        result.At(ColIndex, RowIndex, AngleSin);
        result.At(ColIndex, ColIndex, AngleCos);

        return result;
    }

    /// <summary>
    /// Builds the full size×size sparse matrix G of the rotation: the identity except for
    /// G[RowIndex,RowIndex] = cos θ, G[RowIndex,ColIndex] = −sin θ,
    /// G[ColIndex,RowIndex] = sin θ, G[ColIndex,ColIndex] = cos θ.
    /// </summary>
    /// <param name="size">Dimension of the returned square matrix; must exceed both plane indices.</param>
    /// <returns>The sparse rotation matrix G.</returns>
    /// <exception cref="ArgumentException">Thrown when RowIndex or ColIndex is ≥ size.</exception>
    public RealSparseMatrix ToSparseMatrix(int size)
    {
        if (RowIndex >= size || ColIndex >= size)
            throw new ArgumentException("Indices exceed matrix size");

        var result = RealSparseMatrix.Create(size, size, 0);

        // Identity with the 2×2 block [c −s; s c] placed at (RowIndex, ColIndex).
        result.At(RowIndex, RowIndex, AngleCos);
        result.At(RowIndex, ColIndex, -AngleSin);
        result.At(ColIndex, RowIndex, AngleSin);
        result.At(ColIndex, ColIndex, AngleCos);

        return result;
    }


    /// <summary>
    /// Applies the rotation to the pair (x, y), i.e. computes the matrix-vector product G·(x, y)ᵀ
    /// with the same G as <see cref="ToDenseMatrix"/>:
    /// x' = cos θ · x − sin θ · y, y' = sin θ · x + cos θ · y.
    /// </summary>
    /// <param name="x">First component of the pair (position RowIndex).</param>
    /// <param name="y">Second component of the pair (position ColIndex).</param>
    /// <returns>The rotated pair (x', y').</returns>
    public (double X, double Y) Apply(double x, double y)
    {
        return (AngleCos * x - AngleSin * y, AngleSin * x + AngleCos * y);
    }

    /// <summary>
    /// Applies the transpose (inverse) rotation Gᵀ to the pair (x, y); G is orthogonal so
    /// Gᵀ = G⁻¹, giving x' = cos θ · x + sin θ · y and y' = −sin θ · x + cos θ · y.
    /// </summary>
    /// <param name="x">First component of the pair (position RowIndex).</param>
    /// <param name="y">Second component of the pair (position ColIndex).</param>
    /// <returns>The rotated pair (x', y').</returns>
    public (double X, double Y) ApplyTranspose(double x, double y)
    {
        return (AngleCos * x + AngleSin * y, -AngleSin * x + AngleCos * y);
    }

    /// <summary>
    /// Applies the rotation in place from the left: V ← G·V. Only the entries RowIndex and
    /// ColIndex of the vector change.
    /// </summary>
    /// <param name="vector">Vector to rotate in place.</param>
    /// <exception cref="ArgumentNullException">Thrown when vector is null.</exception>
    /// <exception cref="ArgumentException">Thrown when an index exceeds the vector length.</exception>
    public void ApplyLeft(RealVector vector)
    {
        ArgumentNullException.ThrowIfNull(vector);

        if (RowIndex >= vector.Count || ColIndex >= vector.Count)
            throw new ArgumentException("Rotation indices exceed vector size");

        // v[i] ← c·v[i] − s·v[j], v[j] ← s·v[i] + c·v[j] (product G·V).
        (vector[RowIndex], vector[ColIndex]) = Apply(vector[RowIndex], vector[ColIndex]);
    }

    /// <summary>
    /// Applies the rotation in place from the left: A ← G·A. Only rows RowIndex and ColIndex
    /// change; every column of those two rows is rotated as a pair.
    /// </summary>
    /// <param name="matrix">Matrix to rotate in place.</param>
    /// <exception cref="ArgumentNullException">Thrown when matrix is null.</exception>
    /// <exception cref="ArgumentException">Thrown when an index exceeds the matrix row count.</exception>
    public void ApplyLeft(RealMatrix matrix)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        if (RowIndex >= matrix.RowCount || ColIndex >= matrix.RowCount)
            throw new ArgumentException("Rotation indices exceed matrix dimensions");

        // Mix rows i and j column by column:
        // (a[i,k], a[j,k]) ← (c·a[i,k] − s·a[j,k], s·a[i,k] + c·a[j,k]).
        for (var col = 0; col < matrix.ColumnCount; col++)
        {
            var (newI, newJ) = Apply(matrix[RowIndex, col], matrix[ColIndex, col]);
            matrix[RowIndex, col] = newI;
            matrix[ColIndex, col] = newJ;
        }
    }

    /// <summary>
    /// Applies the rotation in place from the right: V ← V·G (row-vector convention, equivalent to
    /// Gᵀ·V for a column vector). Only the entries RowIndex and ColIndex of the vector change.
    /// </summary>
    /// <param name="vector">Vector to rotate in place.</param>
    /// <exception cref="ArgumentNullException">Thrown when vector is null.</exception>
    /// <exception cref="ArgumentException">Thrown when an index exceeds the vector length.</exception>
    public void ApplyRight(RealVector vector)
    {
        ArgumentNullException.ThrowIfNull(vector);

        if (RowIndex >= vector.Count || ColIndex >= vector.Count)
            throw new ArgumentException("Rotation indices exceed vector size");

        // v[i] ← c·v[i] + s·v[j], v[j] ← −s·v[i] + c·v[j] (product V·G).
        (vector[RowIndex], vector[ColIndex]) = ApplyTranspose(vector[RowIndex], vector[ColIndex]);
    }

    /// <summary>
    /// Applies the rotation in place from the right: A ← A·G, with the same G as
    /// <see cref="ToDenseMatrix"/>. Only columns RowIndex and ColIndex change; every row of those
    /// two columns is rotated as a pair by the transpose formulas.
    /// </summary>
    /// <param name="matrix">Matrix to rotate in place.</param>
    /// <exception cref="ArgumentNullException">Thrown when matrix is null.</exception>
    /// <exception cref="ArgumentException">Thrown when an index exceeds the matrix column count.</exception>
    public void ApplyRight(RealMatrix matrix)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        if (RowIndex >= matrix.ColumnCount || ColIndex >= matrix.ColumnCount)
            throw new ArgumentException("Rotation indices exceed matrix dimensions");

        // Mix columns i and j row by row:
        // (a[k,i], a[k,j]) ← (c·a[k,i] + s·a[k,j], −s·a[k,i] + c·a[k,j]) = (A·G)[k, {i, j}].
        for (var row = 0; row < matrix.RowCount; row++)
        {
            var (newI, newJ) = ApplyTranspose(matrix[row, RowIndex], matrix[row, ColIndex]);
            matrix[row, RowIndex] = newI;
            matrix[row, ColIndex] = newJ;
        }
    }

    /// <summary>
    /// Compares with another rotation: the plane indices must match exactly and the angles must
    /// agree (in radians) within Float64Utils.DefaultTolerance.
    /// </summary>
    /// <param name="other">The rotation to compare with.</param>
    /// <returns>True if both plane indices are equal and |θ − θ'| &lt; DefaultTolerance.</returns>
    public bool Equals(GivensRotation other)
    {
        return RowIndex == other.RowIndex &&
               ColIndex == other.ColIndex &&
               Math.Abs(Angle.RadiansValue - other.Angle.RadiansValue) < Float64Utils.DefaultTolerance;
    }

    /// <summary>
    /// Combines RowIndex, ColIndex and the angle in radians into a hash code; consistent with
    /// <see cref="Equals(GivensRotation)"/> only up to the default angle tolerance.
    /// </summary>
    /// <returns>A hash code of the plane indices and the angle in radians.</returns>
    public override int GetHashCode() =>
        HashCode.Combine(RowIndex, ColIndex, Angle.RadiansValue);

    /// <summary>
    /// Formats the rotation as "G(i,j) [cos=…, sin=…, θ=… rad]".
    /// </summary>
    /// <returns>A human-readable description of the plane indices and the angle.</returns>
    public override string ToString()
    {
        return $"G({RowIndex},{ColIndex}) [cos={AngleCos:F6}, sin={AngleSin:F6}, θ={Angle.RadiansValue:F4} rad]";
    }

    /// <summary>
    /// Returns the inverse rotation G⁻¹ = Gᵀ, i.e. the rotation by −θ in the same plane.
    /// </summary>
    /// <returns>A new rotation with the negated angle in the same plane.</returns>
    public GivensRotation Inverse()
        => new GivensRotation(RowIndex, ColIndex, Angle.NegativeAngle());

}