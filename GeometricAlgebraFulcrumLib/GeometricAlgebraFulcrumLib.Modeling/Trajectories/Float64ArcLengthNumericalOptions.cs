namespace GeometricAlgebraFulcrumLib.Modeling.Trajectories;

public class Float64ArcLengthNumericalOptions
{
    public Float64IntegrationMode IntegrationMode { get; set; } 
        = Float64IntegrationMode.GaussLegendre7;

    /// <summary>
    /// Relative difference tolerance (arcLength - chord) / chord 
    /// </summary>
    public double RelativeChordError
    {
        get;
        set
        {
            if (double.IsNaN(value) || value < 0)
                throw new ArgumentOutOfRangeException(nameof(value), "Value must be > 0");

            field = value;
        }
    } = 1e-4;

    public int MaxSimpsonRecursionDepth { get; set; } = 15;
}