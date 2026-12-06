namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators;

public sealed class LearnableCoupling(double alpha, double beta, double theta) : IDifferentiableCoupling
{
    public double Alpha { get; private set; } = alpha;
    public double Beta { get; private set; } = beta;
    public double Theta { get; private set; } = theta;

    public double Value(double d)
    {
        return Alpha * Math.Tanh(Beta * (Theta - d));
    }

    public void Update(double d, bool synchronized, double lr)
    {
        var y = Math.Tanh(Beta * (Theta - d));
        var gradAlpha = synchronized ? y : -y;
        var gradBeta = Alpha * (1 - y * y) * (Theta - d);
        var gradTheta = Alpha * Beta * (1 - y * y);

        Alpha += lr * gradAlpha;
        Beta += lr * gradBeta;
        Theta += lr * gradTheta;
    }
}