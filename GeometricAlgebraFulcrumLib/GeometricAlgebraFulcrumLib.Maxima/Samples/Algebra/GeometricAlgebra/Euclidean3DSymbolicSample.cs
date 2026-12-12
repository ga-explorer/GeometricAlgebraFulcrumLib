using System;
using GeometricAlgebraFulcrumLib.Maxima.MetaProgramming;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.LinearMaps;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Processors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Generic.LinearMaps;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Generic.Matrices;
using GeometricAlgebraFulcrumLib.Maxima.Algebra;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;
namespace GeometricAlgebraFulcrumLib.Maxima.Samples.Algebra.GeometricAlgebra;

public static class Euclidean3DSymbolicSample
{
    public static void Execute()
    {
        var n = 3;

        var scalarProcessor =
            ScalarProcessorOfMaximaExpr.Instance;

        var processor =
            XGaProcessor<MaximaExpr>.CreateEuclidean(scalarProcessor);

        var v = processor.Vector(
            "v[1]", "v[2]", "v[3]"
        );

        var u = processor.Vector(
            "u[1]", "u[2]", "u[3]"
        );


        var rotor =
            v.GetEuclideanPureRotorTo(u);

        var rotorMv = rotor.Multivector;
        var rotorMvReverse = rotor.Multivector.Reverse();

        var unitLengthAssumptionExpr =
            Mxs.And[
                Mxs.Equal[v.ENormSquared().ScalarValue, MaximaExpr.One],
                Mxs.Equal[u.ENormSquared().ScalarValue, MaximaExpr.One]
            ];

        var rotorMatrix =
            rotor
                .GetMultivectorMapArray(n, n)
                .SimplifyScalars(unitLengthAssumptionExpr);

        var rotorMatrix1 =
            scalarProcessor.CreateLinUnilinearMap(
                    n,
                    (index) =>
                        rotorMv.EGp(processor.VectorTerm(index)).GetVectorPart().ToLinVector()
                )
                .ToArray(n, n)
                .SimplifyScalars(unitLengthAssumptionExpr);

        var rotorMatrix2 =
            scalarProcessor.CreateLinUnilinearMap(
                    n,
                    (index) =>
                        processor.VectorTerm(index).EGp(rotorMvReverse).GetVectorPart().ToLinVector()
                )
                .ToArray(n, n)
                .SimplifyScalars(unitLengthAssumptionExpr);

        var rotorMatrix21 =
            scalarProcessor.MatrixProduct(
                rotorMatrix2,
                rotorMatrix1
            ).SimplifyScalars(unitLengthAssumptionExpr);

        var vMatrix = v.VectorToColumnArray2D(n);
        var uMatrix = u.VectorToColumnArray2D(n);
        var u1 = Mxs.Expand[rotor.OmMap(v).ToColumnVectorMatrixExpr(n)].Evaluate();
        var u2 = Mxs.Expand[scalarProcessor.MatrixProduct(rotorMatrix, vMatrix)].Evaluate();
        var u3 = Mxs.Expand[scalarProcessor.MatrixProduct(rotorMatrix21, vMatrix)].Evaluate();
        var u4 = Mxs.Expand[scalarProcessor.MatrixProduct(scalarProcessor.MatrixProduct(rotorMatrix2, rotorMatrix1), vMatrix)].Evaluate();

        Console.WriteLine("Rotor Matrix:");
        Console.WriteLine(rotorMatrix.ToString());
        Console.WriteLine();

        Console.WriteLine("Rotor Matrix1:");
        Console.WriteLine(rotorMatrix1.ToString());
        Console.WriteLine();

        Console.WriteLine("Rotor Matrix2:");
        Console.WriteLine(rotorMatrix2.ToString());
        Console.WriteLine();

        Console.WriteLine("Rotor Matrix2 * Matrix1:");
        Console.WriteLine(rotorMatrix21.ToString());
        Console.WriteLine();

        Console.WriteLine("v Vector Matrix:");
        Console.WriteLine(vMatrix.ToString());
        Console.WriteLine();

        Console.WriteLine("u Vector Matrix:");
        Console.WriteLine(uMatrix.ToString());
        Console.WriteLine();

        Console.WriteLine("Rotated Vector 1:");
        Console.WriteLine(u1.ToString());
        Console.WriteLine();

        Console.WriteLine("Rotated Vector 2:");
        Console.WriteLine(u2.ToString());
        Console.WriteLine();

        Console.WriteLine("Rotated Vector 3:");
        Console.WriteLine(u3.ToString());
        Console.WriteLine();

        Console.WriteLine("Rotated Vector 4:");
        Console.WriteLine(u4.ToString());
        Console.WriteLine();
    }
}