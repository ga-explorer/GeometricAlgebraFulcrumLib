using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;

namespace GeometricAlgebraFulcrumLib.Algebra.Scalars
{
    /// <summary>Represents a 256-bit signed integer.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct Int256 : 
        IComparable<Int256>, 
        ISignedNumber<Int256>
    {
        // We use Int128 for the upper half to handle the sign bit naturally.
        // We use UInt128 for the lower half to treat it as raw bits.
        private readonly Int128 _upper;
        private readonly UInt128 _lower;

        public Int128 Upper => _upper;

        public UInt128 Lower => _lower;

        public static int Radix => 2;
        public static Int256 Zero => default;
        
        public static Int256 One => new Int256(Int128.Zero, UInt128.One);
        public static Int256 MinValue => new Int256(Int128.MinValue, UInt128.MinValue);
        public static Int256 MaxValue => new Int256(Int128.MaxValue, UInt128.MaxValue);
        
        public static Int256 AdditiveIdentity => default;

        public static Int256 MultiplicativeIdentity => One;

        public static Int256 NegativeOne => -One;

        /// <summary>
        /// Initializes a new instance of the <see cref="Int256" /> struct.
        /// </summary>
        public Int256(Int128 upper, UInt128 lower)
        {
            _upper = upper;
            _lower = lower;
        }

        // Implicit conversions from smaller types are safe
        public static implicit operator Int256(Int128 value) => new Int256(value < 0 ? -1 : 0, (UInt128)value);

        // --- Comparison ---

        public int CompareTo(Int256 other)
        {
            int cmp = _upper.CompareTo(other._upper);
            if (cmp != 0) return cmp;
            return _lower.CompareTo(other._lower);
        }

        public bool Equals(Int256 other) => _upper == other._upper && _lower == other._lower;
        
        public static Int256 operator +(Int256 value)
        {
            return value;
        }

        //public override bool Equals(object? obj) => obj is Int256 other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(_upper, _lower);

        //public static bool operator ==(Int256 left, Int256 right) => left.Equals(right);
        //public static bool operator !=(Int256 left, Int256 right) => !left.Equals(right);
        public static bool operator <(Int256 left, Int256 right) => left.CompareTo(right) < 0;
        public static bool operator >(Int256 left, Int256 right) => left.CompareTo(right) > 0;
        public static bool operator <=(Int256 left, Int256 right) => left.CompareTo(right) <= 0;
        public static bool operator >=(Int256 left, Int256 right) => left.CompareTo(right) >= 0;

        // --- Arithmetic ---

        /// <summary>
        /// Unchecked Addition.
        /// </summary>
        public static Int256 operator +(Int256 left, Int256 right)
        {
            // Add lower halves
            UInt128 lowerSum = left._lower + right._lower;

            // Determine Carry: If the sum is smaller than one of the operands, we wrapped around.
            Int128 carry = lowerSum < left._lower ? 1 : 0;

            // Add upper halves plus carry
            Int128 upperSum = left._upper + right._upper + carry;

            return new Int256(upperSum, lowerSum);
        }

        /// <summary>
        /// Unchecked Subtraction.
        /// </summary>
        public static Int256 operator -(Int256 left, Int256 right)
        {
            // Subtract lower halves
            UInt128 lowerDiff = left._lower - right._lower;

            // Determine Borrow: If the result is larger than the minuend (left), we wrapped around.
            Int128 borrow = left._lower < right._lower ? 1 : 0;

            // Subtract upper halves minus borrow
            Int128 upperDiff = left._upper - right._upper - borrow;

            return new Int256(upperDiff, lowerDiff);
        }

        /// <summary>
        /// Negation (Two's Complement).
        /// </summary>
        public static Int256 operator -(Int256 value)
        {
            // ~x + 1
            // Invert lower, add 1. If overflowed, carry to upper.
            UInt128 lower = ~value._lower + 1;
            Int128 carry = lower == 0 ? 1 : 0; // If lower became 0, we wrapped completely.
            
            // Invert upper, add carry
            Int128 upper = ~value._upper + carry;
            
            return new Int256(upper, lower);
        }

        /// <summary>
        /// Unchecked Multiplication.
        /// </summary>
        public static Int256 operator *(Int256 left, Int256 right)
        {
            // Decomposition:
            // L = L_h * 2^128 + L_l
            // R = R_h * 2^128 + R_l
            // Result = (L_h * R_l + L_l * R_h) * 2^128 + (L_l * R_l)
            // (Higher terms like L_h * R_h * 2^256 overflow and are ignored)

            // 1. Cross multiplication for the upper 128 bits
            // We just need the lower 128 bits of these results because they are shifted left by 128
            Int128 upperFromCross = left._upper * (Int128)right._lower + (Int128)left._lower * right._upper;

            // 2. Full multiplication of the lower halves (128 x 128 -> 256)
            // We need a helper to get the "high" 128 bits of a UInt128 multiplication.
            BigMul128(left._lower, right._lower, out var lowerLow, out var lowerHigh);

            // 3. Combine
            return new Int256(upperFromCross + (Int128)lowerHigh, lowerLow);
        }

        /// <summary>
        /// Helper to multiply two UInt128s and get the 256-bit result split into two UInt128s.
        /// </summary>
        private static void BigMul128(UInt128 a, UInt128 b, out UInt128 low, out UInt128 high)
        {
            // Accessing internal ulongs of UInt128 requires breaking it down.
            // UInt128 = (High64 << 64) | Low64
            ulong al = (ulong)a;
            ulong ah = (ulong)(a >> 64);
            ulong bl = (ulong)b;
            ulong bh = (ulong)(b >> 64);

            // 1. Multiply low parts
            UInt128 p0 = (UInt128)al * bl;
            
            // 2. Multiply cross terms
            UInt128 p1 = (UInt128)al * bh;
            UInt128 p2 = (UInt128)ah * bl;

            // 3. Multiply high parts
            UInt128 p3 = (UInt128)ah * bh;

            // Accumulate
            // Result = p3<<128 + (p1 + p2)<<64 + p0
            
            low = p0;
            high = p3;

            // Add p1 to the middle
            // We need to add p1 << 64 to {high, low}
            UInt128 p1Shifted = p1 << 64;
            low += p1Shifted;
            // Detect carry from low
            if (low < p1Shifted) high++;
            // Add the high part of p1
            high += p1 >> 64;

            // Add p2 to the middle
            UInt128 p2Shifted = p2 << 64;
            low += p2Shifted;
            if (low < p2Shifted) high++;
            high += p2 >> 64;
        }

        // --- Bitwise Operations ---

        public static Int256 operator &(Int256 left, Int256 right) => new(left._upper & right._upper, left._lower & right._lower);
        public static Int256 operator |(Int256 left, Int256 right) => new(left._upper | right._upper, left._lower | right._lower);
        public static Int256 operator ^(Int256 left, Int256 right) => new(left._upper ^ right._upper, left._lower ^ right._lower);
        public static Int256 operator ~(Int256 value) => new(~value._upper, ~value._lower);

        public static Int256 operator <<(Int256 value, int shiftAmount)
        {
            shiftAmount &= 0xFF; // Mod 256
            if (shiftAmount == 0) return value;

            if (shiftAmount < 128)
            {
                // Shift left: Lower bits move to Upper
                Int128 newUpper = value._upper << shiftAmount | (Int128)(value._lower >> 128 - shiftAmount);
                UInt128 newLower = value._lower << shiftAmount;
                return new Int256(newUpper, newLower);
            }
            else
            {
                // Shift is >= 128, so Lower is completely cleared
                Int128 newUpper = (Int128)value._lower << shiftAmount - 128;
                return new Int256(newUpper, 0);
            }
        }

        public static Int256 operator >>(Int256 value, int shiftAmount)
        {
            shiftAmount &= 0xFF; // Mod 256
            if (shiftAmount == 0) return value;

            if (shiftAmount < 128)
            {
                // Shift right: Upper bits move to Lower
                UInt128 newLower = value._lower >> shiftAmount | (UInt128)value._upper << 128 - shiftAmount;
                Int128 newUpper = value._upper >> shiftAmount; // Arithmetic shift (preserves sign)
                return new Int256(newUpper, newLower);
            }
            else
            {
                // Shift is >= 128, so Lower is overwritten by Upper, Upper becomes sign extension
                UInt128 newLower = (UInt128)(value._upper >> shiftAmount - 128);
                Int128 newUpper = value._upper < 0 ? -1 : 0;
                return new Int256(newUpper, newLower);
            }
        }
        
        // --- Conversion / Formatting ---

        // For Division and Formatting, we fallback to BigInteger for simplicity and robustness
        // Writing a custom 256-bit divider is complex and error-prone in a snippet.
        
        public static Int256 operator /(Int256 left, Int256 right)
        {
            if (right == Zero) throw new DivideByZeroException();
            return (Int256)((BigInteger)left / (BigInteger)right);
        }

        // --- Explicit Casts from Standard Numeric Types ---

        public static explicit operator Int256(sbyte value)
            => new Int256(value < 0 ? -1 : 0, (UInt128)(Int128)value);

        public static explicit operator Int256(byte value)
            => new Int256(0, value);

        public static explicit operator Int256(short value)
            => new Int256(value < 0 ? -1 : 0, (UInt128)(Int128)value);

        public static explicit operator Int256(ushort value)
            => new Int256(0, value);

        public static explicit operator Int256(int value)
            => new Int256(value < 0 ? -1 : 0, (UInt128)(Int128)value);

        public static explicit operator Int256(uint value)
            => new Int256(0, value);

        public static explicit operator Int256(long value)
            => new Int256(value < 0 ? -1 : 0, (UInt128)(Int128)value);

        public static explicit operator Int256(ulong value)
            => new Int256(0, value);

        public static explicit operator Int256(nint value)
            => new Int256(value < 0 ? -1 : 0, (UInt128)(Int128)value);

        public static explicit operator Int256(nuint value)
            => new Int256(0, value);

        public static explicit operator Int256(BigInteger value)
        {
            // Mask to lower 128 bits, shift for upper
            var lower = (UInt128)(value & (BigInteger.One << 128) - 1);
            var upper = (Int128)(value >> 128);
            return new Int256(upper, lower);
        }

        public static explicit operator BigInteger(Int256 value)
        {
             // Convert Upper to BigInt, shift left 128, add Lower
             return (BigInteger)value._upper << 128 | value._lower;
        }
        
        
        /// <summary>
        /// Explicitly converts a 256-bit signed integer to a 128-bit signed integer.
        /// </summary>
        /// <param name="value">The value to convert.</param>
        /// <returns>The value converted to a 128-bit signed integer.</returns>
        /// <exception cref="OverflowException">The value is outside the range of Int128.</exception>
        public static explicit operator Int128(Int256 value)
        {
            // Validate range: ensure sign-extension in upper half
            if (value._upper == 0)
            {
                // Positive number that fits in 128 bits
                return (Int128)value._lower;
            }
            else if (value._upper == -1 && value._lower >> 127 != 0)
            {
                // Negative number with valid sign extension
                return (Int128)value._lower;
            }

            // Otherwise, overflow occurred
            throw new OverflowException("Value was either too large or too small for an Int128.");
        }


        public override string ToString() => ((BigInteger)this).ToString();
        
        static Int256 INumberBase<Int256>.Abs(Int256 value) 
            => value < Zero ? -value : value;
       
        static bool INumberBase<Int256>.IsZero(Int256 value) 
            => value == Zero;

        //public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out Int256 result)
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool TryParse([NotNullWhen(true)] string? s, NumberStyles style, IFormatProvider? provider, out Int256 result)
        //{
        //    throw new NotImplementedException();
        //}

        //public string ToString(string? format, IFormatProvider? formatProvider)
        //{
        //    throw new NotImplementedException();
        //}

        //public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool IsCanonical(Int256 value)
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool IsComplexNumber(Int256 value)
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool IsEvenInteger(Int256 value)
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool IsFinite(Int256 value)
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool IsImaginaryNumber(Int256 value)
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool IsInfinity(Int256 value)
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool IsInteger(Int256 value)
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool IsNaN(Int256 value)
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool IsNegative(Int256 value)
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool IsNegativeInfinity(Int256 value)
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool IsNormal(Int256 value)
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool IsOddInteger(Int256 value)
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool IsPositive(Int256 value)
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool IsPositiveInfinity(Int256 value)
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool IsRealNumber(Int256 value)
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool IsSubnormal(Int256 value)
        //{
        //    throw new NotImplementedException();
        //}

        //public static Int256 MaxMagnitude(Int256 x, Int256 y)
        //{
        //    throw new NotImplementedException();
        //}

        //public static Int256 MaxMagnitudeNumber(Int256 x, Int256 y)
        //{
        //    throw new NotImplementedException();
        //}

        //public static Int256 MinMagnitude(Int256 x, Int256 y)
        //{
        //    throw new NotImplementedException();
        //}

        //public static Int256 MinMagnitudeNumber(Int256 x, Int256 y)
        //{
        //    throw new NotImplementedException();
        //}

        //public static Int256 Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider)
        //{
        //    throw new NotImplementedException();
        //}

        //public static Int256 Parse(string s, NumberStyles style, IFormatProvider? provider)
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool TryConvertFromChecked<TOther>(TOther value, out Int256 result) where TOther : INumberBase<TOther>
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool TryConvertFromSaturating<TOther>(TOther value, out Int256 result) where TOther : INumberBase<TOther>
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool TryConvertFromTruncating<TOther>(TOther value, out Int256 result) where TOther : INumberBase<TOther>
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool TryConvertToChecked<TOther>(Int256 value, [MaybeNullWhen(false)] out TOther result) where TOther : INumberBase<TOther>
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool TryConvertToSaturating<TOther>(Int256 value, [MaybeNullWhen(false)] out TOther result) where TOther : INumberBase<TOther>
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool TryConvertToTruncating<TOther>(Int256 value, [MaybeNullWhen(false)] out TOther result) where TOther : INumberBase<TOther>
        //{
        //    throw new NotImplementedException();
        //}

        //public static Int256 Parse(string s, IFormatProvider? provider)
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Int256 result)
        //{
        //    throw new NotImplementedException();
        //}

        //public static Int256 Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
        //{
        //    throw new NotImplementedException();
        //}

        //public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Int256 result)
        //{
        //    throw new NotImplementedException();
        //}

        //public static Int256 operator --(Int256 value)
        //{
        //    throw new NotImplementedException();
        //}

        //public static Int256 operator ++(Int256 value)
        //{
        //    throw new NotImplementedException();
        //}

        // --- Parsing (Delegated to BigInteger for robustness) ---

        public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out Int256 result)
        {
            // Use BigInteger to handle the complex parsing logic (hex, decorators, etc.)
            if (BigInteger.TryParse(s, style, provider, out BigInteger bigVal))
            {
                // Check bounds manually to ensure it fits in 256 bits
                if (bigVal >= (BigInteger)MinValue && bigVal <= (BigInteger)MaxValue)
                {
                    result = (Int256)bigVal;
                    return true;
                }
            }
            result = default;
            return false;
        }

        public static bool TryParse([NotNullWhen(true)] string? s, NumberStyles style, IFormatProvider? provider, out Int256 result)
        {
            if (s is null) { result = default; return false; }
            return TryParse(s.AsSpan(), style, provider, out result);
        }

        public static Int256 Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider)
        {
            if (TryParse(s, style, provider, out Int256 result)) return result;
            throw new FormatException("The input string was not in a correct format.");
        }

        public static Int256 Parse(string s, NumberStyles style, IFormatProvider? provider) => Parse(s.AsSpan(), style, provider);

        public static Int256 Parse(string s, IFormatProvider? provider) => Parse(s, NumberStyles.Integer, provider);
        
        public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Int256 result) => TryParse(s, NumberStyles.Integer, provider, out result);
        
        public static Int256 Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s, NumberStyles.Integer, provider);
        
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Int256 result) => TryParse(s, NumberStyles.Integer, provider, out result);

        // --- Formatting ---

        public string ToString(string? format, IFormatProvider? formatProvider)
        {
            return ((BigInteger)this).ToString(format, formatProvider);
        }

        public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
        {
            return ((BigInteger)this).TryFormat(destination, out charsWritten, format, provider);
        }

        // --- Number Classification (Direct Bitwise Logic) ---

        public static bool IsCanonical(Int256 value) => true; // All integer bit patterns are canonical
        public static bool IsComplexNumber(Int256 value) => false;
        public static bool IsImaginaryNumber(Int256 value) => false;
        public static bool IsRealNumber(Int256 value) => true;
        
        public static bool IsFinite(Int256 value) => true;
        public static bool IsInfinity(Int256 value) => false;
        public static bool IsNegativeInfinity(Int256 value) => false;
        public static bool IsPositiveInfinity(Int256 value) => false;
        public static bool IsNaN(Int256 value) => false;

        public static bool IsInteger(Int256 value) => true;
        
        public static bool IsEvenInteger(Int256 value) => (value._lower & 1) == 0;
        public static bool IsOddInteger(Int256 value) => (value._lower & 1) != 0;

        public static bool IsNegative(Int256 value) => value._upper < 0;
        public static bool IsPositive(Int256 value) => value._upper >= 0; // 0 is usually considered positive in binary interfaces

        // "Normal" in IEEE754 means "not subnormal and not zero". 
        // For integers, IsNormal usually returns true for any non-zero value.
        public static bool IsNormal(Int256 value) => value != Zero;
        public static bool IsSubnormal(Int256 value) => false; // Integers cannot be subnormal

        // --- Magnitude Comparison ---

        public static Int256 MaxMagnitude(Int256 x, Int256 y)
        {
            Int256 absX = x;
            if (IsNegative(absX)) absX = -absX;

            Int256 absY = y;
            if (IsNegative(absY)) absY = -absY;

            if (absX > absY) return x;
            if (absX == absY) return IsNegative(x) ? y : x; // Prefer positive if magnitudes equal
            return y;
        }

        public static Int256 MaxMagnitudeNumber(Int256 x, Int256 y) => MaxMagnitude(x, y);

        public static Int256 MinMagnitude(Int256 x, Int256 y)
        {
            Int256 absX = x;
            if (IsNegative(absX)) absX = -absX;

            Int256 absY = y;
            if (IsNegative(absY)) absY = -absY;

            if (absX < absY) return x;
            if (absX == absY) return IsNegative(x) ? x : y; // Prefer negative if magnitudes equal
            return y;
        }

        public static Int256 MinMagnitudeNumber(Int256 x, Int256 y) => MinMagnitude(x, y);

        // --- Generic Conversion (INumberBase Pattern) ---

        public static bool TryConvertFromChecked<TOther>(TOther value, out Int256 result) where TOther : INumberBase<TOther>
        {
            // Fallback to standard generic conversion pattern
            // This relies on the framework's ability to convert TOther -> Int256 via CreateChecked
            // Since we are defining Int256, strictly speaking, TOther doesn't know about us yet.
            // The safest generic way without dynamic dispatch is converting via BigInteger.
            
            if (TOther.TryConvertToChecked(value, out BigInteger bigIntVal))
            {
                 if (bigIntVal >= (BigInteger)MinValue && bigIntVal <= (BigInteger)MaxValue)
                 {
                     result = (Int256)bigIntVal;
                     return true;
                 }
            }
            
            result = default;
            return false;
        }

        public static bool TryConvertFromSaturating<TOther>(TOther value, out Int256 result) where TOther : INumberBase<TOther>
        {
            if (TOther.TryConvertToSaturating(value, out BigInteger bigIntVal))
            {
                 if (bigIntVal > (BigInteger)MaxValue) result = MaxValue;
                 else if (bigIntVal < (BigInteger)MinValue) result = MinValue;
                 else result = (Int256)bigIntVal;
                 
                 return true;
            }
            result = default;
            return false;
        }

        public static bool TryConvertFromTruncating<TOther>(TOther value, out Int256 result) where TOther : INumberBase<TOther>
        {
             if (TOther.TryConvertToTruncating(value, out BigInteger bigIntVal))
             {
                 result = (Int256)bigIntVal; // Explicit cast performs truncation/wrap behavior naturally
                 return true;
             }
             result = default;
             return false;
        }

        public static bool TryConvertToChecked<TOther>(Int256 value, [MaybeNullWhen(false)] out TOther result) where TOther : INumberBase<TOther>
        {
            // Convert to BigInteger, then ask TOther to create from BigInteger
            return TOther.TryConvertFromChecked((BigInteger)value, out result);
        }

        public static bool TryConvertToSaturating<TOther>(Int256 value, [MaybeNullWhen(false)] out TOther result) where TOther : INumberBase<TOther>
        {
            return TOther.TryConvertFromSaturating((BigInteger)value, out result);
        }

        public static bool TryConvertToTruncating<TOther>(Int256 value, [MaybeNullWhen(false)] out TOther result) where TOther : INumberBase<TOther>
        {
            return TOther.TryConvertFromTruncating((BigInteger)value, out result);
        }

        // --- Increment / Decrement ---

        public static Int256 operator --(Int256 value)
        {
            return value - One;
        }

        public static Int256 operator ++(Int256 value)
        {
            return value + One;
        }
    }
}