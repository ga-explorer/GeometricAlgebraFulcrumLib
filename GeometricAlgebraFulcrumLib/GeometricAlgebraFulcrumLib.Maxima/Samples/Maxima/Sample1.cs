using System;
using GeometricAlgebraFulcrumLib.Maxima.MetaProgramming;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Processors;
using GeometricAlgebraFulcrumLib.Maxima.Algebra;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Text;

namespace GeometricAlgebraFulcrumLib.Maxima.Samples.Maxima;

public static class Sample1
{
    public static void Execute()
    {
        // This is a pre-defined scalar processor for symbolic
        // Maxima scalars using MaximaExpr objects
        var scalarProcessor = ScalarProcessorOfMaximaExpr.Instance;
            
        // Create a 3-dimensional Euclidean geometric algebra processor based on the
        // selected scalar processor
        var geometricProcessor = scalarProcessor.CreateEuclideanXGaProcessor();

        // This is a pre-defined text generator for displaying multivectors
        // with symbolic Maxima scalars using MaximaExpr objects
        var textComposer = TextComposerOfMaximaExpr.DefaultComposer;

        // This is a pre-defined LaTeX generator for displaying multivectors
        // with symbolic Maxima scalars using MaximaExpr objects
        var latexComposer = LaTeXComposerOfMaximaExpr.DefaultComposer;

        // Create two vectors each having 3 components (a 3-dimensional GA)
        //var u = geometricProcessor.Vector(3, i => $"u[{i + 1}]");
        var u = 
            geometricProcessor.VectorTerm(0);

        var v = 
            geometricProcessor.Vector("x", "y", "sqrt(1 - x * x - y * y)");
        //geometricProcessor.Vector(3, i => $"v[{i + 1}]").DivideByENorm();

        var unitBallAssumption =
            "x^2 + y^2 + z^2 <= 1".ParseExpr();

        var realAssumption =
            // Maxima treats symbols as real by default
            "true".ParseExpr();

        //var unitLengthAssumption = 
        //    Mxs.Equal[geometricProcessor.ENormSquared(v), MaximaExpr.One].Evaluate();

        // The rotor is defined to align u to v
        var rotor = u.GetEuclideanPureRotorTo(v, true);

        var e1 = geometricProcessor.VectorTerm(0);
        var e2 = geometricProcessor.VectorTerm(1);
        var e3 = geometricProcessor.VectorTerm(2);
        var y1 = rotor.OmMap(e1).FullSimplifyScalars(realAssumption);
        var y2 = rotor.OmMap(e2).FullSimplifyScalars(realAssumption);
        var y3 = rotor.OmMap(e3).FullSimplifyScalars(realAssumption);

        // Display a text representation of the vectors
        Console.WriteLine($@"u = {textComposer.GetMultivectorText(u)}");
        Console.WriteLine($@"v = {textComposer.GetMultivectorText(v)}");
        Console.WriteLine($@"e1 = {textComposer.GetMultivectorText(e1)}");
        Console.WriteLine($@"e2 = {textComposer.GetMultivectorText(e2)}");
        Console.WriteLine($@"e3 = {textComposer.GetMultivectorText(e3)}");
        Console.WriteLine($@"y1 = {textComposer.GetMultivectorText(y1)}");
        Console.WriteLine($@"y2 = {textComposer.GetMultivectorText(y2)}");
        Console.WriteLine($@"y3 = {textComposer.GetMultivectorText(y3)}");
        Console.WriteLine();

        // Display a LaTeX representation of the vectors
        Console.WriteLine($@"\boldsymbol{{u}} = {latexComposer.GetMultivectorText(u)}");
        Console.WriteLine($@"\boldsymbol{{v}} = {latexComposer.GetMultivectorText(v)}");
        Console.WriteLine($@"\boldsymbol{{e_1}} = {latexComposer.GetMultivectorText(e1)}");
        Console.WriteLine($@"\boldsymbol{{e_2}} = {latexComposer.GetMultivectorText(e2)}");
        Console.WriteLine($@"\boldsymbol{{e_3}} = {latexComposer.GetMultivectorText(e3)}");
        Console.WriteLine($@"\boldsymbol{{y_1}} = {latexComposer.GetMultivectorText(y1)}");
        Console.WriteLine($@"\boldsymbol{{y_2}} = {latexComposer.GetMultivectorText(y2)}");
        Console.WriteLine($@"\boldsymbol{{y_3}} = {latexComposer.GetMultivectorText(y3)}");
        Console.WriteLine();
    }
}