#nullable enable

using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Processors;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;
using GeometricAlgebraFulcrumLib.Modeling.Signals;

namespace GeometricAlgebraFulcrumLib.Maxima.Algebra;

/// <summary>
/// Helpers that connect Maxima expressions to the modeling library: Fourier series as
/// expressions, and sampling expressions of time into signals.
/// </summary>
public static class MaximaModelingUtils
{
    /// <summary>The term <c>c*cos(w*t) + s*sin(w*t)</c> as a Maxima expression of <paramref name="t"/>.</summary>
    public static MaximaExpr ToMaximaExpr(this ScalarFourierSeriesTerm term, MaximaExpr t)
    {
        var angleExpr = Mxs.Times[term.Frequency, t];

        return Mxs.Plus[
            Mxs.Times[term.CosScalar, Mxs.Cos[angleExpr]],
            Mxs.Times[term.SinScalar, Mxs.Sin[angleExpr]]
        ].Evaluate();
    }

    /// <summary>The whole series as a Maxima expression of <paramref name="t"/>.</summary>
    public static MaximaExpr ToMaximaExpr(this ScalarFourierSeries interpolator, MaximaExpr t)
    {
        return Mxs.Plus[
            interpolator.Terms.Select(term => (object)term.ToMaximaExpr(t)).ToArray()
        ].Evaluate();
    }

    /// <summary>
    /// Samples an expression of <paramref name="t"/> into a periodic signal. Each sample is one
    /// Maxima evaluation.
    /// </summary>
    public static Float64SampledTimeSignal GetSampledSignal(this MaximaExpr scalar, MaximaExpr t, double samplingRate, int sampleCount)
    {
        return Float64SampledTimeSignal.CreatePeriodic(
            sampleCount,
            sampleCount / samplingRate,
            d =>
                scalar
                    .ReplaceAll(t, MaximaExpr.Float(d))
                    .EvaluateToDouble()
        );
    }

    /// <summary>Samples each component of a vector of expressions of <paramref name="t"/>.</summary>
    public static XGaVector<Float64SampledTimeSignal> GetSampledSignal(this XGaProcessor<Float64SampledTimeSignal> processor, XGaVector<MaximaExpr> vector, MaximaExpr t, double samplingRate, int sampleCount)
    {
        var composer = processor.CreateVectorComposer();

        foreach (var (id, exprScalar) in vector.IdScalarPairs)
            composer.SetTerm(id, exprScalar.GetSampledSignal(t, samplingRate, sampleCount));

        return composer.GetVector();
    }

    /// <summary>Samples each component of a bivector of expressions of <paramref name="t"/>.</summary>
    public static XGaBivector<Float64SampledTimeSignal> GetSampledSignal(this XGaProcessor<Float64SampledTimeSignal> processor, XGaBivector<MaximaExpr> bivector, MaximaExpr t, double samplingRate, int sampleCount)
    {
        var composer = processor.CreateBivectorComposer();

        foreach (var (id, exprScalar) in bivector.IdScalarPairs)
            composer.SetTerm(id, exprScalar.GetSampledSignal(t, samplingRate, sampleCount));

        return composer.GetBivector();
    }
}
