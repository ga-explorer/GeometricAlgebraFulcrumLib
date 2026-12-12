using System;
using GeometricAlgebraFulcrumLib.Maxima.MetaProgramming;
using System.Linq;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Basis;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Processors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Generic.LinearMaps;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Generic.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Generic.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Generic;
using GeometricAlgebraFulcrumLib.Maxima.Algebra;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Text;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Extensions;
using GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets;
namespace GeometricAlgebraFulcrumLib.Maxima.Samples.Maxima;

public static class Sample2
{
    public static int VSpaceDimensions 
        => 3;

    public static ulong GaSpaceDimensions 
        => 1UL << VSpaceDimensions;

    public static IScalarProcessor<MaximaExpr> ScalarProcessor
        => ScalarProcessorOfMaximaExpr.Instance;

    public static XGaProcessor<MaximaExpr> GeometricProcessor { get; }
        = ScalarProcessor.CreateEuclideanXGaProcessor();

    public static TextComposerOfMaximaExpr TextComposer { get; }
        = TextComposerOfMaximaExpr.DefaultComposer;

    public static LaTeXComposerOfMaximaExpr LaTeXComposer { get; }
        = LaTeXComposerOfMaximaExpr.DefaultComposer;


    public static void Execute1()
    {
        var basisVectorIndex = 1;
        var u = ScalarProcessor.CreateLinVector(VSpaceDimensions, i => $"u[{i + 1}]");
        var v = ScalarProcessor.CreateLinVector(VSpaceDimensions, i => $"v[{i + 1}]");

        var unitLengthAssumption1 =
            Mxs.And[
                Mxs.Equal[u.ENormSquared(), MaximaExpr.One]
            ];

        var unitLengthAssumption2 = 
            Mxs.And[
                Mxs.Equal[v.ENormSquared(), MaximaExpr.One]
            ];

        var unitLengthAssumption = 
            Mxs.And[unitLengthAssumption1, unitLengthAssumption2];

        var rotationMatrix1 = 
            ScalarProcessor
                .CreateVectorToBasisRotationMap(u, basisVectorIndex, VSpaceDimensions)
                .ToArray(VSpaceDimensions)
                .FullSimplifyScalars(unitLengthAssumption1);

        var rotationMatrix2 = 
            ScalarProcessor
                .CreateBasisToVectorRotationMap(basisVectorIndex, v, VSpaceDimensions)
                .ToArray(VSpaceDimensions)
                .FullSimplifyScalars(unitLengthAssumption2);

        var rotationMatrix = 
            ScalarProcessor.MatrixProduct(rotationMatrix2, rotationMatrix1).FullSimplifyScalars(unitLengthAssumption);

        var rotationMatrixDet1 =
            rotationMatrix1.MatrixDeterminant().FullSimplify(unitLengthAssumption1);

        var rotationMatrixDet2 =
            rotationMatrix2.MatrixDeterminant().FullSimplify(unitLengthAssumption2);

        var rotationMatrixDet =
            rotationMatrix.MatrixDeterminant().FullSimplify(unitLengthAssumption);

        var u1 = 
            ScalarProcessor.MapVector(rotationMatrix1, u).FullSimplifyScalars(unitLengthAssumption1);

        var v1 = 
            ScalarProcessor.MapVector(rotationMatrix, u).FullSimplifyScalars(unitLengthAssumption);

        Console.WriteLine($@"rotor matrix 1 = {LaTeXComposer.GetArrayDisplayEquationText(rotationMatrix1)}");
        Console.WriteLine();

        Console.WriteLine($@"mapped u by matrix 1 = {LaTeXComposer.GetVectorText(u1)}");
        Console.WriteLine();

        Console.WriteLine($@"rotor matrix 2 = {LaTeXComposer.GetArrayDisplayEquationText(rotationMatrix2)}");
        Console.WriteLine();

        Console.WriteLine($@"rotor matrix = {LaTeXComposer.GetArrayDisplayEquationText(rotationMatrix)}");
        Console.WriteLine();

        Console.WriteLine($@"rotor matrix determinant 1 = {LaTeXComposer.GetScalarText(rotationMatrixDet1)}");
        Console.WriteLine();

        Console.WriteLine($@"rotor matrix determinant 2 = {LaTeXComposer.GetScalarText(rotationMatrixDet2)}");
        Console.WriteLine();

        Console.WriteLine($@"rotor matrix determinant = {LaTeXComposer.GetScalarText(rotationMatrixDet)}");
        Console.WriteLine();

        Console.WriteLine($@"mapped u = {TextComposer.GetVectorText(v1)}");
        Console.WriteLine();

        Console.WriteLine($@"mapped u = {LaTeXComposer.GetVectorText(v1)}");
        Console.WriteLine();
    }

    public static void Execute2()
    {
        var u = GeometricProcessor.Vector(VSpaceDimensions, i => $"u[{i + 1}]");
        var v = GeometricProcessor.Vector(VSpaceDimensions, i => $"v[{i + 1}]");

        var unitLengthAssumption1 =
            Mxs.And[
                Mxs.Equal[u.ENormSquared().ScalarValue, MaximaExpr.One]
            ].Evaluate();

        var unitLengthAssumption2 = 
            Mxs.And[
                Mxs.Equal[v.ENormSquared().ScalarValue, MaximaExpr.One]
            ].Evaluate();

        var unitLengthAssumption = 
            Mxs.And[unitLengthAssumption1, unitLengthAssumption2];

        var rotor1 =
            u.GetEuclideanPureRotorTo(v);

        var rotor2 =
            rotor1.GetPureRotorInverse();

        var rotorMv1 = rotor1.Multivector.SimplifyScalars(unitLengthAssumption);
        var rotorMv2 = rotor2.Multivector.SimplifyScalars(unitLengthAssumption);
            
        //var rotorMatrix =
        //    rotor.GetVectorsMappingArray(
        //        (int) VSpaceDimensions,
        //        (int) VSpaceDimensions
        //    ).SimplifyScalars(unitLengthAssumption);

        //var rotorMatrixDet =
        //    Mxs.Det[rotorMatrix].FullSimplify(unitLengthAssumption);

        var v1 =
            rotor1.OmMap(u); //.SimplifyScalars(unitLengthAssumption);

        var u1 = 
            rotor2.OmMap(v); //.SimplifyScalars(unitLengthAssumption);

        // Display a LaTeX representation of the vectors and their outer product
        Console.WriteLine($@"\boldsymbol{{u}} = {LaTeXComposer.GetMultivectorText(u)}");
        Console.WriteLine($@"\boldsymbol{{v}} = {LaTeXComposer.GetMultivectorText(v)}");
        Console.WriteLine($@"rotor = {LaTeXComposer.GetMultivectorText(rotorMv1)}");
        //Console.WriteLine($@"rotor matrix = {LaTeXComposer.GetArrayDisplayEquationText(rotorMatrix)}");
        //Console.WriteLine($@"det(matrix2 * matrix1) = {LaTeXComposer.GetScalarText(rotorMatrixDet)}");
        Console.WriteLine($@"rotor matrix * u = {LaTeXComposer.GetMultivectorText(v1)}");
        Console.WriteLine($@"rotor matrix transpose * v = {LaTeXComposer.GetMultivectorText(u1)}");
        Console.WriteLine();
    }

    public static void Execute3()
    {
        var e1 = GeometricProcessor.VectorTerm(0, MaximaExpr.MinusOne);
        var u = GeometricProcessor.Vector(VSpaceDimensions, i => $"u[{i + 1}]");
        var v = GeometricProcessor.Vector(VSpaceDimensions, i => $"v[{i + 1}]");

        var unitLengthAssumption1 =
            Mxs.And[
                Mxs.Equal[u.ENormSquared().ScalarValue, MaximaExpr.One]
            ].Evaluate();

        var unitLengthAssumption2 = 
            Mxs.And[
                Mxs.Equal[v.ENormSquared().ScalarValue, MaximaExpr.One]
            ].Evaluate();

        var unitLengthAssumption = 
            Mxs.And[unitLengthAssumption1, unitLengthAssumption2];

        var rotor1 =
            u.GetEuclideanPureRotorTo(e1);

        var rotor2 =
            e1.GetEuclideanPureRotorTo(v);

        var rotorMv = rotor2.Multivector.SimplifyScalars(unitLengthAssumption2);
        var rotorMvReverse = rotorMv.Reverse();

        //var u1 =
        //    rotorMv.EGp(e1).FullSimplifyScalars(unitLengthAssumption2);

        var indicesArray1 =
            VSpaceDimensions
                .GetBasisBladeIDsOfGrades(1, 3)
                .Select(i => (int)i)
                .ToArray();

        var indicesArray2 =
            VSpaceDimensions
                .GetBasisBladeIDsOfGrade(1)
                .Select(i => (int)i)
                .ToArray();

        var matrix1 =
            ScalarProcessor
                .CreateLinUnilinearMap(
                    VSpaceDimensions,
                    i => rotorMv.EGp(GeometricProcessor.KVectorTerm((IndexSet) i)).MultivectorToLinVector()
                )
                .ToArray((int)GaSpaceDimensions)
                .GetShallowCopy(indicesArray1, indicesArray1)
                .SimplifyScalars(unitLengthAssumption2);

        var matrix2 =
            ScalarProcessor
                .CreateLinUnilinearMap(
                    VSpaceDimensions,
                    i => GeometricProcessor.KVectorTerm((IndexSet)i).EGp(rotorMvReverse).MultivectorToLinVector()
                )
                .ToArray((int)GaSpaceDimensions)
                .GetShallowCopy(indicesArray1, indicesArray1)
                .SimplifyScalars(unitLengthAssumption2);

        //var det1 = 
        //    Mxs.Det[matrix1.ToArrayExpr()].FullSimplify(unitLengthAssumptionExpr2);

        //var det2 = 
        //    Mxs.Det[matrix2.ToArrayExpr()].FullSimplify(unitLengthAssumptionExpr2);

        var rotorMatrix =
            rotor2.GetVectorMapPart(VSpaceDimensions).ToArray(VSpaceDimensions).SimplifyScalars(unitLengthAssumption2);

        var matrixDot =
            Mxs.Dot[matrix2.ToMatrixExpr(), matrix1.ToMatrixExpr()].FullSimplify(unitLengthAssumption2);

        var matrixDotDet =
            Mxs.Det[matrixDot].FullSimplify(unitLengthAssumption2);

        var v1 = rotorMatrix.MapVector(e1.ToLinVector()).FullSimplifyScalars(unitLengthAssumption2);
        var v2 = rotorMatrix.Transpose().MapVector(v.ToLinVector()).FullSimplifyScalars(unitLengthAssumption2);

        // Display a LaTeX representation of the vectors and their outer product
        Console.WriteLine($@"\boldsymbol{{u}} = {LaTeXComposer.GetMultivectorText(u)}");
        Console.WriteLine($@"\boldsymbol{{v}} = {LaTeXComposer.GetMultivectorText(v)}");
        Console.WriteLine($@"rotor = {LaTeXComposer.GetMultivectorText(rotorMv)}");
        //Console.WriteLine($@"rotor gp \boldsymbol{{e2}} = {LaTeXComposer.GetMultivectorText(u1)}");
        Console.WriteLine($@"rotor matrix = {LaTeXComposer.GetArrayDisplayEquationText(rotorMatrix)}");
        Console.WriteLine($@"matrix1 = {LaTeXComposer.GetArrayDisplayEquationText(matrix1)}");
        Console.WriteLine($@"matrix2 = {LaTeXComposer.GetArrayDisplayEquationText(matrix2)}");
        Console.WriteLine($@"matrix2 * matrix1 = {LaTeXComposer.GetScalarText(matrixDot)}");
        Console.WriteLine($@"det(matrix2 * matrix1) = {LaTeXComposer.GetScalarText(matrixDotDet)}");
        //Console.WriteLine($@"det(matrix1) = {LaTeXComposer.GetScalarText(det1)}");
        //Console.WriteLine($@"det(matrix2) = {LaTeXComposer.GetScalarText(det2)}");
        Console.WriteLine($@"rotor matrix * e1 = {LaTeXComposer.GetVectorText(v1)}");
        Console.WriteLine($@"rotor matrix transpose * v = {LaTeXComposer.GetVectorText(v2)}");
        Console.WriteLine();

    }
}