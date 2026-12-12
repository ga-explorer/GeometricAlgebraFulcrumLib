using System;
using GeometricAlgebraFulcrumLib.Maxima.MetaProgramming;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Generic;
using GeometricAlgebraFulcrumLib.Maxima.Algebra;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Generic;
namespace GeometricAlgebraFulcrumLib.Maxima.Samples.Modeling
{
    public static class SpaceOfSpheresSamples
    {
        public static void SphereEquation()
        {
            var sp = ScalarProcessorOfMaximaExpr.Instance;
            var cga = CGaGeometricSpace<MaximaExpr>.Create5D(sp);
            
            // CGA null vector of sphere with radius r and center (Cx, Cy, Cz)
            var c = cga.EncodeIpnsRound.RealSphere("r", "Cx", "Cy", "Cz");
            
            // General CGA point (x, y, z)
            var p = cga.EncodeIpnsRound.Point("x", "y", "z");

            // Equation of sphere:
            var eq = sp.Times(-2, p.Sp(c));

            Console.WriteLine($"${cga.BasisSpecs.ToLaTeX(eq)}$");
            Console.WriteLine();
        }
    }
}
