namespace GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256
{
    /// <summary>
    /// Additional mathematical constants for <see cref="Float256"/>, each rounded to the nearest
    /// 4-component expansion of the exact value (computed with 420-digit arithmetic; relative
    /// error below 2^-212). Pi, Tau, TwoPi, PiOver2, PiOver4, ThreePiOver4, E, Ln2, Ln10,
    /// Log2E, Log10E and Sqrt2 are defined in Float256.Functions.cs.
    /// </summary>
    public readonly partial struct Float256
    {
        #region Constant values

        internal static readonly Float256 PiOver3Value = new(1.0471975511965979, -1.072081766451091e-16, -9.982566032394464e-34, -7.6956153601821505e-50);
        internal static readonly Float256 PiOver6Value = new(0.5235987755982989, -5.360408832255455e-17, -4.991283016197232e-34, -3.8478076800910752e-50);
        internal static readonly Float256 PiOver180Value = new(0.017453292519943295, 2.9486522708701687e-19, -1.3427726813345382e-35, 1.4287195201881262e-52);
        internal static readonly Float256 RadiansToDegreesFactorValue = new(57.29577951308232, -1.9878495670576283e-15, -1.6833394980391744e-31, -5.5659577936984464e-49);
        internal static readonly Float256 InvPiValue = new(0.3183098861837907, -1.9678676675182486e-17, -1.0721436282893004e-33, 8.053563926594112e-50);
        internal static readonly Float256 InvTwoPiValue = new(0.15915494309189535, -9.839338337591243e-18, -5.360718141446502e-34, 4.026781963297056e-50);
        internal static readonly Float256 TwoOverPiValue = new(0.6366197723675814, -3.935735335036497e-17, -2.1442872565786008e-33, 1.6107127853188224e-49);
        internal static readonly Float256 FourOverPiValue = new(1.2732395447351628, -7.871470670072994e-17, -4.2885745131572016e-33, 3.2214255706376448e-49);
        internal static readonly Float256 PiSquaredValue = new(9.869604401089358, 6.265295508739711e-16, 3.730017701459809e-32, -1.3336037774250844e-48);
        internal static readonly Float256 SqrtPiValue = new(1.772453850905516, -7.666586499825799e-17, -1.3058334907945429e-33, -2.6110142087827155e-50);
        internal static readonly Float256 InvSqrtPiValue = new(0.5641895835477563, 7.66772980658294e-18, -2.382842298346843e-34, -1.0038973308276315e-50);
        internal static readonly Float256 TwoOverSqrtPiValue = new(1.1283791670955126, 1.533545961316588e-17, -4.765684596693686e-34, -2.007794661655263e-50);
        internal static readonly Float256 SqrtTwoPiValue = new(2.5066282746310007, -1.8328579980459167e-16, -7.345337700682643e-33, 5.880128511846697e-50);
        internal static readonly Float256 InvSqrtTwoPiValue = new(0.3989422804014327, -2.49232720227773e-17, -3.424925447729621e-34, 3.080222938252878e-51);
        internal static readonly Float256 LnPiValue = new(1.1447298858494002, 1.0265951162707826e-17, -1.3722612652165766e-34, 1.054882475902641e-50);
        internal static readonly Float256 LnTwoPiValue = new(1.8378770664093456, -7.756588316134483e-17, -2.647943193699614e-33, 1.0301720873743368e-49);
        internal static readonly Float256 LnSqrtTwoPiValue = new(0.9189385332046728, -3.8782941580672414e-17, -1.323971596849807e-33, 5.150860436871684e-50);
        internal static readonly Float256 InvEValue = new(0.36787944117144233, -1.2428753672788363e-17, -5.830044851072742e-34, -2.8267977849017436e-50);
        internal static readonly Float256 SqrtEValue = new(1.6487212707001282, -4.731568479435833e-17, -2.3158591640901675e-33, 5.090028475491999e-50);
        internal static readonly Float256 Ln3Value = new(1.0986122886681098, -9.07129723500153e-17, -8.691436473170396e-34, -2.1710424572401075e-50);
        internal static readonly Float256 Log10Of2Value = new(0.3010299956639812, -2.8037281277851704e-18, 5.471948402314639e-35, 5.1051389831070925e-51);
        internal static readonly Float256 Log2Of10Value = new(3.321928094887362, 1.661617516973592e-16, 1.2215512178458181e-32, 5.9551189702782496e-49);
        internal static readonly Float256 Log2Of3Value = new(1.584962500721156, 1.0579781240112554e-16, 2.2492882933439365e-33, 9.18103916071818e-50);
        internal static readonly Float256 InvSqrt2Value = new(0.7071067811865476, -4.833646656726457e-17, 2.0693376543497068e-33, 2.4677734957341755e-50);
        internal static readonly Float256 Sqrt3Value = new(1.7320508075688772, 1.0035084221806903e-16, -1.4959542475733896e-33, 5.306147563296169e-50);
        internal static readonly Float256 InvSqrt3Value = new(0.5773502691896257, 3.3450280739356345e-17, -2.552976689870848e-33, -1.5336978290157996e-49);
        internal static readonly Float256 Sqrt3Over2Value = new(0.8660254037844386, 5.0175421109034514e-17, -7.479771237866948e-34, 2.6530737816480847e-50);
        internal static readonly Float256 Sqrt5Value = new(2.23606797749979, -1.0864230407365012e-16, 5.308650416763131e-33, -6.609983995004216e-50);
        internal static readonly Float256 Sqrt10Value = new(3.1622776601683795, -1.9078816970716603e-16, 1.0783170282243088e-32, -3.2607613878833047e-49);
        internal static readonly Float256 Cbrt2Value = new(1.2599210498948732, -2.589933375300507e-17, 9.727808156156372e-34, 5.932267471174278e-50);
        internal static readonly Float256 Cbrt3Value = new(1.4422495703074083, 8.054912676113687e-17, -2.618247242901536e-33, -2.824357315193686e-50);
        internal static readonly Float256 GoldenRatioValue = new(1.618033988749895, -5.432115203682506e-17, 2.6543252083815655e-33, -3.304991997502108e-50);
        internal static readonly Float256 InvGoldenRatioValue = new(0.6180339887498949, -5.432115203682506e-17, 2.6543252083815655e-33, -3.304991997502108e-50);
        internal static readonly Float256 EulerGammaValue = new(0.5772156649015329, -4.942915152430645e-18, -2.322111740706957e-34, 1.7004947433810964e-50);
        internal static readonly Float256 CatalanValue = new(0.915965594177219, 3.747558421514984e-18, -2.2812159066741463e-34, 4.7086394050266475e-51);
        internal static readonly Float256 AperyValue = new(1.2020569031595942, 4.875891010379532e-17, -2.985864108294299e-33, -3.0535799842450755e-50);

        #endregion

        #region Public constants

        /// <summary>Pi / 3 = 1.0471975511965977461542144610931676280657...</summary>
        public static Float256 PiOver3 => PiOver3Value;

        /// <summary>Pi / 6 = 0.5235987755982988730771072305465838140328...</summary>
        public static Float256 PiOver6 => PiOver6Value;

        /// <summary>Pi / 180 (degrees to radians factor) = 0.0174532925199432957692369076848861271344...</summary>
        public static Float256 PiOver180 => PiOver180Value;

        /// <summary>180 / Pi (radians to degrees factor) = 57.295779513082320876798154814105170332405...</summary>
        public static Float256 RadiansToDegreesFactor => RadiansToDegreesFactorValue;

        /// <summary>1 / Pi = 0.3183098861837906715377675267450287240689...</summary>
        public static Float256 InvPi => InvPiValue;

        /// <summary>1 / (2 Pi) = 0.1591549430918953357688837633725143620344...</summary>
        public static Float256 InvTwoPi => InvTwoPiValue;

        /// <summary>2 / Pi = 0.6366197723675813430755350534900574481378...</summary>
        public static Float256 TwoOverPi => TwoOverPiValue;

        /// <summary>4 / Pi = 1.2732395447351626861510701069801148962756...</summary>
        public static Float256 FourOverPi => FourOverPiValue;

        /// <summary>Pi^2 = 9.8696044010893586188344909998761511353136...</summary>
        public static Float256 PiSquared => PiSquaredValue;

        /// <summary>sqrt(Pi) = 1.7724538509055160272981674833411451827975...</summary>
        public static Float256 SqrtPi => SqrtPiValue;

        /// <summary>1 / sqrt(Pi) = 0.5641895835477562869480794515607725858440...</summary>
        public static Float256 InvSqrtPi => InvSqrtPiValue;

        /// <summary>2 / sqrt(Pi) (erf normalization) = 1.1283791670955125738961589031215451716881...</summary>
        public static Float256 TwoOverSqrtPi => TwoOverSqrtPiValue;

        /// <summary>sqrt(2 Pi) = 2.5066282746310005024157652848110452530069...</summary>
        public static Float256 SqrtTwoPi => SqrtTwoPiValue;

        /// <summary>1 / sqrt(2 Pi) (normal density factor) = 0.3989422804014326779399460599343818684758...</summary>
        public static Float256 InvSqrtTwoPi => InvSqrtTwoPiValue;

        /// <summary>ln(Pi) = 1.1447298858494001741434273513530587116472...</summary>
        public static Float256 LnPi => LnPiValue;

        /// <summary>ln(2 Pi) = 1.8378770664093454835606594728112352797227...</summary>
        public static Float256 LnTwoPi => LnTwoPiValue;

        /// <summary>ln(sqrt(2 Pi)) (Stirling series constant) = 0.9189385332046727417803297364056176398613...</summary>
        public static Float256 LnSqrtTwoPi => LnSqrtTwoPiValue;

        /// <summary>1 / e = 0.3678794411714423215955237701614608674458...</summary>
        public static Float256 InvE => InvEValue;

        /// <summary>sqrt(e) = 1.6487212707001281468486507878141635716537...</summary>
        public static Float256 SqrtE => SqrtEValue;

        /// <summary>ln(3) = 1.0986122886681096913952452369225257046474...</summary>
        public static Float256 Ln3 => Ln3Value;

        /// <summary>log10(2) = 0.3010299956639811952137388947244930267681...</summary>
        public static Float256 Log10Of2 => Log10Of2Value;

        /// <summary>log2(10) = 3.3219280948873623478703194294893901758648...</summary>
        public static Float256 Log2Of10 => Log2Of10Value;

        /// <summary>log2(3) = 1.5849625007211561814537389439478165087598...</summary>
        public static Float256 Log2Of3 => Log2Of3Value;

        /// <summary>1 / sqrt(2) = sqrt(1/2) = 0.7071067811865475244008443621048490392848...</summary>
        public static Float256 InvSqrt2 => InvSqrt2Value;

        /// <summary>sqrt(3) = 1.7320508075688772935274463415058723669428...</summary>
        public static Float256 Sqrt3 => Sqrt3Value;

        /// <summary>1 / sqrt(3) = 0.5773502691896257645091487805019574556476...</summary>
        public static Float256 InvSqrt3 => InvSqrt3Value;

        /// <summary>sqrt(3) / 2 = sin(Pi/3) = 0.8660254037844386467637231707529361834714...</summary>
        public static Float256 Sqrt3Over2 => Sqrt3Over2Value;

        /// <summary>sqrt(5) = 2.2360679774997896964091736687312762354406...</summary>
        public static Float256 Sqrt5 => Sqrt5Value;

        /// <summary>sqrt(10) = 3.1622776601683793319988935444327185337195...</summary>
        public static Float256 Sqrt10 => Sqrt10Value;

        /// <summary>2^(1/3) = 1.2599210498948731647672106072782283505702...</summary>
        public static Float256 Cbrt2 => Cbrt2Value;

        /// <summary>3^(1/3) = 1.4422495703074083823216383107801095883918...</summary>
        public static Float256 Cbrt3 => Cbrt3Value;

        /// <summary>(1 + sqrt(5)) / 2 = 1.6180339887498948482045868343656381177203...</summary>
        public static Float256 GoldenRatio => GoldenRatioValue;

        /// <summary>1 / golden ratio = golden ratio - 1 = 0.6180339887498948482045868343656381177203...</summary>
        public static Float256 InvGoldenRatio => InvGoldenRatioValue;

        /// <summary>Euler-Mascheroni constant gamma = 0.5772156649015328606065120900824024310421...</summary>
        public static Float256 EulerGamma => EulerGammaValue;

        /// <summary>Catalan's constant G = 0.9159655941772190150546035149323841107741...</summary>
        public static Float256 Catalan => CatalanValue;

        /// <summary>Apery's constant zeta(3) = 1.2020569031595942853997381615114499907649...</summary>
        public static Float256 Apery => AperyValue;

        #endregion
    }
}
