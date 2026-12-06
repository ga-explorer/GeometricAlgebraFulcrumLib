using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.AffineMaps.Space2D;

public sealed record Float64SimilarityAffineMap2D : 
    IFloat64AffineMap2D
{
    public static Float64SimilarityAffineMap2D Identity { get; }
        = new Float64SimilarityAffineMap2D()
        {
            Translate = LinFloat64Vector2D.Zero,
            HasReflection = false,
            RotationAngle = LinFloat64PolarAngle.Angle0,
            ScalingFactor = 1
        };

    public static Float64SimilarityAffineMap2D Scaling(double scalingFactor)
        => new Float64SimilarityAffineMap2D
        {
            Translate = LinFloat64Vector2D.Zero,
            HasReflection = false,
            RotationAngle = LinFloat64PolarAngle.Angle0,
            ScalingFactor = scalingFactor
        };
    
    public static Float64SimilarityAffineMap2D Translation(double x, double y)
        => new Float64SimilarityAffineMap2D
        {
            Translate = LinFloat64Vector2D.Create(x, y),
            HasReflection = false,
            RotationAngle = LinFloat64PolarAngle.Angle0,
            ScalingFactor = 1
        };
    
    public static Float64SimilarityAffineMap2D Rotation(LinFloat64PolarAngle angle)
        => new Float64SimilarityAffineMap2D
        {
            Translate = LinFloat64Vector2D.Zero,
            HasReflection = false,
            RotationAngle = angle,
            ScalingFactor = 1
        };
    
    public static Float64SimilarityAffineMap2D ScalingTranslation(double scalingFactor, double tx, double ty)
        => new Float64SimilarityAffineMap2D
        {
            Translate = LinFloat64Vector2D.Create(tx, ty),
            HasReflection = false,
            RotationAngle = LinFloat64PolarAngle.Angle0,
            ScalingFactor = scalingFactor
        };

    public static Float64SimilarityAffineMap2D Create(double scalingFactor, LinFloat64PolarAngle angle, double tx = 0d, double ty = 0d)
    {
        return new Float64SimilarityAffineMap2D()
        {
            HasReflection = false,
            ScalingFactor = scalingFactor,
            RotationAngle = angle,
            Translate = LinFloat64Vector2D.Create(tx, ty)
        };
    }
    
    public static Float64SimilarityAffineMap2D Create(double scalingFactor, LinFloat64PolarAngle angle, LinFloat64Vector2D translation)
    {
        return new Float64SimilarityAffineMap2D()
        {
            HasReflection = false,
            ScalingFactor = scalingFactor,
            RotationAngle = angle,
            Translate = translation
        };
    }

    public static Float64SimilarityAffineMap2D FromLineSegments(Float64LineSegment2D lineSegment1, Float64LineSegment2D lineSegment2, double tolerance = Float64Utils.DefaultTolerance)
    {
        var (p1, q1) = lineSegment1;
        var (p2, q2) = lineSegment2;

        // Direction vectors
        var v1 = q1 - p1;
        var v2 = q2 - p2;

        // Check degenerate cases
        var len1 = v1.L2Norm();
        var len2 = v2.L2Norm();

        if (len1 <= tolerance || len2 <= tolerance)
            throw new InvalidOperationException("Degenerate line segment(s)");

        // Scale
        var scalingFactor = len2 / len1;

        // Rotation (angle from v1 to v2)
        var u1 = v1 / len1;
        var u2 = v2 / len2;

        // Compute rotation matrix directly
        var cosA = u1.X * u2.X + u1.Y * u2.Y;
        var sinA = u1.X * u2.Y - u1.Y * u2.X;

        var rotationAngle = LinFloat64PolarAngle.FromCosSin(cosA, sinA);

        //var angle1 = LinFloat64PolarAngle.CreateFromCosSin(v1.X / len1, v1.Y / len1);
        //var angle2 = LinFloat64PolarAngle.CreateFromCosSin(v2.X / len2, v2.Y / len2);
        //var rotationAngle = angle2.RadiansValue - angle1.RadiansValue;

        // Compute translation
        var cos = rotationAngle.Cos();
        var sin = rotationAngle.Sin();

        var x1 = p1.X;
        var y1 = p1.Y;

        var tx = p2.X - scalingFactor * (cos * x1 - sin * y1);
        var ty = p2.Y - scalingFactor * (sin * x1 + cos * y1);

        return new Float64SimilarityAffineMap2D
        {
            HasReflection = false,
            ScalingFactor = scalingFactor,
            RotationAngle = rotationAngle,
            Translate = LinFloat64Vector2D.Create(tx, ty)
        };
    }

    ///// <summary>
    ///// Creates a similarity map that best aligns the source points to the
    ///// destination points using Linear Least Squares (Procrustes Analysis).
    ///// </summary>
    ///// <param name="sourcePoints">The list of source points P.</param>
    ///// <param name="destinationPoints">The list of destination points Q.</param>
    ///// <param name="tryReflection">If true, checks if a reflection provides a better fit.</param>
    ///// <returns>The optimal Float64SimilarityAffineMap2D.</returns>
    //public static Float64SimilarityAffineMap2D FromLeastSquares(IEnumerable<LinFloat64Vector2D> sourcePoints, IEnumerable<LinFloat64Vector2D> destinationPoints, bool tryReflection = true)
    //{
    //    var srcList = sourcePoints as IList<LinFloat64Vector2D> ?? sourcePoints.ToList();
    //    var dstList = destinationPoints as IList<LinFloat64Vector2D> ?? destinationPoints.ToList();

    //    if (srcList.Count != dstList.Count)
    //        throw new ArgumentException("Source and destination point sets must have the same number of points.");

    //    if (srcList.Count < 2)
    //        throw new InvalidOperationException("At least two points are required to compute a unique similarity transform.");

    //    // 1. Compute Centroids
    //    var count = srcList.Count;
    //    var centerP = LinFloat64Vector2D.Zero;
    //    var centerQ = LinFloat64Vector2D.Zero;

    //    for (var i = 0; i < count; i++)
    //    {
    //        centerP += srcList[i];
    //        centerQ += dstList[i];
    //    }

    //    centerP /= count;
    //    centerQ /= count;

    //    // 2. Accumulate Cross-Covariance Sums
    //    // We need: Sxx + Syy (lambda), and cross terms for both reflection/no-reflection cases
    //    double lambda = 0; // Sum(px^2 + py^2)
    //    double sumPdotQ = 0; // Sum(px*qx + py*qy)
    //    double sumPcrossQ = 0; // Sum(px*qy - py*qx)
        
    //    // For reflection case specific terms:
    //    // We need Sum(px*qx - py*qy) and Sum(px*qy + py*qx)
    //    double sumRefA = 0; 
    //    double sumRefB = 0;

    //    for (var i = 0; i < count; i++)
    //    {
    //        var p = srcList[i] - centerP;
    //        var q = dstList[i] - centerQ;

    //        lambda += p.X * p.X + p.Y * p.Y;
            
    //        // Terms for No-Reflection
    //        sumPdotQ += p.X * q.X + p.Y * q.Y;
    //        sumPcrossQ += p.X * q.Y - p.Y * q.X;

    //        if (tryReflection)
    //        {
    //            // Terms for Reflection
    //            sumRefA += p.X * q.X - p.Y * q.Y;
    //            sumRefB += p.X * q.Y + p.Y * q.X;
    //        }
    //    }

    //    if (lambda <= Float64Utils.DefaultTolerance)
    //        throw new InvalidOperationException("Source points are degenerate (variance is zero).");

    //    // 3. Solve Linear Systems
    //    // Case 1: No Reflection
    //    var a1 = sumPdotQ / lambda;
    //    var b1 = sumPcrossQ / lambda;
    //    var score1 = a1 * a1 + b1 * b1; // Proportional to variance explained

    //    // Case 2: Reflection
    //    var score2 = -1.0;
    //    var a2 = 0.0;
    //    var b2 = 0.0;

    //    if (tryReflection)
    //    {
    //        a2 = sumRefA / lambda;
    //        b2 = sumRefB / lambda;
    //        score2 = a2 * a2 + b2 * b2;
    //    }

    //    // 4. Select Best Fit
    //    bool useReflection;
    //    double a, b;

    //    if (score2 > score1)
    //    {
    //        useReflection = true;
    //        a = a2;
    //        b = b2;
    //    }
    //    else
    //    {
    //        useReflection = false;
    //        a = a1;
    //        b = b1;
    //    }

    //    // 5. Extract Parameters
    //    var scalingFactor = Math.Sqrt(a * a + b * b);
        
    //    // If scale is near zero, return identity or degenerate map
    //    if (scalingFactor <= Float64Utils.DefaultTolerance)
    //        return Identity;

    //    // Angle: atan2(b, a) handles the signs correctly for both cases
    //    var rotationAngle = LinFloat64PolarAngle.CreateFromCosSin(a / scalingFactor, b / scalingFactor);

    //    // 6. Compute Translation
    //    // t = centerQ - M * centerP
    //    // We can compute M * centerP manually to avoid creating the object prematurely
    //    double mapPx, mapPy;

    //    if (useReflection)
    //    {
    //        // Reflection Matrix part: [a  b]
    //        //                       [b -a]
    //        mapPx = a * centerP.X + b * centerP.Y;
    //        mapPy = b * centerP.X - a * centerP.Y;
    //    }
    //    else
    //    {
    //        // Rotation Matrix part:  [a -b]
    //        //                       [b  a]
    //        mapPx = a * centerP.X - b * centerP.Y;
    //        mapPy = b * centerP.X + a * centerP.Y;
    //    }

    //    var tx = centerQ.X - mapPx;
    //    var ty = centerQ.Y - mapPy;

    //    return new Float64SimilarityAffineMap2D
    //    {
    //        ScalingFactor = scalingFactor,
    //        RotationAngle = rotationAngle.RadiansToDirectedAngle(),
    //        HasReflection = useReflection,
    //        Translate = LinFloat64Vector2D.Create(tx, ty)
    //    };
    //}

    public static Float64SimilarityAffineMap2D FromLeastSquares(IEnumerable<LinFloat64Vector2D> sourcePoints, LinFloat64Vector2D sourceCentroid, IEnumerable<LinFloat64Vector2D> destinationPoints, LinFloat64Vector2D destinationCentroid, bool tryReflection = false)
    {
        var srcList = sourcePoints as IList<LinFloat64Vector2D> ?? sourcePoints.ToList();
        var dstList = destinationPoints as IList<LinFloat64Vector2D> ?? destinationPoints.ToList();

        if (srcList.Count != dstList.Count)
            throw new ArgumentException("Source and destination point sets must have the same number of points.");

        var count = srcList.Count;

        if (count < 2)
            throw new InvalidOperationException("At least two points are required to compute a unique similarity transform.");

        // --- 1. Compute Centroids (Normalization Step 1: Centering) ---
        var centerP = sourceCentroid;
        var centerQ = destinationCentroid;

        // --- 2. Calculate Isotropic Scale Factor (Sigma) for Normalization ---
        var sigmaSq = 0.0;
        var centeredP = new LinFloat64Vector2D[count];
        var centeredQ = new LinFloat64Vector2D[count];

        for (var i = 0; i < count; i++)
        {
            centeredP[i] = srcList[i] - centerP;
            centeredQ[i] = dstList[i] - centerQ;

            // Sum of squared distances from the origin for both P and Q
            sigmaSq += centeredP[i].L2NormSquared() + centeredQ[i].L2NormSquared();
        }

        // Sigma is proportional to the root-mean-square distance of all points from their centroids
        var sigma = Math.Sqrt(sigmaSq / (2.0 * count));

        // Guard against degenerate point clouds (all points at the centroid)
        if (sigma <= Float64Utils.DefaultTolerance)
            return Identity; 

        // --- 3. Accumulate Cross-Covariance Sums using Normalized Points ---
        double lambda = 0; // Sum(p'x^2 + p'y^2) - Denominator
        double sumPdotQ = 0;   // Sum(p'x*q'x + p'y*q'y) - Numerator for 'a' (No Reflection)
        double sumPcrossQ = 0; // Sum(p'x*q'y - p'y*q'x) - Numerator for 'b' (No Reflection)
        
        // Reflection case specific terms:
        double sumRefA = 0; // Sum(p'x*q'x - p'y*q'y) - Numerator for 'a' (Reflection)
        double sumRefB = 0; // Sum(p'x*q'y + p'y*q'x) - Numerator for 'b' (Reflection)

        for (var i = 0; i < count; i++)
        {
            // Normalized centered points
            var p = centeredP[i] / sigma;
            var q = centeredQ[i] / sigma;

            lambda += p.X * p.X + p.Y * p.Y;
            
            // Terms for No-Reflection
            sumPdotQ += p.X * q.X + p.Y * q.Y;
            sumPcrossQ += p.X * q.Y - p.Y * q.X;

            if (tryReflection)
            {
                // Terms for Reflection
                sumRefA += p.X * q.X - p.Y * q.Y;
                sumRefB += p.X * q.Y + p.Y * q.X;
            }
        }
        
        // Check denominator again for safety, though it should be positive if sigma > 0
        if (lambda <= Float64Utils.DefaultTolerance)
            return Identity;

        // --- 4. Solve Linear Systems and Select Best Fit ---

        // Case 1: No Reflection
        var a1 = sumPdotQ / lambda;
        var b1 = sumPcrossQ / lambda;
        var score1 = a1 * a1 + b1 * b1; // Scale squared (variance explained)

        // Case 2: Reflection
        var score2 = -1.0;
        var a2 = 0.0;
        var b2 = 0.0;

        if (tryReflection)
        {
            a2 = sumRefA / lambda;
            b2 = sumRefB / lambda;
            score2 = a2 * a2 + b2 * b2;
        }

        bool useReflection;
        double a, b; // Optimal linear coefficients in normalized space

        if (score2 > score1)
        {
            useReflection = true;
            a = a2;
            b = b2;
        }
        else
        {
            useReflection = false;
            a = a1;
            b = b1;
        }

        // --- 5. Extract Final Transformation Parameters ---

        // The scale factor is correct since P and Q were normalized by the same sigma.
        var scalingFactor = Math.Sqrt(a * a + b * b);
        
        if (scalingFactor <= Float64Utils.DefaultTolerance)
            return Identity;

        // Angle: atan2(b, a)
        var rotationAngle = LinFloat64PolarAngle.FromCosSin(a / scalingFactor, b / scalingFactor);

        // 6. Compute Translation using original centroids
        // The transformation M in the original space is M = T * S * R * F
        // T = centerQ - (S*R*F) * centerP
        // The coefficients a and b already include the optimal scale and rotation/reflection
        double mapPx, mapPy;

        if (useReflection)
        {
            // Linear part is [a  b]
            //               [b -a]
            mapPx = a * centerP.X + b * centerP.Y;
            mapPy = b * centerP.X - a * centerP.Y;
        }
        else
        {
            // Linear part is [a -b]
            //               [b  a]
            mapPx = a * centerP.X - b * centerP.Y;
            mapPy = b * centerP.X + a * centerP.Y;
        }

        var tx = centerQ.X - mapPx;
        var ty = centerQ.Y - mapPy;

        // 7. Return the final map
        return new Float64SimilarityAffineMap2D
        {
            ScalingFactor = scalingFactor,
            RotationAngle = rotationAngle,
            HasReflection = useReflection,
            Translate = LinFloat64Vector2D.Create(tx, ty)
        };
    }

    /// <summary>
    /// Creates a similarity map that best aligns the source points to the destination points
    /// using Linear Least Squares (Procrustes Analysis). This method incorporates data
    /// normalization (centering and scaling) to improve numerical stability when 
    /// coordinate ranges are highly disparate.
    /// </summary>
    /// <param name="sourcePoints">The list of source points P.</param>
    /// <param name="destinationPoints">The list of destination points Q.</param>
    /// <param name="tryReflection">If true, checks if a reflection provides a better fit.</param>
    /// <returns>The optimal Float64SimilarityAffineMap2D.</returns>
    public static Float64SimilarityAffineMap2D FromLeastSquares(IEnumerable<LinFloat64Vector2D> sourcePoints, IEnumerable<LinFloat64Vector2D> destinationPoints, bool tryReflection = false)
    {
        var srcList = sourcePoints as IList<LinFloat64Vector2D> ?? sourcePoints.ToList();
        var dstList = destinationPoints as IList<LinFloat64Vector2D> ?? destinationPoints.ToList();

        if (srcList.Count != dstList.Count)
            throw new ArgumentException("Source and destination point sets must have the same number of points.");

        var count = srcList.Count;

        if (count < 2)
            throw new InvalidOperationException("At least two points are required to compute a unique similarity transform.");

        // --- 1. Compute Centroids (Normalization Step 1: Centering) ---
        var centerP = LinFloat64Vector2D.Zero;
        var centerQ = LinFloat64Vector2D.Zero;

        for (var i = 0; i < count; i++)
        {
            centerP += srcList[i];
            centerQ += dstList[i];
        }

        centerP /= count;
        centerQ /= count;

        Console.WriteLine("Point centroids");
        Console.WriteLine(centerP);
        Console.WriteLine(centerQ);
        Console.WriteLine();

        // --- 2. Calculate Isotropic Scale Factor (Sigma) for Normalization ---
        var sigmaSq = 0.0;
        var centeredP = new LinFloat64Vector2D[count];
        var centeredQ = new LinFloat64Vector2D[count];

        for (var i = 0; i < count; i++)
        {
            centeredP[i] = srcList[i] - centerP;
            centeredQ[i] = dstList[i] - centerQ;

            // Sum of squared distances from the origin for both P and Q
            sigmaSq += centeredP[i].L2NormSquared() + centeredQ[i].L2NormSquared();
        }

        // Sigma is proportional to the root-mean-square distance of all points from their centroids
        var sigma = Math.Sqrt(sigmaSq / (2.0 * count));

        // Guard against degenerate point clouds (all points at the centroid)
        if (sigma <= Float64Utils.DefaultTolerance)
            return Identity; 

        // --- 3. Accumulate Cross-Covariance Sums using Normalized Points ---
        double lambda = 0; // Sum(p'x^2 + p'y^2) - Denominator
        double sumPdotQ = 0;   // Sum(p'x*q'x + p'y*q'y) - Numerator for 'a' (No Reflection)
        double sumPcrossQ = 0; // Sum(p'x*q'y - p'y*q'x) - Numerator for 'b' (No Reflection)
        
        // Reflection case specific terms:
        double sumRefA = 0; // Sum(p'x*q'x - p'y*q'y) - Numerator for 'a' (Reflection)
        double sumRefB = 0; // Sum(p'x*q'y + p'y*q'x) - Numerator for 'b' (Reflection)

        for (var i = 0; i < count; i++)
        {
            // Normalized centered points
            var p = centeredP[i] / sigma;
            var q = centeredQ[i] / sigma;

            lambda += p.X * p.X + p.Y * p.Y;
            
            // Terms for No-Reflection
            sumPdotQ += p.X * q.X + p.Y * q.Y;
            sumPcrossQ += p.X * q.Y - p.Y * q.X;

            if (tryReflection)
            {
                // Terms for Reflection
                sumRefA += p.X * q.X - p.Y * q.Y;
                sumRefB += p.X * q.Y + p.Y * q.X;
            }
        }
        
        // Check denominator again for safety, though it should be positive if sigma > 0
        if (lambda <= Float64Utils.DefaultTolerance)
            return Identity;

        // --- 4. Solve Linear Systems and Select Best Fit ---

        // Case 1: No Reflection
        var a1 = sumPdotQ / lambda;
        var b1 = sumPcrossQ / lambda;
        var score1 = a1 * a1 + b1 * b1; // Scale squared (variance explained)

        // Case 2: Reflection
        var score2 = -1.0;
        var a2 = 0.0;
        var b2 = 0.0;

        if (tryReflection)
        {
            a2 = sumRefA / lambda;
            b2 = sumRefB / lambda;
            score2 = a2 * a2 + b2 * b2;
        }

        bool useReflection;
        double a, b; // Optimal linear coefficients in normalized space

        if (score2 > score1)
        {
            useReflection = true;
            a = a2;
            b = b2;
        }
        else
        {
            useReflection = false;
            a = a1;
            b = b1;
        }

        // --- 5. Extract Final Transformation Parameters ---

        // The scale factor is correct since P and Q were normalized by the same sigma.
        var scalingFactor = Math.Sqrt(a * a + b * b);
        
        if (scalingFactor <= Float64Utils.DefaultTolerance)
            return Identity;

        // Angle: atan2(b, a)
        var rotationAngle = LinFloat64PolarAngle.FromCosSin(a / scalingFactor, b / scalingFactor);

        // 6. Compute Translation using original centroids
        // The transformation M in the original space is M = T * S * R * F
        // T = centerQ - (S*R*F) * centerP
        // The coefficients a and b already include the optimal scale and rotation/reflection
        double mapPx, mapPy;

        if (useReflection)
        {
            // Linear part is [a  b]
            //               [b -a]
            mapPx = a * centerP.X + b * centerP.Y;
            mapPy = b * centerP.X - a * centerP.Y;
        }
        else
        {
            // Linear part is [a -b]
            //               [b  a]
            mapPx = a * centerP.X - b * centerP.Y;
            mapPy = b * centerP.X + a * centerP.Y;
        }

        var tx = centerQ.X - mapPx;
        var ty = centerQ.Y - mapPy;

        // 7. Return the final map
        return new Float64SimilarityAffineMap2D
        {
            ScalingFactor = scalingFactor,
            RotationAngle = rotationAngle,
            HasReflection = useReflection,
            Translate = LinFloat64Vector2D.Create(tx, ty)
        };
    }
    
    /// <summary>
    /// Computes the best-fitting similarity transformation (The Least Squares) that maps 
    /// sourcePoints to targetPoints. Handles both rotation and reflection cases.
    /// </summary>
    /// <param name="sourcePoints">The source points (P)</param>
    /// <param name="targetPoints">The target points (Q)</param>
    /// <returns>A Float64SimilarityAffineMap2D that minimizes the squared error.</returns>
    public static Float64SimilarityAffineMap2D FromLeastSquares1(IReadOnlyList<LinFloat64Vector2D> sourcePoints, LinFloat64Vector2D sourceCentroid, IReadOnlyList<LinFloat64Vector2D> targetPoints, LinFloat64Vector2D targetCentroid)
    {
        // 1. Compute Centroids
        var meanX = sourceCentroid.X;
        var meanY = sourceCentroid.Y;
        var meanU = targetCentroid.X;
        var meanV = targetCentroid.Y;

        // 2. Compute Centered Covariance Terms
        // We use a second pass for stability, though one-pass is possible.
        // Terms: S_xx_yy (source variance), S_xu, S_yv, S_xv, S_yu
        double sig2P = 0; // Sum(x^2 + y^2)
        double sXU = 0;   // Sum(x * u)
        double sYV = 0;   // Sum(y * v)
        double sXV = 0;   // Sum(x * v)
        double sYU = 0;   // Sum(y * u)

        using (var r1 = sourcePoints.GetEnumerator())
        using (var r2 = targetPoints.GetEnumerator())
        {
            while (r1.MoveNext() && r2.MoveNext())
            {
                var p = r1.Current;
                var q = r2.Current;

                // Centered coordinates
                var x = p.X - meanX;
                var y = p.Y - meanY;
                var u = q.X - meanU;
                var v = q.Y - meanV;

                sig2P += x * x + y * y;
                sXU += x * u;
                sYV += y * v;
                sXV += x * v;
                sYU += y * u;
            }
        }

        if (sig2P <= Float64Utils.DefaultTolerance)
            throw new InvalidOperationException("Source points are degenerate (variance is zero). Cannot compute scale.");

        // 3. Determine best mode (Rotation vs Reflection)
        // We compare the magnitude of the resulting vector (which correlates to Scale^2)
        // Rotation Terms: a = s*c, b = s*s
        // Reflection Terms: a = s*c, b = s*s (but different signs in matrix)
        
        // Rotation metric: |Sum(q * Rot(p))|^2
        var numerRotA = sXU + sYV;
        var numerRotB = sXV - sYU;
        var scoreRot = numerRotA * numerRotA + numerRotB * numerRotB;

        // Reflection metric: |Sum(q * Ref(p))|^2
        var numerRefA = sXU - sYV;
        var numerRefB = sXV + sYU;
        var scoreRef = numerRefA * numerRefA + numerRefB * numerRefB;

        double a, b;
        bool isReflection;

        if (scoreRot >= scoreRef)
        {
            isReflection = false;
            a = numerRotA / sig2P;
            b = numerRotB / sig2P;
        }
        else
        {
            isReflection = true;
            a = numerRefA / sig2P;
            b = numerRefB / sig2P;
        }

        // 4. Construct Matrix and Decompose
        // We construct the full 3x3 matrix and let the existing Decompose method
        // handle the extraction of angle, scale, etc., to ensure consistency.
        
        // Linear part M
        // If Rotation:   [ a  -b ]
        //                [ b   a ]
        // If Reflection: [ a   b ]
        //                [ b  -a ]
        
        var m00 = a;
        var m01 = isReflection ? b : -b;
        var m10 = b;
        var m11 = isReflection ? -a : a;

        // Translation t = meanQ - M * meanP
        var tx = meanU - (m00 * meanX + m01 * meanY);
        var ty = meanV - (m10 * meanX + m11 * meanY);

        var matrix = DenseMatrix.OfArray(new[,]
        {
            { m00, m01, tx },
            { m10, m11, ty },
            { 0.0, 0.0, 1.0 }
        });

        return Decompose(matrix);
    }

    /// <summary>
    /// Computes the best-fitting similarity transformation (The Least Squares) that maps 
    /// sourcePoints to targetPoints. Handles both rotation and reflection cases.
    /// </summary>
    /// <param name="sourcePoints">The source points (P)</param>
    /// <param name="targetPoints">The target points (Q)</param>
    /// <returns>A Float64SimilarityAffineMap2D that minimizes the squared error.</returns>
    public static Float64SimilarityAffineMap2D FromLeastSquares1(IReadOnlyList<LinFloat64Vector2D> sourcePoints, IReadOnlyList<LinFloat64Vector2D> targetPoints)
    {
        // 1. Compute Centroids
        double sumX = 0, sumY = 0;
        double sumU = 0, sumV = 0;
        var n = 0;

        using var e1 = sourcePoints.GetEnumerator();
        using var e2 = targetPoints.GetEnumerator();

        while (e1.MoveNext() && e2.MoveNext())
        {
            var p = e1.Current;
            var q = e2.Current;
            sumX += p.X;
            sumY += p.Y;
            sumU += q.X;
            sumV += q.Y;
            n++;
        }

        if (n < 2)
            throw new InvalidOperationException("At least 2 pairs of points are required to determine a similarity transformation.");
        
        if (e1.MoveNext() || e2.MoveNext())
            throw new ArgumentException("Input collections must have the same number of points.");

        var meanX = sumX / n;
        var meanY = sumY / n;
        var meanU = sumU / n;
        var meanV = sumV / n;

        // 2. Compute Centered Covariance Terms
        // We use a second pass for stability, though one-pass is possible.
        // Terms: S_xx_yy (source variance), S_xu, S_yv, S_xv, S_yu
        double sig2P = 0; // Sum(x^2 + y^2)
        double sXU = 0;   // Sum(x * u)
        double sYV = 0;   // Sum(y * v)
        double sXV = 0;   // Sum(x * v)
        double sYU = 0;   // Sum(y * u)

        using (var r1 = sourcePoints.GetEnumerator())
        using (var r2 = targetPoints.GetEnumerator())
        {
            while (r1.MoveNext() && r2.MoveNext())
            {
                var p = r1.Current;
                var q = r2.Current;

                // Centered coordinates
                var x = p.X - meanX;
                var y = p.Y - meanY;
                var u = q.X - meanU;
                var v = q.Y - meanV;

                sig2P += x * x + y * y;
                sXU += x * u;
                sYV += y * v;
                sXV += x * v;
                sYU += y * u;
            }
        }

        if (sig2P <= Float64Utils.DefaultTolerance)
            throw new InvalidOperationException("Source points are degenerate (variance is zero). Cannot compute scale.");

        // 3. Determine best mode (Rotation vs Reflection)
        // We compare the magnitude of the resulting vector (which correlates to Scale^2)
        // Rotation Terms: a = s*c, b = s*s
        // Reflection Terms: a = s*c, b = s*s (but different signs in matrix)
        
        // Rotation metric: |Sum(q * Rot(p))|^2
        var numerRotA = sXU + sYV;
        var numerRotB = sXV - sYU;
        var scoreRot = numerRotA * numerRotA + numerRotB * numerRotB;

        // Reflection metric: |Sum(q * Ref(p))|^2
        var numerRefA = sXU - sYV;
        var numerRefB = sXV + sYU;
        var scoreRef = numerRefA * numerRefA + numerRefB * numerRefB;

        double a, b;
        bool isReflection;

        if (scoreRot >= scoreRef)
        {
            isReflection = false;
            a = numerRotA / sig2P;
            b = numerRotB / sig2P;
        }
        else
        {
            isReflection = true;
            a = numerRefA / sig2P;
            b = numerRefB / sig2P;
        }

        // 4. Construct Matrix and Decompose
        // We construct the full 3x3 matrix and let the existing Decompose method
        // handle the extraction of angle, scale, etc., to ensure consistency.
        
        // Linear part M
        // If Rotation:   [ a  -b ]
        //                [ b   a ]
        // If Reflection: [ a   b ]
        //                [ b  -a ]
        
        var m00 = a;
        var m01 = isReflection ? b : -b;
        var m10 = b;
        var m11 = isReflection ? -a : a;

        // Translation t = meanQ - M * meanP
        var tx = meanU - (m00 * meanX + m01 * meanY);
        var ty = meanV - (m10 * meanX + m11 * meanY);

        var matrix = DenseMatrix.OfArray(new[,]
        {
            { m00, m01, tx },
            { m10, m11, ty },
            { 0.0, 0.0, 1.0 }
        });

        return Decompose(matrix);
    }

    /// <summary>
    /// Decompose a 3x3 homogeneous similarity matrix into the product
    /// of 4 matrices T S R F then extracts main transformation parameters.
    /// S: a uniform scaling matrix (if identity, no scaling is present)
    /// R: a rotation around the origin matrix (if identity, rotation angle = 0)
    /// T: translation matrix (if identity, no translation is present)
    /// F: either a reflection on the x-axis diagonal(1, -1, 1) or the
    ///    identity matrix depending on the sign of the determinant of the input matrix
    /// </summary>
    /// <param name="matrix"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public static Float64SimilarityAffineMap2D Decompose(Matrix<double> matrix)
    {
        if (matrix.RowCount != 3 || matrix.ColumnCount != 3)
            throw new ArgumentException("M must be 3x3.");
        
        // Robust epsilons
        const double epsScale = Float64Utils.DefaultTolerance;
        const double epsOrtho = Float64Utils.DefaultTolerance;

        if (Math.Abs(matrix[2,0]) > epsOrtho ||
            Math.Abs(matrix[2,1]) > epsOrtho ||
            Math.Abs(matrix[2,2] - 1.0) > epsOrtho)
            throw new InvalidOperationException("Matrix is not a proper homogeneous 2D affine transform");

        // Extract A and t from M
        double a11 = matrix[0, 0], a12 = matrix[0, 1], tx = matrix[0, 2];
        double a21 = matrix[1, 0], a22 = matrix[1, 1], ty = matrix[1, 2];

        // Compute scale s via Frobenius norm
        var s = Math.Sqrt(
            (a11 * a11 + a12 * a12 + a21 * a21 + a22 * a22) / 2
        );

        // If s is ~0, the linear part is (near) zero. Treat as degenerate:
        // we'll report s=0, R=I, angle=0, center=(0,0), reflection=false.
        if (s < epsScale)
        {
            return new Float64SimilarityAffineMap2D
            {
                ScalingFactor = 0.0,
                HasReflection = false,
                RotationAngle = LinFloat64PolarAngle.Angle0,
                Translate = LinFloat64Vector2D.Create(tx, ty)
            };
        }

        // After s and Q = A / s:
        var q11 = a11 / s;
        var q21 = a21 / s;

        var q12 = a12 / s;
        var q22 = a22 / s;

        // Expected for proper rotation: [q11 q12; q21 q22] ≈ [ c -s; s  c ]
        // For improper (with fixed F):  ≈ [ c  s;  s -c ]
        var dot = q11 * q12 + q21 * q22;                // should be ~0
        var n1 = Math.Sqrt(q11 * q11 + q21 * q21) - 1; // should be ~0
        var n2 = Math.Sqrt(q12 * q12 + q22 * q22) - 1; // should be ~0

        if (Math.Abs(dot) > epsOrtho || Math.Abs(n1) > epsOrtho || Math.Abs(n2) > epsOrtho)
            throw new InvalidOperationException("Matrix is not a valid similarity transformation");

        var detA = a11 * a22 - a12 * a21;
        var hasReflection = detA < 0.0;

        // Build proper rotation R that rotates the x-axis
        var r11 = q11;
        var r21 = q21;

        // Optional re-orthonormalization (Gram-Schmidt lite)
        var c1 = Math.Sqrt(r11 * r11 + r21 * r21);
        if (c1 > epsOrtho) { r11 /= c1; r21 /= c1; }

        // Angle from the rotation matrix
        var theta = LinFloat64PolarAngle.FromCosSin(r11, r21);

        return new Float64SimilarityAffineMap2D
        {
            ScalingFactor = s,
            HasReflection = hasReflection,
            RotationAngle = theta,
            Translate = LinFloat64Vector2D.Create(tx, ty)
        };
    }
    

    public required bool HasReflection { get; init; }

    public required LinFloat64PolarAngle RotationAngle { get; init; }

    public required double ScalingFactor { get; init; }

    public required LinFloat64Vector2D Translate { get; init; }

    public bool IsDegenerate
        => ScalingFactor <= Float64Utils.DefaultTolerance;
    
    public bool SwapsHandedness 
        => HasReflection;


    public bool IsSimilarity(double tolerance = Float64Utils.DefaultTolerance)
    {
        if (Math.Abs(ScalingFactor) < tolerance)
            return false;

        var a = GetLinearMatrix();
        var s = ScalingFactor;

        var q11 = a[0, 0] / s;
        var q12 = a[0, 1] / s;
        var q21 = a[1, 0] / s;
        var q22 = a[1, 1] / s;

        var dot = q11 * q12 + q21 * q22;
        var n1 = Math.Sqrt(q11 * q11 + q21 * q21);
        var n2 = Math.Sqrt(q12 * q12 + q22 * q22);

        return Math.Abs(dot) <= tolerance &&
               Math.Abs(n1 - 1) <= tolerance &&
               Math.Abs(n2 - 1) <= tolerance;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double[,] GetScalingMatrix()
    {
        var s = ScalingFactor;

        return new[,]
        {
            { s, 0, 0 },
            { 0, s, 0 },
            { 0, 0, 1 }
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double[,] GetScalingMatrixInverse()
    {
        if (IsDegenerate)
            throw new InvalidOperationException("Non-invertible: scale ≈ 0");

        var s = 1d / ScalingFactor;

        return new[,]
        {
            { s, 0, 0 },
            { 0, s, 0 },
            { 0, 0, 1 }
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double[,] GetRotationMatrix()
    {
        var c = RotationAngle.CosValue;
        var s = RotationAngle.SinValue;

        return new[,]
        {
            { c, -s, 0 },
            { s,  c, 0 },
            { 0,  0, 1 }
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double[,] GetRotationMatrixInverse()
    {
        var c = RotationAngle.CosValue;
        var s = RotationAngle.SinValue;

        return new[,]
        {
            {  c, s, 0 },
            { -s, c, 0 },
            {  0, 0, 1 }
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double[,] GetReflectionMatrix()
    {
        return new double[,]
        {
            { 1,  0, 0 },
            { 0, HasReflection ? -1 : 1, 0 },
            { 0,  0, 1 }
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double[,] GetTranslationMatrix()
    {
        var tx = Translate.X;
        var ty = Translate.Y;

        return new[,]
        {
            { 1, 0, tx },
            { 0, 1, ty },
            { 0, 0, 1 }
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double[,] GetTranslationMatrixInverse()
    {
        var tx = -Translate.X;
        var ty = -Translate.Y;

        return new[,]
        {
            { 1, 0, tx },
            { 0, 1, ty },
            { 0, 0, 1 }
        };
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public DenseMatrix GetLinearMatrix()
    {
        var s = ScalingFactor;
        var c = RotationAngle.CosValue;
        var sn = RotationAngle.SinValue;
        var rf = HasReflection ? -1.0 : 1.0;

        return DenseMatrix.OfArray(new[,]
        {
            { s * c,   -s * sn * rf, 0 },
            { s * sn,   s * c * rf,  0 },
            { 0,        0,           1 }
        });
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public DenseMatrix GetLinearMatrixInverse()
    {
        if (IsDegenerate)
            throw new InvalidOperationException("Non-invertible: scale ≈ 0");

        var sInv = 1.0 / ScalingFactor;
        var c = RotationAngle.CosValue;
        var sn = RotationAngle.SinValue;
        var rf = HasReflection ? -1.0 : 1.0;

        // F * R^-1 * S^-1
        return DenseMatrix.OfArray(new[,]
        {
            {  sInv * c,       sInv * sn,     0 },
            { -rf * sInv * sn, rf * sInv * c, 0 },
            {  0,              0,             1 }
        });
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public DenseMatrix GetFullMatrix()
    {
        var s = ScalingFactor;
        var c = RotationAngle.CosValue;
        var sn = RotationAngle.SinValue;
        var rf = HasReflection ? -1.0 : 1.0;
        var tx = Translate.X;
        var ty = Translate.Y;

        return DenseMatrix.OfArray(new[,]
        {
            { s * c,   -s * sn * rf, tx },
            { s * sn,   s * c * rf,  ty },
            { 0,        0,           1 }
        });
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public DenseMatrix GetFullMatrixInverse()
    {
        if (IsDegenerate)
            throw new InvalidOperationException("Non-invertible: scale ≈ 0");

        var sInv = 1.0 / ScalingFactor;
        var c = RotationAngle.CosValue;
        var sn = RotationAngle.SinValue;
        var rf = HasReflection ? -1.0 : 1.0;
        var tx = Translate.X;
        var ty = Translate.Y;

        // First compute linear inverse
        var m00 = sInv * c;
        var m01 = sInv * sn;
        var m10 = -rf * sInv * sn;
        var m11 = rf * sInv * c;

        // Translation inverse is -L^-1 * t
        var itx = -(m00 * tx + m01 * ty);
        var ity = -(m10 * tx + m11 * ty);

        return DenseMatrix.OfArray(new[,]
        {
            { m00, m01, itx },
            { m10, m11, ity },
            { 0,   0,   1 }
        });
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64SimilarityAffineMap2D MapUsing(Float64SimilarityAffineMap2D m2)
    {
        return Decompose(
            m2.GetFullMatrix() * GetFullMatrix()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64SimilarityAffineMap2D Map(Float64SimilarityAffineMap2D m2)
    {
        return Decompose(
            GetFullMatrix() * m2.GetFullMatrix()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D MapPoint(double px, double py)
    {
        var s = ScalingFactor;
        var c = RotationAngle.CosValue;
        var sn = RotationAngle.SinValue;
        var rf = HasReflection ? -1.0 : 1.0;
        var tx = Translate.X;
        var ty = Translate.Y;

        var x = s * c * px - s * sn * rf * py + tx;
        var y = s * sn * px + s * c * rf * py + ty;

        return LinFloat64Vector2D.Create(x, y);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D MapVector(double vx, double vy)
    {
        var s = ScalingFactor;
        var c = RotationAngle.CosValue;
        var sn = RotationAngle.SinValue;
        var rf = HasReflection ? -1.0 : 1.0;

        var x = s * c * vx - s * sn * rf * vy;
        var y = s * sn * vx + s * c * rf * vy;

        return LinFloat64Vector2D.Create(x, y);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D MapNormal(double nx, double ny, bool makeUnit = false)
    {
        if (IsDegenerate)
            throw new InvalidOperationException("Non-invertible: scale ≈ 0");

        var sInv = 1.0 / ScalingFactor;
        var c = RotationAngle.CosValue;
        var sn = RotationAngle.SinValue;
        var rf = HasReflection ? -1.0 : 1.0;

        // Use (L^-1)^T
        var x = sInv * (c * nx - rf * sn * ny);
        var y = sInv * (sn * nx + rf * c * ny);

        if (!makeUnit)
            return LinFloat64Vector2D.Create(x, y);

        var n = Math.Sqrt(x * x + y * y);

        return n > Float64Utils.DefaultTolerance
            ? LinFloat64Vector2D.Create(x / n, y / n) 
            : LinFloat64Vector2D.Create(x, y);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64PolarAngle MapAngle(double angle)
    {
        var vx = Math.Cos(angle);
        var vy = Math.Sin(angle);

        var c = RotationAngle.CosValue;
        var sn = RotationAngle.SinValue;
        var rf = HasReflection ? -1.0 : 1.0;

        var x =  c * vx - sn * rf * vy;
        var y =  sn * vx + c  * rf * vy;

        var n = Math.Sqrt(x * x + y * y);

        return LinFloat64PolarAngle.FromCosSin(x / n, y / n);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64SimilarityAffineMap2D GetInverseMap()
    {
        if (IsDegenerate)
            throw new InvalidOperationException("Non-invertible: scale ≈ 0");
        
        var sInv = 1.0 / ScalingFactor;

        // angle rule depends on handedness
        var thetaInv = 
            HasReflection ? RotationAngle : RotationAngle.NegativeAngle();

        // Compute inverse translation: -(F * R^{-1} * S^{-1}) * t
        var c = RotationAngle.CosValue;
        var sn = RotationAngle.SinValue;

        var x1 = Translate.X * sInv;          // S^{-1}
        var y1 = Translate.Y * sInv;

        var x2 =  c * x1 + sn * y1;          // R^{-1}
        var y2 = -sn * x1 + c * y1;

        var rf = HasReflection ? -1.0 : 1.0; // F
        var x3 =  x2;
        var y3 =  rf * y2;

        return new Float64SimilarityAffineMap2D
        {
            ScalingFactor = sInv,
            RotationAngle = thetaInv,
            HasReflection = HasReflection,
            Translate = LinFloat64Vector2D.Create(-x3, -y3)
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsValid()
    {
        return RotationAngle.IsValid() && 
               Translate.IsValid() &&
               ScalingFactor.IsValid() && 
               ScalingFactor > 0 &&
               IsSimilarity();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsIdentity()
    {
        return !SwapsHandedness &&
               ScalingFactor.IsOne() &&
               RotationAngle.IsZero() &&
               Translate.IsZero();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D MapPoint(ILinFloat64Vector2D point)
    {
        return MapPoint(
            point.Item1, 
            point.Item2
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D MapVector(ILinFloat64Vector2D vector)
    {
        return MapVector(
            vector.Item1, 
            vector.Item2
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D MapNormal(ILinFloat64Vector2D normal)
    {
        return MapNormal(
            normal.Item1, 
            normal.Item2
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SquareMatrix3 GetSquareMatrix3()
    {
        return new SquareMatrix3(GetArray2D());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double[,] GetArray2D()
    {
        return GetFullMatrix().AsArray();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IFloat64AffineMap2D GetInverseAffineMap()
    {
        return GetInverseMap();
    }



    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //private static double[,] Transpose(double[,] m)
    //{
    //    return new[,]
    //    {
    //        { m[0, 0], m[1, 0], m[2, 0] },
    //        { m[0, 1], m[1, 1], m[2, 1] },
    //        { m[0, 2], m[1, 2], m[2, 2] },
    //    };
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //private static double[] Multiply(double[,] a, double[] b)
    //{
    //    return
    //    [
    //        a[0,0] * b[0] + a[0,1] * b[1] + a[0,2] * b[2],
    //        a[1,0] * b[0] + a[1,1] * b[1] + a[1,2] * b[2],
    //        a[2,0] * b[0] + a[2,1] * b[1] + a[2,2] * b[2]
    //    ];
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //private static double[] Multiply(double[] a, double[,] b)
    //{
    //    return
    //    [
    //        a[0] * b[0,0] + a[1] * b[1,0] + a[2] * b[2,0],
    //        a[0] * b[0,1] + a[1] * b[1,1] + a[2] * b[2,1],
    //        a[0] * b[0,2] + a[1] * b[1,2] + a[2] * b[2,2]
    //    ];
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //private static double[,] Multiply(double[,] a, double[,] b)
    //{
    //    return new[,]
    //    {
    //        {
    //            a[0,0] * b[0,0] + a[0,1] * b[1,0] + a[0,2] * b[2,0],
    //            a[0,0] * b[0,1] + a[0,1] * b[1,1] + a[0,2] * b[2,1],
    //            a[0,0] * b[0,2] + a[0,1] * b[1,2] + a[0,2] * b[2,2]
    //        },
    //        {
    //            a[1,0] * b[0,0] + a[1,1] * b[1,0] + a[1,2] * b[2,0],
    //            a[1,0] * b[0,1] + a[1,1] * b[1,1] + a[1,2] * b[2,1],
    //            a[1,0] * b[0,2] + a[1,1] * b[1,2] + a[1,2] * b[2,2]
    //        },
    //        {
    //            a[2,0] * b[0,0] + a[2,1] * b[1,0] + a[2,2] * b[2,0],
    //            a[2,0] * b[0,1] + a[2,1] * b[1,1] + a[2,2] * b[2,1],
    //            a[2,0] * b[0,2] + a[2,1] * b[1,2] + a[2,2] * b[2,2]
    //        }
    //    };
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //private static double[,] Multiply(params double[][,] ms)
    //{
    //    if (ms == null || ms.Length == 0)
    //        throw new ArgumentException("No matrices");

    //    var result = ms[0];

    //    // multiply in listed order
    //    for (var i = 1; i < ms.Length; i++)
    //        result = Multiply(result, ms[i]);

    //    return result;
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public double[,] GetLinearMatrix()
    //{
    //    return Multiply(
    //        GetScalingMatrix(),
    //        GetRotationMatrix(),
    //        GetReflectionMatrix()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public double[,] GetLinearMatrixInverse()
    //{
    //    return Multiply(
    //        GetReflectionMatrix(),
    //        GetRotationMatrixInverse(), 
    //        GetScalingMatrixInverse()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public double[,] GetFullMatrix()
    //{
    //    return Multiply(
    //        GetTranslationMatrix(),
    //        GetScalingMatrix(),
    //        GetRotationMatrix(),
    //        GetReflectionMatrix()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public double[,] GetFullMatrixInverse()
    //{
    //    return Multiply(
    //        GetReflectionMatrix(),
    //        GetRotationMatrixInverse(), 
    //        GetScalingMatrixInverse(),
    //        GetTranslationMatrixInverse()
    //    );
    //}


    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public (double, double) MapPoint(double px, double py)
    //{
    //    var p = Multiply(GetFullMatrix(), [px, py, 1]);

    //    return (p[0], p[1]);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public (double, double) MapVector(double vx, double vy)
    //{
    //    var v = Multiply(GetFullMatrix(), [vx, vy, 0]);

    //    return (v[0], v[1]);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public (double, double) MapNormal(double nx, double ny)
    //{
    //    // Use inverse-transpose of the linear part; ignore translation
    //    var invLinT = Transpose(GetLinearMatrixInverse());

    //    var v = Multiply([nx, ny, 0], invLinT);

    //    return (v[0], v[1]);
    //}

}