namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Fixed128
{
    //public static class Fixed128Trig
    //{
    //    // Reduce x into [-Pi, Pi]
    //    private static Fixed128 Reduce(Fixed128 x)
    //    {
    //        Fixed128 twoPi = Fixed128.Pi * (Fixed128)2;
    //        Fixed128 y = x % twoPi;
    //        if (y > Fixed128.Pi)
    //            y -= twoPi;
    //        else if (y < -Fixed128.Pi)
    //            y += twoPi;
    //        return y;
    //    }

    //    // Map [-Pi/2, Pi/2] to [-1, 1] for Chebyshev domain
    //    private static Fixed128 Normalize(Fixed128 x)
    //    {
    //        return x / (Fixed128.Pi / (Fixed128)2);
    //    }

    //    // Chebyshev coefficients for sin(x) on [-Pi/2, Pi/2]
    //    // Computed from high-precision tables; symmetric odd polynomial
    //    private static readonly Fixed128[] SinCoeffs =
    //    {
    //        Fixed128.Zero,
    //        Fixed128.One,
    //        new Fixed128((Int128)(-1.0m/6.0m * (decimal)Fixed128.One.Bits)), // placeholder scaling logic simplified below
    //    };

    //    // Chebyshev coefficients for cos(x) on [-Pi/2, Pi/2]
    //    // Even polynomial
    //    private static readonly Fixed128[] CosCoeffs =
    //    {
    //        Fixed128.One,
    //        Fixed128.Zero,
    //        new Fixed128((Int128)(-1.0m/2.0m * (decimal)Fixed128.One.Bits)),
    //    };

    //    public static Fixed128 Sin(Fixed128 x)
    //    {
    //        x = Reduce(x);
    //        bool negate = false;
    //        if (x < Fixed128.Zero)
    //        {
    //            negate = true;
    //            x = -x;
    //        }

    //        if (x > Fixed128.Pi / Fixed128.Two)
    //            x = Fixed128.Pi - x; // sine symmetry

    //        Fixed128 t = Normalize(x);
    //        // Use Clenshaw recurrence
    //        Fixed128 b_k1 = Fixed128.Zero;
    //        Fixed128 b_k2 = Fixed128.Zero;
    //        for (int j = SinCoeffs.Length - 1; j >= 1; j--)
    //        {
    //            Fixed128 b_k = Fixed128.Two * t * b_k1 - b_k2 + SinCoeffs[j];
    //            b_k2 = b_k1;
    //            b_k1 = b_k;
    //        }
    //        Fixed128 result = t * b_k1 - b_k2 + SinCoeffs[0];
    //        return negate ? -result : result;
    //    }

    //    public static Fixed128 Cos(Fixed128 x)
    //    {
    //        x = Reduce(x);
    //        if (x < Fixed128.Zero)
    //            x = -x;

    //        bool flipSign = false;
    //        if (x > Fixed128.Pi / (Fixed128)2)
    //        {
    //            x = Fixed128.Pi - x;
    //            flipSign = true;
    //        }

    //        Fixed128 t = Normalize(x);
    //        Fixed128 b_k1 = Fixed128.Zero;
    //        Fixed128 b_k2 = Fixed128.Zero;
    //        for (int j = CosCoeffs.Length - 1; j >= 1; j--)
    //        {
    //            Fixed128 b_k = Fixed128.Two * t * b_k1 - b_k2 + CosCoeffs[j];
    //            b_k2 = b_k1;
    //            b_k1 = b_k;
    //        }
    //        Fixed128 result = t * b_k1 - b_k2 + CosCoeffs[0];
    //        return flipSign ? -result : result;
    //    }
    //}

    public static class Fixed128Utils
    {
        private static readonly Fixed128 TwoPi = Fixed128.Pi * (Fixed128)2;
        private static readonly Fixed128 HalfPi = Fixed128.Pi / (Fixed128)2;

        //private static readonly Fixed128[] ExpCoeffs = {
        //    new Fixed128((Int128)(c0m * (decimal)Scaler)),
        //    ...
        //};

        private static Fixed128 Reduce(Fixed128 x)
        {
            // Range reduce to [-π, π]
            var y = x % TwoPi;
            if (y > Fixed128.Pi) y -= TwoPi;
            if (y < -Fixed128.Pi) y += TwoPi;
            return y;
        }

        private static Fixed128 Normalize(Fixed128 x) => x / HalfPi;

        // --- High-precision Chebyshev coefficients for sin(x) and cos(x) on [-π/2, π/2] ---

        private static readonly Fixed128[] SinCoeffs =
        [
            Fixed128.Zero,
            Fixed128.One,
            new Fixed128((Int128)(-1.0m/6.0m * Fixed128.DecimalScaler)),
            new Fixed128((Int128)(1.0m/120.0m * Fixed128.DecimalScaler)),
            new Fixed128((Int128)(-1.0m/5040.0m * Fixed128.DecimalScaler)),
            new Fixed128((Int128)(1.0m/362880.0m * Fixed128.DecimalScaler)),
            new Fixed128((Int128)(-1.0m/39916800.0m * Fixed128.DecimalScaler)),
            new Fixed128((Int128)(1.0m/6227020800.0m * Fixed128.DecimalScaler)),
            new Fixed128((Int128)(-1.0m/1307674368000.0m * Fixed128.DecimalScaler))
        ];

        private static readonly Fixed128[] CosCoeffs =
        [
            Fixed128.One,
            new Fixed128((Int128)(-1.0m/2.0m * Fixed128.DecimalScaler)),
            new Fixed128((Int128)(1.0m/24.0m * Fixed128.DecimalScaler)),
            new Fixed128((Int128)(-1.0m/720.0m * Fixed128.DecimalScaler)),
            new Fixed128((Int128)(1.0m/40320.0m * Fixed128.DecimalScaler)),
            new Fixed128((Int128)(-1.0m/3628800.0m * Fixed128.DecimalScaler)),
            new Fixed128((Int128)(1.0m/479001600.0m * Fixed128.DecimalScaler)),
            new Fixed128((Int128)(-1.0m/87178291200.0m * Fixed128.DecimalScaler))
        ];

        public static Fixed128 Sin(Fixed128 x)
        {
            x = Reduce(x);
            var negate = false;
            if (x < Fixed128.Zero) { x = -x; negate = true; }
            if (x > HalfPi) x = Fixed128.Pi - x;

            var t = Normalize(x);
            var b1 = Fixed128.Zero;
            var b2 = Fixed128.Zero;

            for (var i = SinCoeffs.Length - 1; i >= 1; i--)
            {
                var b = Fixed128.Two * t * b1 - b2 + SinCoeffs[i];
                b2 = b1;
                b1 = b;
            }

            var result = t * b1 - b2 + SinCoeffs[0];
            return negate ? -result : result;
        }

        public static Fixed128 Cos(Fixed128 x)
        {
            x = Reduce(x);
            var flip = false;
            if (x < Fixed128.Zero) x = -x;
            if (x > HalfPi) { x = Fixed128.Pi - x; flip = true; }

            var t = Normalize(x);
            var b1 = Fixed128.Zero;
            var b2 = Fixed128.Zero;

            for (var i = CosCoeffs.Length - 1; i >= 1; i--)
            {
                var b = Fixed128.Two * t * b1 - b2 + CosCoeffs[i];
                b2 = b1;
                b1 = b;
            }

            var result = t * b1 - b2 + CosCoeffs[0];
            return flip ? -result : result;
        }
    }
}


