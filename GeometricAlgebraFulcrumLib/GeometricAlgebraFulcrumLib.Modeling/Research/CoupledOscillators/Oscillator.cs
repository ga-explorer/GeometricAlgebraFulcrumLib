namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators;

public sealed class Oscillator(int id, Random rng)
{
    public int Id { get; } = id;
    public double Phase { get; set; } = rng.NextDouble();
}