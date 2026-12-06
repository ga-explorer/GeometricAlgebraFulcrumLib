namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators;

public sealed class ContinuousSimulator(
    List<Oscillator> oscillators,
    Func<int, int, double> coupling)
{
    public void Step(double dt)
    {
        var n = oscillators.Count;
        var fired = new List<int>();

        for (var i = 0; i < n; i++)
        {
            oscillators[i].Phase += dt;
            if (oscillators[i].Phase >= 1.0)
            {
                oscillators[i].Phase = 0;
                fired.Add(i);
            }
        }

        foreach (var j in fired)
        {
            for (var i = 0; i < n; i++)
            {
                if (i == j) continue;
                oscillators[i].Phase += coupling(j, i);
            }
        }
    }
}