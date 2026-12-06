using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;

namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Fixed128
{
    /// <summary>
    /// Represents a 128-bit signed fixed-point number with a 64-bit fractional part.
    /// Range: approx +/- 9.22e18, Precision: 2^-64 (approx 5.42e-20)
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct Fixed128 :
        IComparable<Fixed128>,
        ISignedNumber<Fixed128>
    {
        private readonly Int128 _bits;

        internal Int128 Bits => _bits;

        // Scaling factor: 2^64. 
        // Shifting an Int128 left by 64 bits converts it to our fixed-point representation.
        private const int FractionalBits = 64;
        private static Int128 Scaler { get; } = Int128.One << FractionalBits;

        internal static decimal DecimalScaler => (decimal)Scaler;

        public static int Radix => 2;
        public static Fixed128 Zero { get; } = new Fixed128(0);
        public static Fixed128 One { get; } = new Fixed128(Scaler);

        public static Fixed128 Two { get; } = (Fixed128)2;

        public static Fixed128 MinValue { get; } = new Fixed128(Int128.MinValue);
        public static Fixed128 MaxValue { get; } = new Fixed128(Int128.MaxValue);
        
        public static Fixed128 Pi { get; } = new Fixed128((Int128)(3.1415926535897932384626433832795028841971693993751m * (decimal)Scaler));

        public static Fixed128 Tau { get; } = Two * Pi;

        public static Fixed128 E  { get; } = new Fixed128((Int128)(2.71828182845904523536028747135266249775724709369995m * (decimal)Scaler));

        internal Fixed128(Int128 bits) => _bits = bits;

        // --- Conversions ---

        public static implicit operator Fixed128(Int128 value) => new Fixed128(value << FractionalBits);
        public static explicit operator decimal(Fixed128 value) => (decimal)(BigInteger)value._bits / (decimal)(BigInteger)Scaler;


        // ===============================
        // Explicit Casts: Integer <-> Fixed128
        // ===============================

        // --- From integer types to Fixed128 ---
        public static explicit operator Fixed128(sbyte value) => new Fixed128((Int128)value << FractionalBits);
        public static explicit operator Fixed128(byte value) => new Fixed128((Int128)value << FractionalBits);
        public static explicit operator Fixed128(short value) => new Fixed128((Int128)value << FractionalBits);
        public static explicit operator Fixed128(ushort value) => new Fixed128((Int128)value << FractionalBits);
        public static explicit operator Fixed128(int value) => new Fixed128((Int128)value << FractionalBits);
        public static explicit operator Fixed128(uint value) => new Fixed128((Int128)value << FractionalBits);
        public static explicit operator Fixed128(long value) => new Fixed128((Int128)value << FractionalBits);
        public static explicit operator Fixed128(ulong value) => new Fixed128((Int128)value << FractionalBits);
        public static explicit operator Fixed128(nint value) => new Fixed128((Int128)value << FractionalBits);
        public static explicit operator Fixed128(nuint value) => new Fixed128((Int128)value << FractionalBits);

        // --- To integer types from Fixed128 ---
        public static explicit operator sbyte(Fixed128 value) => (sbyte)(value._bits >> FractionalBits);
        public static explicit operator byte(Fixed128 value) => (byte)(value._bits >> FractionalBits);
        public static explicit operator short(Fixed128 value) => (short)(value._bits >> FractionalBits);
        public static explicit operator ushort(Fixed128 value) => (ushort)(value._bits >> FractionalBits);
        public static explicit operator int(Fixed128 value) => (int)(value._bits >> FractionalBits);
        public static explicit operator uint(Fixed128 value) => (uint)(value._bits >> FractionalBits);
        public static explicit operator long(Fixed128 value) => (long)(value._bits >> FractionalBits);
        public static explicit operator ulong(Fixed128 value) => (ulong)(value._bits >> FractionalBits);
        public static explicit operator nint(Fixed128 value) => (nint)(value._bits >> FractionalBits);
        public static explicit operator nuint(Fixed128 value) => (nuint)(value._bits >> FractionalBits);

        // ===============================
        // Floating Point <-> Fixed128
        // ===============================

        public static explicit operator Fixed128(float value)
        {
            return new Fixed128((Int128)(value * (float)(double)(BigInteger)Scaler));
        }

        public static explicit operator Fixed128(double value)
        {
            return new Fixed128((Int128)(value * (double)(BigInteger)Scaler));
        }

        public static explicit operator float(Fixed128 value)
        {
            return (float)((double)(BigInteger)value._bits / (double)(BigInteger)Scaler);
        }

        public static explicit operator double(Fixed128 value)
        {
            return (double)((BigInteger)value._bits / (BigInteger)Scaler);
        }



        // --- Arithmetic (Using Int256 for Intermediate Precision) ---

        public static Fixed128 operator +(Fixed128 left, Fixed128 right) => new Fixed128(left._bits + right._bits);
        public static Fixed128 operator -(Fixed128 left, Fixed128 right) => new Fixed128(left._bits - right._bits);
        public static Fixed128 operator -(Fixed128 value) => new Fixed128(-value._bits);

        /// <summary>
        /// Fixed-point multiplication: (a * b) / 2^64
        /// </summary>
        public static Fixed128 operator *(Fixed128 left, Fixed128 right)
        {
            // 1. Promote to 256-bit to prevent overflow during intermediate multiplication
            Int256 l = left._bits;
            Int256 r = right._bits;

            Int256 intermediate = l * r;

            // 2. Scale back down by shifting right 64 bits
            // This maintains the fixed-point position
            return new Fixed128((Int128)(intermediate >> FractionalBits));
        }

        /// <summary>
        /// Fixed-point division: (a * 2^64) / b
        /// </summary>
        public static Fixed128 operator /(Fixed128 left, Fixed128 right)
        {
            if (right.Equals(Zero)) throw new DivideByZeroException();

            // 1. Promote numerator to 256-bit and scale up by 2^64
            Int256 numerator = (Int256)left._bits << FractionalBits;
            Int256 denominator = (Int256)right._bits;

            // 2. Perform division and cast back to 128-bit
            return new Fixed128((Int128)(numerator / denominator));
        }

        /// <summary>
        /// Fixed-point remainder operator.
        /// Semantics match C# double: a % b = a - truncate(a / b) * b
        /// </summary>
        public static Fixed128 operator %(Fixed128 left, Fixed128 right)
        {
            //if (right.Equals(Zero))
            //    throw new DivideByZeroException();

            //// Truncating division (already defined correctly)
            //Fixed128 quotient = left / right;

            //// remainder = a - q*b
            //return left - quotient * right;

            if (right.Equals(Zero))
                throw new DivideByZeroException();

            // q = truncate((a * 2^64) / b) >> 64
            Int256 scaledNumerator = (Int256)left._bits << FractionalBits;
            Int256 qBits = scaledNumerator / right._bits;

            // remainderBits = aBits - qBits * bBits >> 64
            Int256 product = qBits * right._bits;
            Int128 remainderBits = left._bits - (Int128)(product >> FractionalBits);

            return new Fixed128(remainderBits);
        }

        // --- Comparison ---

        public bool Equals(Fixed128 other) => _bits == other._bits;
        public int CompareTo(Fixed128 other) => _bits.CompareTo(other._bits);
        public static Fixed128 operator +(Fixed128 value)
        {
            return value;
        }

        //public override bool Equals(object? obj) => obj is Fixed128 other && Equals(other);
        public override int GetHashCode() => _bits.GetHashCode();

        //public static bool operator ==(Fixed128 left, Fixed128 right) => left.Equals(right);
        //public static bool operator !=(Fixed128 left, Fixed128 right) => !left.Equals(right);
        public static bool operator <(Fixed128 left, Fixed128 right) => left._bits < right._bits;
        public static bool operator >(Fixed128 left, Fixed128 right) => left._bits > right._bits;

        // --- Formatting & Parsing ---

        public override string ToString() => ((decimal)this).ToString(CultureInfo.CurrentCulture);
        public string ToString(string? format, IFormatProvider? formatProvider) => ((decimal)this).ToString(format, formatProvider);

        public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
            => ((decimal)this).TryFormat(destination, out charsWritten, format, provider);

        // --- Interface Implementations ---

        public static Fixed128 Abs(Fixed128 value) => new Fixed128(value._bits < 0 ? -value._bits : value._bits);
        public static bool IsNegative(Fixed128 value) => value._bits < 0;
        public static bool IsNegativeInfinity(Fixed128 value)
        {
            return false;
        }

        public static bool IsPositive(Fixed128 value) => value._bits >= 0;
        public static bool IsPositiveInfinity(Fixed128 value)
        {
            return false;
        }

        public static bool IsEvenInteger(Fixed128 value) => (value._bits >> FractionalBits & 1) == 0 && (value._bits & (Scaler - 1)) == 0;

        // Static Numbers Methods
        static Fixed128 INumberBase<Fixed128>.One => One;
        static Fixed128 INumberBase<Fixed128>.Zero => Zero;
        static Fixed128 ISignedNumber<Fixed128>.NegativeOne => new Fixed128(-Scaler);

        // Required Boilerplate for INumber
        public static Fixed128 Parse(string s, NumberStyles style, IFormatProvider? provider) => (Fixed128)decimal.Parse(s, style, provider);
        public static bool TryParse([NotNullWhen(true)] string? s, NumberStyles style, IFormatProvider? provider, out Fixed128 result)
        {
            if (decimal.TryParse(s, style, provider, out decimal dec)) { result = (Fixed128)dec; return true; }
            result = default; return false;
        }

        // Mapping to Decimal for complexity
        public static explicit operator Fixed128(decimal value) => new Fixed128((Int128)(value * (decimal)Scaler));

        // Stub implementations for complex/infinity/etc.
        public static bool IsCanonical(Fixed128 value) => true;
        public static bool IsComplexNumber(Fixed128 value) => false;
        public static bool IsFinite(Fixed128 value) => true;
        public static bool IsImaginaryNumber(Fixed128 value) => false;
        public static bool IsInfinity(Fixed128 value) => false;
        public static bool IsInteger(Fixed128 value) => (value._bits & (Scaler - 1)) == 0;
        public static bool IsNaN(Fixed128 value) => false;
        public static bool IsNormal(Fixed128 value) => value != Zero;
        public static bool IsRealNumber(Fixed128 value) => true;
        public static bool IsSubnormal(Fixed128 value) => false;

        public static Fixed128 MaxMagnitude(Fixed128 x, Fixed128 y) => Abs(x) > Abs(y) ? x : y;

        public static Fixed128 MinMagnitude(Fixed128 x, Fixed128 y) => Abs(x) < Abs(y) ? x : y;

        // Generic conversion stubs (simplified for brevity)

        public static Fixed128 Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider) => (Fixed128)decimal.Parse(s, style, provider);
        public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out Fixed128 result) => throw new NotImplementedException();
        public static Fixed128 Parse(string s, IFormatProvider? provider) => throw new NotImplementedException();
        public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Fixed128 result) => throw new NotImplementedException();
        public static Fixed128 Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => throw new NotImplementedException();
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Fixed128 result) => throw new NotImplementedException();

        public static Fixed128 operator --(Fixed128 value) => new Fixed128(value._bits - Scaler);
        public static Fixed128 operator ++(Fixed128 value) => new Fixed128(value._bits + Scaler);
        public static Fixed128 AdditiveIdentity => default;
        public static Fixed128 MultiplicativeIdentity => One;











        public static bool IsZero(Fixed128 value) => value._bits == 0;

        public static bool IsOddInteger(Fixed128 value)
        {
            // Odd integer if fractional part == 0 and integer part's LSB is 1
            return (value._bits & (Scaler - 1)) == 0 && ((value._bits >> FractionalBits) & 1) == 1;
        }

        public static Fixed128 MaxMagnitudeNumber(Fixed128 x, Fixed128 y)
        {
            // Since we have no NaN, identical to MaxMagnitude
            return Abs(x) > Abs(y) ? x : y;
        }

        public static Fixed128 MinMagnitudeNumber(Fixed128 x, Fixed128 y)
        {
            return Abs(x) < Abs(y) ? x : y;
        }

        // Generic conversion methods (checked/saturating/truncating)
        public static bool TryConvertFromChecked<TOther>(TOther value, out Fixed128 result)
            where TOther : INumberBase<TOther>
        {
            try
            {
                if (value is Int128 i128)
                {
                    result = new Fixed128(i128 << FractionalBits);
                    return true;
                }
                if (value is long l)
                {
                    result = new Fixed128((Int128)l << FractionalBits);
                    return true;
                }
                if (value is double d)
                {
                    result = (Fixed128)(decimal)d;
                    return true;
                }
                if (value is decimal dec)
                {
                    result = (Fixed128)dec;
                    return true;
                }
            }
            catch
            {
                // Checked overflow
            }

            result = default;
            return false;
        }

        public static bool TryConvertFromSaturating<TOther>(TOther value, out Fixed128 result)
            where TOther : INumberBase<TOther>
        {
            if (TryConvertFromChecked(value, out result))
                return true;

            // On failure, saturate to range
            result = IsNegative(result) ? MinValue : MaxValue;
            return true;
        }

        public static bool TryConvertFromTruncating<TOther>(TOther value, out Fixed128 result)
            where TOther : INumberBase<TOther>
        {
            // Just attempt normal conversion
            return TryConvertFromChecked(value, out result);
        }

        public static bool TryConvertToChecked<TOther>(Fixed128 value, out TOther result)
            where TOther : INumberBase<TOther>
        {
            try
            {
                if (typeof(TOther) == typeof(Int128))
                {
                    result = (TOther)(object)(value._bits >> FractionalBits);
                    return true;
                }
                if (typeof(TOther) == typeof(long))
                {
                    result = (TOther)(object)(long)(value._bits >> FractionalBits);
                    return true;
                }
                if (typeof(TOther) == typeof(double))
                {
                    result = (TOther)(object)(double)value;
                    return true;
                }
                if (typeof(TOther) == typeof(decimal))
                {
                    result = (TOther)(object)(decimal)value;
                    return true;
                }
            }
            catch
            {
                // Checked overflow
            }

            result = default!;
            return false;
        }

        public static bool TryConvertToSaturating<TOther>(Fixed128 value, out TOther result)
            where TOther : INumberBase<TOther>
        {
            if (TryConvertToChecked(value, out result))
                return true;

            if (typeof(TOther) == typeof(Int128))
                result = (TOther)(object)(IsNegative(value) ? Int128.MinValue : Int128.MaxValue);
            else if (typeof(TOther) == typeof(long))
                result = (TOther)(object)(IsNegative(value) ? long.MinValue : long.MaxValue);
            else
                result = default!;

            return true;
        }

        public static bool TryConvertToTruncating<TOther>(Fixed128 value, out TOther result)
            where TOther : INumberBase<TOther>
        {
            return TryConvertToChecked(value, out result);
        }


        public static Fixed128 ModEuclidean(Fixed128 a, Fixed128 b)
        {
            Fixed128 r = a % b;
            if (r < Zero)
                r += Abs(b);
            return r;
        }

    }
}