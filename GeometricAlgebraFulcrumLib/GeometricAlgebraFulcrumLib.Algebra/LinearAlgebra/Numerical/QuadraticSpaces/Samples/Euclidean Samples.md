Here is a comprehensive, production-ready suite of 20 practical code samples showcasing the advanced geometric capabilities of your codebase. 

The examples are structured into **Small Dimensions (2D/3D)** for spatial mechanics and graphics, **Medium Dimensions (10D–50D)** for signal processing and machine learning, and **Large Dimensions (100D+)** for data science and high-dimensional mechanics.

### **I. Initialization & Shared Utilities**
Before running the scenarios, we define a shared context and random data generators. The Euclidean space requires specific numerical tolerances for rank deficiency, equivalence, and geometric operations.

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using MathNet.Numerics.LinearAlgebra.Double;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Subspaces;
// ReSharper disable InconsistentNaming

public static class GeometricAlgebraSamples
{
    // Standard tolerances for double-precision math
    private static readonly NumericalLinearAlgebraTolerances Tolerances = 
        new NumericalLinearAlgebraTolerances(1e-12, 1e-10, 1e-8, 1e-6);

    // Shared Space Instances
    private static readonly EuclideanBilinearSpace Space3D = EuclideanBilinearSpace.Euclidean(3, Tolerances);
    private static readonly EuclideanBilinearSpace Space30D = EuclideanBilinearSpace.Euclidean(30, Tolerances);
    private static readonly EuclideanBilinearSpace Space200D = EuclideanBilinearSpace.Euclidean(200, Tolerances);

    // Helper: Generate Random Dense Vector
    private static Vector GenerateVector(int dim, Random rnd)
    {
        return DenseVector.Create(dim, _ => rnd.NextDouble() * 2.0 - 1.0);
    }
}
```

---

### **II. Small Dimensions (2D / 3D) - Spatial Physics & Robotics**

These problems focus on direct physical interpretations: reflections, rotations, and spatial analysis.

#### **1-7: Kinematics, Collision, and Spatial Geometry**
* **Problem 1 (Collision):** Reflect a velocity vector across a collision hyperplane.
* **Problem 2 (Force Projection):** Project a 3D force vector onto an inclined 2D plane.
* **Problem 3 (Gyroscopic Motion):** Create a spatial rotor (Similarity Map) from an angular velocity bivector.
* **Problem 4 (Intersection):** Find the exact line of intersection (Meet) between two arbitrary 3D planes.
* **Problem 5 (Plane Fitting):** Fit a 2D Euclidean blade to a noisy 3D point cloud using PCA.
* **Problem 6 (Dihedral Angle):** Calculate the principal angles between two rigid bodies' planar faces.
* **Problem 7 (Volume Construction):** Use the Direct Sum to construct a 3D volume (Pseudoscalar) from a 2D plane and a 1D normal.

```csharp
public static class SmallDimensionSamples
{
    /// <summary>
    /// Problem 1: Hyperplane Reflection (Collision Mechanics)
    /// Expected Outcome: The velocity vector's component normal to the wall is inverted.
    /// </summary>
    public static void P1_ReflectVelocity()
    {
        var velocity = DenseVector.OfArray(new[] { 10.0, -5.0, 2.0 });
        var wallNormal = DenseVector.OfArray(new[] { 0.0, 1.0, 0.0 }); // Floor
        
        // Blade representing the entire 3D space
        var spaceBlade = Space3D.GetPseudoscalar(); 
        
        // Reflect across the hyperplane defined by the normal
        var reflectedBlade = spaceBlade.ReflectionInHyperPlane(wallNormal);
        var vOut = reflectedBlade.ReflectionOf(velocity);
        
        Console.WriteLine($"Out Velocity: {vOut}"); // [10, 5, 2]
    }

    /// <summary>
    /// Problem 2: Subspace Projection (Constrained Dynamics)
    /// Expected Outcome: Force vector mapped exactly onto the 2D surface span.
    /// </summary>
    public static void P2_ProjectForceOntoPlane()
    {
        var force = DenseVector.OfArray(new[] { 0.0, -9.81, 0.0 }); // Gravity
        
        // Plane spanned by X and an inclined vector
        var v1 = DenseVector.OfArray(new[] { 1.0, 0.0, 0.0 });
        var v2 = DenseVector.OfArray(new[] { 0.0, 1.0, 1.0 }); 
        
        var inclinedPlane = EuclideanBilinearBlade.FromVectors(Space3D, new[] { v1, v2 });
        var projectedForce = inclinedPlane.ProjectionOf(force);
    }

    /// <summary>
    /// Problem 3: Bivector to Rotor (Angular Velocity Integration)
    /// Expected Outcome: A similarity map representing an exact rigid rotation.
    /// </summary>
    public static void P3_RotorFromBivector()
    {
        // Skew-symmetric matrix (Bivector) representing angular velocity (Spin around Z)
        var bivector = DenseMatrix.OfArray(new[,]
        {
            {  0.0, -1.0,  0.0 },
            {  1.0,  0.0,  0.0 },
            {  0.0,  0.0,  0.0 }
        });

        // Compute R = exp(B) via Schur decomposition and extract Householder reflections
        var rotor = EuclideanSimilarityMap.FromBivectorMatrix(Space3D, bivector);
        var rotatedX = rotor.MapVector(DenseVector.OfArray(new[] { 1.0, 0.0, 0.0 }));
    }

    /// <summary>
    /// Problem 4: Subspace Intersection (Computational Geometry)
    /// Expected Outcome: A 1D EuclideanBlade representing the line where the planes cross.
    /// </summary>
    public static void P4_PlaneIntersection()
    {
        var planeA = EuclideanBilinearBlade.FromVectors(Space3D, new[]
            { DenseVector.OfArray(new[]{1.0,0.0,0.0}), DenseVector.OfArray(new[]{0.0,1.0,0.0}) }); // XY
            
        var planeB = EuclideanBilinearBlade.FromVectors(Space3D, new[]
            { DenseVector.OfArray(new[]{0.0,1.0,0.0}), DenseVector.OfArray(new[]{0.0,0.0,1.0}) }); // YZ

        var intersectionLine = planeA.Meet(planeB); // Yields Y-axis
    }

    /// <summary>
    /// Problem 5: Point Cloud PCA (Computer Vision)
    /// Expected Outcome: An optimal 2D blade minimizing orthogonal least squares error.
    /// </summary>
    public static void P5_FitPlaneToPoints()
    {
        var rnd = new Random(42);
        var points = Enumerable.Range(0, 50).Select(_ => GenerateVector(3, rnd)).ToList();
        
        // Fit a 2D plane (k=2) to the 3D data
        var bestFitPlane = EuclideanBilinearBlade.FromPoints(Space3D, points, 2);
    }

    /// <summary>
    /// Problem 6: Principal Angles (Robotics Assembly)
    /// Expected Outcome: The minimal angle required to align two spatial mechanisms.
    /// </summary>
    public static void P6_DihedralAngle()
    {
        var basePlane = EuclideanBilinearBlade.FromVectors(Space3D, new[]
            { DenseVector.OfArray(new[]{1.0,0.0,0.0}), DenseVector.OfArray(new[]{0.0,1.0,0.0}) });
            
        var tiltedPlane = EuclideanBilinearBlade.FromVectors(Space3D, new[]
            { DenseVector.OfArray(new[]{1.0,0.0,0.0}), DenseVector.OfArray(new[]{0.0,0.707,0.707}) });

        var angleRads = basePlane.GetMinPrincipalAngle(tiltedPlane);
    }

    /// <summary>
    /// Problem 7: Volume Construction (Direct Sum)
    /// Expected Outcome: A blade of grade 3 representing the full ambient space.
    /// </summary>
    public static void P7_ConstructVolume()
    {
        var plane = EuclideanBilinearBlade.FromVectors(Space3D, new[]
            { DenseVector.OfArray(new[]{1.0,0.0,0.0}), DenseVector.OfArray(new[]{0.0,1.0,0.0}) });
        var normal = EuclideanBilinearBlade.FromVectors(Space3D, new[] 
            { DenseVector.OfArray(new[]{0.0,0.0,1.0}) });

        var volume = plane.DirectSum(normal);
    }
}
```

---

### **III. Medium Dimensions (10D–50D) - Signal Processing & ML**

High-dimensional data naturally forms sub-manifolds. These examples utilize orthogonal complements, rejections, and eigenspaces to isolate independent signal components.

#### **8-14: Interference Rejection, Coordinate Transforms, and Stability**
* **Problem 8 (Null Space):** Find the 23D orthogonal complement of a 7D known-signal subspace in 30D.
* **Problem 9 (Gap Distance):** Measure the chordal gap between two 15D signal subspaces to detect concept drift.
* **Problem 10 (Dimensionality Reduction):** Extract coordinates of a 30D signal within a localized 10D PCA subspace.
* **Problem 11 (Noise Rejection):** Filter out a known 5D interference subspace from a 30D sensor reading.
* **Problem 12 (Invariant Modes):** Isolate the stable complex eigenspaces of a 30D dynamic system matrix.
* **Problem 13 (Constrained Least Squares):** Solve $Ax=b$ strictly bounded within a 12D manifold.
* **Problem 14 (Subspace Contraction):** Use Right Contraction ($A \lfloor B$) to cancel out overlapping feature geometries.

```csharp
public static class MediumDimensionSamples
{
    /// <summary>
    /// Problem 8: Orthogonal Complement (Null Space Generation)
    /// Expected Outcome: A 23D blade spanning entirely orthogonal directions to the 7D input.
    /// </summary>
    public static void P8_SignalNullSpace()
    {
        var rnd = new Random(100);
        var signalBasis = Enumerable.Range(0, 7).Select(_ => GenerateVector(30, rnd));
        var signalSpace = EuclideanBilinearBlade.FromVectors(Space30D, signalBasis);

        // Uses Full QR internally for O(N*K^2) stable complement generation
        var nullSpace = signalSpace.Complement();
    }

    /// <summary>
    /// Problem 9: Chordal Distance / Gap (Manifold Drift)
    /// Expected Outcome: A scalar [0, 1] representing the geometric gap distance.
    /// </summary>
    public static void P9_SubspaceGapDistance()
    {
        var rnd = new Random(101);
        var spaceA = EuclideanBilinearBlade.FromVectors(Space30D, Enumerable.Range(0, 15).Select(_ => GenerateVector(30, rnd)));
        var spaceB = EuclideanBilinearBlade.FromVectors(Space30D, Enumerable.Range(0, 15).Select(_ => GenerateVector(30, rnd)));

        var distance = spaceA.GetGapDistance(spaceB);
    }

    /// <summary>
    /// Problem 10: Local Coordinates (Autoencoders / PCA)
    /// Expected Outcome: A 10D dense vector representing the 30D point in local subspace basis.
    /// </summary>
    public static void P10_SubspaceCoordinates()
    {
        var rnd = new Random(102);
        var manifold = EuclideanBilinearBlade.FromVectors(Space30D, Enumerable.Range(0, 10).Select(_ => GenerateVector(30, rnd)));
        var worldSignal = GenerateVector(30, rnd);

        var localCoords = manifold.ToLocalCoordinates(worldSignal); // Vector of length 10
    }

    /// <summary>
    /// Problem 11: Interference Rejection (Radar/Audio)
    /// Expected Outcome: The 30D vector with the 5D interference completely zeroed out.
    /// </summary>
    public static void P11_RejectInterference()
    {
        var rnd = new Random(103);
        var interferenceSpace = EuclideanBilinearBlade.FromVectors(Space30D, Enumerable.Range(0, 5).Select(_ => GenerateVector(30, rnd)));
        var rawReading = GenerateVector(30, rnd);

        var cleanSignal = interferenceSpace.RejectionOf(rawReading);
    }

    /// <summary>
    /// Problem 12: Invariant Eigenspaces (System Stability)
    /// Expected Outcome: A dictionary mapping complex eigenvalues to their invariant real blades.
    /// </summary>
    public static void P12_DynamicInvariantSpaces()
    {
        var rnd = new Random(104);
        var systemMatrix = DenseMatrix.Create(30, 30, (_, _) => rnd.NextDouble());

        // Uses robust Real Schur Reduction to avoid numerical EVD instability
        var eigenspaces = EuclideanBilinearBlade.GetInvariantEigenspaces(Space30D, systemMatrix);
    }

    /// <summary>
    /// Problem 13: Constrained Least Squares
    /// Expected Outcome: A 30D vector strictly contained in the 12D manifold minimizing ||Ax-b||.
    /// </summary>
    public static void P13_ConstrainedOptimization()
    {
        var rnd = new Random(105);
        var manifold = EuclideanBilinearBlade.FromVectors(Space30D, Enumerable.Range(0, 12).Select(_ => GenerateVector(30, rnd)));
        var A = DenseMatrix.Create(30, 30, (_, _) => rnd.NextDouble());
        var b = GenerateVector(30, rnd);

        var optimalX = manifold.SolveConstrainedLeastSquares(A, b);
    }

    /// <summary>
    /// Problem 14: Subspace Right Contraction
    /// Expected Outcome: A 5D blade (15D \lfloor 10D) representing the orthogonal geometry.
    /// </summary>
    public static void P14_RightContraction()
    {
        var rnd = new Random(106);
        var largeSpace = EuclideanBilinearBlade.FromVectors(Space30D, Enumerable.Range(0, 15).Select(_ => GenerateVector(30, rnd)));
        var subFeature = EuclideanBilinearBlade.FromVectors(Space30D, Enumerable.Range(0, 10).Select(_ => GenerateVector(30, rnd)));

        var contracted = largeSpace.RightContraction(subFeature);
    }
}
```

---

### **IV. Large Dimensions (100D+) - Data Science & Advanced Mechanics**

In spaces exceeding $N=100$, numerical stability and algorithm choice (e.g., bypassing full $O(N^3)$ operations where possible) become critical.

#### **15-20: High-Dimensional Alignment, Grassmannian Metrics, and Cartan-Dieudonné**
* **Problem 15 (Procrustes):** Find the optimal isometric rotation mapping a 50D basis to another in 200D.
* **Problem 16 (Cartan-Dieudonné):** Decompose a 200D similarity matrix into an optimal sequence of unit Householder reflections.
* **Problem 17 (Subspace Join):** Compute the geometric union (spanning hull) of two 30D subspaces in 200D.
* **Problem 18 (Batched Transformations):** Apply a complex $200 \times 200$ similarity map strictly to a 10D sub-blade without expanding dimensions.
* **Problem 19 (Grassmannian Geodesic):** Compute the RMS geodesic angle on the Grassmann manifold between two 50D subspaces.
* **Problem 20 (Symmetric Difference):** Extract the unique, non-overlapping topological regions of two 40D feature spaces in 200D.

```csharp
public static class LargeDimensionSamples
{
    /// <summary>
    /// Problem 15: Generalized Procrustes Alignment
    /// Expected Outcome: An Isometry matrix Q where || Q * A - B ||_M is minimized.
    /// </summary>
    public static void P15_AlignHighDimManifolds()
    {
        var rnd = new Random(200);
        var spaceA = EuclideanBilinearBlade.FromVectors(Space200D, Enumerable.Range(0, 50).Select(_ => GenerateVector(200, rnd)));
        var spaceB = EuclideanBilinearBlade.FromVectors(Space200D, Enumerable.Range(0, 50).Select(_ => GenerateVector(200, rnd)));

        // Uses Principal Angles / Euclidean SVD to robustly align bases
        var optimalRotationMatrix = spaceA.GetOptimalSubspaceRotationMatrix(spaceB);
    }

    /// <summary>
    /// Problem 16: Cartan-Dieudonné Decomposition
    /// Expected Outcome: A EuclideanSimilarityMap factoring a 200x200 matrix into reflections.
    /// </summary>
    public static void P16_MatrixDecomposition()
    {
        var rnd = new Random(201);
        // Create a random orthogonal matrix via QR for the test
        var A = DenseMatrix.Create(200, 200, (_, _) => rnd.NextDouble());
        var Q = A.QR().Q; 

        // Extract Scale and up to 200 Householder Reflection normal vectors
        var similarityMap = EuclideanSimilarityMap.FromIsometryMatrix(Space200D, Q, 1.0);
    }

    /// <summary>
    /// Problem 17: Subspace Join (Spanning Hull)
    /// Expected Outcome: A Blade containing the direct sum and the geometric meet.
    /// </summary>
    public static void P17_FeatureSpaceUnion()
    {
        var rnd = new Random(202);
        var features1 = EuclideanBilinearBlade.FromVectors(Space200D, Enumerable.Range(0, 30).Select(_ => GenerateVector(200, rnd)));
        var features2 = EuclideanBilinearBlade.FromVectors(Space200D, Enumerable.Range(0, 30).Select(_ => GenerateVector(200, rnd)));

        var jointSpace = features1.Join(features2); // Max dimension up to 60D
    }

    /// <summary>
    /// Problem 18: Batched Subspace Mapping
    /// Expected Outcome: In-place Rank-1 updates apply a 200D transformation efficiently to a 10D blade.
    /// </summary>
    public static void P18_EfficientSubspaceMapping()
    {
        var rnd = new Random(203);
        var mapMatrix = DenseMatrix.Create(200, 200, (_, _) => rnd.NextDouble()).QR().Q;
        var map = EuclideanSimilarityMap.FromIsometryMatrix(Space200D, mapMatrix, 1.0);
        
        var smallSubspace = EuclideanBilinearBlade.FromVectors(Space200D, Enumerable.Range(0, 10).Select(_ => GenerateVector(200, rnd)));

        // Avoids mapping all 200 dimensions; strictly maps the basis using reflections
        var mappedSubspace = map.MapSubspace(smallSubspace);
    }

    /// <summary>
    /// Problem 19: Grassmannian Geodesic Distance
    /// Expected Outcome: The RMS of the principal angles between two massive subspaces.
    /// </summary>
    public static void P19_GrassmannianDistance()
    {
        var rnd = new Random(204);
        var stateA = EuclideanBilinearBlade.FromVectors(Space200D, Enumerable.Range(0, 50).Select(_ => GenerateVector(200, rnd)));
        var stateB = EuclideanBilinearBlade.FromVectors(Space200D, Enumerable.Range(0, 50).Select(_ => GenerateVector(200, rnd)));

        var rmsAngle = stateA.GetGeodesicDistance(stateB);
    }

    /// <summary>
    /// Problem 20: Symmetric Difference 
    /// Expected Outcome: A blade spanning exactly the vectors that are in A or B, but not both.
    /// </summary>
    public static void P20_TopologicalDifference()
    {
        var rnd = new Random(205);
        // Shared basis
        var shared = Enumerable.Range(0, 10).Select(_ => GenerateVector(200, rnd)).ToList();
        
        var uniqueA = Enumerable.Range(0, 30).Select(_ => GenerateVector(200, rnd)).ToList();
        var uniqueB = Enumerable.Range(0, 30).Select(_ => GenerateVector(200, rnd)).ToList();

        var spaceA = EuclideanBilinearBlade.FromVectors(Space200D, shared.Concat(uniqueA));
        var spaceB = EuclideanBilinearBlade.FromVectors(Space200D, shared.Concat(uniqueB));

        // Resulting blade should essentially capture the 60D span of uniqueA and uniqueB
        var difference = spaceA.SymmetricDifference(spaceB);
    }
}
```