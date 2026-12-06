using System.Runtime.CompilerServices;

namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256
{
    /// <summary>
    /// Constants and elementary functions for <see cref="Float256"/>.
    /// </summary>
    /// <remarks>
    /// Unless stated otherwise every function returns a result with a relative error of a few
    /// units of 2^-212 over its whole domain, including tiny and huge arguments (argument
    /// reductions for exp/log/trig use extra-precision constants, and trigonometric reduction of
    /// huge arguments is exact). The only intrinsic limitations are subnormal results (which lose
    /// low order bits) and functions with large condition numbers such as Pow(x, y) with huge
    /// |y log x|, where the input precision itself bounds the attainable accuracy.
    /// </remarks>
    public readonly partial struct Float256
    {
        #region Constants

        internal static readonly Float256 PiValue = new(3.141592653589793, 1.2246467991473532e-16, -2.9947698097183397e-33, 1.1124542208633653e-49);
        internal static readonly Float256 TwoPiValue = new(6.283185307179586, 2.4492935982947064e-16, -5.989539619436679e-33, 2.2249084417267306e-49);
        internal static readonly Float256 PiOver2Value = new(1.5707963267948966, 6.123233995736766e-17, -1.4973849048591698e-33, 5.562271104316826e-50);
        internal static readonly Float256 PiOver4Value = new(0.7853981633974483, 3.061616997868383e-17, -7.486924524295849e-34, 2.781135552158413e-50);
        internal static readonly Float256 ThreePiOver4Value = new(2.356194490192345, 9.184850993605148e-17, 3.9168984647504e-33, -2.5867981632704864e-49);
        internal static readonly Float256 EValue = new(2.718281828459045, 1.4456468917292502e-16, -2.1277171080381768e-33, 1.5156301598412191e-49);
        internal static readonly Float256 Ln2Value = new(0.6931471805599453, 2.3190468138462996e-17, 5.707708438416212e-34, -3.5824322106018114e-50);
        internal static readonly Float256 Ln10Value = new(2.302585092994046, -2.1707562233822494e-16, -9.984262454465777e-33, -4.023357454450206e-49);
        internal static readonly Float256 Log2EValue = new(1.4426950408889634, 2.0355273740931033e-17, -1.0614659956117258e-33, -1.3836716780181402e-50);
        internal static readonly Float256 Log10EValue = new(0.4342944819032518, 1.098319650216765e-17, 3.717181233110959e-34, 7.734484346504299e-51);
        internal static readonly Float256 Sqrt2Value = new(1.4142135623730951, -9.667293313452913e-17, 4.1386753086994136e-33, 4.935546991468351e-50);

        /// <summary>ln(2) split into non-overlapping doubles (Cody-Waite reduction for exp).</summary>
        private static readonly double[] Ln2Parts =
        {
            0.6931471805599453, 2.3190468138462996e-17, 5.707708438416212e-34, -3.5824322106018114e-50,
            -1.352169675798863e-66, 6.080638740240814e-83
        };

        /// <summary>Pi/2 split into non-overlapping doubles (reduction of moderate trig arguments).</summary>
        private static readonly double[] PiOver2Parts =
        {
            1.5707963267948966, 6.123233995736766e-17, -1.4973849048591698e-33, 5.562271104316826e-50,
            2.836115989820158e-66, 8.724931080676243e-84, 3.01468636612477e-100, 9.55061773439995e-117
        };

        /// <summary>1/n! for n = 0 .. 63.</summary>
        private static readonly Float256[] InverseFactorials =
        {
            new(1.0, 0.0, 0.0, 0.0),
            new(1.0, 0.0, 0.0, 0.0),
            new(0.5, 0.0, 0.0, 0.0),
            new(0.16666666666666666, 9.25185853854297e-18, 5.135813185032629e-34, 2.850949024098342e-50),
            new(0.041666666666666664, 2.3129646346357427e-18, 1.2839532962581572e-34, 7.127372560245855e-51),
            new(0.008333333333333333, 1.1564823173178714e-19, 1.6049416203226965e-36, 2.2273039250768297e-53),
            new(0.001388888888888889, -5.300543954373577e-20, -1.7386867553495878e-36, -1.6333562117230084e-52),
            new(0.0001984126984126984, 1.7209558293420705e-22, 1.4926912391394127e-40, 1.2947032674600247e-58),
            new(2.48015873015873e-05, 2.1511947866775882e-23, 1.865864048924266e-41, 1.6183790843250309e-59),
            new(2.7557319223985893e-06, -1.858393274046472e-22, 8.491754604881993e-39, -5.726616407894296e-55),
            new(2.755731922398589e-07, 2.3767714622250297e-23, -3.263188903340883e-40, 1.6143511186040442e-56),
            new(2.505210838544172e-08, -1.448814070935912e-24, 2.0426735146714455e-41, -8.496326720071632e-58),
            new(2.08767569878681e-09, -1.20734505911326e-25, 1.702227928892871e-42, 1.416095321503967e-58),
            new(1.6059043836821613e-10, 1.2585294588752098e-26, -5.31334602762985e-43, 3.5402147259760553e-59),
            new(1.1470745597729725e-11, 2.0655512752830745e-28, 6.889079232466646e-45, 5.729200026551091e-61),
            new(7.647163731819816e-13, 7.03872877733453e-30, -7.827539277162583e-48, 1.9213864944379024e-64),
            new(4.779477332387385e-14, 4.399205485834081e-31, -4.892212048226615e-49, 1.200866559023689e-65),
            new(2.8114572543455206e-15, 1.6508842730861433e-31, -2.877771793074479e-50, 4.2711068925629355e-67),
            new(1.5619206968586225e-16, 1.1910679660273754e-32, -4.577506059629983e-49, 2.874941423408996e-67),
            new(8.22063524662433e-18, 2.2141894119604265e-34, -1.508914023774199e-50, 1.4007295151478155e-67),
            new(4.110317623312165e-19, 1.4412973378659527e-36, -5.285627548789812e-53, -4.147647256357657e-70),
            new(1.9572941063391263e-20, -1.3643503830087908e-36, 1.3392348251125064e-53, -6.821089424149331e-70),
            new(8.896791392450574e-22, -7.911402614872376e-38, -3.1877976790570933e-54, 1.2705781017520566e-70),
            new(3.868170170630684e-23, -8.843177655482344e-40, 3.8718157106173247e-56, -1.9565257531522557e-72),
            new(1.6117375710961184e-24, -3.6846573564509766e-41, 1.613256546090552e-57, -8.1521906381344e-74),
            new(6.446950284384474e-26, -1.9330404233703465e-42, -1.5213023807039144e-58, 6.643772737212958e-75),
            new(2.4795962632247976e-27, -1.2953730964765229e-43, 6.403390159849962e-60, -8.460245627706746e-77),
            new(9.183689863795546e-29, 1.4303150396787322e-45, -8.551226774650505e-62, 8.381467100234538e-78),
            new(3.279889237069838e-30, 1.5117542744029879e-46, 8.058517719519716e-63, -9.096480530710929e-81),
            new(1.1309962886447716e-31, 1.0498015412959506e-47, -4.346150929397795e-64, -4.966779800140056e-81),
            new(3.7699876288159054e-33, 2.5870347832750324e-49, 3.23789002742564e-66, 2.5612859105788573e-82),
            new(1.216125041553518e-34, 5.586290567888806e-51, 6.615948578082792e-68, -3.162044228952086e-84),
            new(3.8003907548547434e-36, 1.7457158024652518e-52, 2.0674839306508725e-69, -9.881388215475268e-86),
            new(1.151633562077195e-37, -6.09957445788454e-54, -5.3447496196594105e-70, 2.625312623850008e-86),
            new(3.387157535521162e-39, 5.09056148151085e-56, 3.989567349036344e-72, -1.1495129447909262e-88),
            new(9.67759295863189e-41, 3.202295548645562e-57, 6.547507205018101e-74, -5.913342841536076e-91),
            new(2.6882202662866363e-42, 5.355061165943334e-59, -1.1290601987449868e-75, -7.097143528535273e-92),
            new(7.265460179153071e-44, -4.364097149354446e-61, 2.5503250121018375e-77, 3.6225969322843096e-94),
            new(1.911963205040282e-45, -2.7860822176883126e-62, 2.0347437224101328e-78, -9.139393622461627e-95),
            new(4.902469756513544e-47, -1.213019100517928e-63, -4.4707180011376586e-80, 5.37597340717859e-97),
            new(1.2256174391283858e-48, 6.033927348315605e-68, 4.0762496124582373e-84, -1.5982035330798997e-102),
            new(2.9893108271424046e-50, -1.0407247703033156e-66, -1.3761319713775906e-83, -5.01838323088147e-100),
            new(7.117406731291439e-52, 3.1742075384205573e-68, 1.2411289864622588e-84, -1.0991887932629374e-100),
            new(1.6552108677421951e-53, 4.147105190494824e-70, 4.321874177581813e-88, 1.619544980806375e-104),
            new(3.7618428812322616e-55, 2.2597135911236184e-71, -1.452551873877095e-87, -1.2315996871397377e-104),
            new(8.359650847182804e-57, -5.0402798850883064e-73, -1.971165125943993e-89, -1.186612326561783e-106),
            new(1.817315401561479e-58, 1.365069339879366e-74, 2.5449015040142434e-91, -2.39064169520447e-107),
            new(3.866628513960594e-60, -1.564355005786389e-76, -1.2863855447354847e-92, -4.724092131072647e-109),
            new(8.055476070751236e-62, 8.255818478070949e-78, -2.679969884865593e-94, -9.841858606401348e-111),
            new(1.643974708316579e-63, -4.080880981844294e-80, -3.32913139064192e-96, 1.4707374304604668e-112),
            new(3.287949416633158e-65, 5.332251403646481e-82, 8.324193862236773e-99, 6.674789746861119e-115),
            new(6.446959640457172e-67, 2.8542499223476843e-83, -1.3428344869006296e-99, 8.0766272028145e-116),
            new(1.2397999308571486e-68, -2.430377210051421e-85, -8.239318728361721e-102, -1.5503254380582166e-118),
            new(2.3392451525606576e-70, 8.161871936085597e-87, 4.847758386854871e-103, -1.975995699975669e-119),
            new(4.331935467704922e-72, -1.0950890458548228e-88, -6.008669702432555e-105, -1.07752335301836e-121),
            new(7.876246304918039e-74, 2.578848742504751e-90, -5.375571071117659e-107, -1.0789988430221733e-123),
            new(1.4064725544496498e-75, 1.1618077704898094e-91, -2.9064193324175937e-108, -1.926783648253881e-125),
            new(2.4674957095607893e-77, -4.7567198485936506e-95, -4.498838274048994e-112, 6.98961356745276e-129),
            new(4.254302947518602e-79, 3.3126660495569664e-96, -9.378759508473191e-113, -3.8592215840894937e-129),
            new(7.2106829618959365e-81, -4.675660659561278e-97, -2.2732826558679996e-113, -1.2390942579234325e-129),
            new(1.2017804936493226e-82, 6.837470842477656e-99, 1.0840439011993803e-115, 4.8954076319983775e-132),
            new(1.9701319568021682e-84, 8.210968879386911e-101, 1.3610651106029761e-117, -2.6565258214217547e-134),
            new(3.1776321883905942e-86, -1.5561627595804251e-102, 2.834868584973462e-119, 2.8162926845700204e-136),
            new(5.043860616493007e-88, -3.178797157619149e-104, 2.613713035752867e-120, 8.63644145883893e-137),
        };

        /// <summary>1/(2j+1) for j = 0 .. 63.</summary>
        private static readonly Float256[] InverseOdd = CreateInverseOdd(64);

        /// <summary>Truncation tolerance for the Taylor series (2^-215).</summary>
        private const double TaylorTolerance = 1.8991135491519597e-65;

        private const double TrigReductionThreshold = 1125899906842624.0; // 2^50
        private const double TwoPowMinus52 = 2.220446049250313e-16;
        private const double ExpHalvingThreshold = 0.000244140625; // 2^-12
        private const int ExpHalvings = 8;
        private const double ExpHalvingScale = 0.00390625; // 2^-8
        private const int AtanNewtonSteps = 3;
        private const double TanhSaturation = 80.0;
        private const double HyperbolicLogThreshold = 1.298074214633707e+33; // 2^110

        private static Float256[] CreateInverseOdd(int count)
        {
            var table = new Float256[count];
            for (var j = 0; j < count; j++)
                table[j] = new Float256(1.0) / (2.0 * j + 1.0);

            return table;
        }

        public static Float256 Pi => PiValue;
        public static Float256 Tau => TwoPiValue;
        public static Float256 TwoPi => TwoPiValue;
        public static Float256 PiOver2 => PiOver2Value;
        public static Float256 PiOver4 => PiOver4Value;
        public static Float256 ThreePiOver4 => ThreePiOver4Value;
        public static Float256 E => EValue;
        public static Float256 Ln2 => Ln2Value;
        public static Float256 Ln10 => Ln10Value;
        public static Float256 Log2E => Log2EValue;
        public static Float256 Log10E => Log10EValue;
        public static Float256 Sqrt2 => Sqrt2Value;

        #endregion

        #region Basic functions

        /// <summary>
        /// Correctly rounded double value (same as the explicit conversion).
        /// </summary>
        public double ToDouble() => (double)this;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float256 Abs(Float256 x) => double.IsNegative(x.X0) ? -x : x;

        /// <summary>
        /// Sign of x (-1, 0 or 1). Throws ArithmeticException for NaN like Math.Sign.
        /// </summary>
        public static int Sign(Float256 x)
        {
            if (double.IsNaN(x.X0))
                throw new ArithmeticException("Function does not accept floating point Not-a-Number values.");

            return Math.Sign(x.X0);
        }

        public static Float256 CopySign(Float256 value, Float256 sign)
            => double.IsNegative(value.X0) == double.IsNegative(sign.X0) ? value : -value;

        public static Float256 Min(Float256 a, Float256 b)
        {
            if (a.IsNaN() || b.IsNaN()) return NaN;
            return a <= b ? a : b;
        }

        public static Float256 Max(Float256 a, Float256 b)
        {
            if (a.IsNaN() || b.IsNaN()) return NaN;
            return a >= b ? a : b;
        }

        public static Float256 Clamp(Float256 value, Float256 min, Float256 max)
        {
            if (min > max)
                throw new ArgumentException("min must be less than or equal to max.");

            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        /// <summary>
        /// x * x.
        /// </summary>
        public static Float256 Sqr(Float256 a) => a * a;

        public static Float256 Square(Float256 a) => Sqr(a);

        public static Float256 Reciprocal(Float256 a) => new Float256(1.0) / a;

        /// <summary>
        /// a * b + c evaluated in Float256 precision.
        /// </summary>
        public static Float256 FusedMultiplyAdd(Float256 a, Float256 b, Float256 c) => a * b + c;

        /// <summary>
        /// x * 2^n (exact unless the result overflows or becomes subnormal).
        /// </summary>
        public static Float256 ScaleB(Float256 x, int n)
        {
            if (!double.IsFinite(x.X0) || x.X0 == 0.0 || n == 0)
                return x;

            var hi = Math.ScaleB(x.X0, n);
            if (!double.IsFinite(hi) || hi == 0.0)
                return new Float256(hi);

            return new Float256(hi, Math.ScaleB(x.X1, n), Math.ScaleB(x.X2, n), Math.ScaleB(x.X3, n));
        }

        /// <summary>
        /// floor(log2(|x|)) of the exact value (int.MinValue for 0, int.MaxValue for NaN / Infinity).
        /// </summary>
        public static int ILogB(Float256 x)
        {
            var e = Math.ILogB(x.X0);
            if (x.X0 == 0.0 || !double.IsFinite(x.X0))
                return e;

            var tail = x.X1 != 0.0 ? x.X1 : x.X2 != 0.0 ? x.X2 : x.X3;
            if (tail == 0.0)
                return e;

            // A power of two with a tail of opposite sign lies just below that power.
            if (Math.ScaleB(Math.Abs(x.X0), -e) == 1.0 && (tail > 0) != (x.X0 > 0))
                e--;

            return e;
        }

        public static Float256 Floor(Float256 x)
        {
            if (!double.IsFinite(x.X0))
                return x;

            var x0 = Math.Floor(x.X0);
            if (x0 != x.X0)
                return new Float256(x0);

            double x2 = 0.0, x3 = 0.0;
            var x1 = Math.Floor(x.X1);
            if (x1 == x.X1)
            {
                x2 = Math.Floor(x.X2);
                if (x2 == x.X2)
                    x3 = Math.Floor(x.X3);
            }

            return Renormalize(x0, x1, x2, x3);
        }

        public static Float256 Ceiling(Float256 x)
        {
            if (!double.IsFinite(x.X0))
                return x;

            var x0 = Math.Ceiling(x.X0);
            if (x0 != x.X0)
                return new Float256(x0);

            double x2 = 0.0, x3 = 0.0;
            var x1 = Math.Ceiling(x.X1);
            if (x1 == x.X1)
            {
                x2 = Math.Ceiling(x.X2);
                if (x2 == x.X2)
                    x3 = Math.Ceiling(x.X3);
            }

            return Renormalize(x0, x1, x2, x3);
        }

        public static Float256 Truncate(Float256 x) => x.X0 >= 0.0 ? Floor(x) : Ceiling(x);

        /// <summary>
        /// Rounds to the nearest integer, ties to even (like Math.Round).
        /// </summary>
        public static Float256 Round(Float256 x) => Round(x, MidpointRounding.ToEven);

        public static Float256 Round(Float256 x, MidpointRounding mode)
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
        public static Float256 Frac(Float256 x) => x - Truncate(x);

        private static bool IsEvenIntegerValue(Float256 integer)
        {
            var c = integer.X3 != 0.0 ? integer.X3
                : integer.X2 != 0.0 ? integer.X2
                : integer.X1 != 0.0 ? integer.X1
                : integer.X0;
            return c % 2.0 == 0.0;
        }

        private static bool IsOddInteger(Float256 y) => y.IsInteger() && !IsEvenIntegerValue(y);

        #endregion

        #region Powers and roots

        public static Float256 Sqrt(Float256 a)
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

            // Newton iteration for 1/sqrt(a) (no division), then Karp's final step:
            // y = a x, y += (a - y^2) x / 2 doubles the precision of y.
            var x = new Float256(1.0 / Math.Sqrt(a.X0));
            var h = a.MulPwr2(0.5);

            x += (0.5 - h * Sqr(x)) * x;
            x += (0.5 - h * Sqr(x)) * x;

            var r = a * x;
            r += (a - Sqr(r)) * x.MulPwr2(0.5);

            return scale == 0 ? r : ScaleB(r, scale);
        }

        /// <summary>
        /// Real cube root (defined for negative arguments).
        /// </summary>
        public static Float256 Cbrt(Float256 a) => NthRoot(a, 3);

        /// <summary>
        /// Real n-th root (n >= 1). Negative arguments are allowed for odd n.
        /// </summary>
        public static Float256 NthRoot(Float256 a, int n)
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
            Float256 x = Math.Exp(-Math.Log(r.X0) / n);
            x += x * (1.0 - r * Pow(x, n)) / n;
            x += x * (1.0 - r * Pow(x, n)) / n;
            x += x * (1.0 - r * Pow(x, n)) / n;

            var result = new Float256(1.0) / x;
            if (k != 0)
                result = ScaleB(result, k);

            return a.X0 < 0.0 ? -result : result;
        }

        /// <summary>
        /// a^n by binary powering (pow(x, 0) == 1 for every x, as in IEEE pow).
        /// </summary>
        public static Float256 Pow(Float256 a, int n)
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

            return n < 0 ? new Float256(1.0) / s : s;
        }

        /// <summary>
        /// x^y following IEEE pow special cases. Integer exponents use exact binary powering.
        /// The result accuracy is limited by the condition number |y log x|.
        /// </summary>
        public static Float256 Pow(Float256 x, Float256 y)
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

                return IsOddInteger(y) ? new Float256(-0.0) : Zero;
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
        public static Float256 Hypot(Float256 x, Float256 y)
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
        private static Float256 Expm1Taylor(Float256 r)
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
        private static Float256 ExpCore(Float256 x, out int m)
        {
            var md = Math.Round(x.X0 / Ln2Parts[0]);
            m = (int)md;

            var r = x;
            if (md != 0.0)
            {
                // Cody-Waite reduction with exact products: r = x - m ln2
                for (var i = 0; i < Ln2Parts.Length - 1; i++)
                    r -= Float128.Multiply(md, Ln2Parts[i]);

                r -= md * Ln2Parts[^1];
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

        public static Float256 Exp(Float256 x)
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
        public static Float256 Expm1(Float256 x)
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
        public static Float256 Exp2(Float256 x)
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
        public static Float256 Exp10(Float256 x)
        {
            if (double.IsNaN(x.X0)) return NaN;
            if (x.X0 > 309.0) return PositiveInfinity;
            if (x.X0 < -345.0) return Zero;

            var n = Round(x);
            var f = x - n;
            var ni = (int)n.X0;
            var ten = new Float256(10.0);

            var p = ni >= -300 ? Pow(ten, ni) : Pow(ten, ni + 30) * Pow(ten, -30);
            return f.X0 == 0.0 ? p : Exp(f * Ln10Value) * p;
        }

        /// <summary>
        /// 2 atanh(s) = 2 (s + s^3/3 + s^5/5 + ...) = log((1 + s) / (1 - s)), for small |s|.
        /// </summary>
        private static Float256 LogSeries(Float256 s)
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
        private static Float256 SplitForLog(Float256 a, out int k)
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
        public static Float256 Log(Float256 a)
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
        public static Float256 Log1p(Float256 x)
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
        public static Float256 Log2(Float256 a)
        {
            if (double.IsNaN(a.X0) || a.X0 < 0.0) return NaN;
            if (a.X0 == 0.0) return NegativeInfinity;
            if (double.IsPositiveInfinity(a.X0)) return PositiveInfinity;

            var m = SplitForLog(a, out var k);
            if (m.IsOne())
                return new Float256(k);

            return LogSeries((m - 1.0) / (m + 1.0)) * Log2EValue + k;
        }

        /// <summary>
        /// Base 10 logarithm.
        /// </summary>
        public static Float256 Log10(Float256 a) => Log(a) * Log10EValue;

        /// <summary>
        /// Logarithm of a in the given base.
        /// </summary>
        public static Float256 Log(Float256 a, Float256 newBase) => Log(a) / Log(newBase);

        #endregion

        #region Trigonometric functions

        /// <summary>
        /// Returns r with |r| about &lt;= Pi/4 and the quadrant q such that x = r + (q + 4k) Pi/2.
        /// Moderate arguments use a Cody-Waite reduction with an 8-term Pi/2; huge arguments (or
        /// arguments extremely close to a multiple of Pi/2) use an exact BigInteger reduction.
        /// </summary>
        private static Float256 ReducePiOver2(Float256 x, out int quadrant)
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
                    r -= Float128.Multiply(n, PiOver2Parts[i]);

                r -= n * PiOver2Parts[^1];

                if (Math.Abs(r.X0) >= ax * TwoPowMinus52)
                {
                    quadrant = (int)((long)n & 3);
                    return r;
                }
            }

            Span<double> xs = stackalloc double[] { x.X0, x.X1, x.X2, x.X3 };
            Span<double> c = stackalloc double[5];
            quadrant = MultiDoubleExact.ReducePiOver2(xs, c);

            return Renormalize(c[0], c[1], c[2], c[3], c[4]);
        }

        /// <summary>
        /// sin(r) by its Taylor series (|r| about &lt;= Pi/4).
        /// </summary>
        private static Float256 SinTaylor(Float256 r)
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
        private static Float256 CosTaylor(Float256 r)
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

        public static Float256 Sin(Float256 x)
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

        public static Float256 Cos(Float256 x)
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
        public static (Float256 Sin, Float256 Cos) SinCos(Float256 x)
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

        public static Float256 Tan(Float256 x)
        {
            if (!double.IsFinite(x.X0)) return NaN;
            if (x.X0 == 0.0) return x;

            var (s, c) = SinCos(x);
            return s / c;
        }

        /// <summary>
        /// Four-quadrant arctangent of y / x with IEEE special cases.
        /// </summary>
        public static Float256 Atan2(Float256 y, Float256 x)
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
                        return y.X0 > 0.0 ? Zero : new Float256(-0.0);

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
            Float256 z = Math.Atan2(y.X0, x.X0);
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

        public static Float256 Atan(Float256 a)
        {
            if (a.IsNaN()) return NaN;
            if (a.X0 == 0.0) return a;
            if (double.IsInfinity(a.X0)) return a.X0 > 0.0 ? PiOver2Value : -PiOver2Value;

            return Atan2(a, One);
        }

        public static Float256 Asin(Float256 a)
        {
            if (a.IsNaN()) return NaN;

            var abs = Abs(a);
            if (abs > 1.0) return NaN;
            if (abs.IsOne()) return a.X0 > 0.0 ? PiOver2Value : -PiOver2Value;
            if (a.X0 == 0.0) return a;

            // (1 - a)(1 + a) avoids the cancellation of 1 - a^2 near |a| = 1
            return Atan2(a, Sqrt((1.0 - a) * (1.0 + a)));
        }

        public static Float256 Acos(Float256 a)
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

        public static Float256 Sinh(Float256 x)
        {
            if (!double.IsFinite(x.X0) || x.X0 == 0.0)
                return x;

            var ax = Abs(x);
            Float256 r;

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

        public static Float256 Cosh(Float256 x)
        {
            if (double.IsNaN(x.X0)) return NaN;
            if (double.IsInfinity(x.X0)) return PositiveInfinity;

            var ax = Abs(x);

            if (ax.X0 < 700.0)
            {
                var e = Exp(ax);
                return (e + new Float256(1.0) / e).MulPwr2(0.5);
            }

            if (ax.X0 > 711.0)
                return PositiveInfinity;

            var s = ExpCore(ax, out var m);
            return ScaleB(s + 1.0, m - 1);
        }

        public static Float256 Tanh(Float256 x)
        {
            if (double.IsNaN(x.X0)) return NaN;
            if (double.IsInfinity(x.X0)) return x.X0 > 0.0 ? One : NegativeOne;
            if (x.X0 == 0.0) return x;

            var ax = Abs(x);
            Float256 r;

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

        public static Float256 Asinh(Float256 x)
        {
            if (!double.IsFinite(x.X0) || x.X0 == 0.0)
                return x;

            var ax = Abs(x);
            Float256 r;

            if (ax.X0 > HyperbolicLogThreshold)
            {
                r = Log(ax) + Ln2Value;
            }
            else
            {
                var x2 = Sqr(ax);
                r = Log1p(ax + x2 / (1.0 + Sqrt(x2 + 1.0)));
            }

            return x.X0 < 0.0 ? -r : r;
        }

        public static Float256 Acosh(Float256 x)
        {
            if (double.IsNaN(x.X0) || x < 1.0) return NaN;
            if (x.IsOne()) return Zero;
            if (double.IsPositiveInfinity(x.X0)) return x;

            if (x.X0 > HyperbolicLogThreshold)
                return Log(x) + Ln2Value;

            var t = x - 1.0;
            return Log1p(t + Sqrt(t * (x + 1.0)));
        }

        public static Float256 Atanh(Float256 x)
        {
            if (x.IsNaN()) return NaN;

            var ax = Abs(x);
            if (ax > 1.0) return NaN;
            if (ax.IsOne()) return x.X0 > 0.0 ? PositiveInfinity : NegativeInfinity;
            if (x.X0 == 0.0) return x;

            var r = Log1p((ax + ax) / (1.0 - ax)).MulPwr2(0.5);
            return x.X0 < 0.0 ? -r : r;
        }

        #endregion

        #region Miscellaneous

        /// <summary>
        /// Uniformly distributed random value in [0, 1) with 212 random bits.
        /// </summary>
        public static Float256 Random(global::System.Random? random = null)
        {
            random ??= global::System.Random.Shared;

            var c0 = random.NextInt64(1L << 53) * 1.1102230246251565e-16; // 2^-53
            var c1 = random.NextInt64(1L << 53) * 1.232595164407831e-32;  // 2^-106
            var c2 = random.NextInt64(1L << 53) * 1.3684555315672042e-48; // 2^-159
            var c3 = random.NextInt64(1L << 53) * 1.5192908393215678e-64; // 2^-212

            return Renormalize(c0, c1, c2, c3);
        }

        /// <summary>
        /// Sum of doubles accumulated in Float256 (each addition is exact up to 2^-212 relative).
        /// </summary>
        public static Float256 Sum(ReadOnlySpan<double> values)
        {
            var s = Zero;
            foreach (var v in values)
                s += v;

            return s;
        }

        /// <summary>
        /// Dot product of two double vectors; every product is formed exactly before accumulation.
        /// </summary>
        public static Float256 Dot(ReadOnlySpan<double> a, ReadOnlySpan<double> b)
        {
            if (a.Length != b.Length)
                throw new ArgumentException("Vectors must have the same length.");

            var s = Zero;
            for (var i = 0; i < a.Length; i++)
                s += Float128.Multiply(a[i], b[i]);

            return s;
        }

        #endregion
    }
}
