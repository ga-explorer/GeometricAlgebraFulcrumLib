using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Modeling.Signals;

namespace GeometricAlgebraFulcrumLib.Modeling.Calculus.Functions.Float64.Interpolators;

[method: MethodImpl(MethodImplOptions.AggressiveInlining)]
public abstract class DifferentialSignalInterpolatorFunction(
    Float64SamplingSpecs samplingSpecs,
    int sampleIndex1,
    int sampleIndex2)
    :
        DifferentialInterpolatorFunction
{
    public int SampleIndex1 { get; } = sampleIndex1;

    public int SampleIndex2 { get; } = sampleIndex2;

    public Float64SamplingSpecs SamplingSpecs { get; } = samplingSpecs;

    public double MinVarValue
        => SamplingSpecs.SamplingRate * SampleIndex1;

    public double MaxVarValue
        => SamplingSpecs.SamplingRate * SampleIndex2;


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ContainsSampleIndex(int sampleIndex)
    {
        return sampleIndex >= SampleIndex1 && sampleIndex <= SampleIndex2;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ContainsVarValue(double t)
    {
        return t >= MinVarValue && t <= MaxVarValue;
    }
}