using System.Runtime.CompilerServices;

namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Decimal
{
    /// <summary>
    /// Provides constants and static methods for trigonometric, logarithmic,
    /// and other common mathematical functions for the decimal type.
    /// </summary>
    public static class MathM
    {
        #region Constants

        public const decimal E = 2.7182818284590452353602874714m;
        public const decimal Pi = 3.1415926535897932384626433833m;
        public const decimal Tau = 6.2831853071795864769252867666m;
        public const decimal PiHalf = 1.5707963267948966192313216916m;
        public const decimal PiQuarter = 0.7853981633974483096156608458m;
        public const decimal PiTwelfth = 0.2617993877991494365385536153m;
        public const decimal Ln10 = 2.3025850929940456840179914547m;
        public const decimal Ln2 = 0.6931471805599453094172321215m;
        public const decimal DegreesToRadians = 0.0174532925199432957692369077m; // Pi / 180
        public const decimal RadiansToDegrees = 57.295779513082320876798154814m; // 180 / Pi

        public const int MaxRoundingDigits = 28;
        //public const decimal DecimalRoundLimit = 1E28m;

        //private const int SignMask = unchecked((int)0x80000000);
        //private const int ScaleMask = 0x00FF0000;
        //private const int ScaleShift = 16;
        //private const decimal SmallestNonZeroDec = 0.0000000000000000000000000001m;

        //private static readonly decimal[] RoundPower10Decimal =
        //{
        //    1E0m,  1E1m,  1E2m,  1E3m,  1E4m,  1E5m,  1E6m,  1E7m,  1E8m,  1E9m,
        //    1E10m, 1E11m, 1E12m, 1E13m, 1E14m, 1E15m, 1E16m, 1E17m, 1E18m, 1E19m,
        //    1E20m, 1E21m, 1E22m, 1E23m, 1E24m, 1E25m, 1E26m, 1E27m, 1E28m
        //};

        #endregion

        #region Basic Operations

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Abs(decimal m) => m < 0m ? -m : m;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Ceiling(decimal m) => decimal.Ceiling(m);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Floor(decimal m) => decimal.Floor(m);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Max(decimal m1, decimal m2) => m1 >= m2 ? m1 : m2;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Min(decimal m1, decimal m2) => m1 <= m2 ? m1 : m2;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Truncate(decimal m) => decimal.Truncate(m);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Sign(decimal m) => Math.Sign(m);

        /// <summary>
        /// Returns a value indicating the magnitude of a number (not strictly standard System.Math but useful).
        /// </summary>
        public static int Magnitude(decimal m)
        {
            // Similar to Math.Log10 but integer based for scale
            if (m == 0) return 0;
            return (int)Math.Floor(Math.Log10((double)Abs(m)));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Clamp(decimal value, decimal min, decimal max)
        {
            if (min > max) throw new ArgumentException("Min must be less than or equal to Max.");
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal CopySign(decimal x, decimal y)
        {
            // If y is negative, return -Abs(x). If y is positive, return Abs(x).
            return y < 0 ? -Abs(x) : Abs(x);
        }

        public static decimal DivRem(decimal a, decimal b, out decimal result)
        {
            result = a % b;
            return Truncate(a / b);
        }

        /// <summary>
        /// Returns the remainder resulting from the division of a specified number by another specified number
        /// according to IEEE 754 (rounding to nearest even).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal IEEERemainder(decimal x, decimal y)
        {
            if (y == 0) throw new DivideByZeroException();

            // x - (y * Math.Round(x / y))
            // Note: Decimal.Round defaults to MidpointRounding.ToEven, which matches IEEE 754 behavior.
            return x - y * decimal.Round(x / y);
        }

        /// <summary>
        /// Returns (x * y) + z, computed as one ternary operation.
        /// (Note: In pure C# decimal, this isn't strictly fused at the hardware level, but provided for API parity).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal FusedMultiplyAdd(decimal x, decimal y, decimal z)
        {
            return x * y + z;
        }
        
        /// <summary>
        /// Returns an estimate of the reciprocal of a specified number.
        /// </summary>
        public static decimal ReciprocalEstimate(decimal x)
        {
             return 1m / x;
        }

        /// <summary>
        /// Returns an estimate of the reciprocal square root of a specified number.
        /// </summary>
        public static decimal ReciprocalSqrtEstimate(decimal x)
        {
             return 1m / Sqrt(x);
        }

        #endregion

        #region Root Functions

        /// <summary>
        /// Returns the square root of a specified number.
        /// </summary>
        public static decimal Sqrt(decimal x)
        {
            if (x < 0) throw new ArgumentOutOfRangeException(nameof(x), "Non-negative number required.");
            if (x == 0) return 0;

            // Initial guess using double for speed
            var guess = (decimal)Math.Sqrt((double)x);

            // Newton-Raphson iteration: x(n+1) = 0.5 * (x(n) + S / x(n))
            // Doing a fixed number of iterations is usually sufficient for decimal precision
            for (var i = 0; i < 10; i++)
            {
                guess = 0.5m * (guess + x / guess);
            }

            return guess;
        }

        /// <summary>
        /// Returns the cube root of a specified number.
        /// </summary>
        public static decimal Cbrt(decimal x)
        {
            if (x == 0) return 0;

            // Initial guess
            var guess = (decimal)Math.Pow((double)x, 1.0 / 3.0);

            // Newton iteration for cube root: x(n+1) = (2*x(n) + S/x(n)^2) / 3
            for (var i = 0; i < 10; i++)
            {
                guess = (2m * guess + x / (guess * guess)) / 3m;
            }

            return guess;
        }

        #endregion

        #region Exponential and Logarithmic

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Exp(decimal m)
        {
            decimal result;
            var reciprocal = m < 0;
            m = Abs(m);

            var t = Truncate(m);

            if (m == 0) result = 1;
            else if (m == 1) result = E;
            else if (Abs(m) > 1 && t != m)
            {
                // Split up into integer and fractional
                result = Exp(t) * Exp(m - t);
            }
            else if (m == t)
            {
                // Integer power
                result = ExpBySquaring(E, m);
            }
            else
            {
                // Fractional power < 1: Taylor Series
                var iteration = 0;
                decimal nextAdd = 0;
                result = 0;

                while (true)
                {
                    if (iteration == 0) nextAdd = 1;
                    else nextAdd *= m / iteration;

                    if (nextAdd == 0) break;
                    result += nextAdd;
                    iteration += 1;
                }
            }

            if (reciprocal) result = 1 / result;
            return result;
        }

        private static decimal ExpBySquaring(decimal x, decimal y)
        {
            if (y < 0) return 1 / ExpBySquaring(x, -y);
            if (y == 0) return 1;
            
            decimal extra = 1;
            while (y > 1)
            {
                if (y % 2 == 0)
                {
                    x *= x;
                    y /= 2;
                }
                else
                {
                    extra *= x;
                    x *= x;
                    y = (y - 1) / 2;
                }
            }
            return x * extra;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Pow(decimal x, decimal y)
        {
            if (x == 0 && y == 0) return 1; // 0^0 = 1 per C# spec
            if (x == 0) return 0;

            decimal result;
            var isNegativeExponent = false;

            if (y < 0)
            {
                isNegativeExponent = true;
                y = Abs(y);
            }

            if (y == 0) result = 1;
            else if (y == 1) result = x;
            else
            {
                var t = Truncate(y);
                if (y == t)
                {
                    result = ExpBySquaring(x, y);
                }
                else
                {
                    if (x < 0) throw new ArithmeticException("NaN: Negative base with fractional exponent.");
                    // Optimization of Exp(y * Log(x))
                    result = ExpBySquaring(x, t) * Exp((y - t) * Log(x));
                }
            }

            if (isNegativeExponent)
            {
                if (result == 0) throw new OverflowException("Negative power of 0 is undefined.");
                result = 1 / result;
            }

            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Log(decimal m)
        {
            if (m < 0) throw new ArgumentException("Natural logarithm is complex for values less than zero.", nameof(m));
            if (m == 0) throw new OverflowException("Natural logarithm is negative infinity at zero.");
            if (m == 1) return 0;

            // Reduce range if m is very large
            if (m >= 1)
            {
                var power = 0m;
                var x = m;
                while (x > 1)
                {
                    x /= 10;
                    power += 1;
                }
                return Log(x) + power * Ln10;
            }

            // Series expansion for Ln((1+x)/(1-x))
            decimal iteration = 0;
            var exponent = 0m;
            var result = 0m;

            var y = (m - 1) / (m + 1);
            var ySquared = y * y;

            while (true)
            {
                if (iteration == 0) exponent = 2 * y;
                else exponent *= ySquared;

                var nextAdd = exponent / (2 * iteration + 1);

                if (nextAdd == 0) break;

                result += nextAdd;
                iteration += 1;
            }

            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Log(decimal m, decimal newBase)
        {
            if (newBase == 1) throw new InvalidOperationException("Logarithm for base 1 is undefined.");
            if (m != 1 && newBase == 0) return 0; 
            if (m < 0) throw new ArgumentException("Logarithm is complex for values less than zero.", nameof(m));
            if (newBase < 0) throw new ArgumentException("Logarithm base is complex for values less than zero.", nameof(newBase));
            if (newBase == 0) throw new OverflowException("Logarithm base is undefined at zero.");
            if (m == 1) return 0m;

            return Log(m) / Log(newBase);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Log10(decimal m) => Log(m) / Ln10;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Log2(decimal m) => Log(m) / Ln2;

        #endregion

        #region Trigonometry

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Cos(decimal m)
        {
            m = IEEERemainder(m, Tau); // Range reduction to -Pi to +Pi

            if (m == 0 || m == Tau) return 1m;
            if (m == Pi || m == -Pi) return -1m;
            if (m == PiHalf || m == -PiHalf) return 0m;

            var result = 0m;
            var doubleIteration = 0;
            var xSquared = m * m;
            var nextAdd = 0m;

            while (true)
            {
                if (doubleIteration == 0) 
                    nextAdd = 1m;
                else 
                    nextAdd *= -1 * xSquared / (doubleIteration * doubleIteration - doubleIteration);

                if (nextAdd == 0m) break;

                result += nextAdd;
                doubleIteration += 2;
            }

            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Sin(decimal m)
        {
            m = IEEERemainder(m, Tau);

            if (m == 0 || m == Pi || m == -Pi) return 0m;
            if (m == PiHalf) return 1m;
            if (m == -PiHalf || m == 3 * PiHalf) return -1m;

            // Taylor series: x - x^3/3! + x^5/5! ...
            var result = 0m;
            var iteration = 0;
            var xSquared = m * m;
            var nextAdd = 0m;

            while (true)
            {
                if (iteration == 0) nextAdd = m;
                else nextAdd *= -1 * xSquared / (2 * iteration * (2 * iteration + 1));

                if (nextAdd == 0m) break;

                result += nextAdd;
                iteration++;
            }
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Tan(decimal m)
        {
            var cos = Cos(m);
            if (cos == 0) throw new OverflowException("Tangent is undefined at PI/2.");
            return Sin(m) / cos;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Acos(decimal m)
        {
            if (m < -1m || m > 1m)
                throw new ArgumentOutOfRangeException(nameof(m), "Value must be between -1 and 1.");

            if (m == -1m) return Pi;
            if (m == 0m) return PiHalf;
            if (m == 1m) return 0m;

            // Derived from Atan: 2 * Atan(Sqrt(1 - x^2) / (1 + x))
            return 2m * Atan(Sqrt(1m - m * m) / (1m + m));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Asin(decimal m)
        {
            if (m < -1m || m > 1m)
                throw new ArgumentOutOfRangeException(nameof(m), "Value must be between -1 and 1.");

            if (m == -1m) return -PiHalf;
            if (m == 0m) return 0m;
            if (m == 1m) return PiHalf;

            // Derived from Atan: 2 * Atan(x / (1 + Sqrt(1 - x^2)))
            return 2m * Atan(m / (1m + Sqrt(1m - m * m)));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Atan(decimal m)
        {
            if (m == -1) return -PiQuarter;
            if (m == 0) return 0;
            if (m == 1) return PiQuarter;

            if (m < -1) return -PiHalf - Atan(1 / m);
            if (m > 1) return PiHalf - Atan(1 / m);

            var result = 0m;
            var doubleIteration = 0;
            var y = m * m / (1 + m * m);
            var nextAdd = 0m;

            while (true)
            {
                if (doubleIteration == 0) nextAdd = m / (1 + m * m);
                else nextAdd *= y * doubleIteration / (doubleIteration + 1);

                if (nextAdd == 0) break;

                result += nextAdd;
                doubleIteration += 2;
            }

            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Atan2(decimal y, decimal x)
        {
            if (x == 0 && y == 0) return 0;
            if (x == 0) return y > 0 ? PiHalf : -PiHalf;
            if (y == 0) return x > 0 ? 0 : Pi;

            var aTan = Atan(y / x);

            if (x > 0) return aTan;
            return y > 0 ? aTan + Pi : aTan - Pi;
        }

        #endregion

        #region Hyperbolic Functions

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Cosh(decimal m)
        {
            var epx = Exp(m);
            return 0.5m * (epx + 1m / epx);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Sinh(decimal m)
        {
            var epx = Exp(m);
            return 0.5m * (epx - 1m / epx);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Tanh(decimal m)
        {
            var e2X = Exp(2 * m);
            return (e2X - 1) / (e2X + 1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Acosh(decimal m)
        {
            if (m < 1) throw new ArgumentOutOfRangeException(nameof(m), "Value must be >= 1.");
            // ln(x + Sqrt(x^2 - 1))
            return Log(m + Sqrt(m * m - 1));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Asinh(decimal m)
        {
            // ln(x + Sqrt(x^2 + 1))
            return Log(m + Sqrt(m * m + 1));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Atanh(decimal m)
        {
            if (m <= -1 || m >= 1) throw new ArgumentOutOfRangeException(nameof(m), "Value must be between -1 and 1.");
            // 0.5 * ln((1 + x) / (1 - x))
            return 0.5m * Log((1 + m) / (1 - m));
        }

        #endregion

        #region Rounding

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Round(decimal m)
        {
            // Default to Banker's Rounding (ToEven) to match IEEE 754
            return Round(m, 0, MidpointRounding.ToEven);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Round(decimal m, int digits)
        {
            return Round(m, digits, MidpointRounding.ToEven);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Round(decimal m, MidpointRounding mode)
        {
            return Round(m, 0, mode);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static decimal Round(decimal m, int digits, MidpointRounding mode)
        {
            if (digits < 0 || digits > MaxRoundingDigits)
            {
                throw new ArgumentOutOfRangeException(nameof(digits), "Rounding digits must be between 0 and 28.");
            }

            // If possible, use the native implementation (available in newer .NET versions)
            // Note: Compiler directives can be adjusted based on target framework
            return decimal.Round(m, digits, mode);

            //// Fallback manual implementation for older frameworks or complete custom behavior
            //if (mode < MidpointRounding.ToEven || mode > MidpointRounding.AwayFromZero)
            //{
            //    throw new ArgumentException("Invalid rounding mode.", nameof(mode));
            //}

            //if (Abs(m) < DecimalRoundLimit)
            //{
            //    var power10 = RoundPower10Decimal[digits];
            //    m *= power10;

            //    var intPart = Truncate(m);
            //    var fractionalPart = m - intPart;

            //    switch (mode)
            //    {
            //        case MidpointRounding.ToEven:
            //            if (Abs(fractionalPart) > 0.5m)
            //            {
            //                m = intPart + Sign(m);
            //            }
            //            else if (Abs(fractionalPart) == 0.5m)
            //            {
            //                if (intPart % 2 != 0) // Odd, round to even
            //                    m = intPart + Sign(m);
            //                else
            //                    m = intPart;
            //            }
            //            else
            //            {
            //                m = intPart;
            //            }
            //            break;

            //        case MidpointRounding.AwayFromZero:
            //            if (Abs(fractionalPart) >= 0.5m)
            //            {
            //                m = intPart + Sign(m);
            //            }
            //            else
            //            {
            //                m = intPart;
            //            }
            //            break;
            //    }

            //    m /= power10;
            //}
            //return m;
        }

        #endregion

    }
}
