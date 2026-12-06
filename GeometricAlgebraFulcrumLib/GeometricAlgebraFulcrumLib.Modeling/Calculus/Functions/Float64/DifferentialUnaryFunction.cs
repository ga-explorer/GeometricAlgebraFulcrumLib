using System.Runtime.CompilerServices;

namespace GeometricAlgebraFulcrumLib.Modeling.Calculus.Functions.Float64;

[method: MethodImpl(MethodImplOptions.AggressiveInlining)]
public abstract class DifferentialUnaryFunction(DifferentialFunction baseFunction, bool canBeSimplified) :
    DifferentialCompositeFunction(canBeSimplified)
{
    public override bool IsUnary
        => true;

    public override bool IsBinary
        => false;

    public override bool IsNary
        => false;

    public DifferentialFunction Argument { get; } = baseFunction;

    public override int ArgumentCount
        => 1;

    public override IReadOnlyList<DifferentialFunction> Arguments
        => [Argument];
}