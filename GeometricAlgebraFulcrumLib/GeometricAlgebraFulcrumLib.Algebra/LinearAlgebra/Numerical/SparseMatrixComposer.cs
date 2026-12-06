using System.Runtime.CompilerServices;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;

using RealSparseMatrix = MathNet.Numerics.LinearAlgebra.Double.SparseMatrix;

/// <summary>
/// Highly optimized Dictionary of Keys (DOK) sparse matrix builder.
/// Double indexing (rows and cols) yields O(1) reads, writes, and dimension iterations.
/// </summary>
public sealed class SparseMatrixComposer
{
    public int Size { get; }
            
    internal readonly Dictionary<int, double>[] Rows;
    
    internal readonly Dictionary<int, double>[] Cols;
    
    public int NonZeroCount { get; private set; }
    
    public double Tolerance { get; }

    
    public SparseMatrixComposer(int size, double tolerance)
    {
        Size = size;
        Tolerance = tolerance;
        Rows = new Dictionary<int, double>[Size];
        Cols = new Dictionary<int, double>[Size];
        for (int i = 0; i < Size; i++)
        {
            Rows[i] = new Dictionary<int, double>();
            Cols[i] = new Dictionary<int, double>();
        }
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Get(int r, int c)
    {
        return Rows[r].TryGetValue(c, out double val) ? val : 0.0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Set(int r, int c, double val)
    {
        bool exists = Rows[r].ContainsKey(c);
        
        // Clean up exact/near zeros immediately to maintain true sparsity
        if (Math.Abs(val) <= Tolerance)
        {
            if (!exists) return;
            
            Rows[r].Remove(c);
            Cols[c].Remove(r);
            NonZeroCount--;
        }
        else
        {
            Rows[r][c] = val;
            Cols[c][r] = val;
            if (!exists) NonZeroCount++;
        }
    }

    public RealSparseMatrix ToMathNetSparseMatrix()
    {
        // Math.NET's .OfIndexed() takes an enumerable of coordinates and formats them into a CSC 
        // array in one pass. This completely avoids the O(N^2) penalty of building a CSC matrix manually.
        var tuples = new List<Tuple<int, int, double>>(NonZeroCount);
        for (int i = 0; i < Size; i++)
        {
            foreach (var kvp in Rows[i]) 
                tuples.Add(Tuple.Create(i, kvp.Key, kvp.Value));
        }
        
        return RealSparseMatrix.OfIndexed(Size, Size, tuples);
    }
}