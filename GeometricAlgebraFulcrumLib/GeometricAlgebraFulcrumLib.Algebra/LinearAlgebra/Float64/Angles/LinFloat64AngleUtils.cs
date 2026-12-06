using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Basis;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space4D;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Random;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;

public static class LinFloat64AngleUtils
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double DegreesToRadians(this int angleInDegrees)
    {
        return angleInDegrees * LinFloat64AngleExtensions.DegreeToRadianFactor;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double DegreesToRadians(this uint angleInDegrees)
    {
        return angleInDegrees * LinFloat64AngleExtensions.DegreeToRadianFactor;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double DegreesToRadians(this long angleInDegrees)
    {
        return angleInDegrees * LinFloat64AngleExtensions.DegreeToRadianFactor;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double DegreesToRadians(this ulong angleInDegrees)
    {
        return angleInDegrees * LinFloat64AngleExtensions.DegreeToRadianFactor;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double DegreesToRadians(this float angleInDegrees)
    {
        return angleInDegrees * LinFloat64AngleExtensions.DegreeToRadianFactor;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double DegreesToRadians(this double angleInDegrees)
    {
        return angleInDegrees * LinFloat64AngleExtensions.DegreeToRadianFactor;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double RadiansToDegrees(this float angle)
    {
        return angle * LinFloat64AngleExtensions.RadianToDegreeFactor;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double RadiansToDegrees(this double angle)
    {
        return angle * LinFloat64AngleExtensions.RadianToDegreeFactor;
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToRadiansSin(this double cosAngle, bool isSinPositive = true)
    {
        Debug.Assert(cosAngle is >= -1 and <= 1);
        
        var sinAngle = Math.Sqrt(1d - cosAngle * cosAngle);
        return isSinPositive ? sinAngle : -sinAngle;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToRadiansTan(this double cosAngle, bool isSinPositive = true)
    {
        Debug.Assert(cosAngle is >= -1 and <= 1);
        
        var sinAngle = Math.Sqrt(1d - cosAngle * cosAngle);
        if (!isSinPositive) sinAngle = -sinAngle;
        return sinAngle / cosAngle;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToHalfRadiansCos(this double cosAngle)
    {
        Debug.Assert(cosAngle is >= -1 and <= 1);

        return Math.Sqrt((1 + cosAngle) / 2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToHalfRadiansSin(this double cosAngle)
    {
        Debug.Assert(cosAngle is >= -1 and <= 1);

        return Math.Sqrt((1 - cosAngle) / 2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToHalfRadiansTan(this double cosAngle)
    {
        Debug.Assert(cosAngle is >= -1 and <= 1);

        return Math.Sqrt((1 - cosAngle) / (1 + cosAngle));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Pair<double> CosToHalfRadiansCosSin(this double cosAngle)
    {
        Debug.Assert(cosAngle is >= -1 and <= 1);

        return new Pair<double>(
            Math.Sqrt((1 + cosAngle) / 2),
            Math.Sqrt((1 - cosAngle) / 2)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToDoubleRadiansCos(this double cosAngle)
    {
        Debug.Assert(cosAngle is >= -1 and <= 1);

        return 2 * cosAngle * cosAngle - 1;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToDoubleRadiansSin(this double cosAngle, bool isSinPositive = true)
    {
        Debug.Assert(cosAngle is >= -1 and <= 1);
        
        var sinAngle = Math.Sqrt(1d - cosAngle * cosAngle);
        if (!isSinPositive) sinAngle = -sinAngle;
        return 2d * cosAngle * sinAngle;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToDoubleRadiansTan(this double cosAngle, bool isSinPositive = true)
    {
        Debug.Assert(cosAngle is >= -1 and <= 1);
        
        var sinAngle = Math.Sqrt(1d - cosAngle * cosAngle);
        if (!isSinPositive) sinAngle = -sinAngle;
        
        var cosDoubleRadians = 2d * cosAngle * cosAngle - 1d;
        var sinDoubleRadians = 2d * cosAngle * sinAngle;

        return sinDoubleRadians / cosDoubleRadians;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Pair<double> CosToDoubleRadiansCosSin(this double cosAngle, bool isSinPositive = true)
    {
        Debug.Assert(cosAngle is >= -1 and <= 1);
        
        var sinAngle = Math.Sqrt(1d - cosAngle * cosAngle);
        if (!isSinPositive) sinAngle = -sinAngle;

        var cosDoubleRadians = 2d * cosAngle * cosAngle - 1d;
        var sinDoubleRadians = 2d * cosAngle * sinAngle;

        return new Pair<double>(cosDoubleRadians, sinDoubleRadians);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToTripleRadiansCos(this double cosAngle)
    {
        Debug.Assert(cosAngle is >= -1 and <= 1);

        return (4 * cosAngle * cosAngle - 3) * cosAngle;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToTripleRadiansSin(this double cosAngle)
    {
        Debug.Assert(cosAngle is >= -1 and <= 1);

        return cosAngle.CosToRadiansSin().SinToTripleRadiansSin();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToTripleRadiansTan(this double cosAngle)
    {
        Debug.Assert(cosAngle is >= -1 and <= 1);

        return cosAngle.CosToTripleRadiansSin() / 
               cosAngle.CosToTripleRadiansCos();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Pair<double> CosToTripleRadiansCosSin(this double cosAngle)
    {
        Debug.Assert(cosAngle is >= -1 and <= 1);

        return new Pair<double>(
            cosAngle.CosToTripleRadiansCos(), 
            cosAngle.CosToTripleRadiansSin()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToRadiansCos(this double sinAngle, bool isCosPositive = true)
    {
        Debug.Assert(sinAngle is >= -1 and <= 1);
        
        var cosAngle = Math.Sqrt(1d - sinAngle * sinAngle);
        return isCosPositive ? cosAngle : -cosAngle;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToRadiansTan(this double sinAngle, bool isCosPositive = true)
    {
        Debug.Assert(sinAngle is >= -1 and <= 1);
        
        var cosAngle = Math.Sqrt(1d - sinAngle * sinAngle);
        if (!isCosPositive) cosAngle = -cosAngle;
        return sinAngle / cosAngle;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToHalfRadiansCos(this double sinAngle)
    {
        Debug.Assert(sinAngle is >= -1 and <= 1);

        return sinAngle.SinToRadiansCos().CosToHalfRadiansCos();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToHalfRadiansSin(this double sinAngle)
    {
        Debug.Assert(sinAngle is >= -1 and <= 1);

        return sinAngle.SinToRadiansCos().CosToHalfRadiansSin();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToHalfRadiansTan(this double sinAngle)
    {
        Debug.Assert(sinAngle is >= -1 and <= 1);

        return sinAngle.SinToRadiansCos().CosToHalfRadiansTan();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Pair<double> SinToHalfRadiansCosSin(this double sinAngle)
    {
        Debug.Assert(sinAngle is >= -1 and <= 1);

        return sinAngle.SinToRadiansCos().CosToHalfRadiansCosSin();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToDoubleRadiansCos(this double sinAngle)
    {
        Debug.Assert(sinAngle is >= -1 and <= 1);

        return 1 - 2 * sinAngle * sinAngle;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToDoubleRadiansSin(this double sinAngle, bool isCosPositive = true)
    {
        Debug.Assert(sinAngle is >= -1 and <= 1);
        
        var cosAngle = Math.Sqrt(1d - sinAngle * sinAngle);
        if (!isCosPositive) cosAngle = -cosAngle;
        return 2d * sinAngle * cosAngle;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToDoubleRadiansTan(this double sinAngle, bool isCosPositive = true)
    {
        Debug.Assert(sinAngle is >= -1 and <= 1);
        
        var cosAngle = Math.Sqrt(1d - sinAngle * sinAngle);
        if (!isCosPositive) cosAngle = -cosAngle;

        var cosDoubleRadians = 1d - 2d * sinAngle * sinAngle;
        var sinDoubleRadians = 2d * sinAngle * cosAngle;

        return sinDoubleRadians / cosDoubleRadians;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Pair<double> SinToDoubleRadiansCosSin(this double sinAngle, bool isCosPositive = true)
    {
        Debug.Assert(sinAngle is >= -1 and <= 1);
        
        var cosAngle = Math.Sqrt(1d - sinAngle * sinAngle);
        if (!isCosPositive) cosAngle = -cosAngle;

        var cosDoubleRadians = 1d - 2d * sinAngle * sinAngle;
        var sinDoubleRadians = 2d * sinAngle * cosAngle;

        return new Pair<double>(cosDoubleRadians, sinDoubleRadians);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToTripleRadiansCos(this double sinAngle)
    {
        Debug.Assert(sinAngle is >= -1 and <= 1);

        return sinAngle.SinToRadiansCos().CosToTripleRadiansCos();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToTripleRadiansSin(this double sinAngle)
    {
        Debug.Assert(sinAngle is >= -1 and <= 1);

        return (3 - 4 * sinAngle * sinAngle) * sinAngle;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToTripleRadiansTan(this double sinAngle)
    {
        Debug.Assert(sinAngle is >= -1 and <= 1);

        return sinAngle.SinToTripleRadiansSin() / 
               sinAngle.SinToTripleRadiansCos();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Pair<double> SinToTripleRadiansCosSin(this double sinAngle)
    {
        Debug.Assert(sinAngle is >= -1 and <= 1);

        return new Pair<double>(
            sinAngle.SinToTripleRadiansCos(), 
            sinAngle.SinToTripleRadiansSin()
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double TanToRadiansCos(this double angleTan)
    {
        // For the principal branch [-pi/2, pi/2], Cosine is strictly positive
        return 1d / Math.Sqrt(1d + angleTan * angleTan);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double TanToRadiansSin(this double angleTan)
    {
        return angleTan / Math.Sqrt(1d + angleTan * angleTan);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Pair<double> TanToRadiansCosSin(this double angleTan)
    {
        var cosValue = 1d / Math.Sqrt(1d + angleTan * angleTan);
        var sinValue = angleTan * cosValue;

        return new Pair<double>(cosValue, sinValue);
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double TanSquaredToRadiansCos(this double angleTanSquared)
    {
        return 1 / Math.Sqrt(1 + angleTanSquared);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double TanSquaredToRadiansSin(this double angleTanSquared)
    {
        return Math.Sqrt(angleTanSquared / (1 + angleTanSquared));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Pair<double> TanSquaredToRadiansCosSin(this double angleTanSquared)
    {
        var cosValue = 1 / Math.Sqrt(1 + angleTanSquared);
        var sinValue = Math.Sqrt(angleTanSquared / (1 + angleTanSquared));

        return new Pair<double>(cosValue, sinValue);
    }
    
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double TanToDoubleRadiansCos(this double angleTan)
    {
        var angleTanSquared = angleTan * angleTan;

        return (1 - angleTanSquared) / (1 + angleTanSquared);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double TanToDoubleRadiansSin(this double angleTan)
    {
        var angleTanSquared = angleTan * angleTan;

        return 2 * angleTan / (1 + angleTanSquared);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double TanToDoubleRadiansTan(this double angleTan)
    {
        return 2 * angleTan / (1 - angleTan * angleTan);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Pair<double> TanToDoubleRadiansCosSin(this double angleTan)
    {
        var angleTanSquared = angleTan * angleTan;
        var cosValue = (1 - angleTanSquared) / (1 + angleTanSquared);
        var sinValue = 2 * angleTan / (1 + angleTanSquared);

        return new Pair<double>(cosValue, sinValue);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToRadiansSin(this IFloat64Scalar cosAngle)
    {
        return cosAngle.ScalarValue.CosToRadiansSin();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToRadiansTan(this IFloat64Scalar cosAngle)
    {
        return cosAngle.ScalarValue.CosToRadiansTan();
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToHalfRadiansCos(this IFloat64Scalar cosAngle)
    {
        return cosAngle.ScalarValue.CosToHalfRadiansCos();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToHalfRadiansSin(this IFloat64Scalar cosAngle)
    {
        return cosAngle.ScalarValue.CosToHalfRadiansSin();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToHalfRadiansTan(this IFloat64Scalar cosAngle)
    {
        return cosAngle.ScalarValue.CosToHalfRadiansTan();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D CosToHalfRadiansCosSin(this IFloat64Scalar cosAngle)
    {
        return cosAngle.ScalarValue.CosToHalfRadiansCosSin().ToLinVector2D();
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToDoubleRadiansCos(this IFloat64Scalar cosAngle)
    {
        return cosAngle.ScalarValue.CosToDoubleRadiansCos();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToDoubleRadiansSin(this IFloat64Scalar cosAngle)
    {
        return cosAngle.ScalarValue.CosToDoubleRadiansSin();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToDoubleRadiansTan(this IFloat64Scalar cosAngle)
    {
        return cosAngle.ScalarValue.CosToDoubleRadiansTan();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D CosToDoubleRadiansCosSin(this IFloat64Scalar cosAngle)
    {
        return cosAngle.ScalarValue.CosToDoubleRadiansCosSin().ToLinVector2D();
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToTripleRadiansCos(this IFloat64Scalar cosAngle)
    {
        return cosAngle.ScalarValue.CosToTripleRadiansCos();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToTripleRadiansSin(this IFloat64Scalar cosAngle)
    {
        return cosAngle.ScalarValue.CosToTripleRadiansSin();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double CosToTripleRadiansTan(this IFloat64Scalar cosAngle)
    {
        return cosAngle.ScalarValue.CosToTripleRadiansTan();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D CosToTripleRadiansCosSin(this IFloat64Scalar cosAngle)
    {
        return cosAngle.ScalarValue.CosToTripleRadiansCosSin().ToLinVector2D();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToRadiansCos(this IFloat64Scalar sinAngle)
    {
        return sinAngle.ScalarValue.SinToRadiansCos();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToRadiansTan(this IFloat64Scalar sinAngle)
    {
        return sinAngle.ScalarValue.SinToRadiansTan();
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToHalfRadiansCos(this IFloat64Scalar sinAngle)
    {
        return sinAngle.ScalarValue.SinToHalfRadiansCos();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToHalfRadiansSin(this IFloat64Scalar sinAngle)
    {
        return sinAngle.ScalarValue.SinToHalfRadiansSin();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToHalfRadiansTan(this IFloat64Scalar sinAngle)
    {
        return sinAngle.ScalarValue.SinToHalfRadiansTan();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D SinToHalfRadiansCosSin(this IFloat64Scalar sinAngle)
    {
        return sinAngle.ScalarValue.SinToHalfRadiansCosSin().ToLinVector2D();
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToDoubleRadiansCos(this IFloat64Scalar sinAngle)
    {
        return sinAngle.ScalarValue.SinToDoubleRadiansCos();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToDoubleRadiansSin(this IFloat64Scalar sinAngle)
    {
        return sinAngle.ScalarValue.SinToDoubleRadiansSin();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToDoubleRadiansTan(this IFloat64Scalar sinAngle)
    {
        return sinAngle.ScalarValue.SinToDoubleRadiansTan();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D SinToDoubleRadiansCosSin(this IFloat64Scalar sinAngle)
    {
        return sinAngle.ScalarValue.SinToDoubleRadiansCosSin().ToLinVector2D();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToTripleRadiansCos(this IFloat64Scalar sinAngle)
    {
        return sinAngle.ScalarValue.SinToTripleRadiansCos();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToTripleRadiansSin(this IFloat64Scalar sinAngle)
    {
        return sinAngle.ScalarValue.SinToTripleRadiansSin();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double SinToTripleRadiansTan(this IFloat64Scalar sinAngle)
    {
        return sinAngle.ScalarValue.SinToTripleRadiansTan();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D SinToTripleRadiansCosSin(this IFloat64Scalar sinAngle)
    {
        return sinAngle.ScalarValue.SinToTripleRadiansCosSin().ToLinVector2D();
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double TanToRadiansCos(this IFloat64Scalar tanAngle)
    {
        return tanAngle.ScalarValue.TanToRadiansCos();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double TanToRadiansSin(this IFloat64Scalar tanAngle)
    {
        return tanAngle.ScalarValue.TanToRadiansSin();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D TanToRadiansCosSin(this IFloat64Scalar tanAngle)
    {
        return tanAngle.ScalarValue.TanToRadiansCosSin().ToLinVector2D();
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double TanSquaredToRadiansCos(this IFloat64Scalar angleTanSquared)
    {
        return angleTanSquared.ScalarValue.TanSquaredToRadiansCos();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double TanSquaredToRadiansSin(this IFloat64Scalar angleTanSquared)
    {
        return angleTanSquared.ScalarValue.TanSquaredToRadiansSin();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D TanSquaredToRadiansCosSin(this IFloat64Scalar angleTanSquared)
    {
        return angleTanSquared.ScalarValue.TanSquaredToRadiansCosSin().ToLinVector2D();
    }
    
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double TanToDoubleRadiansCos(this IFloat64Scalar angleTan)
    {
        return angleTan.ScalarValue.TanToDoubleRadiansCos();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double TanToDoubleRadiansSin(this IFloat64Scalar angleTan)
    {
        return angleTan.ScalarValue.TanToDoubleRadiansSin();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector2D TanToDoubleRadiansCosSin(this IFloat64Scalar angleTan)
    {
        return angleTan.ScalarValue.TanToDoubleRadiansCosSin().ToLinVector2D();
    }


    public static double GetRadians(this LinAngleRange range, double angleInRadians)
    {
        // Pre-normalize geometrically to [0, 2PI)
        var radians = angleInRadians % LinFloat64AngleExtensions.PiTimes2;
        if (radians < 0) 
            radians += LinFloat64AngleExtensions.PiTimes2;

        return range switch
        {
            LinAngleRange.Positive360 => radians,
            LinAngleRange.Negative360 => radians > 0d ? radians - LinFloat64AngleExtensions.PiTimes2 : 0d,
            LinAngleRange.Symmetric180 => radians > LinFloat64AngleExtensions.Pi 
                ? radians - LinFloat64AngleExtensions.PiTimes2 
                : radians,
            LinAngleRange.Symmetric360 => angleInRadians % LinFloat64AngleExtensions.PiTimes2, // Range strictly (-2Pi, 2Pi)
            _ => angleInRadians
        };
    }

    public static double GetDegrees(this LinAngleRange range, double angleInDegrees)
    {
        // Pre-normalize geometrically to [0, 360)
        var degrees = angleInDegrees % 360d;
        if (degrees < 0) 
            degrees += 360d;

        return range switch
        {
            LinAngleRange.Positive360 => degrees,
            LinAngleRange.Negative360 => degrees > 0d ? degrees - 360d : 0d,
            LinAngleRange.Symmetric180 => degrees > 180d ? degrees - 360d : degrees,
            LinAngleRange.Symmetric360 => angleInDegrees % 360d, // Range strictly (-360, 360)
            _ => angleInDegrees
        };
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle GetDirectedAngleFromRadians(this LinAngleRange range, double angleInRadians)
    {
        var radians = range.GetRadians(angleInRadians);

        return LinFloat64DirectedAngle.FromRadians(radians);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle GetDirectedAngleFromDegrees(this LinAngleRange range, double angleInDegrees)
    {
        var radians = range.GetDegrees(angleInDegrees);

        return LinFloat64DirectedAngle.FromDegrees(radians);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetPolarAngleFromRadians(this LinAngleRange range, double angleInRadians)
    {
        var radians = range.GetRadians(angleInRadians);

        return LinFloat64PolarAngle.FromRadians(radians);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetPolarAngleFromDegrees(this LinAngleRange range, double angleInDegrees)
    {
        var radians = range.GetDegrees(angleInDegrees);

        return LinFloat64PolarAngle.FromDegrees(radians);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetPolarAngle(this Random randomGenerator)
    {
        var radians = randomGenerator.GetFloat64(-2, 2) * Math.PI;

        return LinFloat64PolarAngle.FromRadians(radians);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetPolarAngleInQuadrant(this Random randomGenerator, int quadrantIndex)
    {
        var radians = (randomGenerator.GetFloat64(0, 1) + quadrantIndex % 4) * Math.PI / 2;

        return LinFloat64PolarAngle.FromRadians(radians);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetPolarAngleFromArcRatio(this Random randomGenerator, double maxAngleRatio)
    {
        Debug.Assert(maxAngleRatio <= 1);

        return (randomGenerator.GetFloat64(0, maxAngleRatio) * Math.Tau).RadiansToPolarAngle();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetPolarAngleFromArcRatio(this Random randomGenerator, double minAngleRatio, double maxAngleRatio)
    {
        Debug.Assert(minAngleRatio >= -1 && maxAngleRatio <= 1);

        return (randomGenerator.GetFloat64(minAngleRatio, maxAngleRatio) * Math.Tau).RadiansToPolarAngle();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle GetDirectedAngle(this Random randomGenerator)
    {
        return (randomGenerator.GetFloat64(-2, 2) * Math.PI).RadiansToDirectedAngle();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle GetDirectedAngleInQuadrant(this Random randomGenerator, int quadrantIndex)
    {
        return ((randomGenerator.GetFloat64(0, 1) + quadrantIndex % 4) * Math.PI / 2).RadiansToDirectedAngle();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle GetDirectedAngleFromRatio(this Random randomGenerator, double maxAngleRatio)
    {
        Debug.Assert(maxAngleRatio <= 1);

        return (randomGenerator.GetFloat64(0, maxAngleRatio) * Math.Tau).RadiansToDirectedAngle();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle GetDirectedAngleFromRatio(this Random randomGenerator, double minAngleRatio, double maxAngleRatio)
    {
        Debug.Assert(minAngleRatio >= -1 && maxAngleRatio <= 1);

        return (randomGenerator.GetFloat64(minAngleRatio, maxAngleRatio) * Math.Tau).RadiansToDirectedAngle();
    }
    
    

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle GetPhaseAsDirectedAngle(this IPair<double> vector)
    {
        var r = vector.L2Norm();

        return r.IsZero() 
            ? LinFloat64DirectedAngle.Angle0 
            : LinFloat64DirectedAngle.FromCosSin(
                vector.Item1 / r, 
                vector.Item2 / r
            );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle GetPhaseAsDirectedAngle(this IPair<double> vector, LinAngleRange range)
    {
        var r = vector.L2Norm();

        return r.IsZero() 
            ? LinFloat64DirectedAngle.Angle0 
            : LinFloat64DirectedAngle.FromCosSin(
                vector.Item1 / r, 
                vector.Item2 / r,
                range
            );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetPhaseAsPolarAngle(this IPair<double> vector)
    {
        var r = vector.L2Norm();

        return r.IsZero() 
            ? LinFloat64PolarAngle.Angle0 
            : LinFloat64PolarAngle.FromCosSin(
                vector.Item1 / r, 
                vector.Item2 / r
            );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle GetPhaseAsDirectedAngle(this Complex complexNumber)
    {
        var r = complexNumber.Magnitude;

        return r.IsZero() 
            ? LinFloat64DirectedAngle.Angle0 
            : LinFloat64DirectedAngle.FromCosSin(
                complexNumber.Real / r, 
                complexNumber.Imaginary / r
            );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle GetPhaseAsDirectedAngle(this Complex complexNumber, LinAngleRange range)
    {
        var r = complexNumber.Magnitude;

        return r.IsZero() 
            ? LinFloat64DirectedAngle.Angle0 
            : LinFloat64DirectedAngle.FromCosSin(
                complexNumber.Real / r, 
                complexNumber.Imaginary / r,
                range
            );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetPhaseAsPolarAngle(this Complex complexNumber)
    {
        var r = complexNumber.Magnitude;

        return r.IsZero() 
            ? LinFloat64PolarAngle.Angle0 
            : LinFloat64PolarAngle.FromCosSin(
                complexNumber.Real / r, 
                complexNumber.Imaginary / r
            );
    }


    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetAngleCosWithUnit(this IPair<double> v1, IPair<double> v2)
    {
        Debug.Assert(
            v2.IsNearUnit()
        );

        var t1 =
            v1.Item1 * v2.Item1 +
            v1.Item2 * v2.Item2;

        var t2 = Math.Sqrt(
            v1.Item1 * v1.Item1 +
            v1.Item2 * v1.Item2
        );

        return Float64Utils.Clamp(t1 / t2, -1d, 1d);
    }
    
    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetAngleCosWithE1(this ITriplet<double> v1)
    {
        var t1 =
            v1.Item1;

        var t2 = Math.Sqrt(
            v1.Item1 * v1.Item1 +
            v1.Item2 * v1.Item2 +
            v1.Item3 * v1.Item3
        );

        return Float64Utils.Clamp(t1 / t2, -1d, 1d);
    }
    
    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetAngleCosWithE2(this ITriplet<double> v1)
    {
        var t1 =
            v1.Item2;

        var t2 = Math.Sqrt(
            v1.Item1 * v1.Item1 +
            v1.Item2 * v1.Item2 +
            v1.Item3 * v1.Item3
        );

        return Float64Utils.Clamp(t1 / t2, -1d, 1d);
    }
    
    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetAngleCosWithE3(this ITriplet<double> v1)
    {
        var t1 =
            v1.Item3;

        var t2 = Math.Sqrt(
            v1.Item1 * v1.Item1 +
            v1.Item2 * v1.Item2 +
            v1.Item3 * v1.Item3
        );

        return Float64Utils.Clamp(t1 / t2, -1d, 1d);
    }

    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetAngleCosWithUnit(this ITriplet<double> v1, ITriplet<double> v2)
    {
        Debug.Assert(
            v2.IsNearUnit()
        );

        var t1 =
            v1.Item1 * v2.Item1 +
            v1.Item2 * v2.Item2 +
            v1.Item3 * v2.Item3;

        var t2 = Math.Sqrt(
            v1.Item1 * v1.Item1 +
            v1.Item2 * v1.Item2 +
            v1.Item3 * v1.Item3
        );

        return Float64Utils.Clamp(t1 / t2, -1d, 1d);
    }
    
    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetAngleCosWithUnit(this IQuad<double> v1, IQuad<double> v2)
    {
        Debug.Assert(
            v2.IsNearUnit()
        );

        var t1 =
            v1.Item1 * v2.Item1 +
            v1.Item2 * v2.Item2 +
            v1.Item3 * v2.Item3 +
            v1.Item4 * v2.Item4;

        var t2 = Math.Sqrt(
            v1.Item1 * v1.Item1 +
            v1.Item2 * v1.Item2 +
            v1.Item3 * v1.Item3 +
            v1.Item4 * v1.Item4
        );

        return Float64Utils.Clamp(t1 / t2, -1d, 1d);
    }


    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetUnitVectorsAngleCos(this IPair<double> v1, IPair<double> v2)
    {
        Debug.Assert(
            v1.IsNearUnitVector() &&
            v2.IsNearUnitVector()
        );

        return Float64Utils.Clamp(
            v1.Item1 * v2.Item1 + 
            v1.Item2 * v2.Item2,
            -1,
            1
        );
    }

    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetUnitVectorsAngleCos(this ITriplet<double> v1, ITriplet<double> v2)
    {
        Debug.Assert(
            v1.IsNearUnitVector() &&
            v2.IsNearUnitVector()
        );

        return Float64Utils.Clamp(
            v1.Item1 * v2.Item1 + 
            v1.Item2 * v2.Item2 + 
            v1.Item3 * v2.Item3
            , -1, 1);
    }
    
    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetUnitVectorsAngleCos(this IQuad<double> v1, IQuad<double> v2)
    {
        Debug.Assert(
            v1.IsNearUnitVector() &&
            v2.IsNearUnitVector()
        );

        return Float64Utils.Clamp(
            v1.Item1 * v2.Item1 +
                  v1.Item2 * v2.Item2 +
                  v1.Item3 * v2.Item3 +
                  v1.Item4 * v2.Item4, 
            -1, 
            1
        );
    }

    
    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetAngleCos(this IPair<double> v1, IPair<double> v2)
    {
        var dot = v1.Item1 * v2.Item1 + v1.Item2 * v2.Item2;
        var t2 = v1.Item1 * v1.Item1 + v1.Item2 * v1.Item2;
        var t3 = v2.Item1 * v2.Item1 + v2.Item2 * v2.Item2;

        // Swapped (t2*t3).Sqrt() external reliance to System.Math for multi-dimension uniformity 
        return (dot / Math.Sqrt(t2 * t3)).Clamp(-1d, 1d);
    }
    
    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetAngleCos(this ITriplet<double> v1, LinBasisVector v2)
    {
        return (v1.GetComponent(v2) / v1.L2Norm()).Clamp(-1d, 1d);
    }

    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetAngleCos(this ITriplet<double> v1, ITriplet<double> v2)
    {
        var t1 = v1.Item1 * v2.Item1 + v1.Item2 * v2.Item2 + v1.Item3 * v2.Item3;
        var t2 = v1.Item1 * v1.Item1 + v1.Item2 * v1.Item2 + v1.Item3 * v1.Item3;
        var t3 = v2.Item1 * v2.Item1 + v2.Item2 * v2.Item2 + v2.Item3 * v2.Item3;

        return (t1 / Math.Sqrt(t2 * t3)).Clamp(-1d, 1d);
    }
    
    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetAngleCos(this IQuad<double> v1, IQuad<double> v2)
    {
        var t1 = v1.Item1 * v2.Item1 + v1.Item2 * v2.Item2 + v1.Item3 * v2.Item3 + v1.Item4 * v2.Item4;
        var t2 = v1.Item1 * v1.Item1 + v1.Item2 * v1.Item2 + v1.Item3 * v1.Item3 + v1.Item4 * v1.Item4;
        var t3 = v2.Item1 * v2.Item1 + v2.Item2 * v2.Item2 + v2.Item3 * v2.Item3 + v2.Item4 * v2.Item4;

        return (t1 / Math.Sqrt(t2 * t3)).Clamp(-1d, 1d);
    }


    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetAngleWithUnit(this IPair<double> v1, IPair<double> v2)
    {
        return v1.GetAngleCosWithUnit(v2).CosToPolarAngle();
    }
    
    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetAngleWithE1(this ITriplet<double> v1)
    {
        return v1.GetAngleCosWithE1().CosToPolarAngle();
    }
    
    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetAngleWithE2(this ITriplet<double> v1)
    {
        return v1.GetAngleCosWithE2().CosToPolarAngle();
    }

    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetAngleWithE3(this ITriplet<double> v1)
    {
        return v1.GetAngleCosWithE3().CosToPolarAngle();
    }

    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetAngleWithUnit(this ITriplet<double> v1, ITriplet<double> v2)
    {
        return v1.GetAngleCosWithUnit(v2).CosToPolarAngle();
    }
    
    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetAngleWithUnit(this IQuad<double> v1, IQuad<double> v2)
    {
        return v1.GetAngleCosWithUnit(v2).CosToPolarAngle();
    }
    

    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetUnitVectorsAngle(this IPair<double> v1, IPair<double> v2)
    {
        return v1.GetUnitVectorsAngleCos(v2).CosToPolarAngle();
    }

    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetUnitVectorsAngle(this ITriplet<double> v1, ITriplet<double> v2)
    {
        return v1.GetUnitVectorsAngleCos(v2).CosToPolarAngle();
    }
    
    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetUnitVectorsAngle(this IQuad<double> v1, IQuad<double> v2)
    {
        return v1.GetUnitVectorsAngleCos(v2).CosToPolarAngle();
    }
    

    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetAngle(this IPair<double> v1, IPair<double> v2)
    {
        return v1.GetAngleCos(v2).CosToPolarAngle();
    }

    /// <summary>
    /// Compute the CCW rotation required to rotate v1 so it aligns with v2
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetAngleCCw(this IPair<double> v1, IPair<double> v2)
    {
        var dot = v1.Item1 * v2.Item1 + v1.Item2 * v2.Item2;
        var det = v1.Item1 * v2.Item2 - v1.Item2 * v2.Item1;
        
        var angle = Math.Atan2(det, dot);
        if (angle < 0) angle += LinFloat64AngleExtensions.PiTimes2;

        return LinFloat64PolarAngle.FromRadians(angle);
    }

    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetAngle(this ITriplet<double> v1, ITriplet<double> v2)
    {
        return v1.GetAngleCos(v2).CosToPolarAngle();
    }
    
    /// <summary>
    /// Find the angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetAngle(this IQuad<double> v1, IQuad<double> v2)
    {
        return v1.GetAngleCos(v2).CosToPolarAngle();
    }
    

    /// <summary>
    /// Find the angle between points (p1, p0, p2); i.e. p0 is the head of the angle
    /// </summary>
    /// <param name="p0"></param>
    /// <param name="p1"></param>
    /// <param name="p2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetAngleFromPoints(this IPair<double> p0, IPair<double> p1, IPair<double> p2)
    {
        var v1 = LinFloat64Vector2D.Create(
            p1.Item1 - p0.Item1,
            p1.Item2 - p0.Item2
        );

        var v2 = LinFloat64Vector2D.Create(
            p2.Item1 - p0.Item1,
            p2.Item2 - p0.Item2
        );

        return v1.GetAngle(v2);
    }

    /// <summary>
    /// Find the angle between points (p1, p0, p2); i.e. p0 is the head of the angle
    /// </summary>
    /// <param name="p0"></param>
    /// <param name="p1"></param>
    /// <param name="p2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetAngleFromPoints(this ITriplet<double> p0, ITriplet<double> p1, ITriplet<double> p2)
    {
        var v1 = LinFloat64Vector3D.Create(
            p1.Item1 - p0.Item1,
            p1.Item2 - p0.Item2,
            p1.Item3 - p0.Item3
        );

        var v2 = LinFloat64Vector3D.Create(
            p2.Item1 - p0.Item1,
            p2.Item2 - p0.Item2,
            p2.Item3 - p0.Item3
        );

        return v1.GetAngle(v2);
    }
    
    /// <summary>
    /// Find the angle between points (p1, p0, p2); i.e. p0 is the head of the angle
    /// </summary>
    /// <param name="p0"></param>
    /// <param name="p1"></param>
    /// <param name="p2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle GetAngleFromPoints(this IQuad<double> p0, IQuad<double> p1, IQuad<double> p2)
    {
        var v1 = LinFloat64Vector4D.Create(
            p1.Item1 - p0.Item1,
            p1.Item2 - p0.Item2,
            p1.Item3 - p0.Item3,
            p1.Item4 - p0.Item4
        );

        var v2 = LinFloat64Vector4D.Create(
            p2.Item1 - p0.Item1,
            p2.Item2 - p0.Item2,
            p2.Item3 - p0.Item3,
            p2.Item4 - p0.Item4
        );

        return v1.GetAngle(v2);
    }

    
    /// <summary>
    /// Find the directed angle between this vector and another
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle GetDirectedAngle(this IPair<double> v1, IPair<double> v2)
    {
        var dot = v1.Item1 * v2.Item1 + v1.Item2 * v2.Item2;
        var det = v1.Item1 * v2.Item2 - v1.Item2 * v2.Item1;
        
        return LinFloat64DirectedAngle.FromRadians(Math.Atan2(det, dot));
    }

    /// <summary>
    /// Find the directed angle from three points ABC
    /// </summary>
    /// <param name="pointA"></param>
    /// <param name="pointB"></param>
    /// <param name="pointC"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle GetDirectedAngleFromPoints(this IPair<double> pointA, IPair<double> pointB, IPair<double> pointC)
    {
        var v1X = pointA.Item1 - pointB.Item1;
        var v1Y = pointA.Item2 - pointB.Item2;
        var v2X = pointC.Item1 - pointB.Item1;
        var v2Y = pointC.Item2 - pointB.Item2;
        
        var dot = v1X * v2X + v1Y * v2Y;
        var det = v1X * v2Y - v1Y * v2X;
        
        return LinFloat64DirectedAngle.FromRadians(Math.Atan2(det, dot));
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle CosToPolarAngle(this double angleCos)
    {
        return LinFloat64PolarAngle.FromCos(angleCos);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle CosToPolarAngle(this IFloat64Scalar angleCos)
    {
        return LinFloat64PolarAngle.FromCos(angleCos.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle SinToPolarAngle(this double angleSin)
    {
        return LinFloat64PolarAngle.FromSin(angleSin);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle SinToPolarAngle(this IFloat64Scalar angleSin)
    {
        return LinFloat64PolarAngle.FromSin(angleSin.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle TanToPolarAngle(this double angleTan)
    {
        return LinFloat64PolarAngle.FromTan(angleTan);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle TanToPolarAngle(this IFloat64Scalar angleTan)
    {
        return LinFloat64PolarAngle.FromTan(angleTan.ScalarValue);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle CosToDoublePolarAngle(this double angleCos)
    {
        return LinFloat64PolarAngle.DoubleAngleFromCos(angleCos);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle CosToDoublePolarAngle(this IFloat64Scalar angleCos)
    {
        return LinFloat64PolarAngle.DoubleAngleFromCos(angleCos.ScalarValue);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle SinToDoublePolarAngle(this double angleSin)
    {
        return LinFloat64PolarAngle.DoubleAngleFromSin(angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle SinToDoublePolarAngle(this IFloat64Scalar angleSin)
    {
        return LinFloat64PolarAngle.DoubleAngleFromSin(angleSin.ScalarValue);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle TanToDoublePolarAngle(this double angleTan)
    {
        return LinFloat64PolarAngle.DoubleAngleFromTan(angleTan);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle TanToDoublePolarAngle(this IFloat64Scalar angleTan)
    {
        return LinFloat64PolarAngle.DoubleAngleFromTan(angleTan.ScalarValue);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle CosToHalfPolarAngle(this double angleCos)
    {
        return LinFloat64PolarAngle.HalfAngleFromCos(angleCos);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle CosToHalfPolarAngle(this IFloat64Scalar angleCos)
    {
        return LinFloat64PolarAngle.HalfAngleFromCos(angleCos.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle DegreesToPolarAngle(this int angleInDegrees)
    {
        return LinFloat64PolarAngle.FromDegrees(angleInDegrees);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle DegreesToPolarAngle(this float angleInDegrees)
    {
        return LinFloat64PolarAngle.FromDegrees(angleInDegrees);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle DegreesToPolarAngle(this double angleInDegrees)
    {
        return LinFloat64PolarAngle.FromDegrees(angleInDegrees);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle DegreesToPolarAngle(this IFloat64Scalar angleInDegrees)
    {
        return LinFloat64PolarAngle.FromDegrees(angleInDegrees.ScalarValue);
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle CosToDirectedAngle(this double angleCos)
    {
        return LinFloat64DirectedAngle.FromCos(angleCos);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle CosToDirectedAngle(this IFloat64Scalar angleCos)
    {
        return LinFloat64DirectedAngle.FromCos(angleCos);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle SinToDirectedAngle(this double angleSin)
    {
        return LinFloat64DirectedAngle.FromSin(angleSin);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle SinToDirectedAngle(this IFloat64Scalar angleSin)
    {
        return LinFloat64DirectedAngle.FromSin(angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle TanToDirectedAngle(this double angleTan)
    {
        return LinFloat64DirectedAngle.FromTan(angleTan);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle TanToDirectedAngle(this IFloat64Scalar angleTan)
    {
        return LinFloat64DirectedAngle.FromTan(angleTan);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle CosToDoubleDirectedAngle(this double angleCos)
    {
        return LinFloat64DirectedAngle.DoubleAngleFromCos(angleCos);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle CosToDoubleDirectedAngle(this IFloat64Scalar angleCos)
    {
        return LinFloat64DirectedAngle.DoubleAngleFromCos(angleCos.ScalarValue);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle SinToDoubleDirectedAngle(this double angleSin)
    {
        return LinFloat64DirectedAngle.DoubleAngleFromSin(angleSin);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle SinToDoubleDirectedAngle(this IFloat64Scalar angleSin)
    {
        return LinFloat64DirectedAngle.DoubleAngleFromSin(angleSin.ScalarValue);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle TanToDoubleDirectedAngle(this double angleTan)
    {
        return LinFloat64DirectedAngle.DoubleAngleFromTan(angleTan);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle TanToDoubleDirectedAngle(this IFloat64Scalar angleTan)
    {
        return LinFloat64DirectedAngle.DoubleAngleFromTan(angleTan.ScalarValue);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DegreesToDirectedAngle(this int angleInDegrees)
    {
        return LinFloat64DirectedAngle.FromDegrees(angleInDegrees);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DegreesToDirectedAngle(this int angleInDegrees, LinAngleRange range)
    {
        return LinFloat64DirectedAngle.FromDegrees(angleInDegrees, range);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DegreesToDirectedAngle(this float angleInDegrees)
    {
        return LinFloat64DirectedAngle.FromDegrees(angleInDegrees);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DegreesToDirectedAngle(this float angleInDegrees, LinAngleRange range)
    {
        return LinFloat64DirectedAngle.FromDegrees(angleInDegrees, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DegreesToDirectedAngle(this double angleInDegrees)
    {
        return LinFloat64DirectedAngle.FromDegrees(angleInDegrees);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DegreesToDirectedAngle(this double angleInDegrees, LinAngleRange range)
    {
        return LinFloat64DirectedAngle.FromDegrees(angleInDegrees, range);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DegreesToDirectedAngle(this Float64Scalar angleInDegrees)
    {
        return LinFloat64DirectedAngle.FromDegrees(angleInDegrees.ScalarValue);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DegreesToDirectedAngle(this Float64Scalar angleInDegrees, LinAngleRange range)
    {
        return LinFloat64DirectedAngle.FromDegrees(angleInDegrees.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DegreesToDirectedAngle(this IFloat64Scalar angleInDegrees)
    {
        return LinFloat64DirectedAngle.FromDegrees(angleInDegrees.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle DegreesToDirectedAngle(this IFloat64Scalar angleInDegrees, LinAngleRange range)
    {
        return LinFloat64DirectedAngle.FromDegrees(angleInDegrees.ScalarValue, range);
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle DegreesToTurnAngle(this int angleInDegrees)
    {
        return LinFloat64TurnAngle.FromDegrees(angleInDegrees);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle DegreesToTurnAngle(this float angleInDegrees)
    {
        return LinFloat64TurnAngle.FromDegrees(angleInDegrees);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle DegreesToTurnAngle(this double angleInDegrees)
    {
        return LinFloat64TurnAngle.FromDegrees(angleInDegrees);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle DegreesToTurnAngle(this Float64Scalar angleInDegrees)
    {
        return LinFloat64TurnAngle.FromDegrees(angleInDegrees.ScalarValue);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle DegreesToTurnAngle(this IFloat64Scalar angleInDegrees)
    {
        return LinFloat64TurnAngle.FromDegrees(angleInDegrees.ScalarValue);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle RadiansToPolarAngle(this float angleInRadians)
    {
        return LinFloat64PolarAngle.FromRadians(angleInRadians);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle RadiansToPolarAngle(this double angleInRadians)
    {
        return LinFloat64PolarAngle.FromRadians(angleInRadians);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle RadiansToPolarAngle(this Float64Scalar angleInRadians)
    {
        return LinFloat64PolarAngle.FromRadians(angleInRadians.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64PolarAngle RadiansToPolarAngle(this IFloat64Scalar angleInRadians)
    {
        return LinFloat64PolarAngle.FromRadians(angleInRadians.ScalarValue);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle RadiansToDirectedAngle(this float angleInRadians)
    {
        return LinFloat64DirectedAngle.FromRadians(angleInRadians);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle RadiansToDirectedAngle(this float angleInRadians, LinAngleRange range)
    {
        return LinFloat64DirectedAngle.FromRadians(angleInRadians, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle RadiansToDirectedAngle(this double angleInRadians)
    {
        return LinFloat64DirectedAngle.FromRadians(angleInRadians);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle RadiansToDirectedAngle(this double angleInRadians, LinAngleRange range)
    {
        return LinFloat64DirectedAngle.FromRadians(angleInRadians, range);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle RadiansToDirectedAngle(this Float64Scalar angleInRadians)
    {
        return LinFloat64DirectedAngle.FromRadians(angleInRadians.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle RadiansToDirectedAngle(this Float64Scalar angleInRadians, LinAngleRange range)
    {
        return LinFloat64DirectedAngle.FromRadians(angleInRadians.ScalarValue, range);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle RadiansToDirectedAngle(this IFloat64Scalar angleInRadians)
    {
        return LinFloat64DirectedAngle.FromRadians(angleInRadians.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle RadiansToDirectedAngle(this IFloat64Scalar angleInRadians, LinAngleRange range)
    {
        return LinFloat64DirectedAngle.FromRadians(angleInRadians.ScalarValue, range);
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle RadiansToTurnAngle(this float angleInRadians)
    {
        return LinFloat64TurnAngle.FromRadians(angleInRadians);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle RadiansToTurnAngle(this double angleInRadians)
    {
        return LinFloat64TurnAngle.FromRadians(angleInRadians);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle RadiansToTurnAngle(this Float64Scalar angleInRadians)
    {
        return LinFloat64TurnAngle.FromRadians(angleInRadians.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64TurnAngle RadiansToTurnAngle(this IFloat64Scalar angleInRadians)
    {
        return LinFloat64TurnAngle.FromRadians(angleInRadians.ScalarValue);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle Lerp(this double t, ILinFloat64Angle angle1, ILinFloat64Angle angle2)
    {
        Debug.Assert(t.IsValid() && t is >= 0 and <= 1);

        return ((1.0d - t) * angle1.DegreesValue + t * angle2.DegreesValue).DegreesToDirectedAngle();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DirectedAngle Lerp(this double t, ILinFloat64Angle angle2)
    {
        Debug.Assert(t.IsValid() && t is >= 0 and <= 1);

        return (t * angle2.DegreesValue).DegreesToDirectedAngle();
    }

    
}