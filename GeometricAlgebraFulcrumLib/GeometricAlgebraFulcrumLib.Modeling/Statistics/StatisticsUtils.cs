using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Storage;

namespace GeometricAlgebraFulcrumLib.Modeling.Statistics;

public static class StatisticsUtils
{
    /// <summary>
    /// Computes the unbiased sample covariance matrix. 
    /// Automatically selects the most efficient algorithm based on input type.
    /// </summary>
    public static Matrix<double> GetCovarianceMatrix(this IEnumerable<Vector<double>> samples)
    {
        if (samples == null) 
            throw new ArgumentNullException(nameof(samples));

        // 1. If the source is already in memory (List/Array), use the Batch method 
        //    because Matrix multiplication (BLAS) is significantly faster than loops.
        // 2. If it is a pure Enumerable (stream), use the Incremental method 
        //    to avoid loading everything into RAM.
        return samples is ICollection<Vector<double>> or IReadOnlyList<Vector<double>> 
            ? samples.GetCovarianceMatrixBatch() 
            : samples.GetCovarianceMatrixIncremental();
    }

    /// <summary>
    /// Computes covariance using optimized Matrix operations (High Performance, High Memory).
    /// Best for datasets that fit comfortably in RAM.
    /// </summary>
    private static Matrix<double> GetCovarianceMatrixBatch(this IEnumerable<Vector<double>> samples)
    {
        // Materialize strictly once
        var sampleList = samples as IList<Vector<double>> ?? samples.ToList();
        var n = sampleList.Count;

        if (n < 2)
            throw new ArgumentException("At least two samples are required.", nameof(samples));

        // Validating dimensions on the first item vs the rest is implicit in DenseOfRowVectors
        // (MathNet will throw if rows are uneven, which is desired).
        
        // Build X (n x d)
        var x = Matrix<double>.Build.DenseOfRowVectors(sampleList);

        // Center the matrix (X - Mean)
        // Optimization: Calculate column means and subtract in-place or via broadcasting
        var columnMeans = x.ColumnSums();
        columnMeans.Divide(n, columnMeans); // In-place division

        // Subtract mean from every row. 
        // We iterate raw storage if possible for speed, or use Row enumerator.
        for (var i = 0; i < x.RowCount; i++)
        {
            var row = x.Row(i);
            row.Subtract(columnMeans, row); // In-place subtraction
            x.SetRow(i, row);
        }

        // Covariance = (X^T * X) / (n - 1)
        // TransposeThisAndMultiply uses optimized BLAS (dgemm)
        var covariance = x.TransposeThisAndMultiply(x);
        covariance.Multiply(1.0 / (n - 1), covariance);

        return covariance;
    }

    /// <summary>
    /// Computes covariance using Welford's Online Algorithm (Lower Speed, O(d^2) Memory).
    /// Optimized to minimize allocations (GC pressure). Best for large streams.
    /// </summary>
    private static Matrix<double> GetCovarianceMatrixIncremental(this IEnumerable<Vector<double>> samples)
    {
        using var enumerator = samples.GetEnumerator();
        
        if (!enumerator.MoveNext())
            throw new ArgumentException("Collection is empty.", nameof(samples));

        var first = enumerator.Current;
        var dim = first.Count;
        
        // Storage for Mean and M2 (Sum of squares of differences)
        // We use raw arrays for tight-loop performance to bypass indexer overhead.
        var mean = new double[dim];
        var m2 = new double[dim * dim]; // Flattens the d*d matrix
        var deltaBuffer = new double[dim]; // Reusable buffer to avoid allocations
        
        // Initialize with first sample
        // Note: For Welford, we can start n=1 with mean=x1, m2=0
        if (first.Storage is DenseVectorStorage<double> denseFirst)
        {
            Array.Copy(denseFirst.Data, mean, dim);
        }
        else
        {
            // Fallback for sparse vectors
            for(var i=0; i<dim; i++) mean[i] = first[i]; 
        }

        long n = 1;

        while (enumerator.MoveNext())
        {
            var sample = enumerator.Current;
            if (sample.Count != dim)
                throw new ArgumentException($"Sample dimension mismatch. Expected {dim}, found {sample.Count}.");

            n++;
            var invN = 1.0 / n;
            
            // Get raw access to sample data for speed
            // (Assuming dense vectors; if sparse, utilize high-level accessors)
            var sampleData = sample.Storage as DenseVectorStorage<double>;
            var rawSample = sampleData?.Data; 

            // Welford Update:
            // delta = x - mean
            // mean += delta / n
            // M2 += delta * (x - newMean)^T 
            // *Optimization: delta * (x - newMean) is equivalent to OuterProduct(delta, delta_new)
            
            for (var i = 0; i < dim; i++)
            {
                var x_i = rawSample != null ? rawSample[i] : sample[i];
                var oldMean = mean[i];
                
                // Delta (x - mean)
                var delta = x_i - oldMean;
                
                // Update Mean
                mean[i] += delta * invN;
                
                // We need (x - newMean) for the second part of the product
                // (x - newMean) = (x - (oldMean + delta/n)) = delta - delta/n = delta * (1 - 1/n)
                // However, storing 'delta' in a buffer is safer for the cross loop
                deltaBuffer[i] = delta; 
            }

            // Update M2 Matrix (Symmetric update)
            // M2[i,j] += delta[i] * (sample[j] - mean[j])
            // Note: mean[j] is arguably the NEW mean at this point in code execution
            for (var i = 0; i < dim; i++)
            {
                var dev_i = deltaBuffer[i]; // (x_i - oldMean_i)
                
                // Optimization: Update only upper triangle + diagonal
                for (var j = i; j < dim; j++)
                {
                    var x_j = rawSample != null ? rawSample[j] : sample[j];
                    
                    // The second term in Welford is (x_j - newMean_j)
                    var dev_new_j = x_j - mean[j];

                    // Index mapping for flattened array: row * dim + col
                    m2[i * dim + j] += dev_i * dev_new_j;
                }
            }
        }

        if (n < 2)
            throw new ArgumentException("At least two samples are required.", nameof(samples));

        // Finalize Matrix
        var covariance = Matrix<double>.Build.Dense(dim, dim);
        var scale = 1.0 / (n - 1);
        
        for (var i = 0; i < dim; i++)
        {
            for (var j = i; j < dim; j++)
            {
                var val = m2[i * dim + j] * scale;
                covariance[i, j] = val;
                
                // Fill lower triangle
                if (i != j) covariance[j, i] = val;
            }
        }

        return covariance;
    }


    public static void UsageExample()
    {
        // Create sample data
        var samples = new List<Vector<double>>
        {
            Vector<double>.Build.DenseOfArray([1, 2, 3]),
            Vector<double>.Build.DenseOfArray([4, 5, 6]),
            Vector<double>.Build.DenseOfArray([7, 8, 9]),
            Vector<double>.Build.DenseOfArray([10, 11, 12])
        };

        // Compute covariance matrix
        var covarianceMatrix = samples.GetCovarianceMatrix();

        Console.WriteLine("Covariance Matrix:");
        Console.WriteLine(covarianceMatrix);

        // You can also use the alternative method:
        var covarianceMatrix2 = samples.GetCovarianceMatrixBatch();

        // Or for streaming data:
        var covarianceMatrix3 = samples.GetCovarianceMatrixIncremental();
    }
}
