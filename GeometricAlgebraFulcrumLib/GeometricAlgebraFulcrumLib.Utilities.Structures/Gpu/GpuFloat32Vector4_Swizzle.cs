using System.Runtime.CompilerServices;

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

public readonly partial struct GpuFloat32Vector4
{
    // ------------------------------------------------------------------------
    // 2-element swizzles (GpuFloat32Vector2)
    // ------------------------------------------------------------------------

    public GpuFloat32Vector2 Xx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector2(X, X);
    }

    public GpuFloat32Vector2 Xy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector2(X, Y);
    }

    public GpuFloat32Vector2 Xz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector2(X, Z);
    }

    public GpuFloat32Vector2 Xw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector2(X, W);
    }

    public GpuFloat32Vector2 Yx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector2(Y, X);
    }

    public GpuFloat32Vector2 Yy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector2(Y, Y);
    }

    public GpuFloat32Vector2 Yz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector2(Y, Z);
    }

    public GpuFloat32Vector2 Yw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector2(Y, W);
    }

    public GpuFloat32Vector2 Zx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector2(Z, X);
    }

    public GpuFloat32Vector2 Zy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector2(Z, Y);
    }

    public GpuFloat32Vector2 Zz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector2(Z, Z);
    }

    public GpuFloat32Vector2 Zw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector2(Z, W);
    }

    public GpuFloat32Vector2 Wx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector2(W, X);
    }

    public GpuFloat32Vector2 Wy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector2(W, Y);
    }

    public GpuFloat32Vector2 Wz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector2(W, Z);
    }

    public GpuFloat32Vector2 Ww
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector2(W, W);
    }

    // ------------------------------------------------------------------------
    // 3-element swizzles (GpuFloat32Vector3)
    // ------------------------------------------------------------------------

    public GpuFloat32Vector3 Xxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(X, X, X);
    }

    public GpuFloat32Vector3 Xxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(X, X, Y);
    }

    public GpuFloat32Vector3 Xxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(X, X, Z);
    }

    public GpuFloat32Vector3 Xxw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(X, X, W);
    }

    public GpuFloat32Vector3 Xyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(X, Y, X);
    }

    public GpuFloat32Vector3 Xyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(X, Y, Y);
    }

    public GpuFloat32Vector3 Xyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(X, Y, Z);
    }

    public GpuFloat32Vector3 Xyw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(X, Y, W);
    }

    public GpuFloat32Vector3 Xzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(X, Z, X);
    }

    public GpuFloat32Vector3 Xzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(X, Z, Y);
    }

    public GpuFloat32Vector3 Xzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(X, Z, Z);
    }

    public GpuFloat32Vector3 Xzw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(X, Z, W);
    }

    public GpuFloat32Vector3 Xwx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(X, W, X);
    }

    public GpuFloat32Vector3 Xwy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(X, W, Y);
    }

    public GpuFloat32Vector3 Xwz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(X, W, Z);
    }

    public GpuFloat32Vector3 Xww
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(X, W, W);
    }

    public GpuFloat32Vector3 Yxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Y, X, X);
    }

    public GpuFloat32Vector3 Yxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Y, X, Y);
    }

    public GpuFloat32Vector3 Yxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Y, X, Z);
    }

    public GpuFloat32Vector3 Yxw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Y, X, W);
    }

    public GpuFloat32Vector3 Yyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Y, Y, X);
    }

    public GpuFloat32Vector3 Yyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Y, Y, Y);
    }

    public GpuFloat32Vector3 Yyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Y, Y, Z);
    }

    public GpuFloat32Vector3 Yyw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Y, Y, W);
    }

    public GpuFloat32Vector3 Yzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Y, Z, X);
    }

    public GpuFloat32Vector3 Yzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Y, Z, Y);
    }

    public GpuFloat32Vector3 Yzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Y, Z, Z);
    }

    public GpuFloat32Vector3 Yzw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Y, Z, W);
    }

    public GpuFloat32Vector3 Ywx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Y, W, X);
    }

    public GpuFloat32Vector3 Ywy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Y, W, Y);
    }

    public GpuFloat32Vector3 Ywz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Y, W, Z);
    }

    public GpuFloat32Vector3 Yww
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Y, W, W);
    }

    public GpuFloat32Vector3 Zxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Z, X, X);
    }

    public GpuFloat32Vector3 Zxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Z, X, Y);
    }

    public GpuFloat32Vector3 Zxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Z, X, Z);
    }

    public GpuFloat32Vector3 Zxw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Z, X, W);
    }

    public GpuFloat32Vector3 Zyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Z, Y, X);
    }

    public GpuFloat32Vector3 Zyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Z, Y, Y);
    }

    public GpuFloat32Vector3 Zyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Z, Y, Z);
    }

    public GpuFloat32Vector3 Zyw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Z, Y, W);
    }

    public GpuFloat32Vector3 Zzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Z, Z, X);
    }

    public GpuFloat32Vector3 Zzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Z, Z, Y);
    }

    public GpuFloat32Vector3 Zzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Z, Z, Z);
    }

    public GpuFloat32Vector3 Zzw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Z, Z, W);
    }

    public GpuFloat32Vector3 Zwx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Z, W, X);
    }

    public GpuFloat32Vector3 Zwy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Z, W, Y);
    }

    public GpuFloat32Vector3 Zwz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Z, W, Z);
    }

    public GpuFloat32Vector3 Zww
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(Z, W, W);
    }

    public GpuFloat32Vector3 Wxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(W, X, X);
    }

    public GpuFloat32Vector3 Wxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(W, X, Y);
    }

    public GpuFloat32Vector3 Wxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(W, X, Z);
    }

    public GpuFloat32Vector3 Wxw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(W, X, W);
    }

    public GpuFloat32Vector3 Wyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(W, Y, X);
    }

    public GpuFloat32Vector3 Wyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(W, Y, Y);
    }

    public GpuFloat32Vector3 Wyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(W, Y, Z);
    }

    public GpuFloat32Vector3 Wyw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(W, Y, W);
    }

    public GpuFloat32Vector3 Wzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(W, Z, X);
    }

    public GpuFloat32Vector3 Wzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(W, Z, Y);
    }

    public GpuFloat32Vector3 Wzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(W, Z, Z);
    }

    public GpuFloat32Vector3 Wzw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(W, Z, W);
    }

    public GpuFloat32Vector3 Wwx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(W, W, X);
    }

    public GpuFloat32Vector3 Wwy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(W, W, Y);
    }

    public GpuFloat32Vector3 Wwz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(W, W, Z);
    }

    public GpuFloat32Vector3 Www
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector3(W, W, W);
    }

    // ------------------------------------------------------------------------
    // 4-element swizzles (GpuFloat32Vector4)
    // ------------------------------------------------------------------------

    public GpuFloat32Vector4 Xxxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, X, X, X);
    }

    public GpuFloat32Vector4 Xxxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, X, X, Y);
    }

    public GpuFloat32Vector4 Xxxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, X, X, Z);
    }

    public GpuFloat32Vector4 Xxxw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, X, X, W);
    }

    public GpuFloat32Vector4 Xxyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, X, Y, X);
    }

    public GpuFloat32Vector4 Xxyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, X, Y, Y);
    }

    public GpuFloat32Vector4 Xxyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, X, Y, Z);
    }

    public GpuFloat32Vector4 Xxyw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, X, Y, W);
    }

    public GpuFloat32Vector4 Xxzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, X, Z, X);
    }

    public GpuFloat32Vector4 Xxzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, X, Z, Y);
    }

    public GpuFloat32Vector4 Xxzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, X, Z, Z);
    }

    public GpuFloat32Vector4 Xxzw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, X, Z, W);
    }

    public GpuFloat32Vector4 Xxwx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, X, W, X);
    }

    public GpuFloat32Vector4 Xxwy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, X, W, Y);
    }

    public GpuFloat32Vector4 Xxwz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, X, W, Z);
    }

    public GpuFloat32Vector4 Xxww
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, X, W, W);
    }

    public GpuFloat32Vector4 Xyxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Y, X, X);
    }

    public GpuFloat32Vector4 Xyxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Y, X, Y);
    }

    public GpuFloat32Vector4 Xyxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Y, X, Z);
    }

    public GpuFloat32Vector4 Xyxw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Y, X, W);
    }

    public GpuFloat32Vector4 Xyyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Y, Y, X);
    }

    public GpuFloat32Vector4 Xyyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Y, Y, Y);
    }

    public GpuFloat32Vector4 Xyyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Y, Y, Z);
    }

    public GpuFloat32Vector4 Xyyw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Y, Y, W);
    }

    public GpuFloat32Vector4 Xyzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Y, Z, X);
    }

    public GpuFloat32Vector4 Xyzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Y, Z, Y);
    }

    public GpuFloat32Vector4 Xyzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Y, Z, Z);
    }

    public GpuFloat32Vector4 Xyzw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Y, Z, W);
    }

    public GpuFloat32Vector4 Xywx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Y, W, X);
    }

    public GpuFloat32Vector4 Xywy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Y, W, Y);
    }

    public GpuFloat32Vector4 Xywz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Y, W, Z);
    }

    public GpuFloat32Vector4 Xyww
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Y, W, W);
    }

    public GpuFloat32Vector4 Xzxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Z, X, X);
    }

    public GpuFloat32Vector4 Xzxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Z, X, Y);
    }

    public GpuFloat32Vector4 Xzxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Z, X, Z);
    }

    public GpuFloat32Vector4 Xzxw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Z, X, W);
    }

    public GpuFloat32Vector4 Xzyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Z, Y, X);
    }

    public GpuFloat32Vector4 Xzyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Z, Y, Y);
    }

    public GpuFloat32Vector4 Xzyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Z, Y, Z);
    }

    public GpuFloat32Vector4 Xzyw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Z, Y, W);
    }

    public GpuFloat32Vector4 Xzzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Z, Z, X);
    }

    public GpuFloat32Vector4 Xzzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Z, Z, Y);
    }

    public GpuFloat32Vector4 Xzzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Z, Z, Z);
    }

    public GpuFloat32Vector4 Xzzw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Z, Z, W);
    }

    public GpuFloat32Vector4 Xzwx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Z, W, X);
    }

    public GpuFloat32Vector4 Xzwy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Z, W, Y);
    }

    public GpuFloat32Vector4 Xzwz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Z, W, Z);
    }

    public GpuFloat32Vector4 Xzww
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, Z, W, W);
    }

    public GpuFloat32Vector4 Xwxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, W, X, X);
    }

    public GpuFloat32Vector4 Xwxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, W, X, Y);
    }

    public GpuFloat32Vector4 Xwxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, W, X, Z);
    }

    public GpuFloat32Vector4 Xwxw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, W, X, W);
    }

    public GpuFloat32Vector4 Xwyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, W, Y, X);
    }

    public GpuFloat32Vector4 Xwyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, W, Y, Y);
    }

    public GpuFloat32Vector4 Xwyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, W, Y, Z);
    }

    public GpuFloat32Vector4 Xwyw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, W, Y, W);
    }

    public GpuFloat32Vector4 Xwzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, W, Z, X);
    }

    public GpuFloat32Vector4 Xwzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, W, Z, Y);
    }

    public GpuFloat32Vector4 Xwzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, W, Z, Z);
    }

    public GpuFloat32Vector4 Xwzw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, W, Z, W);
    }

    public GpuFloat32Vector4 Xwwx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, W, W, X);
    }

    public GpuFloat32Vector4 Xwwy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, W, W, Y);
    }

    public GpuFloat32Vector4 Xwwz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, W, W, Z);
    }

    public GpuFloat32Vector4 Xwww
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(X, W, W, W);
    }

    public GpuFloat32Vector4 Yxxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, X, X, X);
    }

    public GpuFloat32Vector4 Yxxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, X, X, Y);
    }

    public GpuFloat32Vector4 Yxxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, X, X, Z);
    }

    public GpuFloat32Vector4 Yxxw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, X, X, W);
    }

    public GpuFloat32Vector4 Yxyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, X, Y, X);
    }

    public GpuFloat32Vector4 Yxyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, X, Y, Y);
    }

    public GpuFloat32Vector4 Yxyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, X, Y, Z);
    }

    public GpuFloat32Vector4 Yxyw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, X, Y, W);
    }

    public GpuFloat32Vector4 Yxzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, X, Z, X);
    }

    public GpuFloat32Vector4 Yxzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, X, Z, Y);
    }

    public GpuFloat32Vector4 Yxzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, X, Z, Z);
    }

    public GpuFloat32Vector4 Yxzw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, X, Z, W);
    }

    public GpuFloat32Vector4 Yxwx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, X, W, X);
    }

    public GpuFloat32Vector4 Yxwy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, X, W, Y);
    }

    public GpuFloat32Vector4 Yxwz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, X, W, Z);
    }

    public GpuFloat32Vector4 Yxww
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, X, W, W);
    }

    public GpuFloat32Vector4 Yyxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Y, X, X);
    }

    public GpuFloat32Vector4 Yyxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Y, X, Y);
    }

    public GpuFloat32Vector4 Yyxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Y, X, Z);
    }

    public GpuFloat32Vector4 Yyxw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Y, X, W);
    }

    public GpuFloat32Vector4 Yyyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Y, Y, X);
    }

    public GpuFloat32Vector4 Yyyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Y, Y, Y);
    }

    public GpuFloat32Vector4 Yyyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Y, Y, Z);
    }

    public GpuFloat32Vector4 Yyyw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Y, Y, W);
    }

    public GpuFloat32Vector4 Yyzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Y, Z, X);
    }

    public GpuFloat32Vector4 Yyzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Y, Z, Y);
    }

    public GpuFloat32Vector4 Yyzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Y, Z, Z);
    }

    public GpuFloat32Vector4 Yyzw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Y, Z, W);
    }

    public GpuFloat32Vector4 Yywx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Y, W, X);
    }

    public GpuFloat32Vector4 Yywy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Y, W, Y);
    }

    public GpuFloat32Vector4 Yywz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Y, W, Z);
    }

    public GpuFloat32Vector4 Yyww
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Y, W, W);
    }

    public GpuFloat32Vector4 Yzxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Z, X, X);
    }

    public GpuFloat32Vector4 Yzxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Z, X, Y);
    }

    public GpuFloat32Vector4 Yzxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Z, X, Z);
    }

    public GpuFloat32Vector4 Yzxw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Z, X, W);
    }

    public GpuFloat32Vector4 Yzyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Z, Y, X);
    }

    public GpuFloat32Vector4 Yzyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Z, Y, Y);
    }

    public GpuFloat32Vector4 Yzyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Z, Y, Z);
    }

    public GpuFloat32Vector4 Yzyw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Z, Y, W);
    }

    public GpuFloat32Vector4 Yzzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Z, Z, X);
    }

    public GpuFloat32Vector4 Yzzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Z, Z, Y);
    }

    public GpuFloat32Vector4 Yzzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Z, Z, Z);
    }

    public GpuFloat32Vector4 Yzzw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Z, Z, W);
    }

    public GpuFloat32Vector4 Yzwx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Z, W, X);
    }

    public GpuFloat32Vector4 Yzwy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Z, W, Y);
    }

    public GpuFloat32Vector4 Yzwz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Z, W, Z);
    }

    public GpuFloat32Vector4 Yzww
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, Z, W, W);
    }

    public GpuFloat32Vector4 Ywxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, W, X, X);
    }

    public GpuFloat32Vector4 Ywxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, W, X, Y);
    }

    public GpuFloat32Vector4 Ywxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, W, X, Z);
    }

    public GpuFloat32Vector4 Ywxw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, W, X, W);
    }

    public GpuFloat32Vector4 Ywyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, W, Y, X);
    }

    public GpuFloat32Vector4 Ywyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, W, Y, Y);
    }

    public GpuFloat32Vector4 Ywyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, W, Y, Z);
    }

    public GpuFloat32Vector4 Ywyw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, W, Y, W);
    }

    public GpuFloat32Vector4 Ywzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, W, Z, X);
    }

    public GpuFloat32Vector4 Ywzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, W, Z, Y);
    }

    public GpuFloat32Vector4 Ywzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, W, Z, Z);
    }

    public GpuFloat32Vector4 Ywzw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, W, Z, W);
    }

    public GpuFloat32Vector4 Ywwx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, W, W, X);
    }

    public GpuFloat32Vector4 Ywwy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, W, W, Y);
    }

    public GpuFloat32Vector4 Ywwz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, W, W, Z);
    }

    public GpuFloat32Vector4 Ywww
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Y, W, W, W);
    }

    public GpuFloat32Vector4 Zxxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, X, X, X);
    }

    public GpuFloat32Vector4 Zxxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, X, X, Y);
    }

    public GpuFloat32Vector4 Zxxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, X, X, Z);
    }

    public GpuFloat32Vector4 Zxxw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, X, X, W);
    }

    public GpuFloat32Vector4 Zxyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, X, Y, X);
    }

    public GpuFloat32Vector4 Zxyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, X, Y, Y);
    }

    public GpuFloat32Vector4 Zxyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, X, Y, Z);
    }

    public GpuFloat32Vector4 Zxyw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, X, Y, W);
    }

    public GpuFloat32Vector4 Zxzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, X, Z, X);
    }

    public GpuFloat32Vector4 Zxzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, X, Z, Y);
    }

    public GpuFloat32Vector4 Zxzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, X, Z, Z);
    }

    public GpuFloat32Vector4 Zxzw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, X, Z, W);
    }

    public GpuFloat32Vector4 Zxwx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, X, W, X);
    }

    public GpuFloat32Vector4 Zxwy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, X, W, Y);
    }

    public GpuFloat32Vector4 Zxwz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, X, W, Z);
    }

    public GpuFloat32Vector4 Zxww
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, X, W, W);
    }

    public GpuFloat32Vector4 Zyxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Y, X, X);
    }

    public GpuFloat32Vector4 Zyxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Y, X, Y);
    }

    public GpuFloat32Vector4 Zyxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Y, X, Z);
    }

    public GpuFloat32Vector4 Zyxw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Y, X, W);
    }

    public GpuFloat32Vector4 Zyyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Y, Y, X);
    }

    public GpuFloat32Vector4 Zyyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Y, Y, Y);
    }

    public GpuFloat32Vector4 Zyyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Y, Y, Z);
    }

    public GpuFloat32Vector4 Zyyw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Y, Y, W);
    }

    public GpuFloat32Vector4 Zyzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Y, Z, X);
    }

    public GpuFloat32Vector4 Zyzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Y, Z, Y);
    }

    public GpuFloat32Vector4 Zyzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Y, Z, Z);
    }

    public GpuFloat32Vector4 Zyzw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Y, Z, W);
    }

    public GpuFloat32Vector4 Zywx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Y, W, X);
    }

    public GpuFloat32Vector4 Zywy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Y, W, Y);
    }

    public GpuFloat32Vector4 Zywz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Y, W, Z);
    }

    public GpuFloat32Vector4 Zyww
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Y, W, W);
    }

    public GpuFloat32Vector4 Zzxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Z, X, X);
    }

    public GpuFloat32Vector4 Zzxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Z, X, Y);
    }

    public GpuFloat32Vector4 Zzxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Z, X, Z);
    }

    public GpuFloat32Vector4 Zzxw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Z, X, W);
    }

    public GpuFloat32Vector4 Zzyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Z, Y, X);
    }

    public GpuFloat32Vector4 Zzyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Z, Y, Y);
    }

    public GpuFloat32Vector4 Zzyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Z, Y, Z);
    }

    public GpuFloat32Vector4 Zzyw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Z, Y, W);
    }

    public GpuFloat32Vector4 Zzzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Z, Z, X);
    }

    public GpuFloat32Vector4 Zzzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Z, Z, Y);
    }

    public GpuFloat32Vector4 Zzzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Z, Z, Z);
    }

    public GpuFloat32Vector4 Zzzw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Z, Z, W);
    }

    public GpuFloat32Vector4 Zzwx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Z, W, X);
    }

    public GpuFloat32Vector4 Zzwy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Z, W, Y);
    }

    public GpuFloat32Vector4 Zzwz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Z, W, Z);
    }

    public GpuFloat32Vector4 Zzww
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, Z, W, W);
    }

    public GpuFloat32Vector4 Zwxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, W, X, X);
    }

    public GpuFloat32Vector4 Zwxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, W, X, Y);
    }

    public GpuFloat32Vector4 Zwxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, W, X, Z);
    }

    public GpuFloat32Vector4 Zwxw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, W, X, W);
    }

    public GpuFloat32Vector4 Zwyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, W, Y, X);
    }

    public GpuFloat32Vector4 Zwyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, W, Y, Y);
    }

    public GpuFloat32Vector4 Zwyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, W, Y, Z);
    }

    public GpuFloat32Vector4 Zwyw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, W, Y, W);
    }

    public GpuFloat32Vector4 Zwzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, W, Z, X);
    }

    public GpuFloat32Vector4 Zwzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, W, Z, Y);
    }

    public GpuFloat32Vector4 Zwzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, W, Z, Z);
    }

    public GpuFloat32Vector4 Zwzw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, W, Z, W);
    }

    public GpuFloat32Vector4 Zwwx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, W, W, X);
    }

    public GpuFloat32Vector4 Zwwy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, W, W, Y);
    }

    public GpuFloat32Vector4 Zwwz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, W, W, Z);
    }

    public GpuFloat32Vector4 Zwww
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(Z, W, W, W);
    }

    public GpuFloat32Vector4 Wxxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, X, X, X);
    }

    public GpuFloat32Vector4 Wxxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, X, X, Y);
    }

    public GpuFloat32Vector4 Wxxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, X, X, Z);
    }

    public GpuFloat32Vector4 Wxxw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, X, X, W);
    }

    public GpuFloat32Vector4 Wxyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, X, Y, X);
    }

    public GpuFloat32Vector4 Wxyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, X, Y, Y);
    }

    public GpuFloat32Vector4 Wxyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, X, Y, Z);
    }

    public GpuFloat32Vector4 Wxyw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, X, Y, W);
    }

    public GpuFloat32Vector4 Wxzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, X, Z, X);
    }

    public GpuFloat32Vector4 Wxzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, X, Z, Y);
    }

    public GpuFloat32Vector4 Wxzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, X, Z, Z);
    }

    public GpuFloat32Vector4 Wxzw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, X, Z, W);
    }

    public GpuFloat32Vector4 Wxwx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, X, W, X);
    }

    public GpuFloat32Vector4 Wxwy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, X, W, Y);
    }

    public GpuFloat32Vector4 Wxwz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, X, W, Z);
    }

    public GpuFloat32Vector4 Wxww
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, X, W, W);
    }

    public GpuFloat32Vector4 Wyxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Y, X, X);
    }

    public GpuFloat32Vector4 Wyxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Y, X, Y);
    }

    public GpuFloat32Vector4 Wyxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Y, X, Z);
    }

    public GpuFloat32Vector4 Wyxw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Y, X, W);
    }

    public GpuFloat32Vector4 Wyyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Y, Y, X);
    }

    public GpuFloat32Vector4 Wyyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Y, Y, Y);
    }

    public GpuFloat32Vector4 Wyyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Y, Y, Z);
    }

    public GpuFloat32Vector4 Wyyw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Y, Y, W);
    }

    public GpuFloat32Vector4 Wyzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Y, Z, X);
    }

    public GpuFloat32Vector4 Wyzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Y, Z, Y);
    }

    public GpuFloat32Vector4 Wyzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Y, Z, Z);
    }

    public GpuFloat32Vector4 Wyzw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Y, Z, W);
    }

    public GpuFloat32Vector4 Wywx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Y, W, X);
    }

    public GpuFloat32Vector4 Wywy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Y, W, Y);
    }

    public GpuFloat32Vector4 Wywz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Y, W, Z);
    }

    public GpuFloat32Vector4 Wyww
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Y, W, W);
    }

    public GpuFloat32Vector4 Wzxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Z, X, X);
    }

    public GpuFloat32Vector4 Wzxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Z, X, Y);
    }

    public GpuFloat32Vector4 Wzxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Z, X, Z);
    }

    public GpuFloat32Vector4 Wzxw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Z, X, W);
    }

    public GpuFloat32Vector4 Wzyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Z, Y, X);
    }

    public GpuFloat32Vector4 Wzyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Z, Y, Y);
    }

    public GpuFloat32Vector4 Wzyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Z, Y, Z);
    }

    public GpuFloat32Vector4 Wzyw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Z, Y, W);
    }

    public GpuFloat32Vector4 Wzzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Z, Z, X);
    }

    public GpuFloat32Vector4 Wzzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Z, Z, Y);
    }

    public GpuFloat32Vector4 Wzzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Z, Z, Z);
    }

    public GpuFloat32Vector4 Wzzw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Z, Z, W);
    }

    public GpuFloat32Vector4 Wzwx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Z, W, X);
    }

    public GpuFloat32Vector4 Wzwy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Z, W, Y);
    }

    public GpuFloat32Vector4 Wzwz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Z, W, Z);
    }

    public GpuFloat32Vector4 Wzww
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, Z, W, W);
    }

    public GpuFloat32Vector4 Wwxx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, W, X, X);
    }

    public GpuFloat32Vector4 Wwxy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, W, X, Y);
    }

    public GpuFloat32Vector4 Wwxz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, W, X, Z);
    }

    public GpuFloat32Vector4 Wwxw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, W, X, W);
    }

    public GpuFloat32Vector4 Wwyx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, W, Y, X);
    }

    public GpuFloat32Vector4 Wwyy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, W, Y, Y);
    }

    public GpuFloat32Vector4 Wwyz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, W, Y, Z);
    }

    public GpuFloat32Vector4 Wwyw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, W, Y, W);
    }

    public GpuFloat32Vector4 Wwzx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, W, Z, X);
    }

    public GpuFloat32Vector4 Wwzy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, W, Z, Y);
    }

    public GpuFloat32Vector4 Wwzz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, W, Z, Z);
    }

    public GpuFloat32Vector4 Wwzw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, W, Z, W);
    }

    public GpuFloat32Vector4 Wwwx
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, W, W, X);
    }

    public GpuFloat32Vector4 Wwwy
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, W, W, Y);
    }

    public GpuFloat32Vector4 Wwwz
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, W, W, Z);
    }

    public GpuFloat32Vector4 Wwww
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new GpuFloat32Vector4(W, W, W, W);
    }
}