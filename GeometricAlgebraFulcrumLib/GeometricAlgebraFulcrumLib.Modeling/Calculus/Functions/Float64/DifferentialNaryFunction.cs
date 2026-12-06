using System.Runtime.CompilerServices;

namespace GeometricAlgebraFulcrumLib.Modeling.Calculus.Functions.Float64;

[method: MethodImpl(MethodImplOptions.AggressiveInlining)]
public abstract class DifferentialNaryFunction(IReadOnlyList<DifferentialFunction> baseFunctions, bool canBeSimplified)
    : DifferentialCompositeFunction(canBeSimplified)
{
    public override bool IsUnary
        => false;

    public override bool IsBinary
        => false;

    public override bool IsNary
        => true;

    public override int ArgumentCount
        => Arguments.Count;

    public override IReadOnlyList<DifferentialFunction> Arguments { get; } = baseFunctions;
}