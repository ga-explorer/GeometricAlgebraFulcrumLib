using System.Runtime.CompilerServices;

namespace GeometricAlgebraFulcrumLib.Modeling.Calculus.Functions.Float64;

[method: MethodImpl(MethodImplOptions.AggressiveInlining)]
public abstract class DifferentialCustomFunction(bool canBeSimplified) :
    DifferentialBasicFunction
{
    public override bool CanBeSimplified { get; } = canBeSimplified;

    public string Name { get; } = $"F{Guid.NewGuid()}";


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override string ToString()
    {
        return Name;
    }
}