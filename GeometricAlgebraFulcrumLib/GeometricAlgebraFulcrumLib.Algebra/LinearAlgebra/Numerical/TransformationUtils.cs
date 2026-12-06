using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;

using RealVector = Vector<double>;
using RealMatrix = Matrix<double>;

public static class TransformationUtils
{
    public static RealVector ApplyTranslation(this RealVector point, RealVector translationVector)
    {
        return point + translationVector;
    }

    /// <summary>
    /// Scale the point around the origin
    /// </summary>
    /// <param name="point"></param>
    /// <param name="scalingFactor"></param>
    /// <returns></returns>
    public static RealVector ApplyUniformScaling(this RealVector point, double scalingFactor)
    {
        return scalingFactor * point;
    }

    /// <summary>
    /// Scale the point around a given origin 
    /// </summary>
    /// <param name="point"></param>
    /// <param name="scalingFactor"></param>
    /// <param name="scalingOrigin"></param>
    /// <returns></returns>
    public static RealVector ApplyUniformScaling(this RealVector point, double scalingFactor, RealVector scalingOrigin)
    {
        return scalingFactor * point + (1 - scalingFactor) * scalingOrigin;
    }
    
    /// <summary>
    /// Scale the point around the origin parallel to a given direction
    /// </summary>
    /// <param name="point"></param>
    /// <param name="scalingFactor"></param>
    /// <param name="scalingDirection"></param>
    /// <returns></returns>
    public static RealVector ApplyDirectionalScaling(this RealVector point, double scalingFactor, RealVector scalingDirection)
    {
        return point + (scalingFactor - 1) * point.DotProduct(scalingDirection) / scalingDirection.L2NormSquared() * scalingDirection;
    }

    /// <summary>
    /// Scale the point parallel to a given direction around a given origin
    /// </summary>
    /// <param name="point"></param>
    /// <param name="scalingFactor"></param>
    /// <param name="scalingOrigin"></param>
    /// <param name="scalingDirection"></param>
    /// <returns></returns>
    public static RealVector ApplyDirectionalScaling(this RealVector point, double scalingFactor, RealVector scalingOrigin, RealVector scalingDirection)
    {
        return point + (scalingFactor - 1) * (point - scalingOrigin).DotProduct(scalingDirection) / scalingDirection.L2NormSquared() * scalingDirection;
    }

    /// <summary>
    /// Reflect the point in a reflection point
    /// </summary>
    /// <param name="point"></param>
    /// <param name="reflectionPoint"></param>
    /// <returns></returns>
    public static RealVector ApplyPointReflection(this RealVector point, RealVector reflectionPoint)
    {
        return 2 * reflectionPoint - point;
    }

    /// <summary>
    /// Reflect the point in a mirror hyperplane defined using the origin and normal
    /// </summary>
    /// <param name="point"></param>
    /// <param name="mirrorNormal"></param>
    /// <returns></returns>
    public static RealVector ApplyHyperPlaneReflection(this RealVector point, RealVector mirrorNormal)
    {
        return point - 2 * point.DotProduct(mirrorNormal) / mirrorNormal.L2NormSquared() * mirrorNormal;
    }

    /// <summary>
    /// Reflect the point in a mirror hyperplane defined using a signed-distance and normal
    /// </summary>
    /// <param name="point"></param>
    /// <param name="mirrorDistance"></param>
    /// <param name="mirrorNormal"></param>
    /// <returns></returns>
    public static RealVector ApplyHyperPlaneReflection(this RealVector point, double mirrorDistance, RealVector mirrorNormal)
    {
        var mirrorUnitNormal = mirrorNormal.Normalize(2);
        return point - 2 * (point.DotProduct(mirrorUnitNormal) - mirrorDistance) * mirrorUnitNormal;
    }

    /// <summary>
    /// Reflect the point in a mirror hyperplane defined using a point and normal
    /// </summary>
    /// <param name="point"></param>
    /// <param name="mirrorPoint"></param>
    /// <param name="mirrorNormal"></param>
    /// <returns></returns>
    public static RealVector ApplyHyperPlaneReflection(this RealVector point, RealVector mirrorPoint, RealVector mirrorNormal)
    {
        return point - 2 * (point - mirrorPoint).DotProduct(mirrorNormal) / mirrorNormal.L2NormSquared() * mirrorNormal;
    }
    
    /// <summary>
    /// Efficiently applies a Givens rotation to a vector in the plane spanned by axes i and j.
    /// </summary>
    /// <param name="point">The original vector.</param>
    /// <param name="i">The first axis index.</param>
    /// <param name="j">The second axis index.</param>
    /// <param name="angle">The rotation angle.</param>
    public static RealVector ApplyGivensRotation(this RealVector point, int i, int j, LinFloat64PolarAngle angle)
    {
        if (i < 0 || j < 0 || i >= point.Count || j >= point.Count)
            throw new ArgumentOutOfRangeException("", "Indices must be within the dimensions of the vector.");
            
        if (i == j) 
            return point.Clone();

        var result = point.Clone();
        var cos = angle.Cos();
        var sin = angle.Sin();

        var vi = point[i];
        var vj = point[j];

        // Apply 2D rotation matrix logic to the specific components
        result[i] = cos * vi - sin * vj;
        result[j] = sin * vi + cos * vj;

        return result;
    }
    
    /// <summary>
    /// Map a point using a linear square matrix
    /// </summary>
    /// <param name="point"></param>
    /// <param name="matrix"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public static RealVector ApplyLinearMap(this RealVector point, RealMatrix matrix)
    {
        if (!matrix.IsSquare() || point.Count != matrix.RowCount)
            throw new ArgumentException("Matrix size mismatch.");
        
        return matrix * point;
    }

    /// <summary>
    /// Map a point using an affine matrix with n rows and (n+1) columns where n is the size of the point
    /// </summary>
    /// <param name="point"></param>
    /// <param name="matrix"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public static RealVector ApplyAffineMap(this RealVector point, RealMatrix matrix)
    {
        if (point.Count != matrix.ColumnCount - 1 || point.Count != matrix.RowCount)
            throw new ArgumentException("Matrix size mismatch.");
        
        return matrix * point.AppendOne();
    }
    
    
    /// <summary>
    /// Orthogonal projection of a point into a plane defined by a point and a normal vector.
    /// Formula: P_new = P - ((P - Q) . n)n
    /// </summary>
    public static RealVector ApplyOrthogonalProjection(this RealVector point, RealVector planePoint, RealVector planeNormal)
    {
        // Ensure the normal is a unit vector as required by the formula
        var n = planeNormal.Normalize(2);
        
        var dotProduct = (point - planePoint).DotProduct(n);
        return point - dotProduct * n;
    }

    /// <summary>
    /// Perspective projection from an eye point into a plane defined by a point and a normal vector.
    /// Formula: P_new = (((E - Q) . n)P + ((Q - P) . n)E) / ((E - P) . n)
    /// </summary>
    public static RealVector ApplyPerspectiveProjection(this RealVector point, RealVector planePoint, RealVector planeNormal, RealVector eyePoint, double tolerance = Float64Utils.DefaultTolerance)
    {
        // Ensure the normal is a unit vector as required by the formula
        var n = planeNormal.Normalize(2);

        var eMinusQDot = (eyePoint - planePoint).DotProduct(n);
        var qMinusPDot = (planePoint - point).DotProduct(n);
        var eMinusPDot = (eyePoint - point).DotProduct(n);

        // If the ray is perfectly parallel to the projection plane, it never intersects
        if (Math.Abs(eMinusPDot) < tolerance)
            throw new DivideByZeroException("The ray from the eye point to the target point is parallel to the projection plane.");

        var numerator = (eMinusQDot * point) + (qMinusPDot * eyePoint);
        return numerator / eMinusPDot;
    }
    
    
    /// <summary>
    /// Spherical Inversion: Reflects a point through a hypersphere defined by a center and a radius.
    /// </summary>
    public static RealVector ApplyConformalSphericalInversion(this RealVector point, RealVector center, double radius, double tolerance = Float64Utils.DefaultTolerance)
    {
        var diff = point - center;
        var normSq = diff.L2Norm();

        // Handle the singularity at the center point mapping to infinity gracefully
        if (normSq < tolerance)
            throw new DivideByZeroException("Cannot invert a point matching the sphere center (maps to infinity).");

        var scale = radius * radius / normSq;
        return center + diff * scale;
    }

    /// <summary>
    /// Conformal Transversion (Special Conformal Transformation): Equivalent to an inversion at
    /// the unit origin sphere, a translation, and a second unit origin inversion.
    /// </summary>
    public static RealVector ApplyConformalTransversion(this RealVector point, RealVector translationVector, double tolerance = Float64Utils.DefaultTolerance)
    {
        // BUG FIX: Use DotProduct with itself to get the squared L2 Norm (||x||^2)
        // This avoids the square root calculation of standard L2Norm() and provides the correct mathematical scalar.
        var xSq = point.DotProduct(point);
        var tSq = translationVector.DotProduct(translationVector);
        var xDotT = point.DotProduct(translationVector);

        var denominator = 1.0 + 2.0 * xDotT + tSq * xSq;

        if (Math.Abs(denominator) < tolerance)
            throw new InvalidOperationException("Transversion resulted in a denominator singularity (point maps to infinity).");

        // Numerator: x + ||x||^2 * t
        var numerator = point + xSq * translationVector;
        return numerator / denominator;
    }

    /// <summary>
    /// Circle Reflection: Reflects a point across a circle defined by an orthogonal plane-sphere intersection.
    /// </summary>
    public static RealVector ApplyConformalCircleReflection(this RealVector point, RealVector center, double radius, RealVector planeNormal)
    {
        // Ensure the normal is a unit vector
        var n = planeNormal.Normalize(2);

        // Step 1: Reflect across the plane passing through 'center'
        var diff = point - center;
        var dot = diff.DotProduct(n);
        var xPlaneReflected = point - 2.0 * dot * n;

        // Step 2: Invert through the sphere centered at 'center'
        return xPlaneReflected.ApplyConformalSphericalInversion(center, radius);
    }

    /// <summary>
    /// Loxodromic Transformation: Simultaneously scales and rotates space continuously relative to
    /// a source and sink point.
    /// </summary>
    public static RealVector ApplyConformalLoxodromic(this RealVector x, RealVector source, RealVector sink, double scaleFactor, RealMatrix rotationMatrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        // Step 1: Translate source to origin
        var x1 = x - source;

        // Step 2: Unit spherical inversion at the origin
        var normSq1 = x1.DotProduct(x1);
        var x2 = normSq1.IsNearZero(tolerance) 
            ? throw new DivideByZeroException()
            : x1 / normSq1;

        // Compute the transformed sink coordinate in inverted space
        var sinkTranslated = sink - source;
        var sinkNormSq = sinkTranslated.DotProduct(sinkTranslated);
        var sinkInverted = sinkTranslated / sinkNormSq;

        // Step 3: Translate transformed sink to origin
        var x3 = x2 - sinkInverted;

        // Step 4: Apply uniform scaling and orthogonal linear rotation
        var x4 = scaleFactor * (rotationMatrix * x3);

        // Step 5: Reverse the transformations
        var x5 = x4 + sinkInverted;
        var normSq5 = x5.DotProduct(x5);
        var x6 = normSq5 < tolerance ? x5.Clone() : x5 / normSq5;

        return x6 + source;
    }

    /// <summary>
    /// 3D Circular Rotation: Rotates space continuously along circular orbits generated by a fixed circle.
    /// </summary>
    public static RealVector ApplyConformalCircularRotation3D(this RealVector point, RealVector center, double radius, RealVector planeNormal, LinFloat64PolarAngle angle)
    {
        if (point.Count != 3 || center.Count != 3 || planeNormal.Count != 3)
            throw new ArgumentException("Circular Rotation helper is optimized for 3D vectors.");

        var n = planeNormal.Normalize(2);

        // Find an arbitrary unit vector u orthogonal to n to locate a pole on the circle
        var u = n.GetOrthogonalUnitVector();
	        
        // Pick mapping pole p on the circle
        var p = center + radius * u;

        // Inversion radius choice R = 2r provides perfect numerical stability
        var inversionRadius = 2.0 * radius;

        // Step 1: Invert x through a sphere at pole p to map the circle to a straight line
        var x1 = point.ApplyConformalSphericalInversion(p, inversionRadius);

        // Step 2: Perform an axis-angle rotation in inverted space around the line image.
        // The line passes through q = center - (radius * u) and is directed along w = n x u
        var q = center - radius * u;
        var w = CrossProduct3D(n, u).Normalize(2);

        var x2 = RotateAroundAxis3D(x1, q, w, angle);

        // Step 3: Invert back through the pole sphere to return to physical space
        return x2.ApplyConformalSphericalInversion(p, inversionRadius);
        
        static RealVector CrossProduct3D(RealVector left, RealVector right)
        {
            var result = CreateVector.Dense<double>(3);
            result[0] = left[1] * right[2] - left[2] * right[1];
            result[1] = left[2] * right[0] - left[0] * right[2];
            result[2] = left[0] * right[1] - left[1] * right[0];
            return result;
        }

        static RealVector RotateAroundAxis3D(RealVector point, RealVector axisPoint, RealVector axisUnitDirection, LinFloat64PolarAngle angle)
        {
            var localPos = point - axisPoint;
            var cosTheta = angle.Cos();
            var sinTheta = angle.Sin();

            // Rodrigues' Rotation Formula
            var cross = CrossProduct3D(axisUnitDirection, localPos);
            var dot = axisUnitDirection.DotProduct(localPos);

            var rotatedLocal = localPos * cosTheta + cross * sinTheta + axisUnitDirection * dot * (1.0 - cosTheta);
            return axisPoint + rotatedLocal;
        }
    }


}