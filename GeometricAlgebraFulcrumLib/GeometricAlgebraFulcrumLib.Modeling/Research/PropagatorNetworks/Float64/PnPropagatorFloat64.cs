using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Utilities.Text.Text;

namespace GeometricAlgebraFulcrumLib.Modeling.Research.PropagatorNetworks.Float64;

[method: MethodImpl(MethodImplOptions.AggressiveInlining)]
public abstract class PnPropagatorFloat64(PnCellFloat64 outputCell) :
    IPropagator
{
    public abstract string OperatorName { get; }

    public PnCellFloat64 OutputCell { get; } = outputCell;

    public IPropagatorNetwork ParentNetwork 
        => OutputCell.ParentNetwork;

    public abstract IReadOnlyList<IPropagatorCell> InputCells { get; }

    public IReadOnlyList<IPropagatorCell> OutputCells 
        => [OutputCell];


    public abstract void Propagate(IPropagatorClosure closure);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override string ToString()
    {
        var inputsText = 
            InputCells
                .Select(c => c.Name)
                .Concatenate(", ");

        var outputsText = 
            OutputCells
                .Select(c => c.Name)
                .Concatenate(", ");

        return $"Propagator [{outputsText}] <- {OperatorName}[{inputsText}]";

        //var composer = new LinearTextComposer();

        //composer
        //    .AppendLine("Propagator {")
        //    .IncreaseIndentation()
        //    .AppendLine($"   name: '{OperatorName}'")
        //    .AppendLine($" inputs: [{inputsText}]")
        //    .AppendLine($"outputs: [{outputsText}]")
        //    .DecreaseIndentation()
        //    .Append("}");

        //return composer.ToString();
    }
}