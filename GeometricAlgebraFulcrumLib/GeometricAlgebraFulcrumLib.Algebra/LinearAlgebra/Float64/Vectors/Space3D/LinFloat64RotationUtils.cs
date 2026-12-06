using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Basis;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D
{
    public static class LinFloat64RotationUtils
    {
        
        /// <summary>
        /// Create a rotation quaternion given an axis and angle of rotation
        /// </summary>
        /// <param name="axis"></param>
        /// <param name="angle"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64Quaternion RotationAxisAngleToQuaternion(this ILinFloat64Vector3D axis, ILinFloat64Angle angle)
        {
            return LinFloat64Quaternion.CreateFromAxisAngle(axis, angle);
        }


        /// <summary>
        /// Create a rotation quaternion given a vector of rotation.
        /// The length of the vector encodes the angle of rotation as (length * 2 PI).
        /// The normalized vector direction encodes the axis of rotation.
        /// </summary>
        /// <param name="vector"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64Quaternion RotationVectorToQuaternion(this ILinFloat64Vector3D vector)
        {
            var (length, unitVector) =
                vector.ToLengthAndUnitDirection();

            return LinFloat64Quaternion.CreateFromAxisAngle(
                unitVector,
                (length * Math.Tau).RadiansToPolarAngle()
            );
        }


        /// <summary>
        /// Create a rotation quaternion given a rotation matrix.
        /// TODO: Validate this
        /// </summary>
        /// <param name="matrix">The rotation matrix.</param>
        /// <returns>The newly created quaternion.</returns>
        public static LinFloat64Quaternion RotationMatrixToQuaternion(this Matrix4x4 matrix)
        {
            var trace = matrix.M11 + matrix.M22 + matrix.M33;

            if (trace > 0.0)
            {
                var s = Math.Sqrt(trace + 1d);
                var invS = 0.5d / s;

                return LinFloat64Quaternion.Create(
                    s * 0.5f, 
                    (matrix.M23 - matrix.M32) * invS, 
                    (matrix.M31 - matrix.M13) * invS, 
                    (matrix.M12 - matrix.M21) * invS
                );
            }

            if (matrix.M11 >= matrix.M22 && matrix.M11 >= matrix.M33)
            {
                var s = Math.Sqrt(1d + matrix.M11 - matrix.M22 - matrix.M33);
                var invS = 0.5d / s;

                return LinFloat64Quaternion.Create(
                    (matrix.M23 - matrix.M32) * invS, 
                    0.5d * s, 
                    (matrix.M12 + matrix.M21) * invS, 
                    (matrix.M13 + matrix.M31) * invS
                );
            }

            if (matrix.M22 > matrix.M33)
            {
                var s = Math.Sqrt(1d + matrix.M22 - matrix.M11 - matrix.M33);
                var invS = 0.5d / s;

                return LinFloat64Quaternion.Create(
                    (matrix.M31 - matrix.M13) * invS, 
                    (matrix.M21 + matrix.M12) * invS, 
                    0.5d * s, 
                    (matrix.M32 + matrix.M23) * invS
                );
            }
            else
            {
                var s = Math.Sqrt(1d + matrix.M33 - matrix.M11 - matrix.M22);
                var invS = 0.5d / s;

                return LinFloat64Quaternion.Create(
                    (matrix.M12 - matrix.M21) * invS, 
                    (matrix.M31 + matrix.M13) * invS, 
                    (matrix.M32 + matrix.M23) * invS, 
                    0.5d * s
                );
            }
        }


        /// <summary>
        /// Create a rotation quaternion given yaw, pitch, and roll.
        /// https://en.wikipedia.org/wiki/Aircraft_principal_axes
        /// TODO: Validate this
        /// </summary>
        /// <param name="yaw">The yaw angle, in radians, around the Y axis.</param>
        /// <param name="pitch">The pitch angle, in radians, around the X axis.</param>
        /// <param name="roll">The roll angle, in radians, around the Z axis.</param>
        /// <returns>The resulting quaternion.</returns>
        public static LinFloat64Quaternion YawPitchRollToQuaternion(this double yaw, double pitch, double roll)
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

            return LinFloat64Quaternion.Create(
                cy * cp * cr + sy * sp * sr, 
                cy * sp * cr + sy * cp * sr, 
                sy * cp * cr - cy * sp * sr, 
                cy * cp * sr - sy * sp * cr
            );
        }
        

        public static LinFloat64Vector3D VectorToVectorRotationVector(this ILinFloat64Vector3D srcVector, ILinFloat64Vector3D dstVector)
        {
            var (u, a) =
                srcVector.VectorToVectorRotationAxisAngle(dstVector);

            return u.VectorTimes(a.RadiansValue / Math.Tau);
        }


        public static (LinFloat64Vector3D, LinFloat64PolarAngle) VectorToVectorRotationAxisAngle(this ILinFloat64Vector3D srcVector, ILinFloat64Vector3D dstVector)
        {
            Debug.Assert(
                (srcVector.L2NormSquared() - 1).IsNearZero() &&
                (dstVector.L2NormSquared() - 1).IsNearZero()
            );

            var angleCos = srcVector.VectorDot(dstVector).Clamp(-1, 1);

            // The case where the two vectors are almost identical
            if ((angleCos - 1d).IsNearZero())
                return (
                    srcVector.GetUnitNormal(),
                    LinFloat64PolarAngle.Angle0
                );

            // The case where the two vectors are almost opposite
            if ((angleCos + 1d).IsNearZero())
                return (
                    srcVector.GetUnitNormal(),
                    LinFloat64PolarAngle.Angle180
                );

            Debug.Assert(angleCos.Abs() < 1);

            // The general case
            return (
                srcVector.VectorUnitCross(dstVector),
                angleCos.CosToPolarAngle()
            );
        }
        
        /// <summary>
        /// Create a rotation axis and angle given a vector and its rotated version.
        /// The returned axis is parallel to the given axis of rotation
        /// </summary>
        /// <param name="srcVector"></param>
        /// <param name="dstVector"></param>
        /// <param name="rotationAxis"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public static (LinFloat64Vector3D, ILinFloat64Angle) VectorToVectorRotationAxisAngle(this ILinFloat64Vector3D srcVector, LinBasisVector dstVector, LinBasisVector rotationAxis)
        {
            return srcVector.VectorToVectorRotationAxisAngle(
                dstVector.ToLinVector3D(),
                rotationAxis.ToLinVector3D()
            );
        }

        /// <summary>
        /// Create a rotation axis and angle given a vector and its rotated version.
        /// The returned axis is parallel to the given axis of rotation
        /// </summary>
        /// <param name="srcVector"></param>
        /// <param name="dstVector"></param>
        /// <param name="rotationAxis"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public static (LinFloat64Vector3D, ILinFloat64Angle) VectorToVectorRotationAxisAngle(this ILinFloat64Vector3D srcVector, ILinFloat64Vector3D dstVector, ILinFloat64Vector3D rotationAxis)
        {
            if (rotationAxis.IsNearZero())
                return VectorToVectorRotationAxisAngle(srcVector, dstVector);

            var cosAngle1 = srcVector.GetAngleCos(rotationAxis);
            var cosAngle2 = dstVector.GetAngleCos(rotationAxis);

            if (!cosAngle1.IsNearEqual(cosAngle2))
                throw new InvalidOperationException();

            var cosAngle12 = srcVector.GetAngleCos(dstVector);

            if (cosAngle1.IsNearOne() || cosAngle2.IsNearOne() || cosAngle12.IsNearOne())
                return (
                    rotationAxis.ToUnitLinVector3D(),
                    LinFloat64PolarAngle.Angle0
                );

            var v1 = srcVector.RejectOnVector(rotationAxis).ToUnitLinVector3D();
            var v2 = dstVector.RejectOnVector(rotationAxis).ToUnitLinVector3D();
            
            var (axis, angle) = v1.VectorToVectorRotationAxisAngle(v2);

            if (axis.IsNearOppositeTo(rotationAxis))
                return (
                    axis.VectorNegative(), 
                    angle.NegativeAngle()
                );

            return (axis, angle);
        }
        

        /// <summary>
        /// https://stackoverflow.com/questions/1171849/finding-quaternion-representing-the-rotation-from-one-vector-to-another
        /// https://math.stackexchange.com/questions/4520571/how-to-get-a-rotation-quaternion-from-two-vectors
        /// https://math.stackexchange.com/questions/180418/calculate-rotation-matrix-to-align-vector-a-to-vector-b-in-3d
        /// </summary>
        /// <param name="srcVector"></param>
        /// <param name="dstVector"></param>
        /// <param name="tolerance"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64Quaternion VectorToVectorRotationQuaternion(this ILinFloat64Vector3D srcVector, ILinFloat64Vector3D dstVector, double tolerance = Float64Utils.DefaultTolerance)
        {
            var angleCos = srcVector.GetAngleCos(dstVector);

            if (angleCos.IsNearOne(tolerance))
                return LinFloat64Quaternion.Identity;

            if (angleCos.IsNearMinusOne(tolerance))
                return LinFloat64Quaternion.CreateFromAxisAngle(
                    srcVector.GetUnitNormal(),
                    LinFloat64PolarAngle.Angle0
                );

            return LinFloat64Quaternion.CreateFromAxisAngle(
                srcVector.VectorUnitCross(dstVector),
                angleCos.CosToPolarAngle()
            );

            //var (u, a) =
            //    srcVector.CreateVectorToVectorRotationAxisAngle(dstVector);

            //return u.CreateQuaternion(a);
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64Quaternion VectorToVectorRotationQuaternion(this ILinFloat64Vector3D srcVector, LinBasisVector dstVector, LinBasisVector rotationAxis)
        {
            var (u, a) =
                srcVector.VectorToVectorRotationAxisAngle(dstVector, rotationAxis);

            return u.RotationAxisAngleToQuaternion(a);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64Quaternion VectorToVectorRotationQuaternion(this ILinFloat64Vector3D srcVector, ILinFloat64Vector3D dstVector, ILinFloat64Vector3D rotationAxis)
        {
            var (u, a) =
                srcVector.VectorToVectorRotationAxisAngle(dstVector, rotationAxis);

            return u.RotationAxisAngleToQuaternion(a);
        }

        public static (LinBasisVector, LinFloat64Quaternion) NearestBasisToVectorRotationQuaternion(this ILinFloat64Vector3D dstVector)
        {
            Debug.Assert(
                (dstVector.L2NormSquared() - 1).IsNearZero()
            );

            var axis = dstVector.SelectNearestBasisVector();

            var x = 0d;
            var y = 0d;
            var z = 0d;
            var w = 0d;

            if (axis == LinBasisVector.Px)
            {
                var v1 = 1d + dstVector.X;
                var v2 = 1d / Math.Sqrt(2d * v1);

                y = -dstVector.Z * v2;
                z = dstVector.Y * v2;
                w = v1 * v2;
            }

            if (axis == LinBasisVector.Nx)
            {
                var v1 = 1d - dstVector.X;
                var v2 = 1d / Math.Sqrt(2d * v1);

                y = dstVector.Z * v2;
                z = -dstVector.Y * v2;
                w = v1 * v2;
            }

            if (axis == LinBasisVector.Py)
            {
                var v1 = 1d + dstVector.Y;
                var v2 = 1d / Math.Sqrt(2d * v1);

                x = dstVector.Z * v2;
                z = -dstVector.X * v2;
                w = v1 * v2;
            }

            if (axis == LinBasisVector.Ny)
            {
                var v1 = 1d - dstVector.Y;
                var v2 = 1d / Math.Sqrt(2d * v1);

                x = -dstVector.Z * v2;
                z = dstVector.X * v2;
                w = v1 * v2;
            }

            if (axis == LinBasisVector.Pz)
            {
                var v1 = 1d + dstVector.Z;
                var v2 = 1d / Math.Sqrt(2d * v1);

                x = -dstVector.Y * v2;
                y = dstVector.X * v2;
                w = v1 * v2;
            }

            if (axis == LinBasisVector.Nz)
            {
                var v1 = 1d - dstVector.Z;
                var v2 = 1d / Math.Sqrt(2d * v1);

                x = dstVector.Y * v2;
                y = -dstVector.X * v2;
                w = v1 * v2;
            }

            var quaternion = LinFloat64Quaternion.Create(w, x, y, z);

            return (axis, quaternion);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64Quaternion VectorToVectorRotationQuaternion(this ILinFloat64Vector3D srcVector, LinBasisVector dstVector)
        {
            return dstVector.VectorToVectorRotationQuaternion(srcVector);
        }

        

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64Vector3D RotateVectorUsingAxisAngle(this ILinFloat64Vector3D vector, ILinFloat64Vector3D axis, ILinFloat64Angle angle)
        {
            var quaternion = LinFloat64Quaternion.CreateFromAxisAngle(axis, angle);

            return quaternion.RotateVector(vector);
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64Vector3D RotateVectorUsingVector(this ILinFloat64Vector3D vector, ILinFloat64Vector3D rotationVector)
        {
            return rotationVector
                .RotationVectorToQuaternion()
                .RotateVector(vector);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64Vector3D RotateVectorUsingQuaternion(this ILinFloat64Vector3D vector, Quaternion quaternion)
        {
            return quaternion.ToQuaternion().RotateVector(vector);
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64Vector3D RotateVectorUsingQuaternion(this ILinFloat64Vector3D vector, LinFloat64Quaternion quaternion)
        {
            return quaternion.RotateVector(vector);
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64Vector3D RotateVector(this Quaternion quaternion, LinBasisVector vector)
        {
            return quaternion.ToQuaternion().RotateVector(vector);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64Vector3D RotateVector(this Quaternion quaternion, double x, double y, double z)
        {
            return quaternion.ToQuaternion().RotateVector(
                LinFloat64Vector3D.Create(x, y, z)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64Vector3D RotateVector(this Quaternion quaternion, ILinFloat64Vector3D vector)
        {
            return quaternion.ToQuaternion().RotateVector(vector);
        }


        /// <summary>
        /// Spherical Linear Interpolation of two normalized quaternions.
        /// See https://en.wikipedia.org/wiki/Slerp for details
        /// </summary>
        /// <param name="v1"></param>
        /// <param name="v2"></param>
        /// <param name="t"></param>
        /// <returns></returns>
        public static LinFloat64Quaternion Slerp(this double t, LinFloat64Quaternion v1, LinFloat64Quaternion v2, double tolerance = Float64Utils.DefaultTolerance)
        {
            return v1.Slerp(v2, t, tolerance);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IEnumerable<LinFloat64Quaternion> Slerp(this IEnumerable<double> tList, LinFloat64Quaternion v1, LinFloat64Quaternion v2)
        {
            return tList.Select(t => t.Slerp(v1, v2));
        }

    }
}
