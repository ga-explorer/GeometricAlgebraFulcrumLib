using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Processors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space4D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Extensions;
using MathNet.Numerics;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Storage;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;

using ComplexDenseMatrix = MathNet.Numerics.LinearAlgebra.Complex.DenseMatrix;
using ComplexDenseVector = MathNet.Numerics.LinearAlgebra.Complex.DenseVector;
using ComplexMatrix = Matrix<Complex>;
using ComplexSparseMatrix = MathNet.Numerics.LinearAlgebra.Complex.SparseMatrix;
using ComplexSparseVector = MathNet.Numerics.LinearAlgebra.Complex.SparseVector;
using ComplexVector = MathNet.Numerics.LinearAlgebra.Vector<Complex>;
using RealDenseMatrix = MathNet.Numerics.LinearAlgebra.Double.DenseMatrix;
using RealDenseVector = MathNet.Numerics.LinearAlgebra.Double.DenseVector;
using RealMatrix = Matrix<double>;
using RealSparseMatrix = MathNet.Numerics.LinearAlgebra.Double.SparseMatrix;
using RealSparseVector = MathNet.Numerics.LinearAlgebra.Double.SparseVector;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

public static class MathNetNumericsUtils
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsSquare<T>(this Matrix<T> matrix) 
        where T : struct, IEquatable<T>, IFormattable
    {
        if (matrix.RowCount != matrix.ColumnCount)
            return false;

        return matrix.RowCount == matrix.ColumnCount;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsSquareOfSize<T>(this Matrix<T> matrix, int size) 
        where T : struct, IEquatable<T>, IFormattable
    {
        return matrix.RowCount == size && matrix.ColumnCount == size;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Size<T>(this Matrix<T> matrix) 
        where T : struct, IEquatable<T>, IFormattable
    {
        return matrix.IsSquare() 
            ? matrix.RowCount 
            : throw new ArgumentException("Matrix is not square");
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsZero(this RealVector vector)
    {
        return vector.L2Norm().IsZero();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsZero(this ComplexVector vector)
    {
        return vector.L2Norm().IsZero();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsZero(this RealMatrix matrix)
    {
        return matrix.FrobeniusNorm().IsZero();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsZero(this ComplexMatrix matrix)
    {
        return matrix.FrobeniusNorm().IsZero();
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNearZero(this RealVector vector, double tolerance = Float64Utils.DefaultTolerance)
    {
        return vector.L2Norm().IsNearZero(tolerance);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNearZero(this ComplexVector vector, double tolerance = Float64Utils.DefaultTolerance)
    {
        return vector.L2Norm().IsNearZero(tolerance);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNearZero(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        return matrix.FrobeniusNorm().IsNearZero(tolerance);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNearZero(this ComplexMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        return matrix.FrobeniusNorm().IsNearZero(tolerance);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNearEqual(this RealVector vector1, RealVector vector2, double tolerance = Float64Utils.DefaultTolerance)
    {
        return (vector2 - vector1).L2Norm().IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNearEqual(this ComplexVector vector1, ComplexVector vector2, double tolerance = Float64Utils.DefaultTolerance)
    {
        return (vector2 - vector1).L2Norm().IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNearEqual(this RealMatrix vector1, RealMatrix vector2, double tolerance = Float64Utils.DefaultTolerance)
    {
        return (vector2 - vector1).L2Norm().IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNearEqual(this ComplexMatrix vector1, ComplexMatrix vector2, double tolerance = Float64Utils.DefaultTolerance)
    {
        return (vector2 - vector1).L2Norm().IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsFinite(this RealVector matrix)
    {
        return matrix.Enumerate().All(value => !double.IsNaN(value) && !double.IsInfinity(value));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsFinite(this ComplexVector matrix)
    {
        return matrix.Enumerate().All(value => 
            !double.IsNaN(value.Real) && 
            !double.IsNaN(value.Imaginary) && 
            !double.IsInfinity(value.Real) &&
            !double.IsInfinity(value.Imaginary)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsFinite(this RealMatrix matrix)
    {
        return matrix.Enumerate().All(value => !double.IsNaN(value) && !double.IsInfinity(value));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsFinite(this ComplexMatrix matrix)
    {
        return matrix.Enumerate().All(value => 
            !double.IsNaN(value.Real) && 
            !double.IsNaN(value.Imaginary) && 
            !double.IsInfinity(value.Real) &&
            !double.IsInfinity(value.Imaginary)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealVector CreateRealVector(int size, bool isDense)
    {
        return isDense
            ? RealDenseVector.Create(size, 0d)
            : RealSparseVector.Create(size, 0d);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix CreateRealMatrix(int size, bool isDense)
    {
        return isDense
            ? RealDenseMatrix.Create(size, size, 0d)
            : RealSparseMatrix.Create(size, size, 0d);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix CreateRealMatrix(int rowCount, int colCount, bool isDense)
    {
        return isDense
            ? RealDenseMatrix.Create(rowCount, colCount, 0d)
            : RealSparseMatrix.Create(rowCount, colCount, 0d);
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix ToMatrix(this double[,] array)
    {
        return RealMatrix.Build.DenseOfArray(array);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseVector ToMathNetVector(this double[] array)
    {
        return RealDenseVector.OfArray(array);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseVector ToMathNetDenseVector(this double[] array)
    {
        return RealDenseVector.OfArray(array);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexDenseVector ToMathNetDenseVector(this Complex[] array)
    {
        return ComplexDenseVector.OfArray(array);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseVector ToMathNetDenseVector(this IEnumerable<double> scalarList)
    {
        return RealDenseVector.OfEnumerable(scalarList);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexDenseVector ToMathNetDenseVector(this IEnumerable<Complex> scalarList)
    {
        return ComplexDenseVector.OfEnumerable(scalarList);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseVector ToMathNetDenseVector(this IReadOnlyDictionary<int, double> scalarList, int size)
    {
        return RealDenseVector.OfIndexedEnumerable(
            size, 
            scalarList.Select(p => 
                (p.Key, p.Value)
            )
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexDenseVector ToMathNetDenseVector(this IReadOnlyDictionary<int, Complex> scalarList, int size)
    {
        return ComplexDenseVector.OfIndexedEnumerable(
            size, 
            scalarList.Select(p => 
                (p.Key, p.Value)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseVector ToMathNetVector(this LinFloat64Vector2D vector)
    {
        return RealDenseVector.OfArray([vector.X, vector.Y]);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseVector ToMathNetVector(this LinFloat64Vector3D vector)
    {
        return RealDenseVector.OfArray([vector.X, vector.Y, vector.Z]);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseVector ToMathNetVector(this LinFloat64Vector4D vector)
    {
        return RealDenseVector.OfArray([vector.X, vector.Y, vector.Z, vector.W]);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseVector ToMathNetVector(this LinFloat64Vector vector)
    {
        return RealDenseVector.OfIndexedEnumerable(
            vector.VSpaceDimensions, 
            vector.IndexScalarPairs.Select(p => (p.Key, p.Value))
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseVector ToMathNetDenseVector(this LinFloat64Vector2D vector)
    {
        return RealDenseVector.OfArray([vector.X, vector.Y]);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseVector ToMathNetDenseVector(this LinFloat64Vector3D vector)
    {
        return RealDenseVector.OfArray([vector.X, vector.Y, vector.Z]);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseVector ToMathNetDenseVector(this LinFloat64Vector4D vector)
    {
        return RealDenseVector.OfArray([vector.X, vector.Y, vector.Z, vector.W]);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealSparseVector ToMathNetSparseVector(this IEnumerable<double> scalarList)
    {
        return RealSparseVector.OfEnumerable(scalarList);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexSparseVector ToMathNetSparseVector(this IEnumerable<Complex> scalarList)
    {
        return ComplexSparseVector.OfEnumerable(scalarList);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealSparseVector ToMathNetSparseVector(this IReadOnlyDictionary<int, double> scalarList, int size)
    {
        return RealSparseVector.OfIndexedEnumerable(
            size, 
            scalarList.Select(p => 
                (p.Key, p.Value)
            )
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexSparseVector ToMathNetSparseVector(this IReadOnlyDictionary<int, Complex> scalarList, int size)
    {
        return ComplexSparseVector.OfIndexedEnumerable(
            size, 
            scalarList.Select(p => 
                (p.Key, p.Value)
            )
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealSparseVector ToMathNetSparseVector(this LinFloat64Vector2D vector)
    {
        return RealSparseVector.OfEnumerable([vector.X, vector.Y]);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealSparseVector ToMathNetSparseVector(this LinFloat64Vector3D vector)
    {
        return RealSparseVector.OfEnumerable([vector.X, vector.Y, vector.Z]);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealSparseVector ToMathNetSparseVector(this LinFloat64Vector4D vector)
    {
        return RealSparseVector.OfEnumerable([vector.X, vector.Y, vector.Z, vector.W]);
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseVector ToDense(this RealVector vector)
    {
        return RealDenseVector.OfVector(vector);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexDenseVector ToDense(this ComplexVector vector)
    {
        return ComplexDenseVector.OfVector(vector);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealSparseVector ToSparse(this RealVector vector)
    {
        return RealSparseVector.OfVector(vector);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexSparseVector ToSparse(this ComplexVector vector)
    {
        return ComplexSparseVector.OfVector(vector);
    }


    /// <summary>
    /// Yields (index, value) for all non-zero entries.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<(int, double)> GetIndexScalarTuples(this RealVector vector)
    {
        return vector.Storage.EnumerateNonZeroIndexed();
    }
    
    /// <summary>
    /// Yields (index, value) for all entries where the absolute value exceeds the zeroTolerance.
    /// </summary>
    public static IEnumerable<(int, double)> GetIndexScalarTuples(this RealVector vector, double zeroTolerance)
    {
        if (vector == null)
            throw new ArgumentNullException(nameof(vector));

        if (zeroTolerance < 0)
            zeroTolerance = -zeroTolerance;

        // Similarly, this natively routes through SparseVectorStorage if applicable,
        // avoiding O(N) iteration when the vector only has a few non-zero elements.
        foreach (var (index, value) in vector.EnumerateIndexed(Zeros.AllowSkip))
        {
            if (Math.Abs(value) > zeroTolerance)
                yield return (index, value);
        }
    }
    
    /// <summary>
    /// Yields (index, value) for all non-zero entries.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<(int, Complex)> GetIndexScalarTuples(this ComplexVector vector)
    {
        return vector.Storage.EnumerateNonZeroIndexed();
    }

    /// <summary>
    /// Yields (index, value) for all entries where the absolute value exceeds the zeroTolerance.
    /// </summary>
    public static IEnumerable<(int, Complex)> GetIndexScalarTuples(this ComplexVector vector, double zeroTolerance)
    {
        if (vector == null)
            throw new ArgumentNullException(nameof(vector));

        if (zeroTolerance < 0)
            zeroTolerance = -zeroTolerance;

        // Similarly, this natively routes through SparseVectorStorage if applicable,
        // avoiding O(N) iteration when the vector only has a few non-zero elements.
        foreach (var (index, value) in vector.EnumerateIndexed(Zeros.AllowSkip))
        {
            if (value.Magnitude > zeroTolerance)
                yield return (index, value);
        }
    }

    /// <summary>
    /// Yields (row, column, value) for all entries where the absolute value exceeds the zeroTolerance.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<(int, int, double)> GetIndexScalarTuples(this RealMatrix vector)
    {
        return vector.Storage.EnumerateNonZeroIndexed();
    }

    /// <summary>
    /// Yields (row, column, value) for all entries where the absolute value exceeds the zeroTolerance.
    /// </summary>
    public static IEnumerable<(int, int, double)> GetIndexScalarTuples(this RealMatrix matrix, double zeroTolerance)
    {
        if (matrix == null)
            throw new ArgumentNullException(nameof(matrix));

        if (zeroTolerance < 0)
            zeroTolerance = -zeroTolerance;

        // Zeros.AllowSkip is the magic here. For SparseMatrix, it skips unallocated 
        // regions entirely at the storage level, resulting in massive speedups.
        foreach (var (row, col, value) in matrix.EnumerateIndexed(Zeros.AllowSkip))
        {
            if (Math.Abs(value) > zeroTolerance)
                yield return (row, col, value);
        }
    }

    /// <summary>
    /// Yields (row, column, value) for all entries where the absolute value exceeds the zeroTolerance.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<(int, int, Complex)> GetIndexScalarTuples(this ComplexMatrix vector)
    {
        return vector.Storage.EnumerateNonZeroIndexed();
    }

    /// <summary>
    /// Yields (row, column, value) for all entries where the absolute value exceeds the zeroTolerance.
    /// </summary>
    public static IEnumerable<(int, int, Complex)> GetIndexScalarTuples(this ComplexMatrix matrix, double zeroTolerance)
    {
        if (matrix == null)
            throw new ArgumentNullException(nameof(matrix));

        if (zeroTolerance < 0)
            zeroTolerance = -zeroTolerance;

        // Zeros.AllowSkip is the magic here. For SparseMatrix, it skips unallocated 
        // regions entirely at the storage level, resulting in massive speedups.
        foreach (var (row, col, value) in matrix.EnumerateIndexed(Zeros.AllowSkip))
        {
            if (value.Magnitude > zeroTolerance)
                yield return (row, col, value);
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D ToVector2D(this RealVector vector)
    {
        return LinFloat64Vector2D.Create(
            vector[0],
            vector[1]
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector3D ToVector3D(this RealVector vector)
    {
        return LinFloat64Vector3D.Create(
            vector[0],
            vector[1],
            vector[2]
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D ToVector4D(this RealVector vector)
    {
        return LinFloat64Vector4D.Create(
            vector[0],
            vector[1],
            vector[2],
            vector[3]
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector ToVectorNd(this RealVector vector)
    {
        return vector.ToArray().ToLinVector();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static XGaFloat64Vector ToXGaVector(this RealVector vector, XGaFloat64Processor processor)
    {
        var composer = processor.CreateVectorComposer();

        foreach (var (index, scalar) in vector.Storage.EnumerateNonZeroIndexed())
            composer.SetVectorTerm(index, scalar);

        return composer.GetVector();
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    // ReSharper disable once InconsistentNaming
    public static Matrix4x4 ToSystemNumericsMatrix4x4(this RealMatrix array)
    {
        return new Matrix4x4(
            (float)array[0, 0], (float)array[0, 1], (float)array[0, 2], (float)array[0, 3],
            (float)array[1, 0], (float)array[1, 1], (float)array[1, 2], (float)array[1, 3],
            (float)array[2, 0], (float)array[2, 1], (float)array[2, 2], (float)array[2, 3],
            (float)array[3, 0], (float)array[3, 1], (float)array[3, 2], (float)array[3, 3]
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<RealVector> Rows(this RealMatrix matrix)
    {
        return matrix.EnumerateRows();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<RealVector> Columns(this RealMatrix matrix)
    {
        return matrix.EnumerateColumns();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<ComplexVector> Rows(this ComplexMatrix matrix)
    {
        return matrix.EnumerateRows();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<ComplexVector> Columns(this ComplexMatrix matrix)
    {
        return matrix.EnumerateColumns();
    }


    public static IEnumerable<LinFloat64Vector> RowsToLinVectors(this RealMatrix matrix)
    {
        foreach (var vector in matrix.EnumerateRows())
        {
            var composer = LinFloat64VectorComposer.Create();

            foreach (var (index, scalar) in vector.GetIndexScalarTuples()) 
                composer.SetTerm(index, scalar);

            yield return composer.GetVector();
        }
    }

    public static IEnumerable<LinFloat64Vector> ColumnsToLinVectors(this RealMatrix matrix)
    {
        foreach (var vector in matrix.EnumerateColumns())
        {
            var composer = LinFloat64VectorComposer.Create();

            foreach (var (index, scalar) in vector.GetIndexScalarTuples())
                composer.SetTerm(index, scalar);

            yield return composer.GetVector();
        }
    }


    /// <summary>
    /// Helper to ensure we don't trim more than we have, or try to create a 0x0 matrix.
    /// </summary>
    /// <param name="trimCount"></param>
    /// <param name="dimensionSize"></param>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    /// <exception cref="ArgumentException"></exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ValidateTrim(int trimCount, int dimensionSize)
    {
        if (trimCount < 0)
            throw new ArgumentOutOfRangeException(nameof(trimCount), "Trim count must be non-negative.");

        if (trimCount >= dimensionSize)
            throw new ArgumentException("Cannot trim all elements. MathNet matrices must have at least dimension size 1.");
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealVector TrimStart(this RealVector vector, int trimCount)
    {
        ValidateTrim(trimCount, vector.Count);

        // SubVector extracts a region: (startIndex, length)
        return trimCount == 0 
            ? vector.Clone() 
            : vector.SubVector(trimCount, vector.Count - trimCount);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealVector TrimEnd(this RealVector vector, int trimCount)
    {
        ValidateTrim(trimCount, vector.Count);

        return trimCount == 0 
            ? vector.Clone() 
            : vector.SubVector(0, vector.Count - trimCount);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexVector TrimStart(this ComplexVector vector, int trimCount)
    {
        ValidateTrim(trimCount, vector.Count);

        // SubVector extracts a region: (startIndex, length)
        return trimCount == 0
            ? vector.Clone()
            : vector.SubVector(trimCount, vector.Count - trimCount);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexVector TrimEnd(this ComplexVector vector, int trimCount)
    {
        ValidateTrim(trimCount, vector.Count);

        return trimCount == 0
            ? vector.Clone()
            : vector.SubVector(0, vector.Count - trimCount);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix TrimRowsStart(this RealMatrix matrix, int trimCount)
    {
        ValidateTrim(trimCount, matrix.RowCount);

        // SubMatrix extracts a region: (rowIndex, rowCount, columnIndex, columnCount)
        return trimCount == 0 
            ? matrix.Clone() 
            : matrix.SubMatrix(trimCount, matrix.RowCount - trimCount, 0, matrix.ColumnCount);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix TrimRowsEnd(this RealMatrix matrix, int trimCount)
    {
        ValidateTrim(trimCount, matrix.RowCount);

        return trimCount == 0 
            ? matrix.Clone() 
            : matrix.SubMatrix(0, matrix.RowCount - trimCount, 0, matrix.ColumnCount);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix TrimColumnsStart(this RealMatrix matrix, int trimCount)
    {
        ValidateTrim(trimCount, matrix.ColumnCount);

        return trimCount == 0 
            ? matrix.Clone() 
            : matrix.SubMatrix(0, matrix.RowCount, trimCount, matrix.ColumnCount - trimCount);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix TrimColumnsEnd(this RealMatrix matrix, int trimCount)
    {
        ValidateTrim(trimCount, matrix.ColumnCount);

        return trimCount == 0 
            ? matrix.Clone() 
            : matrix.SubMatrix(0, matrix.RowCount, 0, matrix.ColumnCount - trimCount);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexMatrix TrimRowsStart(this ComplexMatrix matrix, int trimCount)
    {
        ValidateTrim(trimCount, matrix.RowCount);

        // SubMatrix extracts a region: (rowIndex, rowCount, columnIndex, columnCount)
        return trimCount == 0
            ? matrix.Clone()
            : matrix.SubMatrix(trimCount, matrix.RowCount - trimCount, 0, matrix.ColumnCount);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexMatrix TrimRowsEnd(this ComplexMatrix matrix, int trimCount)
    {
        ValidateTrim(trimCount, matrix.RowCount);

        return trimCount == 0
            ? matrix.Clone()
            : matrix.SubMatrix(0, matrix.RowCount - trimCount, 0, matrix.ColumnCount);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexMatrix TrimColumnsStart(this ComplexMatrix matrix, int trimCount)
    {
        ValidateTrim(trimCount, matrix.ColumnCount);

        return trimCount == 0
            ? matrix.Clone()
            : matrix.SubMatrix(0, matrix.RowCount, trimCount, matrix.ColumnCount - trimCount);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexMatrix TrimColumnsEnd(this ComplexMatrix matrix, int trimCount)
    {
        ValidateTrim(trimCount, matrix.ColumnCount);

        return trimCount == 0
            ? matrix.Clone()
            : matrix.SubMatrix(0, matrix.RowCount, 0, matrix.ColumnCount - trimCount);
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseMatrix ToMathNetDenseMatrix(this int[,] array)
    {
        return RealDenseMatrix.Create(
            array.GetLength(0),
            array.GetLength(1),
            (i, j) => array[i, j]
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseMatrix ToMathNetDenseMatrix(this double[,] array)
    {
        return RealDenseMatrix.OfArray(array);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexDenseMatrix ToMathNetDenseMatrix(this Complex[,] array)
    {
        return ComplexDenseMatrix.OfArray(array);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseMatrix ColumnsToMathNetDenseMatrix(this IReadOnlyList<XGaFloat64Vector> vectorList, int rowCount)
    {
        return RealDenseMatrix.OfColumnVectors(
            vectorList.Select(v => v.VectorToSparseMathNetVector(rowCount))
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealSparseMatrix ToMathNetSparseMatrix(this int[,] array)
    {
        return RealSparseMatrix.Create(
            array.GetLength(0),
            array.GetLength(1),
            (i, j) => array[i, j]
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealSparseMatrix ToMathNetSparseMatrix(this double[,] array)
    {
        return RealSparseMatrix.OfArray(array);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexSparseMatrix ToMathNetSparseMatrix(this Complex[,] array)
    {
        return ComplexSparseMatrix.OfArray(array);
    }


    public static double[,] RowsToArray2D(this IReadOnlyList<RealVector> vectorList, int colCount)
    {
        var rowCount = vectorList.Count;
        var array = new double[rowCount, colCount];

        for (var row = 0; row < rowCount; row++)
        {
            var vector = vectorList[row];

            foreach (var (col, value) in vector.EnumerateIndexed()) 
                array[row, col] = value;
        }

        return array;
    }

    public static double[,] ColumnsToArray2D(this IReadOnlyList<RealVector> vectorList, int rowCount)
    {
        var colCount = vectorList.Count;
        var array = new double[rowCount, colCount];

        for (var col = 0; col < colCount; col++)
        {
            var vector = vectorList[col];

            foreach (var (row, value) in vector.EnumerateIndexed())
                array[row, col] = value;
        }

        return array;
    }

    public static IEnumerable<RealVector> RowsToMathNetVectors(this double[,] array)
    {
        var (rowCount, _) = array.Size();

        for (var row = 0; row < rowCount; row++)
        {
            var i = row;

            yield return RealVector.Build.Dense(
                rowCount,
                j => array[i, j]
            );
        }
    }

    public static IEnumerable<RealVector> ColumnsToMathNetVectors(this double[,] array)
    {
        var (rowCount, colCount) = array.Size();

        for (var col = 0; col < colCount; col++)
        {
            var j = col;

            yield return RealVector.Build.Dense(
                rowCount, 
                i => array[i, j]
            );
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseMatrix ToDenseDiagonalMatrix(this RealVector vector)
    {
        return (RealDenseMatrix)RealDenseMatrix.Build.DenseOfDiagonalVector(vector);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexDenseMatrix ToComplexDenseDiagonalMatrix(this RealVector vector)
    {
        return (ComplexDenseMatrix)ComplexDenseMatrix.Build.DenseOfDiagonalVector(vector.ToComplex());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexDenseMatrix ToDenseDiagonalMatrix(this ComplexVector vector)
    {
        return (ComplexDenseMatrix)ComplexDenseMatrix.Build.DenseOfDiagonalVector(vector);
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealSparseMatrix ToSparseDiagonalMatrix(this RealVector vector)
    {
        return (RealSparseMatrix)RealSparseMatrix.Build.SparseOfDiagonalVector(vector);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexSparseMatrix ToComplexSparseDiagonalMatrix(this RealVector vector)
    {
        return (ComplexSparseMatrix)ComplexSparseMatrix.Build.SparseOfDiagonalVector(vector.ToComplex());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexSparseMatrix ToSparseDiagonalMatrix(this ComplexVector vector)
    {
        return (ComplexSparseMatrix)ComplexSparseMatrix.Build.SparseOfDiagonalVector(vector);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseMatrix ToDense(this RealMatrix vector)
    {
        return vector as RealDenseMatrix ?? RealDenseMatrix.OfMatrix(vector);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexDenseMatrix ToDense(this ComplexMatrix vector)
    {
        return vector as ComplexDenseMatrix ?? ComplexDenseMatrix.OfMatrix(vector);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealSparseMatrix ToSparse(this RealMatrix vector)
    {
        return vector as RealSparseMatrix ?? RealSparseMatrix.OfMatrix(vector);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ComplexSparseMatrix ToSparse(this ComplexMatrix vector)
    {
        return vector as ComplexSparseMatrix ?? ComplexSparseMatrix.OfMatrix(vector);
    }
    
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SwapRowsAndCols(this RealDenseMatrix matrix, int idx1, int idx2)
    {
        if (idx1 == idx2) return;
            
        // Swap Rows
        var tempRow = matrix.Row(idx1);
        matrix.SetRow(idx1, matrix.Row(idx2));
        matrix.SetRow(idx2, tempRow);

        // Swap Cols (Maintains congruency P * A * P^T)
        var tempCol = matrix.Column(idx1);
        matrix.SetColumn(idx1, matrix.Column(idx2));
        matrix.SetColumn(idx2, tempCol);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void RemoveSmallScalars(this RealVector vector, double tolerance = Float64Utils.DefaultTolerance)
    {
        vector.CoerceZero(tolerance);
    }
        
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void RemoveSmallScalars(this ComplexVector vector, double tolerance = Float64Utils.DefaultTolerance)
    {
        vector.CoerceZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void RemoveSmallScalars(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        matrix.CoerceZero(tolerance);
    }
        
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void RemoveSmallScalars(this ComplexMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        matrix.CoerceZero(tolerance);
    }
    
    /// <summary>
    /// Performs a high-performance in-place Rank-1 Update: matrix = alpha * x * yT + matrix.
    /// Optimized for DenseColumnMajorMatrixStorage (standard in MathNet).
    /// </summary>
    public static void Rank1Update(this RealMatrix matrix, double alpha, RealVector x, RealVector y)
    {
        if (alpha == 0.0) return;

        // 1. Optimized Path: Raw Array Access (SIMD-friendly)
        // Corrected Class Name: DenseColumnMajorMatrixStorage
        if (matrix.Storage is DenseColumnMajorMatrixStorage<double> mStorage &&
            x.Storage is DenseVectorStorage<double> xStorage &&
            y.Storage is DenseVectorStorage<double> yStorage)
        {
            var mData = mStorage.Data;
            var xData = xStorage.Data;
            var yData = yStorage.Data;

            var rows = matrix.RowCount;
            var cols = matrix.ColumnCount;

            // Math.NET uses Flat Arrays for storage. 
            // Ensure we don't go out of bounds if the storage is larger than the matrix (padding)
            // though standard DenseMatrix usually fits tightly.
            
            for (var j = 0; j < cols; j++)
            {
                var yVal = yData[j];
                if (yVal == 0.0) continue;

                var scalar = alpha * yVal;
                var colOffset = j * rows; 

                // Hot loop: The JIT can vectorize this effectively
                for (var i = 0; i < rows; i++) 
                    mData[colOffset + i] += scalar * xData[i];
            }
        }
        // 2. Optimized Fallback Path: Allocation-Free Loops
        else
        {
            var rows = matrix.RowCount;
            var cols = matrix.ColumnCount;

            for (var j = 0; j < cols; j++)
            {
                var yVal = y[j];
                if (yVal == 0.0) continue;

                var scalar = alpha * yVal;

                for (var i = 0; i < rows; i++)
                {
                    // Direct indexing is slower than raw array but faster than vector ops
                    // because it avoids allocating new Vector objects.
                    matrix[i, j] += scalar * x[i];
                }
            }
        }
    }
    
    /// <summary>
    /// Performs the operation result = vector^T * matrix (Left Multiplication).
    /// Optimized for column-major memory access to avoid allocations.
    /// </summary>
    public static void LeftMultiply(this RealVector vector, RealMatrix matrix, RealVector result)
    {
        var rows = matrix.RowCount;
        var cols = matrix.ColumnCount;

        if (rows != vector.Count || cols != result.Count)
            throw new ArgumentException("Matrix and Vector dimensions must be compatible for multiplication.");

        // High-performance path for Dense types using direct array access
        if (vector.Storage is DenseVectorStorage<double> vSource &&
            matrix.Storage is DenseColumnMajorMatrixStorage<double> mSource &&
            result.Storage is DenseVectorStorage<double> rSource)
        {
            var vData = vSource.Data;
            var mData = mSource.Data;
            var rData = rSource.Data;

            for (var j = 0; j < cols; j++)
            {
                var sum = 0.0;
                var colOffset = j * rows;
                for (var i = 0; i < rows; i++)
                {
                    sum += vData[i] * mData[colOffset + i];
                }
                rData[j] = sum;
            }
            return;
        }

        // Fallback for general Matrix/Vector types (Sparse, etc.)
        for (var j = 0; j < cols; j++)
        {
            var sum = 0.0;
            for (var i = 0; i < rows; i++) 
                sum += vector[i] * matrix[i, j];
            result[j] = sum;
        }
    }


    public static RealVector AppendOne(this RealVector vector)
    {
        var n = vector.Count;
        var newVector = RealVector.Build.SameAs(vector, n + 1);

        newVector.SetSubVector(0, n, vector);
        newVector[n] = 1d;

        return newVector;
    }

    public static RealVector AppendOnes(this RealVector vector, int count)
    {
        if (count < 0)
            throw new ArgumentOutOfRangeException(nameof(count), "Count must be non-negative.");

        if (count == 0)
            return vector.Clone();

        // 1. Create a new vector of the target size. 
        // Build.SameAs preserves the storage type (Dense/Sparse).
        var newVector = RealVector.Build.SameAs(
            vector,
            vector.Count + count
        );

        // 2. Insert the original vector into the new one starting at index 0.
        // SetSubVector routes to the underlying storage provider to 
        // perform optimized memory copies (Array.Copy for dense vectors).
        newVector.SetSubVector(0, vector.Count, vector);
        newVector.SetSubVector(vector.Count, count, RealVector.Build.Dense(count, 1d));

        // 3. The remaining trailing items are natively zero-filled.
        return newVector;
    }

    public static RealVector AppendZeros(this RealVector vector, int count)
    {
        if (count < 0)
            throw new ArgumentOutOfRangeException(nameof(count), "Count must be non-negative.");

        if (count == 0)
            return vector.Clone();

        // 1. Create a new vector of the target size. 
        // Build.SameAs preserves the storage type (Dense/Sparse).
        var newVector = RealVector.Build.SameAs(
            vector,
            vector.Count + count
        );

        // 2. Insert the original vector into the new one starting at index 0.
        // SetSubVector routes to the underlying storage provider to 
        // perform optimized memory copies (Array.Copy for dense vectors).
        newVector.SetSubVector(0, vector.Count, vector);

        // 3. The remaining trailing items are natively zero-filled.
        return newVector;
    }

    public static RealVector PrependZeros(this RealVector vector, int count)
    {
        if (count < 0)
            throw new ArgumentOutOfRangeException(nameof(count), "Count must be non-negative.");

        if (count == 0)
            return vector.Clone();

        // 1. Create the expanded container.
        var newVector = RealVector.Build.SameAs(
            vector,
            vector.Count + count
        );

        // 2. Insert the original vector offset by 'count'.
        // This shifts the data to the right, leaving the front empty.
        newVector.SetSubVector(count, vector.Count, vector);

        // 3. The leading items remain untouched and are natively zero-filled.
        return newVector;
    }


    public static RealMatrix AppendZeroRows(this RealMatrix matrix, int rowCount)
    {
        if (rowCount < 0)
            throw new ArgumentOutOfRangeException(nameof(rowCount), "Row count must be non-negative.");

        if (rowCount == 0)
            return matrix.Clone();

        // 1. Create a new matrix of the target size. 
        // Build.SameAs preserves the storage type (Dense/Sparse) and the precision.
        var newMatrix = RealMatrix.Build.SameAs(
            matrix,
            matrix.RowCount + rowCount,
            matrix.ColumnCount
        );

        // 2. Perform a block-copy of the original data.
        newMatrix.SetSubMatrix(0, 0, matrix);

        // 3. The remaining rows are automatically initialized to zero 
        // by the .NET runtime (for Dense) or left empty (for Sparse).
        return newMatrix;
    }

    public static RealMatrix AppendZeroColumns(this RealMatrix matrix, int columnCount)
    {
        if (columnCount < 0)
            throw new ArgumentOutOfRangeException(nameof(columnCount), "Column count must be non-negative.");

        if (columnCount == 0)
            return matrix.Clone();

        // 1. Create the expanded container. 
        // SameAs ensures we don't accidentally convert a Sparse matrix to Dense.
        var newMatrix = RealMatrix.Build.SameAs(
            matrix,
            matrix.RowCount,
            matrix.ColumnCount + columnCount
        );

        // 2. Optimized block copy.
        newMatrix.SetSubMatrix(0, 0, matrix);

        // 3. New columns are already zero-filled by the .NET runtime.
        return newMatrix;
    }

    public static RealMatrix PrependZeroRows(this RealMatrix matrix, int rowCount)
    {
        if (rowCount < 0)
            throw new ArgumentOutOfRangeException(nameof(rowCount), "Row count must be non-negative.");

        if (rowCount == 0)
            return matrix.Clone();

        // 1. Create a new matrix of the target size. 
        var newMatrix = RealMatrix.Build.SameAs(
            matrix,
            matrix.RowCount + rowCount,
            matrix.ColumnCount
        );

        // 2. Insert the original matrix at a row offset.
        // SetSubMatrix routes to the underlying storage provider to 
        // perform optimized memory copies (avoiding scalar loops).
        newMatrix.SetSubMatrix(rowCount, 0, matrix);

        // 3. The top rows remain untouched and are natively zero-filled.
        return newMatrix;
    }

    public static RealMatrix PrependZeroColumns(this RealMatrix matrix, int columnCount)
    {
        if (columnCount < 0)
            throw new ArgumentOutOfRangeException(nameof(columnCount), "Column count must be non-negative.");

        if (columnCount == 0)
            return matrix.Clone();

        // 1. Create the expanded container. 
        var newMatrix = RealMatrix.Build.SameAs(
            matrix,
            matrix.RowCount,
            matrix.ColumnCount + columnCount
        );

        // 2. Insert the original matrix at a column offset.
        // Because MathNet Dense matrices are column-major, shifting columns 
        // to the right is highly contiguous and fast in memory.
        newMatrix.SetSubMatrix(0, columnCount, matrix);

        // 3. The left columns remain untouched and are natively zero-filled.
        return newMatrix;
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetAngleCos(this RealVector vector1, RealVector vector2)
    {
        return vector1.DotProduct(vector2) / 
               (vector1.L2NormSquared() * vector2.L2NormSquared()).Sqrt();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetAngleCos(this RealVector vector1, RealVector vector2, bool assumeUnitVectors)
    {
        var v12Sp = vector1.DotProduct(vector2);

        return assumeUnitVectors
            ? v12Sp
            : v12Sp / (vector1.L2NormSquared() * vector2.L2NormSquared()).Sqrt();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetAngle(this RealVector vector1, RealVector vector2)
    {
        return vector1
            .GetAngleCos(vector2)
            .CosToPolarAngle();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetAngle(this RealVector vector1, RealVector vector2, bool assumeUnitVectors)
    {
        return vector1
            .GetAngleCos(vector2, assumeUnitVectors)
            .CosToPolarAngle();
    }

    
    public static string ToMatlabText(this RealMatrix matrix)
    {
        var composer = new StringBuilder();

        composer.AppendLine("[");

        for (var rowIndex = 0; rowIndex < matrix.RowCount; rowIndex++)
        {
            if (rowIndex > 0) composer.AppendLine(";");

            composer.Append("   ");

            for (var colIndex = 0; colIndex < matrix.ColumnCount; colIndex++)
            {
                if (colIndex > 0) composer.Append(", ");

                composer.Append(
                    matrix[rowIndex, colIndex].ToString("G")
                );
            }
        }

        composer.AppendLine();
        composer.AppendLine("]");

        return composer.ToString();
    }


    /// <summary>
    /// Standard efficient way to get parity from a MathNet Permutation
    /// </summary>
    /// <param name="p"></param>
    /// <returns></returns>
    public static int GetParity(this Permutation p)
    {
        var n = p.Dimension;
        var visited = new bool[n];
        var swaps = 0;

        for (var i = 0; i < n; i++)
        {
            if (visited[i]) continue;

            // Trace the cycle
            var curr = i;
            var cycleLen = 0;
            while (!visited[curr])
            {
                visited[curr] = true;
                curr = p[curr]; // Use the indexer
                cycleLen++;
            }

            // A cycle of length L is made of (L - 1) swaps
            swaps += cycleLen - 1;
        }

        // Sign is -1 if swaps is odd, +1 if even
        return swaps % 2 == 0 ? 1 : -1;
    }
}