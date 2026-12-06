using System.Globalization;
using System.Numerics;

namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256
{
    /// <summary>
    /// Self-checks for <see cref="Float128"/> and <see cref="Float256"/> against independently
    /// known high-precision values (computed with 400+ digit decimal arithmetic) and identities.
    /// Call <see cref="Run"/> once after building (e.g. from a unit test) to validate the
    /// library on the target platform / JIT.
    /// </summary>
    public static class MultiDoubleSelfTest
    {
        private const string PiDigits =
            "3.14159265358979323846264338327950288419716939937510582097494459230781640628620899862803482534211706798";

        private const string Sin1E22 = "-0.8522008497671888017727058937530293682617621504100436562565093260259";
        private const string Cos1E22 = "0.52321478539513894549759447338470949214091997243938795352721139210429";
        private const string Sin1E300 = "-0.8178819121159085970458852827554262120114283038903840464637395861016";

        private const string Expm1Of1EMinus30 =
            "1.00000000000000000000000000000050000000000000000000000000000016666666666666666666666666667E-30";

        private const string Log1pOf1EMinus30 =
            "9.99999999999999999999999999999500000000000000000000000000000333333333333333333333333333333E-31";

        private const string SinhOf1EMinus20 =
            "1.00000000000000000000000000000000000000001666666666666666666666666666666666666666675000000E-20";

        private const double Tol256 = 1e-61;
        private const double Tol128 = 1e-30;

        private static double RelDiff(Float256 a, Float256 b)
        {
            if (b.IsZero())
                return Math.Abs((double)a);

            return Math.Abs((double)((a - b) / b));
        }

        /// <summary>
        /// Runs all checks; returns true when every check passes. Failures (and optionally
        /// every result) are reported through <paramref name="log"/>.
        /// </summary>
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

            void Close256(string name, Float256 actual, Float256 expected, double tol = Tol256)
            {
                var d = RelDiff(actual, expected);
                Check(name, d <= tol, $"rel diff {d:E3}");
            }

            void Close128(string name, Float128 actual, Float128 expected, double tol = Tol128)
            {
                var d = RelDiff(actual, expected);
                Check(name, d <= tol, $"rel diff {d:E3}");
            }

            var inv = CultureInfo.InvariantCulture;

            // ---- Parsing and constants
            Close256("Parse(pi) == Pi (Float256)", Float256.Parse(PiDigits), Float256.Pi);
            Close128("Parse(pi) == Pi (Float128)", Float128.Parse(PiDigits), Float128.Pi);
            Check("Parse(0.1) exact digits", Float256.Parse("0.1").ToString("G60", inv) == "0.1");
            Check("Parse invalid fails", !Float256.TryParse("1.2.3", out _));
            Close256("Parse exponent", Float256.Parse("-2.5e-3"), Float256.Divide(-25.0, 10000.0));
            Check("Parse NaN / Infinity", Float256.Parse("NaN").IsNaN() && Float256.Parse("-Infinity").IsNegativeInfinity());
            Check("Parse overflow", Float128.Parse("1e400").IsPositiveInfinity());

            // ---- Formatting
            Check("ToString F10", Float256.Pi.ToString("F10", inv) == "3.1415926536");
            Check("ToString E5", Float256.Pi.ToString("E5", inv) == "3.14159E+000");
            Check("ToString G one", Float128.One.ToString() == "1");
            Check("ToString G 1e100", Float256.Parse("1e100").ToString("G20", inv) == "1E+100");
            Check("ToExactString 0.1", new Float128(0.1).ToExactString() == "0.1000000000000000055511151231257827021181583404541015625");

            var rng = new Random(12345);
            var roundTripOk = true;
            for (var i = 0; i < 200; i++)
            {
                var x = Float256.ScaleB(Float256.Random(rng) - 0.5, rng.Next(-300, 300));
                var y = Float256.Parse(x.ToString("R", inv));
                if (RelDiff(y, x) > 1e-63) roundTripOk = false;
            }
            Check("Format/Parse round trip (R)", roundTripOk);

            // ---- Basic arithmetic
            Close256("1/3*3 == 1", Float256.One / 3.0 * 3.0, Float256.One);
            Close128("1/3*3 == 1 (Float128)", Float128.One / 3.0 * 3.0, Float128.One);
            Close256("(1/7)/(1/7) == 1", (Float256.One / 7.0) / (Float256.One / 7) , Float256.One);
            Check("Cancellation exact", (Float256.Pi + 1e-50) - Float256.Pi == (Float256)1e-50 || RelDiff((Float256.Pi + 1e-50) - Float256.Pi, 1e-50) < 1e-12);
            Check("1/0 == +Inf", (Float256.One / 0.0).IsPositiveInfinity() && (Float128.One / 0.0).IsPositiveInfinity());
            Check("0/0 is NaN", (Float256.Zero / Float256.Zero).IsNaN());
            Check("Inf - Inf is NaN", (Float256.PositiveInfinity - Float256.PositiveInfinity).IsNaN());
            Check("Inf * 2 == Inf", (Float256.PositiveInfinity * 2.0).IsPositiveInfinity() && (Float128.PositiveInfinity * 2.0).IsPositiveInfinity());
            Check("x / Inf == 0", (Float256.One / Float256.PositiveInfinity).IsZero());
            Check("NaN != NaN", Float256.NaN != Float256.NaN && !(Float128.NaN == Float128.NaN));
            Check("7.5 % 2 == 1.5", (Float256)7.5 % 2.0 == 1.5 && (Float128)(-7.5) % 2.0 == -1.5);

            // ---- Rounding
            Check("Round half even", Float256.Round(2.5) == 2.0 && Float256.Round(3.5) == 4.0 && Float256.Round(-2.5) == -2.0);
            Check("Round away from zero", Float128.Round(2.5, MidpointRounding.AwayFromZero) == 3.0);
            Check("Floor / Ceiling", Float256.Floor(-1.5) == -2.0 && Float256.Ceiling(-1.5) == -1.0 && Float128.Floor(new Float128(5.0, -1e-20)) == 4.0);

            // ---- Correct rounding to double
            var halfUlpOfOne = Math.ScaleB(1.0, -53);
            Check("(double) exact tie -> even", (double)new Float256(1.0, halfUlpOfOne) == 1.0);
            Check("(double) tie broken by tail", (double)new Float256(1.0, halfUlpOfOne, 1e-40) == Math.BitIncrement(1.0));
            Check("(double) tie broken by negative tail", (double)new Float256(1.0, halfUlpOfOne, -1e-40) == 1.0);

            // ---- Integer and decimal conversions
            Check("long round trip", (long)(Float128)long.MaxValue == long.MaxValue && (long)(Float256)long.MinValue == long.MinValue);
            Check("ulong round trip", (ulong)(Float128)ulong.MaxValue == ulong.MaxValue && (ulong)(Float256)(ulong.MaxValue - 1) == ulong.MaxValue - 1);
            Check("long saturation", (long)Float128.Parse("1e30") == long.MaxValue && (int)Float256.NaN == 0);
            Check("decimal round trip", (decimal)(Float128)0.1m == 0.1m && (decimal)(Float256)decimal.MaxValue == decimal.MaxValue);
            Check("BigInteger round trip", (BigInteger)(Float256)BigInteger.Pow(3, 120) == BigInteger.Pow(3, 120));

            // ---- Roots and powers
            Close256("Sqrt(2)", Float256.Sqrt(2.0), Float256.Sqrt2);
            Close128("Sqrt(2) (Float128)", Float128.Sqrt(2.0), Float128.Sqrt2);
            Close256("Sqrt(1e290)^2", Float256.Sqr(Float256.Sqrt(1e290)), 1e290);
            Close256("Cbrt(-27) == -3", Float256.Cbrt(-27.0), -3.0);
            Close256("Pow(2, 0.5) == Sqrt2", Float256.Pow(2.0, 0.5), Float256.Sqrt2);
            Close256("Pow(3, 40) exact", Float256.Pow(3.0, 40), (Float256)BigInteger.Pow(3, 40));
            Close256("NthRoot(Pow(1.1, 7), 7)", Float256.NthRoot(Float256.Pow(Float256.Parse("1.1"), 7), 7), Float256.Parse("1.1"));
            Check("Pow(-8, 1/3) is NaN", Float256.Pow(-8.0, Float256.One / 3.0).IsNaN());

            // ---- Exponentials and logarithms
            Close256("Exp(1) == E", Float256.Exp(1.0), Float256.E);
            Close128("Exp(1) == E (Float128)", Float128.Exp(1.0), Float128.E);
            Close256("Log(2) == Ln2", Float256.Log(2.0), Float256.Ln2);
            Close256("Log(10) == Ln10", Float256.Log(10.0), Float256.Ln10);
            Close128("Log(10) == Ln10 (Float128)", Float128.Log(10.0), Float128.Ln10);
            Check("Log2(1024) == 10", Float256.Log2(1024.0) == 10.0);
            Close256("Exp(Log(1e300))", Float256.Exp(Float256.Log(1e300)), 1e300, 1e-58);
            Close256("Exp(Log(1e-250))", Float256.Exp(Float256.Log(1e-250)), 1e-250, 1e-58);
            Close256("Exp(-500)*Exp(500)", Float256.Exp(-500.0) * Float256.Exp(500.0), Float256.One, 1e-60);
            Close256("Expm1(1e-30)", Float256.Expm1(Float256.Parse("1e-30")), Float256.Parse(Expm1Of1EMinus30));
            Close256("Log1p(1e-30)", Float256.Log1p(Float256.Parse("1e-30")), Float256.Parse(Log1pOf1EMinus30));
            Close128("Expm1(1e-30) (Float128)", Float128.Expm1(Float128.Parse("1e-30")), Float128.Parse(Expm1Of1EMinus30));
            Close256("Exp2(-0.5) == 1/Sqrt2", Float256.Exp2(-0.5), Float256.One / Float256.Sqrt2);
            Close256("Exp10(3) == 1000", Float256.Exp10(3.0), 1000.0);
            Check("Exp(+Inf), Log(0)", Float256.Exp(double.PositiveInfinity).IsPositiveInfinity() && Float256.Log(0.0).IsNegativeInfinity());
            Check("Sqrt(-1) is NaN", Float256.Sqrt(-1.0).IsNaN());

            // ---- Trigonometric functions
            Close256("4 Atan(1) == Pi", Float256.Atan(1.0) * 4.0, Float256.Pi);
            Close256("6 Asin(0.5) == Pi", Float256.Asin(0.5) * 6.0, Float256.Pi);
            Close128("6 Asin(0.5) == Pi (Float128)", Float128.Asin(0.5) * 6.0, Float128.Pi);
            Close256("Sin(Pi/6) == 0.5", Float256.Sin(Float256.Pi / 6.0), 0.5);
            Close256("Sin(1e22)", Float256.Sin(1e22), Float256.Parse(Sin1E22));
            Close256("Cos(1e22)", Float256.Cos(1e22), Float256.Parse(Cos1E22));
            Close256("Sin(1e300)", Float256.Sin(1e300), Float256.Parse(Sin1E300));
            Close128("Sin(1e22) (Float128)", Float128.Sin(1e22), Float128.Parse(Sin1E22));
            Close256("Tan(Pi/4) == 1", Float256.Tan(Float256.PiOver4), 1.0, 1e-60);
            Check("Atan2(0, -1) == Pi", Float256.Atan2(0.0, -1.0) == Float256.Pi);
            Close256("Asin(Sin(0.4))", Float256.Asin(Float256.Sin(0.4)), 0.4);
            Close256("Acos(Cos(2.5))", Float256.Acos(Float256.Cos(2.5)), 2.5);
            Close256("Atan2(-3, -4)", Float256.Atan2(-3.0, -4.0), Float256.Atan(0.75) - Float256.Pi);

            var pythagorasOk = true;
            foreach (var v in new[] { 0.1, 1.0, 3.0, 100.0, 12345.678, 1e10, 1e22, 1e100, -7.5 })
            {
                var (s, c) = Float256.SinCos(v);
                if (RelDiff(Float256.Sqr(s) + Float256.Sqr(c), Float256.One) > 1e-60) pythagorasOk = false;
            }
            Check("sin^2 + cos^2 == 1", pythagorasOk);

            // ---- Hyperbolic functions
            Close256("Sinh(1e-20)", Float256.Sinh(Float256.Parse("1e-20")), Float256.Parse(SinhOf1EMinus20));
            Close256("Asinh(Sinh(0.7))", Float256.Asinh(Float256.Sinh(0.7)), 0.7);
            Close256("Acosh(Cosh(2))", Float256.Acosh(Float256.Cosh(2.0)), 2.0);
            Close256("Atanh(Tanh(0.3))", Float256.Atanh(Float256.Tanh(0.3)), 0.3);
            Close128("Atanh(Tanh(0.3)) (Float128)", Float128.Atanh(Float128.Tanh(0.3)), 0.3);

            // ---- Accuracy tools
            Check("UlpError(Math.Exp(1))", FloatAccuracy.UlpError(Math.Exp(1.0), Float256.Exp(1.0)) <= 1.0);
            Check("IsCorrectlyRounded(Math.Sqrt(2))", FloatAccuracy.IsCorrectlyRounded(Math.Sqrt(2.0), Float256.Sqrt(2.0)));
            Check("UlpError of next double ~ 1", Math.Abs(FloatAccuracy.UlpError(Math.BitIncrement(1.5), 1.5) - 1.0) < 1e-12);
            Check("UlpError below a power of two", Math.Abs(FloatAccuracy.UlpError(1.0, new Float256(1.0, -Math.ScaleB(1.0, -54))) - 0.5) < 1e-12);

            var dot = Float256.Dot(new[] { 1e20, 1.0, -1e20 }, new[] { 1.0, 1.0, 1.0 });
            Check("Dot with cancellation", dot == 1.0);

            log?.Invoke($"{total - failures}/{total} checks passed.");
            return failures == 0;
        }
    }
}
