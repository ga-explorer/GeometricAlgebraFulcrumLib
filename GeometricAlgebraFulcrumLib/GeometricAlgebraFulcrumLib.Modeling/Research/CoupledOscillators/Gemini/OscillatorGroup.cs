namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators.Gemini;

/// <summary>
/// Represents a group of synchronized oscillators. 
/// Initially, every data point is a group of size 1.
/// As per, merging groups reduces computational complexity.
/// </summary>
public class OscillatorGroup(int id, int dataIndex, double[] features, double initialPhase)
{
    public int Id { get; set; } = id;
    public List<int> MemberIndices { get; private set; } = [dataIndex];
    public double Phase { get; set; } = initialPhase; // The shared phase phi
    public double[] Centroid { get; private set; } = (double[])features.Clone(); // The prototype beta_k [cite: 393]

    // Function parameter b for concave down dynamics 
    private const double B = 3.0;
    private readonly double _expBMinus1 = Math.Exp(B) - 1.0;

    /// <summary>
    /// Calculates state variable x from phase phi using Eq 15: x = (1/b) * ln(1 + (e^b - 1)*phi)
    /// 
    /// </summary>
    public double GetStateVariable()
    {
        return (1.0 / B) * Math.Log(1.0 + _expBMinus1 * Phase);
    }

    /// <summary>
    /// Calculates phase phi from state variable x using inverse of Eq 15.
    /// </summary>
    public void SetPhaseFromState(double x)
    {
        // Inverse: phi = (exp(b*x) - 1) / (exp(b) - 1)
        var phi = (Math.Exp(B * x) - 1.0) / _expBMinus1;
            
        // Constrain to [0, 1]
        Phase = Math.Max(0.0, Math.Min(1.0, phi));
    }

    public void Merge(OscillatorGroup other)
    {
        // Combine members
        MemberIndices.AddRange(other.MemberIndices);

        // Update prototype (Centroid) - simple average strategy [cite: 410]
        // Note: In a production generic version, we might re-average based on original data
        // but for efficiency here we weight average the existing centroids.
        var n1 = MemberIndices.Count - other.MemberIndices.Count;
        var n2 = other.MemberIndices.Count;
            
        for(var i=0; i < Centroid.Length; i++)
        {
            Centroid[i] = ((Centroid[i] * n1) + (other.Centroid[i] * n2)) / (n1 + n2);
        }
    }
}