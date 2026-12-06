using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;

using RealVector = Vector<double>;
using RealMatrix = Matrix<double>;

public class PGaGeometricSpace
{
    public static PGaGeometricSpace Create(int euclideanDimensions)
    {
        // Galilean space (PGA) adds exactly 1 degenerate dimension (e_0)
        var galileanSpace = CanonicalQuadraticSpace.Galilean(euclideanDimensions + 1);
        var euclideanSpace = EuclideanQuadraticSpace.Euclidean(euclideanDimensions);

        return new PGaGeometricSpace(galileanSpace, euclideanSpace);
    }

    public static PGaGeometricSpace Create(EuclideanQuadraticSpace euclideanSpaceBase)
    {
        var galileanSpace = CanonicalQuadraticSpace.Galilean(euclideanSpaceBase.Dimensions + 1);

        return new PGaGeometricSpace(galileanSpace, euclideanSpaceBase);
    }

    public static PGaGeometricSpace Create(CanonicalQuadraticSpace galileanSpaceBase)
    {
        var euclideanSpace = EuclideanQuadraticSpace.Euclidean(galileanSpaceBase.Dimensions - 1);

        return new PGaGeometricSpace(galileanSpaceBase, euclideanSpace);
    }

    public static PGaGeometricSpace Create(CanonicalQuadraticSpace galileanSpaceBase, EuclideanQuadraticSpace euclideanSpaceBase)
    {
        return new PGaGeometricSpace(galileanSpaceBase, euclideanSpaceBase);
    }

    
    public CanonicalQuadraticSpace GalileanSpaceBase { get; }

    public EuclideanQuadraticSpace EuclideanSpaceBase { get; }

    public NumericalLinearAlgebraTolerances Tolerances
        => GalileanSpaceBase.Tolerances;
    
    
    private PGaGeometricSpace(CanonicalQuadraticSpace galileanSpaceBase, EuclideanQuadraticSpace euclideanSpaceBase)
    {
        // Ensure consistency with the 1-up PGA dimension rule
        if (galileanSpaceBase.Dimensions - 1 != euclideanSpaceBase.Dimensions)
            throw new InvalidOperationException("Galilean space dimensions must be Euclidean dimensions + 1.");

        if (!galileanSpaceBase.IsGalilean)
            throw new InvalidOperationException("Quadratic space has a non-Galilean signature.");

        GalileanSpaceBase = galileanSpaceBase;
        EuclideanSpaceBase = euclideanSpaceBase;
    }

    
    #region PGA Elements & Flats (Standard Dual PGA / IPNS Representation)

    /// <summary>
    /// The ideal hyperplane (plane at infinity), e_0.
    /// </summary>
    public CanonicalSubspace E0(double weight = 1.0)
    {
        var vec = new DenseVector(GalileanSpaceBase.Dimensions)
        {
            [GalileanSpaceBase.Dimensions - 1] = 1.0
        };
        return GalileanSpaceBase.Vector(vec, weight);
    }

    /// <summary>
    /// Safely embeds a purely Euclidean direction blade into the Galilean space.
    /// The Euclidean basis vectors are copied into the first N rows; e_0 remains zero.
    /// </summary>
    public CanonicalSubspace EuclideanSubspace(EuclideanSubspace euclideanDirection, bool setUnitWeight = false)
    {
        var basisE = euclideanDirection.BasisMatrix;
        var k = basisE.ColumnCount;
        var weight = setUnitWeight ? 1 : euclideanDirection.Weight;

        if (k == 0)
            return GalileanSpaceBase.Scalar(weight); 
        
        var nEuclid = basisE.RowCount;
        var dim = GalileanSpaceBase.Dimensions;
                
        var minBasis = new DenseMatrix(dim, k);

        if (basisE is DenseMatrix denseE && minBasis.Values != null)
        {
            var src = denseE.Values;
            var dst = minBasis.Values;
            for (var col = 0; col < k; col++)
                Array.Copy(src, col * nEuclid, dst, col * dim, nEuclid);
        }
        else
        {
            for (var col = 0; col < k; col++)
            for (var row = 0; row < nEuclid; row++)
                minBasis[row, col] = basisE[row, col];
        }

        return GalileanSpaceBase.Subspace(minBasis, weight, assumeOrthonormal: true);
    }

    /// <summary>
    /// Constructs a PGA Point. 
    /// Represented as the intersection (wedge) of n orthogonal planes intersecting at the position. (Grade-n Blade).
    /// </summary>
    public CanonicalSubspace Point(RealVector position, double weight = 1.0)
    {
        var dim = GalileanSpaceBase.Dimensions;
        var n = dim - 1;

        if (position.Count != n)
            throw new ArgumentException($"Position dimension must be {n}.");

        // P = (e_1 - x_1 e_0) ^ (e_2 - x_2 e_0) ^ ...
        var matrix = new DenseMatrix(dim, n);
        var span = matrix.Values;

        for (var i = 0; i < n; i++)
        {
            var offset = i * dim;
            span[offset + i] = 1.0;
            span[offset + dim - 1] = -position[i];
        }

        return GalileanSpaceBase.Subspace(matrix, weight, assumeOrthonormal: false);
    }

    public CanonicalSubspace Point(LinFloat64Vector2D position, double weight = 1.0) =>
        Point(RealVector.Build.DenseOfArray([position.X, position.Y]), weight);

    public CanonicalSubspace Point(LinFloat64Vector3D position, double weight = 1.0) =>
        Point(RealVector.Build.DenseOfArray([position.X, position.Y, position.Z]), weight);

    public CanonicalSubspace Point(double[] position, double weight = 1.0) =>
        Point(RealVector.Build.DenseOfArray(position), weight);

    /// <summary>
    /// Constructs a PGA Hyper-plane. (Grade-1 Blade).
    /// </summary>
    public CanonicalSubspace HyperPlane(RealVector normal, double originDistance, double weight = 1.0)
    {
        var dim = GalileanSpaceBase.Dimensions;
        var n = dim - 1;

        if (normal.Count != n)
            throw new ArgumentException($"Normal dimension must be {n}.");

        var matrix = new DenseMatrix(dim, 1);
        var span = matrix.Values;

        for (var i = 0; i < n; i++) 
            span[i] = normal[i];
        
        span[dim - 1] = originDistance;

        return GalileanSpaceBase.Vector(matrix.Column(0), weight);
    }

    /// <summary>
    /// Constructs a PGA Line from a passing point and a direction. (Grade 2 Blade in 3D).
    /// </summary>
    public CanonicalSubspace Line(RealVector position, RealVector direction, double weight = 1.0)
    {
        var dirSubspace = EuclideanSpaceBase.Vector(direction);
        return Flat(position, dirSubspace, weight);
    }

    public CanonicalSubspace Line(LinFloat64Vector3D position, LinFloat64Vector3D direction, double weight = 1.0) =>
        Line(
            RealVector.Build.DenseOfArray([position.X, position.Y, position.Z]),
            RealVector.Build.DenseOfArray([direction.X, direction.Y, direction.Z]),
            weight
        );

    /// <summary>
    /// Constructs a 3D PGA Line from standard Plücker coordinates (direction and moment).
    /// Highly useful in statics, dynamics, and robotics.
    /// </summary>
    public CanonicalSubspace Line(ILinFloat64Vector3D direction, ILinFloat64Vector3D moment, double weight = 1.0)
    {
        if (GalileanSpaceBase.Dimensions != 4)
            throw new InvalidOperationException("Plücker line creation is only valid in 3D Euclidean spaces (4D PGA).");

        var dirSq = direction.L2NormSquared();
        if (dirSq < Tolerances.Geometric)
            throw new ArgumentException("Direction cannot be zero.");

        // Back-calculate the point closest to origin: p = (d x m) / |d|^2
        var px = (direction.Y * moment.Z - direction.Z * moment.Y) / dirSq;
        var py = (direction.Z * moment.X - direction.X * moment.Z) / dirSq;
        var pz = (direction.X * moment.Y - direction.Y * moment.X) / dirSq;

        var p = RealVector.Build.DenseOfArray([px, py, pz]);
        var d = RealVector.Build.DenseOfArray([direction.X, direction.Y, direction.Z]);

        return Line(p, d, weight);
    }

    /// <summary>
    /// Constructs a PGA Ideal Point (Direction).
    /// </summary>
    public CanonicalSubspace Direction(RealVector direction, double weight = 1.0)
    {
        var dim = GalileanSpaceBase.Dimensions;
        var n = dim - 1;

        if (direction.Count != n)
            throw new ArgumentException($"Direction dimension must be {n}.");

        var dirPlane = new DenseMatrix(dim, 1);
        for (var i = 0; i < n; i++) 
            dirPlane[i, 0] = direction[i];
        
        var dirSubspace = GalileanSpaceBase.Vector(dirPlane.Column(0), weight);
        return dirSubspace.HodgeDual(); // A direction is an ideal point (Hodge dual of a plane)
    }

    /// <summary>
    /// Constructs an Ideal Line (Line at Infinity) corresponding to a 2D plane orientation.
    /// Useful for representing vanishing lines in projective geometry.
    /// </summary>
    public CanonicalSubspace IdealLine(RealVector normalDirection, double weight = 1.0)
    {
        // An ideal line is the intersection of a plane passing through the origin 
        // with the ideal plane (e_0).
        var plane = HyperPlane(normalDirection, 0.0);
        var e0 = E0();
        
        return plane.GaOp(e0).WithScaledWeight(weight);
    }

    /// <summary>
    /// Constructs a general PGA Flat from a center point and a Euclidean attitude.
    /// Uses the standard Dual PGA representation where outer product represents intersection.
    /// </summary>
    public CanonicalSubspace Flat(RealVector center, EuclideanSubspace attitude, double weight = 1.0)
    {
        var dim = GalileanSpaceBase.Dimensions;
        var n = dim - 1;

        var k = attitude.SubspaceDimensions;
        var parity = k.IsEven() ? -1 : 1;
        var attitudeStar = attitude.GaDual(parity);
        var kStar = attitudeStar.SubspaceDimensions;

        if (kStar == 0)
            return GalileanSpaceBase.Scalar(weight * attitudeStar.Weight);

        var matrix = new DenseMatrix(dim, kStar);
        var span = matrix.Values;

        var centerSpan = center is DenseVector denseCenter
            ? denseCenter.Values.AsSpan()
            : center.ToArray().AsSpan();

        if (attitudeStar.BasisMatrix is DenseMatrix denseE)
        {
            var aVals = denseE.Values;
            for (var col = 0; col < kStar; col++)
            {
                var colOffsetA = col * n;
                var colOffsetM = col * dim;

                var dist = 0.0;
                for (var row = 0; row < n; row++)
                {
                    var ai = aVals[colOffsetA + row];
                    span[colOffsetM + row] = ai;
                    dist += centerSpan[row] * ai;
                }

                span[colOffsetM + dim - 1] = -dist; 
            }
        }
        else
        {
            for (var col = 0; col < kStar; col++)
            {
                var colOffsetM = col * dim;
                var dist = 0.0;
                for (var row = 0; row < n; row++)
                {
                    var ai = attitudeStar.BasisMatrix[row, col];
                    span[colOffsetM + row] = ai;
                    dist += centerSpan[row] * ai;
                }

                span[colOffsetM + dim - 1] = -dist; 
            }
        }

        var baseWeight = attitudeStar.Weight * weight;
        return GalileanSpaceBase.Subspace(matrix, baseWeight, assumeOrthonormal: false);
    }

    /// <summary>
    /// Constructs a general PGA Flat directly from a set of passing Euclidean points.
    /// </summary>
    public CanonicalSubspace Flat(EuclideanQuadraticSpace euclideanSpaceBase, params RealVector[] points)
    {
        var (attitude, center) = euclideanSpaceBase.GetAffineFlatAttitudeCenter(points);
        return Flat(center, attitude);
    }

    #endregion

    #region PGA Primal Elements (Dual Representation)

    // For workflows mapping points to 1-blades and planes to n-blades (Primal PGA).
    
    public CanonicalSubspace DualPoint(RealVector position, double weight = 1.0) => Point(position, weight).HodgeDual();

    public CanonicalSubspace DualHyperPlane(RealVector normal, double distance, double weight = 1.0) => HyperPlane(normal, distance, weight).HodgeDual();

    public CanonicalSubspace DualLine(RealVector position, RealVector direction, double weight = 1.0) => Line(position, direction, weight).HodgeDual();

    public CanonicalSubspace DualDirection(RealVector direction, double weight = 1.0)
    {
        var dim = GalileanSpaceBase.Dimensions;
        var n = dim - 1;

        if (direction.Count != n)
            throw new ArgumentException($"Direction dimension must be {n}.");

        var dirPlane = new DenseMatrix(dim, 1);
        for(var i=0; i<n; i++) dirPlane[i,0] = direction[i];
        
        return GalileanSpaceBase.Vector(dirPlane.Column(0), weight);
    }

    public CanonicalSubspace DualFlat(RealVector center, EuclideanSubspace attitude, double weight = 1.0) => Flat(center, attitude, weight).HodgeDual();

    #endregion

    #region PGA Versors & Similitudes (Kinematics & Dynamics)

    /// <summary>
    /// Creates a universal PGA reflection versor across any flat (Plane, Line, or Point).
    /// Plane reflection = 1 reflection. Line reflection (half-turn) = 2 reflections. Point reflection (inversion) = 3 reflections.
    /// </summary>
    public CanonicalSimilitude Reflection(CanonicalSubspace pgaFlat)
    {
        // In PGA, an object's basis vectors are orthogonal in Euclidean space.
        // Applying successive reflections across each of those basis vectors exactly reproduces the reflection across the subspace.
        return new CanonicalSimilitude(GalileanSpaceBase, pgaFlat.BasisMatrix, 1.0);
    }

    /// <summary>
    /// Generates a Motor directly from a Lie Algebra generator (a PGA Bivector).
    /// Evaluates M = exp(B) using the closed-form Schur decomposition.
    /// </summary>
    public CanonicalSimilitude MotorFromBivector(CanonicalSubspace pgaBivector)
    {
        if (pgaBivector.SubspaceDimensions != 2)
            throw new ArgumentException("Generator must be a 2-blade (bivector).");

        var bivectorMatrix = pgaBivector.GetBivectorMatrix();
        return GalileanSpaceBase.SimilitudeFromBivectorIsometryGeneratorMatrix(bivectorMatrix);
    }

    /// <summary>
    /// Extracts the Lie Algebra PGA Bivector generator from a continuous Motor.
    /// Evaluates B = log(M).
    /// </summary>
    public CanonicalSubspace BivectorFromMotor(CanonicalSimilitude motor)
    {
        var bMat = motor.GetLogarithmMatrix();
        return GalileanSpaceBase.BivectorSubspaceFromMatrix(bMat);
    }

    /// <summary>
    /// Performs SE(n) continuous pose interpolation (Motor SLERP) between two motors.
    /// Uses the exact Lie Algebra Log and Exp maps for the shortest-path geodesic interpolation.
    /// </summary>
    /// <param name="motorA">The starting pose/motor.</param>
    /// <param name="motorB">The target pose/motor.</param>
    /// <param name="t">The interpolation parameter [0.0 to 1.0].</param>
    public CanonicalSimilitude MotorInterpolate(CanonicalSimilitude motorA, CanonicalSimilitude motorB, double t)
    {
        if (t <= 0.0) return motorA;
        if (t >= 1.0) return motorB;

        // Relative motor: M_rel = M_B * M_A^-1
        var mRel = motorB.Compose(motorA.GetInverse());

        // Logarithm: B = log(M_rel)
        var bMat = mRel.GetLogarithmMatrix();

        // Scale bivector by t
        bMat.Multiply(t, bMat);

        // Exponential: M_interp = exp(t * B)
        var mInterp = GalileanSpaceBase.SimilitudeFromBivectorIsometryGeneratorMatrix(bMat);

        // Result: M_interp * M_A
        return mInterp.Compose(motorA);
    }

    /// <summary>
    /// Creates a LookAt motor (rigid body transformation) standard in graphics and robotics.
    /// Positions an object at 'position', pointing its -Z axis towards 'target', with its Y axis aligned with 'up'.
    /// </summary>
    public CanonicalSimilitude MotorLookAt3D(ILinFloat64Vector3D position, ILinFloat64Vector3D target, ILinFloat64Vector3D up)
    {
        if (GalileanSpaceBase.Dimensions != 4)
            throw new InvalidOperationException("LookAt motor is only valid in 3D Euclidean spaces (4D PGA).");

        var forwardX = target.X - position.X;
        var forwardY = target.Y - position.Y;
        var forwardZ = target.Z - position.Z;

        var fNorm = Math.Sqrt(forwardX * forwardX + forwardY * forwardY + forwardZ * forwardZ);
        if (fNorm < Tolerances.Geometric) throw new ArgumentException("Position and target are too close.");
        
        forwardX /= fNorm; forwardY /= fNorm; forwardZ /= fNorm;

        // Right = Forward x Up
        var rightX = forwardY * up.Z - forwardZ * up.Y;
        var rightY = forwardZ * up.X - forwardX * up.Z;
        var rightZ = forwardX * up.Y - forwardY * up.X;

        var rNorm = Math.Sqrt(rightX * rightX + rightY * rightY + rightZ * rightZ);
        if (rNorm < Tolerances.Geometric) throw new ArgumentException("Up vector is parallel to forward vector.");

        rightX /= rNorm; rightY /= rNorm; rightZ /= rNorm;

        // TrueUp = Right x Forward
        var upX = rightY * forwardZ - rightZ * forwardY;
        var upY = rightZ * forwardX - rightX * forwardZ;
        var upZ = rightX * forwardY - rightY * forwardX;

        var rotMat = RealMatrix.Build.Dense(3, 3);
        rotMat[0, 0] = rightX; rotMat[1, 0] = upX; rotMat[2, 0] = -forwardX;
        rotMat[0, 1] = rightY; rotMat[1, 1] = upY; rotMat[2, 1] = -forwardY;
        rotMat[0, 2] = rightZ; rotMat[1, 2] = upZ; rotMat[2, 2] = -forwardZ;

        var rotation = EuclideanRotation(rotMat);
        var transVec = RealVector.Build.DenseOfArray([position.X, position.Y, position.Z]);

        return Translation(transVec).Compose(rotation);
    }

    /// <summary>
    /// Creates a PGA Translation versor map.
    /// Acts strictly within the PGA subalgebra using the e_0 null vector.
    /// </summary>
    public CanonicalSimilitude Translation(RealVector pgaTranslationVector)
    {
        var aNorm = pgaTranslationVector.L2Norm();

        if (aNorm < Tolerances.Geometric)
            return GalileanSpaceBase.Similitude(new DenseMatrix(GalileanSpaceBase.Dimensions, 0));

        var dim = GalileanSpaceBase.Dimensions;
        var n = dim - 1;

        var normals = new DenseMatrix(dim, 2);
        var values = normals.Values;

        for (var k = 0; k < n; k++)
        {
            var unitVal = pgaTranslationVector[k] / aNorm;
            values[k] = unitVal;             // Column 0: n1
            values[dim + k] = unitVal;       // Column 1: n2
        }
        
        // In Galilean, e_0 is directly the last basis vector
        var halfNorm = 0.5 * aNorm;
        values[dim + n] = halfNorm;

        return GalileanSpaceBase.Similitude(normals);
    }

    /// <summary>
    /// Creates a PGA Translation versor map that translates from one exact point to another.
    /// </summary>
    public CanonicalSimilitude TranslationFromPoints(RealVector fromPoint, RealVector toPoint)
    {
        var n = GalileanSpaceBase.Dimensions - 1;
        if (fromPoint.Count != n || toPoint.Count != n)
            throw new ArgumentException($"Points must have dimension {n}.");

        return Translation(toPoint - fromPoint);
    }

    /// <summary>
    /// Creates an improper PGA transformation representing a reflection in a hyperplane.
    /// </summary>
    public CanonicalSimilitude HyperPlaneReflection(RealVector euclideanNormal, double originDistance)
    {
        var dim = GalileanSpaceBase.Dimensions;
        var n = dim - 1;

        if (euclideanNormal.Count != n)
            throw new ArgumentException($"Normal dimension must be {n}.");

        var normalsMatrix = DenseMatrix.Create(dim, 1, 0d);
        var span = normalsMatrix.Values;

        if (euclideanNormal is DenseVector denseNormal)
        {
            Array.Copy(denseNormal.Values, span, n);
        }
        else
        {
            for (var i = 0; i < n; i++)
                span[i] = euclideanNormal[i];
        }

        span[dim - 1] = originDistance;

        return new CanonicalSimilitude(GalileanSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Creates a PGA Rotation versor map for a rotation around an arbitrary point in 2D.
    /// </summary>
    public CanonicalSimilitude EuclideanRotationAroundPoint2D(ILinFloat64Vector2D euclideanPoint, LinFloat64PolarAngle angle)
    {
        var dim = GalileanSpaceBase.Dimensions;
        var n = dim - 1;

        if (n != 2)
            throw new InvalidOperationException("This method is only valid for 2D Euclidean spaces.");

        if (Math.Abs(angle.RadiansValue) < Tolerances.Geometric)
            return GalileanSpaceBase.Similitude(new DenseMatrix(dim, 0));

        var (cosHalf, sinHalf) = angle.HalfPolarAngle();

        var pDotN1 = euclideanPoint.X; 
        var pDotN2 = euclideanPoint.X * cosHalf + euclideanPoint.Y * sinHalf;

        var normalsMatrix = DenseMatrix.Create(dim, 2, 0d);
        var span = normalsMatrix.Values;

        // Column 0: n1 = (1, 0)
        span[0] = 1.0;
        span[1] = 0.0;
        
        // Column 1: n2 = (cosHalf, sinHalf)
        span[dim] = cosHalf;
        span[dim + 1] = sinHalf;

        span[dim - 1] = -pDotN1;
        span[dim + dim - 1] = -pDotN2;

        return new CanonicalSimilitude(GalileanSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Creates a PGA Rotation versor map for a rotation around an arbitrary axis in 3D.
    /// </summary>
    public CanonicalSimilitude EuclideanRotationAroundAxis3D(ILinFloat64Vector3D euclideanPoint, ILinFloat64Vector3D axisDirection, LinFloat64PolarAngle angle)
    {
        var dim = GalileanSpaceBase.Dimensions;
        var n = dim - 1;

        if (n != 3)
            throw new InvalidOperationException("This method is only valid for 3D Euclidean spaces.");

        if (Math.Abs(angle.RadiansValue) < Tolerances.Geometric)
            return GalileanSpaceBase.Similitude(new DenseMatrix(dim, 0));

        var axisNorm = axisDirection.L2Norm();
        if (axisNorm < Tolerances.Zero)
            throw new ArgumentException("Axis direction cannot be zero.");

        var d = axisDirection.VectorDivide(axisNorm);

        LinFloat64Vector3D u;
        if (Math.Abs(d[0]) < Math.Abs(d[1]))
        {
            u = Math.Abs(d[0]) < Math.Abs(d[2])
                ? LinFloat64Vector3D.Create(0.0, -d[2], d[1])
                : LinFloat64Vector3D.Create(-d[1], d[0], 0.0);
        }
        else
        {
            u = Math.Abs(d[1]) < Math.Abs(d[2])
                ? LinFloat64Vector3D.Create(d[2], 0.0, -d[0])
                : LinFloat64Vector3D.Create(-d[1], d[0], 0.0);
        }
        u /= u.L2Norm();

        var v = LinFloat64Vector3D.Create(
            d[1] * u[2] - d[2] * u[1],
            d[2] * u[0] - d[0] * u[2], 
            d[0] * u[1] - d[1] * u[0]
        );

        var (cosHalf, sinHalf) = angle.HalfPolarAngle();

        var n1 = u;
        var n2 = cosHalf * u + sinHalf * v;

        var pDotN1 = euclideanPoint.VectorDot(n1);
        var pDotN2 = euclideanPoint.VectorDot(n2);

        var normalsMatrix = DenseMatrix.Create(dim, 2, 0d);
        var span = normalsMatrix.Values;

        for (var i = 0; i < 3; i++)
        {
            span[i] = n1[i];
            span[dim + i] = n2[i];
        }

        span[dim - 1] = -pDotN1;
        span[dim + dim - 1] = -pDotN2;

        return new CanonicalSimilitude(GalileanSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Creates a PGA versor map for a Screw Motion in 3D.
    /// </summary>
    public CanonicalSimilitude ScrewMotion3D(ILinFloat64Vector3D euclideanAxisPoint, ILinFloat64Vector3D axisDirection, LinFloat64PolarAngle rotationAngle, double translationDistance)
    {
        var dim = GalileanSpaceBase.Dimensions;
        var n = dim - 1;

        if (n != 3)
            throw new InvalidOperationException("Screw motion is only valid for 3D Euclidean spaces.");

        var needsRotation = Math.Abs(rotationAngle.RadiansValue) > Tolerances.Geometric;
        var needsTranslation = Math.Abs(translationDistance) > Tolerances.Geometric;

        if (!needsRotation && !needsTranslation)
            return GalileanSpaceBase.Similitude(new DenseMatrix(dim, 0));

        var axisNorm = axisDirection.L2Norm();
        if (axisNorm < Tolerances.Zero)
            throw new ArgumentException("Axis direction cannot be zero.");

        var d = axisDirection.VectorDivide(axisNorm);

        LinFloat64Vector3D u;
        if (Math.Abs(d[0]) < Math.Abs(d[1]))
        {
            u = Math.Abs(d[0]) < Math.Abs(d[2])
                ? LinFloat64Vector3D.Create(0.0, -d[2], d[1])
                : LinFloat64Vector3D.Create(-d[1], d[0], 0.0);
        }
        else
        {
            u = Math.Abs(d[1]) < Math.Abs(d[2])
                ? LinFloat64Vector3D.Create(d[2], 0.0, -d[0])
                : LinFloat64Vector3D.Create(-d[1], d[0], 0.0);
        }
        u /= u.L2Norm();

        var v = LinFloat64Vector3D.Create(
            d[1] * u[2] - d[2] * u[1],
            d[2] * u[0] - d[0] * u[2],
            d[0] * u[1] - d[1] * u[0]
        );

        var colCount = (needsRotation ? 2 : 0) + (needsTranslation ? 2 : 0);
        var normalsMatrix = DenseMatrix.Create(dim, colCount, 0d);
        var span = normalsMatrix.Values;
        var currentOffset = 0;

        if (needsRotation)
        {
            var (cosHalf, sinHalf) = rotationAngle.HalfPolarAngle();

            var n1 = u;
            var n2 = cosHalf * u + sinHalf * v;

            var pDotN1 = euclideanAxisPoint.VectorDot(n1);
            var pDotN2 = euclideanAxisPoint.VectorDot(n2);

            for (var i = 0; i < 3; i++)
            {
                span[currentOffset + i] = n1[i];
                span[currentOffset + dim + i] = n2[i];
            }

            span[currentOffset + dim - 1] = -pDotN1;
            span[currentOffset + dim + dim - 1] = -pDotN2;

            currentOffset += 2 * dim;
        }

        if (needsTranslation)
        {
            for (var i = 0; i < 3; i++)
            {
                span[currentOffset + i] = d[i];
                span[currentOffset + dim + i] = d[i];
            }

            var halfDist = translationDistance / 2.0;
            span[currentOffset + dim - 1] = 0.0;
            span[currentOffset + dim + dim - 1] = halfDist;
        }

        return new CanonicalSimilitude(GalileanSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Base helper to map a Euclidean rotation matrix directly into a pure PGA rotation versor.
    /// Safely restricts e0 (and e_inf) invariance mappings.
    /// </summary>
    public CanonicalSimilitude EuclideanRotation(RealMatrix euclideanRotation)
    {
        var dim = GalileanSpaceBase.Dimensions;
        var n = dim - 1;

        if (euclideanRotation.RowCount != n || euclideanRotation.ColumnCount != n)
            throw new ArgumentException("Rotation matrix must match Euclidean dimensions.");

        var matrix = new DenseMatrix(dim, dim);

        // Embed Euclidean rotation
        matrix.SetSubMatrix(0, 0, euclideanRotation);

        // Galilean preserves e_0 natively
        matrix[n, n] = 1.0;

        return GalileanSpaceBase.SimilitudeFromIsometryMatrix(matrix, 1.0);
    }

    /// <summary>
    /// Pure Euclidean Rotations around the origin are algebraically identical in CGA and PGA. 
    /// </summary>
    public CanonicalSimilitude EuclideanRotationFromQuaternion3D(LinFloat64Quaternion quaternion)
    {
        var dim = GalileanSpaceBase.Dimensions;
        var n = dim - 1;

        if (n != 3)
            throw new InvalidOperationException("This method is only valid for 3D Euclidean spaces.");

        if (quaternion.L2Norm() < Tolerances.Zero)
            throw new ArgumentException("Quaternion cannot be zero.");

        var q = quaternion.Normalize();

        var w = q.Scalar;
        var x = q.ScalarI;
        var y = q.ScalarJ;
        var z = q.ScalarK;

        var r = RealMatrix.Build.Dense(3, 3);
        r[0, 0] = 1.0 - 2.0 * (y * y + z * z);
        r[0, 1] = 2.0 * (x * y - z * w);
        r[0, 2] = 2.0 * (x * z + y * w);
        r[1, 0] = 2.0 * (x * y + z * w);
        r[1, 1] = 1.0 - 2.0 * (x * x + z * z);
        r[1, 2] = 2.0 * (y * z - x * w);
        r[2, 0] = 2.0 * (x * z - y * w);
        r[2, 1] = 2.0 * (y * z + x * w);
        r[2, 2] = 1.0 - 2.0 * (x * x + y * y);

        return EuclideanRotation(r);
    }

    /// <summary>
    /// Creates a PGA Motor (rigid body transformation) from a 3D dual quaternion.
    /// </summary>
    public CanonicalSimilitude MotorFromDualQuaternion3D(in LinFloat64DualQuaternion dualQuaternion)
    {
        var r = dualQuaternion.GetRotation();
        var t = dualQuaternion.GetTranslation();
        
        var translation = t.ToMathNetVector();
        var rotation = EuclideanRotationFromQuaternion3D(r);
        
        // Note: Translation Compose Rotation applies rotation first, then translation.
        return Translation(translation).Compose(rotation);
    }

    /// <summary>
    /// Creates a PGA Point Reflection (Central Inversion) versor map.
    /// In n-D space, this represents successive reflections across n orthogonal planes intersecting at the point.
    /// </summary>
    public CanonicalSimilitude PointReflection(RealVector euclideanPoint)
    {
        var dim = GalileanSpaceBase.Dimensions;
        var n = dim - 1;

        if (euclideanPoint.Count != n)
            throw new ArgumentException($"Point dimension must be {n}.");

        // Requires 'n' reflections (e.g., 3 reflections in 3D)
        var normalsMatrix = DenseMatrix.Create(dim, n, 0d);
        var span = normalsMatrix.Values;

        for (var i = 0; i < n; i++)
        {
            var offset = i * dim;
            var pi = euclideanPoint[i];

            // Normal vector e_i
            span[offset + i] = 1.0;
            
            span[offset + dim - 1] = pi;
        }

        return new CanonicalSimilitude(GalileanSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Creates a PGA Line Reflection (Half-Turn) versor map in 3D.
    /// Equivalent to a 180-degree rotation around an arbitrary line.
    /// </summary>
    public CanonicalSimilitude LineReflection3D(ILinFloat64Vector3D pointOnLine, ILinFloat64Vector3D lineDirection)
    {
        var dim = GalileanSpaceBase.Dimensions;
        var n = dim - 1;

        if (n != 3)
            throw new InvalidOperationException("Line reflection is only valid for 3D Euclidean spaces.");

        var dirNorm = lineDirection.L2Norm();
        if (dirNorm < Tolerances.Zero)
            throw new ArgumentException("Line direction cannot be zero.");

        var d = lineDirection.VectorDivide(dirNorm);

        // 1. Find two orthogonal vectors u, v that are perpendicular to the line direction
        LinFloat64Vector3D u;
        if (Math.Abs(d[0]) < Math.Abs(d[1]))
        {
            u = Math.Abs(d[0]) < Math.Abs(d[2])
                ? LinFloat64Vector3D.Create(0.0, -d[2], d[1])
                : LinFloat64Vector3D.Create(-d[1], d[0], 0.0);
        }
        else
        {
            u = Math.Abs(d[1]) < Math.Abs(d[2])
                ? LinFloat64Vector3D.Create(d[2], 0.0, -d[0])
                : LinFloat64Vector3D.Create(-d[1], d[0], 0.0);
        }
        u /= u.L2Norm();

        var v = LinFloat64Vector3D.Create(
            d[1] * u[2] - d[2] * u[1],
            d[2] * u[0] - d[0] * u[2],
            d[0] * u[1] - d[1] * u[0]
        );

        var normalsMatrix = DenseMatrix.Create(dim, 2, 0d);
        var span = normalsMatrix.Values;

        // Distance from origin to the intersecting planes
        var pDotU = pointOnLine.VectorDot(u);
        var pDotV = pointOnLine.VectorDot(v);

        for (var i = 0; i < 3; i++)
        {
            span[i] = u[i];
            span[dim + i] = v[i];
        }

        span[dim - 1] = -pDotU;
        span[dim + dim - 1] = -pDotV;

        return new CanonicalSimilitude(GalileanSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Creates a PGA Glide Reflection versor map.
    /// Represents a reflection across a hyperplane followed by a translation parallel to that plane.
    /// </summary>
    public CanonicalSimilitude GlideReflection(RealVector euclideanNormal, double originDistance, RealVector translationVector)
    {
        var dim = GalileanSpaceBase.Dimensions;
        var n = dim - 1;

        if (euclideanNormal.Count != n || translationVector.Count != n)
            throw new ArgumentException($"Vectors must have dimension {n}.");

        var tNorm = translationVector.L2Norm();
        if (tNorm < Tolerances.Geometric)
            return HyperPlaneReflection(euclideanNormal, originDistance); // Degrades gracefully to pure reflection

        if (Math.Abs(euclideanNormal.DotProduct(translationVector)) > Tolerances.Geometric)
            throw new ArgumentException("Translation vector must be orthogonal to the plane normal for a proper glide reflection.");

        var normalsMatrix = DenseMatrix.Create(dim, 3, 0d);
        var span = normalsMatrix.Values;

        // Col 0: The Reflection Plane
        for (var i = 0; i < n; i++) 
            span[i] = euclideanNormal[i];
        
        span[dim - 1] = originDistance;

        // Col 1 & 2: The Translation Planes (acting orthogonally to the shift)
        var tDir = translationVector / tNorm;

        for (var i = 0; i < n; i++)
        {
            span[dim + i] = tDir[i];
            span[2 * dim + i] = tDir[i];
        }

        // Apply e_0 shift strictly to the second translation plane
        var halfNorm = 0.5 * tNorm;
        span[2 * dim + dim - 1] = halfNorm;

        return new CanonicalSimilitude(GalileanSpaceBase, normalsMatrix, 1.0);
    }

    /// <summary>
    /// Constructs the minimal proper rigid body motion (Motor) required to align Plane A with Plane B.
    /// Handled entirely through reflection across Plane A, followed by reflection across their bisecting plane.
    /// </summary>
    public CanonicalSimilitude MotorToAlignPlanes(RealVector normalA, double distA, RealVector normalB, double distB)
    {
        var dim = GalileanSpaceBase.Dimensions;
        var n = dim - 1;

        if (normalA.Count != n || normalB.Count != n)
            throw new ArgumentException($"Normals must have dimension {n}.");

        // Determine the bisector plane properties: p_bisect = (p_A + p_B)
        var bisectNormal = normalA + normalB;
        var bisectNormSq = bisectNormal.DotProduct(bisectNormal);

        // Handle the anti-parallel (180 deg opposite) edge case
        if (bisectNormSq < Tolerances.Geometric)
        {
            var ortho = DenseVector.Create(n, 0d);
            var maxIdx = normalA.AbsoluteMaximumIndex();
            ortho[(maxIdx + 1) % n] = 1.0; 
            var tangent = ortho - ortho.DotProduct(normalA) * normalA;
            tangent /= tangent.L2Norm();

            var halfDist = (distA + distB) / 2.0;

            var fallbackMatrix = DenseMatrix.Create(dim, 2, 0d);
            var fSpan = fallbackMatrix.Values;

            // Reflection 1: Plane A
            for (var i = 0; i < n; i++) fSpan[i] = normalA[i];
            
            fSpan[dim - 1] = distA;

            // Reflection 2: Orthogonal plane passing through the midpoint
            for (var i = 0; i < n; i++) fSpan[dim + i] = tangent[i];
            
            fSpan[dim + dim - 1] = halfDist;

            return new CanonicalSimilitude(GalileanSpaceBase, fallbackMatrix, 1.0);
        }

        // Standard Case: 
        // Motor = BisectorPlane * PlaneA
        var bisectNormMag = Math.Sqrt(bisectNormSq);
        bisectNormal /= bisectNormMag;
        var bisectDist = (distA + distB) / bisectNormMag;

        var normalsMatrix = DenseMatrix.Create(dim, 2, 0d);
        var span = normalsMatrix.Values;

        // Col 0: Plane A
        for (var i = 0; i < n; i++) span[i] = normalA[i];
        
        span[dim - 1] = distA;

        // Col 1: Bisector Plane
        for (var i = 0; i < n; i++) span[dim + i] = bisectNormal[i];
        
        span[dim + dim - 1] = bisectDist;

        return new CanonicalSimilitude(GalileanSpaceBase, normalsMatrix, 1.0);
    }

    #endregion    
}