#nullable enable

using System.Text;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.Utilities.Text;
using GeometricAlgebraFulcrumLib.Maxima.Algebra;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;

namespace GeometricAlgebraFulcrumLib.Maxima.Utilities.Text;

/// <summary>
/// Writes algebra objects whose scalars are Maxima expressions as plain text, with scalars and
/// arrays in Maxima syntax (arrays as nested lists <c>[[a, b], [c, d]]</c>).
/// </summary>
public sealed class TextComposerOfMaximaExpr
    : TextComposer<MaximaExpr>
{
    public static TextComposerOfMaximaExpr DefaultComposer { get; }
        = new();


    private TextComposerOfMaximaExpr()
        : base(ScalarProcessorOfMaximaExpr.Instance)
    {
    }


    public override string GetAngleText(ILinFloat64Angle angle)
    {
        return $"{angle.DegreesValue}*%pi/180";
    }

    public override string GetScalarText(MaximaExpr scalar)
    {
        return scalar.ToString();
    }

    public override string GetArrayText(double[,] array)
    {
        return GetArrayText(array.GetLength(0), array.GetLength(1), (i, j) => GetScalarText(array[i, j]));
    }

    public override string GetArrayText(MaximaExpr[,] array)
    {
        return GetArrayText(array.GetLength(0), array.GetLength(1), (i, j) => GetScalarText(array[i, j]));
    }

    private static string GetArrayText(int rowsCount, int colsCount, Func<int, int, string> itemText)
    {
        var composer = new StringBuilder();

        composer.Append('[');

        for (var i = 0; i < rowsCount; i++)
        {
            if (i > 0) composer.Append(", ");

            composer.Append('[');

            for (var j = 0; j < colsCount; j++)
            {
                if (j > 0) composer.Append(", ");

                composer.Append(itemText(i, j));
            }

            composer.Append(']');
        }

        composer.Append(']');

        return composer.ToString();
    }
}
