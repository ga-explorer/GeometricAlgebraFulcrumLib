using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu
{
    /// <summary>Represents a vector that is used to encode three-dimensional physical rotations.</summary>
    /// <remarks>The <see cref="GpuQuaternion" /> structure is used to efficiently rotate an object about the (x,y,z) vector by the angle theta, where:
    /// <c>w = cos(theta/2)</c></remarks>
    [StructLayout(LayoutKind.Sequential, Pack = 16, Size = 16)]
    public readonly struct GpuQuaternion : 
        IEquatable<GpuQuaternion>, 
        IFormattable
    {
        internal const int Alignment = 16;
        internal const int ElementCount = 4;

        /// <summary>Gets a quaternion where all bits are set to <c>1</c>.</summary>
        /// <value>A quaternion where all bits are set to <c>1</c>.</value>
        public static GpuQuaternion AllBitsSet
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuQuaternion(GpuFloat32.AllBitsSet());
        }

        /// <summary>Gets a quaternion whose elements are equal to <see cref="float.E" />.</summary>
        public static GpuQuaternion E
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuQuaternion(float.E);
        }

        /// <summary>Gets a quaternion whose elements are equal to <see cref="float.Epsilon" />.</summary>
        public static GpuQuaternion Epsilon
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuQuaternion(float.Epsilon);
        }

        /// <summary>Gets a quaternion whose elements are equal to <see cref="float.NaN" />.</summary>
        public static GpuQuaternion NaN
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuQuaternion(float.NaN);
        }

        /// <summary>Gets a quaternion whose elements are equal to <see cref="float.NegativeInfinity" />.</summary>
        public static GpuQuaternion NegativeInfinity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuQuaternion(float.NegativeInfinity);
        }

        /// <summary>Gets a quaternion whose elements are equal to <see cref="float.NegativeZero" />.</summary>
        public static GpuQuaternion NegativeZero
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuQuaternion(float.NegativeZero);
        }

        /// <summary>Gets a quaternion whose elements are equal to one.</summary>
        public static GpuQuaternion One
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuQuaternion(1f);
        }

        /// <summary>Gets a quaternion that represents no rotation.</summary>
        /// <value>A quaternion whose values are <c>(0, 0, 0, 1)</c>.</value>
        public static GpuQuaternion Identity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuQuaternion(0.0f, 0.0f, 0.0f, 1.0f);
        }

        /// <summary>Gets a quaternion whose elements are equal to <see cref="float.Pi" />.</summary>
        public static GpuQuaternion Pi
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuQuaternion(float.Pi);
        }

        /// <summary>Gets a quaternion whose elements are equal to <see cref="float.PositiveInfinity" />.</summary>
        public static GpuQuaternion PositiveInfinity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuQuaternion(float.PositiveInfinity);
        }

        /// <summary>Gets a quaternion whose elements are equal to <see cref="float.Tau" />.</summary>
        public static GpuQuaternion Tau
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuQuaternion(float.Tau);
        }

        /// <summary>Gets the quaternion (1,0,0,0).</summary>
        public static GpuQuaternion UnitX
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuQuaternion(1.0f, 0.0f, 0.0f, 0.0f);
        }

        /// <summary>Gets the quaternion (0,1,0,0).</summary>
        public static GpuQuaternion UnitY
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuQuaternion(0.0f, 1.0f, 0.0f, 0.0f);
        }

        /// <summary>Gets the quaternion (0,0,1,0).</summary>
        public static GpuQuaternion UnitZ
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuQuaternion(0.0f, 0.0f, 1.0f, 0.0f);
        }

        /// <summary>Gets the quaternion (0,0,0,1).</summary>
        public static GpuQuaternion UnitW
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuQuaternion(0.0f, 0.0f, 0.0f, 1.0f);
        }

        /// <summary>Gets a quaternion whose elements are equal to zero.</summary>
        public static GpuQuaternion Zero
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => default;
        }

        /// <summary>Creates a new <see cref="GpuQuaternion" /> whose four elements have the same value.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Create(float value) => new GpuQuaternion(value);

        /// <summary>Creates a <see cref="GpuQuaternion" /> from the specified components.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Create(float x, float y, float z, float w) => new GpuQuaternion(x, y, z, w);

        /// <summary>Creates a <see cref="GpuQuaternion" /> from the specified vector and rotation parts.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Create(GpuFloat32Vector3 vectorPart, float scalarPart) => new GpuQuaternion(vectorPart, scalarPart);

        /// <summary>Constructs a quaternion from the given <see cref="ReadOnlySpan{Single}" />. The span must contain at least 4 elements.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Create(ReadOnlySpan<float> values) => new GpuQuaternion(values);

        /// <summary>Creates a quaternion with <see cref="X" /> initialized to the specified value and the remaining elements initialized to zero.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion CreateX(float x) => new GpuQuaternion(x, 0, 0, 0);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion CreateY(float y) => new GpuQuaternion(0, y, 0, 0);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion CreateZ(float z) => new GpuQuaternion(0, 0, z, 0);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion CreateW(float w) => new GpuQuaternion(0, 0, 0, w);
        
        /// <summary>Creates a quaternion representing the shortest rotation from one vector to another.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion FromToRotation(GpuFloat32Vector3 fromDirection, GpuFloat32Vector3 toDirection)
        {
            float norm = fromDirection.Length() * toDirection.Length();
            float dot = GpuFloat32Vector3.Dot(fromDirection, toDirection);
            float w = norm + dot;
    
            // Check if vectors are exactly opposite (180-degree rotation)
            if (w < norm * 1e-6f)
            {
                // Find an orthogonal axis to rotate around
                GpuFloat32Vector3 axis = float.Abs(fromDirection.X) > float.Abs(fromDirection.Z) 
                    ? new GpuFloat32Vector3(-fromDirection.Y, fromDirection.X, 0.0f) 
                    : new GpuFloat32Vector3(0.0f, -fromDirection.Z, fromDirection.Y);
            
                return new GpuQuaternion(axis, 0.0f).NormalizeSafe();
            }
    
            GpuFloat32Vector3 cross = GpuFloat32Vector3.Cross(fromDirection, toDirection);
            return new GpuQuaternion(cross.X, cross.Y, cross.Z, w).NormalizeSafe();
        }
        
        /// <summary>Creates a quaternion from a unit vector and an angle to rotate around the vector.</summary>
        /// <remarks><paramref name="axis" /> vector must be normalized before calling this method or the resulting <see cref="GpuQuaternion" /> will be incorrect.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion CreateFromAxisAngle(GpuFloat32Vector3 axis, float angle)
        {
            (float s, float c) = float.SinCos(angle * 0.5f);
            return new GpuQuaternion(axis.X * s, axis.Y * s, axis.Z * s, c);
        }

        /// <summary>Creates a quaternion from the specified rotation matrix.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion CreateFromRotationMatrix(GpuMatrix4X4 matrix)
        {
            float trace = matrix.M11 + matrix.M22 + matrix.M33;

            if (trace > 0.0f)
            {
                float s = float.Sqrt(trace + 1.0f);
                float invS = 0.5f / s;
                return new GpuQuaternion(
                    (matrix.M23 - matrix.M32) * invS,
                    (matrix.M31 - matrix.M13) * invS,
                    (matrix.M12 - matrix.M21) * invS,
                    s * 0.5f
                );
            }
            else
            {
                if (matrix.M11 >= matrix.M22 & matrix.M11 >= matrix.M33)
                {
                    float s = float.Sqrt(1.0f + matrix.M11 - matrix.M22 - matrix.M33);
                    float invS = 0.5f / s;
                    return new GpuQuaternion(
                        0.5f * s,
                        (matrix.M12 + matrix.M21) * invS,
                        (matrix.M13 + matrix.M31) * invS,
                        (matrix.M23 - matrix.M32) * invS
                    );
                }
                else if (matrix.M22 > matrix.M33)
                {
                    float s = float.Sqrt(1.0f + matrix.M22 - matrix.M11 - matrix.M33);
                    float invS = 0.5f / s;
                    return new GpuQuaternion(
                        (matrix.M21 + matrix.M12) * invS,
                        0.5f * s,
                        (matrix.M23 + matrix.M32) * invS,
                        (matrix.M31 - matrix.M13) * invS
                    );
                }
                else
                {
                    float s = float.Sqrt(1.0f + matrix.M33 - matrix.M11 - matrix.M22);
                    float invS = 0.5f / s;
                    return new GpuQuaternion(
                        (matrix.M31 + matrix.M13) * invS,
                        (matrix.M32 + matrix.M23) * invS,
                        0.5f * s,
                        (matrix.M12 - matrix.M21) * invS
                    );
                }
            }
        }

        /// <summary>Creates a new quaternion from the given yaw, pitch, and roll.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion CreateFromYawPitchRoll(float yaw, float pitch, float roll)
        {
            (GpuFloat32Vector3 sin, GpuFloat32Vector3 cos) = GpuFloat32Vector3.SinCos(GpuFloat32Vector3.Create(roll, pitch, yaw) * 0.5f);

            (float sr, float cr) = (sin.X, cos.X);
            (float sp, float cp) = (sin.Y, cos.Y);
            (float sy, float cy) = (sin.Z, cos.Z);

            return new GpuQuaternion(
                cy * sp * cr + sy * cp * sr,
                sy * cp * cr - cy * sp * sr,
                cy * cp * sr - sy * sp * cr,
                cy * cp * cr + sy * sp * sr
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion operator +(GpuQuaternion value)
        {
            return new GpuQuaternion(value.X, value.Y, value.Z, value.W);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion operator -(GpuQuaternion value)
        {
            return new GpuQuaternion(-value.X, -value.Y, -value.Z, -value.W);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion operator +(GpuQuaternion left, GpuQuaternion right)
        {
            return new GpuQuaternion(
                left.X + right.X,
                left.Y + right.Y,
                left.Z + right.Z,
                left.W + right.W
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion operator -(GpuQuaternion left, GpuQuaternion right)
        {
            return new GpuQuaternion(
                left.X - right.X,
                left.Y - right.Y,
                left.Z - right.Z,
                left.W - right.W
            );
        }

        /// <summary>Returns the quaternion that results from multiplying two quaternions together.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion operator *(GpuQuaternion left, GpuQuaternion right)
        {
            // Quaternion Grassmann product: left * right
            return new GpuQuaternion(
                left.W * right.X + left.X * right.W + left.Y * right.Z - left.Z * right.Y,
                left.W * right.Y - left.X * right.Z + left.Y * right.W + left.Z * right.X,
                left.W * right.Z + left.X * right.Y - left.Y * right.X + left.Z * right.W,
                left.W * right.W - left.X * right.X - left.Y * right.Y - left.Z * right.Z
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion operator *(GpuQuaternion left, float right)
        {
            return new GpuQuaternion(
                left.X * right,
                left.Y * right,
                left.Z * right,
                left.W * right
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion operator *(float left, GpuQuaternion right)
        {
            return new GpuQuaternion(
                left * right.X,
                left * right.Y,
                left * right.Z,
                left * right.W
            );
        }

        /// <summary>Divides one quaternion by a second quaternion.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion operator /(GpuQuaternion left, GpuQuaternion right)
        {
            return left * Inverse(right);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion operator /(GpuQuaternion value1, float value2)
        {
            float value2Inv = 1f / value2;
            return new GpuQuaternion(
                value1.X * value2Inv,
                value1.Y * value2Inv,
                value1.Z * value2Inv,
                value1.W * value2Inv
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(GpuQuaternion left, GpuQuaternion right)
        {
            return left.X == right.X &
                   left.Y == right.Y &
                   left.Z == right.Z &
                   left.W == right.W;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(GpuQuaternion left, GpuQuaternion right)
        {
            return left.X != right.X |
                   left.Y != right.Y |
                   left.Z != right.Z |
                   left.W != right.W;
        }

        /// <summary>The X value of the vector component of the quaternion.</summary>
        public readonly float X;

        /// <summary>The Y value of the vector component of the quaternion.</summary>
        public readonly float Y;

        /// <summary>The Z value of the vector component of the quaternion.</summary>
        public readonly float Z;

        /// <summary>The rotation component of the quaternion.</summary>
        public readonly float W;

        /// <summary>Gets the vector part (X, Y, Z) of the quaternion.</summary>
        public GpuFloat32Vector3 Xyz
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector3(X, Y, Z);
        }

        /// <summary>Gets the element at the specified index.</summary>
        public float this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                return index switch
                {
                    0 => X,
                    1 => Y,
                    2 => Z,
                    3 => W,
                    _ => 0.0f // Safe boundary fallback for GPU execution
                };
            }
        }

        /// <summary>Initializes a <see cref="GpuQuaternion" /> from the specified components.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion(float x, float y, float z, float w)
        {
            X = x;
            Y = y;
            Z = z;
            W = w;
        }

        /// <summary>Initializes a <see cref="GpuQuaternion" /> from the specified vector and rotation parts.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion(GpuFloat32Vector3 vectorPart, float scalarPart)
        {
            X = vectorPart.X;
            Y = vectorPart.Y;
            Z = vectorPart.Z;
            W = scalarPart;
        }

        /// <summary>Creates a new quaternion whose four elements have the same value.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion(float value)
        {
            X = value;
            Y = value;
            Z = value;
            W = value;
        }

        /// <summary>Constructs a quaternion from the given <see cref="ReadOnlySpan{Single}" />. The span must contain at least 4 elements.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion(ReadOnlySpan<float> values)
        {
            X = values[0];
            Y = values[1];
            Z = values[2];
            W = values[3];
        }

        /// <summary>Gets the element at the specified index.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetElement(int index)
        {
            return Unsafe.Add(ref Unsafe.As<GpuQuaternion, float>(ref Unsafe.AsRef(in this)), index);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion WithElement(int index, float value)
        {
            return index switch
            {
                0 => new GpuQuaternion(value, Y, Z, W),
                1 => new GpuQuaternion(X, value, Z, W),
                2 => new GpuQuaternion(X, Y, value, W),
                3 => new GpuQuaternion(X, Y, Z, value),
                _ => new GpuQuaternion(X, Y, Z, W) // Safe fallback for GPU execution
            };
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Sum(GpuQuaternion value) => value.X + value.Y + value.Z + value.W;

        /// <summary>Adds two quaternions together.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Add(GpuQuaternion left, GpuQuaternion right)
        {
            return new GpuQuaternion(
                left.X + right.X,
                left.Y + right.Y,
                left.Z + right.Z,
                left.W + right.W
            );
        }

        /// <summary>Calculates the dot product of two quaternions.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Dot(GpuQuaternion left, GpuQuaternion right)
        {
            return left.X * right.X + left.Y * right.Y + left.Z * right.Z + left.W * right.W;
        }

        /// <summary>Concatenates two quaternions.</summary>
        /// <returns>A new quaternion representing the <paramref name="value1" /> rotation followed by the <paramref name="value2" /> rotation.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Concatenate(GpuQuaternion value1, GpuQuaternion value2)
        {
            // value1 followed by value2 = value2 * value1
            return value2 * value1;
        }

        /// <summary>Returns the conjugate of a specified quaternion.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Conjugate(GpuQuaternion value)
        {
            return new GpuQuaternion(-value.X, -value.Y, -value.Z, value.W);
        }

        /// <summary>Divides the first quaternion by the second.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Divide(GpuQuaternion left, GpuQuaternion right)
        {
            return left * Inverse(right);
        }

        /// <summary>Divides the specified quaternion by a specified scalar value.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Divide(GpuQuaternion left, float divisor)
        {
            return new GpuQuaternion(
                left.X / divisor,
                left.Y / divisor,
                left.Z / divisor,
                left.W / divisor
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector4 Equals(GpuQuaternion left, GpuQuaternion right)
        {
            return new GpuBoolVector4(
                left.X == right.X,
                left.Y == right.Y,
                left.Z == right.Z,
                left.W == right.W
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AllEquals(GpuQuaternion left, GpuQuaternion right)
        {
            return left.X == right.X &
                   left.Y == right.Y &
                   left.Z == right.Z &
                   left.W == right.W;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AnyEquals(GpuQuaternion left, GpuQuaternion right)
        {
            return left.X == right.X |
                   left.Y == right.Y |
                   left.Z == right.Z |
                   left.W == right.W;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int IndexOf(GpuQuaternion vector, float value)
        {
            if (vector.X == value) return 0;
            if (vector.Y == value) return 1;
            if (vector.Z == value) return 2;
            if (vector.W == value) return 3;
            return -1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int LastIndexOf(GpuQuaternion vector, float value)
        {
            if (vector.W == value) return 3;
            if (vector.Z == value) return 2;
            if (vector.Y == value) return 1;
            if (vector.X == value) return 0;
            return -1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector4 IsZero(GpuQuaternion vector)
        {
            return new GpuBoolVector4(
                GpuFloat32.IsZero(vector.X),
                GpuFloat32.IsZero(vector.Y),
                GpuFloat32.IsZero(vector.Z),
                GpuFloat32.IsZero(vector.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsNormalized(GpuQuaternion vector)
        {
            return GpuFloat32.IsZero(vector.LengthSquared() - 1f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Lerp(GpuQuaternion quaternion1, GpuQuaternion quaternion2, float amount)
        {
            float dot = Dot(quaternion1, quaternion2);
            GpuQuaternion target = dot >= 0.0f ? quaternion2 : -quaternion2;
            return Normalize(new GpuQuaternion(
                GpuFloat32.Lerp(quaternion1.X, target.X, amount),
                GpuFloat32.Lerp(quaternion1.Y, target.Y, amount),
                GpuFloat32.Lerp(quaternion1.Z, target.Z, amount),
                GpuFloat32.Lerp(quaternion1.W, target.W, amount)
            ));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Lerp(GpuQuaternion quaternion1, GpuQuaternion quaternion2, GpuQuaternion amount)
        {
            float dot = Dot(quaternion1, quaternion2);
            GpuQuaternion target = dot >= 0.0f ? quaternion2 : -quaternion2;
            return Normalize(new GpuQuaternion(
                GpuFloat32.Lerp(quaternion1.X, target.X, amount.X),
                GpuFloat32.Lerp(quaternion1.Y, target.Y, amount.Y),
                GpuFloat32.Lerp(quaternion1.Z, target.Z, amount.Z),
                GpuFloat32.Lerp(quaternion1.W, target.W, amount.W)
            ));
        }

        /// <summary>Returns the interpolation factor (t) that would produce the specified value when linearly interpolating between two quaternions.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion InverseLerp(GpuQuaternion start, GpuQuaternion end, GpuQuaternion value)
        {
            return new GpuQuaternion(
                GpuFloat32.InverseLerp(start.X, end.X, value.X),
                GpuFloat32.InverseLerp(start.Y, end.Y, value.Y),
                GpuFloat32.InverseLerp(start.Z, end.Z, value.Z),
                GpuFloat32.InverseLerp(start.W, end.W, value.W)
            );
        }

        /// <summary>Performs a smooth Hermite interpolation between 0 and 1.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion SmoothStep(GpuQuaternion min, GpuQuaternion max, GpuQuaternion amount)
        {
            return new GpuQuaternion(
                GpuFloat32.SmoothStep(min.X, max.X, amount.X),
                GpuFloat32.SmoothStep(min.Y, max.Y, amount.Y),
                GpuFloat32.SmoothStep(min.Z, max.Z, amount.Z),
                GpuFloat32.SmoothStep(min.W, max.W, amount.W)
            );
        }

        /// <summary>Returns the quaternion that results from multiplying two quaternions together.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Multiply(GpuQuaternion value1, GpuQuaternion value2)
        {
            return value1 * value2;
        }

        /// <summary>Returns the quaternion that results from scaling all the components of a specified quaternion by a scalar factor.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Multiply(GpuQuaternion value1, float value2)
        {
            return value1 * value2;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion MultiplyAdd(GpuQuaternion a, GpuQuaternion b, GpuQuaternion c)
        {
            return new GpuQuaternion(
                GpuFloat32.FusedMultiplyAdd(a.X, b.X, c.X),
                GpuFloat32.FusedMultiplyAdd(a.Y, b.Y, c.Y),
                GpuFloat32.FusedMultiplyAdd(a.Z, b.Z, c.Z),
                GpuFloat32.FusedMultiplyAdd(a.W, b.W, c.W)
            );
        }

        /// <summary>Reverses the sign of each component of the quaternion.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Negate(GpuQuaternion value)
        {
            return new GpuQuaternion(-value.X, -value.Y, -value.Z, -value.W);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool None(GpuQuaternion vector, float value)
        {
            return vector.X != value & vector.Y != value & vector.Z != value & vector.W != value;
        }

        /// <summary>Creates a new quaternion by selecting values from an input quaternion using a set of indices.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Shuffle(GpuQuaternion vector, byte xIndex, byte yIndex, byte zIndex, byte wIndex)
        {
            return new GpuQuaternion(
                vector[xIndex],
                vector[yIndex],
                vector[zIndex],
                vector[wIndex]
            );
        }

        /// <summary>Returns a quaternion whose elements are the square root of each of a specified quaternion's elements.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion SquareRoot(GpuQuaternion vector)
        {
            return new GpuQuaternion(
                GpuFloat32.SquareRoot(vector.X),
                GpuFloat32.SquareRoot(vector.Y),
                GpuFloat32.SquareRoot(vector.Z),
                GpuFloat32.SquareRoot(vector.W)
            );
        }

        /// <summary>Subtracts the second quaternion from the first.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Subtract(GpuQuaternion left, GpuQuaternion right)
        {
            return new GpuQuaternion(
                left.X - right.X,
                left.Y - right.Y,
                left.Z - right.Z,
                left.W - right.W
            );
        }

        /// <summary>Divides each component of a specified <see cref="GpuQuaternion" /> by its length.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Normalize(GpuQuaternion value)
        {
            return value / value.Length();
        }

        /// <summary>Interpolates between two quaternions, using spherical linear interpolation.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Slerp(GpuQuaternion quaternion1, GpuQuaternion quaternion2, float amount)
        {
            const float slerpEpsilon = 1e-6f;

            float cosOmega = Dot(quaternion1, quaternion2);
            float sign = 1.0f;

            if (cosOmega < 0.0f)
            {
                cosOmega = -cosOmega;
                sign = -1.0f;
            }

            float s1, s2;

            if (cosOmega > (1.0f - slerpEpsilon))
            {
                s1 = 1.0f - amount;
                s2 = amount * sign;
            }
            else
            {
                float omega = float.Acos(cosOmega);
                float invSinOmega = 1.0f / float.Sin(omega);

                s1 = float.Sin((1.0f - amount) * omega) * invSinOmega;
                s2 = float.Sin(amount * omega) * invSinOmega * sign;
            }

            return (quaternion1 * s1) + (quaternion2 * s2);
        }

        /// <summary>Returns the inverse of a quaternion.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Inverse(GpuQuaternion value)
        {
            return Conjugate(value) / value.LengthSquared();
        }

        /// <summary>Transforms a three-dimensional vector by the specified Quaternion rotation value.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector3 Transform(GpuFloat32Vector3 vector, GpuQuaternion rotation)
        {
            float x2 = rotation.X + rotation.X;
            float y2 = rotation.Y + rotation.Y;
            float z2 = rotation.Z + rotation.Z;

            float wx2 = rotation.W * x2;
            float wy2 = rotation.W * y2;
            float wz2 = rotation.W * z2;

            float xx2 = rotation.X * x2;
            float xy2 = rotation.X * y2;
            float xz2 = rotation.X * z2;

            float yy2 = rotation.Y * y2;
            float yz2 = rotation.Y * z2;
            float zz2 = rotation.Z * z2;

            return new GpuFloat32Vector3(
                vector.X * (1.0f - yy2 - zz2) + vector.Y * (xy2 - wz2) + vector.Z * (xz2 + wy2),
                vector.X * (xy2 + wz2) + vector.Y * (1.0f - xx2 - zz2) + vector.Z * (yz2 - wx2),
                vector.X * (xz2 - wy2) + vector.Y * (yz2 + wx2) + vector.Z * (1.0f - xx2 - yy2)
            );
        }

        /// <summary>Transforms a four-dimensional vector by the specified Quaternion rotation value.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Transform(GpuFloat32Vector4 vector, GpuQuaternion rotation)
        {
            float x2 = rotation.X + rotation.X;
            float y2 = rotation.Y + rotation.Y;
            float z2 = rotation.Z + rotation.Z;

            float wx2 = rotation.W * x2;
            float wy2 = rotation.W * y2;
            float wz2 = rotation.W * z2;

            float xx2 = rotation.X * x2;
            float xy2 = rotation.X * y2;
            float xz2 = rotation.X * z2;

            float yy2 = rotation.Y * y2;
            float yz2 = rotation.Y * z2;
            float zz2 = rotation.Z * z2;

            return new GpuFloat32Vector4(
                vector.X * (1.0f - yy2 - zz2) + vector.Y * (xy2 - wz2) + vector.Z * (xz2 + wy2),
                vector.X * (xy2 + wz2) + vector.Y * (1.0f - xx2 - zz2) + vector.Z * (yz2 - wx2),
                vector.X * (xz2 - wy2) + vector.Y * (yz2 + wx2) + vector.Z * (1.0f - xx2 - yy2),
                vector.W
            );
        }

        /// <summary>Gets a value that indicates whether the current instance is the identity quaternion.</summary>
        public bool IsIdentity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => X == 0.0f & Y == 0.0f & Z == 0.0f & W == 1.0f;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsZero()
        {
            return GpuFloat32.IsZero(Length());
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsZero(float tolerance)
        {
            return GpuFloat32.IsZero(Length(), tolerance);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNormalized()
        {
            return GpuFloat32.IsZero(LengthSquared() - 1f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNormalized(float tolerance)
        {
            return GpuFloat32.IsZero(LengthSquared() - 1f, tolerance);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float MinElement()
        {
            return GpuFloat32.Min(GpuFloat32.Min(X, Y), GpuFloat32.Min(Z, W));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float MaxElement()
        {
            return GpuFloat32.Max(GpuFloat32.Max(X, Y), GpuFloat32.Max(Z, W));
        }

        /// <summary>Copies the elements of the quaternion to a specified array.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo(float[] array)
        {
            array[0] = X;
            array[1] = Y;
            array[2] = Z;
            array[3] = W;
        }

        /// <summary>Copies the elements of the quaternion to a specified array starting at a specified index position.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo(float[] array, int index)
        {
            array[index] = X;
            array[index + 1] = Y;
            array[index + 2] = Z;
            array[index + 3] = W;
        }

        /// <summary>
        /// Safely normalizes the quaternion, avoiding NaN values if the norm is zero.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion NormalizeSafe()
        {
            float ls = X * X + Y * Y + Z * Z + W * W;
            if (ls < 1e-12f) return Identity;
            
            float invNorm = 1.0f / GpuFloat32.Sqrt(ls);
            return new GpuQuaternion(X * invNorm, Y * invNorm, Z * invNorm, W * invNorm);
        }

        /// <summary>
        /// Safely normalizes the quaternion, avoiding NaN values if the norm is zero.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion NormalizeSafe(float tolerance)
        {
            float ls = X * X + Y * Y + Z * Z + W * W;
            if (ls < tolerance * tolerance) return Identity;
            
            float invNorm = 1.0f / GpuFloat32.Sqrt(ls);
            return new GpuQuaternion(X * invNorm, Y * invNorm, Z * invNorm, W * invNorm);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion InverseSafe()
        {
            float lenSq = LengthSquared();
            return GpuFloat32.IsZero(lenSq) ? Zero : Conjugate() / lenSq;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion InverseSafe(float tolerance)
        {
            float lenSq = LengthSquared();
            return lenSq <= tolerance ? Zero : Conjugate() / lenSq;
        }

        /// <summary>Returns the sum of all four components.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Sum() => X + Y + Z + W;

        /// <summary>Adds another quaternion to this one.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion Add(GpuQuaternion other)
            => new GpuQuaternion(X + other.X, Y + other.Y, Z + other.Z, W + other.W);

        /// <summary>Computes the dot product of this quaternion and another.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Dot(GpuQuaternion other)
            => X * other.X + Y * other.Y + Z * other.Z + W * other.W;

        /// <summary>Concatenates this rotation with another.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion Concatenate(GpuQuaternion other)
            => other * this;

        /// <summary>Returns the conjugate of this quaternion.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion Conjugate()
            => new GpuQuaternion(-X, -Y, -Z, W);

        /// <summary>Divides this quaternion by another.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion Divide(GpuQuaternion other)
            => this * Inverse(other);

        /// <summary>Divides this quaternion by a scalar.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion Divide(float divisor)
            => new GpuQuaternion(X / divisor, Y / divisor, Z / divisor, W / divisor);

        /// <summary>Returns true if any element equals the corresponding element in the other quaternion.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AnyEquals(GpuQuaternion other)
            => X == other.X | Y == other.Y | Z == other.Z | W == other.W;

        /// <summary>Linearly interpolates this quaternion towards another by a scalar amount.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion Lerp(GpuQuaternion end, float amount)
        {
            float dot = Dot(end);
            GpuQuaternion target = dot >= 0.0f ? end : -end;
            return Normalize(new GpuQuaternion(
                GpuFloat32.Lerp(X, target.X, amount),
                GpuFloat32.Lerp(Y, target.Y, amount),
                GpuFloat32.Lerp(Z, target.Z, amount),
                GpuFloat32.Lerp(W, target.W, amount)
            ));
        }

        /// <summary>Linearly interpolates this quaternion towards another by a per-component amount.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion Lerp(GpuQuaternion end, GpuQuaternion amount)
        {
            float dot = Dot(end);
            GpuQuaternion target = dot >= 0.0f ? end : -end;
            return Normalize(new GpuQuaternion(
                GpuFloat32.Lerp(X, target.X, amount.X),
                GpuFloat32.Lerp(Y, target.Y, amount.Y),
                GpuFloat32.Lerp(Z, target.Z, amount.Z),
                GpuFloat32.Lerp(W, target.W, amount.W)
            ));
        }

        /// <summary>Computes the interpolation factor (t) that would produce the given value when interpolating from this quaternion to the end.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion InverseLerp(GpuQuaternion end, GpuQuaternion value)
            => new GpuQuaternion(
                GpuFloat32.InverseLerp(X, end.X, value.X),
                GpuFloat32.InverseLerp(Y, end.Y, value.Y),
                GpuFloat32.InverseLerp(Z, end.Z, value.Z),
                GpuFloat32.InverseLerp(W, end.W, value.W)
            );

        /// <summary>Multiplies this quaternion with another.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion Multiply(GpuQuaternion other)
            => this * other;

        /// <summary>Scales this quaternion by a scalar.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion Multiply(float scalar)
            => new GpuQuaternion(X * scalar, Y * scalar, Z * scalar, W * scalar);

        /// <summary>Performs a fused multiply-add: (this * b) + c.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion MultiplyAdd(GpuQuaternion b, GpuQuaternion c)
            => new GpuQuaternion(
                GpuFloat32.FusedMultiplyAdd(X, b.X, c.X),
                GpuFloat32.FusedMultiplyAdd(Y, b.Y, c.Y),
                GpuFloat32.FusedMultiplyAdd(Z, b.Z, c.Z),
                GpuFloat32.FusedMultiplyAdd(W, b.W, c.W)
            );

        /// <summary>Negates all elements.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion Negate()
            => new GpuQuaternion(-X, -Y, -Z, -W);

        /// <summary>Returns true if no element equals the given value.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool None(float value) => X != value & Y != value & Z != value & W != value;

        /// <summary>Shuffles elements of this quaternion according to the given indices.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion Shuffle(byte xIndex, byte yIndex, byte zIndex, byte wIndex)
            => new GpuQuaternion(
                this[xIndex],
                this[yIndex],
                this[zIndex],
                this[wIndex]
            );

        /// <summary>Computes the square root of each element.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion SquareRoot()
            => new GpuQuaternion(
                GpuFloat32.SquareRoot(X),
                GpuFloat32.SquareRoot(Y),
                GpuFloat32.SquareRoot(Z),
                GpuFloat32.SquareRoot(W)
            );

        /// <summary>Calculates the length of the quaternion.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Length() => GpuFloat32.Sqrt(X * X + Y * Y + Z * Z + W * W);

        /// <summary>Calculates the squared length of the quaternion.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float LengthSquared() => X * X + Y * Y + Z * Z + W * W;

        /// <summary>Subtracts another quaternion from this one.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion Subtract(GpuQuaternion other)
            => new GpuQuaternion(X - other.X, Y - other.Y, Z - other.Z, W - other.W);
        
        /// <summary>Calculates the mathematical exponential of a pure quaternion (W=0).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Exp(GpuFloat32Vector3 angularVelocity)
        {
            float angle = angularVelocity.Length();
            if (angle < 1e-6f)
            {
                return Identity;
            }

            (float sin, float cos) = float.SinCos(angle);
            GpuFloat32Vector3 axis = angularVelocity / angle;
    
            return new GpuQuaternion(axis.X * sin, axis.Y * sin, axis.Z * sin, cos);
        }

        /// <summary>Calculates the mathematical natural logarithm of a unit quaternion.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Log()
        {
            float vectorLen = GpuFloat32.Sqrt(X * X + Y * Y + Z * Z);
            if (vectorLen < 1e-6f)
            {
                return GpuFloat32Vector3.Zero;
            }
    
            float angle = float.Atan2(vectorLen, W);
            return new GpuFloat32Vector3(X, Y, Z) * (angle / vectorLen);
        }
        
        /// <summary>Converts the quaternion into a 4x4 rotation matrix.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuMatrix4X4 ToRotationMatrix()
        {
            float xx = X * X;
            float yy = Y * Y;
            float zz = Z * Z;
            float xy = X * Y;
            float xz = X * Z;
            float yz = Y * Z;
            float wx = W * X;
            float wy = W * Y;
            float wz = W * Z;

            return new GpuMatrix4X4(
                1.0f - 2.0f * (yy + zz), 2.0f * (xy - wz),        2.0f * (xz + wy),        0.0f,
                2.0f * (xy + wz),        1.0f - 2.0f * (xx + zz), 2.0f * (yz - wx),        0.0f,
                2.0f * (xz - wy),        2.0f * (yz + wx),        1.0f - 2.0f * (xx + yy), 0.0f,
                0.0f,                    0.0f,                    0.0f,                    1.0f
            );
        }
        
        /// <summary>Extracts the yaw (Z), pitch (Y), and roll (X) safely.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 ToYawPitchRoll()
        {
            float test = W * Y - X * Z;
            float pitch;
            float yaw;
            float roll;

            // Check for gimbal lock (singularity at North/South poles)
            if (test > 0.499999f) 
            {
                yaw = 2.0f * float.Atan2(Y, W);
                pitch = float.Pi / 2.0f;
                roll = 0.0f;
            }
            else if (test < -0.499999f) 
            {
                yaw = -2.0f * float.Atan2(Y, W);
                pitch = -float.Pi / 2.0f;
                roll = 0.0f;
            }
            else 
            {
                float sqx = X * X;
                float sqy = Y * Y;
                float sqz = Z * Z;

                yaw = float.Atan2(2.0f * (W * Z + X * Y), 1.0f - 2.0f * (sqy + sqz));
                pitch = float.Asin(2.0f * test); // Safe because test is bounded
                roll = float.Atan2(2.0f * (W * X + Y * Z), 1.0f - 2.0f * (sqx + sqy));
            }

            return new GpuFloat32Vector3(roll, pitch, yaw);
        }
        
        /// <summary>Transforms a three-dimensional vector by this quaternion.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Transform(GpuFloat32Vector3 vector)
        {
            float x2 = X + X;
            float y2 = Y + Y;
            float z2 = Z + Z;

            float wx2 = W * x2;
            float wy2 = W * y2;
            float wz2 = W * z2;

            float xx2 = X * x2;
            float xy2 = X * y2;
            float xz2 = X * z2;

            float yy2 = Y * y2;
            float yz2 = Y * z2;
            float zz2 = Z * z2;

            return new GpuFloat32Vector3(
                vector.X * (1.0f - yy2 - zz2) + vector.Y * (xy2 - wz2) + vector.Z * (xz2 + wy2),
                vector.X * (xy2 + wz2) + vector.Y * (1.0f - xx2 - zz2) + vector.Z * (yz2 - wx2),
                vector.X * (xz2 - wy2) + vector.Y * (yz2 + wx2) + vector.Z * (1.0f - xx2 - yy2)
            );
        }

        /// <summary>Transforms a four-dimensional vector by this quaternion (the W component is preserved).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Transform(GpuFloat32Vector4 vector)
        {
            float x2 = X + X;
            float y2 = Y + Y;
            float z2 = Z + Z;

            float wx2 = W * x2;
            float wy2 = W * y2;
            float wz2 = W * z2;

            float xx2 = X * x2;
            float xy2 = X * y2;
            float xz2 = X * z2;

            float yy2 = Y * y2;
            float yz2 = Y * z2;
            float zz2 = Z * z2;

            return new GpuFloat32Vector4(
                vector.X * (1.0f - yy2 - zz2) + vector.Y * (xy2 - wz2) + vector.Z * (xz2 + wy2),
                vector.X * (xy2 + wz2) + vector.Y * (1.0f - xx2 - zz2) + vector.Z * (yz2 - wx2),
                vector.X * (xz2 - wy2) + vector.Y * (yz2 + wx2) + vector.Z * (1.0f - xx2 - yy2),
                vector.W
            );
        }

        /// <summary>Returns the index of the first element equal to the given value, or -1.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int IndexOf(float value)
        {
            if (X == value) return 0;
            if (Y == value) return 1;
            if (Z == value) return 2;
            if (W == value) return 3;
            return -1;
        }

        /// <summary>Returns the index of the last element equal to the given value, or -1.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int LastIndexOf(float value)
        {
            if (W == value) return 3;
            if (Z == value) return 2;
            if (Y == value) return 1;
            if (X == value) return 0;
            return -1;
        }

        /// <summary>
        /// Safely converts the quaternion to an Axis-Angle rotation without NaN drift bugs.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ToAxisAngle(out GpuFloat32Vector3 axis, out float angle)
        {
            // Lock value between [-1, 1] to prevent mathematical NaN breakdowns in Acos/Sqrt
            float clampedW = W < -1.0f ? -1.0f : (W > 1.0f ? 1.0f : W);
            
            angle = 2.0f * GpuFloat32.ArcCos(clampedW);
            float s = GpuFloat32.Sqrt(1.0f - clampedW * clampedW);

            // Angle is zero; select arbitrary unit axis
            axis = s < 1e-6f ? GpuFloat32Vector3.UnitX : new GpuFloat32Vector3(X / s, Y / s, Z / s);
        }
        
        /// <summary>Integrates an angular velocity vector into the quaternion over a given time step.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion Integrate(GpuFloat32Vector3 angularVelocity, float deltaTime)
        {
            GpuQuaternion deltaQ = new GpuQuaternion(
                angularVelocity.X * 0.5f * deltaTime,
                angularVelocity.Y * 0.5f * deltaTime,
                angularVelocity.Z * 0.5f * deltaTime,
                0.0f
            );

            // q_new = q_old + (deltaQ * q_old)
            GpuQuaternion nextRotation = Add(this, deltaQ * this);
            return nextRotation.NormalizeSafe();
        }
        /// <summary>
        /// Highly parallelizable LookRotation that generates a quaternion pointing towards a specific target vector.
        /// Indispensable for GPU visual effects, boids/agents, and path visualizers.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion LookRotation(GpuFloat32Vector3 forward, GpuFloat32Vector3 up)
        {
            forward = forward.Normalize();
            GpuFloat32Vector3 right = GpuFloat32Vector3.Cross(up, forward).Normalize();
            GpuFloat32Vector3 realUp = GpuFloat32Vector3.Cross(forward, right);

            float m00 = right.X; float m01 = right.Y; float m02 = right.Z;
            float m10 = realUp.X; float m11 = realUp.Y; float m12 = realUp.Z;
            float m20 = forward.X; float m21 = forward.Y; float m22 = forward.Z;

            float sum = m00 + m11 + m22;
            if (sum > 0.0f)
            {
                float num = GpuFloat32.Sqrt(sum + 1.0f);
                float invNum = 0.5f / num;
                return new GpuQuaternion(
                    (m12 - m21) * invNum,
                    (m20 - m02) * invNum,
                    (m01 - m10) * invNum,
                    num * 0.5f
                );
            }

            if ((m00 >= m11) & (m00 >= m22))
            {
                float num = GpuFloat32.Sqrt(((1.0f + m00) - m11) - m22);
                float invNum = 0.5f / num;
                return new GpuQuaternion(
                    num * 0.5f,
                    (m01 + m10) * invNum,
                    (m02 + m20) * invNum,
                    (m12 - m21) * invNum
                );
            }

            if (m11 > m22)
            {
                float num = GpuFloat32.Sqrt(((1.0f + m11) - m00) - m22);
                float invNum = 0.5f / num;
                return new GpuQuaternion(
                    (m10 + m01) * invNum,
                    num * 0.5f,
                    (m21 + m12) * invNum,
                    (m20 - m02) * invNum
                );
            }
            else
            {
                float num = GpuFloat32.Sqrt(((1.0f + m22) - m00) - m11);
                float invNum = 0.5f / num;
                return new GpuQuaternion(
                    (m20 + m02) * invNum,
                    (m21 + m12) * invNum,
                    num * 0.5f,
                    (m01 - m10) * invNum
                );
            }
        }

        /// <summary>
        /// Spherical Cubic Interpolation (SQUAD) for smooth camera and structural rotations on GPU.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuQuaternion Squad(
            GpuQuaternion q1, 
            GpuQuaternion q2, 
            GpuQuaternion s1, 
            GpuQuaternion s2, 
            float t)
        {
            GpuQuaternion slerp1 = Slerp(q1, q2, t);
            GpuQuaternion slerp2 = Slerp(s1, s2, t);
            return Slerp(slerp1, slerp2, 2.0f * t * (1.0f - t));
        }

        /// <summary>
        /// Raises a quaternion to a real power. Useful for scaling rotation speed over time on GPU.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion Power(float exponent)
        {
            float absW = GpuFloat32.Abs(W);
            if (absW > 0.9999f)
                return this;

            float theta = GpuFloat32.ArcCos(W);
            float newTheta = theta * exponent;
            float sinTheta = GpuFloat32.Sin(theta);
            float sinNewTheta = GpuFloat32.Sin(newTheta);

            float scale = sinNewTheta / sinTheta;
            return new GpuQuaternion(
                X * scale,
                Y * scale,
                Z * scale,
                GpuFloat32.Cos(newTheta)
            ).NormalizeSafe();
        }

        /// <summary>
        /// Rotates a vector using an optimized cross-product formula.
        /// Much faster on GPU shader architecture than conversion to a 3x3 matrix.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Rotate(GpuFloat32Vector3 v)
        {
            GpuFloat32Vector3 qVec = new GpuFloat32Vector3(X, Y, Z);
            GpuFloat32Vector3 temp1 = GpuFloat32Vector3.Cross(qVec, v);
            GpuFloat32Vector3 temp2 = v * W + temp1;
            GpuFloat32Vector3 result = v + GpuFloat32Vector3.Cross(qVec, temp2) * 2.0f;
            return result;
        }
        
        /// <summary>Returns a value that indicates whether this instance and another quaternion are equal.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(GpuQuaternion other)
        {
            return X == other.X &
                   Y == other.Y &
                   Z == other.Z &
                   W == other.W;
        }

        /// <summary>Returns a value that indicates whether this instance and a specified object are equal.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override bool Equals([NotNullWhen(true)] object? obj)
        {
            if (obj is GpuQuaternion other)
                return Equals(other);
            return false;
        }

        /// <summary>Returns the hash code for this instance.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode()
        {
            return HashCode.Combine(X, Y, Z, W);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 ToFloat32Vector4() => new GpuFloat32Vector4(X, Y, Z, W);
        
        /// <summary>Returns the string representation of the current instance using default formatting.</summary>
        public override string ToString()
        {
            return ToString("G", CultureInfo.CurrentCulture);
        }

        /// <summary>Returns the string representation of the current instance using the specified format string to format individual elements.</summary>
        public string ToString([StringSyntax(StringSyntaxAttribute.NumericFormat)] string? format)
        {
            return ToString(format, CultureInfo.CurrentCulture);
        }

        /// <summary>Returns the string representation of the current instance using the specified format string to format individual elements and the specified format provider to define culture-specific formatting.</summary>
        public string ToString([StringSyntax(StringSyntaxAttribute.NumericFormat)] string? format, IFormatProvider? formatProvider)
        {
            string separator = NumberFormatInfo.GetInstance(formatProvider).NumberGroupSeparator;
            DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(literalLength: 5 + (separator.Length * 3), formattedCount: 4, formatProvider, stackalloc char[512]);
            
            handler.AppendLiteral("<");
            handler.AppendFormatted(X, format);
            handler.AppendLiteral(separator);
            handler.AppendLiteral(" ");
            handler.AppendFormatted(Y, format);
            handler.AppendLiteral(separator);
            handler.AppendLiteral(" ");
            handler.AppendFormatted(Z, format);
            handler.AppendLiteral(separator);
            handler.AppendLiteral(" ");
            handler.AppendFormatted(W, format);
            handler.AppendLiteral(">");
            
            return handler.ToStringAndClear();
        }
    }
}