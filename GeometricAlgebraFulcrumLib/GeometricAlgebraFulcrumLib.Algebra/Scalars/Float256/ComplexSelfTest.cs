using System.Globalization;
using System.Numerics;

namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256
{
    /// <summary>
    /// Self-checks for <see cref="Float128Complex"/> and <see cref="Float256Complex"/>:
    /// exact results, identities, branch cuts, special values, parsing and accuracy tools.
    /// Call <see cref="Run"/> once after building (e.g. from a unit test).
    /// </summary>
    public static class ComplexSelfTest
    {
        private const double Tol256 = 1e-60;
        private const double Tol128 = 1e-29;

        private static double Dist(Float256Complex a, Float256Complex b)
        {
            var d = (a - b).Abs();
            var s = b.Abs();
            return (double)(s.IsZero() ? d : d / s);
        }

        public static bool Run(Action<string>? log = null, bool verbose = false)
        {
            var failures = 0;
            var total = 0;

            void Check(string name, bool ok, string detail = "")
            {
                total++;
                if (!ok) failures++;

                if (!ok || verbose)
                    log?.Invoke($"{(ok ? "PASS" : "FAIL")}  {name}{(detail.Length > 0 ? "  " + detail : "")}");
            }

            void Close(string name, Float256Complex actual, Float256Complex expected, double tol = Tol256)
            {
                var d = Dist(actual, expected);
                Check(name, d <= tol, $"rel dist {d:E3}");
            }

            var inv = CultureInfo.InvariantCulture;
            var pi = Float256.Pi;
            var minusZero = new Float256(-0.0);

            // ---- Arithmetic
            Check("(1+2i)(3+4i) == -5+10i", new Float256Complex(1.0, 2.0) * new Float256Complex(3.0, 4.0) == new Float256Complex(-5.0, 10.0));
            Close("(1+2i)/(3+4i)", new Float256Complex(1.0, 2.0) / new Float256Complex(3.0, 4.0), Float256Complex.Parse("(0.44, 0.08)"));
            Close("(1+2i)/(3+4i) (Float128)", new Float128Complex(1.0, 2.0) / new Float128Complex(3.0, 4.0), Float256Complex.Parse("(0.44, 0.08)"), Tol128);
            Close("No overflow in division", new Float256Complex(1e300, 1e300) / new Float256Complex(1e300, 1e300), Float256Complex.One);
            Close("No underflow in division", new Float256Complex(Math.ScaleB(1.0, -1000), Math.ScaleB(3.0, -1000)) / new Float256Complex(Math.ScaleB(1.0, -1000), 0.0), new Float256Complex(1.0, 3.0));
            Check("Scaled product exact", new Float256Complex(Math.ScaleB(1.0, -600), Math.ScaleB(2.0, -600)) * new Float256Complex(Math.ScaleB(3.0, 600), Math.ScaleB(4.0, 600)) == new Float256Complex(-5.0, 10.0));
            Check("1/0 is infinite", (Float256Complex.One / Float256Complex.Zero).IsInfinity());
            Check("(inf + NaN i)(1 + i) is infinite", (new Float256Complex(double.PositiveInfinity, double.NaN) * new Float256Complex(1.0, 1.0)).IsInfinity());
            Check("(1 + i) / inf is zero", (new Float256Complex(1.0, 1.0) / new Float256Complex(double.PositiveInfinity, 0.0)).IsZero);
            Check("NaN != NaN", Float256Complex.NaN != Float256Complex.NaN);

            var e60 = Math.ScaleB(1.0, -60);
            var cancel = new Float128Complex(Float128.Add(1.0, e60), 1.0) * new Float128Complex(Float128.Subtract(1.0, e60), 1.0);
            Check("Float128Complex product exact under cancellation", cancel.Re == new Float128(-Math.ScaleB(1.0, -120)));

            // ---- Exponential, logarithm, roots, powers
            Check("|exp(i pi) + 1| tiny", (double)(Float256Complex.Exp(new Float256Complex(0.0, pi)) + 1.0).Abs() < 1e-62);
            Check("log(-1 + 0i) == i pi", Float256Complex.Log(new Float256Complex(-1.0, 0.0)) == new Float256Complex(0.0, pi));
            Check("log(-1 - 0i) == -i pi", Float256Complex.Log(new Float256Complex(-1.0, minusZero)) == new Float256Complex(0.0, -pi));
            Close("log(1 + i)", Float256Complex.Log(new Float256Complex(1.0, 1.0)), new Float256Complex(Float256.Ln2 * 0.5, Float256.PiOver4));
            Close("sqrt(-4 + 0i) == 2i", Float256Complex.Sqrt(new Float256Complex(-4.0, 0.0)), new Float256Complex(0.0, 2.0));
            Close("sqrt(-4 - 0i) == -2i", Float256Complex.Sqrt(new Float256Complex(-4.0, minusZero)), new Float256Complex(0.0, -2.0));
            Check("i^2 == -1", Float256Complex.Pow(Float256Complex.I, 2) == -Float256Complex.One);
            Close("sqrt(1e300 i)^2", Float256Complex.Square(Float256Complex.Sqrt(new Float256Complex(0.0, 1e300))), new Float256Complex(0.0, 1e300));

            // ---- Branch cuts of inverse functions
            var ln2PlusSqrt3 = Float256.Log(2.0 + Float256.Sqrt(3.0));
            Close("asin(2 + 0i)", Float256Complex.Asin(new Float256Complex(2.0, 0.0)), new Float256Complex(Float256.PiOver2, ln2PlusSqrt3));
            Close("asin(2 - 0i)", Float256Complex.Asin(new Float256Complex(2.0, minusZero)), new Float256Complex(Float256.PiOver2, -ln2PlusSqrt3));
            Check("atanh(2 + 0i) im == +pi/2", Dist(Float256Complex.Atanh(new Float256Complex(2.0, 0.0)).Im, Float256.PiOver2) < Tol256);
            Check("atanh(2 - 0i) im == -pi/2", Dist(Float256Complex.Atanh(new Float256Complex(2.0, minusZero)).Im, -Float256.PiOver2) < Tol256);
            Close("acosh(0.5 + 0i)", Float256Complex.Acosh(new Float256Complex(0.5, 0.0)), new Float256Complex(0.0, Float256.Acos(0.5)));
            Close("acos(2 + 0i)", Float256Complex.Acos(new Float256Complex(2.0, 0.0)), new Float256Complex(0.0, -ln2PlusSqrt3));

            // ---- Identities on random arguments
            var rng = new Random(2024);
            var ok = new Dictionary<string, double>();

            void Track(string name, Float256Complex actual, Float256Complex expected)
            {
                var d = Dist(actual, expected);
                ok[name] = ok.TryGetValue(name, out var w) ? Math.Max(w, d) : d;
            }

            for (var k = 0; k < 40; k++)
            {
                var z = new Float256Complex(rng.NextDouble() * 4.0 - 2.0, rng.NextDouble() * 4.0 - 2.0);

                Track("sqrt(z)^2 == z", Float256Complex.Square(Float256Complex.Sqrt(z)), z);
                Track("exp(log z) == z", Float256Complex.Exp(Float256Complex.Log(z)), z);
                Track("sin(asin z) == z", Float256Complex.Sin(Float256Complex.Asin(z)), z);
                Track("cos(acos z) == z", Float256Complex.Cos(Float256Complex.Acos(z)), z);
                Track("tan(atan z) == z", Float256Complex.Tan(Float256Complex.Atan(z)), z);
                Track("sinh(asinh z) == z", Float256Complex.Sinh(Float256Complex.Asinh(z)), z);
                Track("cosh(acosh z) == z", Float256Complex.Cosh(Float256Complex.Acosh(z)), z);
                Track("tanh(atanh z) == z", Float256Complex.Tanh(Float256Complex.Atanh(z)), z);
                Track("pow(z, 0.5) == sqrt z", Float256Complex.Pow(z, 0.5), Float256Complex.Sqrt(z));
                Track("pow(z, 3) == z z z", Float256Complex.Pow(z, 3), z * z * z);

                var (s, c) = Float256Complex.SinCos(z);
                Track("sin^2 + cos^2 == 1", s * s + c * c, Float256Complex.One);

                var zz = new Float128Complex(z.Re.ToDouble(), z.Im.ToDouble());
                Track("Float128Complex exp(log z) == z", Float128Complex.Exp(Float128Complex.Log(zz)), zz);
            }

            foreach (var (name, worst) in ok)
            {
                var tol = name.StartsWith("Float128", StringComparison.Ordinal) ? Tol128 : 1e-58;
                Check(name, worst <= tol, $"worst rel dist {worst:E3}");
            }

            // ---- Parsing and formatting
            Check("Parse (1.5, -2)", Float256Complex.Parse("(1.5, -2)") == new Float256Complex(1.5, -2.0));
            Check("Parse 1.5-2i", Float256Complex.Parse("1.5-2i") == new Float256Complex(1.5, -2.0));
            Check("Parse -3e-5i", Float256Complex.Parse("-3e-5i") == new Float256Complex(0.0, -Float256.Parse("3e-5")));
            Check("Parse i / -i", Float256Complex.Parse("i") == Float256Complex.I && Float256Complex.Parse("-i") == -Float256Complex.I);
            Check("Parse <1; 2>", Float128Complex.Parse("<1; 2>") == new Float128Complex(1.0, 2.0));
            Check("ToString", new Float256Complex(1.5, -2.0).ToString() == "(1.5, -2)");
            Check("Round trip", Float256Complex.Parse(Float256Complex.Exp(Float256Complex.I).ToString("R", inv)) == Float256Complex.Exp(Float256Complex.I) ||
                                Dist(Float256Complex.Parse(Float256Complex.Exp(Float256Complex.I).ToString("R", inv)), Float256Complex.Exp(Float256Complex.I)) < 1e-63);

            // ---- Accumulation and accuracy tools
            var dot = Float256Complex.Dot(
                new[] { new Complex(1e20, 0.0), new Complex(1.0, 1.0), new Complex(-1e20, 0.0) },
                new[] { Complex.One, Complex.One, Complex.One }
            );
            Check("Dot with cancellation", dot == new Float256Complex(1.0, 1.0));

            var w0 = new Complex(0.5, 0.7);
            Check("NormwiseUlpError(Complex.Exp)", ComplexAccuracy.NormwiseUlpError(Complex.Exp(w0), Float256Complex.Exp(w0)) < 8.0);
            Check("ComponentwiseUlpError of next double", Math.Abs(ComplexAccuracy.ComponentwiseUlpError(new Complex(Math.BitIncrement(1.5), 2.0), new Float256Complex(1.5, 2.0)) - 1.0) < 1e-12);
            Check("IsCorrectlyRounded", ComplexAccuracy.IsCorrectlyRounded((Complex)Float256Complex.Exp(w0), Float256Complex.Exp(w0)));

            log?.Invoke($"{total - failures}/{total} complex checks passed.");
            return failures == 0;
        }
    }
}
