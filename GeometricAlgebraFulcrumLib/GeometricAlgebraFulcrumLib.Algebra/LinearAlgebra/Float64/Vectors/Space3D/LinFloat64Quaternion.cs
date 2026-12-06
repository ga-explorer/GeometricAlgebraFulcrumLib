using System.Collections;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Basis;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;

// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;

/// <summary>
/// This class can represent a 3D quaternion
/// https://en.wikipedia.org/wiki/Quaternion
/// </summary>
public readonly record struct LinFloat64Quaternion :
    ILinFloat64Multivector3D
{
    public static LinFloat64Quaternion Zero { get; }
        = new LinFloat64Quaternion(0, 0, 0, 0);

    public static LinFloat64Quaternion Identity { get; }
        = new LinFloat64Quaternion(1, 0, 0, 0);
    
    public static LinFloat64Quaternion XyToXz { get; }
        = LinBasisVectorPair3D.PxPy.VectorPairToVectorPairRotationQuaternion(LinBasisVectorPair3D.PxPz);

    public static LinFloat64Quaternion XyToYx { get; }
        = LinBasisVectorPair3D.PxPy.VectorPairToVectorPairRotationQuaternion(LinBasisVectorPair3D.PyPx);
    
    public static LinFloat64Quaternion XyToYz { get; }
        = LinBasisVectorPair3D.PxPy.VectorPairToVectorPairRotationQuaternion(LinBasisVectorPair3D.PyPz);
    
    public static LinFloat64Quaternion XyToZx { get; }
        = LinBasisVectorPair3D.PxPy.VectorPairToVectorPairRotationQuaternion(LinBasisVectorPair3D.PzPx);

    public static LinFloat64Quaternion XyToZy { get; }
        = LinBasisVectorPair3D.PxPy.VectorPairToVectorPairRotationQuaternion(LinBasisVectorPair3D.PzPy);

    
    public static LinFloat64Quaternion ZxToXy { get; }
        = LinBasisVectorPair3D.PzPx.VectorPairToVectorPairRotationQuaternion(LinBasisVectorPair3D.PxPy);


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Quaternion Create(double scalar, double iScalar, double jScalar, double kScalar)
    {
        return new LinFloat64Quaternion(scalar, iScalar, jScalar, kScalar);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Quaternion Create(double scalar, in LinFloat64Bivector3D bivectorPart)
    {
        return new LinFloat64Quaternion(scalar, bivectorPart);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Quaternion Create(in Quaternion v)
    {
        return new LinFloat64Quaternion(v.W, -v.X, -v.Y, -v.Z);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Quaternion FromScalar(double scalar)
    {
        return new LinFloat64Quaternion(scalar, LinFloat64Bivector3D.Zero);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Quaternion FromVector(double x, double y, double z)
    {
        return new LinFloat64Quaternion(0d, x, y, z);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Quaternion FromVector(in LinFloat64Vector3D vector)
    {
        return new LinFloat64Quaternion(0d, vector.X, vector.Y, vector.Z);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Quaternion FromBivector(in LinFloat64Bivector3D bivectorPart)
    {
        return new LinFloat64Quaternion(0d, bivectorPart);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Quaternion CreateFromPlaneAngle(in LinFloat64Bivector3D bivector, ILinFloat64Angle angle)
    {
        var (halfAngleCos, halfAngleSin) = angle.HalfPolarAngle();

        var bivectorPart = bivector * (halfAngleSin / bivector.L2Norm());

        return new LinFloat64Quaternion(halfAngleCos, bivectorPart);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Quaternion CreateFromAxisAngle(in LinBasisVector axis, ILinFloat64Angle angle)
    {
        var (halfAngleCos, halfAngleSin) = angle.HalfPolarAngle();

        var vector = axis.ToLinVector3D(-halfAngleSin);

        return new LinFloat64Quaternion(halfAngleCos, vector.X, vector.Y, vector.Z);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Quaternion CreateFromAxisAngle(ITriplet<double> axis, ILinFloat64Angle angle)
    {
        var (halfAngleCos, halfAngleSin) = angle.HalfPolarAngle();

        var vector = axis.SetLength(-halfAngleSin);

        return new LinFloat64Quaternion(halfAngleCos, vector.X, vector.Y, vector.Z);
    }

    /// <summary>
    /// Creates a quaternion from the specified rotation matrix.
    /// </summary>
    /// <param name="matrix">The rotation matrix.</param>
    /// <returns>The newly created quaternion.</returns>
    public static LinFloat64Quaternion CreateFromRotationMatrix(Matrix4x4 matrix)
    {
        var trace = matrix.M11 + matrix.M22 + matrix.M33;

        if (trace > 0.0)
        {
            var s = Math.Sqrt(trace + 1d);
            var invS = 0.5d / s;

            return new LinFloat64Quaternion(s * 0.5, (matrix.M23 - matrix.M32) * invS, (matrix.M31 - matrix.M13) * invS, (matrix.M12 - matrix.M21) * invS);
        }

        if (matrix.M11 >= matrix.M22 && matrix.M11 >= matrix.M33)
        {
            var s = Math.Sqrt(1d + matrix.M11 - matrix.M22 - matrix.M33);
            var invS = 0.5d / s;

            return new LinFloat64Quaternion((matrix.M23 - matrix.M32) * invS, 0.5d * s, (matrix.M12 + matrix.M21) * invS, (matrix.M13 + matrix.M31) * invS);
        }

        if (matrix.M22 > matrix.M33)
        {
            var s = Math.Sqrt(1d + matrix.M22 - matrix.M11 - matrix.M33);
            var invS = 0.5d / s;

            return new LinFloat64Quaternion((matrix.M31 - matrix.M13) * invS, (matrix.M21 + matrix.M12) * invS, 0.5d * s, (matrix.M32 + matrix.M23) * invS);
        }
        else
        {
            var s = Math.Sqrt(1d + matrix.M33 - matrix.M11 - matrix.M22);
            var invS = 0.5d / s;

            return new LinFloat64Quaternion((matrix.M12 - matrix.M21) * invS, (matrix.M31 + matrix.M13) * invS, (matrix.M32 + matrix.M23) * invS, 0.5d * s);
        }
    }

    /// <summary>
    /// Creates a new quaternion from the given yaw, pitch, and roll.
    /// </summary>
    /// <param name="yaw">The yaw angle, in radians, around the Y axis.</param>
    /// <param name="pitch">The pitch angle, in radians, around the X axis.</param>
    /// <param name="roll">The roll angle, in radians, around the Z axis.</param>
    /// <returns>The resulting quaternion.</returns>
    public static LinFloat64Quaternion CreateFromYawPitchRoll(double yaw, double pitch, double roll)
    {
        //  Roll first, about axis the object is facing, then
        //  pitch upward, then yaw to face into the new heading
        var halfRoll = roll * 0.5d;
        var sr = Math.Sin(halfRoll);
        var cr = Math.Cos(halfRoll);

        var halfPitch = pitch * 0.5d;
        var sp = Math.Sin(halfPitch);
        var cp = Math.Cos(halfPitch);

        var halfYaw = yaw * 0.5d;
        var sy = Math.Sin(halfYaw);
        var cy = Math.Cos(halfYaw);

        return new LinFloat64Quaternion(cy * cp * cr + sy * sp * sr, cy * sp * cr + sy * cp * sr, sy * cp * cr - cy * sp * sr, cy * cp * sr - sy * sp * cr);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Quaternion operator -(LinFloat64Quaternion v1)
    {
        return new LinFloat64Quaternion(-v1.Scalar, -v1.ScalarI, -v1.ScalarJ, -v1.ScalarK);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Quaternion operator +(LinFloat64Quaternion v1, LinFloat64Quaternion v2)
    {
        return new LinFloat64Quaternion(v1.Scalar + v2.Scalar, v1.ScalarI + v2.ScalarI, v1.ScalarJ + v2.ScalarJ, v1.ScalarK + v2.ScalarK);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Quaternion operator -(LinFloat64Quaternion v1, LinFloat64Quaternion v2)
    {
        return new LinFloat64Quaternion(v1.Scalar - v2.Scalar, v1.ScalarI - v2.ScalarI, v1.ScalarJ - v2.ScalarJ, v1.ScalarK - v2.ScalarK);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Quaternion operator *(LinFloat64Quaternion v1, double s)
    {
        return new LinFloat64Quaternion(v1.Scalar * s, v1.ScalarI * s, v1.ScalarJ * s, v1.ScalarK * s);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Quaternion operator *(double s, LinFloat64Quaternion v1)
    {
        return new LinFloat64Quaternion(v1.Scalar * s, v1.ScalarI * s, v1.ScalarJ * s, v1.ScalarK * s);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Quaternion operator /(LinFloat64Quaternion v1, double s)
    {
        Debug.Assert(!s.IsNearZero());

        s = 1.0d / s;
        return new LinFloat64Quaternion(v1.Scalar * s, v1.ScalarI * s, v1.ScalarJ * s, v1.ScalarK * s);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Quaternion operator *(LinFloat64Quaternion value1, LinFloat64Quaternion q2)
    {
        return value1.Times(q2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LinFloat64Quaternion operator /(LinFloat64Quaternion value1, LinFloat64Quaternion q2)
    {
        return value1.Divide(q2);
    }


    /// <summary>
    /// The 1st component of this tuple. If this tuple holds a quaternion, this is the 1st component
    /// of its imaginary (i.e. vector) part
    /// </summary>
    public double ScalarI { get; }

    /// <summary>
    /// The 2nd component of this tuple. If this tuple holds a quaternion, this is the 2nd component
    /// of its imaginary (i.e. vector) part
    /// </summary>
    public double ScalarJ { get; }

    /// <summary>
    /// The 3rd component of this tuple. If this tuple holds a quaternion, this is the 3rd component
    /// of its imaginary (i.e. vector) part
    /// </summary>
    public double ScalarK { get; }

    /// <summary>
    /// The 4th component of this tuple. If this tuple holds a quaternion, this is its scalar part
    /// </summary>
    public double Scalar { get; }

    public double Scalar1
        => 0d;

    public double Scalar2
        => 0d;

    public double Scalar3
        => 0d;

    public double Scalar12
        => -ScalarK;

    public double Scalar13
        => ScalarJ;

    public double Scalar23
        => -ScalarI;

    public double Scalar123
        => 0d;

    public int VSpaceDimensions
        => 4;

    public double Item1
        => ScalarI;

    public double Item2
        => ScalarJ;

    public double Item3
        => ScalarK;

    public double Item4
        => Scalar;

    public int Count
        => 8;

    /// <summary>
    /// Get or set the ith component of this multivector
    /// </summary>
    /// <param name="index"></param>
    /// <returns></returns>
    public Float64Scalar this[int index]
    {
        get
        {
            if (index is < 0 or > 7)
                throw new IndexOutOfRangeException();

            return index switch
            {
                0 => Scalar,
                3 => -ScalarK,
                5 => ScalarK,
                6 => -ScalarI,
                _ => 0d
            };
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private LinFloat64Quaternion(double scalar, double iScalar, double jScalar, double kScalar)
    {
        ScalarI = iScalar;
        ScalarJ = jScalar;
        ScalarK = kScalar;
        Scalar = scalar;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private LinFloat64Quaternion(double scalar, LinFloat64Bivector3D bivectorPart)
    {
        ScalarI = bivectorPart.Zy;
        ScalarJ = bivectorPart.Xz;
        ScalarK = bivectorPart.Yx;
        Scalar = scalar;

        Debug.Assert(IsValid());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Deconstruct(out double scalar, out double iScalar, out double jScalar, out double kScalar)
    {
        scalar = Scalar;
        iScalar = ScalarI;
        jScalar = ScalarJ;
        kScalar = ScalarK;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsValid()
    {
        return ScalarI.IsValid() &&
               ScalarJ.IsValid() &&
               ScalarK.IsValid() &&
               Scalar.IsValid();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsZero()
    {
        return Scalar.IsZero() &&
               ScalarI.IsZero() &&
               ScalarJ.IsZero() &&
               ScalarK.IsZero();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNearZero(double tolerance = Float64Utils.DefaultTolerance)
    {
        return Scalar.IsNearZero(tolerance) &&
               ScalarI.IsNearZero(tolerance) &&
               ScalarJ.IsNearZero(tolerance) &&
               ScalarK.IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNormalized()
    {
        return L2NormSquared().IsOne();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNearNormalized(double tolerance = Float64Utils.DefaultTolerance)
    {
        return L2NormSquared().IsNearOne(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsIdentity()
    {
        return ScalarI.IsZero() &&
               ScalarJ.IsZero() &&
               ScalarK.IsZero() &&
               Scalar.IsOne();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNearIdentity(double tolerance = Float64Utils.DefaultTolerance)
    {
        return (this - Identity).L2NormSquared().IsNearZero(tolerance);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D GetNormalVector()
    {
        return LinFloat64Vector3D.Create(
            -ScalarI,
            -ScalarJ,
            -ScalarK
        );
    }
    
    /// <summary>
    /// Extracts the imaginary (vector) part of this quaternion as a 3D vector.
    /// This is typically used when the quaternion represents a vector or 
    /// the dual part of a dual quaternion point/translation.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D VectorPart()
    {
        return LinFloat64Vector3D.Create(ScalarI, ScalarJ, ScalarK);
    }

    /// <summary>Decompose a quaternion into scalar and vector.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (double scalar, LinFloat64Vector3D vector) GetScalarVector()
    {
        return (Scalar, LinFloat64Vector3D.Create(ScalarI, ScalarJ, ScalarK));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double L2Norm()
    {
        return L2NormSquared().Sqrt();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double NormInverse()
    {
        return L2NormSquared().Sqrt().Inverse();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double L2NormSquared()
    {
        return ScalarI.Square() +
               ScalarJ.Square() +
               ScalarK.Square() +
               Scalar.Square();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double NormSquaredInverse()
    {
        return L2NormSquared().Inverse();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Bivector3D GetBivector()
    {
        return LinFloat64Bivector3D.Create(Scalar12, Scalar13, Scalar23);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (LinFloat64Scalar3D, LinFloat64Bivector3D) GetScalarAndBivector()
    {
        return (
            LinFloat64Scalar3D.Create(Scalar),
            LinFloat64Bivector3D.Create(Scalar12, Scalar13, Scalar23)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Multivector3D ToMultivector3D()
    {
        return LinFloat64Multivector3D.Create(
            LinFloat64Scalar3D.Create(Scalar),
            LinFloat64Vector3D.Zero,
            LinFloat64Bivector3D.Create(Scalar12, Scalar13, Scalar23),
            LinFloat64Trivector3D.Zero
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double ESp(LinFloat64Quaternion q2)
    {
        return ScalarI * q2.ScalarI +
               ScalarJ * q2.ScalarJ +
               ScalarK * q2.ScalarK +
               Scalar * q2.Scalar;
    }


    /// <summary>
    /// Quaternion product
    /// </summary>
    /// <param name="q2"></param>
    /// <returns></returns>
    public LinFloat64Quaternion Times(LinFloat64Quaternion q2)
    {
        // cross(av, bv)
        var cx = ScalarJ * q2.ScalarK - ScalarK * q2.ScalarJ;
        var cy = ScalarK * q2.ScalarI - ScalarI * q2.ScalarK;
        var cz = ScalarI * q2.ScalarJ - ScalarJ * q2.ScalarI;

        var dot =
            ScalarI * q2.ScalarI +
            ScalarJ * q2.ScalarJ +
            ScalarK * q2.ScalarK;

        return new LinFloat64Quaternion(
            Scalar * q2.Scalar - dot, 
            ScalarI * q2.Scalar + q2.ScalarI * Scalar + cx, 
            ScalarJ * q2.Scalar + q2.ScalarJ * Scalar + cy, 
            ScalarK * q2.Scalar + q2.ScalarK * Scalar + cz
        );
    }

    /// <summary>
    /// Quaternion division
    /// </summary>
    /// <param name="q2"></param>
    /// <returns></returns>
    public LinFloat64Quaternion Divide(LinFloat64Quaternion q2)
    {
        //-------------------------------------
        // Inverse part.
        var invNorm = q2.NormInverse();

        var q2X = -q2.ScalarI * invNorm;
        var q2Y = -q2.ScalarJ * invNorm;
        var q2Z = -q2.ScalarK * invNorm;
        var q2W = q2.Scalar * invNorm;

        //-------------------------------------
        // Multiply part.

        // cross(av, bv)
        var cx = ScalarJ * q2Z - ScalarK * q2Y;
        var cy = ScalarK * q2X - ScalarI * q2Z;
        var cz = ScalarI * q2Y - ScalarJ * q2X;

        var dot = ScalarI * q2X + ScalarJ * q2Y + ScalarK * q2Z;

        return new LinFloat64Quaternion(
            Scalar * q2W - dot, 
            ScalarI * q2W + q2X * Scalar + cx, 
            ScalarJ * q2W + q2Y * Scalar + cy, 
            ScalarK * q2W + q2Z * Scalar + cz
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Quaternion Conjugate()
    {
        return new LinFloat64Quaternion(Scalar, -ScalarI, -ScalarJ, -ScalarK);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Quaternion Reverse()
    {
        return new LinFloat64Quaternion(Scalar, -ScalarI, -ScalarJ, -ScalarK);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Quaternion Inverse()
    {
        //  -1   (       a              -v       )
        // q   = ( -------------   ------------- )
        //       (  a^2 + |v|^2  ,  a^2 + |v|^2  )
        var invNormSquared = NormSquaredInverse();

        return invNormSquared.IsZero() 
            ? throw new DivideByZeroException() 
            : new LinFloat64Quaternion(Scalar * invNormSquared, -ScalarI * invNormSquared, -ScalarJ * invNormSquared, -ScalarK * invNormSquared);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Quaternion Normalize()
    {
        var invNorm = NormInverse();

        return new LinFloat64Quaternion(Scalar * invNorm, ScalarI * invNorm, ScalarJ * invNorm, ScalarK * invNorm);
    }

    public LinFloat64Quaternion Lerp(LinFloat64Quaternion q2, double t)
    {
        var t1 = 1d - t;

        var dot =
            ScalarI * q2.ScalarI +
            ScalarJ * q2.ScalarJ +
            ScalarK * q2.ScalarK +
            Scalar * q2.Scalar;

        var r =
            dot >= 0d
                ? new LinFloat64Quaternion(t1 * Scalar + t * q2.Scalar, t1 * ScalarI + t * q2.ScalarI, t1 * ScalarJ + t * q2.ScalarJ, t1 * ScalarK + t * q2.ScalarK) :
                new LinFloat64Quaternion(t1 * Scalar - t * q2.Scalar, t1 * ScalarI - t * q2.ScalarI, t1 * ScalarJ - t * q2.ScalarJ, t1 * ScalarK - t * q2.ScalarK);

        // Normalize it.
        return r.Normalize();
    }

    /// <summary>
    /// Performs a Spherical Linear Interpolation between this quaternion and another.
    /// Mathematically robust against division-by-zero on small angles and ensures the shortest rotation path.
    /// </summary>
    public LinFloat64Quaternion Slerp(LinFloat64Quaternion q2, double t, double tolerance = Float64Utils.DefaultTolerance)
    {
        // Compute the cosine of the angle between the two vectors (dot product).
        var cosTheta =
            ScalarI * q2.ScalarI +
            ScalarJ * q2.ScalarJ +
            ScalarK * q2.ScalarK +
            Scalar * q2.Scalar;

        // If the dot product is negative, the quaternions have opposite handedness.
        // Slerp won't take the shorter path automatically. Fix by reversing q2.
        var sign = 1.0d;
        if (cosTheta < 0.0d)
        {
            sign = -1.0d;
            cosTheta = -cosTheta;
        }

        // If the inputs are too close for comfort, linearly interpolate and normalize the result (NLerp).
        // This avoids taking the ArcCos of a value extremely close to 1, which causes numerical instability.
        if (cosTheta > 1.0d - tolerance)
        {
            var s = 1.0d - t;
            var tSign = t * sign;

            var w = s * Scalar + tSign * q2.Scalar;
            var x = s * ScalarI + tSign * q2.ScalarI;
            var y = s * ScalarJ + tSign * q2.ScalarJ;
            var z = s * ScalarK + tSign * q2.ScalarK;

            // Normalize
            var invNorm = 1.0d / Math.Sqrt(x * x + y * y + z * z + w * w);

            return new LinFloat64Quaternion(w * invNorm, x * invNorm, y * invNorm, z * invNorm);
        }

        // Robustness: Clamp to stay strictly within the domain of Math.Acos()
        cosTheta = Math.Clamp(cosTheta, -1.0d, 1.0d);
        var theta = Math.Acos(cosTheta);

        // thetaP = angle between this quaternion and the resulting interpolated quaternion
        var thetaP = theta * t;
        var cosThetaP = Math.Cos(thetaP);
        var sinThetaP = Math.Sin(thetaP);

        // Make { this, qPerp } an orthogonal basis in the quaternion vector space
        var qPerpW = sign * q2.Scalar - Scalar * cosTheta;
        var qPerpX = sign * q2.ScalarI - ScalarI * cosTheta;
        var qPerpY = sign * q2.ScalarJ - ScalarJ * cosTheta;
        var qPerpZ = sign * q2.ScalarK - ScalarK * cosTheta;

        var qPerpInvLength = 1.0d / Math.Sqrt(qPerpX * qPerpX + qPerpY * qPerpY + qPerpZ * qPerpZ + qPerpW * qPerpW);

        // Final result: Combine the parallel and perpendicular components
        return new LinFloat64Quaternion(
            Scalar * cosThetaP + qPerpW * qPerpInvLength * sinThetaP,
            ScalarI * cosThetaP + qPerpX * qPerpInvLength * sinThetaP,
            ScalarJ * cosThetaP + qPerpY * qPerpInvLength * sinThetaP,
            ScalarK * cosThetaP + qPerpZ * qPerpInvLength * sinThetaP
        );
    }


    /// <summary>
    /// Concatenates rotation. Mathematically, applying q1 then q2 is equivalent to q2 * q1.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Quaternion Concatenate(LinFloat64Quaternion q2)
        => q2 * this;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Quaternion Concatenate(LinFloat64Quaternion q2, LinFloat64Quaternion quaternion3)
        => quaternion3 * (q2 * this);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Quaternion Concatenate(params LinFloat64Quaternion[] quaternionList)
    {
        var result = this;
        // Iterate sequentially; standard arrays are fast, but avoids LINQ overhead
        for (var i = 0; i < quaternionList.Length; i++)
        {
            result = quaternionList[i] * result;
        }
        return result;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64PolarAngle GetHalfAngleCosSin(bool assumeNormalized = false)
    {
        var scalar = assumeNormalized
            ? Scalar
            : Scalar / L2Norm();

        var cosHalfAngle = scalar;
        var sinHalfAngle = (1d - cosHalfAngle.Square()).Sqrt();

        return LinFloat64PolarAngle.FromCosSin(cosHalfAngle, sinHalfAngle);
    }

    public (LinFloat64PolarAngle, LinFloat64Bivector3D) GetAngleAndBivector(bool assumeNormalized = false)
    {
        var quaternion = assumeNormalized
            ? this
            : Normalize();

        var (scalar, bivector) =
            quaternion.GetScalarAndBivector();

        var cosHalfAngle = scalar.Scalar;
        var sinHalfAngle = (1 - cosHalfAngle.Square()).Clamp(0, 1).Sqrt();

        var angle = scalar.Scalar.CosToDoublePolarAngle();

        return (
            angle,
            bivector / sinHalfAngle
        );
    }

    public (LinFloat64PolarAngle, LinFloat64Vector3D) GetAngleAndNormal(bool assumeNormalized = false)
    {
        var quaternion = assumeNormalized
            ? this
            : Normalize();

        var (scalar, bivector) =
            quaternion.GetScalarAndBivector();

        var angle = scalar.Scalar.CosToDoublePolarAngle();

        var normal =
            bivector.DirectionToUnitNormal3D(LinFloat64Vector3D.UnitSymmetric);

        return (angle, normal);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D ToRotationVector(bool assumeNormalized = false)
    {
        var (angle, normal) = GetAngleAndNormal(assumeNormalized);

        var length =
            angle.RadiansValue / Math.Tau;

        return normal.SetLength(length);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SquareMatrix3 ToSquareMatrix3()
    {
        var normSquared = L2NormSquared();

        if (normSquared.IsNearZero())
            throw new InvalidOperationException();

        var s = 2d / normSquared;

        return new SquareMatrix3
        {
            Scalar00 = 1d - s * (ScalarJ * ScalarJ + ScalarK * ScalarK),
            Scalar10 = s * (ScalarI * ScalarJ - Scalar * ScalarK),
            Scalar20 = s * (ScalarI * ScalarK + Scalar * ScalarJ),

            Scalar01 = s * (ScalarI * ScalarJ + Scalar * ScalarK),
            Scalar11 = 1d - s * (ScalarI * ScalarI + ScalarK * ScalarK),
            Scalar21 = s * (ScalarJ * ScalarK - Scalar * ScalarI),

            Scalar02 = s * (ScalarI * ScalarK - Scalar * ScalarJ),
            Scalar12 = s * (ScalarJ * ScalarK + Scalar * ScalarI),
            Scalar22 = 1d - s * (ScalarI * ScalarI + ScalarJ * ScalarJ)
        };
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SquareMatrix4 ToSquareMatrix4()
    {
        var normSquared = L2NormSquared();

        if (normSquared.IsNearZero())
            throw new InvalidOperationException();

        var s = 2d / normSquared;

        return new SquareMatrix4
        {
            Scalar00 = 1d - s * (ScalarJ * ScalarJ + ScalarK * ScalarK),
            Scalar10 = s * (ScalarI * ScalarJ - Scalar * ScalarK),
            Scalar20 = s * (ScalarI * ScalarK + Scalar * ScalarJ),

            Scalar01 = s * (ScalarI * ScalarJ + Scalar * ScalarK),
            Scalar11 = 1d - s * (ScalarI * ScalarI + ScalarK * ScalarK),
            Scalar21 = s * (ScalarJ * ScalarK - Scalar * ScalarI),

            Scalar02 = s * (ScalarI * ScalarK - Scalar * ScalarJ),
            Scalar12 = s * (ScalarJ * ScalarK + Scalar * ScalarI),
            Scalar22 = 1d - s * (ScalarI * ScalarI + ScalarJ * ScalarJ),

            Scalar33 = 1d
        };
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Triplet<LinFloat64Vector3D> RotateBasisVectors()
    {
        var normSquared = L2NormSquared();

        if (normSquared.IsNearZero())
            throw new InvalidOperationException();

        var s = 2d / normSquared;

        var v1 = LinFloat64Vector3D.Create(
            1d - s * (ScalarJ * ScalarJ + ScalarK * ScalarK),
            s * (ScalarI * ScalarJ - Scalar * ScalarK),
            s * (ScalarI * ScalarK + Scalar * ScalarJ)
        );

        var v2 = LinFloat64Vector3D.Create(
            s * (ScalarI * ScalarJ + Scalar * ScalarK),
            1d - s * (ScalarI * ScalarI + ScalarK * ScalarK),
            s * (ScalarJ * ScalarK - Scalar * ScalarI)
        );

        var v3 = LinFloat64Vector3D.Create(
            s * (ScalarI * ScalarK - Scalar * ScalarJ),
            s * (ScalarJ * ScalarK + Scalar * ScalarI),
            1d - s * (ScalarI * ScalarI + ScalarJ * ScalarJ)
        );

        return new Triplet<LinFloat64Vector3D>(v1, v2, v3);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D RotateVector(double x, double y, double z)
    {
        return RotateVector(
            LinFloat64Vector3D.Create(x, y, z)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D RotateVector(LinBasisVector axis)
    {
        return ToSquareMatrix3() * axis.ToLinVector3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D RotateVector(ILinFloat64Vector3D vector)
    {
        return ToSquareMatrix3() * vector;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Pair<LinFloat64Vector3D> RotateVectors(LinBasisVector axis1, LinBasisVector axis2)
    {
        var rotationMatrix =
            ToSquareMatrix3();

        return new Pair<LinFloat64Vector3D>(
            rotationMatrix * axis1.ToLinVector3D(),
            rotationMatrix * axis2.ToLinVector3D()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Pair<LinFloat64Vector3D> RotateVectors(LinBasisVectorPair3D axisPair)
    {
        var rotationMatrix =
            ToSquareMatrix3();

        return new Pair<LinFloat64Vector3D>(
            rotationMatrix * axisPair.Item1.ToLinVector3D(),
            rotationMatrix * axisPair.Item2.ToLinVector3D()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Pair<LinFloat64Vector3D> RotateVectors(ILinFloat64Vector3D vector1, ILinFloat64Vector3D vector2)
    {
        var rotationMatrix =
            ToSquareMatrix3();

        return new Pair<LinFloat64Vector3D>(
            rotationMatrix * vector1,
            rotationMatrix * vector2
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Triplet<LinFloat64Vector3D> RotateVectors(ILinFloat64Vector3D vector1, ILinFloat64Vector3D vector2, ILinFloat64Vector3D vector3)
    {
        var rotationMatrix =
            ToSquareMatrix3();

        return new Triplet<LinFloat64Vector3D>(
            rotationMatrix * vector1,
            rotationMatrix * vector2,
            rotationMatrix * vector3
        );
    }

    /// <summary>
    /// Transforms a span of vectors with zero heap allocation. 
    /// Essential for particle systems and mesh deformations.
    /// </summary>
    public void RotateVectors(ReadOnlySpan<LinFloat64Vector3D> input, Span<LinFloat64Vector3D> output)
    {
        if (input.Length != output.Length)
            throw new ArgumentException("Input and output spans must have the same length.");

        var rotationMatrix = ToSquareMatrix3();

        for (var i = 0; i < input.Length; i++)
        {
            output[i] = rotationMatrix * input[i];
        }
    }

    /// <summary>
    /// Rotates an array of vectors. Retained for API compatibility but internally optimized.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector3D> RotateVectors(params LinFloat64Vector3D[] vectorArray)
    {
        var result = new LinFloat64Vector3D[vectorArray.Length];
        RotateVectors(vectorArray.AsSpan(), result.AsSpan());
        return result;
    }

    /// <summary>
    /// Rotates a batch of vectors. (Note: Allocates memory per yield/LINQ).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IEnumerable<LinFloat64Vector3D> RotateVectors(IEnumerable<LinFloat64Vector3D> vectorList)
    {
        var rotationMatrix = ToSquareMatrix3();
        foreach (var vector in vectorList)
            yield return rotationMatrix * vector;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Quaternion ToSystemNumericsQuaternion()
    {
        return new Quaternion(
            -(float)ScalarI,
            -(float)ScalarJ,
            -(float)ScalarK,
            (float)Scalar
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IEnumerator<Float64Scalar> GetEnumerator()
    {
        yield return Scalar;
        yield return Scalar1;
        yield return Scalar2;
        yield return Scalar12;
        yield return Scalar3;
        yield return Scalar13;
        yield return Scalar23;
        yield return Scalar123;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override string ToString()
    {
        return $"'{Scalar:G}'<> + '{ScalarK:G}'<1,2> + '{ScalarI:G}'<2,3> + '{ScalarJ:G}'<3,1>";
    }
}