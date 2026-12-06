using System.Runtime.CompilerServices;
// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256
{
    /// <summary>
    /// Constants and elementary functions for <see cref="Float128"/>.
    /// </summary>
    /// <remarks>
    /// Unless stated otherwise every function returns a result with a relative error of a few
    /// units of 2^-106 over its whole domain, including tiny and huge arguments (argument
    /// reductions for exp/log/trig use extra-precision constants, and trigonometric reduction of
    /// huge arguments is exact). The only intrinsic limitations are subnormal results (which lose
    /// low order bits) and functions with large condition numbers such as Pow(x, y) with huge
    /// |y log x|, where the input precision itself bounds the attainable accuracy.
    /// </remarks>
    public readonly partial struct Float128
    {
        #region Constants

        internal static readonly Float128 PiValue = new(3.141592653589793, 1.2246467991473532e-16);
        internal static readonly Float128 TwoPiValue = new(6.283185307179586, 2.4492935982947064e-16);
        internal static readonly Float128 PiOver2Value = new(1.5707963267948966, 6.123233995736766e-17);
        internal static readonly Float128 PiOver4Value = new(0.7853981633974483, 3.061616997868383e-17);
        internal static readonly Float128 ThreePiOver4Value = new(2.356194490192345, 9.184850993605148e-17);
        internal static readonly Float128 EValue = new(2.718281828459045, 1.4456468917292502e-16);
        internal static readonly Float128 Ln2Value = new(0.6931471805599453, 2.3190468138462996e-17);
        internal static readonly Float128 Ln10Value = new(2.302585092994046, -2.1707562233822494e-16);
        internal static readonly Float128 Log2EValue = new(1.4426950408889634, 2.0355273740931033e-17);
        internal static readonly Float128 Log10EValue = new(0.4342944819032518, 1.098319650216765e-17);
        internal static readonly Float128 Sqrt2Value = new(1.4142135623730951, -9.667293313452913e-17);

        /// <summary>ln(2) split into non-overlapping doubles (Cody-Waite reduction for exp).</summary>
        private static readonly double[] Ln2Parts =
        {
            0.6931471805599453, 2.3190468138462996e-17, 5.707708438416212e-34, -3.5824322106018114e-50
        };

        /// <summary>Pi/2 split into non-overlapping doubles (reduction of moderate trig arguments).</summary>
        private static readonly double[] PiOver2Parts =
        {
            1.5707963267948966, 6.123233995736766e-17, -1.4973849048591698e-33, 5.562271104316826e-50,
            2.836115989820158e-66
        };

        /// <summary>1/n! for n = 0 .. 39.</summary>
        private static readonly Float128[] InverseFactorials =
        {
            new(1.0, 0.0),
            new(1.0, 0.0),
            new(0.5, 0.0),
            new(0.16666666666666666, 9.25185853854297e-18),
            new(0.041666666666666664, 2.3129646346357427e-18),
            new(0.008333333333333333, 1.1564823173178714e-19),
            new(0.001388888888888889, -5.300543954373577e-20),
            new(0.0001984126984126984, 1.7209558293420705e-22),
            new(2.48015873015873e-05, 2.1511947866775882e-23),
            new(2.7557319223985893e-06, -1.858393274046472e-22),
            new(2.755731922398589e-07, 2.3767714622250297e-23),
            new(2.505210838544172e-08, -1.448814070935912e-24),
            new(2.08767569878681e-09, -1.20734505911326e-25),
            new(1.6059043836821613e-10, 1.2585294588752098e-26),
            new(1.1470745597729725e-11, 2.0655512752830745e-28),
            new(7.647163731819816e-13, 7.03872877733453e-30),
            new(4.779477332387385e-14, 4.399205485834081e-31),
            new(2.8114572543455206e-15, 1.6508842730861433e-31),
            new(1.5619206968586225e-16, 1.1910679660273754e-32),
            new(8.22063524662433e-18, 2.2141894119604265e-34),
            new(4.110317623312165e-19, 1.4412973378659527e-36),
            new(1.9572941063391263e-20, -1.3643503830087908e-36),
            new(8.896791392450574e-22, -7.911402614872376e-38),
            new(3.868170170630684e-23, -8.843177655482344e-40),
            new(1.6117375710961184e-24, -3.6846573564509766e-41),
            new(6.446950284384474e-26, -1.9330404233703465e-42),
            new(2.4795962632247976e-27, -1.2953730964765229e-43),
            new(9.183689863795546e-29, 1.4303150396787322e-45),
            new(3.279889237069838e-30, 1.5117542744029879e-46),
            new(1.1309962886447716e-31, 1.0498015412959506e-47),
            new(3.7699876288159054e-33, 2.5870347832750324e-49),
            new(1.216125041553518e-34, 5.586290567888806e-51),
            new(3.8003907548547434e-36, 1.7457158024652518e-52),
            new(1.151633562077195e-37, -6.09957445788454e-54),
            new(3.387157535521162e-39, 5.09056148151085e-56),
            new(9.67759295863189e-41, 3.202295548645562e-57),
            new(2.6882202662866363e-42, 5.355061165943334e-59),
            new(7.265460179153071e-44, -4.364097149354446e-61),
            new(1.911963205040282e-45, -2.7860822176883126e-62),
            new(4.902469756513544e-47, -1.213019100517928e-63),
        };

        /// <summary>1/(2j+1) for j = 0 .. 39.</summary>
        private static readonly Float128[] InverseOdd = CreateInverseOdd(40);

        /// <summary>Truncation tolerance for the Taylor series (2^-108).</summary>
        private const double TaylorTolerance = 3.0814879110195774e-33;

        private const double TrigReductionThreshold = 1125899906842624.0; // 2^50
        private const double TwoPowMinus52 = 2.220446049250313e-16;
        private const double ExpHalvingThreshold = 0.000244140625; // 2^-12
        private const int ExpHalvings = 8;
        private const double ExpHalvingScale = 0.00390625; // 2^-8
        private const int AtanNewtonSteps = 2;
        private const double TanhSaturation = 40.0;
        private const double HyperbolicLogThreshold = 1.152921504606847e+18; // 2^60

        private static Float128[] CreateInverseOdd(int count)
        {
            var table = new Float128[count];
            for (var j = 0; j < count; j++)
                table[j] = new Float128(1.0) / (2.0 * j + 1.0);

            return table;
        }

        public static Float128 Pi => PiValue;
        public static Float128 Tau => TwoPiValue;
        public static Float128 TwoPi => TwoPiValue;
        public static Float128 PiOver2 => PiOver2Value;
        public static Float128 PiOver4 => PiOver4Value;
        public static Float128 ThreePiOver4 => ThreePiOver4Value;
        public static Float128 E => EValue;
        public static Float128 Ln2 => Ln2Value;
        public static Float128 Ln10 => Ln10Value;
        public static Float128 Log2E => Log2EValue;
        public static Float128 Log10E => Log10EValue;
        public static Float128 Sqrt2 => Sqrt2Value;

        #endregion

        #region Basic functions

        /// <summary>
        /// Correctly rounded double value (same as the explicit conversion).
        /// </summary>
        public double ToDouble() => (double)this;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 Abs(Float128 x) => double.IsNegative(x.X0) ? -x : x;

        /// <summary>
        /// Sign of x (-1, 0 or 1). Throws ArithmeticException for NaN like Math.Sign.
        /// </summary>
        public int Sign()
        {
            if (double.IsNaN(X0))
                throw new ArithmeticException("Function does not accept floating point Not-a-Number values.");

            return Math.Sign(X0);
        }

        /// <summary>
        /// Sign of x (-1, 0 or 1). Throws ArithmeticException for NaN like Math.Sign.
        /// </summary>
        public static int Sign(Float128 x)
        {
            if (double.IsNaN(x.X0))
                throw new ArithmeticException("Function does not accept floating point Not-a-Number values.");

            return Math.Sign(x.X0);
        }

        public static Float128 CopySign(Float128 value, Float128 sign)
            => double.IsNegative(value.X0) == double.IsNegative(sign.X0) ? value : -value;

        public static Float128 Min(Float128 a, Float128 b)
        {
            if (a.IsNaN() || b.IsNaN()) return NaN;
            return a <= b ? a : b;
        }

        public static Float128 Max(Float128 a, Float128 b)
        {
            if (a.IsNaN() || b.IsNaN()) return NaN;
            return a >= b ? a : b;
        }

        public static Float128 Clamp(Float128 value, Float128 min, Float128 max)
        {
            if (min > max)
                throw new ArgumentException("min must be less than or equal to max.");

            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        /// <summary>
        /// x * x (faster than a general multiplication).
        /// </summary>
        public static Float128 Sqr(Float128 a)
        {
            var (p1, p2) = Float256Utils.Square(a.X0);
            if (!double.IsFinite(p1))
                return new Float128(p1);

            p2 += 2.0 * a.X0 * a.X1;
            p2 += a.X1 * a.X1;
            return FromQuickTwoSum(p1, p2);
        }

        public static Float128 Square(Float128 a) => Sqr(a);

        public static Float128 Reciprocal(Float128 a) => new Float128(1.0) / a;

        /// <summary>
        /// a * b + c evaluated in Float128 precision.
        /// </summary>
        public static Float128 FusedMultiplyAdd(Float128 a, Float128 b, Float128 c) => a * b + c;

        /// <summary>
        /// x * 2^n (exact unless the result overflows or becomes subnormal).
        /// </summary>
        public static Float128 ScaleB(Float128 x, int n)
        {
            if (!double.IsFinite(x.X0) || x.X0 == 0.0 || n == 0)
                return x;

            var hi = Math.ScaleB(x.X0, n);
            if (!double.IsFinite(hi) || hi == 0.0)
                return new Float128(hi);

            return new Float128(hi, Math.ScaleB(x.X1, n));
        }

        /// <summary>
        /// floor(log2(|x|)) of the exact value (int.MinValue for 0, int.MaxValue for NaN / Infinity).
        /// </summary>
        public static int ILogB(Float128 x)
        {
            var e = Math.ILogB(x.X0);
            if (x.X0 == 0.0 || !double.IsFinite(x.X0) || x.X1 == 0.0)
                return e;

            // A power of two with a tail of opposite sign lies just below that power.
            if (Math.ScaleB(Math.Abs(x.X0), -e) == 1.0 && (x.X1 > 0) != (x.X0 > 0))
                e--;

            return e;
        }

        public static Float128 Floor(Float128 x)
        {
            if (!double.IsFinite(x.X0))
                return x;

            var hi = Math.Floor(x.X0);
            if (hi != x.X0)
                return new Float128(hi);

            var lo = Math.Floor(x.X1);
            return FromQuickTwoSum(hi, lo);
        }

        public static Float128 Ceiling(Float128 x)
        {
            if (!double.IsFinite(x.X0))
                return x;

            var hi = Math.Ceiling(x.X0);
            if (hi != x.X0)
                return new Float128(hi);

            var lo = Math.Ceiling(x.X1);
            return FromQuickTwoSum(hi, lo);
        }

        public static Float128 Truncate(Float128 x) => x.X0 >= 0.0 ? Floor(x) : Ceiling(x);

        /// <summary>
        /// Rounds to the nearest integer, ties to even (like Math.Round).
        /// </summary>
        public static Float128 Round(Float128 x) => Round(x, MidpointRounding.ToEven);

        public static Float128 Round(Float128 x, MidpointRounding mode)
        {
            if (!double.IsFinite(x.X0))
                return x;

            switch (mode)
            {
                case MidpointRounding.ToZero:
                    return Truncate(x);

                case MidpointRounding.ToNegativeInfinity:
                    return Floor(x);

                case MidpointRounding.ToPositiveInfinity:
                    return Ceiling(x);
            }

            var f = Floor(x);
            var d = x - f; // in [0, 1), exact

            if (d > 0.5) return f + 1.0;
            if (d < 0.5) return f;

            if (mode == MidpointRounding.AwayFromZero)
                return x.X0 > 0.0 ? f + 1.0 : f;

            return IsEvenIntegerValue(f) ? f : f + 1.0;
        }

        /// <summary>
        /// Fractional part x - Truncate(x).
        /// </summary>
        public static Float128 Frac(Float128 x) => x - Truncate(x);

        private static bool IsEvenIntegerValue(Float128 integer)
        {
            var c = integer.X1 != 0.0 ? integer.X1 : integer.X0;
            return c % 2.0 == 0.0;
        }

        private static bool IsOddInteger(Float128 y) => y.IsInteger() && !IsEvenIntegerValue(y);

        #endregion

        #region Powers and roots

        public static Float128 Sqrt(Float128 a)
        {
            if (a.X0 == 0.0)
                return a; // keeps the sign of zero

            if (a.X0 < 0.0 || double.IsNaN(a.X0))
                return NaN;

            if (double.IsPositiveInfinity(a.X0))
                return a;

            var scale = 0;
            var e = Math.ILogB(a.X0);
            if (e > 900 || e < -900)
            {
                scale = e / 2;
                a = ScaleB(a, -2 * scale);
            }

            // Karp's trick followed by one Newton correction in double-double.
            var x = 1.0 / Math.Sqrt(a.X0);
            var ax = a.X0 * x;
            var r = Float256Utils.TwoSumD(ax, (a - Multiply(ax, ax)).X0 * (x * 0.5));
            r += (a - Sqr(r)) * (0.5 / r.X0);

            return scale == 0 ? r : ScaleB(r, scale);
        }

        /// <summary>
        /// Real cube root (defined for negative arguments).
        /// </summary>
        public static Float128 Cbrt(Float128 a) => NthRoot(a, 3);

        /// <summary>
        /// Real n-th root (n >= 1). Negative arguments are allowed for odd n.
        /// </summary>
        public static Float128 NthRoot(Float128 a, int n)
        {
            if (n <= 0 || a.IsNaN())
                return NaN;

            if (n == 1)
                return a;

            if (n == 2)
                return Sqrt(a);

            if ((n & 1) == 0 && a.X0 < 0.0)
                return NaN;

            if (a.X0 == 0.0 || double.IsInfinity(a.X0))
                return a;

            var r = Abs(a);

            // r = m * 2^(k n) keeps every intermediate power within range
            var k = Math.ILogB(r.X0) / n;
            if (k != 0)
                r = ScaleB(r, -k * n);

            // Newton iteration on f(x) = x^-n - r, converging to r^(-1/n)
            Float128 x = Math.Exp(-Math.Log(r.X0) / n);
            x += x * (1.0 - r * Pow(x, n)) / n;
            x += x * (1.0 - r * Pow(x, n)) / n;

            var result = new Float128(1.0) / x;
            if (k != 0)
                result = ScaleB(result, k);

            return a.X0 < 0.0 ? -result : result;
        }

        /// <summary>
        /// a^n by binary powering (pow(x, 0) == 1 for every x, as in IEEE pow).
        /// </summary>
        public static Float128 Pow(Float128 a, int n)
        {
            if (n == 0)
                return One;

            var count = Math.Abs((long)n);
            var r = a;
            var s = One;

            if (count > 1)
            {
                while (count > 0)
                {
                    if ((count & 1) == 1)
                        s *= r;

                    count >>= 1;
                    if (count > 0)
                        r = Sqr(r);
                }
            }
            else
            {
                s = r;
            }

            return n < 0 ? new Float128(1.0) / s : s;
        }

        /// <summary>
        /// x^y following IEEE pow special cases. Integer exponents use exact binary powering.
        /// The result accuracy is limited by the condition number |y log x|.
        /// </summary>
        public static Float128 Pow(Float128 x, Float128 y)
        {
            if (y.X0 == 0.0 || x.IsOne())
                return One;

            if (x.IsNaN() || y.IsNaN())
                return NaN;

            if (double.IsInfinity(y.X0))
            {
                var ax = Abs(x);
                if (ax.IsOne()) return One;
                return (ax > 1.0) == (y.X0 > 0.0) ? PositiveInfinity : Zero;
            }

            var yIsInteger = y.IsInteger();
            if (yIsInteger && Math.Abs(y.X0) <= int.MaxValue)
                return Pow(x, (int)y.X0);

            if (x.X0 == 0.0)
            {
                if (y.X0 > 0.0)
                    return IsOddInteger(y) ? x : Zero;

                return IsOddInteger(y) && double.IsNegative(x.X0) ? NegativeInfinity : PositiveInfinity;
            }

            if (double.IsInfinity(x.X0))
            {
                if (x.X0 > 0.0)
                    return y.X0 > 0.0 ? x : Zero;

                if (y.X0 > 0.0)
                    return IsOddInteger(y) ? NegativeInfinity : PositiveInfinity;

                return IsOddInteger(y) ? new Float128(-0.0) : Zero;
            }

            if (x.X0 < 0.0)
            {
                if (!yIsInteger)
                    return NaN;

                var r = Exp(y * Log(-x));
                return IsOddInteger(y) ? -r : r;
            }

            return Exp(y * Log(x));
        }

        /// <summary>
        /// sqrt(x^2 + y^2) without intermediate overflow or underflow.
        /// </summary>
        public static Float128 Hypot(Float128 x, Float128 y)
        {
            if (double.IsInfinity(x.X0) || double.IsInfinity(y.X0))
                return PositiveInfinity;

            if (x.IsNaN() || y.IsNaN())
                return NaN;

            var ax = Abs(x);
            var ay = Abs(y);

            if (ax.X0 == 0.0) return ay;
            if (ay.X0 == 0.0) return ax;

            var e = Math.Max(Math.ILogB(ax.X0), Math.ILogB(ay.X0));
            ax = ScaleB(ax, -e);
            ay = ScaleB(ay, -e);

            return ScaleB(Sqrt(Sqr(ax) + Sqr(ay)), e);
        }

        #endregion

        #region Exponentials and logarithms

        /// <summary>
        /// expm1(r) = r (1 + r/2! + r^2/3! + ...) by Horner's scheme; the number of terms
        /// adapts to |r|.
        /// </summary>
        private static Float128 Expm1Taylor(Float128 r)
        {
            var a = Math.Abs(r.X0);
            var n = 0;
            var t = 1.0;

            while (true)
            {
                t *= a / (n + 2);
                if (t < TaylorTolerance || n + 2 >= InverseFactorials.Length)
                    break;

                n++;
            }

            var p = InverseFactorials[n + 1];
            for (var k = n - 1; k >= 0; k--)
                p = p * r + InverseFactorials[k + 1];

            return p * r;
        }

        /// <summary>
        /// Returns s and m with exp(x) = (1 + s) * 2^m, for finite |x| &lt; 1100. When m == 0,
        /// s equals expm1(x) to full relative precision.
        /// </summary>
        private static Float128 ExpCore(Float128 x, out int m)
        {
            var md = Math.Round(x.X0 / Ln2Parts[0]);
            m = (int)md;

            var r = x;
            if (md != 0.0)
            {
                // Cody-Waite reduction with exact products: r = x - m ln2
                r -= Multiply(md, Ln2Parts[0]);
                r -= Multiply(md, Ln2Parts[1]);
                r -= md * Ln2Parts[2];
            }

            var halvings = Math.Abs(r.X0) > ExpHalvingThreshold ? ExpHalvings : 0;
            if (halvings != 0)
                r = r.MulPwr2(ExpHalvingScale);

            var s = Expm1Taylor(r);

            // (1 + s)^2 - 1 = 2s + s^2 undoes the halving without cancellation
            for (var i = 0; i < halvings; i++)
                s = s.MulPwr2(2.0) + Sqr(s);

            return s;
        }

        public static Float128 Exp(Float128 x)
        {
            if (double.IsNaN(x.X0)) return NaN;
            if (x.X0 > 709.79) return PositiveInfinity;
            if (x.X0 < -745.2) return Zero;
            if (x.X0 == 0.0) return One;

            var s = ExpCore(x, out var m);
            return ScaleB(s + 1.0, m);
        }

        /// <summary>
        /// exp(x) - 1, accurate for tiny |x|.
        /// </summary>
        public static Float128 Expm1(Float128 x)
        {
            if (double.IsNaN(x.X0)) return NaN;
            if (x.X0 > 709.79) return PositiveInfinity;
            if (x.X0 < -800.0) return NegativeOne;
            if (x.X0 == 0.0) return x;

            var s = ExpCore(x, out var m);
            if (m == 0)
                return s;

            return ScaleB(s + 1.0, m) - 1.0;
        }

        /// <summary>
        /// 2^x (exact for integer x).
        /// </summary>
        public static Float128 Exp2(Float128 x)
        {
            if (double.IsNaN(x.X0)) return NaN;
            if (x.X0 > 1024.5) return PositiveInfinity;
            if (x.X0 < -1100.0) return Zero;

            var n = Round(x);
            var f = x - n;
            var r = f.X0 == 0.0 ? One : Exp(f * Ln2Value);

            return ScaleB(r, (int)n.X0);
        }

        /// <summary>
        /// 10^x (exact for small integer x).
        /// </summary>
        public static Float128 Exp10(Float128 x)
        {
            if (double.IsNaN(x.X0)) return NaN;
            if (x.X0 > 309.0) return PositiveInfinity;
            if (x.X0 < -345.0) return Zero;

            var n = Round(x);
            var f = x - n;
            var ni = (int)n.X0;
            var ten = new Float128(10.0);

            var p = ni >= -300 ? Pow(ten, ni) : Pow(ten, ni + 30) * Pow(ten, -30);
            return f.X0 == 0.0 ? p : Exp(f * Ln10Value) * p;
        }

        /// <summary>
        /// 2 atanh(s) = 2 (s + s^3/3 + s^5/5 + ...) = log((1 + s) / (1 - s)), for small |s|.
        /// </summary>
        private static Float128 LogSeries(Float128 s)
        {
            var a2 = s.X0 * s.X0;
            var n = 0;
            var t = 1.0;

            while (true)
            {
                t *= a2;
                if (t / (2 * n + 3) < TaylorTolerance || n + 2 >= InverseOdd.Length)
                    break;

                n++;
            }

            var s2 = Sqr(s);
            var p = InverseOdd[n];
            for (var j = n - 1; j >= 0; j--)
                p = p * s2 + InverseOdd[j];

            return (p * s).MulPwr2(2.0);
        }

        /// <summary>
        /// Splits positive finite a into m * 2^k with m in [sqrt(2)/2, sqrt(2)].
        /// </summary>
        private static Float128 SplitForLog(Float128 a, out int k)
        {
            k = Math.ILogB(a.X0);
            var m = ScaleB(a, -k);

            if (m.X0 > Sqrt2Value.X0)
            {
                m = m.MulPwr2(0.5);
                k++;
            }

            return m;
        }

        /// <summary>
        /// Natural logarithm.
        /// </summary>
        public static Float128 Log(Float128 a)
        {
            if (double.IsNaN(a.X0) || a.X0 < 0.0) return NaN;
            if (a.X0 == 0.0) return NegativeInfinity;
            if (double.IsPositiveInfinity(a.X0)) return PositiveInfinity;
            if (a.IsOne()) return Zero;

            var m = SplitForLog(a, out var k);
            var result = LogSeries((m - 1.0) / (m + 1.0));

            return k == 0 ? result : result + Ln2Value * k;
        }

        /// <summary>
        /// log(1 + x), accurate for tiny |x|.
        /// </summary>
        public static Float128 Log1P(Float128 x)
        {
            if (double.IsNaN(x.X0) || x < -1.0) return NaN;
            if (x == -1.0) return NegativeInfinity;
            if (double.IsPositiveInfinity(x.X0) || x.X0 == 0.0) return x;

            if (Math.Abs(x.X0) < 0.25)
                return LogSeries(x / (x + 2.0));

            return Log(x + 1.0);
        }

        /// <summary>
        /// Base 2 logarithm (exact for powers of two).
        /// </summary>
        public static Float128 Log2(Float128 a)
        {
            if (double.IsNaN(a.X0) || a.X0 < 0.0) return NaN;
            if (a.X0 == 0.0) return NegativeInfinity;
            if (double.IsPositiveInfinity(a.X0)) return PositiveInfinity;

            var m = SplitForLog(a, out var k);
            if (m.IsOne())
                return new Float128(k);

            return LogSeries((m - 1.0) / (m + 1.0)) * Log2EValue + k;
        }

        /// <summary>
        /// Base 10 logarithm.
        /// </summary>
        public static Float128 Log10(Float128 a) => Log(a) * Log10EValue;

        /// <summary>
        /// Logarithm of a in the given base.
        /// </summary>
        public static Float128 Log(Float128 a, Float128 newBase) => Log(a) / Log(newBase);

        #endregion

        #region Trigonometric functions

        /// <summary>
        /// Returns r with |r| about &lt;= Pi/4 and the quadrant q such that x = r + (q + 4k) Pi/2.
        /// Moderate arguments use a Cody-Waite reduction with a 5-term Pi/2; huge arguments (or
        /// arguments extremely close to a multiple of Pi/2) use an exact BigInteger reduction.
        /// </summary>
        private static Float128 ReducePiOver2(Float128 x, out int quadrant)
        {
            var ax = Math.Abs(x.X0);
            if (ax <= PiOver4Value.X0)
            {
                quadrant = 0;
                return x;
            }

            if (ax < TrigReductionThreshold)
            {
                var n = Math.Round(x.X0 / PiOver2Parts[0]);
                var r = x;

                for (var i = 0; i < PiOver2Parts.Length - 1; i++)
                    r -= Multiply(n, PiOver2Parts[i]);

                r -= n * PiOver2Parts[^1];

                if (Math.Abs(r.X0) >= ax * TwoPowMinus52)
                {
                    quadrant = (int)((long)n & 3);
                    return r;
                }
            }

            Span<double> xs = stackalloc double[] { x.X0, x.X1 };
            Span<double> c = stackalloc double[3];
            quadrant = MultiDoubleExact.ReducePiOver2(xs, c);

            return FromThree(c[0], c[1], c[2]);
        }

        /// <summary>
        /// sin(r) by its Taylor series (|r| about &lt;= Pi/4).
        /// </summary>
        private static Float128 SinTaylor(Float128 r)
        {
            if (r.X0 == 0.0)
                return r;

            var a2 = r.X0 * r.X0;
            var n = 0;
            var t = 1.0;

            while (true)
            {
                t *= a2 / ((2.0 * n + 2.0) * (2.0 * n + 3.0));
                if (t < TaylorTolerance || 2 * (n + 1) + 1 >= InverseFactorials.Length)
                    break;

                n++;
            }

            var r2 = Sqr(r);
            var p = (n & 1) == 0 ? InverseFactorials[2 * n + 1] : -InverseFactorials[2 * n + 1];

            for (var k = n - 1; k >= 0; k--)
            {
                var c = InverseFactorials[2 * k + 1];
                p = p * r2 + ((k & 1) == 0 ? c : -c);
            }

            return p * r;
        }

        /// <summary>
        /// cos(r) by its Taylor series (|r| about &lt;= Pi/4).
        /// </summary>
        private static Float128 CosTaylor(Float128 r)
        {
            var a2 = r.X0 * r.X0;
            var n = 0;
            var t = 1.0;

            while (true)
            {
                t *= a2 / ((2.0 * n + 1.0) * (2.0 * n + 2.0));
                if (t < TaylorTolerance || 2 * (n + 1) >= InverseFactorials.Length)
                    break;

                n++;
            }

            var r2 = Sqr(r);
            var p = (n & 1) == 0 ? InverseFactorials[2 * n] : -InverseFactorials[2 * n];

            for (var k = n - 1; k >= 0; k--)
            {
                var c = InverseFactorials[2 * k];
                p = p * r2 + ((k & 1) == 0 ? c : -c);
            }

            return p;
        }

        public static Float128 Sin(Float128 x)
        {
            if (!double.IsFinite(x.X0)) return NaN;
            if (x.X0 == 0.0) return x;

            var r = ReducePiOver2(x, out var q);

            return q switch
            {
                0 => SinTaylor(r),
                1 => CosTaylor(r),
                2 => -SinTaylor(r),
                _ => -CosTaylor(r)
            };
        }

        public static Float128 Cos(Float128 x)
        {
            if (!double.IsFinite(x.X0)) return NaN;
            if (x.X0 == 0.0) return One;

            var r = ReducePiOver2(x, out var q);

            return q switch
            {
                0 => CosTaylor(r),
                1 => -SinTaylor(r),
                2 => -CosTaylor(r),
                _ => SinTaylor(r)
            };
        }

        /// <summary>
        /// Computes sin(x) and cos(x) with a single argument reduction.
        /// </summary>
        public static (Float128 Sin, Float128 Cos) SinCos(Float128 x)
        {
            if (!double.IsFinite(x.X0)) return (NaN, NaN);
            if (x.X0 == 0.0) return (x, One);

            var r = ReducePiOver2(x, out var q);
            var s = SinTaylor(r);
            var c = CosTaylor(r);

            return q switch
            {
                0 => (s, c),
                1 => (c, -s),
                2 => (-s, -c),
                _ => (-c, s)
            };
        }

        public static Float128 Tan(Float128 x)
        {
            if (!double.IsFinite(x.X0)) return NaN;
            if (x.X0 == 0.0) return x;

            var (s, c) = SinCos(x);
            return s / c;
        }

        /// <summary>
        /// Four-quadrant arctangent of y / x with IEEE special cases.
        /// </summary>
        public static Float128 Atan2(Float128 y, Float128 x)
        {
            if (x.IsNaN() || y.IsNaN())
                return NaN;

            if (y.X0 == 0.0)
            {
                if (double.IsNegative(x.X0))
                    return double.IsNegative(y.X0) ? -PiValue : PiValue;

                return y; // signed zero
            }

            if (x.X0 == 0.0)
                return y.X0 > 0.0 ? PiOver2Value : -PiOver2Value;

            if (double.IsInfinity(x.X0) || double.IsInfinity(y.X0))
            {
                if (double.IsInfinity(x.X0) && double.IsInfinity(y.X0))
                {
                    var v = x.X0 > 0.0 ? PiOver4Value : ThreePiOver4Value;
                    return y.X0 > 0.0 ? v : -v;
                }

                if (double.IsInfinity(x.X0))
                {
                    if (x.X0 > 0.0)
                        return y.X0 > 0.0 ? Zero : new Float128(-0.0);

                    return y.X0 > 0.0 ? PiValue : -PiValue;
                }

                return y.X0 > 0.0 ? PiOver2Value : -PiOver2Value;
            }

            if (x == y)
                return y.X0 > 0.0 ? PiOver4Value : -ThreePiOver4Value;

            if (x == -y)
                return y.X0 > 0.0 ? ThreePiOver4Value : -PiOver4Value;

            // Scaling avoids overflow / underflow in x^2 + y^2 (exact)
            var e = Math.Max(Math.ILogB(x.X0), Math.ILogB(y.X0));
            if (e > 500 || e < -500)
            {
                x = ScaleB(x, -e);
                y = ScaleB(y, -e);
            }

            var radius = Sqrt(Sqr(x) + Sqr(y));
            var xx = x / radius;
            var yy = y / radius;

            // Newton iteration on sin(z) = yy (or cos(z) = xx), starting from the double result
            Float128 z = Math.Atan2(y.X0, x.X0);
            var useSin = Math.Abs(xx.X0) > Math.Abs(yy.X0);

            for (var i = 0; i < AtanNewtonSteps; i++)
            {
                var (sz, cz) = SinCos(z);

                if (useSin)
                    z += (yy - sz) / cz;
                else
                    z -= (xx - cz) / sz;
            }

            return z;
        }

        public static Float128 Atan(Float128 a)
        {
            if (a.IsNaN()) return NaN;
            if (a.X0 == 0.0) return a;
            if (double.IsInfinity(a.X0)) return a.X0 > 0.0 ? PiOver2Value : -PiOver2Value;

            return Atan2(a, One);
        }

        public static Float128 Asin(Float128 a)
        {
            if (a.IsNaN()) return NaN;

            var abs = Abs(a);
            if (abs > 1.0) return NaN;
            if (abs.IsOne()) return a.X0 > 0.0 ? PiOver2Value : -PiOver2Value;
            if (a.X0 == 0.0) return a;

            // (1 - a)(1 + a) avoids the cancellation of 1 - a^2 near |a| = 1
            return Atan2(a, Sqrt((1.0 - a) * (1.0 + a)));
        }

        public static Float128 Acos(Float128 a)
        {
            if (a.IsNaN()) return NaN;

            var abs = Abs(a);
            if (abs > 1.0) return NaN;
            if (a.IsOne()) return Zero;
            if (abs.IsOne()) return PiValue;

            return Atan2(Sqrt((1.0 - a) * (1.0 + a)), a);
        }

        #endregion

        #region Hyperbolic functions

        public static Float128 Sinh(Float128 x)
        {
            if (!double.IsFinite(x.X0) || x.X0 == 0.0)
                return x;

            var ax = Abs(x);
            Float128 r;

            if (ax.X0 < 700.0)
            {
                // e^x - e^-x = em + em / (em + 1), em = expm1(x): no cancellation for small x
                var em = Expm1(ax);
                r = (em + em / (em + 1.0)).MulPwr2(0.5);
            }
            else if (ax.X0 > 711.0)
            {
                r = PositiveInfinity;
            }
            else
            {
                var s = ExpCore(ax, out var m);
                r = ScaleB(s + 1.0, m - 1);
            }

            return x.X0 < 0.0 ? -r : r;
        }

        public static Float128 Cosh(Float128 x)
        {
            if (double.IsNaN(x.X0)) return NaN;
            if (double.IsInfinity(x.X0)) return PositiveInfinity;

            var ax = Abs(x);

            if (ax.X0 < 700.0)
            {
                var e = Exp(ax);
                return (e + new Float128(1.0) / e).MulPwr2(0.5);
            }

            if (ax.X0 > 711.0)
                return PositiveInfinity;

            var s = ExpCore(ax, out var m);
            return ScaleB(s + 1.0, m - 1);
        }

        public static Float128 Tanh(Float128 x)
        {
            if (double.IsNaN(x.X0)) return NaN;
            if (double.IsInfinity(x.X0)) return x.X0 > 0.0 ? One : NegativeOne;
            if (x.X0 == 0.0) return x;

            var ax = Abs(x);
            Float128 r;

            if (ax.X0 > TanhSaturation)
            {
                r = One;
            }
            else
            {
                var em = Expm1(ax.MulPwr2(2.0));
                r = em / (em + 2.0);
            }

            return x.X0 < 0.0 ? -r : r;
        }

        public static Float128 Asinh(Float128 x)
        {
            if (!double.IsFinite(x.X0) || x.X0 == 0.0)
                return x;

            var ax = Abs(x);
            Float128 r;

            if (ax.X0 > HyperbolicLogThreshold)
            {
                r = Log(ax) + Ln2Value;
            }
            else
            {
                var x2 = Sqr(ax);
                r = Log1P(ax + x2 / (1.0 + Sqrt(x2 + 1.0)));
            }

            return x.X0 < 0.0 ? -r : r;
        }

        public static Float128 Acosh(Float128 x)
        {
            if (double.IsNaN(x.X0) || x < 1.0) return NaN;
            if (x.IsOne()) return Zero;
            if (double.IsPositiveInfinity(x.X0)) return x;

            if (x.X0 > HyperbolicLogThreshold)
                return Log(x) + Ln2Value;

            var t = x - 1.0;
            return Log1P(t + Sqrt(t * (x + 1.0)));
        }

        public static Float128 Atanh(Float128 x)
        {
            if (x.IsNaN()) return NaN;

            var ax = Abs(x);
            if (ax > 1.0) return NaN;
            if (ax.IsOne()) return x.X0 > 0.0 ? PositiveInfinity : NegativeInfinity;
            if (x.X0 == 0.0) return x;

            var r = Log1P((ax + ax) / (1.0 - ax)).MulPwr2(0.5);
            return x.X0 < 0.0 ? -r : r;
        }

        #endregion

        #region Miscellaneous

        /// <summary>
        /// Uniformly distributed random value in [0, 1) with 106 random bits.
        /// </summary>
        public static Float128 Random(Random? random = null)
        {
            random ??= System.Random.Shared;

            var a = random.NextInt64(1L << 53) * 1.1102230246251565e-16; // 2^-53
            var b = random.NextInt64(1L << 53) * 1.232595164407831e-32;  // 2^-106

            return Float256Utils.TwoSumD(a, b);
        }

        /// <summary>
        /// Sum of doubles accumulated in Float128 (each addition is accurate to 2^-106).
        /// </summary>
        public static Float128 Sum(ReadOnlySpan<double> values)
        {
            var s = Zero;
            foreach (var v in values)
                s += v;

            return s;
        }

        /// <summary>
        /// Dot product of two double vectors; every product is formed exactly before accumulation.
        /// </summary>
        public static Float128 Dot(ReadOnlySpan<double> a, ReadOnlySpan<double> b)
        {
            if (a.Length != b.Length)
                throw new ArgumentException("Vectors must have the same length.");

            var s = Zero;
            for (var i = 0; i < a.Length; i++)
                s += Multiply(a[i], b[i]);

            return s;
        }

        #endregion
    }
}
