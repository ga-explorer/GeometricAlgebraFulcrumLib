using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;

namespace GeometricAlgebraFulcrumLib.Modeling.Statistics.Continuous.Kde
{
    public sealed class ChebyshevKde : IProbabilityKde
    {
        private readonly Segment[] _segments;
        private readonly int _order;
        private readonly double _xMin;
        private readonly double _xMax;
        private readonly double _dx;

        /* ===================== PUBLIC API ===================== */

        public ChebyshevKde(IEnumerable<double> samples, int order = 64, int segments = 4, double quantileLow = 0.001, double quantileHigh = 0.999)
        {
            if (samples == null)
                throw new ArgumentNullException(nameof(samples), "Insufficient samples.");

            _order = order;
            var sorted = samples.OrderBy(x => x).ToArray();
            
            if (sorted.Length < 10)
                throw new ArgumentException("Insufficient samples for Chebyshev approximation.");
            
            // Domain selection based on sample quantiles
            var low = Quantile(sorted, quantileLow);
            var high = Quantile(sorted, quantileHigh);

            // Add Gaussian tail padding for safety
            var sigma = MathNet.Numerics.Statistics.Statistics.StandardDeviation(sorted);
            _xMin = low - 3.0 * sigma;
            _xMax = high + 3.0 * sigma;

            // Use the optimized GaussianKde as the pilot density
            var kde = new GaussianKde(sorted);

            _segments = new Segment[segments];
            _dx = (_xMax - _xMin) / segments;

            // Initialize segments piecewise
            for (var i = 0; i < segments; i++)
            {
                var a = _xMin + i * _dx;
                var b = a + _dx;
                _segments[i] = new Segment(kde, a, b, order);
            }

            // Normalize CDF offsets to ensure C0 continuity
            var cumulative = 0.0;
            foreach (var s in _segments)
            {
                s.CdfOffset = cumulative;
                cumulative += s.CdfAtRight;
            }

            // Final normalization to ensure total probability equals 1.0
            foreach (var s in _segments)
                s.NormalizeCdf(cumulative);
        }

        /* ===================== QUERIES ===================== */

        public double Pdf(double x) => FindSegment(x)?.Pdf(x) ?? 0.0;

        public double PdfLog(double x) => FindSegment(x)?.LogPdf(x) ?? double.NegativeInfinity;

        public double PdfDerivative1(double x) => FindSegment(x)?.PdfDerivative(x) ?? 0.0;

        public double PdfDerivative2(double x) => FindSegment(x)?.PdfSecondDerivative(x) ?? 0.0;

        public double Cdf(double x)
        {
            if (x <= _xMin) return 0.0;
            if (x >= _xMax) return 1.0;

            return FindSegment(x)!.Cdf(x);
        }

        public double Quantile(double p, int maxIterations = 50, double tolerance = Float64Utils.DefaultTolerance)
        {
            if (p <= 0.0) return _xMin;
            if (p >= 1.0) return _xMax;

            // 1. Binary search to find the correct segment based on CDF offset
            Segment? seg = null;
            foreach (var s in _segments)
            {
                if (p <= s.CdfOffset + s.CdfAtRight)
                {
                    seg = s;
                    break;
                }
            }
            seg ??= _segments[^1];

            // 2. Newton-Raphson root finding on the specific segment
            var a = seg.A;
            var b = seg.B;
            var x = 0.5 * (a + b);

            for (var i = 0; i < maxIterations; i++)
            {
                var cdfValue = seg.Cdf(x);
                var pdfValue = seg.Pdf(x);

                if (pdfValue > 1e-300)
                {
                    var dx = (cdfValue - p) / pdfValue;
                    x -= dx;

                    // Revert to bisection if Newton step exits segment bounds
                    if (x <= a || x >= b) x = 0.5 * (a + b);
                }
                else
                {
                    x = 0.5 * (a + b);
                }

                if (cdfValue < p) a = x;
                else b = x;

                if (Math.Abs(b - a) < tolerance) break;
            }

            return x;
        }

        /* ===================== INTERNAL ===================== */

        /// <summary>
        /// O(1) Segment lookup using direct indexing.
        /// </summary>
        private Segment? FindSegment(double x)
        {
            if (x < _xMin || x > _xMax) return null;
            
            var index = (int)((x - _xMin) / _dx);
            index = Math.Clamp(index, 0, _segments.Length - 1);
            
            return _segments[index];
        }

        private static double Quantile(double[] sorted, double q)
        {
            var pos = q * (sorted.Length - 1);
            var i = (int)pos;
            var frac = pos - i;

            return sorted[i] * (1 - frac) + 
                   sorted[Math.Min(i + 1, sorted.Length - 1)] * frac;
        }

        /* ===================================================== */
        /* ===================== SEGMENT ======================= */
        /* ===================================================== */

        private sealed class Segment
        {
            public readonly double A, B;
            private readonly double[] _pdf, _logPdf, _cdf, _d1, _d2;

            public double CdfOffset;
            public double CdfAtRight;

            public Segment(GaussianKde kde, double a, double b, int order)
            {
                A = a;
                B = b;
                _pdf = Fit(kde.Pdf, a, b, order);
                _logPdf = Fit(x => Math.Log(Math.Max(kde.Pdf(x), 1e-300)), a, b, order);
                _d1 = Differentiate(_pdf, a, b);
                _d2 = Differentiate(_d1, a, b);
    
                var tempCdf = Integrate(_pdf, a, b);
                // Correctly measure the area of this segment
                CdfAtRight = EvaluateRaw(tempCdf, b, a, b) - EvaluateRaw(tempCdf, a, a, b);
                _cdf = tempCdf;
            }

            public void NormalizeCdf(double total)
            {
                for (var i = 0; i < _cdf.Length; i++) _cdf[i] /= total;
                CdfAtRight /= total;
                CdfOffset /= total;
            }

            public double Pdf(double x) => Evaluate(_pdf, x);
            
            public double LogPdf(double x) => Evaluate(_logPdf, x);
            
            public double PdfDerivative(double x) => Evaluate(_d1, x);
            
            public double PdfSecondDerivative(double x) => Evaluate(_d2, x);
            
            public double Cdf(double x) => CdfOffset + (Evaluate(_cdf, x) - Evaluate(_cdf, A));

            private double Evaluate(double[] c, double x) => EvaluateRaw(c, x, A, B);

            /// <summary>
            /// Clenshaw's Algorithm for stable polynomial evaluation.
            /// </summary>
            private static double EvaluateRaw(double[] c, double x, double a, double b)
            {
                var t = (2 * x - (b + a)) / (b - a);
                double b1 = 0, b2 = 0;

                for (var i = c.Length - 1; i >= 1; i--)
                {
                    var temp = b1;
                    b1 = 2 * t * b1 - b2 + c[i];
                    b2 = temp;
                }

                return t * b1 - b2 + c[0];
            }

            private static double[] Fit(Func<double, double> f, double a, double b, int n)
            {
                var vals = new double[n];
                for (var k = 0; k < n; k++)
                {
                    var t = Math.Cos(Math.PI * (k + 0.5) / n);
                    var x = 0.5 * ((b - a) * t + (b + a));
                    vals[k] = f(x);
                }

                var c = new double[n];
                for (var j = 0; j < n; j++)
                {
                    double sum = 0;
                    for (var k = 0; k < n; k++)
                        sum += vals[k] * Math.Cos(Math.PI * j * (k + 0.5) / n);
                    c[j] = 2.0 * sum / n;
                }

                c[0] *= 0.5;
                return c;
            }

            private static double[] Differentiate(double[] c, double a, double b)
            {
                var n = c.Length;
                var d = new double[n];

                // Safety check for very low orders
                if (n < 2) return d;

                // The derivative of a Chebyshev polynomial of degree n-1 
                // results in a polynomial of degree n-2. 
                // Thus, the last coefficient d[n-1] remains 0.
                d[n - 2] = 2 * (n - 1) * c[n - 1];

                // Use the recurrence relation: d[k] = d[k+2] + 2*(k+1)*c[k+1]
                // Start from n-3 to ensure d[k+2] (which is d[n-1]) is within bounds.
                for (var k = n - 3; k >= 0; k--)
                {
                    d[k] = d[k + 2] + 2 * (k + 1) * c[k + 1];
                }

                // Scale from the standard interval [-1, 1] to the segment interval [a, b]
                var scale = 2.0 / (b - a);
                for (var i = 0; i < n; i++) 
                {
                    d[i] *= scale;
                }

                return d;
            }
            
            private static double[] Integrate(double[] c, double a, double b)
            {
                var n = c.Length;
                var ic = new double[n + 1]; // Increase size to hold the new degree
    
                // Handle the k=1 term specifically
                if (n > 2) ic[1] = c[0] - c[2] / 2.0;
                else if (n > 0) ic[1] = c[0];

                // Recurrence for k > 1
                for (var k = 2; k < n; k++)
                {
                    // Safety check: if k+1 is out of bounds for 'c', treat c[k+1] as 0
                    var ckPlus1 = (k + 1 < n) ? c[k + 1] : 0.0;
                    ic[k] = (c[k - 1] - ckPlus1) / (2 * k);
                }

                // Highest term
                ic[n] = c[n - 1] / (2 * n);

                // Scale from [-1, 1] to [a, b]
                var scale = (b - a) / 2.0;
                for (var i = 1; i <= n; i++) 
                    ic[i] *= scale;

                return ic; // ic[0] is the integration constant (left as 0.0)
            }
        }
    }
}

//using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;

//namespace GeometricAlgebraFulcrumLib.Modeling.Statistics.Continuous.Kde
//{
//    public sealed class ChebyshevKde : IProbabilityKde
//    {
//        private readonly Segment[] _segments;
//        private readonly int _order;

//        /* ===================== PUBLIC API ===================== */

//        public ChebyshevKde(IEnumerable<double> samples, int order = 64, int segments = 4, double quantileLow = 0.001, double quantileHigh = 0.999)
//        {
//            if (samples == null)
//                throw new ArgumentException("Insufficient samples.");

//            _order = order;

//            // ----- Automatic domain selection -----
//            var sorted = samples.OrderBy(x => x).ToArray();
            
//            if (sorted.Length < 10)
//                throw new ArgumentException("Insufficient samples.");
            
//            var xMin = Quantile(sorted, quantileLow);
//            var xMax = Quantile(sorted, quantileHigh);

//            // Gaussian tail padding
//            var sigma = MathNet.Numerics.Statistics.Statistics.StandardDeviation(sorted);
//            xMin -= 3.0 * sigma;
//            xMax += 3.0 * sigma;

//            // ----- KDE -----
//            var kde = new GaussianKde(sorted);

//            // ----- Piecewise domain -----
//            _segments = new Segment[segments];
//            var dx = (xMax - xMin) / segments;

//            for (var i = 0; i < segments; i++)
//            {
//                var a = xMin + i * dx;
//                var b = a + dx;

//                _segments[i] = new Segment(kde, a, b, order);
//            }

//            // Normalize CDF offsets
//            var cumulative = 0.0;
//            foreach (var s in _segments)
//            {
//                s.CdfOffset = cumulative;
//                cumulative += s.CdfAtRight;
//            }

//            // Final normalization
//            foreach (var s in _segments)
//                s.NormalizeCdf(cumulative);
//        }

//        /* ===================== QUERIES ===================== */

//        public double Pdf(double x)
//        {
//            var s = FindSegment(x);
//            return s?.Pdf(x) ?? 0.0;
//        }

//        public double LogPdf(double x)
//        {
//            var s = FindSegment(x);
//            return s?.LogPdf(x) ?? double.NegativeInfinity;
//        }

//        public double PdfDerivative(double x)
//        {
//            var s = FindSegment(x);
//            return s?.PdfDerivative(x) ?? 0.0;
//        }

//        public double PdfSecondDerivative(double x)
//        {
//            var s = FindSegment(x);
//            return s?.PdfSecondDerivative(x) ?? 0.0;
//        }

//        public double Cdf(double x)
//        {
//            if (x <= _segments[0].A) return 0.0;
//            if (x >= _segments[^1].B) return 1.0;

//            var s = FindSegment(x);
//            return s!.Cdf(x);
//        }

//        public double Quantile(double p, int maxIterations = 50, double tolerance = Float64Utils.DefaultTolerance)
//        {
//            if (p <= 0.0) return _segments[0].A;
//            if (p >= 1.0) return _segments[^1].B;

//            Segment? seg = null;
//            foreach (var s in _segments)
//            {
//                if (p <= s.CdfOffset + s.CdfAtRight)
//                {
//                    seg = s;
//                    break;
//                }
//            }

//            if (seg == null)
//                return _segments[^1].B;

//            var a = seg.A;
//            var b = seg.B;
//            var x = 0.5 * (a + b);

//            for (var i = 0; i < maxIterations; i++)
//            {
//                var cdfValue = seg.Cdf(x);
//                var pdfValue = seg.Pdf(x);

//                if (pdfValue > 1e-300)
//                {
//                    var dx = (cdfValue - p) / pdfValue;
//                    x -= dx;

//                    if (x <= a || x >= b)
//                        x = 0.5 * (a + b);
//                }
//                else
//                {
//                    x = 0.5 * (a + b);
//                }

//                if (cdfValue < p)
//                    a = x;
//                else
//                    b = x;

//                if (Math.Abs(b - a) < tolerance)
//                    break;
//            }

//            return x;
//        }

//        /* ===================== INTERNAL ===================== */

//        private Segment? FindSegment(double x)
//        {
//            foreach (var s in _segments)
//                if (x >= s.A && x <= s.B)
//                    return s;

//            return null;
//        }

//        private static double Quantile(double[] sorted, double q)
//        {
//            var pos = q * (sorted.Length - 1);
//            var i = (int)pos;
//            var frac = pos - i;

//            return sorted[i] * (1 - frac) + 
//                   sorted[Math.Min(i + 1, sorted.Length - 1)] * frac;
//        }

//        /* ===================================================== */
//        /* ===================== SEGMENT ======================= */
//        /* ===================================================== */

//        private sealed class Segment
//        {
//            public readonly double A, B;
//            private readonly double[] _pdf;
//            private readonly double[] _logPdf;
//            private readonly double[] _cdf;
//            private readonly double[] _d1;
//            private readonly double[] _d2;

//            public double CdfOffset;
//            public double CdfAtRight;

//            public Segment(GaussianKde kde, double a, double b, int order)
//            {
//                A = a;
//                B = b;

//                _pdf = Fit(kde.Pdf, a, b, order);
//                _logPdf = Fit(x => Math.Log(Math.Max(kde.Pdf(x), 1e-300)), a, b, order);
//                _d1 = Differentiate(_pdf, a, b);
//                _d2 = Differentiate(_d1, a, b);
//                _cdf = Integrate(_pdf, a, b);

//                CdfAtRight = EvaluateRaw(_cdf, b, a, b);
//            }

//            public void NormalizeCdf(double total)
//            {
//                for (var i = 0; i < _cdf.Length; i++)
//                    _cdf[i] /= total;
//                CdfAtRight /= total;
//            }

//            public double Pdf(double x) => Evaluate(_pdf, x);
            
//            public double LogPdf(double x) => Evaluate(_logPdf, x);
            
//            public double PdfDerivative(double x) => Evaluate(_d1, x);
            
//            public double PdfSecondDerivative(double x) => Evaluate(_d2, x);

//            public double Cdf(double x) => CdfOffset + Evaluate(_cdf, x);

//            /* ---------- Chebyshev Core ---------- */

//            private double Evaluate(double[] c, double x)
//            {
//                return EvaluateRaw(c, x, A, B);
//            }

//            private static double EvaluateRaw(double[] c, double x, double a, double b)
//            {
//                var t = (2 * x - (b + a)) / (b - a);
//                double b1 = 0, b2 = 0;

//                for (var i = c.Length - 1; i >= 1; i--)
//                {
//                    var temp = b1;
//                    b1 = 2 * t * b1 - b2 + c[i];
//                    b2 = temp;
//                }

//                return t * b1 - b2 + c[0];
//            }

//            private static double[] Fit(Func<double, double> f, double a, double b, int n)
//            {
//                var vals = new double[n];
//                for (var k = 0; k < n; k++)
//                {
//                    var t = Math.Cos(Math.PI * (k + 0.5) / n);
//                    var x = 0.5 * ((b - a) * t + (b + a));
//                    vals[k] = f(x);
//                }

//                var c = new double[n];
//                for (var j = 0; j < n; j++)
//                {
//                    double sum = 0;
//                    for (var k = 0; k < n; k++)
//                        sum += vals[k] * Math.Cos(Math.PI * j * (k + 0.5) / n);

//                    c[j] = 2.0 * sum / n;
//                }

//                c[0] *= 0.5;
//                return c;
//            }

//            private static double[] Differentiate(double[] c, double a, double b)
//            {
//                var n = c.Length;
//                var d = new double[n];
//                for (var k = n - 2; k >= 1; k--)
//                    d[k] = d[k + 2] + 2 * (k + 1) * c[k + 1];

//                var scale = 2.0 / (b - a);
//                for (var i = 0; i < n; i++)
//                    d[i] *= scale;

//                return d;
//            }

//            private static double[] Integrate(double[] c, double a, double b)
//            {
//                var n = c.Length;
//                var ic = new double[n];
//                ic[1] = c[0] - c[2] / 2.0;

//                for (var k = 2; k < n - 1; k++)
//                    ic[k] = (c[k - 1] - c[k + 1]) / (2 * k);

//                var scale = (b - a) / 2.0;
//                for (var i = 0; i < n; i++)
//                    ic[i] *= scale;

//                return ic;
//            }
//        }
//    }
//}
