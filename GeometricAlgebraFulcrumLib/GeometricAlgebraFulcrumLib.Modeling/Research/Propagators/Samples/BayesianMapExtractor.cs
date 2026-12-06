namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators.Samples;

public static class BayesianMapExtractor
{
    public static (T value, double probability) Extract<T>(
        SupportedInfo<T> info)
        where T : IEquatable<T>
    {
        return info.SupportedValues
            .Select(sv =>
            (
                sv.Value,
                sv.Justification
                    .OfType<WeightedAssumption>()
                    .Aggregate(1.0, (p, a) => p * a.Weight)
            ))
            .OrderByDescending(x => x.Item2)
            .First();
    }
}