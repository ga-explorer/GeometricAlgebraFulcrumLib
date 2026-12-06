using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256
{
    /// <summary>
    /// A double-double floating point number: the unevaluated sum X0 + X1 of two IEEE doubles
    /// with |X1| &lt;= ulp(X0) / 2, giving about 106 bits (31 decimal digits) of precision with
    /// the exponent range of double.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Algorithms follow Hida, Li &amp; Bailey (qd library). Addition and division use the
    /// accurate ("IEEE") variants, so every basic operation has a relative error of a few
    /// units of 2^-106. Full precision is only available while all components stay normal
    /// doubles, i.e. for magnitudes roughly in [2^-968, 2^1023]; tiny results lose low order
    /// bits to subnormal underflow.
    /// </para>
    /// <para>
    /// Parsing and formatting are exact (BigInteger based) and culture invariant by default.
    /// </para>
    /// </remarks>
    public readonly partial struct Float128(double x0, double x1 = 0)
        : IComparable<Float128>,
          IComparable,
          IEquatable<Float128>,
          IConvertible,
          IFormattable,
          IParsable<Float128>,
          IAdditionOperators<Float128, Float128, Float128>,
          ISubtractionOperators<Float128, Float128, Float128>,
          IMultiplyOperators<Float128, Float128, Float128>,
          IDivisionOperators<Float128, Float128, Float128>,
          IModulusOperators<Float128, Float128, Float128>,
          IUnaryNegationOperators<Float128, Float128>,
          IUnaryPlusOperators<Float128, Float128>,
          IIncrementOperators<Float128>,
          IDecrementOperators<Float128>,
          IComparisonOperators<Float128, Float128, bool>,
          IAdditiveIdentity<Float128, Float128>,
          IMultiplicativeIdentity<Float128, Float128>,
          IMinMaxValue<Float128>
    {
        /// <summary>
        /// Number of significant decimal digits used by the default "G" format.
        /// </summary>
        public const int DefaultDigits = 31;

        /// <summary>
        /// Number of significant decimal digits used by the "R" (round-trip) format.
        /// </summary>
        public const int RoundTripDigits = 34;

        internal readonly double X0 = x0;
        internal readonly double X1 = x1;

        /// <summary>
        /// Leading (most significant) component.
        /// </summary>
        public double High => X0;

        /// <summary>
        /// Trailing (least significant) component.
        /// </summary>
        public double Low => X1;

        #region Special values

        public static Float128 Zero => new(0.0);
        public static Float128 One => new(1.0);
        public static Float128 NegativeOne => new(-1.0);
        public static Float128 Two => new(2.0);
        public static Float128 Half => new(0.5);

        public static Float128 NaN => new(double.NaN);
        public static Float128 PositiveInfinity => new(double.PositiveInfinity);
        public static Float128 NegativeInfinity => new(double.NegativeInfinity);

        /// <summary>
        /// Largest finite Float128 value.
        /// </summary>
        public static Float128 MaxValue => new(1.7976931348623157e+308, 9.979201547673598e+291);

        /// <summary>
        /// Most negative finite Float128 value.
        /// </summary>
        public static Float128 MinValue => new(-1.7976931348623157e+308, -9.979201547673598e+291);

        /// <summary>
        /// Relative precision 2^-104 (same convention as the qd library).
        /// </summary>
        public static Float128 Epsilon => new(4.930380657631324e-32);

        /// <summary>
        /// Smallest positive magnitude that still carries the full 106-bit precision (2^-969).
        /// </summary>
        public static Float128 MinNormalFullPrecision => new(2.004168360008973e-292);

        static Float128 IAdditiveIdentity<Float128, Float128>.AdditiveIdentity => Zero;
        static Float128 IMultiplicativeIdentity<Float128, Float128>.MultiplicativeIdentity => One;
        static Float128 IMinMaxValue<Float128>.MaxValue => MaxValue;
        static Float128 IMinMaxValue<Float128>.MinValue => MinValue;

        #endregion

        #region Construction helpers

        /// <summary>
        /// Creates a normalized value from s = a + b, assuming |a| >= |b| (or a == 0).
        /// Propagates infinities and NaN cleanly.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static Float128 FromQuickTwoSum(double a, double b)
        {
            var s = a + b;
            if (!double.IsFinite(s))
                return new Float128(s);

            return new Float128(s, b - (s - a));
        }

        /// <summary>
        /// Creates a normalized Float128 equal to the exact sum hi + lo of two arbitrary doubles.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 FromComponents(double hi, double lo)
        {
            return Float256Utils.TwoSumD(hi, lo);
        }

        /// <summary>
        /// Builds a normalized value from three non-overlapping same-sign components
        /// (as produced by the exact conversions).
        /// </summary>
        internal static Float128 FromThree(double c0, double c1, double c2)
        {
            if (!double.IsFinite(c0))
                return new Float128(c0);

            var (s, e) = Float256Utils.QuickTwoSum(c1, c2);
            var (h, l) = Float256Utils.QuickTwoSum(c0, s);
            return FromQuickTwoSum(h, l + e);
        }

        #endregion

        #region Addition

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 operator +(Float128 left, Float128 right)
        {
            var (s1, s2) = Float256Utils.TwoSum(left.X0, right.X0);
            if (!double.IsFinite(s1))
                return new Float128(s1);

            var (t1, t2) = Float256Utils.TwoSum(left.X1, right.X1);
            s2 += t1;
            (s1, s2) = Float256Utils.QuickTwoSum(s1, s2);
            if (!double.IsFinite(s1))
                return new Float128(s1);

            s2 += t2;
            return FromQuickTwoSum(s1, s2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 operator +(Float128 left, double right)
        {
            var (s1, s2) = Float256Utils.TwoSum(left.X0, right);
            if (!double.IsFinite(s1))
                return new Float128(s1);

            s2 += left.X1;
            return FromQuickTwoSum(s1, s2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 operator +(double left, Float128 right) => right + left;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 operator +(Float128 value) => value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 operator ++(Float128 value) => value + 1.0;

        /// <summary>
        /// Exact sum of two doubles.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 Add(double a, double b) => Float256Utils.TwoSumD(a, b);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float128 Add(double other) => this + other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float128 Add(Float128 other) => this + other;

        /// <summary>
        /// Faster addition satisfying only the weaker (Cray-style) error bound; may lose
        /// accuracy under heavy cancellation.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float128 AddSloppy(Float128 other)
        {
            var (s, e) = Float256Utils.TwoSum(X0, other.X0);
            if (!double.IsFinite(s))
                return new Float128(s);

            return FromQuickTwoSum(s, e + X1 + other.X1);
        }

        #endregion

        #region Subtraction

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 operator -(Float128 value) => new(-value.X0, -value.X1);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 operator -(Float128 left, Float128 right) => left + new Float128(-right.X0, -right.X1);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 operator -(Float128 left, double right) => left + -right;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 operator -(double left, Float128 right) => new Float128(-right.X0, -right.X1) + left;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 operator --(Float128 value) => value - 1.0;

        /// <summary>
        /// Exact difference of two doubles.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 Subtract(double a, double b) => Float256Utils.TwoSumD(a, -b);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float128 Subtract(double other) => this - other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float128 Subtract(Float128 other) => this - other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float128 SubtractSloppy(Float128 other) => AddSloppy(-other);

        #endregion

        #region Multiplication

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 operator *(Float128 left, Float128 right)
        {
            var (p1, p2) = Float256Utils.TwoProd(left.X0, right.X0);
            if (!double.IsFinite(p1))
                return new Float128(p1);

            p2 += left.X0 * right.X1 + left.X1 * right.X0;
            return FromQuickTwoSum(p1, p2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 operator *(Float128 left, double right)
        {
            var (p1, p2) = Float256Utils.TwoProd(left.X0, right);
            if (!double.IsFinite(p1))
                return new Float128(p1);

            p2 += left.X1 * right;
            return FromQuickTwoSum(p1, p2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 operator *(double left, Float128 right) => right * left;

        /// <summary>
        /// Exact product of two doubles.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 Multiply(double a, double b)
        {
            var (p, e) = Float256Utils.TwoProd(a, b);
            return double.IsFinite(p) ? new Float128(p, e) : new Float128(p);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float128 Multiply(double other) => this * other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float128 Multiply(Float128 other) => this * other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float128 MultiplySloppy(Float128 other) => this * other;

        /// <summary>
        /// Multiplies by a power of two p (exact, component-wise).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal Float128 MulPwr2(double p) => new(X0 * p, X1 * p);

        #endregion

        #region Division

        public static Float128 operator /(Float128 left, Float128 right)
        {
            var q1 = left.X0 / right.X0;
            if (!double.IsFinite(q1) || !double.IsFinite(right.X0) || q1 == 0.0)
                return new Float128(q1);

            var r = left - q1 * right;
            var q2 = r.X0 / right.X0;

            r -= q2 * right;
            var q3 = r.X0 / right.X0;

            return FromQuickTwoSum(q1, q2) + q3;
        }

        public static Float128 operator /(Float128 left, double right)
        {
            var q1 = left.X0 / right;
            if (!double.IsFinite(q1) || !double.IsFinite(right) || q1 == 0.0)
                return new Float128(q1);

            var (p1, p2) = Float256Utils.TwoProd(q1, right);
            var (s, e) = Float256Utils.TwoDiff(left.X0, p1);
            e += left.X1;
            e -= p2;

            var q2 = (s + e) / right;
            var (h, l) = Float256Utils.QuickTwoSum(q1, q2);

            // second correction for full accuracy
            var r = left - Multiply(h, right) - l * right;
            return new Float128(h, l) + r.X0 / right;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float128 operator /(double left, Float128 right) => new Float128(left) / right;

        /// <summary>
        /// Quotient of two doubles to double-double accuracy.
        /// </summary>
        public static Float128 Divide(double a, double b) => new Float128(a) / b;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float128 Divide(double other) => this / other;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Float128 Divide(Float128 other) => this / other;

        /// <summary>
        /// Faster division (two correction steps instead of three).
        /// </summary>
        public Float128 DivideSloppy(Float128 other)
        {
            var q1 = X0 / other.X0;
            if (!double.IsFinite(q1) || !double.IsFinite(other.X0) || q1 == 0.0)
                return new Float128(q1);

            var r = this - q1 * other;
            var q2 = r.X0 / other.X0;
            return FromQuickTwoSum(q1, q2);
        }

        /// <summary>
        /// Remainder with the same semantics as the C# % operator on doubles (result has the
        /// sign of the dividend and magnitude less than |right|). Accuracy degrades when
        /// |left / right| is very large because the integer quotient times right is rounded.
        /// </summary>
        public static Float128 operator %(Float128 left, Float128 right)
        {
            if (!double.IsFinite(left.X0) || double.IsNaN(right.X0) || right.X0 == 0.0)
                return NaN;

            if (double.IsInfinity(right.X0) || left.X0 == 0.0)
                return left;

            var n = Truncate(left / right);
            var r = left - n * right;
            var b = Abs(right);

            if (left.X0 > 0)
            {
                if (r.X0 < 0) r += b;
                else if (r >= b) r -= b;
            }
            else
            {
                if (r.X0 > 0) r -= b;
                else if (-r >= b) r += b;
            }

            return r;
        }

        #endregion

        #region Classification

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNaN() => double.IsNaN(X0) | double.IsNaN(X1);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsInfinity() => double.IsInfinity(X0);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsFinite() => double.IsFinite(X0) & double.IsFinite(X1);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsPositiveInfinity() => double.IsPositiveInfinity(X0);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNegativeInfinity() => double.IsNegativeInfinity(X0);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsZero() => X0 == 0.0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsOne() => X0 == 1.0 && X1 == 0.0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsPositive() => X0 > 0.0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNegative() => X0 < 0.0;

        /// <summary>
        /// True if the value is a finite integer.
        /// </summary>
        public bool IsInteger() => IsFinite() && Floor(this) == this;

        #endregion

        #region Conversions

        // To Float128

        public static explicit operator Float128(Float256 value)
        {
            if (!double.IsFinite(value.X0))
                return new Float128(value.X0);

            return FromQuickTwoSum(value.X0, value.X1 + (value.X2 + value.X3));
        }

        /// <summary>
        /// Exact conversion from decimal (rounded to the nearest Float128).
        /// </summary>
        public static explicit operator Float128(decimal value)
        {
            Span<double> c = stackalloc double[3];
            MultiDoubleExact.FromDecimal(value, c);
            return FromThree(c[0], c[1], c[2]);
        }

        public static explicit operator Float128(BigInteger value)
        {
            Span<double> c = stackalloc double[3];
            MultiDoubleExact.FromBigInteger(value, c);
            return FromThree(c[0], c[1], c[2]);
        }

        public static implicit operator Float128(double value) => new(value);

        public static implicit operator Float128(float value) => new(value);

        /// <summary>
        /// Exact conversion (all 64 bits are kept).
        /// </summary>
        public static implicit operator Float128(ulong value)
        {
            var hi = (double)(value >> 32) * 4294967296.0;
            var lo = (double)(value & 0xFFFFFFFFUL);
            return Float256Utils.TwoSumD(hi, lo);
        }

        /// <summary>
        /// Exact conversion (all 64 bits are kept).
        /// </summary>
        public static implicit operator Float128(long value)
        {
            var hi = (double)(value >> 32) * 4294967296.0;
            var lo = (double)(value & 0xFFFFFFFFL);
            return Float256Utils.TwoSumD(hi, lo);
        }

        public static implicit operator Float128(uint value) => new(value);

        public static implicit operator Float128(int value) => new(value);

        public static implicit operator Float128(short value) => new(value);

        public static implicit operator Float128(ushort value) => new(value);

        public static implicit operator Float128(byte value) => new(value);

        public static implicit operator Float128(sbyte value) => new(value);

        public static implicit operator Float128(char value) => new(value);

        // From Float128

        /// <summary>
        /// Nearest decimal (ties to even). Throws OverflowException when out of range.
        /// </summary>
        public static explicit operator decimal(Float128 value)
        {
            Span<double> c = stackalloc double[] { value.X0, value.X1 };
            return MultiDoubleExact.ToDecimal(c);
        }

        /// <summary>
        /// Integer part (truncation toward zero). Throws OverflowException for NaN / Infinity.
        /// </summary>
        public static explicit operator BigInteger(Float128 value)
        {
            Span<double> c = stackalloc double[] { value.X0, value.X1 };
            return MultiDoubleExact.ToBigInteger(c);
        }

        /// <summary>
        /// Correctly rounded (to nearest, ties to even) double.
        /// </summary>
        public static explicit operator double(Float128 value) => Float256Utils.RoundToDouble(value.X0, value.X1);

        /// <summary>
        /// Correctly rounded (to nearest, ties to even) float, free of double-rounding errors.
        /// </summary>
        public static explicit operator float(Float128 value)
        {
            var d = Float256Utils.RoundToDouble(value.X0, value.X1);
            return Float256Utils.RoundToSingle(d, (value - d).X0);
        }

        /// <summary>
        /// Truncates toward zero and saturates to the long range (NaN gives 0).
        /// </summary>
        public static explicit operator long(Float128 value) => ToInt64Saturating(value);

        /// <summary>
        /// Truncates toward zero and saturates to the ulong range (NaN gives 0).
        /// </summary>
        public static explicit operator ulong(Float128 value) => ToUInt64Saturating(value);

        public static explicit operator uint(Float128 value) => (uint)Math.Min(ToUInt64Saturating(value), uint.MaxValue);

        public static explicit operator int(Float128 value) => (int)Math.Clamp(ToInt64Saturating(value), int.MinValue, int.MaxValue);

        public static explicit operator short(Float128 value) => (short)Math.Clamp(ToInt64Saturating(value), short.MinValue, short.MaxValue);

        public static explicit operator ushort(Float128 value) => (ushort)Math.Min(ToUInt64Saturating(value), ushort.MaxValue);

        public static explicit operator byte(Float128 value) => (byte)Math.Min(ToUInt64Saturating(value), byte.MaxValue);

        public static explicit operator sbyte(Float128 value) => (sbyte)Math.Clamp(ToInt64Saturating(value), sbyte.MinValue, sbyte.MaxValue);

        public static explicit operator char(Float128 value) => (char)Math.Min(ToUInt64Saturating(value), char.MaxValue);

        private const double TwoPow63 = 9223372036854775808.0;
        private const double TwoPow64 = 18446744073709551616.0;

        private static long ToInt64Saturating(Float128 value)
        {
            if (value.IsNaN())
                return 0;

            var t = Truncate(value);

            if (t.X0 >= TwoPow63)
            {
                // 2^63 + (negative X1) is still representable
                if (t.X0 > TwoPow63 || t.X1 >= 0)
                    return long.MaxValue;

                return long.MaxValue + ((long)t.X1 + 1);
            }

            if (t.X0 < -TwoPow63 || (t.X0 == -TwoPow63 && t.X1 < 0))
                return long.MinValue;

            return (long)t.X0 + (long)t.X1;
        }

        private static ulong ToUInt64Saturating(Float128 value)
        {
            if (value.IsNaN())
                return 0;

            var t = Truncate(value);

            if (t.X0 <= 0)
                return 0;

            if (t.X0 >= TwoPow64)
            {
                if (t.X0 > TwoPow64 || t.X1 >= 0)
                    return ulong.MaxValue;

                return unchecked((ulong)(long)t.X1); // 2^64 + X1 modulo 2^64
            }

            if (t.X0 >= TwoPow63)
                return unchecked((ulong)t.X0 + (ulong)(long)t.X1);

            return (ulong)((long)t.X0 + (long)t.X1);
        }

        TypeCode IConvertible.GetTypeCode() => TypeCode.Object;

        bool IConvertible.ToBoolean(IFormatProvider? provider) => !IsZero();

        byte IConvertible.ToByte(IFormatProvider? provider) => (byte)this;

        char IConvertible.ToChar(IFormatProvider? provider) => (char)this;

        DateTime IConvertible.ToDateTime(IFormatProvider? provider)
            => throw new InvalidCastException("Cannot cast Float128 to DateTime");

        decimal IConvertible.ToDecimal(IFormatProvider? provider) => (decimal)this;

        double IConvertible.ToDouble(IFormatProvider? provider) => (double)this;

        short IConvertible.ToInt16(IFormatProvider? provider) => (short)this;

        int IConvertible.ToInt32(IFormatProvider? provider) => (int)this;

        long IConvertible.ToInt64(IFormatProvider? provider) => (long)this;

        sbyte IConvertible.ToSByte(IFormatProvider? provider) => (sbyte)this;

        float IConvertible.ToSingle(IFormatProvider? provider) => (float)this;

        string IConvertible.ToString(IFormatProvider? provider) => ToString(provider);

        object IConvertible.ToType(Type conversionType, IFormatProvider? provider)
        {
            if (conversionType == typeof(Float128) || conversionType == typeof(object))
                return this;

            if (conversionType == typeof(Float256))
                return (Float256)this;

            if (conversionType == typeof(BigInteger))
                return (BigInteger)this;

            var typeCode = Type.GetTypeCode(conversionType);
            if (typeCode != TypeCode.Object)
                return Convert.ChangeType(this, typeCode, provider);

            throw new InvalidCastException($"Converting type \"{typeof(Float128)}\" to type \"{conversionType.Name}\" is not supported.");
        }

        ushort IConvertible.ToUInt16(IFormatProvider? provider) => (ushort)this;

        uint IConvertible.ToUInt32(IFormatProvider? provider) => (uint)this;

        ulong IConvertible.ToUInt64(IFormatProvider? provider) => (ulong)this;

        #endregion

        #region Relational operators

        // IEEE semantics: any comparison involving NaN is false (except !=).

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(Float128 left, Float128 right)
            => left.X0 == right.X0 && left.X1 == right.X1;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(Float128 left, Float128 right) => !(left == right);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator <(Float128 left, Float128 right)
            => left.X0 < right.X0 || (left.X0 == right.X0 && left.X1 < right.X1);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator >(Float128 left, Float128 right)
            => left.X0 > right.X0 || (left.X0 == right.X0 && left.X1 > right.X1);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator <=(Float128 left, Float128 right)
            => left.X0 < right.X0 || (left.X0 == right.X0 && left.X1 <= right.X1);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator >=(Float128 left, Float128 right)
            => left.X0 > right.X0 || (left.X0 == right.X0 && left.X1 >= right.X1);

        /// <summary>
        /// Total ordering (NaN sorts first, like double.CompareTo).
        /// </summary>
        public int CompareTo(Float128 other)
        {
            var cmp = X0.CompareTo(other.X0);
            return cmp != 0 ? cmp : X1.CompareTo(other.X1);
        }

        public int CompareTo(object? obj)
        {
            if (obj is null)
                return 1;

            return obj is Float128 other
                ? CompareTo(other)
                : throw new ArgumentException($"Object must be of type {nameof(Float128)}");
        }

        /// <summary>
        /// Component-wise equality where NaN equals NaN (like double.Equals), suitable for hashing.
        /// </summary>
        public bool Equals(Float128 other) => X0.Equals(other.X0) && X1.Equals(other.X1);

        public override bool Equals(object? obj) => obj is Float128 other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(X0, X1);

        #endregion

        #region Parsing and printing

        /// <summary>
        /// Parses a decimal string exactly (culture invariant).
        /// </summary>
        public static Float128 Parse(string s) => Parse(s, CultureInfo.InvariantCulture);

        public static Float128 Parse(string s, IFormatProvider? provider)
        {
            ArgumentNullException.ThrowIfNull(s);

            if (TryParse(s.AsSpan(), provider, out var value))
                return value;

            throw new FormatException($"The input string '{s}' was not in a correct format.");
        }

        public static bool TryParse([NotNullWhen(true)] string? s, out Float128 value)
            => TryParse(s, CultureInfo.InvariantCulture, out value);

        public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Float128 result)
        {
            if (s is null)
            {
                result = Zero;
                return false;
            }

            return TryParse(s.AsSpan(), provider, out result);
        }

        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Float128 result)
        {
            Span<double> c = stackalloc double[3];

            if (!MultiDoubleExact.TryParse(s, provider, c))
            {
                result = Zero;
                return false;
            }

            result = FromThree(c[0], c[1], c[2]);
            return true;
        }

        /// <summary>
        /// Formats with 31 significant digits ("G"), culture invariant.
        /// </summary>
        public override string ToString() => ToString("G", CultureInfo.InvariantCulture);

        public string ToString(IFormatProvider? provider) => ToString("G", provider);

        public string ToString(string? format) => ToString(format, CultureInfo.InvariantCulture);

        /// <summary>
        /// Exact decimal formatting. Formats: G[n] (default 31 digits), R (34 digits),
        /// E[n] (scientific), F[n] (fixed point).
        /// </summary>
        public string ToString(string? format, IFormatProvider? formatProvider)
        {
            Span<double> c = stackalloc double[] { X0, X1 };
            return MultiDoubleExact.Format(c, format, formatProvider, DefaultDigits, RoundTripDigits);
        }

        /// <summary>
        /// The exact decimal expansion of the stored binary value (may be hundreds of digits).
        /// </summary>
        public string ToExactString()
        {
            Span<double> c = stackalloc double[] { X0, X1 };
            return MultiDoubleExact.FormatExact(c);
        }

        #endregion

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Deconstruct(out double high, out double low)
        {
            high = X0;
            low = X1;
        }

        internal double this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                return index switch
                {
                    0 => X0,
                    1 => X1,
                    _ => throw new IndexOutOfRangeException()
                };
            }
        }
    }
}
