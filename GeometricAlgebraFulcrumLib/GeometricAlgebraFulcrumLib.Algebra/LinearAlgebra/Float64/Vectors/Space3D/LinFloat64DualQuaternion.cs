using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;

/// <summary>
/// Represents a Dual Quaternion Q = q_r + ε q_d, where ε² = 0.
/// Highly optimized for SE(3) rigid body transformations in robotics, 
/// kinematics, and 3D graphics (Dual Quaternion Skinning).
/// 
/// Convention:
///   - Rotation of vector v:  q_r * v * q_r*
///   - Rigid transform:       Q = r + ε (½ t r)   →   rotate then translate
/// </summary>
public readonly record struct LinFloat64DualQuaternion
{
    public static LinFloat64DualQuaternion Identity { get; }
        = new LinFloat64DualQuaternion(
            LinFloat64Quaternion.Identity, 
            LinFloat64Quaternion.Zero
        );

    public static LinFloat64DualQuaternion Zero { get; }
        = new LinFloat64DualQuaternion(
            LinFloat64Quaternion.Zero, 
            LinFloat64Quaternion.Zero
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion Create(in LinFloat64Quaternion realPart, in LinFloat64Quaternion dualPart)
    {
        return new LinFloat64DualQuaternion(realPart, dualPart);
    }

    /// <summary>Converts a dual number (real, dual) to a dual quaternion.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion DualNumber(double real, double dual)
    {
        return new LinFloat64DualQuaternion(
            LinFloat64Quaternion.FromScalar(real),
            LinFloat64Quaternion.FromScalar(dual)
        );
    }

    /// <summary>Converts a (real, dual) tuple to a dual quaternion.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion DualNumber(Float64DualNumber dn)
    {
        return new LinFloat64DualQuaternion(
            LinFloat64Quaternion.FromScalar(dn.Real),
            LinFloat64Quaternion.FromScalar(dn.Dual)
        );
    }

    /// <summary>Point mass: P = w + p·ε</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion Point(double x, double y, double z, double w = 1d)
    {
        return new LinFloat64DualQuaternion(
            LinFloat64Quaternion.FromScalar(w), 
            LinFloat64Quaternion.FromVector(x, y, z)
        );
    }

    /// <summary>Point mass: P = w + p·ε</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion Point(in LinFloat64Vector3D position, double weight = 1d)
    {
        return new LinFloat64DualQuaternion(
            LinFloat64Quaternion.FromScalar(weight), 
            LinFloat64Quaternion.FromVector(position)
        );
    }

    /// <summary>Free vector: V = 0 + v·ε</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion FreeVector(double vx, double vy, double vz)
    {
        return new LinFloat64DualQuaternion(
            LinFloat64Quaternion.Zero,
            LinFloat64Quaternion.FromVector(vx, vy, vz)
        );
    }

    /// <summary>Free vector: V = 0 + v·ε</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion FreeVector(in LinFloat64Vector3D v)
    {
        return new LinFloat64DualQuaternion(
            LinFloat64Quaternion.Zero,
            LinFloat64Quaternion.FromVector(v)
        );
    }

    /// <summary>Line (Plücker): L = v + m·ε, where (v·m) = 0.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion Line(double vx, double vy, double vz, double mx, double my, double mz)
    {
        Debug.Assert(
            Math.Abs(vx * mx + vy * my + vz * mz) < Float64Utils.DefaultTolerance,
            "Plücker condition (v·m = 0) must hold."
        );
        
        return new(
            LinFloat64Quaternion.FromVector(vx, vy, vz),
            LinFloat64Quaternion.FromVector(mx, my, mz)
        );
    }

    /// <summary>
    /// Represents a line in Plücker coordinates as a pure dual quaternion: L = v + mε[cite: 980].
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion Line(in LinFloat64Vector3D direction, in LinFloat64Vector3D moment)
    {
        Debug.Assert(
            Math.Abs(direction.VectorDot(moment)) < Float64Utils.DefaultTolerance,
            "Plücker condition (v·m = 0) must hold."
        );
        
        var realPart = LinFloat64Quaternion.FromVector(direction);
        var dualPart = LinFloat64Quaternion.FromVector(moment);
        return new LinFloat64DualQuaternion(realPart, dualPart);
    }

    /// <summary>
    /// Represents a line in Plücker coordinates as a pure dual quaternion: L = v + mε[cite: 980].
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion Line(in LinFloat64Vector3D direction, in LinFloat64Bivector3D momentBivector)
    {
        var moment = momentBivector.Dual3D();
        
        Debug.Assert(
            Math.Abs(direction.VectorDot(moment)) < Float64Utils.DefaultTolerance,
            "Plücker condition (v·m = 0) must hold."
        );
        
        var realPart = LinFloat64Quaternion.FromVector(direction);
        var dualPart = LinFloat64Quaternion.FromVector(moment);
        return new LinFloat64DualQuaternion(realPart, dualPart);
    }

    /// <summary>Plane: Π = n + d·ε  (n not necessarily unit, but unit is typical).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion Plane(double nx, double ny, double nz, double d)
    {
        return new LinFloat64DualQuaternion(
            LinFloat64Quaternion.FromVector(nx, ny, nz), 
            LinFloat64Quaternion.FromScalar(d)
        );
    }

    /// <summary>
    /// Represents a plane as a dual quaternion: Π = n + dε[cite: 953].
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion Plane(in LinFloat64Vector3D normal, double distance)
    {
        var realPart = LinFloat64Quaternion.FromVector(normal);
        var dualPart = LinFloat64Quaternion.FromScalar(distance);
        return new LinFloat64DualQuaternion(realPart, dualPart);
    }
    
    /// <summary>
    /// Represents a plane as a dual quaternion using a bivector.
    /// The bivector is dualized to a normal vector: n = dual(B).
    /// Π = n + d·ε
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion Plane(in LinFloat64Bivector3D bivector, double distance)
    {
        var realPart = LinFloat64Quaternion.FromVector(bivector.Dual3D());
        var dualPart = LinFloat64Quaternion.FromScalar(distance);
        return new LinFloat64DualQuaternion(realPart, dualPart);
    }
    
    /// <summary>
    /// Creates a pure translation dual quaternion (identity rotation).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion Translation(in LinFloat64Vector3D translation)
    {
        return new LinFloat64DualQuaternion(
            LinFloat64Quaternion.Identity, 
            LinFloat64Quaternion.FromVector(translation * 0.5d)
        );
    }

    /// <summary>
    /// Creates a pure rotation dual quaternion (zero translation).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion Rotation(in LinFloat64Quaternion rotation)
    {
        return new LinFloat64DualQuaternion(
            rotation.IsNormalized() ? rotation : rotation.Normalize(), 
            LinFloat64Quaternion.Zero
        );
    }
    
    /// <summary>
    /// Creates a pure rotation dual quaternion (zero translation) from a bivector plane and an angle.
    /// Equivalent to Rotation( LinFloat64Quaternion.CreateFromPlaneAngle(bivector, angle) ).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion RotationFromAxisAngle(in LinFloat64Vector3D axis, ILinFloat64Angle angle)
    {
        return new LinFloat64DualQuaternion(
            LinFloat64Quaternion.CreateFromAxisAngle(axis, angle), 
            LinFloat64Quaternion.Zero
        );
    }

    /// <summary>
    /// Creates a pure rotation dual quaternion (zero translation) from a bivector plane and an angle.
    /// Equivalent to Rotation( LinFloat64Quaternion.CreateFromPlaneAngle(bivector, angle) ).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion RotationFromPlaneAngle(in LinFloat64Bivector3D bivector, ILinFloat64Angle angle)
    {
        return new LinFloat64DualQuaternion(
            LinFloat64Quaternion.CreateFromPlaneAngle(bivector, angle), 
            LinFloat64Quaternion.Zero
        );
    }
    
    /// <summary>
    /// Creates a normalized rigid body transform dual quaternion from a rotation and a translation vector.
    /// Mathematically: Q = r + e * 0.5 * (t * r)
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion TranslationRotation(in LinFloat64Vector3D translation, in LinFloat64Quaternion rotation)
    {
        var r = rotation.IsNormalized()
            ? rotation
            : rotation.IsNearZero() ? LinFloat64Quaternion.Identity : rotation.Normalize();

        var tQuat = LinFloat64Quaternion.FromVector(translation * 0.5d);
        
        return new LinFloat64DualQuaternion(
            r, 
            tQuat * r
        );
    }
    
    /// <summary>
    /// Rigid transform from a rotation axis, rotation angle, and translation vector.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion TranslationRotation(in LinFloat64Vector3D translation, in LinFloat64Vector3D rotationAxis, ILinFloat64Angle angle)
    {
        var rotation = LinFloat64Quaternion.CreateFromAxisAngle(rotationAxis, angle);

        var tQuat = LinFloat64Quaternion.FromVector(translation);
        var dualPart = (tQuat * rotation) * 0.5d;

        return new LinFloat64DualQuaternion(rotation, dualPart);
    }

    /// <summary>
    /// Rigid transform from a rotation plane (bivector), rotation angle, and translation vector.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion TranslationRotation(in LinFloat64Vector3D translation, in LinFloat64Bivector3D rotationPlane, ILinFloat64Angle angle)
    {
        var rotation = LinFloat64Quaternion.CreateFromPlaneAngle(rotationPlane, angle);

        var tQuat = LinFloat64Quaternion.FromVector(translation);
        var dualPart = (tQuat * rotation) * 0.5d;

        return new LinFloat64DualQuaternion(rotation, dualPart);
    }
    
    /// <summary>
    /// Creates a dual quaternion from a 4×4 row-major transformation matrix.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion FromMatrix(in Matrix4x4 matrix)
    {
        var rotation = LinFloat64Quaternion.CreateFromRotationMatrix(matrix);
        var translation = LinFloat64Vector3D.Create(matrix.M41, matrix.M42, matrix.M43);
        return TranslationRotation(translation, rotation);
    }

    /// <summary>
    /// Refactored to Bivector parameters: Plane of rotation and bivector moment.
    /// </summary>
    public static LinFloat64DualQuaternion ScrewMoment(in LinFloat64Bivector3D rotationPlane, double angleRadians, double pitch, in LinFloat64Bivector3D moment)
    {
        var halfAngle = angleRadians * 0.5d;
        var sinHalf = Math.Sin(halfAngle);
        var cosHalf = Math.Cos(halfAngle);
        var halfPitchAngle = pitch * halfAngle;

        // The normal vector representing the plane's axis
        var axisX = rotationPlane.Yz;
        var axisY = rotationPlane.Zx;
        var axisZ = rotationPlane.Xy;

        var r = LinFloat64Quaternion.Create(
            cosHalf,
            axisX * sinHalf,
            axisY * sinHalf,
            axisZ * sinHalf
        );

        // Map Bivector moment components back to spatial vector logic for Dual part construction
        var momentX = moment.Yz;
        var momentY = moment.Zx;
        var momentZ = moment.Xy;

        var d = LinFloat64Quaternion.Create(
            -halfPitchAngle * sinHalf,
            momentX * sinHalf + axisX * halfPitchAngle * cosHalf,
            momentY * sinHalf + axisY * halfPitchAngle * cosHalf,
            momentZ * sinHalf + axisZ * halfPitchAngle * cosHalf
        );

        return new LinFloat64DualQuaternion(r, d);
    }

    /// <summary>
    /// Creates a dual quaternion from screw parameters (Plücker axis coordinates).
    /// </summary>
    public static LinFloat64DualQuaternion ScrewMoment(in LinFloat64Vector3D axis, double angleRadians, double pitch, in LinFloat64Vector3D moment)
    {
        var halfAngle = angleRadians * 0.5d;
        var sinHalf = Math.Sin(halfAngle);
        var cosHalf = Math.Cos(halfAngle);

        // Pure translation / identity
        if (Math.Abs(angleRadians) < Float64Utils.DefaultTolerance)
        {
            // pitch * angle = translation distance
            return new LinFloat64DualQuaternion(
                LinFloat64Quaternion.Identity, 
                LinFloat64Quaternion.FromVector(axis * (pitch * angleRadians) * 0.5d)
            );
        }

        var halfPitchAngle = pitch * halfAngle;

        var r = LinFloat64Quaternion.Create(
            cosHalf,
            axis.X * sinHalf,
            axis.Y * sinHalf,
            axis.Z * sinHalf
        );

        var d = LinFloat64Quaternion.Create(
            -halfPitchAngle * sinHalf,
            moment.X * sinHalf + axis.X * halfPitchAngle * cosHalf,
            moment.Y * sinHalf + axis.Y * halfPitchAngle * cosHalf,
            moment.Z * sinHalf + axis.Z * halfPitchAngle * cosHalf
        );

        return new LinFloat64DualQuaternion(r, d);
    }
    
    /// <summary>
    /// Screw motion from rotation plane (bivector), angle, pitch, and moment (bivector).
    /// Angle can be any <see cref="ILinFloat64Angle"/> (radians, degrees, etc.).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion ScrewMoment(in LinFloat64Bivector3D rotationPlane, ILinFloat64Angle angle, double pitch, in LinFloat64Bivector3D moment)
    {
        var halfAngle = angle.RadiansValue * 0.5d;
        var sinHalf = Math.Sin(halfAngle);
        var cosHalf = Math.Cos(halfAngle);
        var halfPitchAngle = pitch * halfAngle;

        // The normal vector representing the plane's axis
        var axisX = rotationPlane.Yz;
        var axisY = rotationPlane.Zx;
        var axisZ = rotationPlane.Xy;

        var r = LinFloat64Quaternion.Create(
            cosHalf,
            axisX * sinHalf,
            axisY * sinHalf,
            axisZ * sinHalf
        );

        // Map Bivector moment components back to spatial vector logic for Dual part construction
        var momentX = moment.Yz;
        var momentY = moment.Zx;
        var momentZ = moment.Xy;

        var d = LinFloat64Quaternion.Create(
            -halfPitchAngle * sinHalf,
            momentX * sinHalf + axisX * halfPitchAngle * cosHalf,
            momentY * sinHalf + axisY * halfPitchAngle * cosHalf,
            momentZ * sinHalf + axisZ * halfPitchAngle * cosHalf
        );

        return new LinFloat64DualQuaternion(r, d);
    }
    
    /// <summary>
    /// Creates a dual quaternion from screw parameters.
    /// The axis point will be projected to the point on the axis closest to the origin.
    /// </summary>
    public static LinFloat64DualQuaternion ScrewPoint(LinFloat64Vector3D axisDirection, LinFloat64PolarAngle angle, double pitch, LinFloat64Vector3D axisPoint)
    {
        var n = axisDirection.ToUnitLinVector3D();
        var c = axisPoint - n * n.VectorDot(axisPoint); // closest point on axis to origin

        var (cosH, sinH) = angle.HalfPolarAngle();
        
        var r = LinFloat64Quaternion.Create(cosH, n.X * sinH, n.Y * sinH, n.Z * sinH);

        var rc = r.RotateVector(c);
        var tPerp = c - rc;
        var tParallel = n * (pitch * angle.ScalarValue);
        
        var tQuat = LinFloat64Quaternion.FromVector(tPerp + tParallel);
        
        return new LinFloat64DualQuaternion(r, tQuat * r * 0.5d);
    }
    
    /// <summary>
    /// Creates a screw dual quaternion from a rotation plane (bivector) instead of an axis vector.
    /// The axis direction is obtained as dual(rotationPlane).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion ScrewPoint(in LinFloat64Bivector3D rotationPlane, LinFloat64PolarAngle angle, double pitch, LinFloat64Vector3D axisPoint)
    {
        var axis = rotationPlane.Dual3D();
        var n = axis.ToUnitLinVector3D();
        var c = axisPoint - n * n.VectorDot(axisPoint); // closest point on axis to origin

        var (cosH, sinH) = angle.HalfPolarAngle();
        
        var r = LinFloat64Quaternion.Create(cosH, n.X * sinH, n.Y * sinH, n.Z * sinH);

        var rc = r.RotateVector(c);
        var tPerp = c - rc;
        var tParallel = n * (pitch * angle.ScalarValue);
        var t = tPerp + tParallel;

        var tQuat = LinFloat64Quaternion.FromVector(t);
        
        return new LinFloat64DualQuaternion(r, tQuat * r * 0.5d);
    }

    // --- Core Arithmetic Operators ---

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion operator -(in LinFloat64DualQuaternion q)
    {
        return new LinFloat64DualQuaternion(-q.RealPart, -q.DualPart);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion operator +(in LinFloat64DualQuaternion q1, in LinFloat64DualQuaternion q2)
    {
        return new LinFloat64DualQuaternion(q1.RealPart + q2.RealPart, q1.DualPart + q2.DualPart);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion operator -(in LinFloat64DualQuaternion q1, in LinFloat64DualQuaternion q2)
    {
        return new LinFloat64DualQuaternion(q1.RealPart - q2.RealPart, q1.DualPart - q2.DualPart);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion operator *(in LinFloat64DualQuaternion q, double scalar)
    {
        return new LinFloat64DualQuaternion(q.RealPart * scalar, q.DualPart * scalar);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion operator *(double scalar, in LinFloat64DualQuaternion q)
    {
        return new LinFloat64DualQuaternion(q.RealPart * scalar, q.DualPart * scalar);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion operator /(in LinFloat64DualQuaternion q, double scalar)
    {
        Debug.Assert(!scalar.IsNearZero());
        var inv = 1.0d / scalar;
        return new LinFloat64DualQuaternion(q.RealPart * inv, q.DualPart * inv);
    }

    /// <summary>
    /// Dual Quaternion product: Q1 * Q2 = (r1*r2) + ε*(r1*d2 + d1*r2).
    /// Concatenates transforms: applying Q1 then Q2 is equivalent to Q2 * Q1.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64DualQuaternion operator *(in LinFloat64DualQuaternion q1, in LinFloat64DualQuaternion q2)
    {
        return new LinFloat64DualQuaternion(
            q1.RealPart * q2.RealPart,
            q1.RealPart * q2.DualPart + q1.DualPart * q2.RealPart
        );
    }


    public LinFloat64Quaternion RealPart { get; }

    public LinFloat64Quaternion DualPart { get; }

    /// <summary>True if the scalar part of the real component is zero (pure dual quaternion).</summary>
    public bool IsPure => RealPart.Scalar.IsNearZero();


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private LinFloat64DualQuaternion(LinFloat64Quaternion realPart, LinFloat64Quaternion dualPart)
    {
        RealPart = realPart;
        DualPart = dualPart;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out LinFloat64Quaternion realPart, out LinFloat64Quaternion dualPart)
    {
        realPart = RealPart;
        dualPart = DualPart;
    }


    // --- Properties and Validations ---

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsValid()
    {
        return RealPart.IsValid() && DualPart.IsValid();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNearZero(double tolerance = Float64Utils.DefaultTolerance)
    {
        return RealPart.IsNearZero(tolerance) && DualPart.IsNearZero(tolerance);
    }

    /// <summary>
    /// Validates SE(3) membership: unit real part and orthogonal real/dual parts.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNormalized(double tolerance = Float64Utils.DefaultTolerance)
    {
        var dot = RealPart.ESp(DualPart);
        return RealPart.IsNearNormalized(tolerance) && Math.Abs(dot) <= tolerance;
    }

    /// <summary>
    /// Antipodal-aware equality check. Q and –Q represent the identical rigid transform.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNearEqual(in LinFloat64DualQuaternion other, double tolerance = Float64Utils.DefaultTolerance)
    {
        var dr = RealPart - other.RealPart;
        var dd = DualPart - other.DualPart;
        var sr = RealPart + other.RealPart;
        var sd = DualPart + other.DualPart;

        var distSq = dr.L2NormSquared() + dd.L2NormSquared();
        var antiSq = sr.L2NormSquared() + sd.L2NormSquared();

        return Math.Min(distSq, antiSq) <= tolerance * tolerance;
    }
    
    /// <summary>
    /// True if this dual quaternion is a point at infinity (free vector).
    /// Representation: V = 0 + v·ε, v non‑zero.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsFreeVector(double tolerance = Float64Utils.DefaultTolerance)
    {
        return RealPart.IsNearZero(tolerance) && 
               DualPart.Scalar.IsNearZero(tolerance) &&
               !DualPart.VectorPart().IsNearZero(tolerance);
    }

    /// <summary>
    /// True if this dual quaternion is any projective point (proper or improper).
    /// Representation: P_w = w + p·ε (w real, p pure vector).
    /// This includes proper points (w ≠ 0) and free vectors (w = 0).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsPoint(double tolerance = Float64Utils.DefaultTolerance)
    {
        // Real part must be a scalar (no vector part)
        if (!RealPart.VectorPart().IsNearZero(tolerance))
            return false;
        
        // Dual part must be a pure vector (scalar ~0)
        if (!DualPart.Scalar.IsNearZero(tolerance))
            return false;

        // A point must be non‑zero overall; either weight w or position p must be non‑zero.
        return !RealPart.Scalar.IsNearZero(tolerance) || 
               !DualPart.VectorPart().IsNearZero(tolerance);
    }

    /// <summary>
    /// True if this is a proper point mass (w ≠ 0).
    /// Representation: P_w = w + p·ε, w non‑zero.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsPointMass(double tolerance = Float64Utils.DefaultTolerance)
    {
        return IsPoint(tolerance) && !RealPart.Scalar.IsNearZero(tolerance);
    }

    /// <summary>
    /// True if this is an affine point (w = 1).
    /// Representation: P = 1 + p·ε.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsAffinePoint(double tolerance = Float64Utils.DefaultTolerance)
    {
        return IsPoint(tolerance) && RealPart.Scalar.IsNearOne(tolerance);
    }

    /// <summary>
    /// True if this dual quaternion represents a straight line in Plücker coordinates.
    /// Representation: L = v + m·ε, v non‑zero, and v·m = 0.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsLine(double tolerance = Float64Utils.DefaultTolerance)
    {
        // Real part must be a pure vector (scalar ~0) and non‑zero.
        if (!RealPart.Scalar.IsNearZero(tolerance))
            return false;
        if (RealPart.VectorPart().IsNearZero(tolerance))
            return false;
        
        // Dual part must be a pure vector (scalar ~0).
        if (!DualPart.Scalar.IsNearZero(tolerance))
            return false;

        // Plücker condition: v·m = 0.
        var dot = RealPart.ScalarI * DualPart.ScalarI +
                  RealPart.ScalarJ * DualPart.ScalarJ +
                  RealPart.ScalarK * DualPart.ScalarK;
        return Math.Abs(dot) <= tolerance;
    }

    /// <summary>
    /// True if this dual quaternion represents a plane.
    /// Representation: Π = n + d·ε, n non‑zero (normal), d scalar.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsPlane(double tolerance = Float64Utils.DefaultTolerance)
    {
        // Real part must be a pure vector (scalar ~0) and non‑zero.
        if (!RealPart.Scalar.IsNearZero(tolerance))
            return false;
        
        if (RealPart.VectorPart().IsNearZero(tolerance))
            return false;
        
        // Dual part must be a pure scalar (vector ~0).
        return DualPart.VectorPart().IsNearZero(tolerance);
    }
    
    /// <summary>
    /// True if this dual quaternion represents the identity transform (Q = 1 + 0·ε) within tolerance.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsIdentity(double tolerance = Float64Utils.DefaultTolerance)
    {
        return IsNearEqual(Identity, tolerance);
    }

    /// <summary>
    /// True if this dual quaternion is a unit dual quaternion that can represent a rigid body motion
    /// (i.e. a screw). Equivalent to <see cref="IsNormalized"/> with non‑zero real part.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsRigidTransform(double tolerance = Float64Utils.DefaultTolerance)
    {
        return IsNormalized(tolerance) && !RealPart.IsNearZero(tolerance);
    }

    /// <summary>
    /// True if this dual quaternion represents a pure translation (identity rotation).
    /// Includes the identity transform. Accepts both Q and –Q.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsTranslation(double tolerance = Float64Utils.DefaultTolerance)
    {
        if (!IsNormalized(tolerance))
            return false;

        // Real part must be ±Identity (±1 scalar, zero vector)
        var realIsPlusOne = RealPart.IsNearIdentity(tolerance);
        var realIsMinusOne = (RealPart + LinFloat64Quaternion.Identity).IsNearZero(tolerance);
        if (!realIsPlusOne && !realIsMinusOne)
            return false;

        // Dual part must have zero scalar (pure vector). The vector part may be zero (identity).
        return DualPart.Scalar.IsNearZero(tolerance);
    }

    /// <summary>
    /// True if this dual quaternion represents a pure rotation (zero translation).
    /// The axis may be arbitrary; zero‑angle rotation is considered identity, not rotation.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsPureRotation(double tolerance = Float64Utils.DefaultTolerance)
    {
        if (!IsNormalized(tolerance))
            return false;

        // Real part must not be ±1 (those are translations)
        if (RealPart.IsNearIdentity(tolerance) || (RealPart + LinFloat64Quaternion.Identity).IsNearZero(tolerance))
            return false;

        // Dual part scalar must be zero because pure rotation has no translation component.
        return DualPart.Scalar.IsNearZero(tolerance);
    }

    /// <summary>
    /// True if this dual quaternion represents a general screw motion (rotation + translation).
    /// This is the complement of pure translation and pure rotation (includes identity as translation).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsScrewMotion(double tolerance = Float64Utils.DefaultTolerance)
    {
        // A screw is simply any non‑identity rigid transform that is neither pure translation nor pure rotation.
        return IsRigidTransform(tolerance) && 
               !IsTranslation(tolerance) && 
               !IsPureRotation(tolerance);
    }

    // --- Algebraic Operations ---

    /// <summary>Norm: |Q| = (|q|, (q,q°)/|q|).  Returns dual number tuple.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber DualNumberNorm()
    {
        var realNorm = RealPart.L2Norm();
        return realNorm.IsNearZero() 
            ? Float64DualNumber.Zero 
            : Float64DualNumber.Create(realNorm, RealPart.ESp(DualPart) / realNorm);
    }

    /// <summary>Dualization Q⁺ = q° + q·ε  (swaps real and dual parts).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64DualQuaternion Dual()
    {
        return new LinFloat64DualQuaternion(DualPart, RealPart);
    }

    /// <summary>
    /// Quaternion conjugate of both parts: Q* = r* + ε d*.
    /// Under this library's convention, for unit dual quaternions this equals the inverse.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64DualQuaternion Conjugate()
    {
        return new LinFloat64DualQuaternion(RealPart.Conjugate(), DualPart.Conjugate());
    }

    /// <summary>
    /// Computes the dual conjugate (negates the dual part, quaternions unchanged).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64DualQuaternion DualConjugate()
    {
        return new LinFloat64DualQuaternion(RealPart, -DualPart);
    }

    /// <summary>
    /// Computes the combined conjugate (quaternion conjugate + dual conjugate).
    /// For unit dual quaternions representing rigid transforms, this equals the inverse.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64DualQuaternion CombinedConjugate()
    {
        return new LinFloat64DualQuaternion(RealPart.Conjugate(), -DualPart.Conjugate());
    }
    
    /// <summary>
    /// General dual quaternion inverse.
    /// For normalized SE(3) members the result equals <see cref="Conjugate"/>.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64DualQuaternion Inverse()
    {
        var sqNorm = RealPart.L2NormSquared();

        // Fast path for SE(3) normalized rigid transforms
        if (sqNorm.IsNearOne())
            return Conjugate();

        // Guard against near-zero real part with informative exception
        if (sqNorm.IsNearZero())
            throw new DivideByZeroException(
                "Cannot invert dual quaternion: real part has near-zero norm. " +
                "For SE(3) transforms, ensure the dual quaternion is normalized.");

        if (!TryInverse(out var inverse))
            throw new DivideByZeroException("Cannot invert dual quaternion with zero real part.");

        return inverse;
    }
    
    /// <summary>
    /// Normalizes to a valid SE(3) dual quaternion.
    /// Preserves the encoded transform; falls back to Identity if the real part is near-zero.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64DualQuaternion Normalize()
    {
        return !TryNormalize(out var normalized) 
            ? Identity 
            : normalized;
    }
    
    /// <summary>
    /// Attempts to invert the dual quaternion. Returns false if the real part is near zero.
    /// </summary>
    public bool TryInverse(out LinFloat64DualQuaternion inverse)
    {
        var sqNorm = RealPart.L2NormSquared();
        if (sqNorm.IsNearZero())
        {
            inverse = default;
            return false;
        }

        var invSqNorm = 1.0d / sqNorm;
        var rInv = RealPart.Conjugate() * invSqNorm;
        var dInv = -(rInv * DualPart * rInv);

        inverse = new LinFloat64DualQuaternion(rInv, dInv);
        return true;
    }

    /// <summary>
    /// Attempts to normalize the dual quaternion. Returns false if the real part is near zero.
    /// </summary>
    public bool TryNormalize(out LinFloat64DualQuaternion normalized)
    {
        var norm = RealPart.L2Norm();
        if (norm.IsNearZero())
        {
            normalized = default;
            return false;
        }

        var invNorm = 1.0d / norm;
        var r = RealPart * invNorm;
        var d = DualPart * invNorm;
        var dot = r.ESp(d);
        var dOrthogonal = d - (r * dot);

        normalized = new LinFloat64DualQuaternion(r, dOrthogonal);
        return true;
    }

    /// <summary>Scalar product: (P,Q) → (real, dual) dual number.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64DualNumber ScalarProduct(in LinFloat64DualQuaternion q)
    {
        var real = RealPart.ESp(q.RealPart);
        var dual = RealPart.ESp(q.DualPart) + DualPart.ESp(q.RealPart);
        
        return Float64DualNumber.Create(real, dual);
    }

    /// <summary>Screw (cross) product for two dual quaternions (extended).</summary>
    public LinFloat64DualQuaternion ScrewProduct(in LinFloat64DualQuaternion q)
    {
        var (r0, rv) = RealPart.GetScalarVector();
        var (d0, dv) = DualPart.GetScalarVector();
        var (s0, sv) = q.RealPart.GetScalarVector();
        var (t0, tv) = q.DualPart.GetScalarVector();

        // real part: rv × sv + r0*sv + s0*rv
        var realVec = rv.VectorCross(sv) + sv * r0 + rv * s0;
        
        // dual part: rv×tv + dv×sv + r0*tv + s0*dv + d0*sv + t0*rv
        var dualVec = 
            rv.VectorCross(tv) + dv.VectorCross(sv) + tv * r0 + dv * s0 + sv * d0 + rv * t0;

        return new LinFloat64DualQuaternion(
            LinFloat64Quaternion.FromVector(realVec.X, realVec.Y, realVec.Z),
            LinFloat64Quaternion.FromVector(dualVec.X, dualVec.Y, dualVec.Z)
        );
    }

    /// <summary>
    /// Multiply a dual quaternion by a dual number a + b·ε.
    /// Result = a*Q + (a*Q_dual + b*Q_real) ε.
    /// </summary>
    public LinFloat64DualQuaternion MultiplyByDualNumber(Float64DualNumber dn)
    {
        var r = RealPart * dn.Real;
        var d = RealPart * dn.Dual + DualPart * dn.Real;
        return new LinFloat64DualQuaternion(r, d);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64DualQuaternion Pow(double t)
    {
        var logQ = Log();
        var scaledReal = logQ.RealPart * t;
        var scaledDual = logQ.DualPart * t;
        return new LinFloat64DualQuaternion(scaledReal, scaledDual).Exp();
    }

    /// <summary>
    /// Computes the logarithm of a unit dual quaternion.
    /// If the dual quaternion is not already normalized, it is first normalized.
    /// Result is a pure dual quaternion (scalar parts are zero) representing the screw parameters.
    /// </summary>
    public LinFloat64DualQuaternion Log()
    {
        // Ensure we work with a unit dual quaternion (rigid transform).
        var q = IsNormalized() ? this : Normalize();
    
        var r = q.RealPart;
        var d = q.DualPart;

        // Ensure shortest‑path: if scalar of real part negative, flip the whole dual quaternion.
        if (r.Scalar < 0.0d)
        {
            r = -r;
            d = -d;
        }

        var halfAngleSin = Math.Sqrt(r.ScalarI * r.ScalarI + r.ScalarJ * r.ScalarJ + r.ScalarK * r.ScalarK);
    
        // Robust scale factor for small angles.
        double scale;
        if (halfAngleSin < 1e-10d)
        {
            // Taylor approximation: atan2(s, c)/s ≈ 1 - s²/3  for c ≈ 1.
            scale = 1.0d - (halfAngleSin * halfAngleSin) / 3.0d;
        }
        else
        {
            scale = Math.Atan2(halfAngleSin, r.Scalar) / halfAngleSin;
        }

        var logR = LinFloat64Quaternion.FromVector(
            r.ScalarI * scale, 
            r.ScalarJ * scale, 
            r.ScalarK * scale
        );

        // Dual part of the logarithm.
        var dual = r.Conjugate() * d;

        return new LinFloat64DualQuaternion(logR, dual);
    }

    /// <summary>
    /// Computes the exponential of a pure dual quaternion.
    /// </summary>
    public LinFloat64DualQuaternion Exp()
    {
        var vLen = RealPart.L2Norm();

        if (vLen < 1e-10d)
        {
            // exp(ε·b_d) ≈ 1 + ε·b_d
            return new LinFloat64DualQuaternion(LinFloat64Quaternion.Identity, DualPart);
        }

        var cos = Math.Cos(vLen);
        var sin = Math.Sin(vLen);
        var invLen = 1.0d / vLen;

        var expR = LinFloat64Quaternion.Create(
            cos,
            RealPart.ScalarI * invLen * sin,
            RealPart.ScalarJ * invLen * sin,
            RealPart.ScalarK * invLen * sin
        );

        var expD = expR * DualPart;

        return new LinFloat64DualQuaternion(expR, expD);
    }

    /// <summary>
    /// Normalize a line L = v + m·ε (scale v to unit length).
    /// Normalize a plane Π = n + d·ε to unit normal.
    /// </summary>
    public  LinFloat64DualQuaternion NormalizeLineOrPlane()
    {
        var nNorm = RealPart.L2Norm();
        if (nNorm.IsNearZero())
            throw new InvalidOperationException("Plane normal has near-zero length.");

        var inv = 1.0 / nNorm;
        return new LinFloat64DualQuaternion(RealPart * inv, DualPart * inv);
    }

    // --- Engineering & Kinematics ---

    /// <summary>
    /// X: Distance from a point mass to the origin.
    /// Formula: |Pw⁺| / |Pw| = ||p|| / w
    /// </summary>
    public double PointToOriginDistance()
    {
        var num = Dual().DualNumberNorm().Real;
        var denom = DualNumberNorm().Real;

        return denom.IsNearZero() ? double.PositiveInfinity : num / denom;
    }

    /// <summary>
    /// R: Distance between two point masses Pw, Qw.
    /// Formula: |w1·q - w2·p| / |w1·w2|
    /// </summary>
    public double PointToPointDistance(in LinFloat64DualQuaternion qw)
    {
        var w1 = RealPart.Scalar;
        var w2 = qw.RealPart.Scalar;

        if (w1.IsNearZero() || w2.IsNearZero())
            return double.PositiveInfinity;

        var p1 = DualPart.VectorPart();
        var p2 = qw.DualPart.VectorPart();
        var diff = p1 * w2 - p2 * w1;
        var denom = w1 * w2;
        return diff.L2Norm() / Math.Abs(denom);
    }

    /// <summary>
    /// Distance from a line to a point mass[cite: 504].
    /// Computed securely using underlying Plücker geometry for speed and zero allocations.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double PointToLineDistance(in LinFloat64DualQuaternion line)
    {
        var p = DualPart.VectorPart(); 
        var v = line.RealPart.VectorPart();  
        var m = line.DualPart.VectorPart();  
        var w = RealPart.Scalar;

        var pCrossV = LinFloat64Vector3D.Create(
            p.Y * v.Z - p.Z * v.Y,
            p.Z * v.X - p.X * v.Z,
            p.X * v.Y - p.Y * v.X
        );

        // Factors in the weight of the point mass.
        var diff = pCrossV - (m * w);
        var denom = v.L2Norm() * Math.Abs(w);
        
        return denom == 0d ? double.PositiveInfinity : diff.L2Norm() / denom;
    }

    /// <summary>
    /// Distance from a plane to a point mass: |(Π, P_w)~| / (|P_w||Π|).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double PointToPlaneDistance(in LinFloat64DualQuaternion plane)
    {
        var scalarProd = plane.ScalarProduct(this);
        var num = Math.Abs(scalarProd.Dual); 
        
        var denom = DualNumberNorm().Real * plane.DualNumberNorm().Real;
        return denom == 0d ? double.PositiveInfinity : num / denom;
    }

    /// <summary>
    /// U: Distance from a line to the origin.
    /// Formula: |L⁺| / |L| = ||moment|| / ||direction||
    /// </summary>
    public double LineToOriginDistance()
    {
        var num = Dual().DualNumberNorm().Real;
        var denom = DualNumberNorm().Real;

        if (denom.IsNearZero()) 
            return double.PositiveInfinity;

        return num / denom;
    }

    /// <summary>
    /// Distance between two lines.
    /// Formula: |(L1,L2)| / |L1 × L2|
    /// Computed using underlying vector math to avoid cross product GC churn.
    /// </summary>
    public double LineToLineDistance(in LinFloat64DualQuaternion l2)
    {
        var scalarProd = ScalarProduct(l2);
        var numerator = Math.Abs(scalarProd.Dual); 

        var v1 = RealPart.VectorPart();
        var v2 = l2.RealPart.VectorPart();
        
        var crossX = v1.Y * v2.Z - v1.Z * v2.Y;
        var crossY = v1.Z * v2.X - v1.X * v2.Z;
        var crossZ = v1.X * v2.Y - v1.Y * v2.X;
        
        var denominator = Math.Sqrt(crossX * crossX + crossY * crossY + crossZ * crossZ);

        // Parallel lines have 0 cross-product magnitude
        return denominator < Float64Utils.DefaultTolerance 
            ? double.PositiveInfinity 
            : numerator / denominator;
        
        // var scalar = l1.ScalarProduct(l2);
        // var numerator = Math.Abs(scalar.Dual);
        // var cross = l1.ScrewProduct(l2);
        // var denom = cross.RealPart.L2Norm();
        //
        // if (denom.IsNearZero()) 
        //     return double.PositiveInfinity;
        //
        // return numerator / denom;
    }

    /// <summary>
    /// W: Distance from a plane to the origin.
    /// Formula: |Π⁺| / |Π| = |d| / ||n||
    /// </summary>
    public double PlaneToOriginDistance()
    {
        var num = Dual().DualNumberNorm().Real;
        var denom = DualNumberNorm().Real;

        if (denom.IsNearZero()) 
            return double.PositiveInfinity;

        return num / denom;
    }

    
    /// <summary>
    /// Reflect a point P across the plane N (unit normal). 
    /// Paper formula: P' = -N P* N
    /// </summary>
    public LinFloat64DualQuaternion ReflectPoint(in LinFloat64DualQuaternion p)
    {
        var nUnit = NormalizeLineOrPlane();
        var pConj = p.Conjugate();
        return -nUnit * pConj * nUnit;
    }

    /// <summary>
    /// Reflect a line L across the unit plane N. 
    /// Paper formula: L' = N L† N* (for unit N, N⁻¹ = N*)
    /// </summary>
    public LinFloat64DualQuaternion ReflectLine(in LinFloat64DualQuaternion l)
    {
        var nUnit = NormalizeLineOrPlane();
        var lDagger = l.CombinedConjugate();
        var nStar = nUnit.Conjugate();
        return nUnit * lDagger * nStar;
    }

    /// <summary>
    /// Reflect a plane Π across the unit plane N. 
    /// Paper formula: Π' = -N Π* N
    /// </summary>
    public LinFloat64DualQuaternion ReflectPlane(in LinFloat64DualQuaternion pi)
    {
        var nUnit = NormalizeLineOrPlane();
        var piConj = pi.Conjugate();
        return -nUnit * piConj * nUnit;
    }

    
    /// <summary>
    /// Transforms a point (rotate-then-translate).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D TransformPoint(in LinFloat64Vector3D point)
    {
        return RealPart.RotateVector(point) + GetTranslation();
    }

    /// <summary>
    /// Transforms a point using a precomputed translation (avoids recomputing translation).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D TransformPoint(in LinFloat64Vector3D point, in LinFloat64Vector3D translation)
    {
        return RealPart.RotateVector(point) + translation;
    }

    /// <summary>
    /// Batch transforms points with zero per-point allocation.
    /// </summary>
    public void TransformPoints(ReadOnlySpan<LinFloat64Vector3D> points, Span<LinFloat64Vector3D> results)
    {
        if (results.Length < points.Length) throw new ArgumentException("Results span must be large enough.");

        var translation = GetTranslation();

        for (var i = 0; i < points.Length; i++)
            results[i] = RealPart.RotateVector(points[i]) + translation;
    }

    /// <summary>
    /// Transforms a directional vector (ignores translation, applies rotation only).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D TransformVector(in LinFloat64Vector3D vector)
    {
        return RealPart.RotateVector(vector);
    }

    /// <summary>
    /// Batch transforms vectors into a destination span (zero-allocation, ignores translation).
    /// </summary>
    public void TransformVectors(ReadOnlySpan<LinFloat64Vector3D> input, Span<LinFloat64Vector3D> output)
    {
        if (input.Length != output.Length)
            throw new ArgumentException("Input and output spans must have the same length.");

        for (var i = 0; i < input.Length; i++)
            output[i] = RealPart.RotateVector(input[i]);
    }
    
    /// <summary>
    /// Transforms a 3D line represented by Plücker coordinates (Direction + Moment).
    /// Uses the correct sandwich operator for lines: Q' = Λ Q Λ*.
    /// </summary>
    public (LinFloat64Vector3D Direction, LinFloat64Bivector3D Moment) TransformLine(in LinFloat64Vector3D direction, in LinFloat64Bivector3D moment)
    {
        // Build the line dual quaternion: L = v + m ε, with v pure quaternion, m pure quaternion.
        var lineQ = new LinFloat64DualQuaternion(
            LinFloat64Quaternion.FromVector(direction),
            LinFloat64Quaternion.FromVector(moment.Yz, moment.Zx, moment.Xy)
        );

        // Screw motion for lines: Λ L Λ*   (quaternion conjugate, not combined conjugate)
        var transformedLine = this * lineQ * Conjugate();

        // Extract direction directly from the real part vector.
        var newDirection = LinFloat64Vector3D.Create(
            transformedLine.RealPart.ScalarI, 
            transformedLine.RealPart.ScalarJ, 
            transformedLine.RealPart.ScalarK
        );

        // Extract moment bivector: stored as (Yz, Zx, Xy) ↔ quaternion (i, j, k).
        var newMoment = LinFloat64Bivector3D.Create(
            transformedLine.DualPart.ScalarI, 
            transformedLine.DualPart.ScalarJ, 
            transformedLine.DualPart.ScalarK
        );

        return (newDirection, newMoment);
    }

    /// <summary>
    /// Screw motion of a line: L' = Λ L Λ*   (quaternion conjugate only).
    /// Λ must be a unit dual quaternion (screw motion).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64DualQuaternion TransformLine(in LinFloat64DualQuaternion line)
    {
        // The caller must ensure this dual quaternion is a valid unit screw.
        return this * line * Conjugate();
    }

    /// <summary>
    /// Screw motion of a plane: Π' = Λ Π Λ†   (combined conjugate).
    /// Λ must be a unit dual quaternion.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64DualQuaternion TransformPlane(in LinFloat64DualQuaternion plane)
    {
        return this * plane * CombinedConjugate();
    }

    
    /// <summary>
    /// Applies a screw motion to an affine/mass point using the sandwich operator P' = Λ P Λ†[cite: 331].
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64DualQuaternion TransformPointUsing(in LinFloat64DualQuaternion motion)
    {
        return motion * this * motion.CombinedConjugate();
    }

    /// <summary>
    /// Applies a screw motion to a plane using the sandwich operator Π' = Λ Π Λ†[cite: 400].
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64DualQuaternion TransformPlaneUsing(in LinFloat64DualQuaternion motion)
    {
        return motion * this * motion.CombinedConjugate();
    }

    /// <summary>
    /// Applies a screw motion to a straight line using the sandwich operator L' = Λ L Λ*[cite: 371].
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64DualQuaternion TransformLineUsing(in LinFloat64DualQuaternion motion)
    {
        return motion * this * motion.Conjugate();
    }

    
    /// <summary>Extracts the direction free vector V from a line L = v + m·ε.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64DualQuaternion FreeVectorFromLineDirection()
    {
        return FreeVector(
            RealPart.ScalarI, 
            RealPart.ScalarJ, 
            RealPart.ScalarK
        );
    }

    /// <summary>
    /// Converts this dual quaternion to a 4x4 homogeneous transform matrix.
    /// Uses row/column convention matching System.Numerics.Matrix4x4 (translation in row 4).
    /// </summary>
    public SquareMatrix4 ToSquareMatrix4()
    {
        var rotationMatrix = RealPart.ToSquareMatrix4();
        var t = GetTranslation();

        return new SquareMatrix4
        {
            Scalar00 = rotationMatrix.Scalar00,
            Scalar10 = rotationMatrix.Scalar10,
            Scalar20 = rotationMatrix.Scalar20,
            Scalar30 = Float64Scalar.Zero,

            Scalar01 = rotationMatrix.Scalar01,
            Scalar11 = rotationMatrix.Scalar11,
            Scalar21 = rotationMatrix.Scalar21,
            Scalar31 = Float64Scalar.Zero,

            Scalar02 = rotationMatrix.Scalar02,
            Scalar12 = rotationMatrix.Scalar12,
            Scalar22 = rotationMatrix.Scalar22,
            Scalar32 = Float64Scalar.Zero,

            Scalar03 = t.X,
            Scalar13 = t.Y,
            Scalar23 = t.Z,
            Scalar33 = Float64Scalar.One
        };
    }

    /// <summary>
    /// Converts to a 4×4 row-major matrix (System.Numerics convention).
    /// </summary>
    // ReSharper disable once InconsistentNaming
    public Matrix4x4 ToMatrix4x4()
    {
        var r = RealPart.ToSquareMatrix3();
        var t = GetTranslation();

        return new Matrix4x4(
            (float)r.Scalar00, (float)r.Scalar01, (float)r.Scalar02, 0f,
            (float)r.Scalar10, (float)r.Scalar11, (float)r.Scalar12, 0f,
            (float)r.Scalar20, (float)r.Scalar21, (float)r.Scalar22, 0f,
            (float)t.X, (float)t.Y, (float)t.Z, 1f
        );
    }


    /// <summary>
    /// Extracts the translation vector: t = 2 * d * r*.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D GetTranslation()
    {
        var tQuat = DualPart * 2.0d * RealPart.Conjugate();
        return LinFloat64Vector3D.Create(tQuat.ScalarI, tQuat.ScalarJ, tQuat.ScalarK);
    }

    /// <summary>
    /// Returns the normalized rotation quaternion.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Quaternion GetRotation()
    {
        return RealPart.Normalize();
    }

    /// <summary>
    /// Returns the rotation matrix and translation vector of this rigid transform.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (SquareMatrix3 Rotation, LinFloat64Vector3D Translation) GetRotationTranslation()
    {
        return (RealPart.ToSquareMatrix3(), GetTranslation());
    }
    
    /// <summary>
    /// Extracts screw parameters: axis direction, angle, pitch, and axis point closest to origin.
    /// 
    /// Per screw theory convention, pure translation (angle ≈ 0) returns infinite pitch.
    /// </summary>
    public (LinFloat64Vector3D Axis, double Angle, double Pitch, LinFloat64Vector3D AxisPoint) GetAxisPointScrewParameters()
    {
        var r = RealPart.Normalize();
        var t = GetTranslation();

        var halfCos = r.Scalar;
        var halfSin = Math.Sqrt(r.ScalarI * r.ScalarI + r.ScalarJ * r.ScalarJ + r.ScalarK * r.ScalarK);
        var angle = 2.0d * Math.Atan2(halfSin, halfCos);

        // Pure translation or identity case
        if (angle < Float64Utils.DefaultTolerance)
        {
            var len = t.L2Norm();
            if (len.IsNearZero())
                return (LinFloat64Vector3D.Zero, 0d, 0d, LinFloat64Vector3D.Zero);

            var axis = t / len;
            // Per screw theory: pure translation has infinite pitch (translation per 0 radians)
            return (axis, 0d, double.PositiveInfinity, LinFloat64Vector3D.Zero);
        }

        var invSin = 1.0d / halfSin;
        var n = LinFloat64Vector3D.Create(r.ScalarI * invSin, r.ScalarJ * invSin, r.ScalarK * invSin);

        var tParallel = n * n.VectorDot(t);
        var tPerp = t - tParallel;

        // Pitch = translation along axis / rotation angle
        var pitch = n.VectorDot(t) / angle;

        // Closest point on axis to origin: c = ½ (t_perp + cot(θ/2) * (n × t_perp))
        var halfCot = halfCos / halfSin;
        var nCrossTPerp = n.VectorCross(tPerp);
        var c = (tPerp + nCrossTPerp * halfCot) * 0.5d;

        return (n, angle, pitch, c);
    }
    
    /// <summary>
    /// Extracts screw parameters (axis, angle, pitch, moment) from this unit dual quaternion.
    /// </summary>
    public (LinFloat64Bivector3D RotationPlane, double Angle, double Pitch, LinFloat64Bivector3D Moment) GetPlaneMomentScrewParameters()
    {
        var logQ = Log();
        var halfAngle = logQ.RealPart.L2Norm();

        if (halfAngle < 1e-10d)
        {
            var t = GetTranslation();
            var tLen = t.L2Norm();
            if (tLen < 1e-10d)
                return (LinFloat64Bivector3D.Zero, 0d, 0d, LinFloat64Bivector3D.Zero);

            var n = t / tLen;
            var transPlane = LinFloat64Bivector3D.Create(n.Z, -n.Y, n.X);
            return (transPlane, 0d, double.PositiveInfinity, LinFloat64Bivector3D.Zero);
        }

        var invHalfAngle = 1.0d / halfAngle;

        // Axis vector mapped to Bivector
        var rotationPlane = LinFloat64Bivector3D.Create(
            logQ.RealPart.ScalarK * invHalfAngle,
            -logQ.RealPart.ScalarJ * invHalfAngle,
            logQ.RealPart.ScalarI * invHalfAngle
        );

        var angle = 2.0d * halfAngle;
        var dot = logQ.RealPart.ScalarI * logQ.DualPart.ScalarI +
                  logQ.RealPart.ScalarJ * logQ.DualPart.ScalarJ +
                  logQ.RealPart.ScalarK * logQ.DualPart.ScalarK;
        var pitch = dot / (halfAngle * halfAngle);

        var moment = LinFloat64Bivector3D.Create(
            (logQ.DualPart.ScalarK - pitch * logQ.RealPart.ScalarK) * invHalfAngle,
            -(logQ.DualPart.ScalarJ - pitch * logQ.RealPart.ScalarJ) * invHalfAngle,
            (logQ.DualPart.ScalarI - pitch * logQ.RealPart.ScalarI) * invHalfAngle
        );

        return (rotationPlane, angle, pitch, moment);
    }

    /// <summary>
    /// Calculates the spatial twist (angular and linear velocity) required to move 
    /// from this dual quaternion to the target dual quaternion in 1 unit of time.
    /// </summary>
    public (LinFloat64Vector3D AngularVelocity, LinFloat64Vector3D LinearVelocity) GetTwistTo(in LinFloat64DualQuaternion target)
    {
        // The relative transform
        var delta = Conjugate() * target;

        // Log yields the screw motion
        var log = delta.Log();

        // Twist is 2 * Log(Q)
        var angular = LinFloat64Vector3D.Create(log.RealPart.ScalarI, log.RealPart.ScalarJ, log.RealPart.ScalarK) * 2.0d;
        var linear = LinFloat64Vector3D.Create(log.DualPart.ScalarI, log.DualPart.ScalarJ, log.DualPart.ScalarK) * 2.0d;

        return (angular, linear);
    }

    // --- Interpolation (Dual Quaternion Skinning / Blending) ---

    /// <summary>
    /// Dual Quaternion Linear Blending (DLB) with normalization.
    /// Standard for real-time skinning; computationally cheap.
    /// </summary>
    public LinFloat64DualQuaternion Lerp(in LinFloat64DualQuaternion q2, double t)
    {
        var sign = RealPart.ESp(q2.RealPart) < 0.0d ? -1.0d : 1.0d;

        var t1 = 1.0d - t;
        var t2 = t * sign;

        var r = RealPart * t1 + q2.RealPart * t2;
        var d = DualPart * t1 + q2.DualPart * t2;

        return new LinFloat64DualQuaternion(r, d).Normalize();
    }
    
    /// <summary>
    /// Screw Linear Interpolation (ScLERP).
    /// Interpolates along the unique screw axis between two rigid transforms.
    /// Essential for smooth trajectory generation and kinematic chains.
    /// 
    /// Numerically robust: uses direct translation interpolation for small-angle
    /// cases instead of unstable dual-part extraction.
    /// </summary>
    public LinFloat64DualQuaternion ScLerp(in LinFloat64DualQuaternion q2, double t, double tolerance = Float64Utils.DefaultTolerance)
    {
        // Antipodal awareness: ensure shortest path
        var q2Oriented = RealPart.ESp(q2.RealPart) < 0.0d ? -q2 : q2;

        // Relative transform
        var delta = Conjugate() * q2Oriented;

        // Extract screw parameters from delta
        var r = delta.RealPart;
        var halfCos = r.Scalar;
        var halfSin = Math.Sqrt(r.ScalarI * r.ScalarI + r.ScalarJ * r.ScalarJ + r.ScalarK * r.ScalarK);
        var angle = 2.0d * Math.Atan2(halfSin, halfCos);

        // Pure translation or identity fallback — numerically robust path
        if (angle < tolerance)
        {
            // Direct linear interpolation of translations avoids unstable
            // dual-part extraction when rotation is near-identity
            var tStart = GetTranslation();
            var tEnd = q2Oriented.GetTranslation();
            var tInterp = tStart + (tEnd - tStart) * t;

            var tQuat = LinFloat64Quaternion.FromVector(tInterp);
            var deltaPow = new LinFloat64DualQuaternion(
                LinFloat64Quaternion.Identity, 
                tQuat * 0.5d
            );
            return (this * deltaPow).Normalize();
        }

        // General screw interpolation
        var invSin = 1.0d / halfSin;
        var n = LinFloat64Vector3D.Create(r.ScalarI * invSin, r.ScalarJ * invSin, r.ScalarK * invSin);

        // Translation decomposition into parallel/perpendicular components
        var deltaT = delta.GetTranslation();
        var tParallel = n * n.VectorDot(deltaT);
        var tPerp = deltaT - tParallel;

        // Interpolated angle
        var half = angle * 0.5d;
        var halfT = half * t;

        // Robust trigonometric computation
        var sinHalfT = Math.Sin(halfT);
        var cosHalfT = Math.Cos(halfT);
        var sinHalf = Math.Sin(half);
        var invSinHalf = 1.0d / sinHalf;

        // Spherical interpolation coefficients for perpendicular translation
        var a = sinHalfT * Math.Cos(half * (1.0d - t)) * invSinHalf;
        var b = sinHalfT * Math.Sin(half * (1.0d - t)) * invSinHalf;

        // Perpendicular translation interpolation (circular component)
        var tPerpT = tPerp * a - n.VectorCross(tPerp) * b;

        // Parallel translation interpolation (linear along screw axis)
        var tParallelT = tParallel * t;
        var tT = tParallelT + tPerpT;

        // Rotation interpolation
        var rT = LinFloat64Quaternion.Create(
            cosHalfT,
            n.X * sinHalfT,
            n.Y * sinHalfT,
            n.Z * sinHalfT
        );

        // Construct dual part from interpolated translation
        var tQuat1 = LinFloat64Quaternion.FromVector(tT);
        var dT = tQuat1 * rT * 0.5d;

        return (this * new LinFloat64DualQuaternion(rT, dT)).Normalize();
    }

    /// <summary>
    /// Multi-dual-quaternion blending with normalization (DLB).
    /// Weights are assumed to sum to 1.
    /// </summary>
    public static LinFloat64DualQuaternion Blend(ReadOnlySpan<LinFloat64DualQuaternion> transforms, ReadOnlySpan<double> weights)
    {
        if (transforms.Length != weights.Length)
            throw new ArgumentException("Transforms and weights must have the same length.");

        var sumR = LinFloat64Quaternion.Zero;
        var sumD = LinFloat64Quaternion.Zero;

        for (var i = 0; i < transforms.Length; i++)
        {
            var q = transforms[i];
            var w = weights[i];

            if (i > 0 && sumR.ESp(q.RealPart) < 0.0d)
                q = -q;

            sumR += q.RealPart * w;
            sumD += q.DualPart * w;
        }

        return new LinFloat64DualQuaternion(sumR, sumD).Normalize();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override string ToString()
    {
        return $"Real: [{RealPart}], Dual: [{DualPart}]";
    }
}