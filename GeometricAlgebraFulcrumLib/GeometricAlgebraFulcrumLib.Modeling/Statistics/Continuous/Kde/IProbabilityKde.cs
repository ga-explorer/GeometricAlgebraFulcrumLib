using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;

namespace GeometricAlgebraFulcrumLib.Modeling.Statistics.Continuous.Kde;

public interface IProbabilityKde
{
    double Pdf(double x);

    double PdfLog(double x);

    double PdfDerivative1(double x);

    double PdfDerivative2(double x);

    double Cdf(double x);

    double Quantile(double p, int maxIterations = 50, double tolerance = Float64Utils.DefaultTolerance);
}