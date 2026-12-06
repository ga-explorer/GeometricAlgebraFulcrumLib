using System;
using System.Collections.Generic;
using FluentAssertions;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;
using NUnit.Framework;

namespace GeometricAlgebraFulcrumLib.UnitTests.Algebra
{
    using RealVector = Vector<double>;

    /// <summary>
    /// Comprehensive test suite for Geometric Algebra identities on Euclidean quadratic forms.
    /// 
    /// Tests fundamental identities from Dorst, Fontijne, Mann ("Geometric Algebra for Computer Science")
    /// and Hestenes ("New Foundations for Classical Mechanics").
    /// 
    /// Mathematical foundations:
    /// - Contraction duality: (A ∧ B) ⌋ C = A ⌋ (B ⌋ C)
    /// - Fat dot product: A • B = A ⌋ B (grade(A) ≤ grade(B)) else A ⌊ B
    /// - Reflection: v' = -nvn for unit normal n
    /// - Rotation: R = nm (product of two unit vectors), action RvR̃
    /// - Hodge duality: (A ∧ B)* = A ⌋ B*
    /// </summary>
    [TestFixture]
    public class EuclideanGeometricAlgebraIdentityTests
    {
        private static readonly NumericalLinearAlgebraTolerances Tolerances = 
            NumericalLinearAlgebraTolerances.FromDimensions(2);

        // =================================================================
        // TEST INFRASTRUCTURE
        // =================================================================

        private static EuclideanQuadraticSpace CreateSpace(int dim)
        {
            return EuclideanQuadraticSpace.Euclidean(dim, Tolerances);
        }

        /// <summary>
        /// Asserts that two subspaces are equal within tolerance (basis and weight).
        /// </summary>
        private static void AssertSubspaceEqual(EuclideanSubspace expected, 
            EuclideanSubspace actual, string message = "")
        {
            actual.SubspaceDimensions.Should().Be(expected.SubspaceDimensions, 
                $"Subspace dimension mismatch. {message}");

            Math.Abs(expected.Weight - actual.Weight).Should().BeLessThan(Tolerances.Equivalence * 10,
                $"Weight mismatch: expected {expected.Weight}, got {actual.Weight}. {message}");

            if (expected.SubspaceDimensions > 0)
            {
                var crossGram = expected.GetCrossGramMatrix(actual);
                var identityDiff = (crossGram - DenseMatrix.CreateIdentity(expected.SubspaceDimensions)).FrobeniusNorm();
                identityDiff.Should().BeLessThan(Tolerances.Geometric * 10,
                    $"Basis mismatch (cross-Gram identity diff = {identityDiff}). {message}");
            }
        }

        /// <summary>
        /// Asserts that a scalar subspace equals an expected value.
        /// </summary>
        private static void AssertScalarEqual(double expected, EuclideanSubspace actual, 
            string message = "")
        {
            actual.IsScalar().Should().BeTrue($"Expected scalar, got grade-{actual.Grade}. {message}");
            Math.Abs(expected - actual.Weight).Should().BeLessThan(Tolerances.Equivalence * 10,
                $"Scalar value mismatch: expected {expected}, got {actual.Weight}. {message}");
        }

        /// <summary>
        /// Asserts that a subspace is zero (grade 0 with zero weight, or empty basis).
        /// </summary>
        private static void AssertIsZero(EuclideanSubspace blade, string message = "")
        {
            blade.IsNearZero().Should().BeTrue(
                $"Expected zero blade, got weight={blade.Weight}, grade={blade.Grade}. {message}");
        }

        /// <summary>
        /// Generates a random unit vector in the given space.
        /// </summary>
        private static RealVector RandomUnitVector(EuclideanQuadraticSpace spaceBase, Random rng)
        {
            var v = RealVector.Build.Dense(spaceBase.Dimensions);
            for (var i = 0; i < spaceBase.Dimensions; i++)
                v[i] = rng.NextDouble() * 2 - 1;
            return v.Normalize(2);
        }

        /// <summary>
        /// Generates a random orthonormal basis for a k-dimensional subspace.
        /// </summary>
        private static EuclideanSubspace RandomSubspace(EuclideanQuadraticSpace spaceBase, 
            int grade, Random rng, double weight = 1.0)
        {
            if (grade == 0) return spaceBase.Scalar(weight);
            if (grade == spaceBase.Dimensions) return spaceBase.Pseudoscalar(weight);

            var vectors = new List<RealVector>();
            for (var i = 0; i < grade; i++)
            {
                var candidate = RandomUnitVector(spaceBase, rng);
                foreach (var existing in vectors)
                {
                    var proj = candidate.DotProduct(existing) * existing;
                    candidate = candidate - proj;
                }
                if (candidate.L2Norm() < Tolerances.Rank)
                {
                    i--; // retry if degenerate
                    continue;
                }
                candidate = candidate.Normalize(2);
                vectors.Add(candidate);
            }

            var matrix = DenseMatrix.Build.DenseOfColumnVectors(vectors);
            return spaceBase.Subspace(matrix, weight, assumeOrthonormal: true);
        }

        // =================================================================
        // SECTION 1: GRADE AND BASIC PROPERTIES
        // =================================================================

        [Test]
        [TestCase(2, 0)]
        [TestCase(2, 1)]
        [TestCase(2, 2)]
        [TestCase(3, 0)]
        [TestCase(3, 1)]
        [TestCase(3, 2)]
        [TestCase(3, 3)]
        [TestCase(4, 0)]
        [TestCase(4, 1)]
        [TestCase(4, 2)]
        [TestCase(4, 3)]
        [TestCase(4, 4)]
        [TestCase(5, 2)]
        [TestCase(5, 3)]
        [TestCase(6, 3)]
        public void GradeConsistency(int dim, int grade)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 10 + grade);
            var blade = RandomSubspace(space, grade, rng, 2.5);

            blade.Grade.Should().Be(grade);
            blade.SubspaceDimensions.Should().Be(grade);
            blade.SpaceDimensions.Should().Be(dim);
            blade.Weight.Should().BeApproximately(2.5, 1e-8);
        }

        [Test]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void ScalarBladeProperties(int dim)
        {
            var space = CreateSpace(dim);
            var s1 = space.Scalar(3.0);
            var s2 = space.Scalar(-2.0);
            var s0 = space.ScalarZero();

            s1.IsScalar().Should().BeTrue();
            s1.Grade.Should().Be(0);

            s1.Weight.Should().BeApproximately(3.0, 1e-10);
            s2.Weight.Should().BeApproximately(-2.0, 1e-10);
            s0.Weight.Should().BeApproximately(0.0, 1e-10);

            s1.MagnitudeSquared().Should().BeApproximately(9.0, 1e-10);
            s2.MagnitudeSquared().Should().BeApproximately(4.0, 1e-10);
            s0.MagnitudeSquared().Should().BeApproximately(0.0, 1e-10);

            s1.GaReverse().Weight.Should().BeApproximately(3.0, 1e-10);
            s1.GaGradeInvolution().Weight.Should().BeApproximately(3.0, 1e-10);
            s1.GaCliffordConjugate().Weight.Should().BeApproximately(3.0, 1e-10);
        }

        [Test]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void PseudoscalarProperties(int dim)
        {
            var space = CreateSpace(dim);
            var I = space.Pseudoscalar(1.0);

            I.Grade.Should().Be(dim);
            I.IsOfGrade(dim).Should().BeTrue();

            var expectedSign = ((dim * (dim - 1) / 2) % 2 == 0) ? 1.0 : -1.0;
            var Irev = I.GaReverse();
            (Irev.Weight / I.Weight).Should().BeApproximately(expectedSign, 1e-8);

            var expectedGradeSign = (dim % 2 == 0) ? 1.0 : -1.0;
            var Igrade = I.GaGradeInvolution();
            (Igrade.Weight / I.Weight).Should().BeApproximately(expectedGradeSign, 1e-8);

            var Iconj = I.GaCliffordConjugate();
            var expectedConjSign = ((dim * (dim + 1) / 2) % 2 == 0) ? 1.0 : -1.0;
            (Iconj.Weight / I.Weight).Should().BeApproximately(expectedConjSign, 1e-8);
        }

        // =================================================================
        // SECTION 2: OUTER PRODUCT IDENTITIES
        // =================================================================

        [Test]
        [TestCase(3, 1, 1)]
        [TestCase(3, 1, 2)]
        [TestCase(4, 1, 1)]
        [TestCase(4, 1, 2)]
        [TestCase(4, 2, 2)]
        [TestCase(5, 2, 2)]
        [TestCase(5, 1, 3)]
        [TestCase(6, 2, 3)]
        public void OuterProductAnticommutativity(int dim, int gradeA, int gradeB)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 100 + gradeA * 10 + gradeB);

            var A = RandomSubspace(space, gradeA, rng, 1.5);
            var B = RandomSubspace(space, gradeB, rng, 2.0);

            if (gradeA + gradeB > dim) return;

            var A_wedge_B = A.GaOp(B);
            var B_wedge_A = B.GaOp(A);

            var expectedSign = ((gradeA * gradeB) % 2 == 0) ? 1.0 : -1.0;

            AssertSubspaceEqual(A_wedge_B.Times(expectedSign), B_wedge_A,
                $"Anti-commutativity failed for grades ({gradeA}, {gradeB}) in {dim}D");
        }

        [Test]
        [TestCase(4, 1, 1, 1)]
        [TestCase(5, 1, 1, 1)]
        [TestCase(5, 1, 1, 2)]
        [TestCase(6, 1, 2, 2)]
        public void OuterProductAssociativity(int dim, int gA, int gB, int gC)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 1000 + gA * 100 + gB * 10 + gC);

            var A = RandomSubspace(space, gA, rng, 1.0);
            var B = RandomSubspace(space, gB, rng, 1.0);
            var C = RandomSubspace(space, gC, rng, 1.0);

            if (gA + gB + gC > dim) return;
            if (gA + gB > dim || gB + gC > dim) return;

            var left = A.GaOp(B).GaOp(C);
            var right = A.GaOp(B.GaOp(C));

            AssertSubspaceEqual(left, right, "Outer product associativity failed");
        }

        [Test]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void VectorOuterProductSelfIsZero(int dim)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim);

            for (var i = 0; i < 5; i++)
            {
                var v = space.Vector(RandomUnitVector(space, rng), 1.0);
                var v_wedge_v = v.GaOp(v);
                AssertIsZero(v_wedge_v, $"v wedge v should be zero for vector {i} in {dim}D");
            }
        }

        [Test]
        [TestCase(3, 1)]
        [TestCase(4, 1)]
        [TestCase(4, 2)]
        public void OuterProductDistributivityOverAddition(int dim, int grade)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 10 + grade);

            var A = RandomSubspace(space, grade, rng, 1.0);
            var basis = RandomSubspace(space, grade, rng, 1.0);
            var B = basis.WithWeight(2.0);
            var C = basis.WithWeight(3.0);

            var B_plus_C = B.AddSubspace(C);
            var A_wedge_BpC = A.GaOp(B_plus_C);
            var A_wedge_B_plus_A_wedge_C = A.GaOp(B).AddSubspace(A.GaOp(C));

            AssertSubspaceEqual(A_wedge_BpC, A_wedge_B_plus_A_wedge_C,
                "Distributivity failed for parallel blades");
        }

        [Test]
        [TestCase(3, 1)]
        [TestCase(3, 2)]
        [TestCase(4, 2)]
        public void ScalarOuterProduct(int dim, int grade)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 10 + grade);

            var A = RandomSubspace(space, grade, rng, 2.0);
            var s = space.Scalar(3.0);

            var s_wedge_A = s.GaOp(A);
            var A_wedge_s = A.GaOp(s);

            s_wedge_A.Grade.Should().Be(grade);
            A_wedge_s.Grade.Should().Be(grade);
            s_wedge_A.Weight.Should().BeApproximately(6.0, 1e-8);
            A_wedge_s.Weight.Should().BeApproximately(6.0, 1e-8);
        }

        // =================================================================
        // SECTION 3: CONTRACTION IDENTITIES (THE FUNDAMENTAL DUALITY)
        // =================================================================

        [Test]
        [TestCase(4, 1, 1, 1)]
        [TestCase(4, 1, 1, 2)]
        [TestCase(5, 1, 2, 3)]
        [TestCase(5, 2, 1, 3)]
        [TestCase(6, 2, 2, 3)]
        [TestCase(6, 1, 2, 4)]
        public void FundamentalDuality_LeftContraction(int dim, int gA, int gB, int gC)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 1000 + gA * 100 + gB * 10 + gC);

            var A = RandomSubspace(space, gA, rng, 1.0);
            var B = RandomSubspace(space, gB, rng, 1.0);
            var C = RandomSubspace(space, gC, rng, 1.0);

            if (gA + gB > gC) 
            {
                var left = A.GaOp(B).GaLcp(C);
                var right = A.GaLcp(B.GaLcp(C));
                left.IsNearZero().Should().BeTrue("Expected zero when gA + gB > gC");
                right.IsNearZero().Should().BeTrue("Expected zero when gA + gB > gC");
                return;
            }

            var AwedgeB_lcp_C = A.GaOp(B).GaLcp(C);
            var A_lcp_BlcpC = A.GaLcp(B.GaLcp(C));

            AssertSubspaceEqual(AwedgeB_lcp_C, A_lcp_BlcpC,
                $"Fundamental duality (A wedge B)rfloor C = A rfloor (B rfloor C) failed for grades ({gA},{gB},{gC}) in {dim}D");
        }

        [Test]
        [TestCase(4, 2, 1)]
        [TestCase(5, 3, 1)]
        [TestCase(5, 3, 2)]
        [TestCase(6, 4, 2)]
        public void LeftContractionGradeTooHigh(int dim, int gA, int gB)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 100 + gA * 10 + gB);

            var A = RandomSubspace(space, gA, rng, 1.0);
            var B = RandomSubspace(space, gB, rng, 1.0);

            gA.Should().BeGreaterThan(gB);

            var A_lcp_B = A.GaLcp(B);
            AssertIsZero(A_lcp_B, "A rfloor B should be zero when grade(A) > grade(B)");
        }

        [Test]
        [TestCase(4, 1, 2)]
        [TestCase(5, 1, 3)]
        [TestCase(5, 2, 3)]
        public void RightContractionGradeTooLow(int dim, int gA, int gB)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 100 + gA * 10 + gB);

            var A = RandomSubspace(space, gA, rng, 1.0);
            var B = RandomSubspace(space, gB, rng, 1.0);

            gA.Should().BeLessThan(gB);

            var A_rcp_B = A.GaRcp(B);
            AssertIsZero(A_rcp_B, "A lfloor B should be zero when grade(A) < grade(B)");
        }

        [Test]
        [TestCase(3, 1)]
        [TestCase(3, 2)]
        [TestCase(4, 1)]
        [TestCase(4, 2)]
        [TestCase(5, 2)]
        [TestCase(5, 3)]
        public void ContractionEqualsScalarProduct_SameGrade(int dim, int grade)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 10 + grade);

            var A = RandomSubspace(space, grade, rng, 2.0);
            var B = RandomSubspace(space, grade, rng, 3.0);

            var A_lcp_B = A.GaLcp(B);
            var A_rcp_B = A.GaRcp(B);
            var A_sp_B = A.GaSp(B);

            A_lcp_B.IsScalar().Should().BeTrue();
            A_rcp_B.IsScalar().Should().BeTrue();
            A_sp_B.IsScalar().Should().BeTrue();

            A_sp_B.Weight.Should().BeApproximately(A_lcp_B.Weight, 1e-8);
            A_sp_B.Weight.Should().BeApproximately(A_rcp_B.Weight, 1e-8);
        }

        [Test]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void VectorContractionExpansion_Bivector(int dim)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim);

            var a = space.Vector(RandomUnitVector(space, rng), 1.0);
            var b = space.Vector(RandomUnitVector(space, rng), 1.0);
            var c = space.Vector(RandomUnitVector(space, rng), 1.0);

            var b_wedge_c = b.GaOp(c);
            var a_lcp_bwc = a.GaLcp(b_wedge_c);

            var adotb = space.InnerProduct(a.ToVector(), b.ToVector());
            var adotc = space.InnerProduct(a.ToVector(), c.ToVector());
            var expected = c.Times(adotb).AddSubspace(b.Times(-adotc));

            AssertSubspaceEqual(expected, a_lcp_bwc,
                "a rfloor (b wedge c) = (a.b)c - (a.c)b failed");
        }

        [Test]
        [TestCase(4, 1, 1)]
        [TestCase(5, 1, 2)]
        [TestCase(5, 2, 1)]
        public void LeibnizRule_VectorContraction(int dim, int gB, int gC)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 100 + gB * 10 + gC);

            var a = space.Vector(RandomUnitVector(space, rng), 1.0);
            var B = RandomSubspace(space, gB, rng, 1.0);
            var C = RandomSubspace(space, gC, rng, 1.0);

            if (1 + gB + gC > dim + 1) return;

            var left = a.GaLcp(B.GaOp(C));

            var term1 = a.GaLcp(B).GaOp(C);
            var sign = ((gB % 2) == 0) ? 1.0 : -1.0;
            var term2 = B.GaOp(a.GaLcp(C)).Times(sign);

            var right = term1.AddSubspace(term2);

            AssertSubspaceEqual(left, right,
                $"Leibniz rule failed for grades (1,{gB},{gC}) in {dim}D");
        }

        // =================================================================
        // SECTION 4: FAT DOT PRODUCT (SYMMETRIC INNER PRODUCT)
        // =================================================================

        [Test]
        [TestCase(4, 1, 2)]
        [TestCase(4, 2, 1)]
        [TestCase(4, 2, 2)]
        [TestCase(5, 2, 3)]
        [TestCase(5, 3, 2)]
        public void FatDotProductDefinition(int dim, int gA, int gB)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 100 + gA * 10 + gB);

            var A = RandomSubspace(space, gA, rng, 1.0);
            var B = RandomSubspace(space, gB, rng, 1.0);

            var fatDot = A.GaFdp(B);

            if (gA <= gB)
            {
                var lcp = A.GaLcp(B);
                AssertSubspaceEqual(lcp, fatDot,
                    "Fat dot should equal left contraction when grade(A) <= grade(B)");
            }
            else
            {
                var rcp = A.GaRcp(B);
                AssertSubspaceEqual(rcp, fatDot,
                    "Fat dot should equal right contraction when grade(A) > grade(B)");
            }
        }

        [Test]
        [TestCase(3, 1)]
        [TestCase(3, 2)]
        [TestCase(4, 2)]
        [TestCase(5, 2)]
        [TestCase(5, 3)]
        public void FatDotSymmetry_SameGrade(int dim, int grade)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 10 + grade);

            var A = RandomSubspace(space, grade, rng, 1.0);
            var B = RandomSubspace(space, grade, rng, 1.0);

            var A_fdp_B = A.GaFdp(B);
            var B_fdp_A = B.GaFdp(A);

            AssertSubspaceEqual(A_fdp_B, B_fdp_A,
                "Fat dot product should be symmetric for same-grade blades");
        }

        // =================================================================
        // SECTION 5: HODGE DUALITY IDENTITIES
        // =================================================================

        [Test]
        [TestCase(4, 1, 1)]
        [TestCase(5, 1, 2)]
        [TestCase(5, 2, 1)]
        [TestCase(6, 2, 2)]
        public void HodgeDuality_WedgeToContraction(int dim, int gA, int gB)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 100 + gA * 10 + gB);

            var A = RandomSubspace(space, gA, rng, 1.0);
            var B = RandomSubspace(space, gB, rng, 1.0);

            if (gA + gB > dim) return;

            var AwedgeB = A.GaOp(B);
            var dual_AwedgeB = AwedgeB.HodgeDual();

            var dual_B = B.HodgeDual();
            var A_lcp_dualB = A.GaLcp(dual_B);

            dual_AwedgeB.Grade.Should().Be(dim - gA - gB);
            A_lcp_dualB.Grade.Should().Be(dim - gA - gB);

            if (!dual_AwedgeB.IsNearZero() && !A_lcp_dualB.IsNearZero())
            {
                var ratio = dual_AwedgeB.Weight / A_lcp_dualB.Weight;
                Math.Abs(Math.Abs(ratio) - 1.0).Should().BeLessThan(Tolerances.Geometric * 100,
                    $"Hodge duality weight mismatch: ratio = {ratio}");
            }
        }

        [Test]
        [TestCase(5, 1, 3)]
        [TestCase(5, 2, 3)]
        [TestCase(6, 2, 4)]
        public void HodgeDuality_ContractionToWedge(int dim, int gA, int gB)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 100 + gA * 10 + gB);

            var A = RandomSubspace(space, gA, rng, 1.0);
            var B = RandomSubspace(space, gB, rng, 1.0);

            if (gA > gB) return;

            var AlcpB = A.GaLcp(B);
            var dual_AlcpB = AlcpB.HodgeDual();

            var dual_B = B.HodgeDual();
            var A_wedge_dualB = A.GaOp(dual_B);

            var expectedGrade = dim - (gB - gA);
            dual_AlcpB.Grade.Should().Be(expectedGrade);
            A_wedge_dualB.Grade.Should().Be(expectedGrade);
        }

        [Test]
        [TestCase(3, 1)]
        [TestCase(3, 2)]
        [TestCase(4, 1)]
        [TestCase(4, 2)]
        [TestCase(5, 2)]
        [TestCase(5, 3)]
        public void DoubleDuality(int dim, int grade)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 10 + grade);

            var A = RandomSubspace(space, grade, rng, 1.0);

            var dual1 = A.HodgeDual();
            var dual2 = dual1.HodgeDual();

            var sign = (((grade * (dim - grade)) % 2) == 0) ? 1.0 : -1.0;

            AssertSubspaceEqual(A.Times(sign), dual2,
                $"Double duality failed for grade {grade} in {dim}D");
        }

        [Test]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void ScalarPseudoscalarDuality(int dim)
        {
            var space = CreateSpace(dim);
            var s = space.Scalar(2.0);
            var I = space.Pseudoscalar(1.0);

            var dual_s = s.HodgeDual();
            var dual_I = I.HodgeDual();

            dual_s.Grade.Should().Be(dim);
            dual_s.Weight.Should().BeApproximately(2.0, 1e-8);

            dual_I.IsScalar().Should().BeTrue();
            var expectedSign = (dim * (dim - 1) / 2 % 2 == 0) ? 1.0 : -1.0;
            dual_I.Weight.Should().BeApproximately(expectedSign, 1e-8);
        }

        // =================================================================
        // SECTION 6: REFLECTION IDENTITIES
        // =================================================================

        [Test]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void VectorReflectionFormula(int dim)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim);

            for (var i = 0; i < 5; i++)
            {
                var n = RandomUnitVector(space, rng);
                var v = RandomUnitVector(space, rng);

                var hyperplane = space.HyperplaneFromEuclideanNormal(n, 1.0);
                var reflected = hyperplane.ReflectVector(v);

                var vdotn = v.DotProduct(n);
                var expected = v - 2 * vdotn * n;

                var diff = (expected - reflected).L2Norm();
                diff.Should().BeLessThan(Tolerances.Geometric * 10,
                    $"Reflection formula failed for test {i} in {dim}D: diff = {diff}");

                var doubleReflected = hyperplane.ReflectVector(reflected);
                var diff2 = (v - doubleReflected).L2Norm();
                diff2.Should().BeLessThan(Tolerances.Geometric * 10,
                    $"Double reflection should return original: diff = {diff2}");
            }
        }

        [Test]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void ReflectionPreservesHyperplane(int dim)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim);

            var normal = RandomUnitVector(space, rng);
            var hyperplane = space.HyperplaneFromEuclideanNormal(normal, 1.0);

            var v = RandomUnitVector(space, rng);
            var v_ortho = v - v.DotProduct(normal) * normal;
            if (v_ortho.L2Norm() < Tolerances.Rank)
            {
                v = space.BasisVector(0);
                v_ortho = v - v.DotProduct(normal) * normal;
            }
            v_ortho = v_ortho.Normalize(2);

            var reflected = hyperplane.ReflectVector(v_ortho);
            var diff = (v_ortho - reflected).L2Norm();
            diff.Should().BeLessThan(Tolerances.Geometric * 10,
                "Reflection should preserve vectors in the hyperplane");
        }

        [Test]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void ReflectionFlipsNormal(int dim)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim);

            var normal = RandomUnitVector(space, rng);
            var hyperplane = space.HyperplaneFromEuclideanNormal(normal, 1.0);

            var reflected = hyperplane.ReflectVector(normal);
            var expected = -normal;

            var diff = (expected - reflected).L2Norm();
            diff.Should().BeLessThan(Tolerances.Geometric * 10,
                "Reflection should flip the normal vector");
        }

        // =================================================================
        // SECTION 7: ROTATION IDENTITIES
        // =================================================================

        [Test]
        [TestCase(3, 0, 1, Math.PI / 4)]
        [TestCase(3, 0, 2, Math.PI / 3)]
        [TestCase(3, 1, 2, Math.PI / 6)]
        [TestCase(4, 0, 1, Math.PI / 2)]
        [TestCase(4, 2, 3, Math.PI / 3)]
        public void RotationFromBivector(int dim, int i, int j, double angle)
        {
            var space = CreateSpace(dim);

            var plane = space.BasisSubspace(i, j, 1.0);
            var rotation = space.Rotation(plane, LinFloat64PolarAngle.FromRadians(angle));

            var v = space.BasisVector(i);
            var rotated = rotation.MapVector(v);

            var expected = Math.Cos(angle) * space.BasisVector(i) + 
                          Math.Sin(angle) * space.BasisVector(j);

            var diff = (expected - rotated).L2Norm();
            diff.Should().BeLessThan(Tolerances.Geometric * 100,
                $"Rotation failed for angle {angle} in plane ({i},{j}): diff = {diff}");

            for (var k = 0; k < dim; k++)
            {
                if (k != i && k != j)
                {
                    var ortho = space.BasisVector(k);
                    var rotatedOrtho = rotation.MapVector(ortho);
                    var diffOrtho = (ortho - rotatedOrtho).L2Norm();
                    diffOrtho.Should().BeLessThan(Tolerances.Geometric * 100,
                        $"Rotation should preserve orthogonal vector {k}");
                }
            }
        }

        [Test]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void RotationPreservesNorms(int dim)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim);

            var i = rng.Next(dim);
            var j = (i + 1 + rng.Next(dim - 1)) % dim;
            var angle = rng.NextDouble() * Math.PI * 2;

            var plane = space.BasisSubspace(i, j, 1.0);
            var rotation = space.Rotation(plane, LinFloat64PolarAngle.FromRadians(angle));

            for (var test = 0; test < 10; test++)
            {
                var v = RandomUnitVector(space, rng);
                var rotated = rotation.MapVector(v);

                var origNorm = v.L2Norm();
                var rotNorm = rotated.L2Norm();

                Math.Abs(origNorm - rotNorm).Should().BeLessThan(Tolerances.Geometric * 100,
                    $"Rotation should preserve norm: {origNorm} vs {rotNorm}");
            }
        }

        [Test]
        [TestCase(3, 0, 1, Math.PI / 3)]
        [TestCase(4, 0, 2, Math.PI / 4)]
        public void RotorInverseIsReverse(int dim, int i, int j, double angle)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim);

            var plane = space.BasisSubspace(i, j, 1.0);
            var rotation = space.Rotation(plane, LinFloat64PolarAngle.FromRadians(angle));
            var inverseRotation = space.Rotation(plane, LinFloat64PolarAngle.FromRadians(-angle));

            var v = RandomUnitVector(space, rng);

            var rotated = rotation.MapVector(v);
            var back = inverseRotation.MapVector(rotated);

            var diff = (v - back).L2Norm();
            diff.Should().BeLessThan(Tolerances.Geometric * 100,
                "R^-1 R should equal identity");
        }

        [Test]
        public void RotationComposition()
        {
            var space = CreateSpace(3);

            var xyPlane = space.BasisSubspace(0, 1, 1.0);
            var rot1 = space.Rotation(xyPlane, LinFloat64PolarAngle.FromRadians(Math.PI / 4));

            var yzPlane = space.BasisSubspace(1, 2, 1.0);
            var rot2 = space.Rotation(yzPlane, LinFloat64PolarAngle.FromRadians(Math.PI / 4));

            var composed = rot2 * rot1;

            var v = space.BasisVector(0);

            var afterRot1 = rot1.MapVector(v);
            var afterRot2 = rot2.MapVector(afterRot1);

            var afterComposed = composed.MapVector(v);

            var diff = (afterRot2 - afterComposed).L2Norm();
            diff.Should().BeLessThan(Tolerances.Geometric * 100,
                "Composed rotation should equal sequential application");
        }

        // =================================================================
        // SECTION 8: PROJECTION AND REJECTION
        // =================================================================

        [Test]
        [TestCase(3, 1)]
        [TestCase(3, 2)]
        [TestCase(4, 1)]
        [TestCase(4, 2)]
        [TestCase(5, 2)]
        public void ProjectionRejectionDecomposition(int dim, int grade)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 10 + grade);

            var A = RandomSubspace(space, grade, rng, 1.0);
            var v = RandomUnitVector(space, rng);

            var proj = A.ProjectVector(v);
            var rej = A.RejectVector(v);

            var sum = proj + rej;
            var diff = (v - sum).L2Norm();
            diff.Should().BeLessThan(Tolerances.Geometric * 100,
                "v = Proj(v) + Rej(v) decomposition failed");

            var projInA = A.ContainsVector(proj);
            projInA.Should().BeTrue("Projection should lie in the subspace");

            var rejDotProj = proj.DotProduct(rej);
            Math.Abs(rejDotProj).Should().BeLessThan(Tolerances.Geometric * 100,
                "Projection and rejection should be orthogonal");
        }

        [Test]
        [TestCase(3, 1)]
        [TestCase(3, 2)]
        [TestCase(4, 2)]
        public void ProjectionIdempotency(int dim, int grade)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 10 + grade);

            var A = RandomSubspace(space, grade, rng, 1.0);
            var v = RandomUnitVector(space, rng);

            var proj1 = A.ProjectVector(v);
            var proj2 = A.ProjectVector(proj1);

            var diff = (proj1 - proj2).L2Norm();
            diff.Should().BeLessThan(Tolerances.Geometric * 100,
                "Projection should be idempotent");
        }

        [Test]
        [TestCase(3, 1)]
        [TestCase(4, 2)]
        [TestCase(5, 2)]
        public void RejectionOrthogonality(int dim, int grade)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 10 + grade);

            var A = RandomSubspace(space, grade, rng, 1.0);
            var v = RandomUnitVector(space, rng);

            var rej = A.RejectVector(v);

            foreach (var basisVec in A)
            {
                var dot = rej.DotProduct(basisVec);
                Math.Abs(dot).Should().BeLessThan(Tolerances.Geometric * 100,
                    "Rejection should be orthogonal to subspace basis vectors");
            }
        }

        // =================================================================
        // SECTION 9: INVOLUTION IDENTITIES
        // =================================================================

        [Test]
        [TestCase(3, 1, 1)]
        [TestCase(4, 1, 2)]
        [TestCase(4, 2, 1)]
        public void ReverseOfProduct(int dim, int gA, int gB)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 100 + gA * 10 + gB);

            var A = RandomSubspace(space, gA, rng, 1.0);
            var B = RandomSubspace(space, gB, rng, 1.0);

            var AB = A.GaOp(B);
            var AB_rev = AB.GaReverse();

            var B_rev = B.GaReverse();
            var A_rev = A.GaReverse();
            var Brev_Arev = B_rev.GaOp(A_rev);

            if (!AB.IsNearZero() && !Brev_Arev.IsNearZero())
            {
                var ratio = AB_rev.Weight / Brev_Arev.Weight;
                Math.Abs(Math.Abs(ratio) - 1.0).Should().BeLessThan(Tolerances.Geometric * 100,
                    $"Reverse of product identity failed: ratio = {ratio}");
            }
        }

        [Test]
        [TestCase(3, 1)]
        [TestCase(3, 2)]
        [TestCase(4, 2)]
        [TestCase(5, 3)]
        public void ReverseInvolution(int dim, int grade)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 10 + grade);

            var A = RandomSubspace(space, grade, rng, 2.0);

            var A_rev = A.GaReverse();
            var A_rev_rev = A_rev.GaReverse();

            AssertSubspaceEqual(A, A_rev_rev, "Reverse should be an involution");
        }

        [Test]
        [TestCase(3, 1)]
        [TestCase(3, 2)]
        [TestCase(4, 2)]
        [TestCase(5, 3)]
        public void GradeInvolutionSign(int dim, int grade)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 10 + grade);

            var A = RandomSubspace(space, grade, rng, 1.0);

            var A_grade = A.GaGradeInvolution();
            var expectedSign = ((grade % 2) == 0) ? 1.0 : -1.0;

            (A_grade.Weight / A.Weight).Should().BeApproximately(expectedSign, 1e-8);
        }

        [Test]
        [TestCase(3, 1)]
        [TestCase(4, 2)]
        [TestCase(5, 3)]
        public void GradeInvolutionIsInvolution(int dim, int grade)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 10 + grade);

            var A = RandomSubspace(space, grade, rng, 1.0);

            var A_grade = A.GaGradeInvolution();
            var A_grade_grade = A_grade.GaGradeInvolution();

            AssertSubspaceEqual(A, A_grade_grade, "Grade involution should be an involution");
        }

        [Test]
        [TestCase(3, 1)]
        [TestCase(3, 2)]
        [TestCase(4, 2)]
        public void CliffordConjugateConsistency(int dim, int grade)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 10 + grade);

            var A = RandomSubspace(space, grade, rng, 1.0);

            var A_conj = A.GaCliffordConjugate();
            var A_rev_then_grade = A.GaReverse().GaGradeInvolution();
            var A_grade_then_rev = A.GaGradeInvolution().GaReverse();

            AssertSubspaceEqual(A_conj, A_rev_then_grade,
                "Clifford conjugate should equal reverse then grade");
            AssertSubspaceEqual(A_conj, A_grade_then_rev,
                "Clifford conjugate should equal grade then reverse");
        }

        // =================================================================
        // SECTION 10: MAGNITUDE AND INVERSE IDENTITIES
        // =================================================================

        [Test]
        [TestCase(3, 1)]
        [TestCase(3, 2)]
        [TestCase(4, 2)]
        [TestCase(5, 2)]
        public void MagnitudeSquaredFormula(int dim, int grade)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 10 + grade);

            var A = RandomSubspace(space, grade, rng, 2.0);

            var magSq = A.MagnitudeSquared();
            var A_rev = A.GaReverse();
            var A_Arev = A.GaSp(A_rev);

            A_Arev.Weight.Should().BeApproximately(magSq, 1e-6);
            magSq.Should().BeGreaterThanOrEqualTo(
                -Tolerances.Zero,
                "Magnitude squared should be non-negative in Euclidean space"
            );
        }

        [Test]
        [TestCase(3, 1)]
        [TestCase(3, 2)]
        [TestCase(4, 2)]
        [TestCase(5, 2)]
        public void BladeInverse(int dim, int grade)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 10 + grade);

            var A = RandomSubspace(space, grade, rng, 2.0);

            var A_inv = A.GaInverse();
            var product = A.GaSp(A_inv);

            product.IsScalar().Should().BeTrue("A * A^-1 should be scalar");
            product.Weight.Should().BeApproximately(1.0, 1e-6);
        }

        [Test]
        [TestCase(3, 1)]
        [TestCase(4, 2)]
        public void InverseOfInverse(int dim, int grade)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 10 + grade);

            var A = RandomSubspace(space, grade, rng, 1.0);

            var A_inv = A.GaInverse();
            var A_inv_inv = A_inv.GaInverse();

            AssertSubspaceEqual(A, A_inv_inv, "(A^-1)^-1 should equal A");
        }

        // =================================================================
        // SECTION 11: JOIN AND MEET (SET-THEORETIC OPERATIONS)
        // =================================================================

        [Test]
        [TestCase(4, 2, 2)]
        [TestCase(5, 2, 3)]
        [TestCase(5, 3, 3)]
        public void MeetIsContainedInBoth(int dim, int gA, int gB)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 100 + gA * 10 + gB);

            var A = RandomSubspace(space, gA, rng, 1.0);
            var B = RandomSubspace(space, gB, rng, 1.0);

            var meet = A.Meet(B);

            if (meet.IsNearZero()) return;

            A.Contains(meet).Should().BeTrue("Meet should be contained in A");
            B.Contains(meet).Should().BeTrue("Meet should be contained in B");
        }

        [Test]
        [TestCase(4, 1, 1)]
        [TestCase(4, 2, 2)]
        [TestCase(5, 2, 2)]
        public void JoinContainsBoth(int dim, int gA, int gB)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 100 + gA * 10 + gB);

            var A = RandomSubspace(space, gA, rng, 1.0);
            var B = RandomSubspace(space, gB, rng, 1.0);

            var join = A.Join(B);

            join.Contains(A).Should().BeTrue("Join should contain A");
            join.Contains(B).Should().BeTrue("Join should contain B");
        }

        [Test]
        [TestCase(4, 2, 2)]
        [TestCase(5, 2, 3)]
        public void MeetJoinRelationship(int dim, int gA, int gB)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim * 100 + gA * 10 + gB);

            var A = RandomSubspace(space, gA, rng, 1.0);
            var B = RandomSubspace(space, gB, rng, 1.0);

            var meet = A.Meet(B);
            var join = A.Join(B);

            // Grassmann relation: dim(A) + dim(B) = dim(join) + dim(meet)
            var expected = gA + gB;
            var actual = join.Grade + meet.Grade;
            actual.Should().Be(expected);
        }

        // =================================================================
        // SECTION 12: COMPOSITE AND EDGE CASE TESTS
        // =================================================================

        [Test]
        public void CompositeRotation3D_EulerAngles()
        {
            var space = CreateSpace(3);

            var rollPlane = space.BasisSubspace(1, 2, 1.0);
            var pitchPlane = space.BasisSubspace(0, 2, 1.0);
            var yawPlane = space.BasisSubspace(0, 1, 1.0);

            double roll = 0.1, pitch = 0.2, yaw = 0.3;

            var aircraftRotation = space.CompositeRotation(new[] {
                (yawPlane, LinFloat64PolarAngle.FromRadians(yaw)),
                (pitchPlane, LinFloat64PolarAngle.FromRadians(pitch)),
                (rollPlane, LinFloat64PolarAngle.FromRadians(roll))
            });

            var v = RealVector.Build.DenseOfArray(new[] { 1.0, 0.0, 0.0 });
            var rotated = aircraftRotation.MapVector(v);

            rotated.L2Norm().Should().BeInRange(0.99, 1.01,
                "Composite rotation should preserve vector norm");
        }

        [Test]
        public void FourDDoubleRotation()
        {
            var space = CreateSpace(4);

            var plane12 = space.BasisSubspace(0, 1, 1.0);
            var plane34 = space.BasisSubspace(2, 3, 1.0);

            var doubleRotation = space.CompositeRotation(new[] {
                (plane12, LinFloat64PolarAngle.FromRadians(Math.PI / 3)),
                (plane34, LinFloat64PolarAngle.FromRadians(Math.PI / 6))
            });

            var v1 = space.BasisVector(0);
            var v3 = space.BasisVector(2);

            var rotated1 = doubleRotation.MapVector(v1);
            var rotated3 = doubleRotation.MapVector(v3);

            rotated1[0].Should().BeApproximately(0.5, 0.01, "60 degree rotation in e1-e2 plane");
            rotated1[1].Should().BeApproximately(Math.Sqrt(3)/2, 0.01, "60 degree rotation in e1-e2 plane");

            rotated3[2].Should().BeApproximately(Math.Sqrt(3)/2, 0.01, "30 degree rotation in e3-e4 plane");
            rotated3[3].Should().BeApproximately(0.5, 0.01, "30 degree rotation in e3-e4 plane");
        }

        [Test]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void ZeroBladeOperations(int dim)
        {
            var space = CreateSpace(dim);
            var zero = space.ScalarZero();
            var A = space.BasisSubspace(0, 1.0);

            AssertIsZero(zero.GaOp(A), "0 wedge A = 0");
            AssertIsZero(A.GaOp(zero), "A wedge 0 = 0");

            AssertIsZero(zero.GaLcp(A), "0 rfloor A = 0");
            AssertIsZero(A.GaLcp(zero), "A rfloor 0 = 0");

            AssertIsZero(zero.GaFdp(A), "0 bullet A = 0");
        }

        [Test]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void IdentityBladeOperations(int dim)
        {
            var space = CreateSpace(dim);
            var one = space.Scalar(1.0);
            var A = space.BasisSubspace(0, 2.0);

            var one_wedge_A = one.GaOp(A);
            AssertSubspaceEqual(A, one_wedge_A, "1 wedge A = A");

            var A_wedge_one = A.GaOp(one);
            AssertSubspaceEqual(A, A_wedge_one, "A wedge 1 = A");

            if (A.IsVector())
            {
                var one_lcp_A = one.GaLcp(A);
                AssertSubspaceEqual(A, one_lcp_A, "1 rfloor A = A for vector A");
            }
        }

        [Test]
        [TestCase(3)]
        [TestCase(4)]
        public void OrthogonalBladesOuterProduct(int dim)
        {
            var space = CreateSpace(dim);

            var e1 = space.BasisSubspace(0, 1.0);
            var e2 = space.BasisSubspace(1, 1.0);

            var e1_wedge_e2 = e1.GaOp(e2);

            e1_wedge_e2.Grade.Should().Be(2);
            e1_wedge_e2.Weight.Should().BeApproximately(1.0, 1e-8);

            var e12 = space.BasisSubspace(0, 1, 1.0);
            AssertSubspaceEqual(e12, e1_wedge_e2, "e1 wedge e2 = e12");
        }

        [Test]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void VersorReflectionVersusMatrix(int dim)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim);

            var normal = RandomUnitVector(space, rng);
            var hyperplane = space.HyperplaneFromEuclideanNormal(normal, 1.0);

            var reflection = space.Reflection(hyperplane);

            for (var i = 0; i < 5; i++)
            {
                var v = RandomUnitVector(space, rng);
                var reflectedVersor = reflection.MapVector(v);
                var reflectedMatrix = hyperplane.ReflectVector(v);

                var diff = (reflectedVersor - reflectedMatrix).L2Norm();
                diff.Should().BeLessThan(Tolerances.Geometric * 100,
                    "Versor reflection should match matrix reflection");
            }
        }

        [Test]
        [TestCase(3)]
        [TestCase(4)]
        public void SlerpInterpolation(int dim)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim);

            var A = RandomSubspace(space, 2, rng, 1.0);
            var B = RandomSubspace(space, 2, rng, 1.0);

            var at0 = A.Slerp(B, 0.0);
            AssertSubspaceEqual(A, at0, "SLERP at t=0 should equal A");

            var at1 = A.Slerp(B, 1.0);
            AssertSubspaceEqual(B, at1, "SLERP at t=1 should equal B");

            var atHalf = A.Slerp(B, 0.5);
            atHalf.Grade.Should().Be(A.Grade);
        }

        [Test]
        [TestCase(3)]
        [TestCase(4)]
        public void KarcherMeanConsistency(int dim)
        {
            var space = CreateSpace(dim);
            var rng = new Random(42 + dim);

            var subspaces = new List<EuclideanSubspace>();
            for (var i = 0; i < 5; i++)
                subspaces.Add(RandomSubspace(space, 2, rng, 1.0));

            var mean = subspaces[0].GetKarcherMean(subspaces);

            mean.Grade.Should().Be(2);
            mean.IsNearZero().Should().BeFalse("Karcher mean should be non-zero");
        }
    }
}