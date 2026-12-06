using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;

namespace GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier.LogPolar
{
    public readonly record struct LogPolarScalingRotor2D
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double ClampScalingFactor(double scalingFactor)
        {
            return double.IsNaN(scalingFactor) 
                ? 1 
                : scalingFactor.Clamp(1e-14, 1e+14);
        }


        public static LogPolarScalingRotor2D Identity { get; }
            = new LogPolarScalingRotor2D(1d, LinFloat64TurnAngle.Angle0); 

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LogPolarScalingRotor2D Scaling(double scalingFactor)
        {
            return new LogPolarScalingRotor2D(
                scalingFactor, 
                LinFloat64TurnAngle.Angle0
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LogPolarScalingRotor2D Rotation(double turnAngleRadians)
        {
            return new LogPolarScalingRotor2D(
                1, 
                turnAngleRadians
            );
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LogPolarScalingRotor2D Rotation(LinFloat64TurnAngle turnAngle)
        {
            return new LogPolarScalingRotor2D(
                1, 
                turnAngle.RadiansValue
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LogPolarScalingRotor2D FromPolar(double scalingFactor, double turnAngleRadians)
        {
            return new LogPolarScalingRotor2D(
                scalingFactor, 
                turnAngleRadians
            );
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LogPolarScalingRotor2D FromPolar(double scalingFactor, LinFloat64TurnAngle turnAngle)
        {
            return new LogPolarScalingRotor2D(
                scalingFactor, 
                turnAngle
            );
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LogPolarScalingRotor2D FromLogPolar(double scalingFactorLog, double turnAngleRadians)
        {
            return new LogPolarScalingRotor2D(
                scalingFactorLog.Exp(), 
                turnAngleRadians
            );
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LogPolarScalingRotor2D FromLogPolar(double scalingFactorLog, LinFloat64TurnAngle turnAngle)
        {
            return new LogPolarScalingRotor2D(
                scalingFactorLog.Exp(), 
                turnAngle
            );
        }

        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64Vector2D FromLogPolarMapVectorE1(double scalingFactorLog, double turnAngleRadians)
        {
            var scalingFactor = 
                ClampScalingFactor(scalingFactorLog.Exp());
            
            var (angleCos, angleSin) = 
                LinFloat64TurnAngle.FromRadians(turnAngleRadians);

            return LinFloat64Vector2D.Create(
                scalingFactor * angleCos,
                scalingFactor * angleSin
            );
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LogPolarScalingRotor2D FromXy(double x, double y)
        {
            return new LogPolarScalingRotor2D(
                Math.Sqrt(x * x + y * y),
                Math.Atan2(y, x)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LogPolarScalingRotor2D FromComplex(Complex c)
        {
            return new LogPolarScalingRotor2D(
                c.Magnitude, 
                c.Phase
            );
        }


        public LinFloat64TurnAngle TurnAngle { get; }

        public double ScalingFactor { get; }

        public double ScalingFactorLog { get; }

        public Complex ComplexNumber
            => new Complex(
                ScalingFactor * TurnAngle.CosValue,
                ScalingFactor * TurnAngle.SinValue
            );

        public Complex ComplexNumberLog
            => new Complex(
                ScalingFactorLog,
                TurnAngle.RadiansValue
            );
        

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private LogPolarScalingRotor2D(double scalingFactor, double turnAngleRadians)
            : this(scalingFactor, LinFloat64TurnAngle.FromRadians(turnAngleRadians))
        {
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private LogPolarScalingRotor2D(double scalingFactor, LinFloat64TurnAngle turnAngle)
        {
            TurnAngle = turnAngle;
            ScalingFactor = ClampScalingFactor(scalingFactor);
            ScalingFactorLog = Math.Log(ScalingFactor);
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public LinFloat64Vector2D MapVectorE1()
        {
            return LinFloat64Vector2D.Create(
                ScalingFactor * TurnAngle.CosValue,
                ScalingFactor * TurnAngle.SinValue
            );
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public LinFloat64Vector2D MapVectorE2()
        {
            return LinFloat64Vector2D.Create(
                ScalingFactor * -TurnAngle.SinValue,
                ScalingFactor * TurnAngle.CosValue
            );
        }

        public LinFloat64Vector2D MapVector(LinFloat64Vector2D vector)
        {
            return LinFloat64Vector2D.Create(
                ScalingFactor * (TurnAngle.CosValue * vector.X - TurnAngle.SinValue * vector.Y),
                ScalingFactor * (TurnAngle.SinValue * vector.X + TurnAngle.CosValue * vector.Y)
            );
        }

        public LogPolarScalingRotor2D MapScalingRotor(LogPolarScalingRotor2D sr)
        {
            return new LogPolarScalingRotor2D(
                ScalingFactor * sr.ScalingFactor,
                TurnAngle.RadiansValue + sr.TurnAngle.RadiansValue
            );
        }

        
        public LogPolarScalingRotor2D Interpolate(LogPolarScalingRotor2D sr2, double t)
        {
            var rLn1 = ScalingFactorLog;
            var rLn2 = sr2.ScalingFactorLog;

            var a1 = TurnAngle.RadiansValue;
            var a2 = sr2.TurnAngle.RadiansValue;

            var r = Math.Exp(t.Lerp(rLn1, rLn2));
            var a = t.Lerp(a1, a2);

            return new LogPolarScalingRotor2D(r, a);
        }

        public LogPolarScalingRotor2D InterpolateCw(LogPolarScalingRotor2D sr2, double t)
        {
            var rLn1 = ScalingFactorLog;
            var rLn2 = sr2.ScalingFactorLog;

            var a1 = TurnAngle.RadiansValue;
            var a2 = sr2.TurnAngle.RadiansValue;

            if (a1 < a2) a1 -= Math.Tau;

            var r = Math.Exp(t.Lerp(rLn1, rLn2));
            var a = t.Lerp(a1, a2);

            return new LogPolarScalingRotor2D(r, a);
        }
        
        public LogPolarScalingRotor2D InterpolateCCw(LogPolarScalingRotor2D sr2, double t)
        {
            var rLn1 = ScalingFactorLog;
            var rLn2 = sr2.ScalingFactorLog;

            var a1 = TurnAngle.RadiansValue;
            var a2 = sr2.TurnAngle.RadiansValue;

            if (a1 > a2) a2 += Math.Tau;

            var r = Math.Exp(t.Lerp(rLn1, rLn2));
            var a = t.Lerp(a1, a2);

            return new LogPolarScalingRotor2D(r, a);
        }
    }
}
