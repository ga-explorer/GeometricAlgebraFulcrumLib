using System.Globalization;
using System.Numerics;
using System.Text;

namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256
{
    /// <summary>
    /// Exact (arbitrary precision, <see cref="BigInteger"/>-based) helpers shared by
    /// <see cref="Float128"/> and <see cref="Float256"/>: decimal parsing and formatting,
    /// conversions to/from decimal and BigInteger, and the exact Pi/2 argument reduction
    /// used by the trigonometric functions for huge arguments.
    /// These paths are not performance critical (I/O and rare cases), so they favor
    /// exactness over speed.
    /// </summary>
    internal static class MultiDoubleExact
    {
        /// <summary>
        /// Number of significant decimal digits kept when parsing. Further digits only
        /// contribute a sticky bit; 140 digits is far beyond the 212-bit precision of Float256.
        /// </summary>
        private const int MaxParsedDigits = 140;

        #region Exact decomposition

        /// <summary>
        /// Decomposes a finite double d into d == mantissa * 2^exponent exactly.
        /// </summary>
        public static void Decompose(double d, out long mantissa, out int exponent)
        {
            var bits = BitConverter.DoubleToInt64Bits(d);
            var negative = bits < 0;
            var biasedExponent = (int)((bits >> 52) & 0x7FF);
            var fraction = bits & 0xFFFFFFFFFFFFFL;

            if (biasedExponent == 0)
                biasedExponent = 1; // subnormal (or zero)
            else
                fraction |= 1L << 52;

            exponent = biasedExponent - 1075;
            mantissa = negative ? -fraction : fraction;
        }

        /// <summary>
        /// Computes the exact value of the sum of finite components as numerator * 2^exponent.
        /// </summary>
        public static void GetRational(ReadOnlySpan<double> components, out BigInteger numerator, out int exponent)
        {
            numerator = BigInteger.Zero;
            exponent = 0;

            Span<long> mantissas = stackalloc long[components.Length];
            Span<int> exponents = stackalloc int[components.Length];

            var minExponent = int.MaxValue;
            for (var i = 0; i < components.Length; i++)
            {
                Decompose(components[i], out mantissas[i], out exponents[i]);
                if (mantissas[i] != 0 && exponents[i] < minExponent)
                    minExponent = exponents[i];
            }

            if (minExponent == int.MaxValue)
                return; // zero

            for (var i = 0; i < components.Length; i++)
            {
                if (mantissas[i] != 0)
                    numerator += new BigInteger(mantissas[i]) << (exponents[i] - minExponent);
            }

            exponent = minExponent;
        }

        /// <summary>
        /// Writes truncated, non-overlapping double components of magnitude * 2^scale into
        /// dest (most significant first). The caller is expected to renormalize the result.
        /// </summary>
        public static void ToComponents(BigInteger magnitude, int scale, Span<double> dest)
        {
            dest.Clear();

            for (var i = 0; i < dest.Length && !magnitude.IsZero; i++)
            {
                var bitLength = (long)magnitude.GetBitLength();
                var shift = (int)Math.Max(0L, bitLength - 53);
                var high = magnitude >> shift;

                dest[i] = Math.ScaleB((double)(long)high, shift + scale);
                magnitude -= high << shift;
            }
        }

        /// <summary>
        /// Writes components of the signed integer value into dest.
        /// </summary>
        public static void FromBigInteger(BigInteger value, Span<double> dest)
        {
            ToComponents(BigInteger.Abs(value), 0, dest);

            if (value.Sign < 0)
                Negate(dest);
        }

        /// <summary>
        /// Returns the integer part (truncation toward zero) of the exact sum of the components.
        /// </summary>
        public static BigInteger ToBigInteger(ReadOnlySpan<double> components)
        {
            if (!double.IsFinite(components[0]))
                throw new OverflowException("Cannot convert NaN or Infinity to BigInteger.");

            GetRational(components, out var numerator, out var exponent);

            if (exponent >= 0)
                return numerator << exponent;

            var magnitude = BigInteger.Abs(numerator) >> -exponent;
            return numerator.Sign < 0 ? -magnitude : magnitude;
        }

        private static void Negate(Span<double> dest)
        {
            for (var i = 0; i < dest.Length; i++)
                dest[i] = -dest[i];
        }

        /// <summary>
        /// Rounds |numerator| * 2^binaryExponent * 10^decimalScale to the nearest integer, ties to even.
        /// </summary>
        private static BigInteger ScaledRound(BigInteger magnitude, int binaryExponent, int decimalScale)
        {
            var num = magnitude;
            var den = BigInteger.One;

            if (binaryExponent >= 0)
                num <<= binaryExponent;
            else
                den <<= -binaryExponent;

            if (decimalScale >= 0)
                num *= BigInteger.Pow(10, decimalScale);
            else
                den *= BigInteger.Pow(10, -decimalScale);

            var q = BigInteger.DivRem(num, den, out var rem);
            var cmp = (rem << 1).CompareTo(den);

            if (cmp > 0 || (cmp == 0 && !q.IsEven))
                q += BigInteger.One;

            return q;
        }

        #endregion

        #region Decimal (base 10) to binary

        /// <summary>
        /// Writes components of the value (-1)^negative * mantissa * 10^exponent10 into dest,
        /// correctly rounded well beyond the precision of the destination (dest.Length - 1
        /// components plus one guard component). Handles overflow (infinity) and underflow (zero).
        /// </summary>
        public static void FromDecimalRational(BigInteger mantissa, long exponent10, bool negative, Span<double> dest)
        {
            dest.Clear();

            if (mantissa.IsZero)
            {
                dest[0] = negative ? -0.0 : 0.0;
                return;
            }

            // value is in [10^decimalExponent, 10^(decimalExponent + 1))
            var digitCount = (long)Math.Floor(BigInteger.Log10(mantissa)) + 1;
            var decimalExponent = digitCount + exponent10 - 1;

            if (decimalExponent > 310)
            {
                dest[0] = negative ? double.NegativeInfinity : double.PositiveInfinity;
                return;
            }

            if (decimalExponent < -330)
            {
                dest[0] = negative ? -0.0 : 0.0;
                return;
            }

            var e10 = (int)exponent10;
            if (e10 >= 0)
            {
                ToComponents(mantissa * BigInteger.Pow(10, e10), 0, dest);
            }
            else
            {
                var den = BigInteger.Pow(10, -e10);
                var shift = Math.Max(
                    0L,
                    dest.Length * 53L + 64L + (long)den.GetBitLength() - (long)mantissa.GetBitLength()
                );

                var q = BigInteger.DivRem(mantissa << (int)shift, den, out var rem);

                // Sticky bit: makes the truncated quotient round correctly later on.
                q <<= 1;
                if (!rem.IsZero) q += BigInteger.One;
                shift += 1;

                ToComponents(q, -(int)shift, dest);
            }

            if (negative)
                Negate(dest);
        }

        /// <summary>
        /// Writes the components of a decimal value (exact conversion) into dest.
        /// </summary>
        public static void FromDecimal(decimal value, Span<double> dest)
        {
            Span<int> bits = stackalloc int[4];
            decimal.GetBits(value, bits);

            var mantissa =
                (new BigInteger((uint)bits[2]) << 64) |
                (new BigInteger((uint)bits[1]) << 32) |
                new BigInteger((uint)bits[0]);

            var scale = (bits[3] >> 16) & 0xFF;
            var negative = bits[3] < 0;

            FromDecimalRational(mantissa, -scale, negative, dest);
        }

        /// <summary>
        /// Converts the exact sum of finite components to the nearest decimal (ties to even).
        /// </summary>
        public static decimal ToDecimal(ReadOnlySpan<double> components)
        {
            if (!double.IsFinite(components[0]))
                throw new OverflowException("Value was either too large or too small for a Decimal.");

            GetRational(components, out var numerator, out var exponent);
            if (numerator.IsZero)
                return 0m;

            var negative = numerator.Sign < 0;
            var magnitude = BigInteger.Abs(numerator);
            var limit = BigInteger.One << 96;

            for (var scale = 28; scale >= 0; scale--)
            {
                var q = ScaledRound(magnitude, exponent, scale);
                if (q >= limit)
                    continue;

                var lo = unchecked((int)(uint)(q & uint.MaxValue));
                var mid = unchecked((int)(uint)((q >> 32) & uint.MaxValue));
                var hi = unchecked((int)(uint)((q >> 64) & uint.MaxValue));

                return new decimal(lo, mid, hi, negative, (byte)scale);
            }

            throw new OverflowException("Value was either too large or too small for a Decimal.");
        }

        #endregion

        #region Parsing

        private static bool EqualsAny(ReadOnlySpan<char> s, string a, string b, string c, string d)
        {
            return (a.Length > 0 && s.Equals(a.AsSpan(), StringComparison.OrdinalIgnoreCase)) ||
                   (b.Length > 0 && s.Equals(b.AsSpan(), StringComparison.OrdinalIgnoreCase)) ||
                   (c.Length > 0 && s.Equals(c.AsSpan(), StringComparison.OrdinalIgnoreCase)) ||
                   (d.Length > 0 && s.Equals(d.AsSpan(), StringComparison.OrdinalIgnoreCase));
        }

        private static bool TryParseSpecial(ReadOnlySpan<char> s, NumberFormatInfo nfi, out double value)
        {
            if (EqualsAny(s, nfi.NaNSymbol, "NaN", "-NaN", "+NaN"))
            {
                value = double.NaN;
                return true;
            }

            if (EqualsAny(s, nfi.PositiveInfinitySymbol, "Infinity", "+Infinity", "inf") ||
                EqualsAny(s, "+inf", "∞", "+∞", "+" + nfi.PositiveInfinitySymbol))
            {
                value = double.PositiveInfinity;
                return true;
            }

            if (EqualsAny(s, nfi.NegativeInfinitySymbol, "-Infinity", "-inf", "-∞"))
            {
                value = double.NegativeInfinity;
                return true;
            }

            value = 0;
            return false;
        }

        /// <summary>
        /// Parses a decimal floating point string ([sign] digits [separator digits] [e|E [sign] digits],
        /// or NaN / Infinity symbols) exactly, and writes the correctly rounded components into dest
        /// (the caller renormalizes). Returns false on syntax errors.
        /// </summary>
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, Span<double> dest)
        {
            dest.Clear();

            var nfi = NumberFormatInfo.GetInstance(provider);
            s = s.Trim();

            if (s.IsEmpty)
                return false;

            if (TryParseSpecial(s, nfi, out var special))
            {
                dest[0] = special;
                return true;
            }

            var negative = false;
            var negativeSign = nfi.NegativeSign;
            var positiveSign = nfi.PositiveSign;

            if (negativeSign.Length > 0 && s.StartsWith(negativeSign.AsSpan(), StringComparison.Ordinal))
            {
                negative = true;
                s = s[negativeSign.Length..];
            }
            else if (positiveSign.Length > 0 && s.StartsWith(positiveSign.AsSpan(), StringComparison.Ordinal))
            {
                s = s[positiveSign.Length..];
            }
            else if (s[0] == '-')
            {
                negative = true;
                s = s[1..];
            }
            else if (s[0] == '+')
            {
                s = s[1..];
            }

            var decimalSeparator = nfi.NumberDecimalSeparator;

            var mantissa = BigInteger.Zero;
            ulong chunk = 0;
            var chunkLength = 0;
            var significant = 0;
            long exponent10 = 0;
            var sticky = false;
            var anyDigit = false;
            var afterPoint = false;
            var p = 0;

            while (p < s.Length)
            {
                var ch = s[p];

                if (ch >= '0' && ch <= '9')
                {
                    anyDigit = true;
                    var d = ch - '0';

                    if (significant == 0 && d == 0)
                    {
                        // Leading zero
                        if (afterPoint) exponent10--;
                    }
                    else if (significant < MaxParsedDigits)
                    {
                        chunk = chunk * 10UL + (ulong)d;
                        chunkLength++;
                        significant++;

                        if (afterPoint) exponent10--;

                        if (chunkLength == 18)
                        {
                            mantissa = mantissa * BigInteger.Pow(10, 18) + chunk;
                            chunk = 0;
                            chunkLength = 0;
                        }
                    }
                    else
                    {
                        // Digit beyond the kept precision
                        if (d != 0) sticky = true;
                        if (!afterPoint) exponent10++;
                    }

                    p++;
                    continue;
                }

                if (!afterPoint && decimalSeparator.Length > 0 &&
                    s[p..].StartsWith(decimalSeparator.AsSpan(), StringComparison.Ordinal))
                {
                    afterPoint = true;
                    p += decimalSeparator.Length;
                    continue;
                }

                if (ch == 'e' || ch == 'E')
                    break;

                return false;
            }

            if (!anyDigit)
                return false;

            if (p < s.Length)
            {
                // Exponent part
                p++;
                if (p >= s.Length)
                    return false;

                var exponentNegative = false;
                if (s[p] == '+')
                {
                    p++;
                }
                else if (s[p] == '-')
                {
                    exponentNegative = true;
                    p++;
                }

                if (p >= s.Length)
                    return false;

                long exponentValue = 0;
                while (p < s.Length)
                {
                    var ch = s[p];
                    if (ch < '0' || ch > '9')
                        return false;

                    if (exponentValue < 100_000_000L)
                        exponentValue = exponentValue * 10 + (ch - '0');

                    p++;
                }

                exponent10 += exponentNegative ? -exponentValue : exponentValue;
            }

            if (chunkLength > 0)
                mantissa = mantissa * BigInteger.Pow(10, chunkLength) + chunk;

            if (sticky)
            {
                mantissa = mantissa * 10 + BigInteger.One;
                exponent10--;
            }

            FromDecimalRational(mantissa, exponent10, negative, dest);
            return true;
        }

        #endregion

        #region Formatting

        /// <summary>
        /// Returns exactly <paramref name="digits"/> significant decimal digits of
        /// |magnitude * 2^binaryExponent| (rounded half to even) and the decimal exponent k
        /// such that the value is approximately d.ddd... * 10^k.
        /// </summary>
        private static string SignificantDigits(BigInteger magnitude, int binaryExponent, double leading, int digits, out int k)
        {
            k = (int)Math.Floor(Math.Log10(Math.Abs(leading)));

            var lower = BigInteger.Pow(10, digits - 1);
            var upper = lower * 10;

            for (var attempt = 0; attempt < 6; attempt++)
            {
                var q = ScaledRound(magnitude, binaryExponent, digits - 1 - k);

                if (q >= upper)
                {
                    k++;
                    continue;
                }

                if (q < lower)
                {
                    k--;
                    continue;
                }

                return q.ToString(CultureInfo.InvariantCulture);
            }

            throw new InvalidOperationException("Decimal digit generation failed to converge.");
        }

        private static string FormatGeneral(BigInteger magnitude, int binaryExponent, double leading, int digits, NumberFormatInfo nfi, char exponentChar)
        {
            var ds = SignificantDigits(magnitude, binaryExponent, leading, digits, out var k).TrimEnd('0');
            if (ds.Length == 0) ds = "0";

            var sb = new StringBuilder(digits + 16);

            if (k < -5 || k >= digits)
            {
                sb.Append(ds[0]);
                if (ds.Length > 1)
                {
                    sb.Append(nfi.NumberDecimalSeparator);
                    sb.Append(ds, 1, ds.Length - 1);
                }

                sb.Append(exponentChar);
                sb.Append(k < 0 ? nfi.NegativeSign : nfi.PositiveSign);
                sb.Append(Math.Abs(k).ToString("00", CultureInfo.InvariantCulture));
            }
            else if (k >= 0)
            {
                if (ds.Length <= k + 1)
                {
                    sb.Append(ds);
                    sb.Append('0', k + 1 - ds.Length);
                }
                else
                {
                    sb.Append(ds, 0, k + 1);
                    sb.Append(nfi.NumberDecimalSeparator);
                    sb.Append(ds, k + 1, ds.Length - k - 1);
                }
            }
            else
            {
                sb.Append('0');
                sb.Append(nfi.NumberDecimalSeparator);
                sb.Append('0', -k - 1);
                sb.Append(ds);
            }

            return sb.ToString();
        }

        private static string FormatScientific(BigInteger magnitude, int binaryExponent, double leading, int precision, NumberFormatInfo nfi, char exponentChar)
        {
            var sb = new StringBuilder(precision + 16);
            int k;

            if (magnitude.IsZero)
            {
                k = 0;
                sb.Append('0');
                if (precision > 0)
                {
                    sb.Append(nfi.NumberDecimalSeparator);
                    sb.Append('0', precision);
                }
            }
            else
            {
                var ds = SignificantDigits(magnitude, binaryExponent, leading, precision + 1, out k);
                sb.Append(ds[0]);
                if (precision > 0)
                {
                    sb.Append(nfi.NumberDecimalSeparator);
                    sb.Append(ds, 1, ds.Length - 1);
                }
            }

            sb.Append(exponentChar);
            sb.Append(k < 0 ? nfi.NegativeSign : nfi.PositiveSign);
            sb.Append(Math.Abs(k).ToString("000", CultureInfo.InvariantCulture));

            return sb.ToString();
        }

        private static string FormatFixed(BigInteger magnitude, int binaryExponent, int fractionDigits, NumberFormatInfo nfi)
        {
            var q = magnitude.IsZero
                ? BigInteger.Zero
                : ScaledRound(magnitude, binaryExponent, fractionDigits);

            var s = q.ToString(CultureInfo.InvariantCulture);
            if (fractionDigits == 0)
                return s;

            if (s.Length <= fractionDigits)
                s = new string('0', fractionDigits + 1 - s.Length) + s;

            return s[..^fractionDigits] + nfi.NumberDecimalSeparator + s[^fractionDigits..];
        }

        /// <summary>
        /// Formats the exact sum of the components.
        /// Supported formats (case selects the exponent character):
        ///  G[n] general with n significant digits (default <paramref name="defaultDigits"/>),
        ///  R    round-trip (<paramref name="roundTripDigits"/> significant digits),
        ///  E[n] scientific with n digits after the point (default 6),
        ///  F[n] fixed point with n digits after the point (default NumberDecimalDigits).
        /// </summary>
        public static string Format(ReadOnlySpan<double> components, string? format, IFormatProvider? provider, int defaultDigits, int roundTripDigits)
        {
            var nfi = NumberFormatInfo.GetInstance(provider);
            var leading = components[0];

            if (double.IsNaN(leading)) return nfi.NaNSymbol;
            if (double.IsPositiveInfinity(leading)) return nfi.PositiveInfinitySymbol;
            if (double.IsNegativeInfinity(leading)) return nfi.NegativeInfinitySymbol;

            var formatChar = 'G';
            var precision = -1;

            if (!string.IsNullOrEmpty(format))
            {
                formatChar = format[0];

                if (format.Length > 1)
                {
                    if (!int.TryParse(format.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out precision) ||
                        precision > 2000)
                        throw new FormatException($"Format specifier '{format}' is invalid.");
                }
            }

            var negative = double.IsNegative(leading);
            GetRational(components, out var numerator, out var exponent);
            var magnitude = BigInteger.Abs(numerator);

            string body;
            switch (formatChar)
            {
                case 'G':
                case 'g':
                {
                    var digits = precision <= 0 ? defaultDigits : precision;
                    body = magnitude.IsZero
                        ? "0"
                        : FormatGeneral(magnitude, exponent, leading, digits, nfi, formatChar == 'g' ? 'e' : 'E');
                    break;
                }

                case 'R':
                case 'r':
                    body = magnitude.IsZero
                        ? "0"
                        : FormatGeneral(magnitude, exponent, leading, roundTripDigits, nfi, formatChar == 'r' ? 'e' : 'E');
                    break;

                case 'E':
                case 'e':
                    body = FormatScientific(magnitude, exponent, leading, precision < 0 ? 6 : precision, nfi, formatChar);
                    break;

                case 'F':
                case 'f':
                    body = FormatFixed(magnitude, exponent, precision < 0 ? nfi.NumberDecimalDigits : precision, nfi);
                    break;

                default:
                    throw new FormatException($"Format specifier '{format}' is not supported (use G, R, E or F).");
            }

            return negative ? nfi.NegativeSign + body : body;
        }

        /// <summary>
        /// Returns the exact decimal expansion of the sum of the components (every binary
        /// fraction has a finite decimal expansion), using '.' as decimal separator.
        /// </summary>
        public static string FormatExact(ReadOnlySpan<double> components)
        {
            var leading = components[0];
            if (double.IsNaN(leading)) return "NaN";
            if (double.IsPositiveInfinity(leading)) return "Infinity";
            if (double.IsNegativeInfinity(leading)) return "-Infinity";

            GetRational(components, out var numerator, out var exponent);
            var sign = double.IsNegative(leading) ? "-" : "";
            var magnitude = BigInteger.Abs(numerator);

            if (exponent >= 0)
                return sign + (magnitude << exponent).ToString(CultureInfo.InvariantCulture);

            // magnitude / 2^n == magnitude * 5^n / 10^n
            var n = -exponent;
            var digits = (magnitude * BigInteger.Pow(5, n)).ToString(CultureInfo.InvariantCulture);

            if (digits.Length <= n)
                digits = new string('0', n + 1 - digits.Length) + digits;

            var integerPart = digits[..^n];
            var fractionPart = digits[^n..].TrimEnd('0');

            return fractionPart.Length == 0
                ? sign + integerPart
                : sign + integerPart + "." + fractionPart;
        }

        #endregion

        #region Exact argument reduction modulo Pi/2

        private const int PiOver2FractionBits = 1400;

        /// <summary>
        /// floor(Pi/2 * 2^1400) in hexadecimal.
        /// </summary>
        private const string PiOver2Hex =
            "1921fb54442d18469898cc51701b839a252049c1114cf98e804177d4c76273644a29410f31c6809bbdf2a33679a748636605" +
            "614dbe4be286e9fc26adadaa3848bc90b6aecc4bcfd8de89885d34c6fdad617feb96de80d6fdbdc70d7f6b5133f4b5d3e482" +
            "2f8963fcc9250cca3d9c8b67b8400f97142c77e0b31b4906c38aba734d22c7f51fa499ebf06caba47b9475b2c38c5e6ac410" +
            "aa5773daa520ee12d2cdace186a9c95793009e2e8d811943042";

        private static readonly BigInteger PiOver2Fixed =
            BigInteger.Parse("0" + PiOver2Hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);

        /// <summary>
        /// Computes r = x - n * (Pi/2) with n the integer nearest to x / (Pi/2), using 1400 fraction
        /// bits of Pi/2. The absolute error of r is below |n| * 2^-1400, so r keeps full multi-double
        /// relative accuracy for every finite double-range argument (the closest a double comes to a
        /// multiple of Pi/2 is about 2^-62). Writes the components of r into dest (the caller
        /// renormalizes) and returns n mod 4.
        /// </summary>
        public static int ReducePiOver2(ReadOnlySpan<double> x, Span<double> dest)
        {
            GetRational(x, out var numerator, out var exponent);

            var shift = exponent + PiOver2FractionBits;
            BigInteger xf;
            if (shift >= 0)
                xf = numerator << shift;
            else if (numerator.Sign < 0)
                xf = -(BigInteger.Negate(numerator) >> -shift);
            else
                xf = numerator >> -shift;

            var q = BigInteger.DivRem(xf, PiOver2Fixed, out var rem);

            if ((BigInteger.Abs(rem) << 1) > PiOver2Fixed)
            {
                if (rem.Sign > 0)
                {
                    q += BigInteger.One;
                    rem -= PiOver2Fixed;
                }
                else
                {
                    q -= BigInteger.One;
                    rem += PiOver2Fixed;
                }
            }

            var quadrant = (int)(q % 4);
            if (quadrant < 0) quadrant += 4;

            ToComponents(BigInteger.Abs(rem), -PiOver2FractionBits, dest);

            if (rem.Sign < 0)
                Negate(dest);

            return quadrant;
        }

        #endregion
    }
}
