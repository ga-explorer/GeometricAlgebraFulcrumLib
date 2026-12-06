using GeometricAlgebraFulcrumLib.Algebra.Scalars;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Decimal;

namespace GeometricAlgebraFulcrumLib.Samples.Algebra.Scalars
{
    public static class DecimalScalarsSamples
    {
        public static void Example1()
        {
            var sinCoeffs =
                ChebyshevUtils.GetChebyshevCoefficients(
                    x => MathM.Sin(x),
                    -MathM.Pi,
                    MathM.Pi, 
                    16
                );
            
            var ln2 = (decimal)Math.Log(2.0);
            var expCoeffs = ChebyshevUtils.GetChebyshevCoefficients(
                x => MathM.Exp(x),
                -ln2 / 2, 
                ln2 / 2, 
                16
            );

            var logCoeffs = ChebyshevUtils.GetChebyshevCoefficients(
                x => MathM.Log(x),
                (decimal)Math.Sqrt(0.5), 
                (decimal)Math.Sqrt(2.0), 
                16
            );
            
            Console.WriteLine("Sin coefficients:");
            for (var i = 0; i < sinCoeffs.Length; i++)
                Console.WriteLine($"c[{i}] = {sinCoeffs[i]}m;");
            Console.WriteLine();

            Console.WriteLine("Exp coefficients:");
            for (var i = 0; i < expCoeffs.Length; i++)
                Console.WriteLine($"c[{i}] = {expCoeffs[i]}m;");
            Console.WriteLine();

            Console.WriteLine("Log coefficients:");
            for (var i = 0; i < logCoeffs.Length; i++)
                Console.WriteLine($"c[{i}] = {logCoeffs[i]}m;");
            Console.WriteLine();
        }
    }
}
