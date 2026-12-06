using System.Globalization;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using MathNet.Numerics.LinearAlgebra;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices
{
    using RealVector = Vector<double>;
    using RealMatrix = Matrix<double>;

    public readonly record struct DeterminantData(IntegerSign Sign, double LogOfAbs)
    {
        public static DeterminantData Zero { get; }
            = new DeterminantData(IntegerSign.Zero, double.NegativeInfinity);

        public static DeterminantData One { get; }
            = new DeterminantData(IntegerSign.Positive, 0d);

        public static DeterminantData NegativeOne { get; }
            = new DeterminantData(IntegerSign.Negative, 0d);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DeterminantData FromValue(double value)
        {
            if (value.IsZero()) return Zero;

            if (value.IsOne()) return One;

            return new DeterminantData(
                value.Sign(),
                value.Abs().Log()
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DeterminantData FromDiagonalMatrix(RealVector matrixDiagonal, double tolerance = Float64Utils.DefaultTolerance)
        {
            return matrixDiagonal.GetDiagonalMatrixDeterminantData(tolerance);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DeterminantData FromSquareMatrix(RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
        {
            return matrix.GetSquareMatrixDeterminantData(tolerance);
        }

        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DeterminantData operator +(DeterminantData a) 
            => a;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DeterminantData operator -(DeterminantData a) 
            => a.Negative();
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DeterminantData operator *(DeterminantData a, DeterminantData b) 
            => a.Times(b);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DeterminantData operator *(DeterminantData a, double b) 
            => a.Times(b);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DeterminantData operator *(double a, DeterminantData b) 
            => b.Times(a);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DeterminantData operator /(DeterminantData a, DeterminantData b) 
            => a.Divide(b);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DeterminantData operator /(DeterminantData a, double b) 
            => a.Divide(b);
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DeterminantData operator /(double a, DeterminantData b) 
            => b.Inverse().Times(a);
        
        
        public double Value 
            => Sign * Math.Exp(LogOfAbs);

        public double ValueInverse
            => Sign.IsZero 
                ? double.PositiveInfinity
                : Sign * Math.Exp(-LogOfAbs);

        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsPositive()
        {
            return Sign.IsPositive;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNegative()
        {
            return Sign.IsNegative;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsZero()
        {
            return Sign.IsZero;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsOne()
        {
            return Sign.IsPositive && LogOfAbs.IsZero();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsMinusOne()
        {
            return Sign.IsNegative && LogOfAbs.IsZero();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNearOne(double tolerance = Float64Utils.DefaultTolerance)
        {
            return Sign.IsPositive && LogOfAbs.IsNearZero(tolerance);
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNearMinusOne(double tolerance = Float64Utils.DefaultTolerance)
        {
            return Sign.IsNegative && LogOfAbs.IsNearZero(tolerance);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DeterminantData Squared()
        {
            return IsZero() ? Zero : new DeterminantData(IntegerSign.Positive, 2 * LogOfAbs);
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double GetRatioTo(DeterminantData other)
        {
            if (Sign.IsZero)
                return other.Sign.IsZero ? double.NaN : 0d;
            
            if (other.Sign.IsZero)
                return Sign.IsPositive ? double.PositiveInfinity : double.NegativeInfinity;
            
            var ratio = Math.Exp(LogOfAbs - other.LogOfAbs);
            if (Sign != other.Sign) ratio = -ratio;

            return ratio;
        }

        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DeterminantData Negative()
        {
            return new DeterminantData(
                Sign.GetNegative(), 
                LogOfAbs
            );
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DeterminantData Times(double scalingFactor)
        {
            // 0 * anything = 0
            if (Sign.IsZero || scalingFactor.IsZero())
                return Zero;

            // Identity multiplication
            if (scalingFactor.IsOne())
                return this;

            // Fast path for simple sign inversion
            if (scalingFactor.IsMinusOne())
                return new DeterminantData(
                    Sign.GetNegative(), 
                    LogOfAbs
                );

            // General case: multiply the signs and add the natural logarithms
            var factorSign = scalingFactor.Sign();
            var newSign = (Sign == factorSign) 
                ? IntegerSign.Positive 
                : IntegerSign.Negative;

            return new DeterminantData(
                newSign,
                LogOfAbs + scalingFactor.LogOfAbs()
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DeterminantData Times(DeterminantData scalingFactor)
        {
            // We must explicitly catch Zero to preserve the canonical IntegerSign.Zero 
            if (Sign.IsZero || scalingFactor.Sign.IsZero)
                return Zero;

            // If signs match (both Positive or both Negative), result is Positive.
            // If they differ, result is Negative.
            var newSign = (Sign == scalingFactor.Sign) 
                ? IntegerSign.Positive 
                : IntegerSign.Negative;

            return new DeterminantData(
                newSign,
                LogOfAbs + scalingFactor.LogOfAbs
            );
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DeterminantData Inverse()
        {
            if (Sign.IsZero)
                throw new DivideByZeroException("Cannot invert a zero determinant.");

            // log(1/x) = -log(x). The sign remains unchanged.
            return new DeterminantData(Sign, -LogOfAbs);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DeterminantData Divide(DeterminantData divisor)
        {
            if (divisor.Sign.IsZero)
                throw new DivideByZeroException("Cannot divide by a zero determinant.");
            
            if (Sign.IsZero)
                return Zero;

            var newSign = (Sign == divisor.Sign) 
                ? IntegerSign.Positive 
                : IntegerSign.Negative;

            // log(a / b) = log(a) - log(b)
            return new DeterminantData(newSign, LogOfAbs - divisor.LogOfAbs);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DeterminantData Divide(double divisor)
        {
            if (divisor.IsZero())
                throw new DivideByZeroException("Cannot divide by zero.");
                
            if (Sign.IsZero) return Zero;
            if (divisor.IsOne()) return this;
            
            if (divisor.IsMinusOne())
            {
                var invertedSign = Sign.IsPositive ? IntegerSign.Negative : IntegerSign.Positive;
                return new DeterminantData(invertedSign, LogOfAbs);
            }

            var divisorSign = divisor.Sign();
            var newSign = (Sign == divisorSign) 
                ? IntegerSign.Positive 
                : IntegerSign.Negative;

            return new DeterminantData(newSign, LogOfAbs - divisor.Abs().Log());
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DeterminantData Power(int exponent)
        {
            if (exponent == 0) return One;
            if (exponent == 1) return this;
            
            if (Sign.IsZero)
            {
                if (exponent < 0) 
                    throw new DivideByZeroException("Cannot raise a zero determinant to a negative power.");
                return Zero;
            }

            // Even powers always result in a positive sign. Odd powers preserve the original sign.
            var newSign = (exponent % 2 == 0) ? IntegerSign.Positive : Sign;

            // log(x^k) = k * log(x)
            return new DeterminantData(newSign, LogOfAbs * exponent);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DeterminantData Abs()
        {
            if (Sign.IsZero) return Zero;
            if (Sign.IsPositive) return this;
            
            return new DeterminantData(IntegerSign.Positive, LogOfAbs);
        }

        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override string ToString()
        {
            return Value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
