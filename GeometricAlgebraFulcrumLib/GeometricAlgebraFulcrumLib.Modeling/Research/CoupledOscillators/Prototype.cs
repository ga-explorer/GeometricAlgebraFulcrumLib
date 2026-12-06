namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators;

public sealed class Prototype(double[] initial) : IAdaptivePrototype
{
    public double[] Center { get; private set; } = (double[])initial.Clone();

    public void Update(IEnumerable<double[]> samples)
    {
        var count = 0;
        var sum = new double[Center.Length];

        foreach (var x in samples)
        {
            for (var i = 0; i < Center.Length; i++)
                sum[i] += x[i];
            count++;
        }

        if (count == 0) return;

        for (var i = 0; i < Center.Length; i++)
            Center[i] = sum[i] / count;
    }
}