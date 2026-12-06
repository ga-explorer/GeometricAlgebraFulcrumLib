using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Multivectors;
using GeometricAlgebraFulcrumLib.Modeling.Signals.Interpolators;

namespace GeometricAlgebraFulcrumLib.Modeling.Signals.Processors;

public sealed class XGaGeometricFrequencyPolynomialProcessor(
    int vSpaceDimensions,
    int polynomialOrder,
    int interpolationSamples)
    :
        XGaGeometricFrequencyProcessor(vSpaceDimensions)
{
    public int PolynomialOrder { get; } = polynomialOrder;

    public int InterpolationSamples { get; } = interpolationSamples;


    protected override void ComputeVectorSignalTimeDerivatives()
    {
        var vectorInterpolator = 
            XGaVectorPolynomialInterpolator.Create(VectorSignal);

        vectorInterpolator.PolynomialOrder = PolynomialOrder;
        vectorInterpolator.InterpolationSamples = InterpolationSamples;

        VectorSignalInterpolated = vectorInterpolator.GetVectors();

        var vDtArray = new XGaVector<Float64SampledTimeSignal>[VSpaceDimensions];

        for (var degree = 1; degree <= VSpaceDimensions; degree++)
        {
            vDtArray[degree - 1] = vectorInterpolator.GetVectorsDt(degree);
        }

        VectorSignalTimeDerivatives = vDtArray;
    }


    public void ProcessVectorSignal(XGaVector<Float64SampledTimeSignal> vectorSignal)
    {
        ClearData();

        VectorSignal = vectorSignal;
        SamplingSpecs = vectorSignal.GetSamplingSpecs();

        ComputeVectorSignalTimeDerivatives();

        ComputeArcLengthTimeDerivatives();

        ComputeVectorSignalArcLengthDerivatives();

        ComputeArcLengthFrames();

        ComputeCurvatures();

        //ComputeArcLengthFrameDerivatives();

        ValidateData();
    }
}