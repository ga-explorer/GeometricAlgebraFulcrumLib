namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators;

public sealed class RelationalCoupling(
    double[,] distances,
    double theta,
    double ce,
    double ci)
    : ICouplingFunction
{
    public double Compute(int i, int j)
    {
        if (i == j) return 0.0;

        var r = distances[i, j];

        if (r <= theta)
        {
            var t = 1.0 - r / theta;
            return ce * t * t;
        }
        else
        {
            var t = (r - theta) / (1.0 - theta);
            return -ci * t * t;
        }
    }
}