using System.Runtime.CompilerServices;

namespace GeometricAlgebraFulcrumLib.Modeling.Calculus.Functions.Float64;

[method: MethodImpl(MethodImplOptions.AggressiveInlining)]
public abstract class DifferentialCompositeFunction(bool canBeSimplified) :
    DifferentialFunction
{
    public override int TreeDepth
        => ArgumentCount == 0
            ? 1
            : 1 + Arguments.Max(a => a.TreeDepth);

    public override bool IsBasic
        => false;

    public override bool IsComposite
        => true;

    public override bool IsConstant
        => Arguments.All(f => f.IsConstant);

    public override bool HasArguments
        => ArgumentCount > 0;

    public override bool CanBeSimplified { get; } = canBeSimplified;

    public abstract DifferentialFunction MapArguments(Func<DifferentialFunction, DifferentialFunction> functionMapping);

    public abstract DifferentialFunction MapArguments(Func<int, DifferentialFunction, DifferentialFunction> functionMapping);
}