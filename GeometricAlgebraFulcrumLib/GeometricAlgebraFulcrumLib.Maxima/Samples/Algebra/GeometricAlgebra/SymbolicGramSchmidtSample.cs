using System;
using GeometricAlgebraFulcrumLib.Maxima.MetaProgramming;
using System.Linq;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Frames;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Processors;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Generic;
using GeometricAlgebraFulcrumLib.Maxima.Algebra;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Text;
namespace GeometricAlgebraFulcrumLib.Maxima.Samples.Algebra.GeometricAlgebra;

public static class SymbolicGramSchmidtSample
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

    public static uint VSpaceDimensions
        => 3;


    public static void Example1()
    {


        var a =
            Enumerable
                .Range(0, (int)VSpaceDimensions)
                .Select(k => $"a[{k}]".ToExpr())
                .Vector(GeometricProcessor);

        var b =
            Enumerable
                .Range(0, (int)VSpaceDimensions)
                .Select(k => $"b[{k}]".ToExpr())
                .Vector(GeometricProcessor);

        var c =
            Enumerable
                .Range(0, (int)VSpaceDimensions)
                .Select(k => $"c[{k}]".ToExpr())
                .Vector(GeometricProcessor);

        var d =
            Enumerable
                .Range(0, (int)VSpaceDimensions)
                .Select(k => $"d[{k}]".ToExpr())
                .Vector(GeometricProcessor);

        var frame1 =
            new[] { a, b, c, d }.ApplyGramSchmidt(false);

        var frame2 =
            new[] { a, b, c, d }.ApplyGramSchmidtByProjections(false);

        var kappaArray1 = new IScalar<MaximaExpr>[VSpaceDimensions - 1];
        var kappaArray2 = new IScalar<MaximaExpr>[VSpaceDimensions - 1];

        for (var i = 0; i < VSpaceDimensions - 1; i++)
        {
            kappaArray1[i] = frame1[i + 1].NormSquared() / frame1[i].Norm();
            kappaArray2[i] = frame2[i + 1].NormSquared() / frame2[i].Norm();
        }

        var scalingFactors =
            kappaArray1
                .Zip(kappaArray2)
                .Select(f => f.First.Divide(f.Second))
                .ToArray();

        for (var i = 0; i < kappaArray1.Length; i++)
        {
            //var v1 = frame1[i];
            //var v2 = frame2[i];
            var scalingFactor = scalingFactors[i];

            //Console.WriteLine(@$"$v_{{{i + 1}}} = {LaTeXComposer.GetMultivectorText(v1)}$");
            //Console.WriteLine(@$"$v_{{{i + 1}}} = {LaTeXComposer.GetMultivectorText(v2)}$");
            Console.WriteLine(@$"$s = {LaTeXComposer.GetScalarText(scalingFactor)}$");
            Console.WriteLine();
        }
    }
}