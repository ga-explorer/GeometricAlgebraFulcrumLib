using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Basis;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space4D;

public static class LinFloat64Vector4DAffineUtils
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64Scalar VectorLengthXy(this IQuad<double> tuple)
    {
        return (tuple.Item1.Square() + tuple.Item2.Square()).Sqrt();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64Scalar VectorLengthXz(this IQuad<double> tuple)
    {
        return (tuple.Item1.Square() + tuple.Item3.Square()).Sqrt();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64Scalar VectorLengthYz(this IQuad<double> tuple)
    {
        return (tuple.Item2.Square() + tuple.Item3.Square()).Sqrt();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D Lerp(this double t, IQuad<double> v1, IQuad<double> v2)
    {
        var s = 1.0d - t;

        return LinFloat64Vector4D.Create(
            s * v1.Item1 + t * v2.Item1,
            s * v1.Item2 + t * v2.Item2,
            s * v1.Item3 + t * v2.Item3,
            s * v1.Item4 + t * v2.Item4
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<LinFloat64Vector4D> Lerp(this IEnumerable<double> tList, IQuad<double> v1, IQuad<double> v2)
    {
        return tList.Select(t => t.Lerp(v1, v2));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64Scalar Determinant(this IQuad<double> v1, IQuad<double> v2, IQuad<double> v3)
    {
        return v1.Item1 * (v2.Item2 * v3.Item3 - v2.Item3 * v3.Item2) +
               v1.Item2 * (v2.Item3 * v3.Item1 - v2.Item1 * v3.Item3) +
               v1.Item3 * (v2.Item1 * v3.Item2 - v2.Item2 * v3.Item1);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D TranslateBy(this IQuad<double> vector, double translationX, double translationY, double translationZ, double translationW)
    {
        return LinFloat64Vector4D.Create(
            translationX + vector.Item1,
            translationY + vector.Item2,
            translationZ + vector.Item3,
            translationW + vector.Item4
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D TranslateBy(this IQuad<double> vector, IQuad<double> translationVector)
    {
        return LinFloat64Vector4D.Create(
            translationVector.Item1 + vector.Item1,
            translationVector.Item2 + vector.Item2,
            translationVector.Item3 + vector.Item3,
            translationVector.Item4 + vector.Item4
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D ScaleBy(this IQuad<double> vector, double scaleFactor)
    {
        return LinFloat64Vector4D.Create(
            scaleFactor * vector.Item1,
            scaleFactor * vector.Item2,
            scaleFactor * vector.Item3,
            scaleFactor * vector.Item4
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D ScaleBy(this IQuad<double> vector, double scaleFactorX, double scaleFactorY, double scaleFactorZ, double scaleFactorW)
    {
        return LinFloat64Vector4D.Create(
            scaleFactorX * vector.Item1,
            scaleFactorY * vector.Item2,
            scaleFactorZ * vector.Item3,
            scaleFactorZ * vector.Item4
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D ScaleBy(this IQuad<double> vector, IQuad<double> scaleFactorVector)
    {
        return LinFloat64Vector4D.Create(
            scaleFactorVector.Item1 * vector.Item1,
            scaleFactorVector.Item2 * vector.Item2,
            scaleFactorVector.Item3 * vector.Item3,
            scaleFactorVector.Item4 * vector.Item4
        );
    }

    /// <summary>
    /// Rotate in the yz-plane by given angle
    /// </summary>
    /// <param name="vector"></param>
    /// <param name="angle"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D YzRotateBy(this IQuad<double> vector, ILinFloat64Angle angle)
    {
        var cosAngle = angle.CosValue;
        var sinAngle = angle.SinValue;

        return LinFloat64Vector4D.Create(
            vector.Item1,
            vector.Item2 * cosAngle - vector.Item3 * sinAngle,
            vector.Item2 * sinAngle + vector.Item3 * cosAngle,
            vector.Item4
        );
    }

    /// <summary>
    /// Rotate in the zx-plane by given angle
    /// </summary>
    /// <param name="vector"></param>
    /// <param name="angle"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D ZxRotateBy(this IQuad<double> vector, ILinFloat64Angle angle)
    {
        var cosAngle = angle.CosValue;
        var sinAngle = angle.SinValue;

        return LinFloat64Vector4D.Create(
            vector.Item1 * cosAngle + vector.Item3 * sinAngle,
            vector.Item2,
            -vector.Item1 * sinAngle + vector.Item3 * cosAngle,
            vector.Item4
        );
    }

    /// <summary>
    /// Rotate in the xy-plane by given angle
    /// </summary>
    /// <param name="vector"></param>
    /// <param name="angle"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D XyRotateBy(this IQuad<double> vector, ILinFloat64Angle angle)
    {
        var cosAngle = angle.CosValue;
        var sinAngle = angle.SinValue;

        return LinFloat64Vector4D.Create(
            vector.Item1 * cosAngle - vector.Item2 * sinAngle,
            vector.Item1 * sinAngle + vector.Item2 * cosAngle,
            vector.Item3,
            vector.Item4
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D YzRotateByDegrees(this IQuad<double> vector, double angle)
    {
        return vector.YzRotateBy(angle.DegreesToPolarAngle());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D ZxRotateByDegrees(this IQuad<double> vector, double angle)
    {
        return vector.ZxRotateBy(angle.DegreesToPolarAngle());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D XyRotateByDegrees(this IQuad<double> vector, double angle)
    {
        return vector.XyRotateBy(angle.DegreesToPolarAngle());
    }

    //public static LinFloat64Vector4D RotateToUnitVector(this IQuad<double> vector1, IQuad<double> unitVector, ILinFloat64Angle angle)
    //{
    //    Debug.Assert(
    //        vector1.IsNearUnit() &&
    //        unitVector.IsNearUnit()
    //    );

    //    // Create a unit normal to u in the u-v rotational plane
    //    var v1Dot2 = unitVector.VectorDot(vector1);

    //    var v1 = v1Dot2.Abs().IsNearOne()
    //        ? vector1.GetNormal()
    //        : unitVector.VectorSubtract(vector1.VectorTimes(v1Dot2));

    //    var v1Length = LinFloat64Vector4DUtils.L2Norm(v1);

    //    Debug.Assert(
    //        v1.VectorDot(vector1).IsNearZero() &&
    //        !v1Length.IsNearZero()
    //    );

    //    // Compute a rotated version of v in the u-v rotational plane by the given angle
    //    return vector1
    //        .VectorTimes(angle.Cos())
    //        .VectorAdd(v1.VectorTimes(angle.Sin() / v1Length));
    //}


    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static void GetCoordinateSystem(this IQuad<double> v1, out LinFloat64Vector4D v2, out LinFloat64Vector4D v3)
    //{
    //    v2 = Math.Abs(v1.Item1) > Math.Abs(v1.Item2)
    //        ? LinFloat64Vector4D.Create(-v1.Item3, 0, v1.Item1) / Math.Sqrt(v1.Item1 * v1.Item1 + v1.Item3 * v1.Item3)
    //        : LinFloat64Vector4D.Create(0, v1.Item3, -v1.Item2) / Math.Sqrt(v1.Item2 * v1.Item2 + v1.Item3 * v1.Item3);

    //    v3 = v1.VectorCross(v2);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static LinFloat64Vector4D GetTriangleNormal(IQuad<double> p1, IQuad<double> p2, IQuad<double> p3)
    //{
    //    //TODO: Test this for numerical stability, maybe select two sides with largest lengths
    //    var v12 = LinFloat64Vector4D.Create(p2.Item1 - p1.Item1, p2.Item2 - p1.Item2, p2.Item3 - p1.Item3);
    //    var v23 = LinFloat64Vector4D.Create(p3.Item1 - p2.Item1, p3.Item2 - p2.Item2, p3.Item3 - p2.Item3);

    //    return v12.VectorCross(v23);

    //    ////Find vector sides of triangle
    //    //var v12 = p2 - p1;
    //    //var v23 = p3 - p2;
    //    //var v31 = p1 - p3;

    //    ////Find squared side lengths of triangle
    //    //var side12 = v12.LengthSquared;
    //    //var side23 = v23.LengthSquared;
    //    //var side31 = v31.LengthSquared;

    //    //double normalX;
    //    //double normalY;
    //    //double normalZ;

    //    ////Find normal to triangle
    //    //if (side12 < side23)
    //    //{
    //    //    if (side12 < side31)
    //    //        return v23.Cross(v31);

    //    //    return 
    //    //}
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static LinFloat64Vector4D GetTriangleUnitNormal(IQuad<double> p1, IQuad<double> p2, IQuad<double> p3)
    //{
    //    //TODO: Test this for numerical stability, maybe select two sides with largest lengths
    //    var v12 = LinFloat64Vector4D.Create(p2.Item1 - p1.Item1, p2.Item2 - p1.Item2, p2.Item3 - p1.Item3);
    //    var v23 = LinFloat64Vector4D.Create(p3.Item1 - p2.Item1, p3.Item2 - p2.Item2, p3.Item3 - p2.Item3);

    //    return v12.VectorUnitCross(v23);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static LinFloat64Vector4D GetTriangleInverseUnitNormal(IQuad<double> p1, IQuad<double> p2, IQuad<double> p3)
    //{
    //    //TODO: Test this for numerical stability, maybe select two sides with the largest lengths
    //    var v12 = LinFloat64Vector4D.Create(p2.Item1 - p1.Item1, p2.Item2 - p1.Item2, p2.Item3 - p1.Item3);
    //    var v23 = LinFloat64Vector4D.Create(p3.Item1 - p2.Item1, p3.Item2 - p2.Item2, p3.Item3 - p2.Item3);

    //    return v12.VectorUnitCross(v23);
    //}


    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static LinFloat64Vector4D GetNormal(this IQuad<double> vector)
    //{
    //    if (vector.IsZeroVector())
    //        return LinFloat64Vector4D.E1;

    //    // For smoother motions, find the quaternion q that
    //    // rotates nearest basis vector e1 to vector, then use q to
    //    // rotate e2; the basis vector following e1
    //    var e1 = vector.SelectNearestBasisVector();
    //    var e2 = e1.NextBasisVector4D();

    //    if (vector.GetAngleCos(e1).IsNearOne())
    //        return e2.ToLinVector4D();

    //    return e1
    //        .VectorToVectorRotationQuaternion(vector.ToUnitLinVector4D())
    //        .RotateVector(e2);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static LinFloat64Vector4D GetNormal(this IQuad<double> vector, double length)
    //{
    //    return vector.GetNormal().SetLength(length);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static LinFloat64Vector4D GetUnitNormal(this IQuad<double> vector)
    //{
    //    return vector.GetNormal();
    //}
    
    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Pair<LinFloat64Vector4D> GetNormalPair(this IQuad<double> vector)
    //{
    //    if (vector.IsZeroVector())
    //        return new Pair<LinFloat64Vector4D>(
    //            LinFloat64Vector4D.E1,
    //            LinFloat64Vector4D.E2
    //        );

    //    // For smoother motions, find the quaternion q that
    //    // rotates nearest basis vector e1 to vector, then use q to
    //    // rotate e2; the basis vector following e1
    //    var e1 = vector.SelectNearestBasisVector();
    //    var e2 = e1.NextBasisVector4D();
    //    var e3 = e2.NextBasisVector4D();
        
    //    if (vector.GetAngleCos(e1).IsNearOne())
    //        return new Pair<LinFloat64Vector4D>(
    //            e2.ToLinVector4D(), 
    //            e3.ToLinVector4D()
    //        );

    //    // For smoother motions, find the quaternion q that
    //    // rotates e1 to vector, then use q to rotate e2, e3
    //    return e1
    //        .VectorToVectorRotationQuaternion(vector.ToUnitLinVector4D())
    //        .RotateVectors(e2, e3);
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Pair<LinFloat64Vector4D> GetUnitNormalPair(this IQuad<double> vector)
    //{
    //    return vector.GetNormalPair();
    //}


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D ProjectOnVector(this IQuad<double> v, IQuad<double> u)
    {
        var s1 = v.Item1 * u.Item1 + v.Item2 * u.Item2 + v.Item3 * u.Item3 + v.Item4 * u.Item4;
        var s2 = u.Item1 * u.Item1 + u.Item2 * u.Item2 + u.Item3 * u.Item3 + u.Item4 * u.Item4;
        var s = s1 / s2;

        return LinFloat64Vector4D.Create(
            u.Item1 * s,
            u.Item2 * s,
            u.Item3 * s,
            u.Item4 * s
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D RejectOnVector(this IQuad<double> v, IQuad<double> u)
    {
        var s1 = v.Item1 * u.Item1 + v.Item2 * u.Item2 + v.Item3 * u.Item3 + v.Item4 * u.Item4;
        var s2 = u.Item1 * u.Item1 + u.Item2 * u.Item2 + u.Item3 * u.Item3 + u.Item4 * u.Item4;
        var s = s1 / s2;

        return LinFloat64Vector4D.Create(
            v.Item1 - u.Item1 * s,
            v.Item2 - u.Item2 * s,
            v.Item3 - u.Item3 * s,
            v.Item4 - u.Item4 * s
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D ProjectOnUnitVector(this IQuad<double> v, IQuad<double> u)
    {
        var s = v.Item1 * u.Item1 + v.Item2 * u.Item2 + v.Item3 * u.Item3 + v.Item4 * u.Item4;

        return LinFloat64Vector4D.Create(
            u.Item1 * s,
            u.Item2 * s,
            u.Item3 * s,
            u.Item4 * s
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D RejectOnAxis(this IQuad<double> v, LinBasisVector axis)
    {
        return axis.Index switch
        {
            0 => LinFloat64Vector4D.Create(0, v.Item2, v.Item3, v.Item4),
            1 => LinFloat64Vector4D.Create(v.Item1, 0, v.Item3, v.Item4),
            2 => LinFloat64Vector4D.Create(v.Item1, v.Item2, 0, v.Item4),
            _ => LinFloat64Vector4D.Create(v.Item1, v.Item2, v.Item3, 0)
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D RejectOnUnitVector(this IQuad<double> v, IQuad<double> u)
    {
        var s = v.Item1 * u.Item1 + v.Item2 * u.Item2 + v.Item3 * u.Item3 + v.Item4 * u.Item4;

        return LinFloat64Vector4D.Create(
            v.Item1 - u.Item1 * s,
            v.Item2 - u.Item2 * s,
            v.Item3 - u.Item3 * s,
            v.Item4 - u.Item4 * s
        );
    }

    /// <summary>
    /// Returns a copy of this vector if its dot product with the other vector is positive, else
    /// it returns the vector's negative
    /// </summary>
    /// <param name="vector"></param>
    /// <param name="directionVector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D FaceDirection(this IQuad<double> vector, IQuad<double> directionVector)
    {
        Debug.Assert(!directionVector.IsNearZero());

        return
            (vector.Item1 * directionVector.Item1 + vector.Item2 * directionVector.Item2 + vector.Item3 * directionVector.Item3 + vector.Item4 * directionVector.Item4).IsNegative()
                ? LinFloat64Vector4D.Create(-vector.Item1, -vector.Item2, -vector.Item3, -vector.Item4)
                : LinFloat64Vector4D.Create(vector.Item1, vector.Item2, vector.Item3, vector.Item4);
    }

    public static LinFloat64Vector4D GetCenterOfMassPoint(this IEnumerable<IQuad<double>> pointsList)
    {
        var centerX = 0.0d;
        var centerY = 0.0d;
        var centerZ = 0.0d;
        var centerW = 0.0d;

        var pointsCount = 0;
        foreach (var point in pointsList)
        {
            centerX += point.Item1;
            centerY += point.Item2;
            centerZ += point.Item3;
            centerW += point.Item4;

            pointsCount++;
        }

        var pointsCountInv = 1.0d / pointsCount;

        return LinFloat64Vector4D.Create(
            centerX * pointsCountInv,
            centerY * pointsCountInv,
            centerZ * pointsCountInv,
            centerW * pointsCountInv
        );
    }

    public static LinFloat64Vector4D GetCenterPoint(this IEnumerable<IQuad<double>> pointsList)
    {
        var minX = double.PositiveInfinity;
        var minY = double.PositiveInfinity;
        var minZ = double.PositiveInfinity;
        var minW = double.PositiveInfinity;

        var maxX = double.NegativeInfinity;
        var maxY = double.NegativeInfinity;
        var maxZ = double.NegativeInfinity;
        var maxW = double.NegativeInfinity;

        foreach (var point in pointsList)
        {
            if (point.Item1 < minX) minX = point.Item1;
            if (point.Item1 > maxX) maxX = point.Item1;

            if (point.Item2 < minY) minY = point.Item2;
            if (point.Item2 > maxY) maxY = point.Item2;

            if (point.Item3 < minZ) minZ = point.Item3;
            if (point.Item3 > maxZ) maxZ = point.Item3;

            if (point.Item4 < minW) minW = point.Item4;
            if (point.Item4 > maxW) maxW = point.Item4;
        }

        return LinFloat64Vector4D.Create(
            0.5 * (minX + maxX),
            0.5 * (minY + maxY),
            0.5 * (minZ + maxZ),
            0.5 * (minW + maxW)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D GetDirectionTo(this IQuad<double> p1, IQuad<double> p2)
    {
        return LinFloat64Vector4D.Create(
            p2.Item1 - p1.Item1,
            p2.Item2 - p1.Item2,
            p2.Item3 - p1.Item3,
            p2.Item4 - p1.Item4
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D GetDirectionFrom(this IQuad<double> p2, double p1X, double p1Y, double p1Z, double p1W)
    {
        return LinFloat64Vector4D.Create(
            p2.Item1 - p1X,
            p2.Item2 - p1Y,
            p2.Item3 - p1Z,
            p2.Item4 - p1W
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D GetDirectionFrom(this IQuad<double> p2, IQuad<double> p1)
    {
        return LinFloat64Vector4D.Create(
            p2.Item1 - p1.Item1,
            p2.Item2 - p1.Item2,
            p2.Item3 - p1.Item3, 
            p2.Item4 - p1.Item4
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D GetUnitDirectionTo(this IQuad<double> p1, IQuad<double> p2)
    {
        var dx = p2.Item1 - p1.Item1;
        var dy = p2.Item2 - p1.Item2;
        var dz = p2.Item3 - p1.Item3;
        var dw = p2.Item4 - p1.Item4;

        var normSquared = dx * dx + dy * dy + dz * dz + dw * dw;

        if (normSquared.IsZero())
            return LinFloat64Vector4D.E1;

        var dInv = 1d / Math.Sqrt(normSquared);

        return LinFloat64Vector4D.Create(dx * dInv, dy * dInv, dz * dInv, dw * dInv);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D GetUnitDirectionFrom(this IQuad<double> p2, IQuad<double> p1)
    {
        var dx = p2.Item1 - p1.Item1;
        var dy = p2.Item2 - p1.Item2;
        var dz = p2.Item3 - p1.Item3;
        var dw = p2.Item4 - p1.Item4;

        var normSquared = dx * dx + dy * dy + dz * dz + dw * dw;

        if (normSquared.IsZero())
            return LinFloat64Vector4D.E1;

        var dInv = 1d / Math.Sqrt(normSquared);

        return LinFloat64Vector4D.Create(dx * dInv, dy * dInv, dz * dInv, dw * dInv);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D GetPointInDirection(this IQuad<double> p, IQuad<double> v)
    {
        return LinFloat64Vector4D.Create(
            p.Item1 + v.Item1,
            p.Item2 + v.Item2,
            p.Item3 + v.Item3,
            p.Item4 + v.Item4
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D GetPointInDirection(this IQuad<double> p, IQuad<double> v, double t)
    {
        return LinFloat64Vector4D.Create(
            p.Item1 + t * v.Item1,
            p.Item2 + t * v.Item2,
            p.Item3 + t * v.Item3,
            p.Item4 + t * v.Item4
        );
    }
    
    /// <summary>
    /// Get a point on the line segment pq at given distance from p
    /// </summary>
    /// <param name="p"></param>
    /// <param name="q"></param>
    /// <param name="distance"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D GetPointAtDistance(this LinFloat64Vector4D p, LinFloat64Vector4D q, double distance)
    {
        if (distance.IsZero()) 
            return p;

        var pqVector = q - p;

        var length = pqVector.L2Norm();

        if (length.IsZero()) 
            return p + LinFloat64Vector4D.Create(distance, 0, 0, 0);

        return p + distance / length * pqVector;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D AddLength(this IQuad<double> vector, double length)
    {
        var oldLength = vector.L2Norm();

        if (oldLength.IsNearZero())
            return LinFloat64Vector4D.Zero;

        var scalingFactor =
            (oldLength + length) / oldLength;

        return LinFloat64Vector4D.Create(
            vector.Item1 * scalingFactor,
            vector.Item2 * scalingFactor,
            vector.Item3 * scalingFactor,
            vector.Item4 * scalingFactor
        );
    }

    /// <summary>
    /// The Euclidean distance between the given vectors
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetDistanceSquaredToPoint(this IQuad<double> v1, IQuad<double> v2)
    {
        var vX = v2.Item1 - v1.Item1;
        var vY = v2.Item2 - v1.Item2;
        var vZ = v2.Item3 - v1.Item3;
        var vW = v2.Item4 - v1.Item4;

        return vX * vX + vY * vY + vZ * vZ + vW * vW;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D ReflectVectorOnVector(this IQuad<double> reflectionVector, IQuad<double> vector)
    {
        var s = 2 * reflectionVector.VectorDot(vector) / reflectionVector.L2NormSquared();

        return LinFloat64Vector4D.Create(
            vector.Item1 - s * reflectionVector.Item1,
            vector.Item2 - s * reflectionVector.Item2,
            vector.Item3 - s * reflectionVector.Item3,
            vector.Item4 - s * reflectionVector.Item4
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Quad<LinFloat64Vector4D> ReflectVectorsOnVector(this IQuad<double> reflectionVector, Quad<IQuad<double>> vectorsQuad)
    {
        var (v1, v2, v3, v4) = vectorsQuad;

        var s = 2 / reflectionVector.L2NormSquared();

        var s1 = s * reflectionVector.VectorDot(v1);
        var s2 = s * reflectionVector.VectorDot(v2);
        var s3 = s * reflectionVector.VectorDot(v3);
        var s4 = s * reflectionVector.VectorDot(v4);

        var rv1 = LinFloat64Vector4D.Create(
            v1.Item1 - s1 * reflectionVector.Item1,
            v1.Item2 - s1 * reflectionVector.Item2,
            v1.Item3 - s1 * reflectionVector.Item3,
            v1.Item4 - s1 * reflectionVector.Item4
        );

        var rv2 = LinFloat64Vector4D.Create(
            v2.Item1 - s2 * reflectionVector.Item1,
            v2.Item2 - s2 * reflectionVector.Item2,
            v2.Item3 - s2 * reflectionVector.Item3,
            v2.Item4 - s2 * reflectionVector.Item4
        );

        var rv3 = LinFloat64Vector4D.Create(
            v3.Item1 - s3 * reflectionVector.Item1,
            v3.Item2 - s3 * reflectionVector.Item2,
            v3.Item3 - s3 * reflectionVector.Item3,
            v3.Item4 - s3 * reflectionVector.Item4
        );
        
        var rv4 = LinFloat64Vector4D.Create(
            v4.Item1 - s4 * reflectionVector.Item1,
            v4.Item2 - s4 * reflectionVector.Item2,
            v4.Item3 - s4 * reflectionVector.Item3,
            v4.Item4 - s4 * reflectionVector.Item4
        );

        return new Quad<LinFloat64Vector4D>(rv1, rv2, rv3, rv4);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Pair<LinFloat64Vector4D> ReflectVectorsOnVectors(this IQuad<double> reflectionVector, IQuad<double> v1, IQuad<double> v2)
    {
        var s = 2 / reflectionVector.L2NormSquared();

        var s1 = s * reflectionVector.VectorDot(v1);
        var s2 = s * reflectionVector.VectorDot(v2);

        var rv1 = LinFloat64Vector4D.Create(
            v1.Item1 - s1 * reflectionVector.Item1,
            v1.Item2 - s1 * reflectionVector.Item2,
            v1.Item3 - s1 * reflectionVector.Item3,
            v1.Item4 - s1 * reflectionVector.Item4
        );

        var rv2 = LinFloat64Vector4D.Create(
            v2.Item1 - s2 * reflectionVector.Item1,
            v2.Item2 - s2 * reflectionVector.Item2,
            v2.Item3 - s2 * reflectionVector.Item3,
            v2.Item4 - s2 * reflectionVector.Item4
        );

        return new Pair<LinFloat64Vector4D>(rv1, rv2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Triplet<LinFloat64Vector4D> ReflectVectorsOnVectors(this IQuad<double> reflectionVector, IQuad<double> v1, IQuad<double> v2, IQuad<double> v3)
    {
        var s = 2 / reflectionVector.L2NormSquared();

        var s1 = s * reflectionVector.VectorDot(v1);
        var s2 = s * reflectionVector.VectorDot(v2);
        var s3 = s * reflectionVector.VectorDot(v3);

        var rv1 = LinFloat64Vector4D.Create(
            v1.Item1 - s1 * reflectionVector.Item1,
            v1.Item2 - s1 * reflectionVector.Item2,
            v1.Item3 - s1 * reflectionVector.Item3,
            v1.Item4 - s1 * reflectionVector.Item4
        );

        var rv2 = LinFloat64Vector4D.Create(
            v2.Item1 - s2 * reflectionVector.Item1,
            v2.Item2 - s2 * reflectionVector.Item2,
            v2.Item3 - s2 * reflectionVector.Item3, 
            v2.Item4 - s2 * reflectionVector.Item4
        );

        var rv3 = LinFloat64Vector4D.Create(
            v3.Item1 - s3 * reflectionVector.Item1,
            v3.Item2 - s3 * reflectionVector.Item2,
            v3.Item3 - s3 * reflectionVector.Item3, 
            v3.Item4 - s3 * reflectionVector.Item4
        );

        return new Triplet<LinFloat64Vector4D>(rv1, rv2, rv3);
    }

    public static IEnumerable<LinFloat64Vector4D> ReflectVectorsOnVectors(this IQuad<double> reflectionVector, params IQuad<double>[] vectorsList)
    {
        var s = 2 / reflectionVector.L2NormSquared();

        foreach (var vector in vectorsList)
        {
            var s1 = s * reflectionVector.VectorDot(vector);

            yield return LinFloat64Vector4D.Create(
                vector.Item1 - s1 * reflectionVector.Item1,
                vector.Item2 - s1 * reflectionVector.Item2,
                vector.Item3 - s1 * reflectionVector.Item3,
                vector.Item4 - s1 * reflectionVector.Item4
            );
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D ReflectVectorOnUnitVector(this IQuad<double> reflectionVector, IQuad<double> vector)
    {
        var s = 2 * reflectionVector.VectorDot(vector);

        return LinFloat64Vector4D.Create(
            vector.Item1 - s * reflectionVector.Item1,
            vector.Item2 - s * reflectionVector.Item2,
            vector.Item3 - s * reflectionVector.Item3, 
            vector.Item4 - s * reflectionVector.Item4
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Quad<LinFloat64Vector4D> ReflectVectorsOnUnitVector(this IQuad<double> reflectionVector, Quad<IQuad<double>> vectorsQuad)
    {
        var (v1, v2, v3, v4) = vectorsQuad;

        var s1 = 2 * reflectionVector.VectorDot(v1);
        var s2 = 2 * reflectionVector.VectorDot(v2);
        var s3 = 2 * reflectionVector.VectorDot(v3);
        var s4 = 2 * reflectionVector.VectorDot(v4);

        var rv1 = LinFloat64Vector4D.Create(
            v1.Item1 - s1 * reflectionVector.Item1,
            v1.Item2 - s1 * reflectionVector.Item2,
            v1.Item3 - s1 * reflectionVector.Item3, 
            v1.Item4 - s1 * reflectionVector.Item4
        );

        var rv2 = LinFloat64Vector4D.Create(
            v2.Item1 - s2 * reflectionVector.Item1,
            v2.Item2 - s2 * reflectionVector.Item2,
            v2.Item3 - s2 * reflectionVector.Item3, 
            v2.Item4 - s2 * reflectionVector.Item4
        );

        var rv3 = LinFloat64Vector4D.Create(
            v3.Item1 - s3 * reflectionVector.Item1,
            v3.Item2 - s3 * reflectionVector.Item2,
            v3.Item3 - s3 * reflectionVector.Item3, 
            v3.Item4 - s3 * reflectionVector.Item4
        );
        
        var rv4 = LinFloat64Vector4D.Create(
            v4.Item1 - s4 * reflectionVector.Item1,
            v4.Item2 - s4 * reflectionVector.Item2,
            v4.Item3 - s4 * reflectionVector.Item3, 
            v4.Item4 - s4 * reflectionVector.Item4
        );

        return new Quad<LinFloat64Vector4D>(rv1, rv2, rv3, rv4);
    }

    public static IEnumerable<LinFloat64Vector4D> ReflectVectorsOnUnitVector(this IQuad<double> reflectionVector, params IQuad<double>[] vectorsList)
    {
        foreach (var vector in vectorsList)
        {
            var s1 = 2 * reflectionVector.VectorDot(vector);

            yield return LinFloat64Vector4D.Create(
                vector.Item1 - s1 * reflectionVector.Item1,
                vector.Item2 - s1 * reflectionVector.Item2,
                vector.Item3 - s1 * reflectionVector.Item3,
                vector.Item4 - s1 * reflectionVector.Item4
            );
        }
    }

    public static IEnumerable<LinFloat64Vector4D> ReflectVectorsOnUnitVector(this IQuad<double> reflectionVector, IEnumerable<IQuad<double>> vectorsList)
    {
        foreach (var vector in vectorsList)
        {
            var s1 = 2 * reflectionVector.VectorDot(vector);

            yield return LinFloat64Vector4D.Create(
                vector.Item1 - s1 * reflectionVector.Item1,
                vector.Item2 - s1 * reflectionVector.Item2,
                vector.Item3 - s1 * reflectionVector.Item3,
                vector.Item4 - s1 * reflectionVector.Item4
            );
        }
    }

    public static IEnumerable<LinFloat64Vector4D> ReflectVectorsOnVector(this IQuad<double> reflectionVector, IEnumerable<IQuad<double>> vectorsList)
    {
        var s = 2 / reflectionVector.L2NormSquared();

        foreach (var vector in vectorsList)
        {
            var s1 = s * reflectionVector.VectorDot(vector);

            yield return LinFloat64Vector4D.Create(
                vector.Item1 - s1 * reflectionVector.Item1,
                vector.Item2 - s1 * reflectionVector.Item2,
                vector.Item3 - s1 * reflectionVector.Item3, 
                vector.Item4 - s1 * reflectionVector.Item4
            );
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetDistanceSquaredToPoint(this IQuad<double> p1, double p2X, double p2Y, double p2Z, double p2W)
    {
        var vX = p2X - p1.Item1;
        var vY = p2Y - p1.Item2;
        var vZ = p2Z - p1.Item3;
        var vW = p2W - p1.Item4;

        return vX * vX + vY * vY + vZ * vZ + vW * vW;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D SubtractLength(this IQuad<double> vector, double length)
    {
        var oldLength = vector.L2Norm();

        if (oldLength.IsNearZero())
            return LinFloat64Vector4D.Zero;

        var scalingFactor =
            (oldLength - length) / oldLength;

        return LinFloat64Vector4D.Create(
            vector.Item1 * scalingFactor,
            vector.Item2 * scalingFactor,
            vector.Item3 * scalingFactor,
            vector.Item3 * scalingFactor
        );
    }

    /// <summary>
    /// The Euclidean distance between the given vectors
    /// </summary>
    /// <param name="p1"></param>
    /// <param name="p2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetDistanceToPoint(this IQuad<double> p1, IQuad<double> p2)
    {
        var vX = p2.Item1 - p1.Item1;
        var vY = p2.Item2 - p1.Item2;
        var vZ = p2.Item3 - p1.Item3;
        var vW = p2.Item4 - p1.Item4;

        return Math.Sqrt(vX * vX + vY * vY + vZ * vZ + vW * vW);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double GetDistanceToPoint(this IQuad<double> p1, double p2X, double p2Y, double p2Z, double p2W)
    {
        var vX = p2X - p1.Item1;
        var vY = p2Y - p1.Item2;
        var vZ = p2Z - p1.Item3;
        var vW = p2W - p1.Item4;

        return Math.Sqrt(vX * vX + vY * vY + vZ * vZ + vW * vW);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Vector4D SetLength(this IQuad<double> vector, double newLength)
    {
        var oldLength = vector.L2Norm();

        if (oldLength.IsZero())
            return LinFloat64Vector4D.Zero;

        var scalingFactor = newLength / oldLength;

        return LinFloat64Vector4D.Create(
            vector.Item1 * scalingFactor,
            vector.Item2 * scalingFactor,
            vector.Item3 * scalingFactor,
            vector.Item4 * scalingFactor
        );
    }
}