using System;
using GeometricAlgebraFulcrumLib.Maxima.MetaProgramming;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Processors;
using GeometricAlgebraFulcrumLib.Algebra.Polynomials.Generic.Basis;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Generic;
using GeometricAlgebraFulcrumLib.Maxima.Algebra;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Text;
namespace GeometricAlgebraFulcrumLib.Maxima.Samples.Algebra.Polynomials;

public static class SymbolicBernsteinPolynomialsSample
{
    // This is a pre-defined scalar processor for symbolic
    // Maxima scalars using MaximaExpr objects
    public static ScalarProcessorOfMaximaExpr ScalarProcessor { get; }
        = ScalarProcessorOfMaximaExpr.Instance;

    // Create a 3-dimensional Euclidean geometric algebra processor based on the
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
    /// Compute and Display Bernstein Basis polynomial sets of
    /// various degrees in symbolic form
    /// </summary>
    public static void Example1()
    {
        var parameterValue = "t".ToSymbolExpr();

        for (var degree = 1; degree <= 7; degree++)
        {
            Console.WriteLine($"Degree: {degree}");
            Console.WriteLine();

            var basis = BernsteinBasisSet<MaximaExpr>.Create(
                ScalarProcessor,
                degree
            );

            var assumption =
                @$"{parameterValue} >= 0 and {parameterValue} <= 1".ParseExpr();


            var valueSum1 = ScalarProcessor.Zero;
            var valueSum2 = ScalarProcessor.Zero;
            for (var index = 0; index <= degree; index++)
            {
                var value = Mxs.Collect[
                    basis.GetValue(index, parameterValue).ScalarValue.FullSimplify(assumption),
                    Mxs.List["f[0,2]".ToExpr(), "f[2,2]".ToExpr()]
                ];

                var value0 = basis.GetValue(index, MaximaExpr.Zero).FullSimplifyScalar();
                var value1 = basis.GetValue(index, MaximaExpr.One).FullSimplifyScalar();

                valueSum1 += value;

                var bi = $"b[{index}]".ToExpr();
                valueSum2 += ScalarProcessor.Times(bi, value);

                Console.WriteLine($@"$B_{{{index},{degree}}}\left(t\right) = {LaTeXComposer.GetScalarText(value)}$");
                Console.WriteLine($@"$B_{{{index},{degree}}}\left(0\right) = {LaTeXComposer.GetScalarText(value0)}$");
                Console.WriteLine($@"$B_{{{index},{degree}}}\left(1\right) = {LaTeXComposer.GetScalarText(value1)}$");
                Console.WriteLine();
            }

            valueSum1 = valueSum1.FullSimplifyScalar();
            valueSum2 = valueSum2.FullSimplifyScalar();

            Console.WriteLine();
            Console.WriteLine($@"$\sum_{{i=0}}^{{{degree}}}B_{{i,{degree}}}\left(t\right) = {LaTeXComposer.GetScalarText(valueSum1)}$");
            Console.WriteLine();
            Console.WriteLine($@"$\sum_{{i=0}}^{{{degree}}}b_{{i}} B_{{i,{degree}}}\left(t\right) = {LaTeXComposer.GetScalarText(valueSum2)}$");
            Console.WriteLine();
        }
    }

    /// <summary>
    /// Compute and Display Generalized Blended Bernstein Basis polynomial sets of
    /// various degrees in symbolic form
    /// </summary>
    public static void Example2()
    {
        var parameterValue = "t".ToSymbolExpr();

        for (var degree = 2; degree <= 7; degree++)
        {
            Console.WriteLine($"Degree: {degree}");
            Console.WriteLine();

            var basis = new GbBernsteinBasisSet<MaximaExpr>(
                ScalarProcessor,
                degree,
                t => "f[0,2]".ToExpr(),
                t => "f[2,2]".ToExpr()
            );

            var assumption =
                @$"{parameterValue} >= 0 and {parameterValue} <= 1".ParseExpr();


            var valueSum1 = ScalarProcessor.Zero;
            var valueSum2 = ScalarProcessor.Zero;
            for (var index = 0; index <= degree; index++)
            {
                var value = Mxs.Collect[
                    basis.GetValue(index, parameterValue).FullSimplifyScalar(assumption),
                    Mxs.List["f[0,2]".ToExpr(), "f[2,2]".ToExpr()]
                ];

                var value0 = basis.GetValue(index, MaximaExpr.Zero).FullSimplifyScalar();
                var value1 = basis.GetValue(index, MaximaExpr.One).FullSimplifyScalar();

                valueSum1 += value;

                var bi = $"b[{index}]".ToExpr();
                valueSum2 += ScalarProcessor.Times(bi, value);

                Console.WriteLine($@"$B_{{{index},{degree}}}\left(t\right) = {LaTeXComposer.GetScalarText(value)}$");
                Console.WriteLine($@"$B_{{{index},{degree}}}\left(0\right) = {LaTeXComposer.GetScalarText(value0)}$");
                Console.WriteLine($@"$B_{{{index},{degree}}}\left(1\right) = {LaTeXComposer.GetScalarText(value1)}$");
                Console.WriteLine();
            }

            valueSum1 = valueSum1.FullSimplifyScalar();
            valueSum2 = Mxs.Collect[
                valueSum2.FullSimplifyScalar(),
                Mxs.List["f[0,2]".ToExpr(), "f[2,2]".ToExpr()]
            ].ScalarFromValue(ScalarProcessor);

            Console.WriteLine();
            Console.WriteLine($@"$\sum_{{i=0}}^{{{degree}}}B_{{i,{degree}}}\left(t\right) = {LaTeXComposer.GetScalarText(valueSum1)}$");
            Console.WriteLine();
            Console.WriteLine($@"$\sum_{{i=0}}^{{{degree}}}b_{{i}} B_{{i,{degree}}}\left(t\right) = {LaTeXComposer.GetScalarText(valueSum2)}$");
            Console.WriteLine();
        }
    }

    /// <summary>
    /// Compute and display Generalized Blended Trigonometric Bernstein Basis polynomial sets of
    /// various degrees in symbolic form
    /// </summary>
    public static void Example3()
    {
        var parameterValue = "t".ToSymbolExpr();

        for (var degree = 2; degree <= 7; degree++)
        {
            Console.WriteLine($"Degree: {degree}");
            Console.WriteLine();

            // This is used for Generalized Blended Trigonometric Bernstein Basis polynomials
            var alpha = "alpha".ToExpr();
            var beta = "beta".ToExpr();

            var basis = new GbtBernsteinBasisSet<MaximaExpr>(ScalarProcessor, degree)
            {
                Alpha = alpha,
                Beta = beta
            };

            var assumption =
                @$"{parameterValue} >= 0 and {parameterValue} <= 1 and {alpha} >= -1 and {alpha} <= 1 and {beta} >= -1 and {beta} <= 1".ParseExpr();

            var valueSum1 = ScalarProcessor.Zero;
            var valueSum2 = ScalarProcessor.Zero;
            for (var index = 0; index <= degree; index++)
            {
                var value = Mxs.Collect[
                    basis.GetValue(index, parameterValue).FullSimplifyScalar(assumption),
                    Mxs.List["f[0,2]".ToExpr(), "f[2,2]".ToExpr()]
                ];

                var value0 = basis.GetValue(index, MaximaExpr.Zero).FullSimplifyScalar();
                var value1 = basis.GetValue(index, MaximaExpr.One).FullSimplifyScalar();

                valueSum1 += value;

                var bi = $"b[{index}]".ToExpr();
                valueSum2 += ScalarProcessor.Times(bi, value);

                Console.WriteLine($@"$B_{{{index},{degree}}}\left(t\right) = {LaTeXComposer.GetScalarText(value)}$");
                Console.WriteLine($@"$B_{{{index},{degree}}}\left(0\right) = {LaTeXComposer.GetScalarText(value0)}$");
                Console.WriteLine($@"$B_{{{index},{degree}}}\left(1\right) = {LaTeXComposer.GetScalarText(value1)}$");
                Console.WriteLine();
            }

            valueSum1 = valueSum1.FullSimplifyScalar();
            valueSum2 = Mxs.Collect[
                valueSum2.FullSimplifyScalar(),
                Mxs.List["f[0,2]".ToExpr(), "f[2,2]".ToExpr()]
            ].ScalarFromValue(ScalarProcessor);

            Console.WriteLine();
            Console.WriteLine($@"$\sum_{{i=0}}^{{{degree}}}B_{{i,{degree}}}\left(t\right) = {LaTeXComposer.GetScalarText(valueSum1)}$");
            Console.WriteLine();
            Console.WriteLine($@"$\sum_{{i=0}}^{{{degree}}}b_{{i}} B_{{i,{degree}}}\left(t\right) = {LaTeXComposer.GetScalarText(valueSum2)}$");
            Console.WriteLine();
        }
    }

    /// <summary>
    /// Define and display products of pairs of Bernstein basis polynomials and
    /// their integrals
    /// </summary>
    public static void Example4()
    {
        // Define and display set of Bernstein basis polynomials with degree 4
        const int degree = 5;

        var t = "t".ToSymbolExpr();

        var basisSet = BernsteinBasisSet<MaximaExpr>.Create(ScalarProcessor, degree);

        var b = new MaximaExpr[degree + 1];
        for (var i = 0; i <= degree; i++)
        {
            b[i] = basisSet.GetValue(i, t).ScalarValue;

            Console.WriteLine($@"$B_{{{i},{degree}}} \left( t \right) = {LaTeXComposer.GetScalarText(b[i])}$");
            Console.WriteLine();
        }

        // Define and display products of pairs of Bernstein basis polynomials and
        // their integrals
        var basisSet2 = BernsteinBasisPairProductSet<MaximaExpr>.Create(basisSet);
        var basisSet2Integral = BernsteinBasisPairProductIntegralSet<MaximaExpr>.Create(basisSet2);

        for (var i = 0; i <= degree; i++)
        {
            for (var j = i; j <= degree; j++)
            {
                // The direct symbolic method
                var bij = Mxs.Expand[ScalarProcessor.Times(b[i], b[j])].Evaluate();
                var fij = Mxs.Expand[bij.IntegrateScalar("t")].Evaluate();
                var fijAt1 = Mxs.Expand[bij.IntegrateScalar("t", MaximaExpr.Zero, MaximaExpr.One)].Evaluate();

                // The programmed method
                var bij1 = Mxs.Expand[basisSet2.GetValue(i, j, t)].Evaluate();
                var fij1 = Mxs.Expand[basisSet2Integral.GetValue(i, j, t)].Evaluate();
                var fij1At1 = Mxs.Expand[basisSet2Integral.GetValue(i, j, MaximaExpr.One)].Evaluate();

                var bijDiff = Mxs.Subtract[bij, bij1].FullSimplify();
                var fijDiff = Mxs.Subtract[fij, fij1].FullSimplify();
                var fijAt1Diff = Mxs.Subtract[fijAt1, fij1At1].FullSimplify();

                Console.WriteLine($@"$f_{{{i},{j}}} \left( t \right) = {LaTeXComposer.GetScalarText(bij)}$");
                Console.WriteLine($@"$f_{{{i},{j}}} \left( t \right) = {LaTeXComposer.GetScalarText(bij1)}$");
                Console.WriteLine($@"$F_{{{i},{j}}} \left( t \right) = {LaTeXComposer.GetScalarText(fij)}$");
                Console.WriteLine($@"$F_{{{i},{j}}} \left( t \right) = {LaTeXComposer.GetScalarText(fij1)}$");
                Console.WriteLine($@"$F_{{{i},{j}}} \left( 1 \right) = {LaTeXComposer.GetScalarText(fijAt1)}$");
                Console.WriteLine($@"$F_{{{i},{j}}} \left( 1 \right) = {LaTeXComposer.GetScalarText(fij1At1)}$");
                Console.WriteLine();

                // These should all be zero
                Console.WriteLine($@"bijDiff = ${LaTeXComposer.GetScalarText(bijDiff)}$");
                Console.WriteLine($@"fijDiff = ${LaTeXComposer.GetScalarText(fijDiff)}$");
                Console.WriteLine($@"fijAt1Diff = ${LaTeXComposer.GetScalarText(fijAt1Diff)}$");
                Console.WriteLine();
            }
        }
    }

    /// <summary>
    /// Define and display the full definite integrals of products of pairs
    /// of Bernstein basis polynomials
    /// </summary>
    public static void Example5()
    {
        for (var degree = 1; degree <= 7; degree++)
        {
            Console.WriteLine($"Degree {degree}");
            Console.WriteLine();

            var basisSet = BernsteinBasisSet<MaximaExpr>.Create(ScalarProcessor, degree);
            var basisSet2 = basisSet.CreatePairProductSet();
            var basisSet2Integral = basisSet2.CreateIntegralSet();

            var fArray = basisSet2Integral.GetValuesAt1();

            //var fArray = new MaximaExpr[degree + 1, degree + 1];
            //for (var i = 0; i <= degree; i++)
            //{
            //    fArray[i, i] = basisSet2Integral.GetValue(
            //        i, 
            //        i, 
            //        MaximaExpr.One
            //    );

            //    for (var j = i + 1; j <= degree; j++)
            //    {
            //        var fij = basisSet2Integral.GetValue(
            //            i, 
            //            j, 
            //            MaximaExpr.One
            //        );

            //        fArray[i, j] = fij;
            //        fArray[j, i] = fij;
            //    }
            //}

            Console.WriteLine($@"$F_{{{degree}}} = {LaTeXComposer.GetArrayText(fArray)}$");
            Console.WriteLine();
        }
    }

    /// <summary>
    /// Define and display the full definite integrals of products of pairs
    /// of Generalized Blended Trigonometric Bernstein basis polynomials
    /// </summary>
    public static void Example6()
    {
        var t = "t".ToSymbolExpr();

        for (var degree = 2; degree <= 7; degree++)
        {
            Console.WriteLine($"Degree {degree}");
            Console.WriteLine();

            var basisSet = new GbtBernsteinBasisSet<MaximaExpr>(ScalarProcessor, degree)
            {
                Alpha = "alpha".ToExpr(),
                Beta = "beta".ToExpr()
            };

            //var basisSet2 = new BernsteinBasisPairProductSet<MaximaExpr>(basisSet);
            //var basisSet2Integral = new BernsteinBasisPairProductIntegralSet<MaximaExpr>(basisSet2);

            var fArray = new MaximaExpr[degree + 1, degree + 1];
            for (var i = 0; i <= degree; i++)
            {
                var bi = basisSet.GetValue(i, t);

                fArray[i, i] = Mxs.Times[bi, bi].IntegrateScalar(
                    t,
                    MaximaExpr.Zero,
                    MaximaExpr.One
                );

                for (var j = i + 1; j <= degree; j++)
                {
                    var bj = basisSet.GetValue(j, t);

                    var fij = Mxs.Times[bi, bj].IntegrateScalar(
                        t,
                        MaximaExpr.Zero,
                        MaximaExpr.One
                    );

                    fArray[i, j] = fij;
                    fArray[j, i] = fij;
                }
            }

            Console.WriteLine($@"$F_{{{degree}}} = {LaTeXComposer.GetArrayText(fArray)}$");
            Console.WriteLine();
        }
    }
}