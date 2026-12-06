namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators.Gemini;

// ==================================================================================
// 1. LINEAR ALGEBRA HELPER
// Minimal implementation for Matrix Inversion required by Mahalanobis Distance.
// ==================================================================================
public class Matrix(int rows, int cols)
{
    public double[,] Data = new double[rows, cols];
    public int Rows = rows, Cols = cols;

    public static Matrix Identity(int size)
    {
        var m = new Matrix(size, size);
        for (var i = 0; i < size; i++) m.Data[i, i] = 1.0;
        return m;
    }

    // Naive Gaussian elimination for inversion (sufficient for low-dim feature vectors)
    public Matrix Inverse()
    {
        if (Rows != Cols) throw new Exception("Matrix must be square");
        var n = Rows;
        var result = new double[n, n];
        var temp = (double[,])Data.Clone();

        // Init result as identity
        for (var i = 0; i < n; i++) result[i, i] = 1.0;

        for (var i = 0; i < n; i++)
        {
            // Pivot
            var pivot = temp[i, i];
            if (Math.Abs(pivot) < 1e-10) pivot = 1e-10; // Regularization for numerical stability

            for (var j = 0; j < n; j++)
            {
                temp[i, j] /= pivot;
                result[i, j] /= pivot;
            }

            for (var k = 0; k < n; k++)
            {
                if (k != i)
                {
                    var factor = temp[k, i];
                    for (var j = 0; j < n; j++)
                    {
                        temp[k, j] -= factor * temp[i, j];
                        result[k, j] -= factor * result[i, j];
                    }
                }
            }
        }
        return new Matrix(n, n) { Data = result };
    }
}