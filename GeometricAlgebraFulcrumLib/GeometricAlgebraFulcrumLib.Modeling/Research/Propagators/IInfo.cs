namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators;

/// <summary>
/// Represents monotonic partial information about a value.
/// </summary>
public interface IInfo<T>
{
    bool IsEmpty { get; }
    bool IsContradiction { get; }

    /// <summary>
    /// Merge this information with new information.
    /// Must be monotonic and idempotent.
    /// </summary>
    IInfo<T> Merge(IInfo<T> other);
}