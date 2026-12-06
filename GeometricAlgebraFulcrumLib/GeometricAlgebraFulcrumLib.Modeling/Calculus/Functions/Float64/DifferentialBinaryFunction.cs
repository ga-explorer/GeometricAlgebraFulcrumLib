using System.Runtime.CompilerServices;

namespace GeometricAlgebraFulcrumLib.Modeling.Calculus.Functions.Float64;

[method: MethodImpl(MethodImplOptions.AggressiveInlining)]
public abstract class DifferentialBinaryFunction(
    DifferentialFunction baseFunction1,
    DifferentialFunction baseFunction2,
    bool canBeSimplified)
    : DifferentialCompositeFunction(canBeSimplified)
{
    public override bool IsUnary
        => false;

    public override bool IsBinary
        => true;

    public override bool IsNary
        => false;

    public DifferentialFunction Argument1 { get; } = baseFunction1;

    public DifferentialFunction Argument2 { get; } = baseFunction2;

    public override int ArgumentCount
        => 2;

    public override IReadOnlyList<DifferentialFunction> Arguments
        => [Argument1, Argument2];
}