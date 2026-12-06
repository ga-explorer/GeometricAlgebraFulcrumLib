using FluentAssertions;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations;

public static class EuclideanValidations
{
    public static Random RandomGenerator { get; } = new Random(10);

    public static EuclideanQuadraticSpace GetSpace(int n)
    {
        return EuclideanQuadraticSpace.Euclidean(n);
    }

    // ========================================================================
    // 1. Outer Product & Fundamental Duality (existing)
    // ========================================================================

    public static void OuterProductValidations(EuclideanQuadraticSpace spaceBase)
    {
        var n = spaceBase.Dimensions;

        for (var grade = 0; grade <= n; grade++)
        {
            for (var i = 0; i < 10; i++)
            {
                var blade =
                    spaceBase.RandomSubspace(grade, RandomGenerator, 2.5, 2.5);

                blade.Grade.Should().Be(grade);
                blade.SubspaceDimensions.Should().Be(grade);
                blade.SpaceDimensions.Should().Be(n);
                blade.Weight.Should().BeApproximately(2.5, 1e-8);
                blade.GetBasisMatrix().IsIsometry(1e-8).Should().BeTrue();

                blade.Negative().IsNegativeSubspace(blade).Should().BeTrue();
            }
        }

        // Test commutative property of the outer product of blades 
        for (var gradeA = 0; gradeA <= n; gradeA++)
        {
            var bladeA =
                spaceBase.RandomSubspace(gradeA, RandomGenerator, -2.5, 2.5);

            for (var gradeB = 0; gradeB <= n - gradeA; gradeB++)
            {
                var bladeB =
                    spaceBase.RandomSubspace(gradeB, RandomGenerator, -2.5, 2.5);

                var r1 = bladeA.GaOp(bladeB);
                var r2 = bladeB.GaOp(bladeA);

                var expectedSign = (gradeA * gradeB).IsEven() ? 1 : -1;

                r1.Grade.Should().Be(gradeA + gradeB);
                r2.Grade.Should().Be(gradeA + gradeB);
                r1.IsSameSpan(r2).Should().BeTrue();
                r1.GetRelativeScale(r2).Should().BeApproximately(expectedSign, 1e-8);

                // Test associative property of the outer product of blades
                for (var gradeC = 0; gradeC <= n - (gradeA + gradeB); gradeC++)
                {
                    var bladeC =
                        spaceBase.RandomSubspace(gradeC, RandomGenerator, -2.5, 2.5);

                    var s1 = bladeA.GaOp(bladeB).GaOp(bladeC);
                    var s2 = bladeA.GaOp(bladeB.GaOp(bladeC));

                    s1.IsSameSubspace(s2).Should().BeTrue();
                }
            }
        }
    }

    public static void FundamentalDualityValidations(EuclideanQuadraticSpace spaceBase)
    {
        var n = spaceBase.Dimensions;

        for (var gA = 0; gA <= n; gA++)
        {
            var a =
                spaceBase.RandomSubspace(gA, RandomGenerator, -2.5, 2.5);

            for (var gB = 0; gB <= n; gB++)
            {
                var b =
                    spaceBase.RandomSubspace(gB, RandomGenerator, -2.5, 2.5);

                for (var gC = 0; gC <= n; gC++)
                {
                    var c =
                        spaceBase.RandomSubspace(gC, RandomGenerator, -2.5, 2.5);

                    if (gA + gB > gC)
                    {
                        var left = a.GaOp(b).GaLcp(c);
                        var right = a.GaLcp(b.GaLcp(c));

                        left.IsNearZero().Should().BeTrue("Expected zero when gA + gB > gC");
                        right.IsNearZero().Should().BeTrue("Expected zero when gA + gB > gC");
                    }
                    else
                    {
                        var left = a.GaOp(b).GaLcp(c);
                        var right = a.GaLcp(b.GaLcp(c));

                        left.IsSameSubspace(right).Should().BeTrue($"Fundamental duality (A ∧ B) ⌋ C = A ⌋ (B ⌋ C) failed for grades ({gA},{gB},{gC}) in {n}D");
                    }
                }
            }
        }
    }

    // ========================================================================
    // 2. Reversion, Grade Involution & Clifford Conjugate
    // ========================================================================

    /// <summary>
    /// Validates the discrete grade-dependent sign automorphisms:
    /// • Reversion ˜A = (-1)^{k(k-1)/2} A
    /// • Grade involution ˆA = (-1)^k A
    /// • Clifford conjugate A† = ˆ(˜A) = ˜(ˆA) = (-1)^{k(k+1)/2} A
    /// </summary>
    public static void ReversionInvolutionConjugateValidations(EuclideanQuadraticSpace spaceBase)
    {
        var n = spaceBase.Dimensions;

        for (var grade = 0; grade <= n; grade++)
        {
            for (var trial = 0; trial < 5; trial++)
            {
                var blade = spaceBase.RandomSubspace(grade, RandomGenerator, -3.0, 3.0);

                // ˜(˜A) = A  — reversion is an involution
                blade.GaReverse().GaReverse().IsSameSubspace(blade)
                    .Should().BeTrue("˜(˜A) = A  — reversion must be an involution");

                // ˆ(ˆA) = A  — grade involution is an involution
                blade.GaGradeInvolution().GaGradeInvolution().IsSameSubspace(blade)
                    .Should().BeTrue("ˆ(ˆA) = A  — grade involution must be an involution");

                // ˜A = (-1)^{k(k-1)/2} A
                var reverseSign = (grade * (grade - 1) / 2).IsEven() ? 1.0 : -1.0;
                blade.GaReverse().IsSameSubspace(blade.Times(reverseSign))
                    .Should().BeTrue($"˜A = (-1)^{{k(k-1)/2}} A must hold for grade-{grade} blades");

                // ˆA = (-1)^k A
                var involutionSign = grade.IsEven() ? 1.0 : -1.0;
                blade.GaGradeInvolution().IsSameSubspace(blade.Times(involutionSign))
                    .Should().BeTrue($"ˆA = (-1)^k A must hold for grade-{grade} blades");

                // Clifford conjugate: A† = ˆ(˜A) = ˜(ˆA)
                var conj1 = blade.GaCliffordConjugate();
                var conj2 = blade.GaReverse().GaGradeInvolution();
                var conj3 = blade.GaGradeInvolution().GaReverse();

                conj1.IsSameSubspace(conj2)
                    .Should().BeTrue("A† = ˆ(˜A)  — Clifford conjugate must equal grade involution of reverse");
                conj1.IsSameSubspace(conj3)
                    .Should().BeTrue("A† = ˜(ˆA)  — Clifford conjugate must equal reverse of grade involution");

                // A† = (-1)^{k(k+1)/2} A
                var cliffordSign = (grade * (grade + 1) / 2).IsEven() ? 1.0 : -1.0;
                conj1.IsSameSubspace(blade.Times(cliffordSign))
                    .Should().BeTrue($"A† = (-1)^{{k(k+1)/2}} A must hold for grade-{grade} blades");
            }
        }
    }

    // ========================================================================
    // 3. Vector Identities: · , ∧ , ⌋
    // ========================================================================

    /// <summary>
    /// Validates core vector-grade identities:
    /// • a ⌋ b = a · b = ⟨a ∗ b⟩₀
    /// • a ∧ b = -(b ∧ a)
    /// • a ⌋ (b ∧ c) = (a·b)c - (a·c)b   (BAC-CAB rule for left contraction)
    /// • a ∧ a = 0
    /// </summary>
    public static void VectorGeometricProductIdentitiesValidations(EuclideanQuadraticSpace spaceBase)
    {
        var n = spaceBase.Dimensions;

        for (var trial = 0; trial < 20; trial++)
        {
            var a = spaceBase.RandomSubspace(1, RandomGenerator, -2.0, 2.0);
            var b = spaceBase.RandomSubspace(1, RandomGenerator, -2.0, 2.0);
            var c = spaceBase.RandomSubspace(1, RandomGenerator, -2.0, 2.0);

            var dotAB = a.InnerProduct(b);

            // a ⌋ b = a · b = ⟨a ∗ b⟩₀ = a • b  (all inner products coincide for vectors)
            a.GaSp(b).Weight.Should().BeApproximately(dotAB, 1e-8,
                "⟨a ∗ b⟩₀ = a · b  — scalar product of vectors must equal the dot product");
            a.GaLcp(b).Weight.Should().BeApproximately(dotAB, 1e-8,
                "a ⌋ b = a · b  — left contraction of vectors must equal the dot product");
            a.GaRcp(b).Weight.Should().BeApproximately(dotAB, 1e-8,
                "a ⌊ b = a · b  — right contraction of vectors must equal the dot product");
            a.GaFdp(b).Weight.Should().BeApproximately(dotAB, 1e-8,
                "a • b = a · b  — fat dot of vectors must equal the dot product");

            // a ∧ b = -(b ∧ a)
            var aWedgeB = a.GaOp(b);
            var bWedgeA = b.GaOp(a);
            aWedgeB.IsNegativeSubspace(bWedgeA)
                .Should().BeTrue("a ∧ b = -(b ∧ a)  — outer product of vectors must be anticommutative");

            // a ∧ a = 0
            a.GaOp(a).IsNearZero()
                .Should().BeTrue("a ∧ a = 0  — wedge of a vector with itself must vanish");

            // a ⌋ (b ∧ c) = (a·b)c - (a·c)b   (vector-on-bivector contraction)
            var lhs = a.GaLcp(b.GaOp(c));
            var expectedVec = c.ToVector() * dotAB - b.ToVector() * a.InnerProduct(c);
            var expected = spaceBase.Vector(expectedVec);

            lhs.IsSameSubspace(expected)
                .Should().BeTrue("a ⌋ (b ∧ c) = (a·b)c - (a·c)b  — vector left contraction on bivector must satisfy the BAC-CAB identity");

            // a ⌋ a = ||a||²  (self-contraction yields squared norm)
            a.GaLcp(a).IsScalar().Should().BeTrue("a ⌋ a must yield a scalar");
            a.GaLcp(a).Weight.Should().BeApproximately(a.HermitianNormSquared(), 1e-8,
                "a ⌋ a = ||a||²  — self-contraction must equal the squared Hermitian norm");
        }
    }

    // ========================================================================
    // 4. Inverse, Norm & Duality
    // ========================================================================

    /// <summary>
    /// Validates blade inversion and Hodge-duality relationships:
    /// • A⁻¹ = ˜A / ||A||²
    /// • ⟨A ∗ A⁻¹⟩₀ = 1
    /// • ||A||² = ⟨A ˜A⟩₀
    /// • grade(∗A) = n - grade(A)
    /// • A ⊥ ∗A  (blade and its dual are orthogonal)
    /// </summary>
    public static void InverseNormDualityValidations(EuclideanQuadraticSpace spaceBase)
    {
        var n = spaceBase.Dimensions;

        for (var grade = 0; grade <= n; grade++)
        {
            for (var trial = 0; trial < 5; trial++)
            {
                // Non-zero weight required for invertibility
                var blade = spaceBase.RandomSubspace(grade, RandomGenerator, 1.5, 3.0);

                // A⁻¹ = ˜A / ||A||²
                var inverse = blade.GaInverse();
                var expectedInverse = blade.GaReverse().Divide(blade.MagnitudeSquared());
                inverse.IsSameSubspace(expectedInverse)
                    .Should().BeTrue("A⁻¹ = ˜A / ||A||²  — inverse must equal reverse divided by squared magnitude");

                // ⟨A ∗ A⁻¹⟩₀ = 1
                blade.GaSp(inverse).Weight.Should().BeApproximately(1.0, 1e-6,
                    "⟨A ∗ A⁻¹⟩₀ = 1  — scalar product of blade with its inverse must be unity");

                // ||A||² = ⟨A ˜A⟩₀
                var magSq = blade.MagnitudeSquared();
                blade.GaSp(blade.GaReverse()).Weight.Should().BeApproximately(magSq, 1e-8,
                    "||A||² = ⟨A ˜A⟩₀  — magnitude squared must equal scalar product with reverse");

                // In Euclidean space: ||A||²_H = ||A||²  (Hermitian and geometric norms coincide)
                blade.HermitianNormSquared().Should().BeApproximately(Math.Abs(magSq), 1e-8,
                    "In Euclidean space, ||A||²_H = ||A||²  — Hermitian and geometric norms must coincide");

                // Hodge dual flips grade: grade(∗A) = n - k
                var dual = blade.HodgeDual();
                dual.Grade.Should().Be(n - grade,
                    "grade(∗A) = n - grade(A)  — Hodge dual must flip the grade");

                // Double duality: for scalars and pseudoscalars the exact subspace is restored
                var doubleDual = dual.HodgeDual();
                if (grade == 0)
                {
                    doubleDual.IsSameSubspace(blade)
                        .Should().BeTrue("∗(∗α) = α  — double dual of a scalar must restore the scalar");
                }
                else if (grade == n)
                {
                    doubleDual.IsSameSubspace(blade)
                        .Should().BeTrue("∗(∗I) = I  — double dual of pseudoscalar must restore the pseudoscalar");
                }
                else
                {
                    doubleDual.Grade.Should().Be(grade,
                        "∗(∗A) must restore the original grade");
                    doubleDual.IsSameSpan(blade)
                        .Should().BeTrue("∗(∗A) must span the same space as A");
                }

                // Orthogonality: A and ∗A are metric-orthogonal in Euclidean space
                if (grade > 0 && grade < n)
                {
                    blade.IsOrthogonalTo(dual)
                        .Should().BeTrue("A ⊥ ∗A  — blade and its Hodge dual must be orthogonal in Euclidean space");
                }
            }
        }
    }

    // ========================================================================
    // 5. Projection, Rejection & Reflection
    // ========================================================================

    /// <summary>
    /// Validates metric-aware projection and reflection isometries:
    /// • P(P(v)) = P(v)  (idempotence)
    /// • v = P(v) + R(v)
    /// • P(v) · R(v) = 0
    /// • Ref(Ref(v)) = v  (involution)
    /// • ||Ref(v)|| = ||v||
    /// </summary>
    public static void ProjectionReflectionValidations(EuclideanQuadraticSpace spaceBase)
    {
        var n = spaceBase.Dimensions;

        for (var trial = 0; trial < 15; trial++)
        {
            var blade = spaceBase.RandomSubspace(RandomGenerator.Next(1, n + 1), RandomGenerator, -2.0, 2.0);
            var vector = spaceBase.RandomSubspace(1, RandomGenerator, -2.0, 2.0).ToVector();

            // Projection idempotence: P(P(v)) = P(v)
            var proj1 = blade.ProjectVector(vector);
            var proj2 = blade.ProjectVector(proj1);
            (proj1 - proj2).L2Norm().Should().BeApproximately(0.0, 1e-8,
                "P(P(v)) = P(v)  — projection onto a subspace must be idempotent");

            // Rejection is orthogonal to projection: P(v) ⊥ R(v)
            var rej = blade.RejectVector(vector);
            proj1.DotProduct(rej).Should().BeApproximately(0.0, 1e-8,
                "P(v) · R(v) = 0  — projection and rejection must be orthogonal");

            // Direct sum decomposition: v = P(v) + R(v)
            (vector - (proj1 + rej)).L2Norm().Should().BeApproximately(0.0, 1e-8,
                "v = P(v) + R(v)  — vector must decompose into projection and rejection");

            // Reflection is an involution: Ref(Ref(v)) = v
            var refl1 = blade.ReflectVector(vector);
            var refl2 = blade.ReflectVector(refl1);
            (vector - refl2).L2Norm().Should().BeApproximately(0.0, 1e-8,
                "Ref(Ref(v)) = v  — double reflection must restore the original vector");

            // Reflection preserves Euclidean norm: isometry
            refl1.L2Norm().Should().BeApproximately(vector.L2Norm(), 1e-8,
                "||Ref(v)|| = ||v||  — reflection must preserve the Euclidean norm");
        }
    }

    // ========================================================================
    // 6. Meet, Join & Grassmann Relations
    // ========================================================================

    /// <summary>
    /// Validates set-theoretic blade operations and the Grassmann identity:
    /// • dim(A ∧ B) + dim(A ∨ B) = dim(A) + dim(B)
    /// • A ∧ B ⊆ A,B  and  A,B ⊆ A ∨ B
    /// • A ∧ B = B ∧ A   and   A ∨ B = B ∨ A   (commutative up to span)
    /// </summary>
    public static void MeetJoinGrassmannValidations(EuclideanQuadraticSpace spaceBase)
    {
        var n = spaceBase.Dimensions;

        for (var trial = 0; trial < 30; trial++)
        {
            var gA = RandomGenerator.Next(0, n + 1);
            var gB = RandomGenerator.Next(0, n + 1);

            var bladeA = spaceBase.RandomSubspace(gA, RandomGenerator, -2.5, 2.5);
            var bladeB = spaceBase.RandomSubspace(gB, RandomGenerator, -2.5, 2.5);

            var meet = bladeA.Meet(bladeB);
            var join = bladeA.Join(bladeB);

            // Grassmann relation: dim(Meet) + dim(Join) = dim(A) + dim(B)
            (meet.Grade + join.Grade).Should().Be(gA + gB,
                "dim(A ∧ B) + dim(A ∨ B) = dim(A) + dim(B)  — Grassmann relation must hold");

            // Meet is contained in both operands
            if (meet.Grade > 0)
            {
                bladeA.Contains(meet).Should().BeTrue("A ∧ B ⊆ A  — meet must be contained in the first subspace");
                bladeB.Contains(meet).Should().BeTrue("A ∧ B ⊆ B  — meet must be contained in the second subspace");
            }

            // Join contains both operands
            if (join.Grade > 0)
            {
                join.Contains(bladeA).Should().BeTrue("A ⊆ A ∨ B  — join must contain the first subspace");
                join.Contains(bladeB).Should().BeTrue("B ⊆ A ∨ B  — join must contain the second subspace");
            }

            // Commutativity up to span
            var meetBA = bladeB.Meet(bladeA);
            meet.IsSameSpan(meetBA).Should().BeTrue("A ∧ B = B ∧ A  — meet must be commutative up to span");

            var joinBA = bladeB.Join(bladeA);
            join.IsSameSpan(joinBA).Should().BeTrue("A ∨ B = B ∨ A  — join must be commutative up to span");
        }
    }

    // ========================================================================
    // 7. Nested Subspace Identities
    // ========================================================================

    /// <summary>
    /// Validates identities when one blade is contained in another:
    /// • If B ⊆ A, then A ∧ B = B  and  A ∨ B = A
    /// • Proj_A(B) = B
    /// • Proj_A(Proj_A(B)) = Proj_A(B)
    /// </summary>
    public static void NestedSubspaceValidations(EuclideanQuadraticSpace spaceBase)
    {
        var n = spaceBase.Dimensions;

        for (var trial = 0; trial < 10; trial++)
        {
            var gA = RandomGenerator.Next(1, n + 1);
            var bladeA = spaceBase.RandomSubspace(gA, RandomGenerator, -2.0, 2.0);

            // Project a random subspace onto A to guarantee containment
            var gB = RandomGenerator.Next(0, gA + 1);
            var randomB = spaceBase.RandomSubspace(gB, RandomGenerator, -2.0, 2.0);
            var bladeB = bladeA.ProjectSubspace(randomB);

            // B must now lie inside A
            bladeA.Contains(bladeB).Should().BeTrue("Proj_A(B) ⊆ A  — projected subspace must lie within the target");

            // Meet / join identities for nested subspaces
            var meet = bladeA.Meet(bladeB);
            var join = bladeA.Join(bladeB);

            meet.IsSameSpan(bladeB).Should().BeTrue("If B ⊆ A, then A ∧ B = B");
            join.IsSameSpan(bladeA).Should().BeTrue("If B ⊆ A, then A ∨ B = A");

            // Idempotence of subspace projection
            var proj2 = bladeA.ProjectSubspace(bladeB);
            proj2.IsSameSubspace(bladeB).Should().BeTrue("Proj_A(Proj_A(B)) = Proj_A(B)  — subspace projection must be idempotent");
        }
    }

    // ========================================================================
    // 8. Scalar Homogeneity
    // ========================================================================

    /// <summary>
    /// Validates that scalar factors distribute through the core products:
    /// • (sA) ∧ B = A ∧ (sB) = s(A ∧ B)
    /// • (sA) ⌋ B = s(A ⌋ B)   when grades permit
    /// </summary>
    public static void ScalarMultiplicationValidations(EuclideanQuadraticSpace spaceBase)
    {
        var n = spaceBase.Dimensions;

        for (var trial = 0; trial < 10; trial++)
        {
            var gA = RandomGenerator.Next(0, n + 1);
            var gB = RandomGenerator.Next(0, n - gA + 1);

            var bladeA = spaceBase.RandomSubspace(gA, RandomGenerator, -2.0, 2.0);
            var bladeB = spaceBase.RandomSubspace(gB, RandomGenerator, -2.0, 2.0);

            var s = RandomGenerator.NextDouble() * 4.0 - 2.0;

            // (sA) ∧ B = A ∧ (sB) = s(A ∧ B)
            var lhsWedge = bladeA.Times(s).GaOp(bladeB);
            var midWedge = bladeA.GaOp(bladeB.Times(s));
            var rhsWedge = bladeA.GaOp(bladeB).Times(s);

            lhsWedge.IsSameSubspace(midWedge).Should().BeTrue(
                "(sA) ∧ B = A ∧ (sB)  — scalar must factor out symmetrically from outer product");
            lhsWedge.IsSameSubspace(rhsWedge).Should().BeTrue(
                "(sA) ∧ B = s(A ∧ B)  — scalar must factor out of outer product");

            // (sA) ⌋ B = s(A ⌋ B)  when grade(A) ≤ grade(B)
            if (gA <= gB)
            {
                var lhsLcp = bladeA.Times(s).GaLcp(bladeB);
                var rhsLcp = bladeA.GaLcp(bladeB).Times(s);
                lhsLcp.IsSameSubspace(rhsLcp).Should().BeTrue(
                    "(sA) ⌋ B = s(A ⌋ B)  — scalar must factor out of left contraction");
            }
        }
    }

    // ========================================================================
    // 9. Fat Dot & Grade Selection
    // ========================================================================

    /// <summary>
    /// Validates the symmetric "fat dot" inner product • :
    /// • grade(A • B) = |grade(A) - grade(B)|
    /// • For equal grades: A • B = A ∗ B  (scalar product)
    /// </summary>
    public static void FatDotSymmetryValidations(EuclideanQuadraticSpace spaceBase)
    {
        var n = spaceBase.Dimensions;

        for (var trial = 0; trial < 15; trial++)
        {
            var gA = RandomGenerator.Next(0, n + 1);
            var gB = RandomGenerator.Next(0, n + 1);

            var bladeA = spaceBase.RandomSubspace(gA, RandomGenerator, -2.0, 2.0);
            var bladeB = spaceBase.RandomSubspace(gB, RandomGenerator, -2.0, 2.0);

            var fdp = bladeA.GaFdp(bladeB);
            var expectedGrade = Math.Abs(gA - gB);

            // Grade selection: |gA - gB|
            fdp.Grade.Should().Be(expectedGrade,
                "grade(A • B) = |grade(A) - grade(B)|  — fat dot must yield the grade difference");

            // For equal grades, fat dot coincides with scalar product ∗
            if (gA == gB)
            {
                var sp = bladeA.GaSp(bladeB);
                fdp.IsSameSubspace(sp).Should().BeTrue(
                    "A • B = A ∗ B  — fat dot of equal-grade blades must equal the scalar product");
            }
        }
    }

    // ========================================================================
    // 10. Bivector Exponential (Rotors)
    // ========================================================================

    /// <summary>
    /// Validates the closed-form exponential of Euclidean bivectors:
    /// • For B² &lt; 0 :  exp(B) = cos(|B|) + sin(|B|)/|B| · B
    /// • For small |B|: exp(B) ≈ 1 + B
    /// </summary>
    public static void BivectorExponentialValidations(EuclideanQuadraticSpace spaceBase)
    {
        var n = spaceBase.Dimensions;
        if (n < 2) return;

        for (var trial = 0; trial < 10; trial++)
        {
            var bivector = spaceBase.RandomSubspace(2, RandomGenerator, -1.5, 1.5);

            // In Euclidean space bivectors square negative: B² = -||B||²
            var signature = bivector.Squared();
            var alpha = bivector.Magnitude();

            var (scalar, blade) = bivector.GaExp();

            // Scalar part must be cos(α) because B² &lt; 0 in Euclidean space
            scalar.Should().BeApproximately(Math.Cos(alpha), 1e-8,
                "exp(B) scalar part must equal cos(||B||) for Euclidean bivectors");

            // Blade part must retain grade 2
            blade.Grade.Should().Be(2,
                "exp(B) blade part must retain bivector grade");

            // For infinitesimal bivectors: exp(B) ≈ 1 + B
            if (alpha < 0.00015)
            {
                scalar.Should().BeApproximately(1.0, 0.02,
                    "exp(B) ≈ 1 for infinitesimal bivectors");
                blade.IsSameSubspace(bivector).Should().BeTrue(
                    "exp(B) ≈ 1 + B for infinitesimal bivectors");
            }
        }
    }

    // ========================================================================
    // 11. Contraction with Pseudoscalar (Duality via ⌋)
    // ========================================================================

    /// <summary>
    /// Validates that left/right contraction with the pseudoscalar I
    /// reproduces the Hodge dual ∗A:
    /// • A ⌋ I = ∗A
    /// • I ⌊ A = ∗A
    /// </summary>
    public static void ContractionWithPseudoscalarValidations(EuclideanQuadraticSpace spaceBase)
    {
        var n = spaceBase.Dimensions;
        var I = spaceBase.Pseudoscalar();

        for (var grade = 0; grade <= n; grade++)
        {
            var blade = spaceBase.RandomSubspace(grade, RandomGenerator, -2.0, 2.0);
            var dual = blade.GaUndual();

            // A ⌋ I = ∗A  (left contraction with pseudoscalar yields dual)
            var lcp = blade.GaLcp(I);
            lcp.IsSameSpan(dual).Should().BeTrue(
                "A ⌋ I = ∗A  — left contraction with pseudoscalar must yield the Hodge dual");

            // I ⌊ A = ∗A  (right contraction with pseudoscalar yields dual)
            var rcp = I.GaRcp(blade);
            rcp.IsSameSpan(dual).Should().BeTrue(
                "I ⌊ A = ∗A  — right contraction with pseudoscalar must yield the Hodge dual");

            // For scalars and pseudoscalars the match should be exact (same subspace, not just span)
            if (grade == 0 || grade == n)
            {
                lcp.IsSameSubspace(dual).Should().BeTrue(
                    "A ⌋ I = ∗A exactly for grade 0 and grade n");
                rcp.IsSameSubspace(dual).Should().BeTrue(
                    "I ⌊ A = ∗A exactly for grade 0 and grade n");
            }
        }
    }

    // ========================================================================
    // 12. Norm Consistency
    // ========================================================================

    /// <summary>
    /// Validates internal consistency of magnitude and norm functions:
    /// • ||A|| = √|⟨A ˜A⟩₀|
    /// • ||A||²_H ≥ 0
    /// • In Euclidean space: ||A||²_H = ⟨A ˜A⟩₀
    /// </summary>
    public static void NormConsistencyValidations(EuclideanQuadraticSpace spaceBase)
    {
        var n = spaceBase.Dimensions;

        for (var grade = 0; grade <= n; grade++)
        {
            for (var trial = 0; trial < 5; trial++)
            {
                var blade = spaceBase.RandomSubspace(grade, RandomGenerator, -3.0, 3.0);

                // ||A|| = √|⟨A ˜A⟩₀|
                blade.Magnitude().Should().BeApproximately(Math.Sqrt(Math.Abs(blade.MagnitudeSquared())), 1e-8,
                    "||A|| = √|⟨A ˜A⟩₀|  — magnitude must be consistent with squared magnitude");

                // Hermitian norm is non-negative by construction
                blade.HermitianNormSquared().Should().BeGreaterThanOrEqualTo(0.0,
                    "||A||²_H ≥ 0  — Hermitian squared norm must be non-negative");

                // Euclidean metric is positive definite: Hermitian = Geometric
                blade.HermitianNormSquared().Should().BeApproximately(blade.MagnitudeSquared(), 1e-8,
                    "In Euclidean space, ||A||²_H = ⟨A ˜A⟩₀  — Hermitian and geometric norms must coincide");
            }
        }
    }

    // ========================================================================
    // 13. Subspace Reflection (Blade-on-Blade)
    // ========================================================================

    /// <summary>
    /// Validates that reflecting a blade in a mirror blade twice restores it:
    /// • Ref_M(Ref_M(A)) = A
    /// </summary>
    public static void SubspaceReflectionValidations(EuclideanQuadraticSpace spaceBase)
    {
        var n = spaceBase.Dimensions;

        for (var trial = 0; trial < 10; trial++)
        {
            var gMirror = RandomGenerator.Next(1, n + 1);
            var gTarget = RandomGenerator.Next(0, n + 1);

            var mirror = spaceBase.RandomSubspace(gMirror, RandomGenerator, -2.0, 2.0);
            var target = spaceBase.RandomSubspace(gTarget, RandomGenerator, -2.0, 2.0);

            // Double reflection in the same mirror must restore the blade
            var refl1 = mirror.ReflectSubspace(target);
            var refl2 = mirror.ReflectSubspace(refl1);

            refl2.IsSameSubspace(target).Should().BeTrue(
                "Ref_M(Ref_M(A)) = A  — double reflection of a blade in a mirror must restore the original blade");
        }
    }

    // ========================================================================
    // 14. Symmetric Difference (Δ)
    // ========================================================================

    /// <summary>
    /// Validates the symmetric difference Δ and its relationship to meet ∧ and join ∨:
    /// • Δ(A,B) ∨ (A ∧ B) = A ∨ B
    /// • Δ(A,B) ∧ (A ∧ B) = 0
    /// </summary>
    public static void SymmetricDifferenceValidations(EuclideanQuadraticSpace spaceBase)
    {
        var n = spaceBase.Dimensions;

        for (var trial = 0; trial < 10; trial++)
        {
            var gA = RandomGenerator.Next(0, n + 1);
            var gB = RandomGenerator.Next(0, n + 1);

            var bladeA = spaceBase.RandomSubspace(gA, RandomGenerator, -2.0, 2.0);
            var bladeB = spaceBase.RandomSubspace(gB, RandomGenerator, -2.0, 2.0);

            var symDiff = bladeA.SymmetricDifference(bladeB);
            var meet = bladeA.Meet(bladeB);
            var join = bladeA.Join(bladeB);

            // Δ(A,B) ∨ (A ∧ B) = A ∨ B  (symmetric difference plus meet reconstructs join)
            var reconstructed = symDiff.Join(meet);
            reconstructed.IsSameSpan(join).Should().BeTrue(
                "Δ(A,B) ∨ (A ∧ B) = A ∨ B  — symmetric difference and meet must reconstruct the join");

            // Δ(A,B) ∧ (A ∧ B) = 0  (symmetric difference and meet are disjoint)
            symDiff.Meet(meet).IsNearZero().Should().BeTrue(
                "Δ(A,B) ∧ (A ∧ B) = 0  — symmetric difference must be disjoint from the meet");
        }
    }

    // ========================================================================
    // Master Validation Dispatcher
    // ========================================================================

    public static void ValidateAll()
    {
        true.Should().BeTrue();
        Console.Clear();

        for (var n = 2; n <= 12; n++)
        {
            Console.WriteLine($"Validating {n}-dimensions");

            var space = GetSpace(n);

            for (var i = 0; i < 10; i++)
            {
                OuterProductValidations(space);
                FundamentalDualityValidations(space);

                // ── New geometric-algebra identity validations ──
                ReversionInvolutionConjugateValidations(space);
                VectorGeometricProductIdentitiesValidations(space);
                InverseNormDualityValidations(space);
                ProjectionReflectionValidations(space);
                MeetJoinGrassmannValidations(space);
                NestedSubspaceValidations(space);
                ScalarMultiplicationValidations(space);
                FatDotSymmetryValidations(space);
                BivectorExponentialValidations(space);
                ContractionWithPseudoscalarValidations(space);
                NormConsistencyValidations(space);
                SubspaceReflectionValidations(space);
                SymmetricDifferenceValidations(space);
            }

            Console.WriteLine("");
        }
    }
}