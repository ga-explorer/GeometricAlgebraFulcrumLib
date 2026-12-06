using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Basis;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.AffineMaps.Space3D;

/// <summary>
/// TODO: Study how to implement a TransformCache for this class.
/// This class represents a Linear map using 4x4 homogeneous matrices internally
/// </summary>
public sealed class Float64InvertibleAffineMap3D :
    IFloat64AffineMap3D
{
    public static Float64InvertibleAffineMap3D Create()
    {
        return new Float64InvertibleAffineMap3D();
    }


    private SquareMatrix4 _matrix;
    private SquareMatrix4 _matrixInv;


    public double this[int i, int j, bool useInvMatrix]
        => useInvMatrix ? _matrixInv[i, j] : _matrix[i, j];

    public double this[int i, int j]
        => _matrix[i, j];

    public bool ContainsScale
        => _matrix.ContainsScaling;

    public bool SwapsHandedness
        => _matrix.Determinant.IsNegative();

    public LinFloat64Vector3D FinalTranslation 
        => LinFloat64Vector3D.Create(
            _matrix.Scalar30, 
            _matrix.Scalar31, 
            _matrix.Scalar32
        );
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Float64InvertibleAffineMap3D()
    {
        _matrix = SquareMatrix4.Identity();
        _matrixInv = SquareMatrix4.Identity();
        
        Debug.Assert(IsValid());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Float64InvertibleAffineMap3D(SquareMatrix4 matrix)
    {
        _matrix = new SquareMatrix4(matrix);
        _matrixInv = matrix.Inverse();

        Debug.Assert(IsValid());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Float64InvertibleAffineMap3D(SquareMatrix4 matrix, SquareMatrix4 invMatrix)
    {
        _matrix = new SquareMatrix4(matrix);
        _matrixInv = new SquareMatrix4(invMatrix);

        Debug.Assert(IsValid());
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsValid()
    {
        return _matrix.IsValid() &&
               _matrixInv.IsValid() &&
               (_matrix * _matrixInv).IsNearIdentity() &&
               _matrix.Scalar30.IsNearZero() &&
               _matrix.Scalar31.IsNearZero() &&
               _matrix.Scalar32.IsNearZero() &&
               _matrix.Scalar33.IsNearOne() &&
               _matrixInv.Scalar30.IsNearZero() &&
               _matrixInv.Scalar31.IsNearZero() &&
               _matrixInv.Scalar32.IsNearZero() &&
               _matrixInv.Scalar33.IsNearOne();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsIdentity()
    {
        return _matrix.IsIdentity();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNearIdentity(double tolerance = Float64Utils.DefaultTolerance)
    {
        return _matrix.IsNearIdentity(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D SelfTranspose()
    {
        _matrix.SelfTranspose();
        _matrixInv.SelfTranspose();

        Debug.Assert(IsValid());

        return this;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D SelfInverse()
    {
        (_matrix, _matrixInv) = (_matrixInv, _matrix);

        Debug.Assert(IsValid());

        return this;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D SelfInverseTranspose()
    {
        (_matrix, _matrixInv) = (_matrixInv, _matrix);

        _matrix.SelfTranspose();
        _matrixInv.SelfTranspose();

        Debug.Assert(IsValid());

        return this;
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D Reset()
    {
        _matrix = SquareMatrix4.Identity();
        _matrixInv = SquareMatrix4.Identity();

        Debug.Assert(IsValid());

        return this;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D Reset(SquareMatrix4 matrix)
    {
        _matrix = new SquareMatrix4(matrix);
        _matrixInv = _matrix.Inverse();

        Debug.Assert(IsValid());

        return this;
    }

    public Float64InvertibleAffineMap3D SetTranslationPart(ITriplet<double> dv)
    {
        PreTranslate(-FinalTranslation);
        Translate(dv);

        return this;
    }
    
    public Float64InvertibleAffineMap3D SetTranslationPart(double dx, double dy, double dz)
    {
        PreTranslate(-FinalTranslation);
        Translate(dx, dy, dz);

        return this;
    }

    
    private Float64InvertibleAffineMap3D PrependMap(SquareMatrix4 matrix, SquareMatrix4 matrixInv)
    {
        _matrix = matrix * _matrix;
        _matrixInv = _matrixInv * matrixInv;
        
        Debug.Assert(IsValid());

        return this;
    }

    private Float64InvertibleAffineMap3D AppendMap(SquareMatrix4 matrix, SquareMatrix4 matrixInv)
    {
        _matrix = _matrix * matrix;
        _matrixInv = matrixInv * _matrixInv;
        
        Debug.Assert(IsValid());

        return this;
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreTranslateX(double d)
    {
        return PrependMap(
            SquareMatrix4.AffineTranslation3D(d, 0, 0),
            SquareMatrix4.AffineTranslation3D(-d, 0, 0)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreTranslateY(double d)
    {
        return PrependMap(
            SquareMatrix4.AffineTranslation3D(0, d, 0),
            SquareMatrix4.AffineTranslation3D(0, -d, 0)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreTranslateZ(double d)
    {
        return PrependMap(
            SquareMatrix4.AffineTranslation3D(0, 0, d),
            SquareMatrix4.AffineTranslation3D(0, 0, -d)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreTranslate(double dx, double dy, double dz)
    {
        return PrependMap(
            SquareMatrix4.AffineTranslation3D(dx, dy, dz),
            SquareMatrix4.AffineTranslation3D(-dx, -dy, -dz)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreTranslate(ITriplet<double> dv)
    {
        return PrependMap(
            SquareMatrix4.AffineTranslation3D(dv),
            SquareMatrix4.AffineTranslation3D(dv.VectorNegative())
        );
    }
    
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D TranslateX(double d)
    {
        return AppendMap(
            SquareMatrix4.AffineTranslation3D(d, 0, 0),
            SquareMatrix4.AffineTranslation3D(-d, 0, 0)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D TranslateY(double d)
    {
        return AppendMap(
            SquareMatrix4.AffineTranslation3D(0, d, 0),
            SquareMatrix4.AffineTranslation3D(0, -d, 0)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D TranslateZ(double d)
    {
        return AppendMap(
            SquareMatrix4.AffineTranslation3D(0, 0, d),
            SquareMatrix4.AffineTranslation3D(0, 0, -d)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D Translate(double dx, double dy, double dz)
    {
        return AppendMap(
            SquareMatrix4.AffineTranslation3D(dx, dy, dz),
            SquareMatrix4.AffineTranslation3D(-dx, -dy, -dz)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D Translate(ITriplet<double> dv)
    {
        return AppendMap(
            SquareMatrix4.AffineTranslation3D(dv),
            SquareMatrix4.AffineTranslation3D(dv.VectorNegative())
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreRotateX<T>(ILinFloat64Angle<T> angle)
        where T : ILinFloat64Angle<T>
    {
        return PrependMap(
            SquareMatrix4.AffineXRotation3D(angle),
            SquareMatrix4.AffineXRotation3D(angle.NegativeAngle())
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreRotateY<T>(ILinFloat64Angle<T> angle)
        where T : ILinFloat64Angle<T>
    {
        return PrependMap(
            SquareMatrix4.AffineYRotation3D(angle),
            SquareMatrix4.AffineYRotation3D(angle.NegativeAngle())
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreRotateZ<T>(ILinFloat64Angle<T> angle)
        where T : ILinFloat64Angle<T>
    {
        return PrependMap(
            SquareMatrix4.AffineZRotation3D(angle),
            SquareMatrix4.AffineZRotation3D(angle.NegativeAngle())
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreRotate(ILinFloat64Vector3D unitAxis, ILinFloat64Angle angle)
    {
        return PrependMap(
            SquareMatrix4.AffineRotation3D(unitAxis, angle),
            SquareMatrix4.AffineRotation3D(unitAxis.VectorNegative(), angle)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreRotate(LinFloat64Quaternion quaternion)
    {
        return PrependMap(
            SquareMatrix4.AffineRotation3D(quaternion),
            SquareMatrix4.AffineRotation3D(quaternion.Conjugate())
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreRotate(ILinFloat64Vector3D srcUnitVector, ILinFloat64Vector3D dstUnitVector)
    {
        return PrependMap(
            SquareMatrix4.AffineRotation3D(srcUnitVector, dstUnitVector),
            SquareMatrix4.AffineRotation3D(dstUnitVector, srcUnitVector)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreRotate(LinBasisVectorPair3D srcVectorPair, LinBasisVectorPair3D dstVectorPair)
    {
        var q = srcVectorPair.VectorPairToVectorPairRotationQuaternion(dstVectorPair);

        return PrependMap(
            SquareMatrix4.AffineRotation3D(q),
            SquareMatrix4.AffineRotation3D(q.Conjugate())
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreRotate(LinBasisVectorPair3D srcVectorPair, ILinFloat64Vector3D dstVector1, ILinFloat64Vector3D dstVector2)
    {
        var q = srcVectorPair.VectorPairToVectorPairRotationQuaternion(dstVector1, dstVector2);

        return PrependMap(
            SquareMatrix4.AffineRotation3D(q),
            SquareMatrix4.AffineRotation3D(q.Conjugate())
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D RotateX<T>(ILinFloat64Angle<T> angle)
        where T : ILinFloat64Angle<T>
    {
        return AppendMap(
            SquareMatrix4.AffineXRotation3D(angle),
            SquareMatrix4.AffineXRotation3D(angle.NegativeAngle())
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D RotateY<T>(ILinFloat64Angle<T> angle)
        where T : ILinFloat64Angle<T>
    {
        return AppendMap(
            SquareMatrix4.AffineYRotation3D(angle),
            SquareMatrix4.AffineYRotation3D(angle.NegativeAngle())
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D RotateZ<T>(ILinFloat64Angle<T> angle)
        where T : ILinFloat64Angle<T>
    {
        return AppendMap(
            SquareMatrix4.AffineZRotation3D(angle),
            SquareMatrix4.AffineZRotation3D(angle.NegativeAngle())
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D Rotate(ILinFloat64Vector3D unitAxis, ILinFloat64Angle angle)
    {
        return AppendMap(
            SquareMatrix4.AffineRotation3D(unitAxis, angle),
            SquareMatrix4.AffineRotation3D(unitAxis.VectorNegative(), angle)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D Rotate(LinFloat64Quaternion quaternion)
    {
        return AppendMap(
            SquareMatrix4.AffineRotation3D(quaternion),
            SquareMatrix4.AffineRotation3D(quaternion.Conjugate())
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D Rotate(LinBasisVector srcUnitVector, LinBasisVector dstUnitVector)
    {
        return AppendMap(
            SquareMatrix4.AffineRotation3D(srcUnitVector.ToLinVector3D(), dstUnitVector.ToLinVector3D()),
            SquareMatrix4.AffineRotation3D(dstUnitVector.ToLinVector3D(), srcUnitVector.ToLinVector3D())
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D Rotate(ILinFloat64Vector3D srcUnitVector, ILinFloat64Vector3D dstUnitVector)
    {
        return AppendMap(
            SquareMatrix4.AffineRotation3D(srcUnitVector, dstUnitVector),
            SquareMatrix4.AffineRotation3D(dstUnitVector, srcUnitVector)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D Rotate(LinBasisVectorPair3D srcVectorPair, LinBasisVectorPair3D dstVectorPair)
    {
        var q = 
            srcVectorPair.VectorPairToVectorPairRotationQuaternion(dstVectorPair);

        return AppendMap(
            SquareMatrix4.AffineRotation3D(q),
            SquareMatrix4.AffineRotation3D(q.Conjugate())
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D Rotate(LinBasisVectorPair3D srcVectorPair, ILinFloat64Vector3D dstVector1, ILinFloat64Vector3D dstVector2)
    {
        var q = 
            srcVectorPair.VectorPairToVectorPairRotationQuaternion(dstVector1, dstVector2);

        return AppendMap(
            SquareMatrix4.AffineRotation3D(q),
            SquareMatrix4.AffineRotation3D(q.Conjugate())
        );
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreScale(double sx, double sy, double sz)
    {
        return PrependMap(
            SquareMatrix4.AffineScaling3D(sx, sy, sz),
            SquareMatrix4.AffineScaling3D(1.0d / sx, 1.0d / sy, 1.0d / sz)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreScale(double s)
    {
        return PrependMap(
            SquareMatrix4.AffineScaling3D(s),
            SquareMatrix4.AffineScaling3D(1.0d / s)
        );
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D Scale(double sx, double sy, double sz)
    {
        return AppendMap(
            SquareMatrix4.AffineScaling3D(sx, sy, sz),
            SquareMatrix4.AffineScaling3D(1.0d / sx, 1.0d / sy, 1.0d / sz)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D Scale(double s)
    {
        return AppendMap(
            SquareMatrix4.AffineScaling3D(s),
            SquareMatrix4.AffineScaling3D(1.0d / s)
        );
    }
    
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreReflectXy()
    {
        return PrependMap(
            SquareMatrix4.AffineXyReflection3D(),
            SquareMatrix4.AffineXyReflection3D()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreReflectYz()
    {
        return PrependMap(
            SquareMatrix4.AffineYzReflection3D(),
            SquareMatrix4.AffineYzReflection3D()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreReflectZx()
    {
        return PrependMap(
            SquareMatrix4.AffineZxReflection3D(),
            SquareMatrix4.AffineZxReflection3D()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreReflectX()
    {
        return PrependMap(
            SquareMatrix4.CreateXReflectionMatrix3D(),
            SquareMatrix4.CreateXReflectionMatrix3D()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreReflectY()
    {
        return PrependMap(
            SquareMatrix4.AffineYReflection3D(),
            SquareMatrix4.AffineYReflection3D()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreReflectZ()
    {
        return PrependMap(
            SquareMatrix4.AffineZReflection3D(),
            SquareMatrix4.AffineZReflection3D()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreReflectOrigin()
    {
        return PrependMap(
            SquareMatrix4.AffineOriginReflection3D(),
            SquareMatrix4.AffineOriginReflection3D()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D ReflectXy()
    {
        return AppendMap(
            SquareMatrix4.AffineXyReflection3D(),
            SquareMatrix4.AffineXyReflection3D()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D ReflectYz()
    {
        return AppendMap(
            SquareMatrix4.AffineYzReflection3D(),
            SquareMatrix4.AffineYzReflection3D()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D ReflectZx()
    {
        return AppendMap(
            SquareMatrix4.AffineZxReflection3D(),
            SquareMatrix4.AffineZxReflection3D()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D ReflectX()
    {
        return AppendMap(
            SquareMatrix4.CreateXReflectionMatrix3D(),
            SquareMatrix4.CreateXReflectionMatrix3D()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D ReflectY()
    {
        return AppendMap(
            SquareMatrix4.AffineYReflection3D(),
            SquareMatrix4.AffineYReflection3D()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D ReflectZ()
    {
        return AppendMap(
            SquareMatrix4.AffineZReflection3D(),
            SquareMatrix4.AffineZReflection3D()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D ReflectOrigin()
    {
        return AppendMap(
            SquareMatrix4.AffineOriginReflection3D(),
            SquareMatrix4.AffineOriginReflection3D()
        );
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreTransform(Float64InvertibleAffineMap3D map)
    {
        return PrependMap(
            map._matrix, 
            map._matrixInv
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D PreTransform(IFloat64AffineMap3D map)
    {
        return PrependMap(
            map.GetSquareMatrix4(), 
            map.GetInverseAffineMap().GetSquareMatrix4()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D Transform(Float64InvertibleAffineMap3D map)
    {
        return AppendMap(
            map._matrix,
            map._matrixInv
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64InvertibleAffineMap3D Transform(IFloat64AffineMap3D map)
    {
        return AppendMap(
            map.GetSquareMatrix4(), 
            map.GetInverseAffineMap().GetSquareMatrix4()
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SquareMatrix4 GetSquareMatrix4()
    {
        return new SquareMatrix4(_matrix);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Matrix4x4 GetMatrix4x4()
    {
        return _matrix.ToSystemNumericsMatrix4x4();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Matrix<double> GetMatrix()
    {
        return _matrix.GetMatrix();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SquareMatrix4 ToMatrix(bool useInvMatrix)
    {
        return new SquareMatrix4(useInvMatrix ? _matrixInv : _matrix);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IFloat64AffineMap3D GetInverseAffineMap()
    {
        return new Float64InvertibleAffineMap3D(_matrixInv, _matrix);
    }


    public LinFloat64Vector3D MapPoint(ILinFloat64Vector3D point)
    {
        var pointX = _matrix.Scalar00 * point.X + _matrix.Scalar01 * point.Y + _matrix.Scalar02 * point.Z + _matrix.Scalar03;
        var pointY = _matrix.Scalar10 * point.X + _matrix.Scalar11 * point.Y + _matrix.Scalar12 * point.Z + _matrix.Scalar13;
        var pointZ = _matrix.Scalar20 * point.X + _matrix.Scalar21 * point.Y + _matrix.Scalar22 * point.Z + _matrix.Scalar23;
        var pointW = _matrix.Scalar30 * point.X + _matrix.Scalar31 * point.Y + _matrix.Scalar32 * point.Z + _matrix.Scalar33;

        if (pointW.IsOne())
            return LinFloat64Vector3D.Create(pointX, pointY, pointZ);

        var s = 1.0d / pointW;
        return LinFloat64Vector3D.Create(pointX * s, pointY * s, pointZ * s);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D MapVector(ILinFloat64Vector3D vector)
    {
        return LinFloat64Vector3D.Create(
            _matrix.Scalar00 * vector.X + _matrix.Scalar01 * vector.Y + _matrix.Scalar02 * vector.Z,
            _matrix.Scalar10 * vector.X + _matrix.Scalar11 * vector.Y + _matrix.Scalar12 * vector.Z,
            _matrix.Scalar20 * vector.X + _matrix.Scalar21 * vector.Y + _matrix.Scalar22 * vector.Z
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D MapNormal(ILinFloat64Vector3D normal)
    {
        return LinFloat64Vector3D.Create(
            _matrixInv.Scalar00 * normal.X + _matrixInv.Scalar10 * normal.Y + _matrixInv.Scalar20 * normal.Z,
            _matrixInv.Scalar01 * normal.X + _matrixInv.Scalar11 * normal.Y + _matrixInv.Scalar21 * normal.Z,
            _matrixInv.Scalar02 * normal.X + _matrixInv.Scalar12 * normal.Y + _matrixInv.Scalar22 * normal.Z
        );
    }

}