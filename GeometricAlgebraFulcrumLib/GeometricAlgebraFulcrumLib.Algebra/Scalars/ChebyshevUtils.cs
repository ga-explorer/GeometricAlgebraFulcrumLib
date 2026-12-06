using BigFloatLibrary;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Decimal;

namespace GeometricAlgebraFulcrumLib.Algebra.Scalars
{
    public static class ChebyshevUtils
    {
        
        public static double ChebyshevTGetValue(int degree, double x)
        {
            if (degree < 0) throw new ArgumentOutOfRangeException(nameof(degree));
            if (degree == 0) return 1d;
            if (degree == 1) return x;

            var t0 = 1d;
            var t1 = x;
            
            for (var n = 1; n < degree; n++)
            {
                var t2 = 2d * x * t1 - t0;
                t0 = t1;
                t1 = t2;
            }
            return t1;
        }
        
        public static double ChebyshevUGetValue(int degree, double x)
        {
            if (degree < 0) throw new ArgumentOutOfRangeException(nameof(degree));
            if (degree == 0) return 1d;
            if (degree == 1) return 2d * x;

            var u0 = 1d;
            var u1 = 2d * x;

            for (var n = 1; n < degree; n++)
            {
                var u2 = 2d * x * u1 - u0;
                u0 = u1;
                u1 = u2;
            }
            return u1;
        }


        public static decimal ChebyshevTGetValue(int degree, decimal x)
        {
            if (degree < 0) throw new ArgumentOutOfRangeException(nameof(degree));
            if (degree == 0) return decimal.One;
            if (degree == 1) return x;

            var t0 = decimal.One;
            var t1 = x;
            
            for (var n = 1; n < degree; n++)
            {
                var t2 = 2m * x * t1 - t0;
                t0 = t1;
                t1 = t2;
            }
            return t1;
        }
        
        public static decimal ChebyshevUGetValue(int degree, decimal x)
        {
            if (degree < 0) throw new ArgumentOutOfRangeException(nameof(degree));
            if (degree == 0) return decimal.One;
            if (degree == 1) return 2m * x;

            var u0 = decimal.One;
            var u1 = 2m * x;

            for (var n = 1; n < degree; n++)
            {
                var u2 = 2m * x * u1 - u0;
                u0 = u1;
                u1 = u2;
            }
            return u1;
        }


        public static Fixed128.Fixed128 ChebyshevTGetValue(int degree, Fixed128.Fixed128 x)
        {
            if (degree < 0) throw new ArgumentOutOfRangeException(nameof(degree));
            if (degree == 0) return Fixed128.Fixed128.One;
            if (degree == 1) return x;

            var t0 = Fixed128.Fixed128.One;
            var t1 = x;
            
            for (var n = 1; n < degree; n++)
            {
                var t2 = Fixed128.Fixed128.Two * x * t1 - t0;
                t0 = t1;
                t1 = t2;
            }
            return t1;
        }

        public static Fixed128.Fixed128 ChebyshevUGetValue(int degree, Fixed128.Fixed128 x)
        {
            if (degree < 0) throw new ArgumentOutOfRangeException(nameof(degree));
            if (degree == 0) return Fixed128.Fixed128.One;
            if (degree == 1) return Fixed128.Fixed128.Two * x;

            var u0 = Fixed128.Fixed128.One;
            var u1 = Fixed128.Fixed128.Two * x;

            for (var n = 1; n < degree; n++)
            {
                var u2 = Fixed128.Fixed128.Two * x * u1 - u0;
                u0 = u1;
                u1 = u2;
            }
            return u1;
        }
        
        
        public static BigFloat ChebyshevTGetValue(int degree, BigFloat x)
        {
            if (degree < 0) throw new ArgumentOutOfRangeException(nameof(degree));
            if (degree == 0) return 1;
            if (degree == 1) return x;

            var t0 = (BigFloat)1;
            var t1 = x;
            
            for (var n = 1; n < degree; n++)
            {
                var t2 = 2 * x * t1 - t0;
                t0 = t1;
                t1 = t2;
            }
            return t1;
        }
        
        public static BigFloat ChebyshevUGetValue(int degree, BigFloat x)
        {
            if (degree < 0) throw new ArgumentOutOfRangeException(nameof(degree));
            if (degree == 0) return 1;
            if (degree == 1) return 2 * x;

            var u0 = (BigFloat)1;
            var u1 = 2 * x;

            for (var n = 1; n < degree; n++)
            {
                var u2 = 2 * x * u1 - u0;
                u0 = u1;
                u1 = u2;
            }
            return u1;
        }


        
        /// <summary>
        /// Compute Chebyshev coefficients using discrete cosine transform (numerical)
        /// </summary>
        /// <param name="f"></param>
        /// <param name="a"></param>
        /// <param name="b"></param>
        /// <param name="n"></param>
        /// <returns></returns>
        public static double[] GetChebyshevCoefficients(Func<double, double> f, double a, double b, int n)
        {
            // n = number of coefficients (order)
            const int m = 2000; // number of sample points (higher = more accuracy)
            var fx = new double[m];
            var theta = new double[m];
            var coeff = new double[n];
            
            for (var k = 0; k < m; k++)
            {
                // cos mapping for Chebyshev nodes
                theta[k] = Math.PI * (k + 0.5) / m;
                var x = Math.Cos(theta[k]) * ((b - a) / 2d) + (a + b) / 2d;
                fx[k] = f(x);
            }

            // Compute coefficients
            for (var j = 0; j < n; j++)
            {
                double sum = 0;
                for (var k = 0; k < m; k++)
                    sum += fx[k] * Math.Cos(j * theta[k]);
                coeff[j] = (2d / m) * sum;
            }
            coeff[0] /= 2d;
            return coeff;
        }

        /// <summary>
        /// Compute Chebyshev coefficients using discrete cosine transform (numerical)
        /// </summary>
        /// <param name="f"></param>
        /// <param name="a"></param>
        /// <param name="b"></param>
        /// <param name="n"></param>
        /// <returns></returns>
        public static decimal[] GetChebyshevCoefficients(Func<decimal, decimal> f, decimal a, decimal b, int n)
        {
            // n = number of coefficients (order)
            const int m = 2000; // number of sample points (higher = more accuracy)
            var fx = new decimal[m];
            var theta = new decimal[m];
            var coeff = new decimal[n];
        
            for (var k = 0; k < m; k++)
            {
                // cos mapping for Chebyshev nodes
                theta[k] = MathM.Pi * (k + 0.5m) / m;
                var x = MathM.Cos(theta[k]) * ((b - a) / 2m) + (a + b) / 2m;
                fx[k] = f(x);
            }

            // Compute coefficients
            for (var j = 0; j < n; j++)
            {
                decimal sum = 0;
                for (var k = 0; k < m; k++)
                    sum += fx[k] * MathM.Cos(j * theta[k]);
                coeff[j] = (2m / m) * sum;
            }
            coeff[0] /= 2m;
            return coeff;
        }
        
        /// <summary>
        /// Compute Chebyshev coefficients using discrete cosine transform (numerical)
        /// </summary>
        /// <param name="f"></param>
        /// <param name="a"></param>
        /// <param name="b"></param>
        /// <param name="n"></param>
        /// <returns></returns>
        public static BigFloat[] GetChebyshevCoefficients(Func<BigFloat, BigFloat> f, BigFloat a, BigFloat b, int n)
        {
            // n = number of coefficients (order)
            const int m = 2000; // number of sample points (higher = more accuracy)
            var fx = new BigFloat[m];
            var theta = new BigFloat[m];
            var coeff = new BigFloat[n];
        
            for (var k = 0; k < m; k++)
            {
                // cos mapping for Chebyshev nodes
                theta[k] = BigFloat.Constants.Pi * (k + (BigFloat)0.5) / m;
                var x = BigFloat.Cos(theta[k]) * ((b - a) / 2) + (a + b) / 2;
                fx[k] = f(x);
            }

            // Compute coefficients
            for (var j = 0; j < n; j++)
            {
                BigFloat sum = 0;
                for (var k = 0; k < m; k++)
                    sum += fx[k] * BigFloat.Cos(j * theta[k]);
                coeff[j] = (2 / m) * sum;
            }
            coeff[0] /= (BigFloat)2;
            return coeff;
        }

    }
}
