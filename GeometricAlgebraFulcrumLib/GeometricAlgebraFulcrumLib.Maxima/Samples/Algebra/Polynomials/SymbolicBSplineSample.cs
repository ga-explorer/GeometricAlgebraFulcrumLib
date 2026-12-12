using System;
using GeometricAlgebraFulcrumLib.Maxima.MetaProgramming;
using System.Linq;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Processors;
using GeometricAlgebraFulcrumLib.Algebra.Polynomials.Generic.BSplines;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Generic;
using GeometricAlgebraFulcrumLib.Maxima.Algebra;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Text;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;
using GeometricAlgebraFulcrumLib.Utilities.Text.Text;
namespace GeometricAlgebraFulcrumLib.Maxima.Samples.Algebra.Polynomials;

public static class SymbolicBSplineSample
{
    // This is a pre-defined scalar processor for symbolic
    // Maxima scalars using MaximaExpr objects
    public static ScalarProcessorOfMaximaExpr ScalarProcessor { get; }
        = ScalarProcessorOfMaximaExpr.Instance;

    // Create a 6-dimensional Euclidean geometric algebra processor based on the
    // selected scalar processor
    public static XGaProcessor<MaximaExpr> GeometricProcessor { get; }
        = ScalarProcessor.CreateEuclideanXGaProcessor();

    // This is a pre-defined text generator for displaying multivectors
    // with symbolic Maxima scalars using MaximaExpr objects
    public static TextComposerOfMaximaExpr TextComposer { get; }
        = TextComposerOfMaximaExpr.DefaultComposer;

    // This is a pre-defined LaTeX generator for displaying multivectors
    // with symbolic Maxima scalars using MaximaExpr objects
    public static LaTeXComposerOfMaximaExpr LaTeXComposer { get; }
        = LaTeXComposerOfMaximaExpr.DefaultComposer;


    /// <summary>
    /// Display symbolic representations of spline basis of degree 0
    /// </summary>
    public static void Example1()
    {
        var knotVector = new BSplineKnotVector<MaximaExpr>(ScalarProcessor);

        var t = "t".ToSymbolExpr();
        var knotValues = new Scalar<MaximaExpr>[4];

        for (var i = 0; i < knotValues.Length; i++)
            knotValues[i] = $"t[{i}]".ScalarFromText(ScalarProcessor);

        knotVector.AppendKnot(knotValues[0], 3);

        for (var i = 1; i < knotValues.Length - 1; i++)
            knotVector.AppendKnot(knotValues[i], 2);

        knotVector.AppendKnot(knotValues[^1], 3);

        var knotValuesText =
            knotVector
                .GetKnotValues()
                .Select(v => LaTeXComposer.GetScalarText(v))
                .Concatenate(",");

        Console.WriteLine($@"$\boldsymbol{{\mu}}=\left\{{ {knotValuesText} \right\}}$");
        Console.WriteLine();

        for (var index = 0; index < knotVector.Size - 1; index++)
        {
            var boxCar = knotVector.BoxCar(index, t);

            Console.WriteLine($@"$N_{{{index},\boldsymbol{{\mu}}}}^{{0}}\left(t\right)={LaTeXComposer.GetScalarText(boxCar)}$");
            Console.WriteLine();
        }
    }

    public static void Example2()
    {
        var degree = 3;
        var knotVector = new BSplineKnotVector<MaximaExpr>(ScalarProcessor);

        var t = "t".ToSymbolExpr();

        var knotValueCount = 6;
        var knotValues =
            knotValueCount.GetRange().Select(i => Mxs.Rational[i, knotValueCount - 1].Evaluate().ScalarFromValue(ScalarProcessor)).ToArray();

        //var knotValues = 
        //    6.GetRange().Select(i => $"t[{i}]".ToExpr()).ToArray();

        //for (var i = 0; i < knotValues.Length; i++)
        //    knotValues[i] = $"t[{i}]".ToExpr();

        knotVector.AppendKnot(knotValues[0], 3);

        for (var i = 1; i < knotValues.Length - 1; i++)
            knotVector.AppendKnot(knotValues[i], 1);

        knotVector.AppendKnot(knotValues[^1], 3);

        var knotValuesText =
            knotVector
                .GetKnotValues()
                .Select(v => LaTeXComposer.GetScalarText(v))
                .Concatenate(",");

        Console.WriteLine($@"$\boldsymbol{{\mu}}=\left\{{ {knotValuesText} \right\}}$");
        Console.WriteLine();


        var splineBasisSet = knotVector.CreateBSplineBasisSet(degree);

        for (var index = 0; index < splineBasisSet.ControlPointsCount; index++)
        {
            var value = splineBasisSet.GetValue(index, t).CollectScalar(t);

            Console.WriteLine($@"$N_{{{index},\boldsymbol{{\mu}}}}^{{{degree}}}\left(t\right)={LaTeXComposer.GetScalarText(value)}$");
            Console.WriteLine();
        }
    }
}