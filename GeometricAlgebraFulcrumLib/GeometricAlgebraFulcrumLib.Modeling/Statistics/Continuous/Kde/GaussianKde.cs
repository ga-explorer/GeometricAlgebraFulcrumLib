using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics;
using MathNet.Numerics.Statistics;

namespace GeometricAlgebraFulcrumLib.Modeling.Statistics.Continuous.Kde
{
    public sealed class GaussianKde : IProbabilityKde
    {
        private readonly double[] _x;
        private readonly double[] _hi; // Adaptive bandwidths per sample
        private readonly int _n;

        private const double InvSqrt2Pi = 0.3989422804014327;
        private const double Sqrt2 = 1.4142135623730951;

        /// <summary>
        /// Internal pilot class used to calculate the initial density for adaptive bandwidth scaling.
        /// </summary>
        internal sealed class GaussianKdePilot(double[] x, double h)
        {
            private readonly int _n = x.Length;
            private readonly double _invH = 1.0 / h;
            private readonly double _normalization = InvSqrt2Pi / (x.Length * h);

            public double Pdf(double x1)
            {
                var sum = 0.0;
                for (var i = 0; i < _n; i++)
                {
                    var z = (x1 - x[i]) * _invH;
                    sum += Math.Exp(-0.5 * z * z);
                }
                return sum * _normalization;
            }
        }

        public GaussianKde(IEnumerable<double> samples)
        {
            if (samples == null)
                throw new ArgumentNullException(nameof(samples), "Sample collection cannot be null.");

            _x = samples.ToArray();
            _n = _x.Length;
            
            if (_n < 5)
                throw new ArgumentException("KDE requires at least 5 samples for reliable bandwidth estimation.");

            // 1. Initial global bandwidth using Silverman's Rule
            var h0 = SilvermanBandwidth(_x);
            var pilot = new GaussianKdePilot(_x, h0);

            // 2. Calculate pilot density at each sample point
            var f0 = _x.Select(pilot.Pdf).ToArray();
            
            // 3. Compute geometric mean of pilot densities for adaptive scaling
            var logG = f0.Select(t => Math.Log(Math.Max(t, 1e-300))).Average();
            var g = Math.Exp(logG);

            // 4. Calculate local adaptive bandwidths (hi)
            _hi = new double[_n];
            for (var i = 0; i < _n; i++)
            {
                // Local bandwidth scales inversely with the square root of density
                _hi[i] = h0 * Math.Sqrt(g / Math.Max(f0[i], 1e-300));
            }
        }

        /* ===================== QUERIES ===================== */

        public double Pdf(double x)
        {
            var sum = 0.0;
            for (var i = 0; i < _n; i++)
            {
                var h = _hi[i];
                var z = (x - _x[i]) / h;
                sum += Math.Exp(-0.5 * z * z) / h;
            }
            return (InvSqrt2Pi / _n) * sum;
        }

        public double PdfLog(double x)
        {
            var maxLogTerm = double.NegativeInfinity;
            var logTerms = new double[_n];

            // Use Log-Sum-Exp trick for numerical stability
            for (var i = 0; i < _n; i++)
            {
                var h = _hi[i];
                var z = (x - _x[i]) / h;
                var logTerm = -0.5 * z * z - Math.Log(h);
                logTerms[i] = logTerm;
                
                if (logTerm > maxLogTerm) maxLogTerm = logTerm;
            }

            var sumExp = 0.0;
            for (var i = 0; i < _n; i++)
                sumExp += Math.Exp(logTerms[i] - maxLogTerm);

            return Math.Log(InvSqrt2Pi / _n) + maxLogTerm + Math.Log(sumExp);
        }

        public double PdfDerivative1(double x)
        {
            var sum = 0.0;
            for (var i = 0; i < _n; i++)
            {
                var h = _hi[i];
                var z = (x - _x[i]) / h;
                sum += -z * Math.Exp(-0.5 * z * z) / (h * h);
            }
            return (InvSqrt2Pi / _n) * sum;
        }

        public double PdfDerivative2(double x)
        {
            var sum = 0.0;
            for (var i = 0; i < _n; i++)
            {
                var h = _hi[i];
                var z = (x - _x[i]) / h;
                sum += (z * z - 1.0) * Math.Exp(-0.5 * z * z) / (h * h * h);
            }
            return (InvSqrt2Pi / _n) * sum;
        }

        public double Cdf(double x)
        {
            var sum = 0.0;
            for (var i = 0; i < _n; i++)
            {
                // CDF of Gaussian is based on the Error Function
                sum += SpecialFunctions.Erf((x - _x[i]) / (_hi[i] * Sqrt2));
            }
            return 0.5 + sum / (2.0 * _n);
        }

        /// <summary>
        /// Newton-Raphson quantile solver with interval bracketing.
        /// </summary>
        public double Quantile(double p, int maxIterations = 50, double tolerance = Float64Utils.DefaultTolerance)
        {
            if (p <= 0.0) return _x.Min() - 3 * SilvermanBandwidth(_x);
            if (p >= 1.0) return _x.Max() + 3 * SilvermanBandwidth(_x);

            // Initial guess using data range
            var a = _x.Min() - 5 * SilvermanBandwidth(_x);
            var b = _x.Max() + 5 * SilvermanBandwidth(_x);
            var x = 0.5 * (a + b);

            for (var i = 0; i < maxIterations; i++)
            {
                var currentCdf = Cdf(x);
                var currentPdf = Pdf(x);

                if (currentPdf > 1e-300)
                {
                    var dx = (currentCdf - p) / currentPdf;
                    x -= dx;

                    // If Newton step moves out of bounds, fallback to bisection
                    if (x <= a || x >= b)
                        x = 0.5 * (a + b);
                }
                else
                {
                    x = 0.5 * (a + b);
                }

                if (currentCdf < p) a = x;
                else b = x;

                if (Math.Abs(b - a) < tolerance) break;
            }

            return x;
        }

        /* ===================== BANDWIDTH ===================== */

        private static double SilvermanBandwidth(double[] data)
        {
            var n = data.Length;
            var std = data.StandardDeviation();
            var iqr = data.InterquartileRange();

            // Use the minimum of standard deviation and normalized IQR for robustness
            var scale = Math.Min(std, iqr / 1.34);
            if (scale <= 0.0) scale = std; 

            return 0.9 * scale * Math.Pow(n, -0.2);
        }
    }
}
