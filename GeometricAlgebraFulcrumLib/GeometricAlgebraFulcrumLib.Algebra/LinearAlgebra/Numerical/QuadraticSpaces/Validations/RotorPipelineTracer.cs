using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations;

public static class RotorPipelineTracer
{
    public static void Trace(int p = 5, int q = 2, int iterations = 100)
    {
        var space = WittQuadraticSpace.Witt(p, q);
        var random = new Random(42);
        var dim = p + q;

        // Witt metric M (null-pair swap), built locally:
        var M = DenseMatrix.Build.Dense(dim, dim);
        for (var i = 0; i < q; i++) { M[2*i, 2*i+1] = 1d; M[2*i+1, 2*i] = 1d; }
        for (var i = 2*q; i < dim; i++) M[i, i] = 1d;

        double eExp = 0, eDecomp = 0, eLog = 0, eEnd = 0;
        Matrix<double> worstL = null, worstR = null;

        for (var it = 0; it < iterations; it++)
        {
            var C = space.RandomBivector(random, -0.5, 0.5).CoefficientsMatrix;
            var L = space.BivectorIsometryGeneratorFromCoefficientsMatrix(C); // C*M, exact

            var R = L.ExpOfWittMetricSkewSymmetric(
                space.PositiveDimensions, space.NegativeDimensions, space.Tolerances.Zero);

            // [1] exp fidelity — no other test in the suite measures this
            var e1 = (R - L.ExpViaScalingAndSquaring()).L2Norm();
            if (e1 > eExp) { eExp = e1; worstL = L; worstR = R; }

            // [2] decomposition + reconstruction fidelity
            var R2 = space.SimilitudeFromIsometryMatrix(R, 1).GetIsometryMatrix();
            eDecomp = Math.Max(eDecomp, (R - R2).L2Norm());

            // [3] log fidelity — only test 5 ever exercises this on Witt rotors
            eLog = Math.Max(eLog, (R.LogOfMatrix() - L).L2Norm());

            // [4] full log path (what test 5 measures, minus the Similitude detour)
            eEnd = Math.Max(eEnd, (C - space.BivectorFromRotorMatrix(R).CoefficientsMatrix).L2Norm());
        }

        Console.WriteLine($"[1] exp fidelity     ||R - exp(L)||           : {eExp:E3}");
        Console.WriteLine($"[2] decomp fidelity  ||R - reconstruction||   : {eDecomp:E3}");
        Console.WriteLine($"[3] log fidelity     ||LogOfMatrix(R) - L||   : {eLog:E3}");
        Console.WriteLine($"[4] end-to-end       ||C - Log(exp(C*M))*M||  : {eEnd:E3}");

        if (eExp > 1e-9 && worstR != null)
        {
            var I = DenseMatrix.CreateIdentity(dim);
            Console.WriteLine($"\nFingerprints of worst exp failure (||L||_F = {worstL.L2Norm():F3}):");
            Console.WriteLine($"    exp(L)  [correct] : {(worstR - worstL.ExpViaScalingAndSquaring()).L2Norm():E3}");
            Console.WriteLine($"    exp(L^T)          : {(worstR - worstL.Transpose().ExpViaScalingAndSquaring()).L2Norm():E3}");
            Console.WriteLine($"    exp(-L)           : {(worstR - (worstL * -1.0).ExpViaScalingAndSquaring()).L2Norm():E3}");
            Console.WriteLine($"    M*exp(L)*M        : {(worstR - M * worstL.ExpViaScalingAndSquaring() * M).L2Norm():E3}");
            Console.WriteLine($"    cayley(L)         : {(worstR - (I - worstL * 0.5).Inverse() * (I + worstL * 0.5)).L2Norm():E3}");
        }
    }
    
    // public static Matrix<double> ExpViaScalingAndSquaring(this Matrix<double> a)
    // {
    //     var n = a.RowCount;
    //     var norm = a.InfinityNorm();
    //
    //     var s = 0;
    //     if (norm > 0.25)
    //         s = (int)Math.Ceiling(Math.Log(norm / 0.25, 2.0));
    //
    //     var b = s == 0 ? a : a * Math.Pow(2.0, -s);
    //
    //     Matrix<double> result = DenseMatrix.CreateIdentity(n);
    //     Matrix<double> term   = DenseMatrix.CreateIdentity(n);
    //
    //     for (var k = 1; k <= 30; k++)
    //     {
    //         term = term * b * (1.0 / k);
    //         result = result + term;
    //         if (term.L2Norm() < 1e-18) break;
    //     }
    //
    //     for (var i = 0; i < s; i++)
    //         result = result * result;
    //
    //     return result;
    // }
}