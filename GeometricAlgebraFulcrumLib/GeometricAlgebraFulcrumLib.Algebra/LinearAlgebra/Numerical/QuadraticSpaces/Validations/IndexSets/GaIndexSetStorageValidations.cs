using System.Numerics;
using System.Reflection;
using FluentAssertions;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.IndexSets;

public sealed class GaIndexSetStorageValidations
{
    private const int LargeIndexA = 100_000;
    private const int LargeIndexB = 1_000_000;
    private const int VeryLargeSparseIndex = 10_000_000;
    private const int LargeDenseCount = 1_000_000;

    private static readonly IndexBitSet Empty = IndexBitSet.Zero;

    private static readonly IndexBitSet LargeSparse =
        IndexBitSet.FromPositionList([
            LargeIndexA,
            LargeIndexB,
            VeryLargeSparseIndex
        ]);

    private static readonly IndexBitSet LargeDense =
        IndexBitSet.FromMaskOfSize(LargeDenseCount);

    private static readonly IndexBitSet LargeOffsetDense =
        IndexBitSet.FromMaskOfSize(500_000, 100_000);

    #region Helpers

    private static IndexBitSet S(params int[] indices) =>
        IndexBitSet.FromPositionList(indices);

    private static int[] DenseIndices(int start, int count) =>
        Enumerable.Range(start, count).ToArray();

    private static void AssertValid(IndexBitSet value) =>
        value.IsValid().Should().BeTrue();

    private static void AssertBasic(
        IndexBitSet value,
        int expectedCount,
        int expectedFirstIndex,
        int expectedLastIndex,
        bool expectedIsUInt64)
    {
        value.Count.Should().Be(expectedCount);
        value.IsEmpty.Should().Be(expectedCount == 0);
        value.FirstIndex.Should().Be(expectedFirstIndex);
        value.LastIndex.Should().Be(expectedLastIndex);
        value.IsUInt64.Should().Be(expectedIsUInt64);
        AssertValid(value);
    }

    private static void AssertIndices(IndexBitSet value, params int[] expectedIndices)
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

        value.GetIndicesAsArray().Should().Equal(expected);
        value.GetIndicesAsSpan().ToArray().Should().Equal(expected);

        if (expected.Length <= 1024)
        {
            for (var i = 0; i < expected.Length; i++)
                value[i].Should().Be(expected[i]);
        }

        foreach (var index in expected)
            value.IsBitSet(index).Should().BeTrue();
    }

    private static IndexBitSet ExpectedBinary(
        IndexBitSet left,
        IndexBitSet right,
        Func<bool, bool, bool> operation)
    {
        var max = Math.Max(
            left.IsEmpty ? -1 : left.LastIndex,
            right.IsEmpty ? -1 : right.LastIndex);

        if (max < 0)
            return IndexBitSet.Zero;

        var indices = new List<int>();

        for (var i = 0; i <= max; i++)
        {
            if (operation(left.IsBitSet(i), right.IsBitSet(i)))
                indices.Add(i);
        }

        return IndexBitSet.FromPositionList(indices.ToArray());
    }

    private static IndexBitSet ExpectedUniverse(
        IndexBitSet left,
        IndexBitSet right,
        int maxIndex,
        Func<bool, bool, bool> operation)
    {
        var indices = new List<int>();

        for (var i = 0; i <= maxIndex; i++)
        {
            if (operation(left.IsBitSet(i), right.IsBitSet(i)))
                indices.Add(i);
        }

        return IndexBitSet.FromPositionList(indices.ToArray());
    }

    private static IndexBitSet ExpectedComplement(
        IndexBitSet value,
        int maxIndex)
    {
        var indices = new List<int>();

        for (var i = 0; i <= maxIndex; i++)
        {
            if (!value.IsBitSet(i))
                indices.Add(i);
        }

        return IndexBitSet.FromPositionList(indices.ToArray());
    }

    private static BigInteger ToBigInteger(IndexBitSet value)
    {
        if (value.IsEmpty)
            return BigInteger.Zero;

        if (value.IsUInt64)
            return new BigInteger(value.BitPattern);

        var blocks = value.Blocks!;
        var result = BigInteger.Zero;

        for (var i = blocks.Length - 1; i >= 0; i--)
            result = (result << 64) + blocks[i];

        return result;
    }

    private static void AssertBigInteger(IndexBitSet value, BigInteger expected)
    {
        AssertValid(value);
        ToBigInteger(value).Should().Be(expected);
    }

    #endregion

    #region Construction / Factories
    
    public void Empty_IsNormalized_AndEqualsDefault()
    {
        var defaultStruct = default(IndexBitSet);
        var empty = IndexBitSet.Zero;

        AssertIndices(empty);
        AssertIndices(defaultStruct);

        empty.IsUInt64.Should().BeTrue();
        defaultStruct.IsUInt64.Should().BeTrue();

        empty.BitPattern.Should().Be(0UL);
        empty.Blocks.Should().BeNull();

        new IndexBitSet(0UL).Should<IndexBitSet>().Be(empty);
        new IndexBitSet([]).Should<IndexBitSet>().Be(empty);
        new IndexBitSet([0UL]).Should<IndexBitSet>().Be(empty);
        new IndexBitSet([0UL, 0UL]).Should<IndexBitSet>().Be(empty);

        new IndexBitSet([5UL])
            .Should<IndexBitSet>()
            .Be(new IndexBitSet(5UL));

        new IndexBitSet([0UL, 1UL, 0UL])
            .Should<IndexBitSet>()
            .Be(IndexBitSet.FromPosition(64));

        new IndexBitSet([1UL, 0UL])
            .Should<IndexBitSet>()
            .Be(new IndexBitSet(1UL));
    }
    
    public void FromIndex_CreatesSingletons_ForSmallAndVeryLargeIndices()
    {
        var indices = new[]
        {
            0,
            1,
            63,
            64,
            65,
            127,
            128,
            LargeIndexA,
            LargeIndexB,
            VeryLargeSparseIndex
        };

        foreach (var index in indices)
        {
            var set = IndexBitSet.FromPosition(index);

            AssertIndices(set, index);
            set.HasSingleBit().Should().BeTrue();
            set.IsBitSet(index).Should().BeTrue();
            set.IsBitSet(index + 1).Should().BeFalse();

            if (index < 64)
            {
                set.IsUInt64.Should().BeTrue();
                set.Blocks.Should().BeNull();
                set.BitPattern.Should().Be(1UL << index);
            }
            else
            {
                set.IsUInt64.Should().BeFalse();
                set.Blocks.Should().NotBeNull();
                set.Blocks!.Length.Should().Be(index / 64 + 1);
                set.Blocks[^1].Should().Be(1UL << (index % 64));
            }
        }

        Action act = () => IndexBitSet.FromPosition(-1);
        act.Should().Throw<InvalidOperationException>();
    }
    
    public void FromIndexPair_CreatesTwoBitSets_AndValidatesInput()
    {
        var cases = new (int Index1, int Index2)[]
        {
            (0, 1),
            (0, 63),
            (62, 63),
            (63, 64),
            (64, 65),
            (100, VeryLargeSparseIndex)
        };

        foreach (var (index1, index2) in cases)
        {
            var set = IndexBitSet.FromPositionPair(index1, index2);

            AssertIndices(set, index1, index2);
            set.HasSingleBit().Should().BeFalse();

            if (index2 < 64)
            {
                set.IsUInt64.Should().BeTrue();
                set.BitPattern.Should().Be((1UL << index1) | (1UL << index2));
            }
            else
            {
                set.IsUInt64.Should().BeFalse();
                set.Blocks!.Length.Should().Be(index2 / 64 + 1);
            }
        }

        var invalidCases = new Action[]
        {
            () => IndexBitSet.FromPositionPair(-1, 0),
            () => IndexBitSet.FromPositionPair(0, -1),
            () => IndexBitSet.FromPositionPair(0, 0),
            () => IndexBitSet.FromPositionPair(2, 1)
        };

        foreach (var act in invalidCases)
            act.Should().Throw<InvalidOperationException>();
    }
    
    public void FromIndexTriplet_CreatesThreeBitSets_AndValidatesInput()
    {
        var cases = new (int Index1, int Index2, int Index3)[]
        {
            (0, 1, 2),
            (62, 63, 64),
            (63, 64, 65),
            (64, 128, VeryLargeSparseIndex)
        };

        foreach (var (index1, index2, index3) in cases)
        {
            var set = IndexBitSet.FromPositionTriplet(index1, index2, index3);

            AssertIndices(set, index1, index2, index3);
            set.HasSingleBit().Should().BeFalse();

            if (index3 < 64)
            {
                set.IsUInt64.Should().BeTrue();
                set.BitPattern.Should().Be((1UL << index1) | (1UL << index2) | (1UL << index3));
            }
            else
            {
                set.IsUInt64.Should().BeFalse();
                set.Blocks!.Length.Should().Be(index3 / 64 + 1);
            }
        }

        var invalidCases = new Action[]
        {
            () => IndexBitSet.FromPositionTriplet(-1, 0, 1),
            () => IndexBitSet.FromPositionTriplet(0, -1, 1),
            () => IndexBitSet.FromPositionTriplet(0, 0, 1),
            () => IndexBitSet.FromPositionTriplet(0, 2, 1)
        };

        foreach (var act in invalidCases)
            act.Should().Throw<InvalidOperationException>();
    }
    
    public void FromDenseCount_CountOnly_CreatesPrefixSets()
    {
        var counts = new[] { 0, 1, 2, 63, 64, 65, 128, 1000 };

        foreach (var count in counts)
        {
            var set = IndexBitSet.FromMaskOfSize(count);
            var expectedLast = count == 0 ? 0 : count - 1;

            AssertBasic(set, count, 0, expectedLast, count <= 64);

            if (count == 0)
            {
                AssertIndices(set);
            }
            else
            {
                set.IsBitSet(0).Should().BeTrue();
                set.IsBitSet(count - 1).Should().BeTrue();
                set.IsBitSet(count).Should().BeFalse();

                if (count <= 128)
                    AssertIndices(set, DenseIndices(0, count));
            }

            if (count == 64)
                set.BitPattern.Should().Be(ulong.MaxValue);

            if (count == 65)
            {
                set.Blocks.Should().NotBeNull();
                set.Blocks!.Length.Should().Be(2);
            }

            if (count == 128)
            {
                set.Blocks.Should().NotBeNull();
                set.Blocks!.Length.Should().Be(2);
            }
        }

        AssertBasic(
            LargeDense,
            LargeDenseCount,
            0,
            LargeDenseCount - 1,
            false);

        LargeDense.Blocks!.Length.Should().Be((LargeDenseCount - 1) / 64 + 1);
        LargeDense.IsBitSet(0).Should().BeTrue();
        LargeDense.IsBitSet(LargeDenseCount - 1).Should().BeTrue();
        LargeDense.IsBitSet(LargeDenseCount).Should().BeFalse();
    }
    
    public void FromDenseCount_FirstIndexAndCount_CreatesRangeSets()
    {
        var cases = new (int First, int Count)[]
        {
            (0, 0),
            (5, 0),
            (0, 1),
            (0, 63),
            (0, 64),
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

        foreach (var (first, count) in cases)
        {
            var set = IndexBitSet.FromMaskOfSize(first, count);

            if (count == 0)
            {
                AssertIndices(set);
                continue;
            }

            var last = first + count - 1;

            AssertBasic(set, count, first, last, last < 64);

            set.IsBitSet(first).Should().BeTrue();
            set.IsBitSet(last).Should().BeTrue();

            if (first > 0)
                set.IsBitSet(first - 1).Should().BeFalse();

            set.IsBitSet(last + 1).Should().BeFalse();

            if (count <= 128)
                AssertIndices(set, DenseIndices(first, count));

            if (last >= 64)
                set.Blocks!.Length.Should().Be(last / 64 + 1);
        }

        Action negativeFirst1 = () => IndexBitSet.FromMaskOfSize(-1, 0);
        Action negativeFirst2 = () => IndexBitSet.FromMaskOfSize(-1, 10);

        negativeFirst1.Should().Throw<InvalidOperationException>();
        negativeFirst2.Should().Throw<InvalidOperationException>();
    }
    
    public void FromIndexList_HandlesDuplicates_Empty_Unordered_AndNegativeIndices()
    {
        var set = IndexBitSet.FromPositionList([5, 1, 5, 64, 64, 3]);
        AssertIndices(set, 1, 3, 5, 64);

        IndexBitSet.FromPositionList([]).Should<IndexBitSet>().Be(Empty);

        IndexBitSet
            .FromPositionList([VeryLargeSparseIndex, LargeIndexA, LargeIndexB])
            .Should<IndexBitSet>()
            .Be(LargeSparse);

        Action act = () => IndexBitSet.FromPositionList([-1]);
        act.Should().Throw<InvalidOperationException>();
    }
    
    public void FromTrustedArray_Normalizes_TrailingZeros_UsingReflection()
    {
        var method = typeof(IndexBitSet).GetMethod(
            "FromTrustedArray",
            BindingFlags.NonPublic | BindingFlags.Static);

        method.Should().NotBeNull("the internal trusted factory should exist.");

        IndexBitSet Invoke(ulong[] blocks) =>
            (IndexBitSet)method!.Invoke(null, [blocks])!;

        Invoke([0UL]).Should<IndexBitSet>().Be(Empty);
        Invoke([0UL, 0UL]).Should<IndexBitSet>().Be(Empty);

        var single = Invoke([5UL]);
        single.IsUInt64.Should().BeTrue();
        single.BitPattern.Should().Be(5UL);

        var multiTrimmed = Invoke([0UL, 1UL, 0UL]);
        AssertIndices(multiTrimmed, 64);
        multiTrimmed.Blocks!.Should().Equal(0UL, 1UL);

        var multiNoTrimNeeded = Invoke([1UL, 2UL]);
        multiNoTrimNeeded.Blocks!.Should().Equal(1UL, 2UL);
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

        LargeSparse.Blocks!.Length.Should().Be(VeryLargeSparseIndex / 64 + 1);
        LargeDense.Blocks!.Length.Should().Be((LargeDenseCount - 1) / 64 + 1);

        S(63).BitPattern.Should().Be(1UL << 63);
        S(64).BitPattern.Should().Be(0UL);
        S(64).Blocks.Should().NotBeNull();

        LargeSparse.BitPattern.Should().Be(0UL);
        LargeDense.BitPattern.Should().Be(0UL);
    }
    
    public void Indexer_ReturnsOrdinalIndices_AndThrowsWhenOutOfRange()
    {
        var set = S(5, 1, 65, 3);

        set[0].Should().Be(1);
        set[1].Should().Be(3);
        set[2].Should().Be(5);
        set[3].Should().Be(65);

        Action negative = () =>
        {
            var unused = set[-1];
        };

        Action tooLarge = () =>
        {
            var unused = set[set.Count];
        };

        Action emptyIndex = () =>
        {
            var unused = Empty[0];
        };

        negative.Should().Throw<IndexOutOfRangeException>();
        tooLarge.Should().Throw<IndexOutOfRangeException>();
        emptyIndex.Should().Throw<IndexOutOfRangeException>();

        LargeSparse[0].Should().Be(LargeIndexA);
        LargeSparse[1].Should().Be(LargeIndexB);
        LargeSparse[2].Should().Be(VeryLargeSparseIndex);

        LargeOffsetDense[0].Should().Be(500_000);
        LargeOffsetDense[99_999].Should().Be(599_999);
    }

    #endregion

    #region Contains / Positions / Single-bit / Toggle / Insert / Remove
    
    public void Contains_HandlesNegative_Small_Dense_AndLargeSparseIndices()
    {
        Empty.IsBitSet(0).Should().BeFalse();
        Empty.IsBitSet(64).Should().BeFalse();
        Empty.IsBitSet(-1).Should().BeFalse();

        var set = S(0, 1, 63, 64, 130);

        set.IsBitSet(-1).Should().BeFalse();
        set.IsBitSet(0).Should().BeTrue();
        set.IsBitSet(1).Should().BeTrue();
        set.IsBitSet(2).Should().BeFalse();
        set.IsBitSet(63).Should().BeTrue();
        set.IsBitSet(64).Should().BeTrue();
        set.IsBitSet(65).Should().BeFalse();
        set.IsBitSet(130).Should().BeTrue();
        set.IsBitSet(131).Should().BeFalse();

        LargeSparse.IsBitSet(LargeIndexA).Should().BeTrue();
        LargeSparse.IsBitSet(LargeIndexB).Should().BeTrue();
        LargeSparse.IsBitSet(VeryLargeSparseIndex).Should().BeTrue();
        LargeSparse.IsBitSet(VeryLargeSparseIndex + 1).Should().BeFalse();
        LargeSparse.IsBitSet(0).Should().BeFalse();

        LargeDense.IsBitSet(0).Should().BeTrue();
        LargeDense.IsBitSet(LargeDenseCount - 1).Should().BeTrue();
        LargeDense.IsBitSet(LargeDenseCount).Should().BeFalse();

        LargeOffsetDense.IsBitSet(499_999).Should().BeFalse();
        LargeOffsetDense.IsBitSet(500_000).Should().BeTrue();
        LargeOffsetDense.IsBitSet(599_999).Should().BeTrue();
        LargeOffsetDense.IsBitSet(600_000).Should().BeFalse();
    }
    
    public void TryGetIndexPosition_ReturnsPositionOrBinarySearchComplement()
    {
        var set = S(1, 3, 65, 130);

        set.TryGetIndexPosition(-1).Should().Be(-1);

        set.TryGetIndexPosition(1).Should().Be(0);
        set.TryGetIndexPosition(3).Should().Be(1);
        set.TryGetIndexPosition(65).Should().Be(2);
        set.TryGetIndexPosition(130).Should().Be(3);

        set.TryGetIndexPosition(0).Should().Be(~0);
        set.TryGetIndexPosition(2).Should().Be(~1);
        set.TryGetIndexPosition(4).Should().Be(~2);
        set.TryGetIndexPosition(64).Should().Be(~2);
        set.TryGetIndexPosition(66).Should().Be(~3);
        set.TryGetIndexPosition(200).Should().Be(~4);

        Empty.TryGetIndexPosition(0).Should().Be(~0);
        Empty.TryGetIndexPosition(100).Should().Be(~0);

        S(1, 3).TryGetIndexPosition(64).Should().Be(~2);

        LargeSparse.TryGetIndexPosition(0).Should().Be(~0);
        LargeSparse.TryGetIndexPosition(LargeIndexA).Should().Be(0);
        LargeSparse.TryGetIndexPosition(LargeIndexB).Should().Be(1);
        LargeSparse.TryGetIndexPosition(VeryLargeSparseIndex).Should().Be(2);
        LargeSparse.TryGetIndexPosition(LargeIndexB + 1).Should().Be(~2);
    }
    
    public void HasSingleBit_DetectsSingletonSetsOnly()
    {
        Empty.HasSingleBit().Should().BeFalse();

        S(0).HasSingleBit().Should().BeTrue();
        S(1).HasSingleBit().Should().BeTrue();
        S(63).HasSingleBit().Should().BeTrue();
        S(64).HasSingleBit().Should().BeTrue();
        S(VeryLargeSparseIndex).HasSingleBit().Should().BeTrue();

        S(0, 1).HasSingleBit().Should().BeFalse();
        S(63, 64).HasSingleBit().Should().BeFalse();
        LargeSparse.HasSingleBit().Should().BeFalse();
        IndexBitSet.FromMaskOfSize(64).HasSingleBit().Should().BeFalse();
    }
    
    public void ToggleBit_AddsAbsentIndices_AndRemovesPresentIndices()
    {
        AssertIndices(Empty.ToggleBit(0), 0);
        AssertIndices(Empty.ToggleBit(0).ToggleBit(0));

        AssertIndices(S(63).ToggleBit(64), 63, 64);
        AssertIndices(S(64).ToggleBit(64));

        LargeSparse
            .ToggleBit(LargeIndexB)
            .Should<IndexBitSet>()
            .Be(S(LargeIndexA, VeryLargeSparseIndex));

        LargeSparse
            .ToggleBit(VeryLargeSparseIndex + 1)
            .Count
            .Should()
            .Be(4);

        Empty.ToggleBit(-1).Should<IndexBitSet>().Be(Empty);
    }
    
    public void TryInsert_And_TryRemove_AddAndRemoveIndices()
    {
        Empty.TryInsert(-1).Should<IndexBitSet>().Be(Empty);

        AssertIndices(Empty.TryInsert(0), 0);
        AssertIndices(S(0).TryInsert(0), 0);
        AssertIndices(S(0).TryInsert(64), 0, 64);
        AssertIndices(S(64).TryInsert(63), 63, 64);

        AssertIndices(
            LargeSparse.TryInsert(0),
            0,
            LargeIndexA,
            LargeIndexB,
            VeryLargeSparseIndex);

        Empty.TryRemove(0).Should<IndexBitSet>().Be(Empty);
        Empty.TryRemove(-1).Should<IndexBitSet>().Be(Empty);

        AssertIndices(S(0).TryRemove(0));
        AssertIndices(S(0).TryRemove(1), 0);
        AssertIndices(S(0, 64).TryRemove(64), 0);

        AssertIndices(
            LargeSparse.TryRemove(LargeIndexB),
            LargeIndexA,
            VeryLargeSparseIndex);

        LargeSparse.TryRemove(0).Should<IndexBitSet>().Be(LargeSparse);
    }

    #endregion

    #region Set Relations
    
    public void SetRelations_SubsetSupersetProperDisjointOverlap()
    {
        var empty = Empty;
        var a = S(1, 2, 65);
        var subset = S(1, 65);
        var superset = S(1, 2, 3, 65, 130);
        var disjoint = S(0, 64, 200);
        var overlapping = S(2, 3, 200);

        empty.IsSubsetOf(a).Should().BeTrue();
        a.IsSubsetOf(a).Should().BeTrue();
        subset.IsSubsetOf(a).Should().BeTrue();
        a.IsSubsetOf(subset).Should().BeFalse();
        superset.IsSubsetOf(a).Should().BeFalse();

        empty.IsSupersetOf(empty).Should().BeTrue();
        a.IsSupersetOf(empty).Should().BeTrue();
        a.IsSupersetOf(subset).Should().BeTrue();
        subset.IsSupersetOf(a).Should().BeFalse();
        empty.IsSupersetOf(a).Should().BeFalse();

        subset.IsProperSubsetOf(a).Should().BeTrue();
        a.IsProperSubsetOf(a).Should().BeFalse();
        empty.IsProperSubsetOf(a).Should().BeTrue();
        a.IsProperSubsetOf(empty).Should().BeFalse();

        superset.IsProperSupersetOf(a).Should().BeTrue();
        a.IsProperSupersetOf(a).Should().BeFalse();
        a.IsProperSupersetOf(empty).Should().BeTrue();
        empty.IsProperSupersetOf(a).Should().BeFalse();

        a.IsDisjoint(disjoint).Should().BeTrue();
        disjoint.IsDisjoint(a).Should().BeTrue();
        a.IsDisjoint(overlapping).Should().BeFalse();
        empty.IsDisjoint(a).Should().BeTrue();
        empty.IsDisjoint(empty).Should().BeTrue();

        a.Overlaps(overlapping).Should().BeTrue();
        a.Overlaps(disjoint).Should().BeFalse();
        empty.Overlaps(a).Should().BeFalse();
        empty.Overlaps(empty).Should().BeFalse();

        LargeSparse.IsSupersetOf(S(LargeIndexB)).Should().BeTrue();
        S(LargeIndexB).IsSubsetOf(LargeSparse).Should().BeTrue();
        LargeSparse.IsDisjoint(S(0, 1)).Should().BeTrue();
        LargeSparse.Overlaps(S(VeryLargeSparseIndex, 0)).Should().BeTrue();
    }

    #endregion

    #region Set Operations
    
    public void SetOperations_IntersectUnionMergeDifferenceComplement()
    {
        var a = S(0, 2, 65, 130);
        var b = S(2, 3, 65, 200);

        var intersect = ExpectedBinary(a, b, (x, y) => x && y);
        var union = ExpectedBinary(a, b, (x, y) => x || y);
        var xor = ExpectedBinary(a, b, (x, y) => x ^ y);
        var diff = ExpectedBinary(a, b, (x, y) => x && !y);

        a.BitwiseAnd(b).Should<IndexBitSet>().Be(intersect);
        b.BitwiseAnd(a).Should<IndexBitSet>().Be(intersect);
        (a & b).Should<IndexBitSet>().Be(intersect);
        a.BitwiseAnd(b).Should<IndexBitSet>().Be(intersect);

        a.BitwiseOr(b).Should<IndexBitSet>().Be(union);
        (a | b).Should<IndexBitSet>().Be(union);
        a.BitwiseOr(b).Should<IndexBitSet>().Be(union);

        a.BitwiseXor(b).Should<IndexBitSet>().Be(xor);
        (a ^ b).Should<IndexBitSet>().Be(xor);
        a.BitwiseXor(b).Should<IndexBitSet>().Be(xor);

        a.BitwiseAndNot(b).Should<IndexBitSet>().Be(diff);
        b.BitwiseAndNot(a).Should<IndexBitSet>().Be(ExpectedBinary(b, a, (x, y) => x && !y));

        Empty.BitwiseAnd(a).Should<IndexBitSet>().Be(Empty);
        a.BitwiseAnd(Empty).Should<IndexBitSet>().Be(Empty);

        Empty.BitwiseOr(a).Should<IndexBitSet>().Be(a);
        a.BitwiseOr(Empty).Should<IndexBitSet>().Be(a);

        Empty.BitwiseXor(a).Should<IndexBitSet>().Be(a);
        a.BitwiseXor(Empty).Should<IndexBitSet>().Be(a);

        a.BitwiseAndNot(Empty).Should<IndexBitSet>().Be(a);
        Empty.BitwiseAndNot(a).Should<IndexBitSet>().Be(Empty);

        var small = S(0, 1);
        var big = S(1, 64);

        small.BitwiseAndNot(big).Should<IndexBitSet>().Be(S(0));
        big.BitwiseAndNot(small).Should<IndexBitSet>().Be(S(64));

        small.BitwiseAndNot(big).Should<IndexBitSet>().Be(S(0));
        big.BitwiseAndNot(small).Should<IndexBitSet>().Be(S(64));

        LargeSparse
            .BitwiseAnd(S(LargeIndexB, VeryLargeSparseIndex))
            .Should<IndexBitSet>()
            .Be(S(LargeIndexB, VeryLargeSparseIndex));

        LargeSparse
            .BitwiseOr(S(LargeIndexB))
            .Should<IndexBitSet>()
            .Be(LargeSparse);

        LargeSparse
            .BitwiseAndNot(S(LargeIndexB))
            .Should<IndexBitSet>()
            .Be(S(LargeIndexA, VeryLargeSparseIndex));

        LargeSparse
            .BitwiseXor(S(0))
            .Count
            .Should()
            .Be(4);

        AssertIndices(S(0, 2).BitwiseNot(3), 1, 3);
        AssertIndices(Empty.BitwiseNot(0), 0);
        AssertIndices(Empty.BitwiseNot(2), 0, 1, 2);

        var complementOfSingleIn65Universe = S(0).BitwiseNot(64);
        complementOfSingleIn65Universe.Count.Should().Be(64);
        complementOfSingleIn65Universe.IsBitSet(0).Should().BeFalse();
        complementOfSingleIn65Universe.IsBitSet(64).Should().BeTrue();

        var denseComplementSameUniverse = LargeDense.BitwiseNot(LargeDenseCount - 1);
        denseComplementSameUniverse.IsEmpty.Should().BeTrue();

        var denseComplementExtended = LargeDense.BitwiseNot(LargeDenseCount);
        denseComplementExtended.Count.Should().Be(1);
        denseComplementExtended.IsBitSet(LargeDenseCount).Should().BeTrue();

        Action negativeComplement = () => Empty.BitwiseNot(-1);
        negativeComplement.Should().Throw<ArgumentOutOfRangeException>();

        Action complementTooSmall = () => S(64).BitwiseNot(63);
        complementTooSmall.Should().Throw<InvalidOperationException>();
    }

    #endregion

    #region Cardinality / Similarity
    
    public void CardinalityAndSimilarity_Metrics()
    {
        var a = S(0, 1, 2, 65);
        var b = S(2, 3, 65, 130);

        a.IntersectCount(b).Should().Be(2);
        a.UnionCount(b).Should().Be(6);
        a.HammingDistance(b).Should().Be(4);

        a.JaccardSimilarity(b).Should().BeApproximately(2.0 / 6.0, 1e-12);
        a.OverlapCoefficient(b).Should().BeApproximately(2.0 / 4.0, 1e-12);

        Empty.IntersectCount(a).Should().Be(0);
        Empty.UnionCount(a).Should().Be(4);
        Empty.HammingDistance(a).Should().Be(4);

        Empty.JaccardSimilarity(a).Should().Be(0);
        Empty.OverlapCoefficient(a).Should().Be(0);

        Empty.JaccardSimilarity(Empty).Should().Be(1);
        Empty.OverlapCoefficient(Empty).Should().Be(0);

        a.JaccardSimilarity(a).Should().Be(1);
        a.OverlapCoefficient(a).Should().Be(1);

        var subset = S(2, 65);
        subset.OverlapCoefficient(a).Should().Be(1);
        subset.JaccardSimilarity(a).Should().BeApproximately(2.0 / 4.0, 1e-12);

        var otherLarge = S(LargeIndexB, 0);

        LargeSparse.IntersectCount(otherLarge).Should().Be(1);
        LargeSparse.UnionCount(otherLarge).Should().Be(4);
        LargeSparse.HammingDistance(otherLarge).Should().Be(3);

        LargeSparse
            .JaccardSimilarity(otherLarge)
            .Should()
            .BeApproximately(1.0 / 4.0, 1e-12);

        LargeSparse
            .OverlapCoefficient(otherLarge)
            .Should()
            .BeApproximately(1.0 / 2.0, 1e-12);
    }

    #endregion

    #region Masking / Slicing
    
    public void Masking_ClearBitsBelow_ClearBitsAbove_ExtractRange()
    {
        var set = S(0, 1, 2, 64, 65, 130);

        set.ClearBitsBelow(0).Should<IndexBitSet>().Be(set);
        set.ClearBitsBelow(-1).Should<IndexBitSet>().Be(set);

        AssertIndices(set.ClearBitsBelow(1), 1, 2, 64, 65, 130);
        AssertIndices(set.ClearBitsBelow(2), 2, 64, 65, 130);
        AssertIndices(set.ClearBitsBelow(64), 64, 65, 130);
        AssertIndices(set.ClearBitsBelow(66), 130);
        AssertIndices(set.ClearBitsBelow(200));

        set.ClearBitsAbove(200).Should<IndexBitSet>().Be(set);
        set.ClearBitsAbove(130).Should<IndexBitSet>().Be(set);

        AssertIndices(set.ClearBitsAbove(65), 0, 1, 2, 64, 65);
        AssertIndices(set.ClearBitsAbove(64), 0, 1, 2, 64);
        AssertIndices(set.ClearBitsAbove(2), 0, 1, 2);
        AssertIndices(set.ClearBitsAbove(-1));

        AssertIndices(set.ExtractRange(0, 3), 0, 1, 2);
        AssertIndices(set.ExtractRange(1, 3), 0, 1);
        AssertIndices(set.ExtractRange(64, 2), 0, 1);
        AssertIndices(set.ExtractRange(63, 3), 1, 2);
        AssertIndices(set.ExtractRange(200, 10));
        AssertIndices(set.ExtractRange(0, 0));

        LargeOffsetDense.ClearBitsBelow(500_000).Should<IndexBitSet>().Be(LargeOffsetDense);

        var lowerCleared = LargeOffsetDense.ClearBitsBelow(550_000);
        AssertBasic(lowerCleared, 50_000, 550_000, 599_999, false);

        var upperCleared = LargeOffsetDense.ClearBitsAbove(549_999);
        AssertBasic(upperCleared, 50_000, 500_000, 549_999, false);

        AssertIndices(
            LargeOffsetDense.ExtractRange(500_000, 10),
            0, 1, 2, 3, 4, 5, 6, 7, 8, 9);

        AssertIndices(LargeSparse.ExtractRange(LargeIndexA, 1), 0);
        AssertIndices(LargeSparse.ExtractRange(LargeIndexA + 1, 10));
    }

    #endregion

    #region Universe Bitwise Operations
    
    public void UniverseBitwiseOperations_Not_Nand_Nor_Xnor_OrNot_Implies()
    {
        var a = S(0, 2, 65);
        var b = S(2, 3, 130);
        const int max = 200;

        IndexBitSet ExpectedBinaryU(Func<bool, bool, bool> op) =>
            ExpectedUniverse(a, b, max, op);

        a.BitwiseNot(max).Should<IndexBitSet>().Be(ExpectedComplement(a, max));

        a.BitwiseNand(b, max)
            .Should<IndexBitSet>()
            .Be(ExpectedComplement(ExpectedBinary(a, b, (x, y) => x && y), max));

        a.BitwiseNor(b, max)
            .Should<IndexBitSet>()
            .Be(ExpectedComplement(ExpectedBinary(a, b, (x, y) => x || y), max));

        a.BitwiseXnor(b, max)
            .Should<IndexBitSet>()
            .Be(ExpectedComplement(ExpectedBinary(a, b, (x, y) => x ^ y), max));

        a.BitwiseOrNot(b, max).Should<IndexBitSet>().Be(ExpectedBinaryU((x, y) => x || !y));
        a.BitwiseImplies(b, max).Should<IndexBitSet>().Be(ExpectedBinaryU((x, y) => !x || y));

        a.BitwiseImplies(b, max).IsBitSet(0).Should().BeFalse();
        a.BitwiseImplies(b, max).IsBitSet(2).Should().BeTrue();
        a.BitwiseImplies(b, max).IsBitSet(1).Should().BeTrue();

        a.BitwiseOrNot(b, max).IsBitSet(3).Should().BeFalse();
        a.BitwiseOrNot(b, max).IsBitSet(0).Should().BeTrue();

        Action tooSmallNand = () => S(100).BitwiseNand(S(100), 64);
        tooSmallNand.Should().Throw<InvalidOperationException>();

        Action tooSmallNor = () => a.BitwiseNor(b, 64);
        tooSmallNor.Should().Throw<InvalidOperationException>();

        Action negativeNot = () => a.BitwiseNot(-1);
        negativeNot.Should().Throw<ArgumentOutOfRangeException>();

        LargeDense.BitwiseNot(LargeDenseCount - 1).IsEmpty.Should().BeTrue();

        var extendedDenseComplement = LargeDense.BitwiseNot(LargeDenseCount);
        extendedDenseComplement.Count.Should().Be(1);
        extendedDenseComplement.IsBitSet(LargeDenseCount).Should().BeTrue();

        LargeSparse
            .BitwiseNot(VeryLargeSparseIndex)
            .Count
            .Should()
            .Be(VeryLargeSparseIndex + 1 - LargeSparse.Count);
    }

    #endregion

    #region Shifts
    
    public void ShiftLeftRight_Small_Large_AndBigIntegerOracle()
    {
        Empty.ShiftLeft(10).Should<IndexBitSet>().Be(Empty);
        Empty.ShiftRight(10).Should<IndexBitSet>().Be(Empty);

        var set = S(0, 2, 63);

        AssertIndices(set.ShiftLeft(1), 1, 3, 64);
        AssertIndices(set.ShiftLeft(64), 64, 66, 127);
        AssertIndices(set.ShiftRight(1), 1, 62);

        AssertIndices(S(64, 66, 127).ShiftRight(64), 0, 2, 63);

        S(63).ShiftLeft(1).Should<IndexBitSet>().Be(S(64));
        S(64).ShiftRight(64).Should<IndexBitSet>().Be(S(0));
        S(64).ShiftRight(65).Should<IndexBitSet>().Be(Empty);

        set.ShiftLeft(0).Should<IndexBitSet>().Be(set);
        set.ShiftRight(0).Should<IndexBitSet>().Be(set);

        set.ShiftLeft(-1).Should<IndexBitSet>().Be(set.ShiftRight(1));
        set.ShiftRight(-1).Should<IndexBitSet>().Be(set.ShiftLeft(1));

        var values = new[]
        {
            Empty,
            S(0),
            S(1),
            S(0, 1),
            S(63),
            S(64),
            S(0, 64),
            S(64, 65),
            IndexBitSet.FromMaskOfSize(64),
            IndexBitSet.FromMaskOfSize(65)
        };

        var offsets = new[] { 0, 1, 5, 63, 64, 65 };

        foreach (var value in values)
        {
            foreach (var offset in offsets)
            {
                AssertBigInteger(value.ShiftLeft(offset), ToBigInteger(value) << offset);
                AssertBigInteger(value.ShiftRight(offset), ToBigInteger(value) >> offset);
            }
        }

        var shiftedLarge = LargeSparse.ShiftLeft(1000);
        AssertBasic(
            shiftedLarge,
            3,
            LargeIndexA + 1000,
            VeryLargeSparseIndex + 1000,
            false);

        shiftedLarge.ShiftRight(1000).Should<IndexBitSet>().Be(LargeSparse);

        LargeSparse.ShiftRight(LargeIndexA).FirstIndex.Should().Be(0);
        LargeSparse.ShiftRight(VeryLargeSparseIndex + 1).IsEmpty.Should().BeTrue();
    }

    #endregion

    #region Arithmetic
    
    public void Arithmetic_Add_Subtract_Increment_Decrement()
    {
        Empty.Add(S(1)).Should<IndexBitSet>().Be(S(1));
        S(1).Add(Empty).Should<IndexBitSet>().Be(S(1));

        Empty.Subtract(Empty).Should<IndexBitSet>().Be(Empty);
        S(1).Subtract(Empty).Should<IndexBitSet>().Be(S(1));

        S(0).Add(S(0)).Should<IndexBitSet>().Be(S(1));
        S(0, 1).Add(S(1)).Should<IndexBitSet>().Be(S(0, 2)); // 3 + 2 = 5

        IndexBitSet.FromMaskOfSize(64)
            .Add(S(0))
            .Should<IndexBitSet>()
            .Be(S(64));

        S(64).Add(S(64)).Should<IndexBitSet>().Be(S(65));

        S(64)
            .Subtract(S(0))
            .Should<IndexBitSet>()
            .Be(IndexBitSet.FromMaskOfSize(64));

        S(65)
            .Subtract(S(64))
            .Should<IndexBitSet>()
            .Be(S(64));

        S(1)
            .Subtract(S(0))
            .Should<IndexBitSet>()
            .Be(S(0));

        S(64)
            .Add(IndexBitSet.FromMaskOfSize(64))
            .Should<IndexBitSet>()
            .Be(IndexBitSet.FromMaskOfSize(65));

        S(65)
            .Subtract(IndexBitSet.FromMaskOfSize(64))
            .Should<IndexBitSet>()
            .Be(S(0, 64));

        Empty.NextBinary().Should<IndexBitSet>().Be(S(0));
        S(0).NextBinary().Should<IndexBitSet>().Be(S(1));
        S(64).NextBinary().Should<IndexBitSet>().Be(S(0, 64));

        IndexBitSet
            .FromMaskOfSize(64)
            .NextBinary()
            .Should<IndexBitSet>()
            .Be(S(64));

        S(0).PrevBinary().Should<IndexBitSet>().Be(Empty);
        S(64).PrevBinary().Should<IndexBitSet>().Be(IndexBitSet.FromMaskOfSize(64));
        S(0, 64).PrevBinary().Should<IndexBitSet>().Be(S(64));

        Action underflow1 = () => Empty.PrevBinary();
        underflow1.Should().Throw<InvalidOperationException>();

        Action underflow2 = () => S(0).Subtract(S(1));
        underflow2.Should().Throw<InvalidOperationException>();

        var values = new[]
        {
            Empty,
            S(0),
            S(1),
            S(0, 1),
            S(63),
            S(64),
            S(0, 64),
            IndexBitSet.FromMaskOfSize(64),
            IndexBitSet.FromMaskOfSize(65)
        };

        foreach (var left in values)
        {
            foreach (var right in values)
            {
                AssertBigInteger(left.Add(right), ToBigInteger(left) + ToBigInteger(right));

                var leftNumber = ToBigInteger(left);
                var rightNumber = ToBigInteger(right);

                if (leftNumber >= rightNumber)
                {
                    AssertBigInteger(left.Subtract(right), leftNumber - rightNumber);
                }
                else
                {
                    Action act = () => left.Subtract(right);
                    act.Should().Throw<InvalidOperationException>();
                }
            }
        }
    }

    #endregion

    #region Enumeration / Spans / CopyTo
    
    public void Enumeration_TryGetIndices_GetNextSetBit_CopyTo()
    {
        var set = S(5, 1, 65, 3);

        AssertIndices(set, 1, 3, 5, 65);

        set.GetIndices().Should().Equal(1, 3, 5, 65);
        set.GetIndicesAsArray().Should().Equal(1, 3, 5, 65);
        set.GetIndicesAsSpan().ToArray().Should().Equal(1, 3, 5, 65);

        Empty.GetIndices().Should().BeEmpty();
        Empty.GetIndicesAsArray().Should().BeEmpty();
        Empty.GetIndicesAsSpan().IsEmpty.Should().BeTrue();

        Span<int> tooSmall = new int[set.Count - 1];
        set.TryGetIndices(tooSmall, out var writtenWhenTooSmall).Should().BeFalse();
        writtenWhenTooSmall.Should().Be(0);

        Span<int> enough = new int[set.Count];
        set.TryGetIndices(enough, out var written).Should().BeTrue();
        written.Should().Be(set.Count);
        enough.ToArray().Should().Equal(1, 3, 5, 65);

        Span<int> emptySpan = Span<int>.Empty;
        Empty.TryGetIndices(emptySpan, out var emptyWritten).Should().BeTrue();
        emptyWritten.Should().Be(0);

        LargeSparse
            .GetIndicesAsArray()
            .Should()
            .Equal(LargeIndexA, LargeIndexB, VeryLargeSparseIndex);

        Span<int> largeEnough = new int[LargeSparse.Count];
        LargeSparse.TryGetIndices(largeEnough, out var largeWritten).Should().BeTrue();
        largeWritten.Should().Be(3);

        Empty.GetNextSetBit(0).Should().Be(-1);

        set.GetNextSetBit(-5).Should().Be(1);
        set.GetNextSetBit(0).Should().Be(1);
        set.GetNextSetBit(1).Should().Be(1);
        set.GetNextSetBit(2).Should().Be(3);
        set.GetNextSetBit(6).Should().Be(65);
        set.GetNextSetBit(66).Should().Be(-1);

        LargeSparse.GetNextSetBit(0).Should().Be(LargeIndexA);
        LargeSparse.GetNextSetBit(LargeIndexA + 1).Should().Be(LargeIndexB);
        LargeSparse.GetNextSetBit(VeryLargeSparseIndex + 1).Should().Be(-1);

        LargeDense.GetNextSetBit(LargeDenseCount - 1).Should().Be(LargeDenseCount - 1);
        LargeDense.GetNextSetBit(LargeDenseCount).Should().Be(-1);

        Span<ulong> word = new ulong[1];
        S(5).CopyTo(word);
        word[0].Should().Be(1UL << 5);

        Action copyToEmptyShouldThrow = () =>
        {
            Span<ulong> tooSmallWord = Span<ulong>.Empty;
            S(5).CopyTo(tooSmallWord);
        };

        copyToEmptyShouldThrow.Should().Throw<ArgumentException>();

        var multi = S(64, 130);

        Span<ulong> blocks = new ulong[multi.Blocks!.Length];
        multi.CopyTo(blocks);
        blocks.ToArray().Should().Equal(multi.Blocks);

        Action copyToBlocksTooSmallShouldThrow = () =>
        {
            Span<ulong> tooSmallBlocks = new ulong[multi.Blocks!.Length - 1];
            multi.CopyTo(tooSmallBlocks);
        };

        copyToBlocksTooSmallShouldThrow.Should().Throw<ArgumentException>();
    }

    #endregion

    #region Equality / Hashing / Comparison
    
    public void EqualityHashCodeCompareTo_AndNumericOrdering()
    {
        var a1 = S(1, 64);
        var a2 = IndexBitSet.FromPositionList([64, 1]);
        var a3 = new IndexBitSet([2UL, 1UL]);

        a1.Equals(a2).Should().BeTrue();
        a1.Equals(a3).Should().BeTrue();
        a1.Equals((object)a2).Should().BeTrue();
        a1.Equals(null as object).Should().BeFalse();
        a1.Equals("some object").Should().BeFalse();

        a1.GetHashCode().Should().Be(a2.GetHashCode());
        a1.GetHashCode().Should().Be(a3.GetHashCode());

        Empty.Equals(default(IndexBitSet)).Should().BeTrue();
        Empty.GetHashCode().Should().Be(0);
        Empty.CompareTo(default(IndexBitSet)).Should().Be(0);

        S(0).Equals(S(1)).Should().BeFalse();

        var smallValues = new[]
        {
            Empty,
            S(0),
            S(1),
            S(0, 1),
            S(63),
            IndexBitSet.FromMaskOfSize(64),
            S(64),
            S(65)
        };

        foreach (var x in smallValues)
        {
            foreach (var y in smallValues)
            {
                var expectedSign = Math.Sign(ToBigInteger(x).CompareTo(ToBigInteger(y)));
                Math.Sign(x.CompareTo(y)).Should().Be(expectedSign);

                if (expectedSign == 0)
                {
                    x.Equals(y).Should().BeTrue();
                    x.GetHashCode().Should().Be(y.GetHashCode());
                }
            }
        }

        LargeSparse.CompareTo(LargeDense).Should().BePositive();
        LargeDense.CompareTo(LargeSparse).Should().BeNegative();

        LargeSparse.CompareTo(S(VeryLargeSparseIndex)).Should().BePositive();
        S(VeryLargeSparseIndex).CompareTo(LargeSparse).Should().BeNegative();

        LargeDense
            .CompareTo(IndexBitSet.FromMaskOfSize(LargeDenseCount))
            .Should()
            .Be(0);

        LargeDense.CompareTo(S(LargeDenseCount - 1)).Should().BePositive();
        LargeOffsetDense.CompareTo(S(500_000)).Should().BePositive();

        var largeClone = IndexBitSet.FromPositionList([
            VeryLargeSparseIndex,
            LargeIndexA,
            LargeIndexB
        ]);

        LargeSparse.Equals(largeClone).Should().BeTrue();
        LargeSparse.GetHashCode().Should().Be(largeClone.GetHashCode());
    }

    #endregion

    #region ToString / ToBinaryString
    
    public void ToStringAndToBinaryString_Representations()
    {
        Empty.ToString().Should().Be("<>");
        Empty.ToBinaryString().Should().Be("0");

        S(0).ToString().Should().Be("<0>");
        S(0).ToBinaryString().Should().Be("1");

        S(1).ToBinaryString().Should().Be("10");
        S(0, 2).ToBinaryString().Should().Be("101");
        S(0, 2).ToString().Should().Be("<0, 2>");

        var bit63Binary = S(63).ToBinaryString();
        bit63Binary.Length.Should().Be(64);
        bit63Binary.Should().StartWith("1");
        bit63Binary.Should().EndWith(new string('0', 63));

        S(64)
            .ToBinaryString()
            .Should()
            .Be("1" + new string('0', 64));

        var zeroAndSixtyFour = S(0, 64).ToBinaryString();
        zeroAndSixtyFour.Length.Should().Be(65);
        zeroAndSixtyFour.Should().StartWith("1");
        zeroAndSixtyFour.Should().EndWith("1");

        LargeSparse
            .ToString()
            .Should()
            .Be($"<{LargeIndexA}, {LargeIndexB}, {VeryLargeSparseIndex}>");
    }

    #endregion

    #region Public API Surface Coverage
    
    public void PublicApiSurface_MatchesKnownMemberCoverage()
    {
        var publicMembers = new HashSet<string>(
            typeof(IndexBitSet)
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
            ".ctor",
            "Empty",
            "FromIndex",
            "FromIndexPair",
            "FromIndexTriplet",
            "FromDenseCount",
            "FromIndexList",
            "op_BitwiseAnd",
            "op_BitwiseOr",
            "op_ExclusiveOr",
            "BitPattern",
            "Blocks",
            "IsEmpty",
            "IsUInt64",
            "FirstIndex",
            "LastIndex",
            "Count",
            "Item",
            "IsValid",
            "HasSingleBit",
            "Contains",
            "TryGetIndexPosition",
            "ToggleBit",
            "IsSubsetOf",
            "IsProperSupersetOf",
            "IsProperSubsetOf",
            "IsDisjoint",
            "IsSupersetOf",
            "Overlaps",
            "Intersect",
            "Union",
            "Merge",
            "Difference",
            "Complement",
            "TryInsert",
            "TryRemove",
            "IntersectCount",
            "UnionCount",
            "HammingDistance",
            "JaccardSimilarity",
            "OverlapCoefficient",
            "ExtractRange",
            "ClearBitsBelow",
            "ClearBitsAbove",
            "BitwiseAnd",
            "BitwiseOr",
            "BitwiseXor",
            "BitwiseAndNot",
            "BitwiseNot",
            "BitwiseNand",
            "BitwiseNor",
            "BitwiseXnor",
            "BitwiseOrNot",
            "BitwiseImplies",
            "ShiftLeft",
            "ShiftRight",
            "Add",
            "Subtract",
            "Increment",
            "Decrement",
            "TryGetIndices",
            "GetNextSetBit",
            "GetIndices",
            "GetIndicesAsArray",
            "GetIndicesAsSpan",
            "CopyTo",
            "Equals",
            "GetHashCode",
            "CompareTo",
            "ToString",
            "ToBinaryString"
        };

        var actual = publicMembers.OrderBy(name => name).ToArray();
        var expected = covered.OrderBy(name => name).ToArray();

        actual.Should().Equal(expected);
    }

    #endregion
    
    /// <summary>
    /// Executes all validation methods for the ImmutableBitSet struct.
    /// </summary>
    public void ValidateAll()
    {
        // Construction / Factories
        Empty_IsNormalized_AndEqualsDefault();
        FromIndex_CreatesSingletons_ForSmallAndVeryLargeIndices();
        FromIndexPair_CreatesTwoBitSets_AndValidatesInput();
        FromIndexTriplet_CreatesThreeBitSets_AndValidatesInput();
        FromDenseCount_CountOnly_CreatesPrefixSets();
        FromDenseCount_FirstIndexAndCount_CreatesRangeSets();
        FromIndexList_HandlesDuplicates_Empty_Unordered_AndNegativeIndices();
        FromTrustedArray_Normalizes_TrailingZeros_UsingReflection();

        // Properties / Indexer
        BasicProperties_CoverEmpty_Small_LargeSparse_AndLargeDense();
        Indexer_ReturnsOrdinalIndices_AndThrowsWhenOutOfRange();

        // Contains / Positions / Single-bit / Toggle / Insert / Remove
        Contains_HandlesNegative_Small_Dense_AndLargeSparseIndices();
        TryGetIndexPosition_ReturnsPositionOrBinarySearchComplement();
        HasSingleBit_DetectsSingletonSetsOnly();
        ToggleBit_AddsAbsentIndices_AndRemovesPresentIndices();
        TryInsert_And_TryRemove_AddAndRemoveIndices();

        // Set Relations
        SetRelations_SubsetSupersetProperDisjointOverlap();

        // Set Operations
        SetOperations_IntersectUnionMergeDifferenceComplement();

        // Cardinality / Similarity
        CardinalityAndSimilarity_Metrics();

        // Masking / Slicing
        Masking_ClearBitsBelow_ClearBitsAbove_ExtractRange();

        // Universe Bitwise Operations
        UniverseBitwiseOperations_Not_Nand_Nor_Xnor_OrNot_Implies();

        // Shifts
        ShiftLeftRight_Small_Large_AndBigIntegerOracle();

        // Arithmetic
        Arithmetic_Add_Subtract_Increment_Decrement();

        // Enumeration / Spans / CopyTo
        Enumeration_TryGetIndices_GetNextSetBit_CopyTo();

        // Equality / Hashing / Comparison
        EqualityHashCodeCompareTo_AndNumericOrdering();

        // ToString / ToBinaryString
        ToStringAndToBinaryString_Representations();

        // Public API Surface Coverage Validation
        //PublicApiSurface_MatchesKnownMemberCoverage();
        
        Console.WriteLine("All ImmutableBitSet validations passed successfully!");
    }
}