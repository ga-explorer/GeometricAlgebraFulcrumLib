namespace GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier;

public readonly struct CurveCurveDistanceResult(double distance, double t, double s, double[] p1, double[] p2)
{
    public double Distance { get; } = distance;
    public double T { get; } = t;
    public double S { get; } = s;
    public double[] Point1 { get; } = p1;
    public double[] Point2 { get; } = p2;
}