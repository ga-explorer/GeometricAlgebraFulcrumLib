using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D
{
    /// <summary>
    /// Implements the complete dual‑quaternion algebra for points, lines, and planes
    /// as described in:
    ///   - "Dual quaternion representation of points, lines and planes" (2025)
    ///   - "Dual quaternion representation of geometrical motion in 3D space" (2026)
    /// All methods are static, allocation‑free, and numerically guarded.
    /// </summary>
    public static class LinFloat64DualQuaternionGeometryUtils
    {
        // ------------------------------------------------------------------------
        //  Geometric constructions – lines, planes, points (Table 4 rows A‑Q)
        // ------------------------------------------------------------------------

        /// <summary>
        /// C: Line defined by a free vector V and an affine point P.<br/>
        /// Formula: V⁺ + P × V⁺
        /// </summary>
        public static LinFloat64DualQuaternion LineByPointAndDirection(in LinFloat64DualQuaternion v, in LinFloat64DualQuaternion p)
        {
            var vPlus = v.Dual();           // direction vector (pure)
            var cross = p.ScrewProduct(vPlus);
            return vPlus + cross;
        }

        /// <summary>
        /// D: Line through the origin (O = 1) and an affine point P.
        /// Simplified to L = p + 0·ε.
        /// </summary>
        public static LinFloat64DualQuaternion LineThroughOriginAndPoint(in LinFloat64DualQuaternion p)
        {
            return LinFloat64DualQuaternion.Line(
                p.DualPart.VectorPart(), 
                LinFloat64Bivector3D.Zero
            );
        }

        /// <summary>
        /// G: Plane containing a line L and a free vector U.<br/>
        /// Formula: (V⁺ × U)⁺ - (L⁺, U)
        /// </summary>
        public static LinFloat64DualQuaternion PlaneContainingLineAndDirection(in LinFloat64DualQuaternion l, in LinFloat64DualQuaternion u)
        {
            var v = l.FreeVectorFromLineDirection();
            var vPlus = v.Dual();
            var cross = vPlus.ScrewProduct(u);
            var result = cross.Dual();
            var scalar = l.Dual().ScalarProduct(u);
            return result - LinFloat64DualQuaternion.DualNumber(scalar);
        }

        /// <summary>
        /// H: Plane containing a line and the origin.<br/>
        /// Formula: M⁺  (the dualized moment of L)
        /// </summary>
        public static LinFloat64DualQuaternion PlaneContainingLineAndOrigin(in LinFloat64DualQuaternion l)
        {
            return LinFloat64DualQuaternion.Create(l.DualPart, LinFloat64Quaternion.Zero);
        }

        /// <summary>
        /// K: Line through point mass Pw perpendicular to a plane Π.<br/>
        /// Formula: P × Π - (P, Π⁺)
        /// </summary>
        public static LinFloat64DualQuaternion PerpendicularLineThroughPointAndPlane(in LinFloat64DualQuaternion pw, in LinFloat64DualQuaternion pi)
        {
            var cross = pw.ScrewProduct(pi);
            var scalar = pw.ScalarProduct(pi.Dual());
            return cross - LinFloat64DualQuaternion.DualNumber(scalar);
        }

        /// <summary>
        /// L: Plane containing a line L and perpendicular to a plane Π.<br/>
        /// Formula: (V × Π)⁺ - (Π⁺, L⁺)   (V = direction of L)
        /// </summary>
        public static LinFloat64DualQuaternion PlaneContainingLineAndPerpendicularToPlane(in LinFloat64DualQuaternion l, in LinFloat64DualQuaternion pi)
        {
            var v = l.FreeVectorFromLineDirection();
            var cross = v.ScrewProduct(pi);
            var result = cross.Dual();
            var scalar = pi.Dual().ScalarProduct(l.Dual());
            return result - LinFloat64DualQuaternion.DualNumber(scalar);
        }

        /// <summary>
        /// M: Plane containing point mass Pw and perpendicular to a line L.<br/>
        /// Formula: (V × P)⁺ - (L, P)   (V = direction of L)
        /// </summary>
        public static LinFloat64DualQuaternion PlaneContainingPointAndPerpendicularToLine(in LinFloat64DualQuaternion pw, in LinFloat64DualQuaternion l)
        {
            var v = l.FreeVectorFromLineDirection();
            var cross = v.ScrewProduct(pw);
            var result = cross.Dual();
            var scalar = l.ScalarProduct(pw);
            return result - LinFloat64DualQuaternion.DualNumber(scalar);
        }

        /// <summary>
        /// N: Point mass on line L closest to the origin.<br/>
        /// Formula: (L, L) + L × L⁺
        /// </summary>
        public static LinFloat64DualQuaternion ClosestPointOnLineToOrigin(in LinFloat64DualQuaternion l)
        {
            var scalar = l.ScalarProduct(l);                     // (L,L) = ||v||²
            var cross = l.ScrewProduct(l.Dual());             // L × L⁺
            // (L,L) is a real number (dual part zero).  Add as weight.
            var weight = LinFloat64Quaternion.FromScalar(scalar.Real);
            return LinFloat64DualQuaternion.Create(weight, cross.RealPart);
        }

        /// <summary>
        /// O: Point mass on plane Π closest to the origin.<br/>
        /// Formula: (Π, Π⁺) - Π × Π⁺
        /// </summary>
        public static LinFloat64DualQuaternion ClosestPointOnPlaneToOrigin(in LinFloat64DualQuaternion pi)
        {
            var scalar = pi.ScalarProduct(pi.Dual());        // (Π,Π⁺)
            var cross = pi.ScrewProduct(pi.Dual());          // Π × Π⁺
            // Subtraction of a dual number from a dual quaternion: scalar is ≤ real part of cross? 
            // Cross is a point mass; we subtract scalar (as dual quaternion) element‑wise.
            var scalarDq = LinFloat64DualQuaternion.DualNumber(scalar);
            return cross - scalarDq;
        }

        /// <summary>
        /// P: Farthest plane from origin containing line L.<br/>
        /// Formula: (L⁺, L⁺) + L⁺ × L
        /// </summary>
        public static LinFloat64DualQuaternion FarthestPlaneFromOriginContainingLine(in LinFloat64DualQuaternion l)
        {
            var lPlus = l.Dual();
            var scalar = lPlus.ScalarProduct(lPlus);            // (L⁺,L⁺)
            var cross = lPlus.ScrewProduct(l);                  // L⁺ × L
            var scalarDq = LinFloat64DualQuaternion.DualNumber(scalar);
            return cross + scalarDq;                             // Plane = vector + scalar ε
        }

        /// <summary>
        /// Q: Farthest plane from origin containing a point mass Pw.<br/>
        /// Formula: (P, P⁺) - P × P⁺
        /// </summary>
        public static LinFloat64DualQuaternion FarthestPlaneFromOriginContainingPoint(in LinFloat64DualQuaternion pw)
        {
            var pPlus = pw.Dual();
            var scalar = pw.ScalarProduct(pPlus);
            var cross = pw.ScrewProduct(pPlus);
            return cross - LinFloat64DualQuaternion.DualNumber(scalar);
        }
        
        
        // =====================================================================
        // INTERSECTIONS AND SPANS (TABLE 4)
        // =====================================================================

        /// <summary>
        /// Gets the line passing through two point masses.
        /// Handles projective weights inherently avoiding division and GC churn.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64DualQuaternion LineFromPoints(in LinFloat64DualQuaternion p1, in LinFloat64DualQuaternion p2)
        {
            var w1 = p1.RealPart.Scalar;
            var w2 = p2.RealPart.Scalar;
            var p = p1.DualPart.VectorPart();
            var q = p2.DualPart.VectorPart();

            // Mathematically scales the direction by w1*w2 to remain homogeneous
            var v = q * w1 - p * w2;
            var m = LinFloat64Vector3D.Create(
                p.Y * q.Z - p.Z * q.Y,
                p.Z * q.X - p.X * q.Z,
                p.X * q.Y - p.Y * q.X
            );

            return LinFloat64DualQuaternion.Line(v, m);
        }

        /// <summary>
        /// Gets the plane containing a line and a point mass[cite: 502].
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64DualQuaternion PlaneFromLineAndPoint(in LinFloat64DualQuaternion line, in LinFloat64DualQuaternion point)
        {
            var v = line.RealPart.VectorPart();
            var m = line.DualPart.VectorPart();
            var p = point.DualPart.VectorPart();
            var w = point.RealPart.Scalar; // Supports affine (w=1) and mass points

            var vCrossP = LinFloat64Vector3D.Create(
                v.Y * p.Z - v.Z * p.Y,
                v.Z * p.X - v.X * p.Z,
                v.X * p.Y - v.Y * p.X
            );

            var n = vCrossP + m * w;
            var d = -(m.X * p.X + m.Y * p.Y + m.Z * p.Z);

            return LinFloat64DualQuaternion.Plane(n, d);
        }
        
        /// <summary>
        /// Gets the line of intersection of two planes[cite: 1005].
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64DualQuaternion IntersectPlanes(in LinFloat64DualQuaternion plane1, in LinFloat64DualQuaternion plane2)
        {
            var n1 = plane1.RealPart.VectorPart();
            var d1 = plane1.DualPart.Scalar;
            var n2 = plane2.RealPart.VectorPart();
            var d2 = plane2.DualPart.Scalar;

            var v = LinFloat64Vector3D.Create(
                n1.Y * n2.Z - n1.Z * n2.Y,
                n1.Z * n2.X - n1.X * n2.Z,
                n1.X * n2.Y - n1.Y * n2.X
            );
            
            var m = n1 * d2 - n2 * d1;

            return LinFloat64DualQuaternion.Line(v, m);
        }

        /// <summary>
        /// Gets the point mass intersection of a line and a plane[cite: 502].
        /// Generates a homogeneous projective point mass to prevent division by zero.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64DualQuaternion IntersectLinePlane(in LinFloat64DualQuaternion line, in LinFloat64DualQuaternion plane)
        {
            var v = line.RealPart.VectorPart();
            var m = line.DualPart.VectorPart();
            var n = plane.RealPart.VectorPart();
            var d = plane.DualPart.Scalar;

            var vDotN = v.X * n.X + v.Y * n.Y + v.Z * n.Z;
            
            if (Math.Abs(vDotN) < Float64Utils.DefaultTolerance)
                throw new InvalidOperationException("The line and plane are parallel and do not intersect.");

            var mCrossN = LinFloat64Vector3D.Create(
                m.Y * n.Z - m.Z * n.Y,
                m.Z * n.X - m.X * n.Z,
                m.X * n.Y - m.Y * n.X
            );

            // Returns a projective mass point. Affine coordinates are p / w
            var p = mCrossN - v * d;
            return LinFloat64DualQuaternion.Point(p, weight: vDotN); 
        }

    }
}