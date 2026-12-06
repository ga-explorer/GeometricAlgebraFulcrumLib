namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators.Gemini;

// ==================================================================================
// 2. EXTENDED OSCILLATOR GROUP
// Now supports Covariance and Inverse Covariance storage.
// ==================================================================================
public class ExtendedOscillatorGroup(int id, int dataIndex, double[] features, double initialPhase)
{
    public int Id { get; set; } = id;
    public List<int> MemberIndices { get; private set; } = [dataIndex];
    public double Phase { get; set; } = initialPhase;

    // Statistical Properties
    public double[] Mean { get; private set; } = (double[])features.Clone();
    public Matrix Covariance { get; private set; } = Matrix.Identity(features.Length);
    public Matrix InverseCovariance { get; private set; } = Matrix.Identity(features.Length);

    private const double B = 3.0;
    private readonly double _expBMinus1 = Math.Exp(B) - 1.0;

    // Initialize Covariance as Identity (spherical assumption for single point)
    // We use a small width to allow initial grouping

    public double GetStateVariable()
    {
        return (1.0 / B) * Math.Log(1.0 + _expBMinus1 * Phase);
    }

    public void SetPhaseFromState(double x)
    {
        var phi = (Math.Exp(B * x) - 1.0) / _expBMinus1;
        Phase = Math.Max(0.0, Math.Min(1.0, phi));
    }

    public void AddMembers(List<int> newMembers)
    {
        MemberIndices.AddRange(newMembers);
    }

    /// <summary>
    /// Recalculates Mean and Covariance Matrix based on current members.
    /// This corresponds to "Update prototype beta_k" in the paper (Section 4.2).
    /// </summary>
    public void UpdateStatistics(List<double[]> allData)
    {
        var dims = allData[0].Length;
        var n = MemberIndices.Count;
            
        // 1. Update Mean
        var newMean = new double[dims];
        foreach (var idx in MemberIndices)
        {
            for (var d = 0; d < dims; d++) newMean[d] += allData[idx][d];
        }
        for (var d = 0; d < dims; d++) newMean[d] /= n;
        Mean = newMean;

        // 2. Update Covariance
        // If N=1, we keep Identity (or small sphere) to avoid singularity
        if (n > 1)
        {
            var newCov = new Matrix(dims, dims);
            foreach (var idx in MemberIndices)
            {
                var point = allData[idx];
                for (var r = 0; r < dims; r++)
                {
                    for (var c = 0; c < dims; c++)
                    {
                        var devR = point[r] - Mean[r];
                        var devC = point[c] - Mean[c];
                        newCov.Data[r, c] += devR * devC;
                    }
                }
            }

            // Average + Regularization
            for (var r = 0; r < dims; r++)
            {
                for (var c = 0; c < dims; c++)
                {
                    newCov.Data[r, c] /= (n - 1); // Unbiased estimator
                    if (r == c) newCov.Data[r, c] += 0.01; // Regularization epsilon
                }
            }
            Covariance = newCov;
        }
        else
        {
            // Reset to regularized identity for single points
            Covariance = Matrix.Identity(dims);
            for(var i=0;i<dims;i++) Covariance.Data[i,i] = 0.01; 
        }

        // 3. Update Inverse
        InverseCovariance = Covariance.Inverse();
    }
}