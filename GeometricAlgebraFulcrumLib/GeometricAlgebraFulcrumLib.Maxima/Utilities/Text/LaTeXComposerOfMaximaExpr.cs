#nullable enable

using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.Utilities.Text;
using GeometricAlgebraFulcrumLib.Maxima.Algebra;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;

namespace GeometricAlgebraFulcrumLib.Maxima.Utilities.Text;

/// <summary>
/// Writes algebra objects whose scalars are Maxima expressions as LaTeX. Each scalar's LaTeX
/// comes from Maxima's <c>tex1</c>.
/// </summary>
public sealed class LaTeXComposerOfMaximaExpr
    : LaTeXComposer<MaximaExpr>
{
    public static LaTeXComposerOfMaximaExpr DefaultComposer { get; }
        = new LaTeXComposerOfMaximaExpr();


    public LaTeXComposerOfMaximaExpr()
        : base(ScalarProcessorOfMaximaExpr.Instance)
    {
    }


    public override string GetAngleText(ILinFloat64Angle angle)
    {
        return $@"{GetScalarText(angle.DegreesValue.ToExpr())} \degree";
    }

    public override string GetScalarText(MaximaExpr scalar)
    {
        if (scalar is null)
            return "0";

        return scalar.ToLaTeX();
    }
}
