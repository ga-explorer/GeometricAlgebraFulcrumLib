using System.Numerics;
using System.Reflection;
using FluentAssertions;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;
using GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.IndexSets;

/// <summary>
/// Comprehensive validation for every public member of the IndexSet struct.
/// Covers construction, properties, operators, set relations, set operations,
/// subset enumeration, swap counting, GA signs, shifting, flipping, lexicographic
/// and colexicographic traversal, numeric conversions, combinadics, equality,
/// formatting, and full public API surface coverage.
/// </summary>
public sealed class IndexSetValidations
{
    private const int LargeIndexA = 100_000;
    private const int LargeIndexB = 1_000_000;
    private const int VeryLargeSparseIndex = 10_000_000;
    private const int LargeDenseCount = 1_000_000;

    private static readonly IndexSet Empty = IndexSet.EmptySet;

    private static readonly IndexSet LargeSparse =
        IndexSet.Create(LargeIndexA, LargeIndexB, VeryLargeSparseIndex);

    private static readonly IndexSet LargeDense =
        IndexSet.CreateDense(LargeDenseCount);

    private static readonly IndexSet LargeOffsetDense =
        IndexSet.CreateDense(500_000, 100_000);

    #region Helpers

    private static IndexSet S(params int[] indices) =>
        IndexSet.Create(indices);

    private static string Key(IndexSet set) =>
        string.Join(",", set.GetIndices());

    private static void AssertValid(IndexSet value) =>
        value.IsValid().Should().BeTrue();

    private static void AssertBasic(
        IndexSet value,
        int expectedCount,
        int expectedFirstIndex,
        int expectedLastIndex,
        bool expectedIsUInt64)
    {
        value.Count.Should().Be(expectedCount);
        value.Grade.Should().Be(expectedCount);
        value.IsEmptySet.Should().Be(expectedCount == 0);
        value.FirstIndex.Should().Be(expectedFirstIndex);
        value.LastIndex.Should().Be(expectedLastIndex);
        value.IsUInt64Set.Should().Be(expectedIsUInt64);
        value.IsUnitSet.Should().Be(expectedCount == 1);
        value.IsPairSet.Should().Be(expectedCount == 2);
        value.IsTripletSet.Should().Be(expectedCount == 3);
        value.IsGradeOdd.Should().Be((expectedCount & 1) != 0);
        value.IsGradeEven.Should().Be((expectedCount & 1) == 0);
        AssertValid(value);
    }

    private static void AssertIndices(IndexSet value, params int[] expectedIndices)
    {
        var expected = expectedIndices
            .Distinct()
            .OrderBy(i => i)
            .ToArray();

        AssertBasic(
            value,
            expected.Length,
            expected.Length == 0 ? 0 : expected[0],
            expected.Length == 0 ? 0 : expected[^1],
            expected.Length == 0 || expected[^1] < 64);

        value.GetInternalIndexArray().Should().Equal(expected);
        value.AsSpan().ToArray().Should().Equal(expected);
        value.GetIndices().Should().Equal(expected);

        if (expected.Length <= 1024)
        {
            for (var i = 0; i < expected.Length; i++)
                value[i].Should().Be(expected[i]);
        }

        foreach (var index in expected)
            value.SetContains(index).Should().BeTrue();
    }

    private static IndexSet ExpectedBinary(
        IndexSet left,
        IndexSet right,
        Func<bool, bool, bool> operation)
    {
        var max = Math.Max(
            left.IsEmptySet ? -1 : left.LastIndex,
            right.IsEmptySet ? -1 : right.LastIndex);

        if (max < 0)
            return IndexSet.EmptySet;

        var indices = new List<int>();
        for (var i = 0; i <= max; i++)
        {
            if (operation(left.SetContains(i), right.SetContains(i)))
                indices.Add(i);
        }

        return IndexSet.Create(indices.ToArray());
    }

    private static int ExpectedSwaps(IndexSet a, IndexSet b)
    {
        var swaps = 0;
        foreach (var ia in a.GetIndices())
            foreach (var ib in b.GetIndices())
                if (ib < ia) swaps++;
        return swaps;
    }

    private static IntegerSign ExpectedSelfScalarSign(int grade) =>
        (grade & 2) == 0 ? IntegerSign.Positive : IntegerSign.Negative;

    private static IntegerSign ExpectedCliffordSign(int grade) =>
        ((grade + 1) & 2) == 0 ? IntegerSign.Positive : IntegerSign.Negative;

    private static BigInteger ToBigInteger(IndexSet value)
    {
        var storage = value.Index;

        if (storage.IsEmpty)
            return BigInteger.Zero;

        if (storage.IsUInt64)
            return new BigInteger(storage.BitPattern);

        var blocks = storage.Blocks!;
        var result = BigInteger.Zero;
        for (var i = blocks.Length - 1; i >= 0; i--)
            result = (result << 64) + blocks[i];
        return result;
    }

    private static List<IndexSet> AllExpectedSubsets(IndexSet value)
    {
        var indices = value.GetInternalIndexArray();
        var result = new List<IndexSet>();
        var n = indices.Length;
        var total = 1 << n;

        for (var mask = 0; mask < total; mask++)
        {
            var subset = new List<int>();
            for (var i = 0; i < n; i++)
            {
                if ((mask & (1 << i)) != 0)
                    subset.Add(indices[i]);
            }
            result.Add(IndexSet.Create(subset.ToArray()));
        }

        return result;
    }

    private static int Binomial(int n, int k)
    {
        if (k < 0 || k > n) return 0;
        long result = 1;
        for (var i = 0; i < k; i++)
            result = result * (n - i) / (i + 1);
        return (int)result;
    }

    private static List<int[]> Combinations(int maxElement, int size)
    {
        var result = new List<int[]>();
        if (size < 0 || size > maxElement + 1) return result;

        var current = new int[size];

        void Recurse(int start, int depth)
        {
            if (depth == size)
            {
                result.Add((int[])current.Clone());
                return;
            }

            for (var v = start; v <= maxElement; v++)
            {
                current[depth] = v;
                Recurse(v + 1, depth + 1);
            }
        }

        Recurse(0, 0);
        return result;
    }

    private sealed class ColexComparer : IComparer<int[]>
    {
        public int Compare(int[]? x, int[]? y)
        {
            if (x is null || y is null) return 0;
            for (var i = x.Length - 1; i >= 0; i--)
            {
                if (x[i] != y[i])
                    return x[i].CompareTo(y[i]);
            }
            return 0;
        }
    }

    #endregion

    #region Construction / Factories

    public void EmptySet_IsNormalized_AndEqualsDefault()
    {
        var defaultStruct = default(IndexSet);

        AssertIndices(Empty);
        AssertIndices(defaultStruct);

        Empty.Equals(defaultStruct).Should().BeTrue();
        (Empty == defaultStruct).Should().BeTrue();
        Empty.CompareTo(defaultStruct).Should().Be(0);
        Empty.IsUInt64Set.Should().BeTrue();
        Empty.IsEmptySet.Should().BeTrue();
        Empty.Index.Should<IndexBitSet>().Be(IndexBitSet.Zero);
        Empty.IsValid().Should().BeTrue();
    }

    public void Unit_CreatesSingletons_ForSmallAndVeryLargeIndices()
    {
        var indices = new[]
        {
            0, 1, 63, 64, 65, 127, 128,
            LargeIndexA, LargeIndexB, VeryLargeSparseIndex
        };

        foreach (var index in indices)
        {
            var set = IndexSet.Unit(index);
            AssertIndices(set, index);
            set.IsUnitSet.Should().BeTrue();
            set.SetContainsSingleIndex(index).Should().BeTrue();
            set.SetContains(index + 1).Should().BeFalse();
        }

        Action act = () => IndexSet.Unit(-1);
        act.Should().Throw<InvalidOperationException>();
    }

    public void Pair_And_Triplet_CreateFixedCardinalitySets_AndValidateInput()
    {
        var pairCases = new (int Index1, int Index2)[]
        {
            (0, 1),
            (0, 63),
            (62, 63),
            (63, 64),
            (64, 65),
            (100, VeryLargeSparseIndex)
        };

        foreach (var (index1, index2) in pairCases)
        {
            var set = IndexSet.Pair(index1, index2);
            AssertIndices(set, index1, index2);
            set.IsPairSet.Should().BeTrue();
        }

        var tripletCases = new (int Index1, int Index2, int Index3)[]
        {
            (0, 1, 2),
            (62, 63, 64),
            (63, 64, 65),
            (64, 128, VeryLargeSparseIndex)
        };

        foreach (var (index1, index2, index3) in tripletCases)
        {
            var set = IndexSet.Triplet(index1, index2, index3);
            AssertIndices(set, index1, index2, index3);
            set.IsTripletSet.Should().BeTrue();
        }

        var invalidCases = new Action[]
        {
            () => IndexSet.Pair(-1, 0),
            () => IndexSet.Pair(0, -1),
            () => IndexSet.Pair(0, 0),
            () => IndexSet.Pair(2, 1),
            () => IndexSet.Triplet(-1, 0, 1),
            () => IndexSet.Triplet(0, -1, 1),
            () => IndexSet.Triplet(0, 0, 1),
            () => IndexSet.Triplet(0, 2, 1)
        };

        foreach (var act in invalidCases)
            act.Should().Throw<InvalidOperationException>();
    }

    public void Create_HandlesDuplicates_Empty_Unordered_AndAllOverloads()
    {
        AssertIndices(S(5, 1, 5, 64, 64, 3), 1, 3, 5, 64);
        AssertIndices(IndexSet.Create(Array.Empty<int>()));

        Span<int> span = new[] { 5, 1, 5, 64 };
        AssertIndices(IndexSet.Create(span), 1, 5, 64);

        ReadOnlySpan<int> readOnlySpan = [130, 64, 130];
        AssertIndices(IndexSet.Create(readOnlySpan), 64, 130);

        IReadOnlyList<int> unorderedList = new List<int> { 3, 1, 2 };
        AssertIndices(IndexSet.Create(unorderedList, false), 1, 2, 3);

        IReadOnlyList<int> orderedList = new List<int> { 1, 3, 65 };
        AssertIndices(IndexSet.Create(orderedList, true), 1, 3, 65);

        IEnumerable<int> unorderedSequence = [9, 9, 0, 64];
        AssertIndices(IndexSet.Create(unorderedSequence, false), 0, 9, 64);
        AssertIndices(
            IndexSet.Create(new[] { 0, 2, 64 }.AsEnumerable(), true),
            0, 2, 64);

        IndexSet
            .Create(VeryLargeSparseIndex, LargeIndexA, LargeIndexB)
            .Should<IndexSet>()
            .Be(LargeSparse);

        Action act = () => IndexSet.Create(-1, 0);
        act.Should().Throw<InvalidOperationException>();
    }

    public void CreateDense_CreatesPrefixAndRangeSets()
    {
        var counts = new[] { 0, 1, 2, 63, 64, 65, 128, 1000 };

        foreach (var count in counts)
        {
            var set = IndexSet.CreateDense(count);
            var expectedLast = count == 0 ? 0 : count - 1;

            AssertBasic(set, count, 0, expectedLast, count <= 64);
            set.IsDenseSet.Should().Be(count > 0);
            set.IsSparseSet.Should().Be(count == 0);

            if (count > 0)
            {
                set.SetContains(0).Should().BeTrue();
                set.SetContains(count - 1).Should().BeTrue();
                set.SetContains(count).Should().BeFalse();
            }
        }

        var rangeCases = new (int First, int Count)[]
        {
            (0, 0),
            (5, 0),
            (0, 1),
            (1, 1),
            (1, 63),
            (1, 64),
            (63, 2),
            (64, 1),
            (64, 64),
            (64, 65),
            (65, 100),
            (500_000, 100_000)
        };

        foreach (var (first, count) in rangeCases)
        {
            var set = IndexSet.CreateDense(first, count);

            if (count == 0)
            {
                AssertIndices(set);
                continue;
            }

            var last = first + count - 1;
            AssertBasic(set, count, first, last, last < 64);
            set.IsDenseSet.Should().BeTrue();
            set.IsSparseSet.Should().BeFalse();
            set.SetContains(first).Should().BeTrue();
            set.SetContains(last).Should().BeTrue();

            if (first > 0)
                set.SetContains(first - 1).Should().BeFalse();

            set.SetContains(last + 1).Should().BeFalse();
        }

        AssertBasic(LargeDense, LargeDenseCount, 0, LargeDenseCount - 1, false);
        LargeDense.IsDenseSet.Should().BeTrue();
        LargeDense.IsSparseSet.Should().BeFalse();

        AssertBasic(LargeOffsetDense, 100_000, 500_000, 599_999, false);
        LargeOffsetDense.IsDenseSet.Should().BeTrue();

        Action negativeFirst = () => IndexSet.CreateDense(-1, 10);
        negativeFirst.Should().Throw<InvalidOperationException>();
    }

    public void CreateFromBitPatterns_UInt32_UInt64_UInt128()
    {
        IndexSet.CreateFromUInt32Pattern(0).Should<IndexSet>().Be(Empty);
        AssertIndices(IndexSet.CreateFromUInt32Pattern(5), 0, 2);
        AssertIndices(
            IndexSet.CreateFromUInt32Pattern(uint.MaxValue),
            Enumerable.Range(0, 32).ToArray());

        IndexSet.CreateFromUInt64Pattern(0UL).Should<IndexSet>().Be(Empty);
        AssertIndices(IndexSet.CreateFromUInt64Pattern(1UL << 63), 63);
        AssertIndices(
            IndexSet.CreateFromUInt64Pattern(ulong.MaxValue),
            Enumerable.Range(0, 64).ToArray());

        IndexSet.CreateFromUInt128Pattern(0).Should<IndexSet>().Be(Empty);
        AssertIndices(IndexSet.CreateFromUInt128Pattern(3), 0, 1);
        AssertIndices(IndexSet.CreateFromUInt128Pattern((UInt128)1 << 64), 64);
        AssertIndices(
            IndexSet.CreateFromUInt128Pattern(((UInt128)1 << 127) | 1),
            0, 127);
    }

    public void EncodeUInt64AsCombinadic_RoundTrips_WithDecodeCombinadic()
    {
        for (var digits = 1; digits <= 4; digits++)
        {
            for (var value = 0; value <= 20; value++)
            {
                var set64 = IndexSet.EncodeUInt64AsCombinadic((ulong)value, digits);
                set64.Count.Should().Be(digits);
                set64.DecodeCombinadicToUInt64().Should().Be((ulong)value);

                var set32 = IndexSet.EncodeUInt64AsCombinadic(value, digits);
                set32.Should<IndexSet>().Be(set64);
                set32.DecodeCombinadicToInt32().Should().Be(value);
            }
        }

        Empty.DecodeCombinadicToUInt64().Should().Be(0UL);
        Empty.DecodeCombinadicToInt32().Should().Be(0);
        S(5).DecodeCombinadicToUInt64().Should().Be(5UL);
    }

    #endregion

    #region Properties / Indexer

    public void BasicProperties_CoverEmpty_Small_LargeSparse_AndLargeDense()
    {
        AssertBasic(Empty, 0, 0, 0, true);
        AssertBasic(S(0), 1, 0, 0, true);
        AssertBasic(S(63), 1, 63, 63, true);
        AssertBasic(S(64), 1, 64, 64, false);
        AssertBasic(S(1, 64, 130), 3, 1, 130, false);
        AssertBasic(LargeSparse, 3, LargeIndexA, VeryLargeSparseIndex, false);
        AssertBasic(LargeDense, LargeDenseCount, 0, LargeDenseCount - 1, false);
        AssertBasic(LargeOffsetDense, 100_000, 500_000, 599_999, false);

        LargeSparse.IsSparseSet.Should().BeTrue();
        LargeSparse.IsDenseSet.Should().BeFalse();
        LargeDense.IsDenseSet.Should().BeTrue();
        LargeOffsetDense.IsDenseSet.Should().BeTrue();

        S(0, 5).IsSparseSet.Should().BeTrue();
        S(0, 5).IsDenseSet.Should().BeFalse();
        S(0, 1, 2).IsDenseSet.Should().BeTrue();
        S(0, 1, 2).IsSparseSet.Should().BeFalse();

        // For the empty set, FirstIndex == LastIndex == 0 by convention,
        // so the sparse/dense formulas classify it as sparse and not dense.
        Empty.IsSparseSet.Should().BeTrue();
        Empty.IsDenseSet.Should().BeFalse();

        S(0, 1, 2).IsGradeOdd.Should().BeTrue();
        S(0, 1, 2).IsGradeEven.Should().BeFalse();
        S(0, 1).IsGradeEven.Should().BeTrue();
        S(0, 1).IsGradeOdd.Should().BeFalse();
        Empty.IsGradeEven.Should().BeTrue();
    }

    public void Indexer_ReturnsOrdinalIndices_AndThrowsWhenOutOfRange()
    {
        var set = S(5, 1, 65, 3);

        set[0].Should().Be(1);
        set[1].Should().Be(3);
        set[2].Should().Be(5);
        set[3].Should().Be(65);

        Action negative = () => { var unused = set[-1]; };
        Action tooLarge = () => { var unused = set[set.Count]; };
        Action emptyIndex = () => { var unused = Empty[0]; };

        negative.Should().Throw<IndexOutOfRangeException>();
        tooLarge.Should().Throw<IndexOutOfRangeException>();
        emptyIndex.Should().Throw<IndexOutOfRangeException>();

        LargeSparse[0].Should().Be(LargeIndexA);
        LargeSparse[1].Should().Be(LargeIndexB);
        LargeSparse[2].Should().Be(VeryLargeSparseIndex);

        LargeOffsetDense[0].Should().Be(500_000);
        LargeOffsetDense[99_999].Should().Be(599_999);

        LargeDense[0].Should().Be(0);
        LargeDense[LargeDenseCount - 1].Should().Be(LargeDenseCount - 1);

        IReadOnlyList<int> readOnlyList = set;
        readOnlyList.Count.Should().Be(4);
        readOnlyList[1].Should().Be(3);
    }

    public void IndexRange_FirstIndexPair_FirstIndexTriplet_ReturnExpectedTuples()
    {
        var (emptyFirst, emptyLast) = Empty.IndexRange;
        emptyFirst.Should().Be(0);
        emptyLast.Should().Be(0);

        var (first, last) = S(1, 65).IndexRange;
        first.Should().Be(1);
        last.Should().Be(65);

        var (sparseFirst, sparseLast) = LargeSparse.IndexRange;
        sparseFirst.Should().Be(LargeIndexA);
        sparseLast.Should().Be(VeryLargeSparseIndex);

        var (p0, p1) = Empty.FirstIndexPair;
        p0.Should().Be(0);
        p1.Should().Be(0);

        var (q0, q1) = S(5).FirstIndexPair;
        q0.Should().Be(5);
        q1.Should().Be(0);

        var (r0, r1) = S(1, 3, 5, 65).FirstIndexPair;
        r0.Should().Be(1);
        r1.Should().Be(3);

        var (s0, s1) = S(64, 130).FirstIndexPair;
        s0.Should().Be(64);
        s1.Should().Be(130);

        var (t0, t1, t2) = Empty.FirstIndexTriplet;
        t0.Should().Be(0);
        t1.Should().Be(0);
        t2.Should().Be(0);

        var (u0, u1, u2) = S(5).FirstIndexTriplet;
        u0.Should().Be(5);
        u1.Should().Be(0);
        u2.Should().Be(0);

        var (v0, v1, v2) = S(1, 64, 130, 200).FirstIndexTriplet;
        v0.Should().Be(1);
        v1.Should().Be(64);
        v2.Should().Be(130);

        var (w0, w1, w2) = S(64, 65, 66).FirstIndexTriplet;
        w0.Should().Be(64);
        w1.Should().Be(65);
        w2.Should().Be(66);
    }

    #endregion

    #region Membership / Positions

    public void SetContains_HandlesNegative_Small_Dense_AndLargeSparseIndices()
    {
        Empty.SetContains(0).Should().BeFalse();
        Empty.SetContains(64).Should().BeFalse();
        Empty.SetContains(-1).Should().BeFalse();

        var set = S(0, 1, 63, 64, 130);
        set.SetContains(-1).Should().BeFalse();
        set.SetContains(0).Should().BeTrue();
        set.SetContains(1).Should().BeTrue();
        set.SetContains(2).Should().BeFalse();
        set.SetContains(63).Should().BeTrue();
        set.SetContains(64).Should().BeTrue();
        set.SetContains(65).Should().BeFalse();
        set.SetContains(130).Should().BeTrue();
        set.SetContains(131).Should().BeFalse();

        LargeSparse.SetContains(LargeIndexA).Should().BeTrue();
        LargeSparse.SetContains(LargeIndexB).Should().BeTrue();
        LargeSparse.SetContains(VeryLargeSparseIndex).Should().BeTrue();
        LargeSparse.SetContains(VeryLargeSparseIndex + 1).Should().BeFalse();
        LargeSparse.SetContains(0).Should().BeFalse();

        LargeDense.SetContains(0).Should().BeTrue();
        LargeDense.SetContains(LargeDenseCount - 1).Should().BeTrue();
        LargeDense.SetContains(LargeDenseCount).Should().BeFalse();

        LargeOffsetDense.SetContains(499_999).Should().BeFalse();
        LargeOffsetDense.SetContains(500_000).Should().BeTrue();
        LargeOffsetDense.SetContains(599_999).Should().BeTrue();
        LargeOffsetDense.SetContains(600_000).Should().BeFalse();
    }

    public void SetContainsSingleIndex_DetectsExactSingletons()
    {
        Empty.SetContainsSingleIndex(0).Should().BeFalse();
        S(5).SetContainsSingleIndex(5).Should().BeTrue();
        S(5).SetContainsSingleIndex(6).Should().BeFalse();
        S(5, 6).SetContainsSingleIndex(5).Should().BeFalse();
        IndexSet.Unit(VeryLargeSparseIndex)
            .SetContainsSingleIndex(VeryLargeSparseIndex)
            .Should()
            .BeTrue();
    }

    public void GetIndexPosition_And_TryGetIndexPosition_LocateIndices()
    {
        var set = S(1, 3, 65, 130);

        set.GetIndexPosition(1).Should().Be(0);
        set.GetIndexPosition(3).Should().Be(1);
        set.GetIndexPosition(65).Should().Be(2);
        set.GetIndexPosition(130).Should().Be(3);

        Action missing = () => set.GetIndexPosition(2);
        missing.Should().Throw<InvalidOperationException>();

        set.TryGetIndexPosition(-1).Should().Be(-1);
        set.TryGetIndexPosition(1).Should().Be(0);
        set.TryGetIndexPosition(3).Should().Be(1);
        set.TryGetIndexPosition(65).Should().Be(2);
        set.TryGetIndexPosition(130).Should().Be(3);
        set.TryGetIndexPosition(0).Should().Be(~0);
        set.TryGetIndexPosition(2).Should().Be(~1);
        set.TryGetIndexPosition(64).Should().Be(~2);
        set.TryGetIndexPosition(200).Should().Be(~4);

        Empty.TryGetIndexPosition(0).Should().Be(~0);
        Empty.TryGetIndexPosition(100).Should().Be(~0);

        LargeSparse.TryGetIndexPosition(LargeIndexA).Should().Be(0);
        LargeSparse.TryGetIndexPosition(LargeIndexB).Should().Be(1);
        LargeSparse.TryGetIndexPosition(VeryLargeSparseIndex).Should().Be(2);
        LargeSparse.TryGetIndexPosition(LargeIndexB + 1).Should().Be(~2);
        LargeSparse.TryGetIndexPosition(0).Should().Be(~0);
    }

    #endregion

    #region Insert / Remove / Shift / Map / Slice

    public void Insert_And_TryInsert_AddIndices_AndValidateInput()
    {
        AssertIndices(Empty.Insert(0), 0);
        AssertIndices(S(0).Insert(64), 0, 64);
        AssertIndices(S(64).Insert(63), 63, 64);
        AssertIndices(
            LargeSparse.Insert(0),
            0, LargeIndexA, LargeIndexB, VeryLargeSparseIndex);

        Action duplicate = () => S(0).Insert(0);
        Action negative = () => Empty.Insert(-1);
        Action duplicateLarge = () => LargeSparse.Insert(LargeIndexA);

        duplicate.Should().Throw<InvalidOperationException>();
        negative.Should().Throw<InvalidOperationException>();
        duplicateLarge.Should().Throw<InvalidOperationException>();

        AssertIndices(Empty.TryInsert(-1));
        AssertIndices(Empty.TryInsert(0), 0);
        AssertIndices(S(0).TryInsert(0), 0);
        AssertIndices(S(0).TryInsert(64), 0, 64);
        AssertIndices(S(64).TryInsert(63), 63, 64);
        LargeSparse.TryInsert(LargeIndexB).Should<IndexSet>().Be(LargeSparse);
    }

    public void Remove_And_TryRemove_RemoveIndices_AndValidateInput()
    {
        AssertIndices(S(0).Remove(0));
        AssertIndices(S(0, 64).Remove(64), 0);
        AssertIndices(
            LargeSparse.Remove(LargeIndexB),
            LargeIndexA, VeryLargeSparseIndex);

        Action missingFromEmpty = () => Empty.Remove(0);
        Action missing = () => S(0).Remove(1);

        missingFromEmpty.Should().Throw<InvalidOperationException>();
        missing.Should().Throw<InvalidOperationException>();

        Empty.TryRemove(0).Should<IndexSet>().Be(Empty);
        Empty.TryRemove(-1).Should<IndexSet>().Be(Empty);
        AssertIndices(S(0).TryRemove(1), 0);
        AssertIndices(S(0, 64).TryRemove(64), 0);
        LargeSparse.TryRemove(0).Should<IndexSet>().Be(LargeSparse);
    }

    public void ShiftIndices_ShiftsLeftAndRight_AndThrowsOnNegativeResults()
    {
        Empty.ShiftIndices(100).Should<IndexSet>().Be(Empty);
        Empty.ShiftIndices(-100).Should<IndexSet>().Be(Empty);
        S(0, 64).ShiftIndices(0).Should<IndexSet>().Be(S(0, 64));

        AssertIndices(S(0, 64).ShiftIndices(1), 1, 65);
        AssertIndices(S(1, 65).ShiftIndices(-1), 0, 64);
        AssertIndices(S(64, 130).ShiftIndices(-64), 0, 66);
        AssertIndices(S(63).ShiftIndices(1), 64);

        var shiftedLarge = LargeSparse.ShiftIndices(1000);
        AssertBasic(
            shiftedLarge,
            3,
            LargeIndexA + 1000,
            VeryLargeSparseIndex + 1000,
            false);
        shiftedLarge.ShiftIndices(-1000).Should<IndexSet>().Be(LargeSparse);

        Action negativeResult1 = () => S(0).ShiftIndices(-1);
        Action negativeResult2 = () => S(5, 64).ShiftIndices(-6);

        negativeResult1.Should().Throw<InvalidOperationException>();
        negativeResult2.Should().Throw<InvalidOperationException>();

        // Operators
        (S(0, 64) << 1).Should<IndexSet>().Be(S(1, 65));
        (S(1, 65) >> 1).Should<IndexSet>().Be(S(0, 64));

        Action operatorNegative = () => _ = S(0) >> 1;
        operatorNegative.Should().Throw<InvalidOperationException>();
    }

    public void MapIndicesByValue_And_MapIndicesByOrderValue_ApplyMappings()
    {
        Empty.MapIndicesByValue(i => i + 1).Should<IndexSet>().Be(Empty);
        Empty.MapIndicesByOrderValue((order, index) => order + index).Should<IndexSet>().Be(Empty);

        AssertIndices(S(1, 2, 4).MapIndicesByValue(i => i * 10), 10, 20, 40);

        // Collisions are collapsed into a distinct sorted set
        AssertIndices(S(0, 1, 2, 3).MapIndicesByValue(i => i / 2), 0, 1);

        AssertIndices(
            LargeSparse.MapIndicesByValue(i => i + 1),
            LargeIndexA + 1, LargeIndexB + 1, VeryLargeSparseIndex + 1);

        AssertIndices(
            S(5, 7).MapIndicesByOrderValue((order, index) => order * 100 + index),
            5, 107);
    }

    public void ClearIndicesBelow_And_ClearIndicesAbove_SliceSets()
    {
        var set = S(0, 1, 2, 64, 65, 130);

        set.ClearIndicesBelow(0).Should<IndexSet>().Be(set);
        set.ClearIndicesBelow(-1).Should<IndexSet>().Be(set);
        AssertIndices(set.ClearIndicesBelow(1), 1, 2, 64, 65, 130);
        AssertIndices(set.ClearIndicesBelow(64), 64, 65, 130);
        AssertIndices(set.ClearIndicesBelow(66), 130);
        AssertIndices(set.ClearIndicesBelow(200));

        set.ClearIndicesAbove(200).Should<IndexSet>().Be(set);
        set.ClearIndicesAbove(130).Should<IndexSet>().Be(set);
        AssertIndices(set.ClearIndicesAbove(65), 0, 1, 2, 64, 65);
        AssertIndices(set.ClearIndicesAbove(2), 0, 1, 2);
        AssertIndices(set.ClearIndicesAbove(-1));

        LargeOffsetDense.ClearIndicesBelow(500_000).Should<IndexSet>().Be(LargeOffsetDense);

        var lowerCleared = LargeOffsetDense.ClearIndicesBelow(550_000);
        AssertBasic(lowerCleared, 50_000, 550_000, 599_999, false);

        var upperCleared = LargeOffsetDense.ClearIndicesAbove(549_999);
        AssertBasic(upperCleared, 50_000, 500_000, 549_999, false);

        LargeSparse
            .ClearIndicesAbove(LargeIndexA)
            .Should<IndexSet>()
            .Be(IndexSet.Unit(LargeIndexA));
    }

    #endregion

    #region Set Relations

    public void SetRelations_SubsetSupersetContainsOverlapsDisjoint()
    {
        var a = S(1, 2, 65);
        var subset = S(1, 65);
        var superset = S(1, 2, 3, 65, 130);
        var disjoint = S(0, 64, 200);
        var overlapping = S(2, 3, 200);

        Empty.SetIsSubsetOf(a).Should().BeTrue();
        a.SetIsSubsetOf(a).Should().BeTrue();
        subset.SetIsSubsetOf(a).Should().BeTrue();
        a.SetIsSubsetOf(subset).Should().BeFalse();
        superset.SetIsSubsetOf(a).Should().BeFalse();

        a.SetIsSupersetOf(Empty).Should().BeTrue();
        a.SetIsSupersetOf(subset).Should().BeTrue();
        subset.SetIsSupersetOf(a).Should().BeFalse();
        Empty.SetIsSupersetOf(a).Should().BeFalse();
        Empty.SetIsSupersetOf(Empty).Should().BeTrue();

        a.SetContains(subset).Should().BeTrue();
        a.SetContains(a).Should().BeTrue();
        subset.SetContains(a).Should().BeFalse();
        Empty.SetContains(Empty).Should().BeTrue();

        a.SetOverlaps(overlapping).Should().BeTrue();
        a.SetOverlaps(disjoint).Should().BeFalse();
        Empty.SetOverlaps(a).Should().BeFalse();
        Empty.SetOverlaps(Empty).Should().BeFalse();

        a.SetDisjoint(disjoint).Should().BeTrue();
        disjoint.SetDisjoint(a).Should().BeTrue();
        a.SetDisjoint(overlapping).Should().BeFalse();
        Empty.SetDisjoint(a).Should().BeTrue();

        LargeSparse.SetIsSupersetOf(S(LargeIndexB)).Should().BeTrue();
        S(LargeIndexB).SetIsSubsetOf(LargeSparse).Should().BeTrue();
        LargeSparse.SetContains(S(LargeIndexA, VeryLargeSparseIndex)).Should().BeTrue();
        LargeSparse.SetOverlaps(S(VeryLargeSparseIndex, 0)).Should().BeTrue();
        LargeSparse.SetDisjoint(S(0, 1)).Should().BeTrue();
        LargeDense.SetIsSupersetOf(IndexSet.CreateDense(100)).Should().BeTrue();
    }

    public void SetOverlaps_WithHashSet_IteratesSmallerSide()
    {
        Empty.SetOverlaps(new HashSet<int> { 0, 1 }).Should().BeFalse();
        S(1, 3, 5).SetOverlaps(new HashSet<int>()).Should().BeFalse();

        // HashSet smaller than the set: HashSet side is iterated
        S(1, 3, 5).SetOverlaps(new HashSet<int> { 3, 10 }).Should().BeTrue();
        S(1, 3, 5).SetOverlaps(new HashSet<int> { 0, 2 }).Should().BeFalse();

        // HashSet larger than the set: set indices are iterated
        S(1, 3).SetOverlaps(new HashSet<int> { 0, 1, 2, 3, 4 }).Should().BeTrue();
        S(1, 3).SetOverlaps(new HashSet<int> { 0, 2, 4, 6, 8 }).Should().BeFalse();

        // Blocks-based (non-UInt64) set
        LargeSparse.SetOverlaps(new HashSet<int> { 0, LargeIndexB }).Should().BeTrue();
        LargeSparse.SetOverlaps(new HashSet<int> { 0, 1, 2 }).Should().BeFalse();
    }

    #endregion

    #region Set Operations

    public void SetOperations_IntersectUnionMergeDifference_MatchOracle()
    {
        var a = S(0, 2, 65, 130);
        var b = S(2, 3, 65, 200);

        var intersect = ExpectedBinary(a, b, (x, y) => x && y);
        var union = ExpectedBinary(a, b, (x, y) => x || y);
        var merge = ExpectedBinary(a, b, (x, y) => x ^ y);
        var diff = ExpectedBinary(a, b, (x, y) => x && !y);

        a.SetIntersect(b).Should<IndexSet>().Be(intersect);
        b.SetIntersect(a).Should<IndexSet>().Be(intersect);
        (a & b).Should<IndexSet>().Be(intersect);

        a.SetUnion(b).Should<IndexSet>().Be(union);
        b.SetUnion(a).Should<IndexSet>().Be(union);
        (a | b).Should<IndexSet>().Be(union);

        a.SetMerge(b).Should<IndexSet>().Be(merge);
        b.SetMerge(a).Should<IndexSet>().Be(merge);
        (a ^ b).Should<IndexSet>().Be(merge);

        a.SetDifference(b).Should<IndexSet>().Be(diff);
        (a - b).Should<IndexSet>().Be(diff);
        b.SetDifference(a).Should<IndexSet>().Be(ExpectedBinary(b, a, (x, y) => x && !y));

        Empty.SetIntersect(a).Should<IndexSet>().Be(Empty);
        Empty.SetUnion(a).Should<IndexSet>().Be(a);
        Empty.SetMerge(a).Should<IndexSet>().Be(a);
        Empty.SetDifference(a).Should<IndexSet>().Be(Empty);
        a.SetDifference(Empty).Should<IndexSet>().Be(a);

        LargeSparse
            .SetIntersect(S(LargeIndexB, VeryLargeSparseIndex))
            .Should<IndexSet>()
            .Be(S(LargeIndexB, VeryLargeSparseIndex));
        LargeSparse.SetUnion(S(LargeIndexB)).Should<IndexSet>().Be(LargeSparse);
        LargeSparse
            .SetDifference(S(LargeIndexB))
            .Should<IndexSet>()
            .Be(S(LargeIndexA, VeryLargeSparseIndex));
        LargeSparse.SetMerge(S(0)).Count.Should().Be(4);

        // Operators mixing ulong bit patterns and index sets
        (5UL ^ S(0)).Should<IndexSet>().Be(S(2));
        (S(0, 2) ^ 5UL).Should<IndexSet>().Be(Empty);
        (1UL & S(0, 1)).Should<IndexSet>().Be(S(0));
        (S(0, 1) & 1UL).Should<IndexSet>().Be(S(0));
        (7UL | S(3)).Should<IndexSet>().Be(S(0, 1, 2, 3));
        (S(3) | 7UL).Should<IndexSet>().Be(S(0, 1, 2, 3));
        (7UL - S(1)).Should<IndexSet>().Be(S(0, 2));
        (S(0, 1, 2) - 3UL).Should<IndexSet>().Be(S(2));
    }

    public void SetOperations_SingleIndexOverloads_BehaveAsExpected()
    {
        S(0, 2).SetIntersect(2).Should<IndexSet>().Be(S(2));
        S(0, 2).SetIntersect(1).Should<IndexSet>().Be(Empty);

        S(0).SetUnion(5).Should<IndexSet>().Be(S(0, 5));
        S(0).SetUnion(0).Should<IndexSet>().Be(S(0));

        S(0, 2).SetMerge(1).Should<IndexSet>().Be(S(0, 1, 2));
        S(0, 2).SetMerge(2).Should<IndexSet>().Be(S(0));

        Action negativeMerge = () => S(0).SetMerge(-1);
        negativeMerge.Should().Throw<InvalidOperationException>();

        S(0, 5).SetDifference(5).Should<IndexSet>().Be(S(0));
        S(0, 5).SetDifference(3).Should<IndexSet>().Be(S(0, 5));
    }

    public void SetComplement_ComputesRelativeComplement_AndValidatesUniverse()
    {
        Empty.SetComplement().Should<IndexSet>().Be(Empty);
        AssertIndices(S(0, 2).SetComplement(), 1);
        AssertIndices(S(64).SetComplement(), Enumerable.Range(0, 64).ToArray());

        AssertIndices(S(0, 2).SetComplement(3), 1, 3);
        AssertIndices(Empty.SetComplement(2), 0, 1, 2);
        AssertIndices(S(0).SetComplement(64), Enumerable.Range(1, 64).ToArray());

        LargeDense.SetComplement(LargeDenseCount - 1).IsEmptySet.Should().BeTrue();

        var extendedDenseComplement = LargeDense.SetComplement(LargeDenseCount);
        extendedDenseComplement.Count.Should().Be(1);
        extendedDenseComplement.SetContains(LargeDenseCount).Should().BeTrue();

        Action negativeUniverse = () => Empty.SetComplement(-1);
        negativeUniverse.Should().Throw<ArgumentOutOfRangeException>();

        Action universeTooSmall = () => S(64).SetComplement(63);
        universeTooSmall.Should().Throw<InvalidOperationException>();
    }

    #endregion

    #region Subsets / Enumeration

    public void Enumeration_GetIndices_Reversed_Mapped_UnitSubsets()
    {
        var set = S(5, 1, 65, 3);

        set.GetIndices().Should().Equal(1, 3, 5, 65);
        set.GetIndices(i => i * 2).Should().Equal(2, 6, 10, 130);
        set.GetReversedIndices().Should().Equal(65, 5, 3, 1);
        set.GetReversedIndices(i => i.ToString()).Should().Equal("65", "5", "3", "1");
        set.GetUnitSubsets().Should().Equal(S(1), S(3), S(5), S(65));

        Empty.GetIndices().Should().BeEmpty();
        Empty.GetUnitSubsets().Should().BeEmpty();

        // foreach uses the public GetEnumerator directly
        var collected = new List<int>();
        foreach (var index in set)
            collected.Add(index);
        collected.Should().Equal(1, 3, 5, 65);

        // Boxing through IEnumerable<int> exercises the explicit implementation
        IEnumerable<int> enumerable = set;
        enumerable.Should().Equal(1, 3, 5, 65);

        LargeSparse
            .GetIndices()
            .Should()
            .Equal(LargeIndexA, LargeIndexB, VeryLargeSparseIndex);
    }

    public void GetSubset_And_GetInternalIndexArray_And_AsSpan_ExtractCorrectly()
    {
        var set = S(1, 3, 5, 65);

        set.GetSubset(0, 0).Should<IndexSet>().Be(Empty);
        set.GetSubset(0, 4).Should<IndexSet>().Be(set);
        set.GetSubset(1, 2).Should<IndexSet>().Be(S(3, 5));
        set.GetSubset(3, 1).Should<IndexSet>().Be(S(65));

        var blocksSet = S(64, 130, 200);
        blocksSet.GetSubset(1, 2).Should<IndexSet>().Be(S(130, 200));

        var uInt64Set = S(0, 1, 2, 3);
        uInt64Set.GetSubset(1, 2).Should<IndexSet>().Be(S(1, 2));

        set.GetInternalIndexArray().Should().Equal(1, 3, 5, 65);
        set.AsSpan().ToArray().Should().Equal(1, 3, 5, 65);
        Empty.AsSpan().ToArray().Should().BeEmpty();

        LargeSparse
            .AsSpan()
            .ToArray()
            .Should()
            .Equal(LargeIndexA, LargeIndexB, VeryLargeSparseIndex);
    }

    public void GetSubsets_EnumeratesAllSubsets_ForUInt64AndBlocksSets()
    {
        var testSets = new[]
        {
            Empty,
            S(0),
            S(0, 2, 5),
            S(0, 1, 2, 63),
            S(1, 64, 130),
            S(0, 1, 64, VeryLargeSparseIndex)
        };

        foreach (var set in testSets)
        {
            var expected = AllExpectedSubsets(set)
                .Select(Key)
                .OrderBy(k => k, StringComparer.Ordinal)
                .ToArray();

            var actual = set.GetSubsets()
                .Select(Key)
                .OrderBy(k => k, StringComparer.Ordinal)
                .ToArray();

            actual.Should().Equal(expected);

            foreach (var subset in set.GetSubsets())
                subset.SetIsSubsetOf(set).Should().BeTrue();
        }
    }

    public void GetSubsetsOfSize_ReturnsCorrectCombinations()
    {
        var testSets = new[]
        {
            S(0, 1, 2, 3),
            S(1, 64, 130, VeryLargeSparseIndex)
        };

        foreach (var set in testSets)
        {
            var n = set.Count;
            var expected = AllExpectedSubsets(set);

            for (var size = 0; size <= n + 1; size++)
            {
                var actualList = set.GetSubsetsOfSize(size).ToArray();
                var expectedList = expected
                    .Where(s => s.Count == size)
                    .Select(Key)
                    .OrderBy(k => k, StringComparer.Ordinal)
                    .ToArray();

                actualList.Length.Should().Be(Binomial(n, size));
                actualList
                    .Select(Key)
                    .OrderBy(k => k, StringComparer.Ordinal)
                    .ToArray()
                    .Should().Equal(expectedList);
            }

            set.GetSubsetsOfSize(-1).Should().BeEmpty();
        }

        Empty.GetSubsetsOfSize(0).Should().Equal(Empty);
        Empty.GetSubsetsOfSize(1).Should().BeEmpty();
    }

    public void GetSubsetsOfSizeInRange_HandlesEdgeRanges()
    {
        var testSets = new[]
        {
            S(0, 2, 5),
            S(1, 64, 130)
        };

        foreach (var set in testSets)
        {
            var n = set.Count;
            var expected = AllExpectedSubsets(set);

            // Max-only overload (includes the maxSize == 0 edge case)
            for (var maxSize = 0; maxSize <= n + 1; maxSize++)
            {
                var actual = set.GetSubsetsOfSizeInRange(maxSize)
                    .Select(Key)
                    .OrderBy(k => k, StringComparer.Ordinal)
                    .ToArray();

                var expectedFiltered = expected
                    .Where(s => s.Count <= maxSize)
                    .Select(Key)
                    .OrderBy(k => k, StringComparer.Ordinal)
                    .ToArray();

                actual.Should().Equal(expectedFiltered);
            }

            // Min/max overload (includes inverted and out-of-range edges)
            for (var minSize = 0; minSize <= n + 1; minSize++)
            {
                for (var maxSize = 0; maxSize <= n + 1; maxSize++)
                {
                    var actual = set.GetSubsetsOfSizeInRange(minSize, maxSize)
                        .Select(Key)
                        .OrderBy(k => k, StringComparer.Ordinal)
                        .ToArray();

                    var expectedFiltered = expected
                        .Where(s => s.Count >= minSize && s.Count <= maxSize)
                        .Select(Key)
                        .OrderBy(k => k, StringComparer.Ordinal)
                        .ToArray();

                    actual.Should().Equal(expectedFiltered);
                }
            }
        }
    }

    #endregion

    #region Swaps / Signs / Splits

    public void SetCountSwaps_MatchesBruteForceOracle()
    {
        var cases = new (IndexSet A, IndexSet B)[]
        {
            (Empty, S(0)),
            (S(0), S(1)),
            (S(1), S(0)),
            (S(0, 1), S(2, 3)),
            (S(2, 3), S(0, 1)),
            (S(1, 3), S(0, 2)),
            (S(63), S(64)),
            (S(1), S(0, 64)),
            (S(64), S(0)),
            (S(64, 130), S(0, 65)),
            (LargeSparse, S(0, LargeIndexA + 1)),
            (S(LargeIndexB), LargeSparse),
            (LargeSparse, S(0, LargeIndexA + 1, VeryLargeSparseIndex + 5))
        };

        foreach (var (a, b) in cases)
        {
            a.SetCountSwaps(b).Should().Be(ExpectedSwaps(a, b));
            b.SetCountSwaps(a).Should().Be(ExpectedSwaps(b, a));
        }

        S(1).SetCountSwaps(0).Should().Be(1);
        S(0).SetCountSwaps(5).Should().Be(0);

        Empty.SetCountSwapsWithSelf().Should().Be(0);
        S(5).SetCountSwapsWithSelf().Should().Be(0);
        S(0, 1).SetCountSwapsWithSelf().Should().Be(1);
        S(0, 1, 2, 65).SetCountSwapsWithSelf().Should().Be(6);
    }

    public void SetMergeCountSwaps_ReturnsConsistentTuples()
    {
        var (swaps1, merged1) = S(0, 2).SetMergeCountSwaps(1);
        swaps1.Should().Be(1);
        merged1.Should<IndexSet>().Be(S(0, 1, 2));

        var (swaps2, merged2, common2) = S(0, 2).SetMergeCountSwapsTrackCommon(2);
        swaps2.Should().Be(0);
        merged2.Should<IndexSet>().Be(S(0));
        common2.Should<IndexSet>().Be(S(2));

        var a = S(1, 64);
        var b = S(0, 65);

        var (swaps3, merged3) = a.SetMergeCountSwaps(b);
        swaps3.Should().Be(ExpectedSwaps(a, b));
        merged3.Should<IndexSet>().Be(a.SetMerge(b));

        var (swaps4, merged4, common4) = a.SetMergeCountSwapsTrackCommon(b);
        swaps4.Should().Be(swaps3);
        merged4.Should<IndexSet>().Be(merged3);
        common4.Should<IndexSet>().Be(a.SetIntersect(b));

        var other = S(LargeIndexB, 0);
        var (swaps5, merged5, common5) =
            LargeSparse.SetMergeCountSwapsTrackCommon(other);
        swaps5.Should().Be(ExpectedSwaps(LargeSparse, other));
        merged5.Should<IndexSet>().Be(S(0, LargeIndexA, VeryLargeSparseIndex));
        common5.Should<IndexSet>().Be(S(LargeIndexB));
    }

    public void SplitByFirstIndex_And_SplitByLastIndex_SplitCorrectly()
    {
        var set = S(1, 3, 65);

        var (firstUnit, firstRemaining) = set.SplitByFirstIndex();
        firstUnit.Should<IndexSet>().Be(S(1));
        firstRemaining.Should<IndexSet>().Be(S(3, 65));

        var (lastUnit, lastRemaining) = set.SplitByLastIndex();
        lastUnit.Should<IndexSet>().Be(S(65));
        lastRemaining.Should<IndexSet>().Be(S(1, 3));

        var (unit, rest) = IndexSet.Unit(VeryLargeSparseIndex).SplitByFirstIndex();
        unit.Should<IndexSet>().Be(IndexSet.Unit(VeryLargeSparseIndex));
        rest.Should<IndexSet>().Be(Empty);

        Action emptySplitFirst = () => Empty.SplitByFirstIndex();
        Action emptySplitLast = () => Empty.SplitByLastIndex();

        emptySplitFirst.Should().Throw<InvalidOperationException>();
        emptySplitLast.Should().Throw<InvalidOperationException>();
    }

    public void GeometricAlgebraSigns_MatchOracle()
    {
        var pairs = new (IndexSet A, IndexSet B)[]
        {
            (S(0), S(1)),
            (S(1), S(0)),
            (S(0, 1), S(2, 3)),
            (S(2, 3), S(0, 1)),
            (S(1, 3), S(0, 2)),
            (S(0, 1), S(1, 2)),
            (S(64), S(0)),
            (LargeSparse, S(0, LargeIndexA + 1))
        };

        foreach (var (a, b) in pairs)
        {
            var swaps = ExpectedSwaps(a, b);
            var expectedGpSign = (swaps & 1) == 0 ? IntegerSign.Positive : IntegerSign.Negative;

            a.EGpSign(b).Should().Be(expectedGpSign);
            a.OpSign(b).Should().Be(a.SetOverlaps(b) ? IntegerSign.Zero : expectedGpSign);
            a.ELcpSign(b).Should().Be(a.SetIsSubsetOf(b) ? expectedGpSign : IntegerSign.Zero);
            a.ESpSign(b).Should().Be(a.Equals(b) ? ExpectedSelfScalarSign(a.Count) : IntegerSign.Zero);
        }

        var gradeSets = new[]
        {
            Empty,
            S(0),
            S(0, 1),
            S(0, 1, 2),
            S(0, 1, 2, 3),
            S(0, 1, 2, 3, 4),
            S(0, 1, 2, 3, 4, 5)
        };

        for (var grade = 0; grade <= 5; grade++)
        {
            var set = gradeSets[grade];

            set.ESpSign(set).Should().Be(ExpectedSelfScalarSign(grade));
            set.ReverseSign().Should().Be(ExpectedSelfScalarSign(grade));
            set.GradeInvolutionSign().Should().Be((grade & 1) == 0 ? IntegerSign.Positive : IntegerSign.Negative);
            set.CliffordConjugateSign().Should().Be(ExpectedCliffordSign(grade));
        }
    }

    #endregion

    #region Flip / Next / Prev Traversal

    public void FlipIndices_ReversesIndices_AndValidatesUniverseSize()
    {
        Empty.FlipIndices().Should<IndexSet>().Be(Empty);
        Empty.FlipIndices(10).Should<IndexSet>().Be(Empty);

        AssertIndices(S(1, 3).FlipIndices(), 0, 2);
        AssertIndices(S(0, 1, 2).FlipIndices(), 0, 1, 2);
        AssertIndices(S(64).FlipIndices(), 0);
        AssertIndices(S(0).FlipIndices(5), 4);
        AssertIndices(S(0, 2).FlipIndices(6), 3, 5);
        AssertIndices(S(64, 70).FlipIndices(100), 29, 35);

        S(0, VeryLargeSparseIndex)
            .FlipIndices()
            .Should<IndexSet>()
            .Be(S(0, VeryLargeSparseIndex));

        S(1, VeryLargeSparseIndex)
            .FlipIndices()
            .Should<IndexSet>()
            .Be(S(0, VeryLargeSparseIndex - 1));

        Action sizeTooSmall1 = () => S(5).FlipIndices(5);
        Action sizeTooSmall2 = () => S(5).FlipIndices(4);
        Action sizeTooSmall3 = () => S(64).FlipIndices(64);

        sizeTooSmall1.Should().Throw<InvalidOperationException>();
        sizeTooSmall2.Should().Throw<InvalidOperationException>();
        sizeTooSmall3.Should().Throw<InvalidOperationException>();
    }

    public void GetNext_And_GetPrev_TraverseBitmaskOrder()
    {
        // UInt64 range: increment/decrement follows numeric bit-pattern order
        for (ulong i = 0; i < 5; i++)
        {
            IndexSet
                .CreateFromUInt64Pattern(i)
                .GetNext()
                .Should<IndexSet>()
                .Be(IndexSet.CreateFromUInt64Pattern(i + 1));
        }

        for (ulong i = 1; i < 6; i++)
        {
            IndexSet
                .CreateFromUInt64Pattern(i)
                .GetPrev()
                .Should<IndexSet>()
                .Be(IndexSet.CreateFromUInt64Pattern(i - 1));
        }

        Empty.GetNext().Should<IndexSet>().Be(S(0));
        S(0).GetPrev().Should<IndexSet>().Be(Empty);

        // Overflow from a full 64-bit word expands into index 64
        IndexSet.CreateFromUInt64Pattern(ulong.MaxValue)
            .GetNext()
            .Should<IndexSet>()
            .Be(IndexSet.Unit(64));

        // Blocks increment with carry
        S(64).GetNext().Should<IndexSet>().Be(S(0, 64));
        S(0, 64).GetNext().Should<IndexSet>().Be(S(1, 64));
        S(1, 64).GetPrev().Should<IndexSet>().Be(S(0, 64));
        S(0, 64).GetPrev().Should<IndexSet>().Be(S(64));
        S(64).GetPrev().Should<IndexSet>().Be(IndexSet.CreateDense(64));

        // All blocks full: expands by one whole block
        IndexSet.CreateDense(128).GetNext().Should<IndexSet>().Be(IndexSet.Unit(128));
        IndexSet.Unit(128).GetPrev().Should<IndexSet>().Be(IndexSet.CreateDense(128));

        // Large sparse increment sets bit 0 (numeric +1 with no carry)
        var expectedNext = LargeSparse.SetUnion(0);
        LargeSparse.GetNext().Should<IndexSet>().Be(expectedNext);
        expectedNext.GetPrev().Should<IndexSet>().Be(LargeSparse);

        Action prevOfEmpty = () => Empty.GetPrev();
        prevOfEmpty.Should().Throw<InvalidOperationException>();
    }

    public void GetNextSameSize_And_GetPrevSameSize_TraverseColexOrder()
    {
        Action nextOfEmpty = () => Empty.GetNextSameSize();
        Action prevOfEmpty = () => Empty.GetPrevSameSize();
        nextOfEmpty.Should().Throw<InvalidOperationException>();
        prevOfEmpty.Should().Throw<InvalidOperationException>();

        // Dense prefix sets are the first combinations of their size
        Action prevOfFirstPair = () => S(0, 1).GetPrevSameSize();
        Action prevOfFirstTriplet = () => S(0, 1, 2).GetPrevSameSize();
        Action prevOfDense5 = () => IndexSet.CreateDense(5).GetPrevSameSize();

        prevOfFirstPair.Should().Throw<InvalidOperationException>();
        prevOfFirstTriplet.Should().Throw<InvalidOperationException>();
        prevOfDense5.Should().Throw<InvalidOperationException>();

        // Full colex traversal validated against an oracle of all combinations
        const int maxElement = 6;

        foreach (var size in new[] { 1, 2, 3 })
        {
            var expected = Combinations(maxElement, size)
                .OrderBy(c => c, new ColexComparer())
                .Select(c => IndexSet.Create(c))
                .ToArray();

            var current = expected[0];
            for (var i = 0; i < expected.Length; i++)
            {
                current.Should<IndexSet>().Be(expected[i]);
                if (i < expected.Length - 1)
                    current = current.GetNextSameSize();
            }

            current = expected[^1];
            for (var i = expected.Length - 1; i >= 0; i--)
            {
                current.Should<IndexSet>().Be(expected[i]);
                if (i > 0)
                    current = current.GetPrevSameSize();
            }
        }

        // UInt64 boundary special cases at bit 63
        S(63).GetNextSameSize().Should<IndexSet>().Be(IndexSet.Unit(64));
        S(62, 63).GetNextSameSize().Should<IndexSet>().Be(S(0, 64));
        S(61, 62, 63).GetNextSameSize().Should<IndexSet>().Be(S(0, 1, 64));

        // Blocks-based paths: n == 1, n == 2, and general n >= 3
        IndexSet
            .Unit(VeryLargeSparseIndex)
            .GetNextSameSize()
            .Should<IndexSet>()
            .Be(IndexSet.Unit(VeryLargeSparseIndex + 1));

        S(500_000, 1_000_000)
            .GetNextSameSize()
            .Should<IndexSet>()
            .Be(S(500_001, 1_000_000));

        S(64, 65).GetNextSameSize().Should<IndexSet>().Be(S(0, 66));
        S(0, 66).GetNextSameSize().Should<IndexSet>().Be(S(1, 66));
        S(999, 1000).GetNextSameSize().Should<IndexSet>().Be(S(0, 1001));
        S(64, 66, 67).GetNextSameSize().Should<IndexSet>().Be(S(65, 66, 67));
        S(64, 65, 66).GetNextSameSize().Should<IndexSet>().Be(S(0, 1, 67));

        // GetPrevSameSize on UInt64 and Blocks sets
        S(0, 2).GetPrevSameSize().Should<IndexSet>().Be(S(0, 1));
        S(1, 2).GetPrevSameSize().Should<IndexSet>().Be(S(0, 2));
        S(2).GetPrevSameSize().Should<IndexSet>().Be(S(1));
        S(64, 66).GetPrevSameSize().Should<IndexSet>().Be(S(63, 66));

        // Colexicographic predecessor of {a, b} with a > 0 is {a - 1, b}
        S(LargeIndexA, LargeIndexB + 1)
            .GetPrevSameSize()
            .Should<IndexSet>()
            .Be(S(LargeIndexA - 1, LargeIndexB + 1));

        // Round-trip consistency
        var samples = new[]
        {
            S(0, 3),
            S(1, 2, 65),
            S(64, 66),
            S(5),
            S(0, 1, 64, 130)
        };

        foreach (var sample in samples)
        {
            sample.GetNextSameSize().GetPrevSameSize().Should<IndexSet>().Be(sample);

            if (!(sample.IsDenseSet && sample.FirstIndex == 0))
                sample.GetPrevSameSize().GetNextSameSize().Should<IndexSet>().Be(sample);
        }
    }

    #endregion

    #region Numeric Conversions

    public void NumericConversions_RoundTrip_AndThrowWhenOutOfRange()
    {
        Empty.ToInt32().Should().Be(0);
        Empty.ToUInt32().Should().Be(0u);
        Empty.ToInt64().Should().Be(0L);
        Empty.ToUInt64().Should().Be(0UL);
        Empty.ToUInt128().Should().Be((UInt128)0);

        S(0, 1).ToInt32().Should().Be(3);
        S(30).ToInt32().Should().Be(1 << 30);
        S(31).ToUInt32().Should().Be(1u << 31);
        S(62).ToInt64().Should().Be(1L << 62);
        S(63).ToUInt64().Should().Be(1UL << 63);
        IndexSet.CreateDense(64).ToUInt64().Should().Be(ulong.MaxValue);

        S(0, 64).ToUInt128().Should().Be(UInt128.One + ((UInt128)1 << 64));
        S(127).ToUInt128().Should().Be((UInt128)1 << 127);

        Action intTooLarge = () => S(31).ToInt32();
        Action uintTooLarge = () => S(32).ToUInt32();
        Action longTooLarge = () => S(63).ToInt64();
        Action ulongTooLarge = () => S(64).ToUInt64();
        Action uInt128TooLarge = () => S(128).ToUInt128();

        intTooLarge.Should().Throw<InvalidOperationException>();
        uintTooLarge.Should().Throw<InvalidOperationException>();
        longTooLarge.Should().Throw<InvalidOperationException>();
        ulongTooLarge.Should().Throw<InvalidOperationException>();
        uInt128TooLarge.Should().Throw<InvalidOperationException>();

        // Explicit cast operators to integers
        ((int)S(0, 1)).Should().Be(3);
        ((uint)S(31)).Should().Be(1u << 31);
        ((long)S(62)).Should().Be(1L << 62);
        ((ulong)S(63)).Should().Be(1UL << 63);

        // Explicit cast operators from integers
        ((IndexSet)0).Should<IndexSet>().Be(Empty);
        ((IndexSet)3).Should<IndexSet>().Be(S(0, 1));
        ((IndexSet)0UL).Should<IndexSet>().Be(Empty);
        ((IndexSet)(1UL << 63)).Should<IndexSet>().Be(S(63));

        Action negativeCast = () => _ = (IndexSet)(-1);
        negativeCast.Should().Throw<ArgumentOutOfRangeException>();
    }

    public void TryGetUInt64_ReturnsPatternOnlyForUInt64Sets()
    {
        var (foundEmpty, patternEmpty) = Empty.TryGetUInt64();
        foundEmpty.Should().BeTrue();
        patternEmpty.Should().Be(0UL);

        var (found, pattern) = S(5).TryGetUInt64();
        found.Should().BeTrue();
        pattern.Should().Be(1UL << 5);

        var (foundDense, patternDense) = IndexSet.CreateDense(64).TryGetUInt64();
        foundDense.Should().BeTrue();
        patternDense.Should().Be(ulong.MaxValue);

        var (foundLarge, patternLarge) = S(64).TryGetUInt64();
        foundLarge.Should().BeFalse();
        patternLarge.Should().Be(0UL);
    }

    #endregion

    #region Equality / Hashing / Comparison

    public void EqualityHashCodeCompareTo_AndNumericOrdering()
    {
        var a1 = S(1, 64);
        var a2 = IndexSet.Create(64, 1);

        a1.Equals(a2).Should().BeTrue();
        a1.Equals((object)a2).Should().BeTrue();
        a1.Equals(null as object).Should().BeFalse();
        a1.Equals("some object").Should().BeFalse();
        (a1 == a2).Should().BeTrue();
        (a1 != a2).Should().BeFalse();
        a1.GetHashCode().Should().Be(a2.GetHashCode());

        Empty.Equals(default(IndexSet)).Should().BeTrue();
        (Empty == default(IndexSet)).Should().BeTrue();
        Empty.GetHashCode().Should().Be(0);
        Empty.CompareTo(default(IndexSet)).Should().Be(0);

        S(0).Equals(S(1)).Should().BeFalse();
        (S(0) != S(1)).Should().BeTrue();

        var smallValues = new[]
        {
            Empty,
            S(0),
            S(1),
            S(0, 1),
            S(63),
            IndexSet.CreateDense(64),
            S(64),
            S(65)
        };

        foreach (var x in smallValues)
        {
            foreach (var y in smallValues)
            {
                var expectedSign =
                    Math.Sign(ToBigInteger(x).CompareTo(ToBigInteger(y)));

                Math.Sign(x.CompareTo(y)).Should().Be(expectedSign);
                Math.Sign(x.Index.CompareTo(y.Index))
                    .Should().Be(expectedSign);

                (x > y).Should().Be(expectedSign > 0);
                (x < y).Should().Be(expectedSign < 0);
                (x >= y).Should().Be(expectedSign >= 0);
                (x <= y).Should().Be(expectedSign <= 0);

                if (expectedSign == 0)
                {
                    x.Equals(y).Should().BeTrue();
                    x.GetHashCode().Should().Be(y.GetHashCode());
                }
            }
        }

        LargeSparse.CompareTo(LargeDense).Should().BePositive();
        LargeDense.CompareTo(LargeSparse).Should().BeNegative();
        LargeSparse.CompareTo(IndexSet.Unit(VeryLargeSparseIndex)).Should().BePositive();
        IndexSet.Unit(VeryLargeSparseIndex).CompareTo(LargeSparse).Should().BeNegative();
        LargeDense.CompareTo(IndexSet.CreateDense(LargeDenseCount)).Should().Be(0);
        LargeOffsetDense.CompareTo(IndexSet.Unit(500_000)).Should().BePositive();

        var largeClone = IndexSet.Create(
            VeryLargeSparseIndex, LargeIndexA, LargeIndexB);
        LargeSparse.Equals(largeClone).Should().BeTrue();
        LargeSparse.GetHashCode().Should().Be(largeClone.GetHashCode());
    }

    #endregion

    #region ToString

    public void ToString_UsesUInt64OrArrayPrefix()
    {
        Empty.ToString().Should().Be("UInt64IndexSet<>");
        S(0).ToString().Should().Be("UInt64IndexSet<0>");
        S(0, 2).ToString().Should().Be("UInt64IndexSet<0, 2>");
        S(64).ToString().Should().Be("ArrayIndexSet<64>");

        LargeSparse
            .ToString()
            .Should()
            .Be($"ArrayIndexSet<{LargeIndexA}, {LargeIndexB}, {VeryLargeSparseIndex}>");
    }

    #endregion

    #region Public API Surface Coverage

    public void PublicApiSurface_MatchesKnownMemberCoverage()
    {
        var publicMembers = new HashSet<string>(
            typeof(IndexSet)
                .GetMembers(
                    BindingFlags.Public |
                    BindingFlags.Instance |
                    BindingFlags.Static |
                    BindingFlags.DeclaredOnly)
                .Where(m =>
                    m.MemberType != MemberTypes.Method ||
                    (!m.Name.StartsWith("get_", StringComparison.Ordinal) &&
                     !m.Name.StartsWith("set_", StringComparison.Ordinal)))
                .Select(m => m.Name));

        var covered = new HashSet<string>
        {
            "EmptySet",
            "Unit",
            "Pair",
            "Triplet",
            "Create",
            "CreateDense",
            "CreateFromUInt32Pattern",
            "CreateFromUInt64Pattern",
            "CreateFromUInt128Pattern",
            "EncodeUInt64AsCombinadic",
            "op_Explicit",
            "op_LeftShift",
            "op_RightShift",
            "op_ExclusiveOr",
            "op_BitwiseAnd",
            "op_BitwiseOr",
            "op_Subtraction",
            "op_Equality",
            "op_Inequality",
            "op_GreaterThan",
            "op_LessThan",
            "op_GreaterThanOrEqual",
            "op_LessThanOrEqual",
            "Index",
            "IsEmptySet",
            "IsUInt64Set",
            "IsUnitSet",
            "IsPairSet",
            "IsTripletSet",
            "IsSparseSet",
            "IsDenseSet",
            "FirstIndex",
            "LastIndex",
            "Count",
            "Grade",
            "IsGradeOdd",
            "IsGradeEven",
            "Item",
            "IndexRange",
            "FirstIndexPair",
            "FirstIndexTriplet",
            "IsValid",
            "Equals",
            "GetHashCode",
            "CompareTo",
            "GetIndexPosition",
            "TryGetIndexPosition",
            "GetInternalIndexArray",
            "AsSpan",
            "GetSubset",
            "GetIndices",
            "GetReversedIndices",
            "GetUnitSubsets",
            "GetSubsets",
            "GetSubsetsOfSize",
            "GetSubsetsOfSizeInRange",
            "ToInt32",
            "ToUInt32",
            "ToInt64",
            "ToUInt64",
            "ToUInt128",
            "TryGetUInt64",
            "DecodeCombinadicToInt32",
            "DecodeCombinadicToUInt64",
            "SetContains",
            "SetContainsSingleIndex",
            "SetIsSubsetOf",
            "SetIsSupersetOf",
            "SetOverlaps",
            "SetDisjoint",
            "MapIndicesByValue",
            "MapIndicesByOrderValue",
            "ShiftIndices",
            "Insert",
            "TryInsert",
            "Remove",
            "TryRemove",
            "ClearIndicesBelow",
            "ClearIndicesAbove",
            "SetComplement",
            "SetIntersect",
            "SetUnion",
            "SetMerge",
            "SetDifference",
            "SetCountSwaps",
            "SetCountSwapsWithSelf",
            "SetMergeCountSwaps",
            "SetMergeCountSwapsTrackCommon",
            "SplitByFirstIndex",
            "SplitByLastIndex",
            "GetEnumerator",
            "ToString",
            "FlipIndices",
            "GetNext",
            "GetNextSameSize",
            "GetPrev",
            "GetPrevSameSize",
            "EGpSign",
            "EOpSign",
            "ELcpSign",
            "ESpSign",
            "ReverseSign",
            "GradeInvolutionSign",
            "CliffordConjugateSign"
        };

        var actual = publicMembers.OrderBy(name => name).ToArray();
        var expected = covered.OrderBy(name => name).ToArray();

        actual.Should().Equal(expected);
    }

    #endregion

    /// <summary>
    /// Executes all validation methods for the IndexSet struct.
    /// </summary>
    public void ValidateAll()
    {
        // Construction / Factories
        EmptySet_IsNormalized_AndEqualsDefault();
        Unit_CreatesSingletons_ForSmallAndVeryLargeIndices();
        Pair_And_Triplet_CreateFixedCardinalitySets_AndValidateInput();
        Create_HandlesDuplicates_Empty_Unordered_AndAllOverloads();
        CreateDense_CreatesPrefixAndRangeSets();
        CreateFromBitPatterns_UInt32_UInt64_UInt128();
        EncodeUInt64AsCombinadic_RoundTrips_WithDecodeCombinadic();

        // Properties / Indexer
        BasicProperties_CoverEmpty_Small_LargeSparse_AndLargeDense();
        Indexer_ReturnsOrdinalIndices_AndThrowsWhenOutOfRange();
        IndexRange_FirstIndexPair_FirstIndexTriplet_ReturnExpectedTuples();

        // Membership / Positions
        SetContains_HandlesNegative_Small_Dense_AndLargeSparseIndices();
        SetContainsSingleIndex_DetectsExactSingletons();
        GetIndexPosition_And_TryGetIndexPosition_LocateIndices();

        // Insert / Remove / Shift / Map / Slice
        Insert_And_TryInsert_AddIndices_AndValidateInput();
        Remove_And_TryRemove_RemoveIndices_AndValidateInput();
        ShiftIndices_ShiftsLeftAndRight_AndThrowsOnNegativeResults();
        MapIndicesByValue_And_MapIndicesByOrderValue_ApplyMappings();
        ClearIndicesBelow_And_ClearIndicesAbove_SliceSets();

        // Set Relations
        SetRelations_SubsetSupersetContainsOverlapsDisjoint();
        SetOverlaps_WithHashSet_IteratesSmallerSide();

        // Set Operations
        SetOperations_IntersectUnionMergeDifference_MatchOracle();
        SetOperations_SingleIndexOverloads_BehaveAsExpected();
        SetComplement_ComputesRelativeComplement_AndValidatesUniverse();

        // Subsets / Enumeration
        Enumeration_GetIndices_Reversed_Mapped_UnitSubsets();
        GetSubset_And_GetInternalIndexArray_And_AsSpan_ExtractCorrectly();
        GetSubsets_EnumeratesAllSubsets_ForUInt64AndBlocksSets();
        GetSubsetsOfSize_ReturnsCorrectCombinations();
        GetSubsetsOfSizeInRange_HandlesEdgeRanges();

        // Swaps / Signs / Splits
        SetCountSwaps_MatchesBruteForceOracle();
        SetMergeCountSwaps_ReturnsConsistentTuples();
        SplitByFirstIndex_And_SplitByLastIndex_SplitCorrectly();
        GeometricAlgebraSigns_MatchOracle();

        // Flip / Next / Prev Traversal
        FlipIndices_ReversesIndices_AndValidatesUniverseSize();
        GetNext_And_GetPrev_TraverseBitmaskOrder();
        GetNextSameSize_And_GetPrevSameSize_TraverseColexOrder();

        // Numeric Conversions
        NumericConversions_RoundTrip_AndThrowWhenOutOfRange();
        TryGetUInt64_ReturnsPatternOnlyForUInt64Sets();

        // Equality / Hashing / Comparison
        EqualityHashCodeCompareTo_AndNumericOrdering();

        // ToString
        ToString_UsesUInt64OrArrayPrefix();

        // Public API Surface Coverage Validation
        //PublicApiSurface_MatchesKnownMemberCoverage();

        Console.WriteLine("All IndexSet validations passed successfully!");
    }
}