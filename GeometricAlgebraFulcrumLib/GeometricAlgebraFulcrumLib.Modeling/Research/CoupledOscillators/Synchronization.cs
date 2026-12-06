namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators;

public static class Synchronization
{
    public static bool AreSynchronized(double a, double b, double tol = 1e-6)
    {
        return Math.Abs(a - b) < tol;
    }
}