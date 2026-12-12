using System;
using GeometricAlgebraFulcrumLib.Maxima.MetaProgramming;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Processors;
using GeometricAlgebraFulcrumLib.Maxima.Algebra;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Text;

namespace GeometricAlgebraFulcrumLib.Maxima.Samples.Maxima;

public static class Sample3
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
        var u = geometricProcessor.Vector(3, i => $"u[{i + 1}]");
        var v = geometricProcessor.Vector(3, i => $"v[{i + 1}]");

        // Compute their outer product as a bivector
        var bv = u.Op(v);

        // Display a text representation of the vectors and their outer product
        Console.WriteLine($@"u = {textComposer.GetMultivectorText(u)}");
        Console.WriteLine($@"v = {textComposer.GetMultivectorText(v)}");
        Console.WriteLine($@"u op v = {textComposer.GetMultivectorText(bv)}");
        Console.WriteLine();

        // Display a LaTeX representation of the vectors and their outer product
        Console.WriteLine($@"\boldsymbol{{u}} = {latexComposer.GetMultivectorText(u)}");
        Console.WriteLine($@"\boldsymbol{{v}} = {latexComposer.GetMultivectorText(v)}");
        Console.WriteLine($@"\boldsymbol{{u}}\wedge\boldsymbol{{v}} = {latexComposer.GetMultivectorText(bv)}");
        Console.WriteLine();
    }
}