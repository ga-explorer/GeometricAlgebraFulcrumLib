using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Samples;

using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

public static class MinkowskiQuadraticSpaceSamples
{
    public static void BasicOperationsExample()
    {
        const int n = 3;

        var space = CanonicalQuadraticSpace.Minkowski(n + 2);

        // (n+2) dimensional Conformal Space for nD Euclidean Geometry: {e1, e2, ..., en, e+, e-}
        var ep = space.BasisSubspace(n);
        var en = space.BasisSubspace(n + 1);
        
        // Basis null CGA vectors
        var no = (en - ep) / 2;
        var ni = en + ep;

        LinFloat64Vector3D q1 = (3d, 2d, -1d);
        LinFloat64Vector3D q2 = (1d, -3d, 4d);
        var p1 = EncodePoint(q1);
        var p2 = EncodePoint(q2);

        var sp = -2 * p1.InnerProduct(p2);

        Console.WriteLine("Euclidean distance example:");
        Console.WriteLine(p1.Weight);
        Console.WriteLine(p1.BasisMatrix);
        Console.WriteLine(p2.Weight);
        Console.WriteLine(p2.BasisMatrix);
        Console.WriteLine((q2 - q1).L2NormSquared());
        Console.WriteLine(sp);
        Console.WriteLine();

        LinFloat64Vector3D q3 = (2d, 1d, -3d);
        LinFloat64Vector3D q4 = (4d, -2d, -5d);
        var p3 = EncodePoint(q3);
        var p4 = EncodePoint(q4);

        var opnsSphere = 
            p1.DirectSum(p2, p3, p4);
        
        var ipnsSphere = 
            opnsSphere.Complement();

        Console.WriteLine("Sphere example:");
        Console.WriteLine(opnsSphere.BasisMatrix);
        Console.WriteLine(ipnsSphere.BasisMatrix);

        return;

        CanonicalSubspace EncodePoint(LinFloat64Vector3D point)
        {
            var norm2 = point.L2NormSquared();

            return no + space.Vector(point.X, point.Y, point.Z) + 0.5 * norm2 * ni;
        }

        double GetIpnsSphereRadiusSquared(CanonicalSubspace ipnsSphere)
        {
            return -ipnsSphere.InnerProduct(ipnsSphere) / ipnsSphere.InnerProduct(ni).Square();
        }

        RealVector GetIpnsSphereCenter(CanonicalSubspace ipnsSphere)
        {
            var vector = ipnsSphere.ToVector();

            var weight = (vector[n] + vector[n + 1]) * ipnsSphere.Weight;

            return vector.SubVector(0, n) / weight;
        }

        (LinFloat64Vector3D Center, double Radius) GetSphere3D(LinFloat64Vector3D p1, LinFloat64Vector3D p2, LinFloat64Vector3D p3, LinFloat64Vector3D p4)
        {
            // Calculate the relative differences to p1
            var v21 = p1 - p2;
            var v31 = p1 - p3;
            var v41 = p1 - p4;

            // Calculate the "B" vector in the Ax = B linear system
            // These represent (x1^2 + y1^2 + z1^2) - (xi^2 + yi^2 + zi^2)
            var b2 = p1.L2NormSquared() - p2.L2NormSquared();
            var b3 = p1.L2NormSquared() - p3.L2NormSquared();
            var b4 = p1.L2NormSquared() - p4.L2NormSquared();

            // We solve the system using Cramer's Rule for a 3x3 matrix
            // The matrix columns are 2 * (x1-xi, y1-yi, z1-zi)
            var det = 2 * (v21.X * (v31.Y * v41.Z - v41.Y * v31.Z) -
                             v21.Y * (v31.X * v41.Z - v41.X * v31.Z) +
                             v21.Z * (v31.X * v41.Y - v41.X * v31.Y));

            // If the determinant is zero (or very close), the points are coplanar or collinear
            if (Math.Abs(det) < 1e-12d) 
                return (LinFloat64Vector3D.Zero, 0);

            // Calculate Center components using Cramer's Rule
            var detX = 
                b2 * (v31.Y * v41.Z - v41.Y * v31.Z) -
                v21.Y * (b3 * v41.Z - b4 * v31.Z) +
                v21.Z * (b3 * v41.Y - b4 * v31.Y);

            var detY = 
                v21.X * (b3 * v41.Z - b4 * v31.Z) -
                b2 * (v31.X * v41.Z - v41.X * v31.Z) +
                v21.Z * (v31.X * b4 - v41.X * b3);

            var detZ = 
                v21.X * (v31.Y * b4 - v41.Y * b3) -
                v21.Y * (v31.X * b4 - v41.X * b3) +
                b2 * (v31.X * v41.Y - v41.X * v31.Y);

            var center = LinFloat64Vector3D.Create(detX / det, detY / det, detZ / det);
            var radius = center.GetDistanceToPoint(p1);

            return (center, radius);
        }
    }
}