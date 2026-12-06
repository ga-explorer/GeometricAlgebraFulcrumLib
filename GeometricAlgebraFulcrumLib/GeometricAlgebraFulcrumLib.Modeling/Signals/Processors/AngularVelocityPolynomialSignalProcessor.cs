using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Multivectors;
using GeometricAlgebraFulcrumLib.Modeling.Signals.Interpolators;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;

namespace GeometricAlgebraFulcrumLib.Modeling.Signals.Processors;

public class AngularVelocityPolynomialSignalProcessor(int polynomialOrder, int interpolationSamples) :
    AngularVelocitySignalProcessor
{
    public int PolynomialOrder { get; } = polynomialOrder;

    public int InterpolationSamples { get; } = interpolationSamples;


    protected override void ComputeVectorSignalTimeDerivatives()
    {
        var vectorInterpolator = 
            XGaVectorPolynomialInterpolator.Create(VectorSignal);

        vectorInterpolator.PolynomialOrder = PolynomialOrder;
        vectorInterpolator.InterpolationSamples = InterpolationSamples;

        VectorSignalInterpolated = 
            vectorInterpolator.GetVectors();

        var vDt1 = 
            vectorInterpolator.GetVectorsDt(1);

        var vDt2 = 
            vectorInterpolator.GetVectorsDt(2);
        
        VectorSignalTimeDerivatives = new Pair<XGaVector<Float64SampledTimeSignal>>(vDt1, vDt2);
    }
}