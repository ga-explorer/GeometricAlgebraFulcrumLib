namespace GeometricAlgebraFulcrumLib.Modeling.Calculus.AutoDiff.Compiled;

internal sealed class UnaryFunc(Func<double, double> eval, Func<double, double> diff) : TapeElement
{
    private const int ArgIdx = 0;
    private TapeElement Arg => Inputs.Element(ArgIdx);

    public override void Eval()
    {
        Value = eval(Arg.Value);
    }

    public override void Diff()
    {
        var arg = Arg.Value;
        Value = eval(arg);
        Inputs.SetWeight(ArgIdx, diff(arg));
    }
}