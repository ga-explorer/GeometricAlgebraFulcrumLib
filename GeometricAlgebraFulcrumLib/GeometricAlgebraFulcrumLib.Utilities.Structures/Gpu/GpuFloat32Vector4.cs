using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu
{
    /// <summary>Represents a vector with four single-precision floating-point values.</summary>
    /// <remarks><format type="text/markdown"><![CDATA[
    /// The <xref:System.Numerics.Vector4> structure provides support for hardware acceleration.
    /// [!INCLUDE[vectors-are-rows-paragraph](~/includes/system-numerics-vectors-are-rows.md)]
    /// ]]></format></remarks>
    [StructLayout(LayoutKind.Sequential)]
    public readonly partial struct GpuFloat32Vector4 : 
        IEquatable<GpuFloat32Vector4>, 
        IFormattable
    {
        internal const int Alignment = 16;
        internal const int ElementCount = 4;
        
        
        /// <summary>Gets a vector where all bits are set to <c>1</c>.</summary>
        /// <value>A vector where all bits are set to <c>1</c>.</value>
        public static GpuFloat32Vector4 AllBitsSet
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector4(GpuFloat32.AllBitsSet());
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.E" />.</summary>
        /// <value>A vector whose elements are equal to <see cref="float.E" /> (that is, it returns the vector <c>Create(float.E)</c>).</value>
        public static GpuFloat32Vector4 E
        {
            
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector4(float.E);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.Epsilon" />.</summary>
        /// <value>A vector whose elements are equal to <see cref="float.Epsilon" /> (that is, it returns the vector <c>Create(float.Epsilon)</c>).</value>
        public static GpuFloat32Vector4 Epsilon
        {
            
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector4(float.Epsilon);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.NaN" />.</summary>
        /// <value>A vector whose elements are equal to <see cref="float.NaN" /> (that is, it returns the vector <c>Create(float.NaN)</c>).</value>
        public static GpuFloat32Vector4 NaN
        {
            
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector4(float.NaN);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.NegativeInfinity" />.</summary>
        /// <value>A vector whose elements are equal to <see cref="float.NegativeInfinity" /> (that is, it returns the vector <c>Create(float.NegativeInfinity)</c>).</value>
        public static GpuFloat32Vector4 NegativeInfinity
        {
            
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector4(float.NegativeInfinity);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.NegativeZero" />.</summary>
        /// <value>A vector whose elements are equal to <see cref="float.NegativeZero" /> (that is, it returns the vector <c>Create(float.NegativeZero)</c>).</value>
        public static GpuFloat32Vector4 NegativeZero
        {
            
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector4(float.NegativeZero);
        }

        /// <summary>Gets a vector whose elements are equal to one.</summary>
        /// <value>A vector whose elements are equal to one (that is, it returns the vector <c>Create(1)</c>).</value>
        public static GpuFloat32Vector4 One
        {
            
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector4(1f);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.Pi" />.</summary>
        /// <value>A vector whose elements are equal to <see cref="float.Pi" /> (that is, it returns the vector <c>Create(float.Pi)</c>).</value>
        public static GpuFloat32Vector4 Pi
        {
            
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector4(float.Pi);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.PositiveInfinity" />.</summary>
        /// <value>A vector whose elements are equal to <see cref="float.PositiveInfinity" /> (that is, it returns the vector <c>Create(float.PositiveInfinity)</c>).</value>
        public static GpuFloat32Vector4 PositiveInfinity
        {
            
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector4(float.PositiveInfinity);
        }

        /// <summary>Gets a vector whose elements are equal to <see cref="float.Tau" />.</summary>
        /// <value>A vector whose elements are equal to <see cref="float.Tau" /> (that is, it returns the vector <c>Create(float.Tau)</c>).</value>
        public static GpuFloat32Vector4 Tau
        {
            
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector4(float.Tau);
        }

        /// <summary>Gets the vector (1,0,0,0).</summary>
        /// <value>The vector <c>(1,0,0,0)</c>.</value>
        public static GpuFloat32Vector4 UnitX
        {
            
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector4(1.0f, 0.0f, 0.0f, 0.0f);
        }

        /// <summary>Gets the vector (0,1,0,0).</summary>
        /// <value>The vector <c>(0,1,0,0)</c>.</value>
        public static GpuFloat32Vector4 UnitY
        {
            
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector4(0.0f, 1.0f, 0.0f, 0.0f);
        }

        /// <summary>Gets the vector (0,0,1,0).</summary>
        /// <value>The vector <c>(0,0,1,0)</c>.</value>
        public static GpuFloat32Vector4 UnitZ
        {
            
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector4(0.0f, 0.0f, 1.0f, 0.0f);
        }

        /// <summary>Gets the vector (0,0,0,1).</summary>
        /// <value>The vector <c>(0,0,0,1)</c>.</value>
        public static GpuFloat32Vector4 UnitW
        {
            
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new GpuFloat32Vector4(0.0f, 0.0f, 0.0f, 1.0f);
        }

        /// <summary>Gets a vector whose elements are equal to zero.</summary>
        /// <value>A vector whose elements are equal to zero (that is, it returns the vector <c>Create(0)</c>).</value>
        public static GpuFloat32Vector4 Zero
        {
            
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => default;
        }

        
        /// <summary>Creates a new <see cref="GpuFloat32Vector4" /> object whose four elements have the same value.</summary>
        /// <param name="value">The value to assign to all four elements.</param>
        /// <returns>A new <see cref="GpuFloat32Vector4" /> whose four elements have the same value.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Create(float value) => new GpuFloat32Vector4(value);

        /// <summary>Creates a new <see cref="GpuFloat32Vector4" /> object from the specified <see cref="GpuFloat32Vector2" /> object and a Z and a W component.</summary>
        /// <param name="vector">The vector to use for the X and Y components.</param>
        /// <param name="z">The Z component.</param>
        /// <param name="w">The W component.</param>
        /// <returns>A new <see cref="GpuFloat32Vector4" /> from the specified <see cref="GpuFloat32Vector2" /> object and a Z and a W component.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Create(GpuFloat32Vector2 vector, float z, float w) => new GpuFloat32Vector4(vector.X, vector.Y, z, w);

        /// <summary>Constructs a new <see cref="GpuFloat32Vector4" /> object from the specified <see cref="GpuFloat32Vector3" /> object and a W component.</summary>
        /// <param name="vector">The vector to use for the X, Y, and Z components.</param>
        /// <param name="w">The W component.</param>
        /// <returns>A new <see cref="GpuFloat32Vector4" /> from the specified <see cref="GpuFloat32Vector3" /> object and a W component.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Create(GpuFloat32Vector3 vector, float w) => new GpuFloat32Vector4(vector.X, vector.Y, vector.Z, w);

        /// <summary>Creates a vector whose elements have the specified values.</summary>
        /// <param name="x">The value to assign to the <see cref="X" /> field.</param>
        /// <param name="y">The value to assign to the <see cref="Y" /> field.</param>
        /// <param name="z">The value to assign to the <see cref="Z" /> field.</param>
        /// <param name="w">The value to assign to the <see cref="W" /> field.</param>
        /// <returns>A new <see cref="GpuFloat32Vector4" /> whose elements have the specified values.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Create(float x, float y, float z, float w) => new GpuFloat32Vector4(x, y, z, w);

        /// <summary>Constructs a vector from the given <see cref="ReadOnlySpan{Single}" />. The span must contain at least 4 elements.</summary>
        /// <param name="values">The span of elements to assign to the vector.</param>
        /// <returns>A new <see cref="GpuFloat32Vector4" /> whose elements have the specified values.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Create(ReadOnlySpan<float> values) => new GpuFloat32Vector4(values[0], values[1], values[2], values[3]);

        /// <summary>Creates a vector with <see cref="X" /> initialized to the specified value and the remaining elements initialized to zero.</summary>
        /// <param name="x">The value to assign to the <see cref="X" /> field.</param>
        /// <returns>A <see cref="GpuFloat32Vector4" /> with <see cref="X" /> initialized <paramref name="x" /> and the remaining elements initialized to zero.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 CreateX(float x) => new GpuFloat32Vector4(x, 0, 0, 0);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 CreateY(float y) => new GpuFloat32Vector4(0, y, 0, 0);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 CreateZ(float z) => new GpuFloat32Vector4(0, 0, z, 0);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 CreateW(float w) => new GpuFloat32Vector4(0, 0, 0, w);

        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator +(GpuFloat32Vector4 value)
        {
            return new GpuFloat32Vector4(value.X, value.Y, value.Z, value.W);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator -(GpuFloat32Vector4 value)
        {
            return new GpuFloat32Vector4(
                -value.X,
                -value.Y,
                -value.Z,
                -value.W
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator +(GpuFloat32Vector4 left, float right)
        {
            return new GpuFloat32Vector4(
                left.X + right,
                left.Y + right,
                left.Z + right,
                left.W + right
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator +(float left, GpuFloat32Vector4 right)
        {
            return new GpuFloat32Vector4(
                left + right.X,
                left + right.Y,
                left + right.Z,
                left + right.W
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator +(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return new GpuFloat32Vector4(
                left.X + right.X,
                left.Y + right.Y,
                left.Z + right.Z,
                left.W + right.W
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator -(GpuFloat32Vector4 left, float right)
        {
            return new GpuFloat32Vector4(
                left.X - right,
                left.Y - right,
                left.Z - right,
                left.W - right
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator -(float left, GpuFloat32Vector4 right)
        {
            return new GpuFloat32Vector4(
                left - right.X,
                left - right.Y,
                left - right.Z,
                left - right.W
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator -(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return new GpuFloat32Vector4(
                left.X - right.X,
                left.Y - right.Y,
                left.Z - right.Z,
                left.W - right.W
            );
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator *(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return new GpuFloat32Vector4(
                left.X * right.X,
                left.Y * right.Y,
                left.Z * right.Z,
                left.W * right.W
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator *(GpuFloat32Vector4 left, float right)
        {
            return new GpuFloat32Vector4(
                left.X * right,
                left.Y * right,
                left.Z * right,
                left.W * right
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator *(float left, GpuFloat32Vector4 right)
        {
            return new GpuFloat32Vector4(
                left * right.X,
                left * right.Y,
                left * right.Z,
                left * right.W
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator /(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return new GpuFloat32Vector4(
                left.X / right.X,
                left.Y / right.Y,
                left.Z / right.Z,
                left.W / right.W
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator /(GpuFloat32Vector4 value1, float value2)
        {
            return new GpuFloat32Vector4(
                value1.X / value2,
                value1.Y / value2,
                value1.Z / value2,
                value1.W / value2
            );
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator ~(GpuFloat32Vector4 value)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.BitwiseNot(value.X),
                GpuFloat32.BitwiseNot(value.Y),
                GpuFloat32.BitwiseNot(value.Z),
                GpuFloat32.BitwiseNot(value.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator &(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.BitwiseAnd(left.X, right.X),
                GpuFloat32.BitwiseAnd(left.Y, right.Y),
                GpuFloat32.BitwiseAnd(left.Z, right.Z),
                GpuFloat32.BitwiseAnd(left.W, right.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator |(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.BitwiseOr(left.X, right.X),
                GpuFloat32.BitwiseOr(left.Y, right.Y),
                GpuFloat32.BitwiseOr(left.Z, right.Z),
                GpuFloat32.BitwiseOr(left.W, right.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator ^(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.BitwiseXOr(left.X, right.X),
                GpuFloat32.BitwiseXOr(left.Y, right.Y),
                GpuFloat32.BitwiseXOr(left.Z, right.Z),
                GpuFloat32.BitwiseXOr(left.W, right.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator <<(GpuFloat32Vector4 value, int shiftAmount)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.ShiftLeft(value.X, shiftAmount),
                GpuFloat32.ShiftLeft(value.Y, shiftAmount),
                GpuFloat32.ShiftLeft(value.Z, shiftAmount),
                GpuFloat32.ShiftLeft(value.W, shiftAmount)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator >>(GpuFloat32Vector4 value, int shiftAmount)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.ShiftRightSigned(value.X, shiftAmount),
                GpuFloat32.ShiftRightSigned(value.Y, shiftAmount),
                GpuFloat32.ShiftRightSigned(value.Z, shiftAmount),
                GpuFloat32.ShiftRightSigned(value.W, shiftAmount)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 operator >>>(GpuFloat32Vector4 value, int shiftAmount)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.ShiftRight(value.X, shiftAmount),
                GpuFloat32.ShiftRight(value.Y, shiftAmount),
                GpuFloat32.ShiftRight(value.Z, shiftAmount),
                GpuFloat32.ShiftRight(value.W, shiftAmount)
            );
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return left.X == right.X &
                   left.Y == right.Y &
                   left.Z == right.Z &
                   left.W == right.W;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return left.X != right.X |
                   left.Y != right.Y |
                   left.Z != right.Z |
                   left.W != right.W;
        }

        
        /// <summary>The X component of the vector.</summary>
        public readonly float X;

        /// <summary>The Y component of the vector.</summary>
        public readonly float Y;

        /// <summary>The Z component of the vector.</summary>
        public readonly float Z;

        /// <summary>The W component of the vector.</summary>
        public readonly float W;

        
        /// <summary>Gets the element at the specified index.</summary>
        /// <param name="index">The index of the element to get or set.</param>
        /// <returns>The element at <paramref name="index" />.</returns>
        public float this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => GetElement(index);
        }

        
        /// <summary>Creates a new <see cref="GpuFloat32Vector4" /> object whose four elements have the same value.</summary>
        /// <param name="value">The value to assign to all four elements.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4(float value)
        {
            X = value;
            Y = value;
            Z = value;
            W = value;
        }

        /// <summary>Creates a   new <see cref="GpuFloat32Vector4" /> object from the specified <see cref="GpuFloat32Vector2" /> object and a Z and a W component.</summary>
        /// <param name="value">The vector to use for the X and Y components.</param>
        /// <param name="z">The Z component.</param>
        /// <param name="w">The W component.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4(GpuFloat32Vector2 value, float z, float w)
        {
            X = value.X;
            Y = value.Y;
            Z = z;
            W = w;
        }

        /// <summary>Constructs a new <see cref="GpuFloat32Vector4" /> object from the specified <see cref="GpuFloat32Vector3" /> object and a W component.</summary>
        /// <param name="value">The vector to use for the X, Y, and Z components.</param>
        /// <param name="w">The W component.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4(GpuFloat32Vector3 value, float w)
        {
            X = value.X;
            Y = value.Y;
            Z = value.Z;
            W = w;
        }

        /// <summary>Creates a vector whose elements have the specified values.</summary>
        /// <param name="x">The value to assign to the <see cref="X" /> field.</param>
        /// <param name="y">The value to assign to the <see cref="Y" /> field.</param>
        /// <param name="z">The value to assign to the <see cref="Z" /> field.</param>
        /// <param name="w">The value to assign to the <see cref="W" /> field.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4(float x, float y, float z, float w)
        {
            X = x;
            Y = y;
            Z = z;
            W = w;
        }

        /// <summary>Constructs a vector from the given <see cref="ReadOnlySpan{Single}" />. The span must contain at least 4 elements.</summary>
        /// <param name="values">The span of elements to assign to the vector.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4(ReadOnlySpan<float> values)
        {
            X = values[0];
            Y = values[1];
            Z = values[2];
            W = values[3];
        }
        
        
        /// <summary>Gets the element at the specified index.</summary>
        /// <param name="index">The index of the element to get or set.</param>
        /// <returns>The element at <paramref name="index" />.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetElement(int index)
        {
            return index switch
            {
                0 => X,
                1 => Y,
                2 => Z,
                3 => W,
                _ => 0f // Safe boundary fallback for GPU execution
            };
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 WithElement(int index, float value)
        {
            return index switch
            {
                0 => new GpuFloat32Vector4(value, Y, Z, W),
                1 => new GpuFloat32Vector4(X, value, Z, W),
                2 => new GpuFloat32Vector4(X, Y, value, W),
                3 => new GpuFloat32Vector4(X, Y, Z, value),
                _ => new GpuFloat32Vector4(X, Y, Z, W) // Safe fallback for GPU execution
            };
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Sum(GpuFloat32Vector4 value) => value.X + value.Y + value.Z + value.W;

        
        /// <summary>Returns a vector whose elements are the absolute values of each of the specified vector's elements.</summary>
        /// <param name="value">A vector.</param>
        /// <returns>The absolute value vector.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Abs(GpuFloat32Vector4 value)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.Abs(value.X),
                GpuFloat32.Abs(value.Y),
                GpuFloat32.Abs(value.Z),
                GpuFloat32.Abs(value.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Clamp(GpuFloat32Vector4 value1, GpuFloat32Vector4 min, GpuFloat32Vector4 max)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.Clamp(value1.X, min.X, max.X),
                GpuFloat32.Clamp(value1.Y, min.Y, max.Y),
                GpuFloat32.Clamp(value1.Z, min.Z, max.Z),
                GpuFloat32.Clamp(value1.W, min.W, max.W)
            );
        }

        
        /// <summary>Adds two vectors together.</summary>
        /// <param name="left">The first vector to add.</param>
        /// <param name="right">The second vector to add.</param>
        /// <returns>The summed vector.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Add(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return new GpuFloat32Vector4(
                left.X + right.X,
                left.Y + right.Y,
                left.Z + right.Z,
                left.W + right.W
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 CopySign(GpuFloat32Vector4 value, GpuFloat32Vector4 sign)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.CopySign(value.X, sign.X),
                GpuFloat32.CopySign(value.Y, sign.Y),
                GpuFloat32.CopySign(value.Z, sign.Z),
                GpuFloat32.CopySign(value.W, sign.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float LengthSquared(GpuFloat32Vector4 vector) =>
            vector.X * vector.X + vector.Y * vector.Y + vector.Z * vector.Z + vector.W * vector.W;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Length(GpuFloat32Vector4 vector) =>
            GpuFloat32.Sqrt(LengthSquared(vector));
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Normalize(GpuFloat32Vector4 vector)
        {
            float sqLen = vector.LengthSquared();
            return GpuFloat32.IsZero(sqLen) ? Zero : vector / GpuFloat32.Sqrt(sqLen);
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Hypot(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.Hypot(left.X, right.X),
                GpuFloat32.Hypot(left.Y, right.Y),
                GpuFloat32.Hypot(left.Z, right.Z),
                GpuFloat32.Hypot(left.W, right.W)
            );
        }

        /// <summary>Returns the dot product of two vectors.</summary>
        /// <param name="vector1">The first vector.</param>
        /// <param name="vector2">The second vector.</param>
        /// <returns>The dot product.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Dot(GpuFloat32Vector4 vector1, GpuFloat32Vector4 vector2)
        {
            return vector1.X * vector2.X + vector1.Y * vector2.Y + vector1.Z * vector2.Z + vector1.W * vector2.W;
        }

        /// <summary>
        /// Computes the cross product of two vectors. For homogeneous coordinates,
        /// the product of the weights is the new weight for the resulting product.
        /// </summary>
        /// <param name="vector1">The first vector.</param>
        /// <param name="vector2">The second vector.</param>
        /// <returns>The cross product.</returns>
        /// <remarks>
        /// The proposed Cross function for <see cref="GpuFloat32Vector4"/> is nearly the same as that for
        /// GpuFloat32Vector3.Cross with the addition of the fourth value which is
        /// the product of the original two w's. This can be derived by symbolically performing
        /// the cross product for <see cref="GpuFloat32Vector3"/> with values [x_1/w_1, y_1/w_1, z_1/w_1]
        /// and [x_2/w_2, y_2/w_2, z_2/w_2].
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Cross(GpuFloat32Vector4 vector1, GpuFloat32Vector4 vector2)
        {
            return new GpuFloat32Vector4(
                (vector1.Y * vector2.Z) - (vector1.Z * vector2.Y),
                (vector1.Z * vector2.X) - (vector1.X * vector2.Z),
                (vector1.X * vector2.Y) - (vector1.Y * vector2.X),
                (vector1.W * vector2.W)
            );
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector3 Homogenize() => new GpuFloat32Vector3(X / W, Y / W, Z / W);
        
        /// <summary>Computes the Euclidean distance between the two given points.</summary>
        /// <param name="value1">The first point.</param>
        /// <param name="value2">The second point.</param>
        /// <returns>The distance.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Distance(GpuFloat32Vector4 value1, GpuFloat32Vector4 value2)
        {
            float x = value2.X - value1.X;
            float y = value2.Y - value1.Y;
            float z = value2.Z - value1.Z;
            float w = value2.W - value1.W;
            
            return GpuFloat32.Sqrt(x * x + y * y + z * z + w * w);
        }

        /// <summary>Returns the Euclidean distance squared between two specified points.</summary>
        /// <param name="value1">The first point.</param>
        /// <param name="value2">The second point.</param>
        /// <returns>The distance squared.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float DistanceSquared(GpuFloat32Vector4 value1, GpuFloat32Vector4 value2)
        {
            float x = value2.X - value1.X;
            float y = value2.Y - value1.Y;
            float z = value2.Z - value1.Z;
            float w = value2.W - value1.W;
            
            return x * x + y * y + z * z + w * w;
        }

        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 DegreesToRadians(GpuFloat32Vector4 vector)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.DegreesToRadians(vector.X),
                GpuFloat32.DegreesToRadians(vector.Y),
                GpuFloat32.DegreesToRadians(vector.Z),
                GpuFloat32.DegreesToRadians(vector.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 RadiansToDegrees(GpuFloat32Vector4 vector)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.RadiansToDegrees(vector.X),
                GpuFloat32.RadiansToDegrees(vector.Y),
                GpuFloat32.RadiansToDegrees(vector.Z),
                GpuFloat32.RadiansToDegrees(vector.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Cos(GpuFloat32Vector4 vector)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.Cos(vector.X),
                GpuFloat32.Cos(vector.Y),
                GpuFloat32.Cos(vector.Z),
                GpuFloat32.Cos(vector.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Sin(GpuFloat32Vector4 vector)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.Sin(vector.X),
                GpuFloat32.Sin(vector.Y),
                GpuFloat32.Sin(vector.Z),
                GpuFloat32.Sin(vector.W)
            );
        }

        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool All(GpuFloat32Vector4 vector, float value)
        {
            return vector.X == value &
                   vector.Y == value &
                   vector.Z == value &
                   vector.W == value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Any(GpuFloat32Vector4 vector, float value)
        {
            return vector.X == value |
                   vector.Y == value |
                   vector.Z == value |
                   vector.W == value;
        }

        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 BitwiseAndNot(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.BitwiseAndNot(left.X, right.X),
                GpuFloat32.BitwiseAndNot(left.Y, right.Y),
                GpuFloat32.BitwiseAndNot(left.Z, right.Z),
                GpuFloat32.BitwiseAndNot(left.W, right.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 BitwiseAnd(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.BitwiseAnd(left.X, right.X),
                GpuFloat32.BitwiseAnd(left.Y, right.Y),
                GpuFloat32.BitwiseAnd(left.Z, right.Z),
                GpuFloat32.BitwiseAnd(left.W, right.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 BitwiseOr(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.BitwiseOr(left.X, right.X),
                GpuFloat32.BitwiseOr(left.Y, right.Y),
                GpuFloat32.BitwiseOr(left.Z, right.Z),
                GpuFloat32.BitwiseOr(left.W, right.W)
            );
        }

        
        /// <summary>Divides the first vector by the second.</summary>
        /// <param name="left">The first vector.</param>
        /// <param name="right">The second vector.</param>
        /// <returns>The vector resulting from the division.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Divide(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return new GpuFloat32Vector4(
                left.X / right.X,
                left.Y / right.Y,
                left.Z / right.Z,
                left.W / right.W
            );
        }

        /// <summary>Divides the specified vector by a specified scalar value.</summary>
        /// <param name="left">The vector.</param>
        /// <param name="divisor">The scalar value.</param>
        /// <returns>The vector that results from the division.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Divide(GpuFloat32Vector4 left, float divisor)
        {
            return new GpuFloat32Vector4(
                left.X / divisor,
                left.Y / divisor,
                left.Z / divisor,
                left.W / divisor
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Exp(GpuFloat32Vector4 vector)
        {
            return new  GpuFloat32Vector4(
                GpuFloat32.Exp(vector.X),
                GpuFloat32.Exp(vector.Y),
                GpuFloat32.Exp(vector.Z),
                GpuFloat32.Exp(vector.W)
            );
        }

        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector4 Equals(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return new GpuBoolVector4( 
                left.X == right.X,
                left.Y == right.Y,
                left.Z == right.Z,
                left.W == right.W
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AllEquals(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return left.X == right.X &
                   left.Y == right.Y &
                   left.Z == right.Z &
                   left.W == right.W;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AnyEquals(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return left.X == right.X |
                   left.Y == right.Y |
                   left.Z == right.Z |
                   left.W == right.W;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector4 MoreThan(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return new GpuBoolVector4(
                GpuFloat32.IsMoreThan(left.X, right.X),
                GpuFloat32.IsMoreThan(left.Y, right.Y),
                GpuFloat32.IsMoreThan(left.Z, right.Z),
                GpuFloat32.IsMoreThan(left.W, right.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AllMoreThan(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return GpuFloat32.IsMoreThan(left.X, right.X) & 
                   GpuFloat32.IsMoreThan(left.Y, right.Y) & 
                   GpuFloat32.IsMoreThan(left.Z, right.Z) & 
                   GpuFloat32.IsMoreThan(left.W, right.W);
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AnyMoreThan(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return GpuFloat32.IsMoreThan(left.X, right.X) | 
                   GpuFloat32.IsMoreThan(left.Y, right.Y) | 
                   GpuFloat32.IsMoreThan(left.Z, right.Z) | 
                   GpuFloat32.IsMoreThan(left.W, right.W);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector4 EqualOrMoreThan(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return new GpuBoolVector4(
                GpuFloat32.IsEqualOrMoreThan(left.X, right.X),
                GpuFloat32.IsEqualOrMoreThan(left.Y, right.Y),
                GpuFloat32.IsEqualOrMoreThan(left.Z, right.Z),
                GpuFloat32.IsEqualOrMoreThan(left.W, right.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AllEqualOrMoreThan(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return GpuFloat32.IsEqualOrMoreThan(left.X, right.X) & 
                   GpuFloat32.IsEqualOrMoreThan(left.Y, right.Y) & 
                   GpuFloat32.IsEqualOrMoreThan(left.Z, right.Z) & 
                   GpuFloat32.IsEqualOrMoreThan(left.W, right.W);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AnyEqualOrMoreThan(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return GpuFloat32.IsEqualOrMoreThan(left.X, right.X) | 
                   GpuFloat32.IsEqualOrMoreThan(left.Y, right.Y) | 
                   GpuFloat32.IsEqualOrMoreThan(left.Z, right.Z) | 
                   GpuFloat32.IsEqualOrMoreThan(left.W, right.W);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector4 LessThan(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return new GpuBoolVector4(
                GpuFloat32.IsLessThan(left.X, right.X),
                GpuFloat32.IsLessThan(left.Y, right.Y),
                GpuFloat32.IsLessThan(left.Z, right.Z),
                GpuFloat32.IsLessThan(left.W, right.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AllLessThan(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return GpuFloat32.IsLessThan(left.X, right.X) & 
                   GpuFloat32.IsLessThan(left.Y, right.Y) & 
                   GpuFloat32.IsLessThan(left.Z, right.Z) & 
                   GpuFloat32.IsLessThan(left.W, right.W);
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AnyLessThan(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return GpuFloat32.IsLessThan(left.X, right.X) | 
                   GpuFloat32.IsLessThan(left.Y, right.Y) | 
                   GpuFloat32.IsLessThan(left.Z, right.Z) | 
                   GpuFloat32.IsLessThan(left.W, right.W);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector4 EqualOrLessThan(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return new GpuBoolVector4(
                GpuFloat32.IsEqualOrLessThan(left.X, right.X),
                GpuFloat32.IsEqualOrLessThan(left.Y, right.Y),
                GpuFloat32.IsEqualOrLessThan(left.Z, right.Z),
                GpuFloat32.IsEqualOrLessThan(left.W, right.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AllEqualOrLessThan(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return GpuFloat32.IsEqualOrLessThan(left.X, right.X) & 
                   GpuFloat32.IsEqualOrLessThan(left.Y, right.Y) & 
                   GpuFloat32.IsEqualOrLessThan(left.Z, right.Z) & 
                   GpuFloat32.IsEqualOrLessThan(left.W, right.W);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AnyEqualOrLessThan(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return GpuFloat32.IsEqualOrLessThan(left.X, right.X) | 
                   GpuFloat32.IsEqualOrLessThan(left.Y, right.Y) | 
                   GpuFloat32.IsEqualOrLessThan(left.Z, right.Z) | 
                   GpuFloat32.IsEqualOrLessThan(left.W, right.W);
        }
        
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int IndexOf(GpuFloat32Vector4 vector, float value)
        {
            if (vector.X == value) return 0;
            if (vector.Y == value) return 1;
            if (vector.Z == value) return 2;
            if (vector.W == value) return 3;
            
            return -1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int LastIndexOf(GpuFloat32Vector4 vector, float value)
        {
            if (vector.W == value) return 3;
            if (vector.Z == value) return 2;
            if (vector.Y == value) return 1;
            if (vector.X == value) return 0;
            
            return -1;
        }

        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector4 IsInteger(GpuFloat32Vector4 vector)
        {
            return new GpuBoolVector4(
                GpuFloat32.IsInteger(vector.X),
                GpuFloat32.IsInteger(vector.Y),
                GpuFloat32.IsInteger(vector.Z),
                GpuFloat32.IsInteger(vector.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector4 IsEvenInteger(GpuFloat32Vector4 vector)
        {
            return new GpuBoolVector4(
                GpuFloat32.IsEvenInteger(vector.X),
                GpuFloat32.IsEvenInteger(vector.Y),
                GpuFloat32.IsEvenInteger(vector.Z),
                GpuFloat32.IsEvenInteger(vector.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector4 IsOddInteger(GpuFloat32Vector4 vector)
        {
            return new GpuBoolVector4(
                GpuFloat32.IsOddInteger(vector.X),
                GpuFloat32.IsOddInteger(vector.Y),
                GpuFloat32.IsOddInteger(vector.Z),
                GpuFloat32.IsOddInteger(vector.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector4 IsFinite(GpuFloat32Vector4 vector)
        {
            return new GpuBoolVector4(
                GpuFloat32.IsFinite(vector.X),
                GpuFloat32.IsFinite(vector.Y),
                GpuFloat32.IsFinite(vector.Z),
                GpuFloat32.IsFinite(vector.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector4 IsInfinity(GpuFloat32Vector4 vector)
        {
            return new GpuBoolVector4(
                GpuFloat32.IsInfinity(vector.X),
                GpuFloat32.IsInfinity(vector.Y),
                GpuFloat32.IsInfinity(vector.Z),
                GpuFloat32.IsInfinity(vector.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector4 IsNaN(GpuFloat32Vector4 vector)
        {
            return new GpuBoolVector4(
                GpuFloat32.IsNaN(vector.X),
                GpuFloat32.IsNaN(vector.Y),
                GpuFloat32.IsNaN(vector.Z),
                GpuFloat32.IsNaN(vector.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector4 IsNegative(GpuFloat32Vector4 vector)
        {
            return new GpuBoolVector4(
                GpuFloat32.IsNegative(vector.X),
                GpuFloat32.IsNegative(vector.Y),
                GpuFloat32.IsNegative(vector.Z),
                GpuFloat32.IsNegative(vector.W)
            );
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector4 IsPositive(GpuFloat32Vector4 vector)
        {
            return new GpuBoolVector4(
                GpuFloat32.IsPositive(vector.X),
                GpuFloat32.IsPositive(vector.Y),
                GpuFloat32.IsPositive(vector.Z),
                GpuFloat32.IsPositive(vector.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector4 IsNegativeInfinity(GpuFloat32Vector4 vector)
        {
            return new GpuBoolVector4(
                GpuFloat32.IsNegativeInfinity(vector.X),
                GpuFloat32.IsNegativeInfinity(vector.Y),
                GpuFloat32.IsNegativeInfinity(vector.Z),
                GpuFloat32.IsNegativeInfinity(vector.W)
            );
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector4 IsPositiveInfinity(GpuFloat32Vector4 vector)
        {
            return new GpuBoolVector4(
                GpuFloat32.IsPositiveInfinity(vector.X),
                GpuFloat32.IsPositiveInfinity(vector.Y),
                GpuFloat32.IsPositiveInfinity(vector.Z),
                GpuFloat32.IsPositiveInfinity(vector.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuBoolVector4 IsZero(GpuFloat32Vector4 vector)
        {
            return new GpuBoolVector4(
                GpuFloat32.IsZero(vector.X),
                GpuFloat32.IsZero(vector.Y),
                GpuFloat32.IsZero(vector.Z),
                GpuFloat32.IsZero(vector.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsNormalized(GpuFloat32Vector4 vector)
        {
            return GpuFloat32.IsZero(vector.LengthSquared() - 1f);
        }

        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Lerp(GpuFloat32Vector4 value1, GpuFloat32Vector4 value2, float amount)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.Lerp(value1.X, value2.X, amount),
                GpuFloat32.Lerp(value1.Y, value2.Y, amount),
                GpuFloat32.Lerp(value1.Z, value2.Z, amount),
                GpuFloat32.Lerp(value1.W, value2.W, amount)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Lerp(GpuFloat32Vector4 value1, GpuFloat32Vector4 value2, GpuFloat32Vector4 amount)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.Lerp(value1.X, value2.X, amount.X),
                GpuFloat32.Lerp(value1.Y, value2.Y, amount.Y),
                GpuFloat32.Lerp(value1.Z, value2.Z, amount.Z),
                GpuFloat32.Lerp(value1.W, value2.W, amount.W)
            );
        }
        
        /// <summary>
        /// Returns the interpolation factor (t) that would produce the specified value 
        /// when linearly interpolating between a start and end vector.
        /// </summary>
        /// <param name="start">The starting values.</param>
        /// <param name="end">The ending values.</param>
        /// <param name="value">The interpolated values.</param>
        /// <returns>A vector representing the interpolation factors (t) for each component.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 InverseLerp(GpuFloat32Vector4 start, GpuFloat32Vector4 end, GpuFloat32Vector4 value)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.InverseLerp(start.X, end.X, value.X),
                GpuFloat32.InverseLerp(start.Y, end.Y, value.Y),
                GpuFloat32.InverseLerp(start.Z, end.Z, value.Z),
                GpuFloat32.InverseLerp(start.W, end.W, value.W)
            );
        }
        
        /// <summary>
        /// Returns a point in 4D space defined by the barycentric coordinates of a triangle.
        /// </summary>
        /// <param name="value1">The first vertex of the triangle.</param>
        /// <param name="value2">The second vertex of the triangle.</param>
        /// <param name="value3">The third vertex of the triangle.</param>
        /// <param name="amount1">The weighting factor (U) toward the second vertex.</param>
        /// <param name="amount2">The weighting factor (V) toward the third vertex.</param>
        /// <returns>The interpolated vector.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Barycentric(GpuFloat32Vector4 value1, GpuFloat32Vector4 value2, GpuFloat32Vector4 value3, float amount1, float amount2)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.Barycentric(value1.X, value2.X, value3.X, amount1, amount2),
                GpuFloat32.Barycentric(value1.Y, value2.Y, value3.Y, amount1, amount2),
                GpuFloat32.Barycentric(value1.Z, value2.Z, value3.Z, amount1, amount2),
                GpuFloat32.Barycentric(value1.W, value2.W, value3.W, amount1, amount2)
            );
        }
        
        /// <summary>
        /// Performs a smooth Hermite interpolation between 0 and 1 when the given amount is between min and max.
        /// </summary>
        /// <param name="min">The minimum edge of the interpolation.</param>
        /// <param name="max">The maximum edge of the interpolation.</param>
        /// <param name="amount">The value to interpolate.</param>
        /// <returns>The smoothly interpolated vector.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 SmoothStep(GpuFloat32Vector4 min, GpuFloat32Vector4 max, GpuFloat32Vector4 amount)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.SmoothStep(min.X, max.X, amount.X),
                GpuFloat32.SmoothStep(min.Y, max.Y, amount.Y),
                GpuFloat32.SmoothStep(min.Z, max.Z, amount.Z),
                GpuFloat32.SmoothStep(min.W, max.W, amount.W)
            );
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Log(GpuFloat32Vector4 vector)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.Log(vector.X),
                GpuFloat32.Log(vector.Y),
                GpuFloat32.Log(vector.Z),
                GpuFloat32.Log(vector.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Log2(GpuFloat32Vector4 vector)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.Log2(vector.X),
                GpuFloat32.Log2(vector.Y),
                GpuFloat32.Log2(vector.Z),
                GpuFloat32.Log2(vector.W)
            );
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Max(GpuFloat32Vector4 value1, GpuFloat32Vector4 value2)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.Max(value1.X, value2.X),
                GpuFloat32.Max(value1.Y, value2.Y),
                GpuFloat32.Max(value1.Z, value2.Z),
                GpuFloat32.Max(value1.W, value2.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 MaxMagnitude(GpuFloat32Vector4 value1, GpuFloat32Vector4 value2)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.MaxMagnitude(value1.X, value2.X),
                GpuFloat32.MaxMagnitude(value1.Y, value2.Y),
                GpuFloat32.MaxMagnitude(value1.Z, value2.Z),
                GpuFloat32.MaxMagnitude(value1.W, value2.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Min(GpuFloat32Vector4 value1, GpuFloat32Vector4 value2)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.Min(value1.X, value2.X),
                GpuFloat32.Min(value1.Y, value2.Y),
                GpuFloat32.Min(value1.Z, value2.Z),
                GpuFloat32.Min(value1.W, value2.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 MinMagnitude(GpuFloat32Vector4 value1, GpuFloat32Vector4 value2)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.MinMagnitude(value1.X, value2.X),
                GpuFloat32.MinMagnitude(value1.Y, value2.Y),
                GpuFloat32.MinMagnitude(value1.Z, value2.Z),
                GpuFloat32.MinMagnitude(value1.W, value2.W)
            );
        }

        /// <summary>Returns a new vector whose values are the product of each pair of elements in two specified vectors.</summary>
        /// <param name="vector1">The first vector.</param>
        /// <param name="vector2">The second vector.</param>
        /// <returns>The element-wise product vector.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Multiply(GpuFloat32Vector4 vector1, GpuFloat32Vector4 vector2)
        {
            return new GpuFloat32Vector4(
                vector1.X * vector2.X,
                vector1.Y * vector2.Y,
                vector1.Z * vector2.Z,
                vector1.W * vector2.W
            );
        }

        /// <summary>Multiplies a vector by a specified scalar.</summary>
        /// <param name="vector">The vector to multiply.</param>
        /// <param name="value">The scalar value.</param>
        /// <returns>The scaled vector.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Multiply(GpuFloat32Vector4 vector, float value)
        {
            return new GpuFloat32Vector4(
                vector.X * value,
                vector.Y * value,
                vector.Z * value,
                vector.W * value
            );
        }

        /// <summary>Multiplies a scalar value by a specified vector.</summary>
        /// <param name="value">The scaled value.</param>
        /// <param name="vector">The vector.</param>
        /// <returns>The scaled vector.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Multiply(float value, GpuFloat32Vector4 vector)
        {
            return new GpuFloat32Vector4(
                value * vector.X,
                value * vector.Y,
                value * vector.Z,
                value * vector.W
            );
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 MultiplyAdd(GpuFloat32Vector4 a, GpuFloat32Vector4 b, GpuFloat32Vector4 c)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.FusedMultiplyAdd(a.X, b.X, c.X),
                GpuFloat32.FusedMultiplyAdd(a.Y, b.Y, c.Y),
                GpuFloat32.FusedMultiplyAdd(a.Z, b.Z, c.Z),
                GpuFloat32.FusedMultiplyAdd(a.W, b.W, c.W)
            );
        }
        
        /// <summary>Negates a specified vector.</summary>
        /// <param name="value">The vector to negate.</param>
        /// <returns>The negated vector.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Negate(GpuFloat32Vector4 value)
        {
            return new GpuFloat32Vector4(-value.X, -value.Y, -value.Z, -value.W);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool None(GpuFloat32Vector4 vector, float value)
        {
            return vector.X != value & vector.Y != value & vector.Z != value & vector.W != value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 OnesComplement(GpuFloat32Vector4 vector)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.OnesComplement(vector.X),
                GpuFloat32.OnesComplement(vector.Y),
                GpuFloat32.OnesComplement(vector.Z),
                GpuFloat32.OnesComplement(vector.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Round(GpuFloat32Vector4 vector)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.Round(vector.X),
                GpuFloat32.Round(vector.Y),
                GpuFloat32.Round(vector.Z),
                GpuFloat32.Round(vector.W)
            );
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Round(GpuFloat32Vector4 vector, MidpointRounding mode)
        {
            return new GpuFloat32Vector4(
                MathF.Round(vector.X, mode),
                GpuFloat32.Round(vector.Y),
                GpuFloat32.Round(vector.Z),
                GpuFloat32.Round(vector.W)
            );
        }

        /// <summary>Creates a new vector by selecting values from an input vector using a set of indices.</summary>
        /// <param name="vector">The input vector from which values are selected.</param>
        /// <param name="xIndex">The index used to select a value from <paramref name="vector" /> to be used as the value of <see cref="X" /> in the result.</param>
        /// <param name="yIndex">The index used to select a value from <paramref name="vector" /> to be used as the value of <see cref="Y" /> in the result</param>
        /// <param name="zIndex">The index used to select a value from <paramref name="vector" /> to be used as the value of <see cref="Z" /> in the result</param>
        /// <param name="wIndex">The index used to select a value from <paramref name="vector" /> to be used as the value of <see cref="W" /> in the result</param>
        /// <returns>A new vector containing the values from <paramref name="vector" /> selected by the given indices.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Shuffle(GpuFloat32Vector4 vector, byte xIndex, byte yIndex, byte zIndex, byte wIndex)
        {
            return new GpuFloat32Vector4(
                vector[xIndex],
                vector[yIndex],
                vector[zIndex],
                vector[wIndex]
            );
        }
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static (GpuFloat32Vector4 Cos, GpuFloat32Vector4 Sin) CosSin(GpuFloat32Vector4 vector)
        {
            return (Cos(vector), Sin(vector));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static (GpuFloat32Vector4 Sin, GpuFloat32Vector4 Cos) SinCos(GpuFloat32Vector4 vector)
        {
            return (Sin(vector), Cos(vector));
        }

        /// <summary>Returns a vector whose elements are the square root of each of a specified vector's elements.</summary>
        /// <param name="vector">A vector.</param>
        /// <returns>The square root vector.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 SquareRoot(GpuFloat32Vector4 vector)
        {
            return new GpuFloat32Vector4(
                GpuFloat32.SquareRoot(vector.X),
                GpuFloat32.SquareRoot(vector.Y),
                GpuFloat32.SquareRoot(vector.Z),
                GpuFloat32.SquareRoot(vector.W)
            );
        }

        /// <summary>Subtracts the second vector from the first.</summary>
        /// <param name="left">The first vector.</param>
        /// <param name="right">The second vector.</param>
        /// <returns>The difference vector.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Subtract(GpuFloat32Vector4 left, GpuFloat32Vector4 right)
        {
            return new GpuFloat32Vector4(
                left.X - right.X,
                left.Y - right.Y,
                left.Z - right.Z,
                left.W - right.W
            );
        }


        /// <summary>Transforms a four-dimensional vector by a specified 4x4 matrix.</summary>
        /// <param name="vector">The vector to transform.</param>
        /// <param name="matrix">The transformation matrix.</param>
        /// <returns>The transformed vector.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Transform(GpuFloat32Vector4 vector, GpuMatrix4X4 matrix)
        {
            return new GpuFloat32Vector4(
                (vector.X * matrix.M11) + (vector.Y * matrix.M21) + (vector.Z * matrix.M31) + (vector.W * matrix.M41),
                (vector.X * matrix.M12) + (vector.Y * matrix.M22) + (vector.Z * matrix.M32) + (vector.W * matrix.M42),
                (vector.X * matrix.M13) + (vector.Y * matrix.M23) + (vector.Z * matrix.M33) + (vector.W * matrix.M43),
                (vector.X * matrix.M14) + (vector.Y * matrix.M24) + (vector.Z * matrix.M34) + (vector.W * matrix.M44)
            );
        }

        /// <summary>Transforms a four-dimensional vector by the specified Quaternion rotation value.</summary>
        /// <param name="value">The vector to rotate.</param>
        /// <param name="rotation">The rotation to apply.</param>
        /// <returns>The transformed vector.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GpuFloat32Vector4 Transform(GpuFloat32Vector4 value, GpuQuaternion rotation)
        {
            // Pre-calculate common rotation values to avoid redundant multiplications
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
                value.X * (1.0f - yy2 - zz2) + value.Y * (xy2 - wz2) + value.Z * (xz2 + wy2),
                value.X * (xy2 + wz2) + value.Y * (1.0f - xx2 - zz2) + value.Z * (yz2 - wx2),
                value.X * (xz2 - wy2) + value.Y * (yz2 + wx2) + value.Z * (1.0f - xx2 - yy2),
                value.W
            );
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
            return GpuFloat32.IsZero(Length() - 1f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNormalized(float tolerance)
        {
            return GpuFloat32.IsZero(Length() - 1f, tolerance);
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

        /// <summary>Copies the elements of the vector to a specified array.</summary>
        /// <param name="array">The destination array.</param>
        /// <remarks><paramref name="array" /> must have at least four elements. The method copies the vector's elements starting at index 0.</remarks>
        /// <exception cref="NullReferenceException"><paramref name="array" /> is <see langword="null" />.</exception>
        /// <exception cref="ArgumentException">The number of elements in the current instance is greater than in the array.</exception>
        /// <exception cref="RankException"><paramref name="array" /> is multidimensional.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo(float[] array)
        {
            array[0] = X;
            array[1] = Y;
            array[2] = Z;
            array[3] = W;
        }

        /// <summary>Copies the elements of the vector to a specified array starting at a specified index position.</summary>
        /// <param name="array">The destination array.</param>
        /// <param name="index">The index at which to copy the first element of the vector.</param>
        /// <remarks><paramref name="array" /> must have a sufficient number of elements to accommodate the four vector elements. In other words, elements <paramref name="index" /> through <paramref name="index" /> + 3 must already exist in <paramref name="array" />.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo(float[] array, int index)
        {
            array[index] = X;
            array[index + 1] = Y;
            array[index + 2] = Z;
            array[index + 3] = W;
        }

        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Normalize()
        {
            float sqLength = LengthSquared();
            return GpuFloat32.IsZero(sqLength) ? Zero : this / GpuFloat32.Sqrt(sqLength);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Normalize(float tolerance)
        {
            float sqLength = LengthSquared();
            return sqLength <= tolerance ? Zero : this / GpuFloat32.Sqrt(sqLength);
        }
        
        /// <summary>Returns the sum of all four components.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Sum() => X + Y + Z + W;

        /// <summary>Returns a vector whose elements are the absolute values of this vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Abs()
            => new GpuFloat32Vector4(
                GpuFloat32.Abs(X),
                GpuFloat32.Abs(Y),
                GpuFloat32.Abs(Z),
                GpuFloat32.Abs(W)
            );

        /// <summary>Clamps each element of this vector between the corresponding elements of min and max.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Clamp(GpuFloat32Vector4 min, GpuFloat32Vector4 max)
            => new GpuFloat32Vector4(
                GpuFloat32.Clamp(X, min.X, max.X),
                GpuFloat32.Clamp(Y, min.Y, max.Y),
                GpuFloat32.Clamp(Z, min.Z, max.Z),
                GpuFloat32.Clamp(W, min.W, max.W)
            );

        /// <summary>Adds another vector to this one.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Add(GpuFloat32Vector4 other)
            => new GpuFloat32Vector4(X + other.X, Y + other.Y, Z + other.Z, W + other.W);

        /// <summary>Copies the sign of each element of the sign vector to this vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 CopySign(GpuFloat32Vector4 sign)
            => new GpuFloat32Vector4(
                GpuFloat32.CopySign(X, sign.X),
                GpuFloat32.CopySign(Y, sign.Y),
                GpuFloat32.CopySign(Z, sign.Z),
                GpuFloat32.CopySign(W, sign.W)
            );

        /// <summary>Computes the hypotenuse (sqrt(a²+b²)) element-wise with another vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Hypot(GpuFloat32Vector4 other)
            => new GpuFloat32Vector4(
                GpuFloat32.Hypot(X, other.X),
                GpuFloat32.Hypot(Y, other.Y),
                GpuFloat32.Hypot(Z, other.Z),
                GpuFloat32.Hypot(W, other.W)
            );

        /// <summary>Computes the dot product of this vector and another.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Dot(GpuFloat32Vector4 other)
            => X * other.X + Y * other.Y + Z * other.Z + W * other.W;

        /// <summary>Computes the cross product of this vector and another (homogeneous coordinates).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Cross(GpuFloat32Vector4 other)
            => new GpuFloat32Vector4(
                Y * other.Z - Z * other.Y,
                Z * other.X - X * other.Z,
                X * other.Y - Y * other.X,
                W * other.W
            );

        /// <summary>Computes the Euclidean distance from this point to another.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float DistanceTo(GpuFloat32Vector4 other)
        {
            float dx = other.X - X;
            float dy = other.Y - Y;
            float dz = other.Z - Z;
            float dw = other.W - W;
            return GpuFloat32.Sqrt(dx * dx + dy * dy + dz * dz + dw * dw);
        }

        /// <summary>Computes the squared Euclidean distance from this point to another.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float DistanceSquaredTo(GpuFloat32Vector4 other)
        {
            float dx = other.X - X;
            float dy = other.Y - Y;
            float dz = other.Z - Z;
            float dw = other.W - W;
            return dx * dx + dy * dy + dz * dz + dw * dw;
        }

        /// <summary>Converts each element from degrees to radians.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 DegreesToRadians()
            => new GpuFloat32Vector4(
                GpuFloat32.DegreesToRadians(X),
                GpuFloat32.DegreesToRadians(Y),
                GpuFloat32.DegreesToRadians(Z),
                GpuFloat32.DegreesToRadians(W)
            );

        /// <summary>Converts each element from radians to degrees.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 RadiansToDegrees()
            => new GpuFloat32Vector4(
                GpuFloat32.RadiansToDegrees(X),
                GpuFloat32.RadiansToDegrees(Y),
                GpuFloat32.RadiansToDegrees(Z),
                GpuFloat32.RadiansToDegrees(W)
            );

        /// <summary>Computes the cosine of each element.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Cos()
            => new GpuFloat32Vector4(
                GpuFloat32.Cos(X),
                GpuFloat32.Cos(Y),
                GpuFloat32.Cos(Z),
                GpuFloat32.Cos(W)
            );

        /// <summary>Computes the sine of each element.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Sin()
            => new GpuFloat32Vector4(
                GpuFloat32.Sin(X),
                GpuFloat32.Sin(Y),
                GpuFloat32.Sin(Z),
                GpuFloat32.Sin(W)
            );

        /// <summary>Returns true if all elements equal the given value.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool All(float value) => X == value & Y == value & Z == value & W == value;

        /// <summary>Returns true if at least one element equals the given value.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Any(float value) => X == value | Y == value | Z == value | W == value;

        /// <summary>Performs a bitwise AND NOT with another vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 BitwiseAndNot(GpuFloat32Vector4 other)
            => new GpuFloat32Vector4(
                GpuFloat32.BitwiseAndNot(X, other.X),
                GpuFloat32.BitwiseAndNot(Y, other.Y),
                GpuFloat32.BitwiseAndNot(Z, other.Z),
                GpuFloat32.BitwiseAndNot(W, other.W)
            );

        /// <summary>Performs a bitwise AND with another vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 BitwiseAnd(GpuFloat32Vector4 other)
            => new GpuFloat32Vector4(
                GpuFloat32.BitwiseAnd(X, other.X),
                GpuFloat32.BitwiseAnd(Y, other.Y),
                GpuFloat32.BitwiseAnd(Z, other.Z),
                GpuFloat32.BitwiseAnd(W, other.W)
            );

        /// <summary>Performs a bitwise OR with another vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 BitwiseOr(GpuFloat32Vector4 other)
            => new GpuFloat32Vector4(
                GpuFloat32.BitwiseOr(X, other.X),
                GpuFloat32.BitwiseOr(Y, other.Y),
                GpuFloat32.BitwiseOr(Z, other.Z),
                GpuFloat32.BitwiseOr(W, other.W)
            );

        /// <summary>Divides this vector by another (element-wise).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Divide(GpuFloat32Vector4 divisor)
            => new GpuFloat32Vector4(X / divisor.X, Y / divisor.Y, Z / divisor.Z, W / divisor.W);

        /// <summary>Divides this vector by a scalar.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Divide(float divisor)
            => new GpuFloat32Vector4(X / divisor, Y / divisor, Z / divisor, W / divisor);

        /// <summary>Computes e^x for each element.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Exp()
            => new GpuFloat32Vector4(
                GpuFloat32.Exp(X),
                GpuFloat32.Exp(Y),
                GpuFloat32.Exp(Z),
                GpuFloat32.Exp(W)
            );

        /// <summary>Element-wise equality comparison returning a boolean vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector4 ElementWiseEquals(GpuFloat32Vector4 other)
            => new GpuBoolVector4(X == other.X, Y == other.Y, Z == other.Z, W == other.W);

        /// <summary>Returns true if any element equals the corresponding element in the other vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AnyEquals(GpuFloat32Vector4 other)
            => X == other.X | Y == other.Y | Z == other.Z | W == other.W;

        /// <summary>Element-wise greater-than comparison.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector4 MoreThan(GpuFloat32Vector4 other)
            => new GpuBoolVector4(
                GpuFloat32.IsMoreThan(X, other.X),
                GpuFloat32.IsMoreThan(Y, other.Y),
                GpuFloat32.IsMoreThan(Z, other.Z),
                GpuFloat32.IsMoreThan(W, other.W)
            );

        /// <summary>Returns true if all elements are greater than the corresponding elements in the other vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AllMoreThan(GpuFloat32Vector4 other)
            => GpuFloat32.IsMoreThan(X, other.X)
            & GpuFloat32.IsMoreThan(Y, other.Y)
            & GpuFloat32.IsMoreThan(Z, other.Z)
            & GpuFloat32.IsMoreThan(W, other.W);

        /// <summary>Returns true if any element is greater than the corresponding element in the other vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AnyMoreThan(GpuFloat32Vector4 other)
            => GpuFloat32.IsMoreThan(X, other.X)
            | GpuFloat32.IsMoreThan(Y, other.Y)
            | GpuFloat32.IsMoreThan(Z, other.Z)
            | GpuFloat32.IsMoreThan(W, other.W);

        /// <summary>Element-wise greater-than-or-equal comparison.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector4 EqualOrMoreThan(GpuFloat32Vector4 other)
            => new GpuBoolVector4(
                GpuFloat32.IsEqualOrMoreThan(X, other.X),
                GpuFloat32.IsEqualOrMoreThan(Y, other.Y),
                GpuFloat32.IsEqualOrMoreThan(Z, other.Z),
                GpuFloat32.IsEqualOrMoreThan(W, other.W)
            );

        /// <summary>Returns true if all elements are greater than or equal to the corresponding elements in the other vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AllEqualOrMoreThan(GpuFloat32Vector4 other)
            => GpuFloat32.IsEqualOrMoreThan(X, other.X)
            & GpuFloat32.IsEqualOrMoreThan(Y, other.Y)
            & GpuFloat32.IsEqualOrMoreThan(Z, other.Z)
            & GpuFloat32.IsEqualOrMoreThan(W, other.W);

        /// <summary>Returns true if any element is greater than or equal to the corresponding element in the other vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AnyEqualOrMoreThan(GpuFloat32Vector4 other)
            => GpuFloat32.IsEqualOrMoreThan(X, other.X)
            | GpuFloat32.IsEqualOrMoreThan(Y, other.Y)
            | GpuFloat32.IsEqualOrMoreThan(Z, other.Z)
            | GpuFloat32.IsEqualOrMoreThan(W, other.W);

        /// <summary>Element-wise less-than comparison.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector4 LessThan(GpuFloat32Vector4 other)
            => new GpuBoolVector4(
                GpuFloat32.IsLessThan(X, other.X),
                GpuFloat32.IsLessThan(Y, other.Y),
                GpuFloat32.IsLessThan(Z, other.Z),
                GpuFloat32.IsLessThan(W, other.W)
            );

        /// <summary>Returns true if all elements are less than the corresponding elements in the other vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AllLessThan(GpuFloat32Vector4 other)
            => GpuFloat32.IsLessThan(X, other.X)
            & GpuFloat32.IsLessThan(Y, other.Y)
            & GpuFloat32.IsLessThan(Z, other.Z)
            & GpuFloat32.IsLessThan(W, other.W);

        /// <summary>Returns true if any element is less than the corresponding element in the other vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AnyLessThan(GpuFloat32Vector4 other)
            => GpuFloat32.IsLessThan(X, other.X)
            | GpuFloat32.IsLessThan(Y, other.Y)
            | GpuFloat32.IsLessThan(Z, other.Z)
            | GpuFloat32.IsLessThan(W, other.W);

        /// <summary>Element-wise less-than-or-equal comparison.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector4 EqualOrLessThan(GpuFloat32Vector4 other)
            => new GpuBoolVector4(
                GpuFloat32.IsEqualOrLessThan(X, other.X),
                GpuFloat32.IsEqualOrLessThan(Y, other.Y),
                GpuFloat32.IsEqualOrLessThan(Z, other.Z),
                GpuFloat32.IsEqualOrLessThan(W, other.W)
            );

        /// <summary>Returns true if all elements are less than or equal to the corresponding elements in the other vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AllEqualOrLessThan(GpuFloat32Vector4 other)
            => GpuFloat32.IsEqualOrLessThan(X, other.X)
            & GpuFloat32.IsEqualOrLessThan(Y, other.Y)
            & GpuFloat32.IsEqualOrLessThan(Z, other.Z)
            & GpuFloat32.IsEqualOrLessThan(W, other.W);

        /// <summary>Returns true if any element is less than or equal to the corresponding element in the other vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AnyEqualOrLessThan(GpuFloat32Vector4 other)
            => GpuFloat32.IsEqualOrLessThan(X, other.X)
            | GpuFloat32.IsEqualOrLessThan(Y, other.Y)
            | GpuFloat32.IsEqualOrLessThan(Z, other.Z)
            | GpuFloat32.IsEqualOrLessThan(W, other.W);

        /// <summary>Element-wise check for integer values.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector4 IsInteger()
            => new GpuBoolVector4(
                GpuFloat32.IsInteger(X),
                GpuFloat32.IsInteger(Y),
                GpuFloat32.IsInteger(Z),
                GpuFloat32.IsInteger(W)
            );

        /// <summary>Element-wise check for even integer values.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector4 IsEvenInteger()
            => new GpuBoolVector4(
                GpuFloat32.IsEvenInteger(X),
                GpuFloat32.IsEvenInteger(Y),
                GpuFloat32.IsEvenInteger(Z),
                GpuFloat32.IsEvenInteger(W)
            );

        /// <summary>Element-wise check for odd integer values.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector4 IsOddInteger()
            => new GpuBoolVector4(
                GpuFloat32.IsOddInteger(X),
                GpuFloat32.IsOddInteger(Y),
                GpuFloat32.IsOddInteger(Z),
                GpuFloat32.IsOddInteger(W)
            );

        /// <summary>Element-wise check for finite values.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector4 IsFinite()
            => new GpuBoolVector4(
                GpuFloat32.IsFinite(X),
                GpuFloat32.IsFinite(Y),
                GpuFloat32.IsFinite(Z),
                GpuFloat32.IsFinite(W)
            );

        /// <summary>Element-wise check for infinity.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector4 IsInfinity()
            => new GpuBoolVector4(
                GpuFloat32.IsInfinity(X),
                GpuFloat32.IsInfinity(Y),
                GpuFloat32.IsInfinity(Z),
                GpuFloat32.IsInfinity(W)
            );

        /// <summary>Element-wise check for NaN.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector4 IsNaN()
            => new GpuBoolVector4(
                GpuFloat32.IsNaN(X),
                GpuFloat32.IsNaN(Y),
                GpuFloat32.IsNaN(Z),
                GpuFloat32.IsNaN(W)
            );

        /// <summary>Element-wise check for negative values.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector4 IsNegative()
            => new GpuBoolVector4(
                GpuFloat32.IsNegative(X),
                GpuFloat32.IsNegative(Y),
                GpuFloat32.IsNegative(Z),
                GpuFloat32.IsNegative(W)
            );

        /// <summary>Element-wise check for positive values.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector4 IsPositive()
            => new GpuBoolVector4(
                GpuFloat32.IsPositive(X),
                GpuFloat32.IsPositive(Y),
                GpuFloat32.IsPositive(Z),
                GpuFloat32.IsPositive(W)
            );

        /// <summary>Element-wise check for negative infinity.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector4 IsNegativeInfinity()
            => new GpuBoolVector4(
                GpuFloat32.IsNegativeInfinity(X),
                GpuFloat32.IsNegativeInfinity(Y),
                GpuFloat32.IsNegativeInfinity(Z),
                GpuFloat32.IsNegativeInfinity(W)
            );

        /// <summary>Element-wise check for positive infinity.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuBoolVector4 IsPositiveInfinity()
            => new GpuBoolVector4(
                GpuFloat32.IsPositiveInfinity(X),
                GpuFloat32.IsPositiveInfinity(Y),
                GpuFloat32.IsPositiveInfinity(Z),
                GpuFloat32.IsPositiveInfinity(W)
            );

        /// <summary>Linearly interpolates this vector towards another by a scalar amount.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Lerp(GpuFloat32Vector4 end, float amount)
            => new GpuFloat32Vector4(
                GpuFloat32.Lerp(X, end.X, amount),
                GpuFloat32.Lerp(Y, end.Y, amount),
                GpuFloat32.Lerp(Z, end.Z, amount),
                GpuFloat32.Lerp(W, end.W, amount)
            );

        /// <summary>Linearly interpolates this vector towards another by a per‑component amount.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Lerp(GpuFloat32Vector4 end, GpuFloat32Vector4 amount)
            => new GpuFloat32Vector4(
                GpuFloat32.Lerp(X, end.X, amount.X),
                GpuFloat32.Lerp(Y, end.Y, amount.Y),
                GpuFloat32.Lerp(Z, end.Z, amount.Z),
                GpuFloat32.Lerp(W, end.W, amount.W)
            );

        /// <summary>Computes the interpolation factor (t) that would produce the given value when interpolating from this vector to the end.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 InverseLerp(GpuFloat32Vector4 end, GpuFloat32Vector4 value)
            => new GpuFloat32Vector4(
                GpuFloat32.InverseLerp(X, end.X, value.X),
                GpuFloat32.InverseLerp(Y, end.Y, value.Y),
                GpuFloat32.InverseLerp(Z, end.Z, value.Z),
                GpuFloat32.InverseLerp(W, end.W, value.W)
            );

        /// <summary>Performs barycentric interpolation using this vector as the first vertex.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Barycentric(GpuFloat32Vector4 value2, GpuFloat32Vector4 value3, float amount1, float amount2)
            => new GpuFloat32Vector4(
                GpuFloat32.Barycentric(X, value2.X, value3.X, amount1, amount2),
                GpuFloat32.Barycentric(Y, value2.Y, value3.Y, amount1, amount2),
                GpuFloat32.Barycentric(Z, value2.Z, value3.Z, amount1, amount2),
                GpuFloat32.Barycentric(W, value2.W, value3.W, amount1, amount2)
            );

        /// <summary>Computes the natural logarithm of each element.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Log()
            => new GpuFloat32Vector4(
                GpuFloat32.Log(X),
                GpuFloat32.Log(Y),
                GpuFloat32.Log(Z),
                GpuFloat32.Log(W)
            );

        /// <summary>Computes the base‑2 logarithm of each element.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Log2()
            => new GpuFloat32Vector4(
                GpuFloat32.Log2(X),
                GpuFloat32.Log2(Y),
                GpuFloat32.Log2(Z),
                GpuFloat32.Log2(W)
            );

        /// <summary>Element-wise maximum with another vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Max(GpuFloat32Vector4 other)
            => new GpuFloat32Vector4(
                GpuFloat32.Max(X, other.X),
                GpuFloat32.Max(Y, other.Y),
                GpuFloat32.Max(Z, other.Z),
                GpuFloat32.Max(W, other.W)
            );

        /// <summary>Element-wise maximum magnitude with another vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 MaxMagnitude(GpuFloat32Vector4 other)
            => new GpuFloat32Vector4(
                GpuFloat32.MaxMagnitude(X, other.X),
                GpuFloat32.MaxMagnitude(Y, other.Y),
                GpuFloat32.MaxMagnitude(Z, other.Z),
                GpuFloat32.MaxMagnitude(W, other.W)
            );

        /// <summary>Element-wise minimum with another vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Min(GpuFloat32Vector4 other)
            => new GpuFloat32Vector4(
                GpuFloat32.Min(X, other.X),
                GpuFloat32.Min(Y, other.Y),
                GpuFloat32.Min(Z, other.Z),
                GpuFloat32.Min(W, other.W)
            );

        /// <summary>Element-wise minimum magnitude with another vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 MinMagnitude(GpuFloat32Vector4 other)
            => new GpuFloat32Vector4(
                GpuFloat32.MinMagnitude(X, other.X),
                GpuFloat32.MinMagnitude(Y, other.Y),
                GpuFloat32.MinMagnitude(Z, other.Z),
                GpuFloat32.MinMagnitude(W, other.W)
            );

        /// <summary>Element-wise multiplication with another vector.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Multiply(GpuFloat32Vector4 other)
            => new GpuFloat32Vector4(X * other.X, Y * other.Y, Z * other.Z, W * other.W);

        /// <summary>Scales this vector by a scalar.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Multiply(float scalar)
            => new GpuFloat32Vector4(X * scalar, Y * scalar, Z * scalar, W * scalar);

        /// <summary>Performs a fused multiply‑add: (this * b) + c.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 MultiplyAdd(GpuFloat32Vector4 b, GpuFloat32Vector4 c)
            => new GpuFloat32Vector4(
                GpuFloat32.FusedMultiplyAdd(X, b.X, c.X),
                GpuFloat32.FusedMultiplyAdd(Y, b.Y, c.Y),
                GpuFloat32.FusedMultiplyAdd(Z, b.Z, c.Z),
                GpuFloat32.FusedMultiplyAdd(W, b.W, c.W)
            );

        /// <summary>Negates all elements.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Negate()
            => new GpuFloat32Vector4(-X, -Y, -Z, -W);

        /// <summary>Returns true if no element equals the given value.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool None(float value) => X != value & Y != value & Z != value & W != value;

        /// <summary>Computes the bitwise ones complement of each element.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 OnesComplement()
            => new GpuFloat32Vector4(
                GpuFloat32.OnesComplement(X),
                GpuFloat32.OnesComplement(Y),
                GpuFloat32.OnesComplement(Z),
                GpuFloat32.OnesComplement(W)
            );

        /// <summary>Rounds each element to the nearest integer using default rounding.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Round()
            => new GpuFloat32Vector4(
                GpuFloat32.Round(X),
                GpuFloat32.Round(Y),
                GpuFloat32.Round(Z),
                GpuFloat32.Round(W)
            );

        /// <summary>Rounds each element using the specified midpoint rounding mode.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Round(MidpointRounding mode)
            => new GpuFloat32Vector4(
                MathF.Round(X, mode),
                MathF.Round(Y, mode),
                MathF.Round(Z, mode),
                MathF.Round(W, mode)
            );

        /// <summary>Shuffles elements of this vector according to the given indices.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Shuffle(byte xIndex, byte yIndex, byte zIndex, byte wIndex)
            => new GpuFloat32Vector4(
                this[xIndex],
                this[yIndex],
                this[zIndex],
                this[wIndex]
            );

        /// <summary>Computes both cosine and sine of each element (returns (Cos, Sin)).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (GpuFloat32Vector4 Cos, GpuFloat32Vector4 Sin) CosSin()
            => (Cos(), Sin());

        /// <summary>Computes both sine and cosine of each element (returns (Sin, Cos)).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (GpuFloat32Vector4 Sin, GpuFloat32Vector4 Cos) SinCos()
            => (Sin(), Cos());

        /// <summary>Computes the square root of each element.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 SquareRoot()
            => new GpuFloat32Vector4(
                GpuFloat32.SquareRoot(X),
                GpuFloat32.SquareRoot(Y),
                GpuFloat32.SquareRoot(Z),
                GpuFloat32.SquareRoot(W)
            );

        /// <summary>Subtracts another vector from this one.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Subtract(GpuFloat32Vector4 other)
            => new GpuFloat32Vector4(X - other.X, Y - other.Y, Z - other.Z, W - other.W);

        /// <summary>Transforms this vector by a 4x4 matrix.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Transform(GpuMatrix4X4 matrix)
            => new GpuFloat32Vector4(
                X * matrix.M11 + Y * matrix.M21 + Z * matrix.M31 + W * matrix.M41,
                X * matrix.M12 + Y * matrix.M22 + Z * matrix.M32 + W * matrix.M42,
                X * matrix.M13 + Y * matrix.M23 + Z * matrix.M33 + W * matrix.M43,
                X * matrix.M14 + Y * matrix.M24 + Z * matrix.M34 + W * matrix.M44
            );

        /// <summary>Rotates this vector by a quaternion (the W component is preserved).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuFloat32Vector4 Transform(GpuQuaternion rotation)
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
                X * (1.0f - yy2 - zz2) + Y * (xy2 - wz2) + Z * (xz2 + wy2),
                X * (xy2 + wz2) + Y * (1.0f - xx2 - zz2) + Z * (yz2 - wx2),
                X * (xz2 - wy2) + Y * (yz2 + wx2) + Z * (1.0f - xx2 - yy2),
                W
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


        /// <summary>Returns a value that indicates whether this instance and another vector are equal.</summary>
        /// <param name="other">The other vector.</param>
        /// <returns><see langword="true" /> if the two vectors are equal; otherwise, <see langword="false" />.</returns>
        /// <remarks>Two vectors are equal if their <see cref="X" />, <see cref="Y" />, <see cref="Z" />, and <see cref="W" /> elements are equal.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(GpuFloat32Vector4 other)
        {
            return X == other.X &
                   Y == other.Y &
                   Z == other.Z &
                   W == other.W;
        }

        /// <summary>Returns a value that indicates whether this instance and a specified object are equal.</summary>
        /// <param name="obj">The object to compare with the current instance.</param>
        /// <returns><see langword="true" /> if the current instance and <paramref name="obj" /> are equal; otherwise, <see langword="false" />. If <paramref name="obj" /> is <see langword="null" />, the method returns <see langword="false" />.</returns>
        /// <remarks>The current instance and <paramref name="obj" /> are equal if <paramref name="obj" /> is a <see cref="GpuFloat32Vector4" /> object and their corresponding elements are equal.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override bool Equals([NotNullWhen(true)] object? obj)
        {
            if (obj is GpuFloat32Vector4 other)
                return Equals(other);
            
            return false;
        }

        /// <summary>Returns the hash code for this instance.</summary>
        /// <returns>The hash code.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode()
        {
            return HashCode.Combine(X, Y, Z, W);
        }

        /// <summary>Returns the length of this vector object.</summary>
        /// <returns>The vector's length.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Length() => GpuFloat32.Sqrt(X * X + Y * Y + Z * Z + W * W);

        /// <summary>Returns the length of the vector squared.</summary>
        /// <returns>The vector's length squared.</returns>
        /// <remarks>This operation offers better performance than a call to the Length method.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float LengthSquared() => X * X + Y * Y + Z * Z + W * W;

        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public GpuQuaternion ToQuaternion() => new GpuQuaternion(X, Y, Z, W);
        
        
        public override string ToString() => ToString("G", CultureInfo.CurrentCulture);

        public string ToString([StringSyntax(StringSyntaxAttribute.NumericFormat)] string? format) =>
            ToString(format, CultureInfo.CurrentCulture);

        public string ToString([StringSyntax(StringSyntaxAttribute.NumericFormat)] string? format, IFormatProvider? formatProvider)
        {
            string decimalSeparator = NumberFormatInfo.GetInstance(formatProvider).NumberDecimalSeparator;
            string separator = decimalSeparator == "," ? ";" : ",";

            DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(literalLength: 6 + 3 * separator.Length, formattedCount: 4, formatProvider, stackalloc char[256]);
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
