namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators.Gemini;

/// <summary>
/// Configuration for the SOON algorithm.
/// </summary>
public class SoonConfig
{
    /// <summary>
    /// Resolution parameter (delta_0). Determines the size of the clusters.
    /// Smaller values yield more clusters. [cite: 324]
    /// </summary>
    public double Delta0 { get; set; } = 0.2;

    /// <summary>
    /// Maximum Excitatory Coupling Strength. [cite: 324]
    /// </summary>
    public double Ce { get; set; } = 0.1;

    /// <summary>
    /// Maximum Inhibitory Coupling Strength. [cite: 324]
    /// </summary>
    public double Ci { get; set; } = 0.05;

    public int MaxIterations { get; set; } = 1000;
        
    /// <summary>
    /// Distance Metric (Strategy).
    /// </summary>
    public IDistanceMetric Metric { get; set; } = new L1Distance();
}