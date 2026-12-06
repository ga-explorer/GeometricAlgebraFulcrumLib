namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256
{
    /// <summary>
    /// Additional mathematical constants for <see cref="Float128"/>, each rounded to the nearest
    /// 2-component expansion of the exact value (computed with 420-digit arithmetic; relative
    /// error below 2^-106). Pi, Tau, TwoPi, PiOver2, PiOver4, ThreePiOver4, E, Ln2, Ln10,
    /// Log2E, Log10E and Sqrt2 are defined in Float128.Functions.cs.
    /// </summary>
    public readonly partial struct Float128
    {
        #region Constant values

        internal static readonly Float128 PiOver3Value = new(1.0471975511965979, -1.072081766451091e-16);
        internal static readonly Float128 PiOver6Value = new(0.5235987755982989, -5.360408832255455e-17);
        internal static readonly Float128 PiOver180Value = new(0.017453292519943295, 2.9486522708701687e-19);
        internal static readonly Float128 RadiansToDegreesFactorValue = new(57.29577951308232, -1.9878495670576283e-15);
        internal static readonly Float128 InvPiValue = new(0.3183098861837907, -1.9678676675182486e-17);
        internal static readonly Float128 InvTwoPiValue = new(0.15915494309189535, -9.839338337591243e-18);
        internal static readonly Float128 TwoOverPiValue = new(0.6366197723675814, -3.935735335036497e-17);
        internal static readonly Float128 FourOverPiValue = new(1.2732395447351628, -7.871470670072994e-17);
        internal static readonly Float128 PiSquaredValue = new(9.869604401089358, 6.265295508739711e-16);
        internal static readonly Float128 SqrtPiValue = new(1.772453850905516, -7.666586499825799e-17);
        internal static readonly Float128 InvSqrtPiValue = new(0.5641895835477563, 7.66772980658294e-18);
        internal static readonly Float128 TwoOverSqrtPiValue = new(1.1283791670955126, 1.533545961316588e-17);
        internal static readonly Float128 SqrtTwoPiValue = new(2.5066282746310007, -1.8328579980459167e-16);
        internal static readonly Float128 InvSqrtTwoPiValue = new(0.3989422804014327, -2.49232720227773e-17);
        internal static readonly Float128 LnPiValue = new(1.1447298858494002, 1.0265951162707826e-17);
        internal static readonly Float128 LnTwoPiValue = new(1.8378770664093456, -7.756588316134483e-17);
        internal static readonly Float128 LnSqrtTwoPiValue = new(0.9189385332046728, -3.8782941580672414e-17);
        internal static readonly Float128 InvEValue = new(0.36787944117144233, -1.2428753672788363e-17);
        internal static readonly Float128 SqrtEValue = new(1.6487212707001282, -4.731568479435833e-17);
        internal static readonly Float128 Ln3Value = new(1.0986122886681098, -9.07129723500153e-17);
        internal static readonly Float128 Log10Of2Value = new(0.3010299956639812, -2.8037281277851704e-18);
        internal static readonly Float128 Log2Of10Value = new(3.321928094887362, 1.661617516973592e-16);
        internal static readonly Float128 Log2Of3Value = new(1.584962500721156, 1.0579781240112554e-16);
        internal static readonly Float128 InvSqrt2Value = new(0.7071067811865476, -4.833646656726457e-17);
        internal static readonly Float128 Sqrt3Value = new(1.7320508075688772, 1.0035084221806903e-16);
        internal static readonly Float128 InvSqrt3Value = new(0.5773502691896257, 3.3450280739356345e-17);
        internal static readonly Float128 Sqrt3Over2Value = new(0.8660254037844386, 5.0175421109034514e-17);
        internal static readonly Float128 Sqrt5Value = new(2.23606797749979, -1.0864230407365012e-16);
        internal static readonly Float128 Sqrt10Value = new(3.1622776601683795, -1.9078816970716603e-16);
        internal static readonly Float128 Cbrt2Value = new(1.2599210498948732, -2.589933375300507e-17);
        internal static readonly Float128 Cbrt3Value = new(1.4422495703074083, 8.054912676113687e-17);
        internal static readonly Float128 GoldenRatioValue = new(1.618033988749895, -5.432115203682506e-17);
        internal static readonly Float128 InvGoldenRatioValue = new(0.6180339887498949, -5.432115203682506e-17);
        internal static readonly Float128 EulerGammaValue = new(0.5772156649015329, -4.942915152430645e-18);
        internal static readonly Float128 CatalanValue = new(0.915965594177219, 3.747558421514984e-18);
        internal static readonly Float128 AperyValue = new(1.2020569031595942, 4.875891010379532e-17);

        #endregion

        #region Public constants

        /// <summary>Pi / 3 = 1.0471975511965977461542144610931676280657...</summary>
        public static Float128 PiOver3 => PiOver3Value;

        /// <summary>Pi / 6 = 0.5235987755982988730771072305465838140328...</summary>
        public static Float128 PiOver6 => PiOver6Value;

        /// <summary>Pi / 180 (degrees to radians factor) = 0.0174532925199432957692369076848861271344...</summary>
        public static Float128 PiOver180 => PiOver180Value;

        /// <summary>180 / Pi (radians to degrees factor) = 57.295779513082320876798154814105170332405...</summary>
        public static Float128 RadiansToDegreesFactor => RadiansToDegreesFactorValue;

        /// <summary>1 / Pi = 0.3183098861837906715377675267450287240689...</summary>
        public static Float128 InvPi => InvPiValue;

        /// <summary>1 / (2 Pi) = 0.1591549430918953357688837633725143620344...</summary>
        public static Float128 InvTwoPi => InvTwoPiValue;

        /// <summary>2 / Pi = 0.6366197723675813430755350534900574481378...</summary>
        public static Float128 TwoOverPi => TwoOverPiValue;

        /// <summary>4 / Pi = 1.2732395447351626861510701069801148962756...</summary>
        public static Float128 FourOverPi => FourOverPiValue;

        /// <summary>Pi^2 = 9.8696044010893586188344909998761511353136...</summary>
        public static Float128 PiSquared => PiSquaredValue;

        /// <summary>sqrt(Pi) = 1.7724538509055160272981674833411451827975...</summary>
        public static Float128 SqrtPi => SqrtPiValue;

        /// <summary>1 / sqrt(Pi) = 0.5641895835477562869480794515607725858440...</summary>
        public static Float128 InvSqrtPi => InvSqrtPiValue;

        /// <summary>2 / sqrt(Pi) (erf normalization) = 1.1283791670955125738961589031215451716881...</summary>
        public static Float128 TwoOverSqrtPi => TwoOverSqrtPiValue;

        /// <summary>sqrt(2 Pi) = 2.5066282746310005024157652848110452530069...</summary>
        public static Float128 SqrtTwoPi => SqrtTwoPiValue;

        /// <summary>1 / sqrt(2 Pi) (normal density factor) = 0.3989422804014326779399460599343818684758...</summary>
        public static Float128 InvSqrtTwoPi => InvSqrtTwoPiValue;

        /// <summary>ln(Pi) = 1.1447298858494001741434273513530587116472...</summary>
        public static Float128 LnPi => LnPiValue;

        /// <summary>ln(2 Pi) = 1.8378770664093454835606594728112352797227...</summary>
        public static Float128 LnTwoPi => LnTwoPiValue;

        /// <summary>ln(sqrt(2 Pi)) (Stirling series constant) = 0.9189385332046727417803297364056176398613...</summary>
        public static Float128 LnSqrtTwoPi => LnSqrtTwoPiValue;

        /// <summary>1 / e = 0.3678794411714423215955237701614608674458...</summary>
        public static Float128 InvE => InvEValue;

        /// <summary>sqrt(e) = 1.6487212707001281468486507878141635716537...</summary>
        public static Float128 SqrtE => SqrtEValue;

        /// <summary>ln(3) = 1.0986122886681096913952452369225257046474...</summary>
        public static Float128 Ln3 => Ln3Value;

        /// <summary>log10(2) = 0.3010299956639811952137388947244930267681...</summary>
        public static Float128 Log10Of2 => Log10Of2Value;

        /// <summary>log2(10) = 3.3219280948873623478703194294893901758648...</summary>
        public static Float128 Log2Of10 => Log2Of10Value;

        /// <summary>log2(3) = 1.5849625007211561814537389439478165087598...</summary>
        public static Float128 Log2Of3 => Log2Of3Value;

        /// <summary>1 / sqrt(2) = sqrt(1/2) = 0.7071067811865475244008443621048490392848...</summary>
        public static Float128 InvSqrt2 => InvSqrt2Value;

        /// <summary>sqrt(3) = 1.7320508075688772935274463415058723669428...</summary>
        public static Float128 Sqrt3 => Sqrt3Value;

        /// <summary>1 / sqrt(3) = 0.5773502691896257645091487805019574556476...</summary>
        public static Float128 InvSqrt3 => InvSqrt3Value;

        /// <summary>sqrt(3) / 2 = sin(Pi/3) = 0.8660254037844386467637231707529361834714...</summary>
        public static Float128 Sqrt3Over2 => Sqrt3Over2Value;

        /// <summary>sqrt(5) = 2.2360679774997896964091736687312762354406...</summary>
        public static Float128 Sqrt5 => Sqrt5Value;

        /// <summary>sqrt(10) = 3.1622776601683793319988935444327185337195...</summary>
        public static Float128 Sqrt10 => Sqrt10Value;

        /// <summary>2^(1/3) = 1.2599210498948731647672106072782283505702...</summary>
        public static Float128 Cbrt2 => Cbrt2Value;

        /// <summary>3^(1/3) = 1.4422495703074083823216383107801095883918...</summary>
        public static Float128 Cbrt3 => Cbrt3Value;

        /// <summary>(1 + sqrt(5)) / 2 = 1.6180339887498948482045868343656381177203...</summary>
        public static Float128 GoldenRatio => GoldenRatioValue;

        /// <summary>1 / golden ratio = golden ratio - 1 = 0.6180339887498948482045868343656381177203...</summary>
        public static Float128 InvGoldenRatio => InvGoldenRatioValue;

        /// <summary>Euler-Mascheroni constant gamma = 0.5772156649015328606065120900824024310421...</summary>
        public static Float128 EulerGamma => EulerGammaValue;

        /// <summary>Catalan's constant G = 0.9159655941772190150546035149323841107741...</summary>
        public static Float128 Catalan => CatalanValue;

        /// <summary>Apery's constant zeta(3) = 1.2020569031595942853997381615114499907649...</summary>
        public static Float128 Apery => AperyValue;

        #endregion
    }
}
