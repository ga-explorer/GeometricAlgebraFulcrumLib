using FluentAssertions;
using GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.IndexSets;

/// <summary>
/// Comprehensive cross-validation between IndexSet and IndexSet to ensure
/// behavioral equivalence for all common operations. This validates that
/// IndexSet is a correct replacement for IndexSet.
/// </summary>
public sealed class IndexSetVsIndexSetValidations
{
    private const int LargeIndexA = 100_000;
    private const int LargeIndexB = 1_000_000;
    private const int VeryLargeSparseIndex = 10_000_000;
    private const int LargeDenseCount = 1_000_000;

    #region Helpers

    private static IndexSet GS(params int[] indices) =>
        IndexSet.Create(indices);

    private static IndexSet IS(params int[] indices) =>
        IndexSet.Create(indices);

    private static void AssertSameBasicProperties(IndexSet ga, IndexSet ix)
    {
        ga.Count.Should().Be(ix.Count, $"Count mismatch for {ga} vs {ix}");
        ga.IsEmptySet.Should().Be(ix.IsEmptySet, $"IsEmptySet mismatch");
        ga.IsUInt64Set.Should().Be(ix.IsUInt64Set, $"IsUInt64Set mismatch");
        ga.IsUnitSet.Should().Be(ix.IsUnitSet, $"IsUnitSet mismatch");
        ga.IsPairSet.Should().Be(ix.IsPairSet, $"IsPairSet mismatch");
        ga.IsTripletSet.Should().Be(ix.IsTripletSet, $"IsTripletSet mismatch");
        ga.IsSparseSet.Should().Be(ix.IsSparseSet, $"IsSparseSet mismatch");
        ga.IsDenseSet.Should().Be(ix.IsDenseSet, $"IsDenseSet mismatch");

        if (!ga.IsEmptySet)
        {
            ga.FirstIndex.Should().Be(ix.FirstIndex, $"FirstIndex mismatch");
            ga.LastIndex.Should().Be(ix.LastIndex, $"LastIndex mismatch");
        }
    }

    private static void AssertSameIndices(IndexSet ga, IndexSet ix)
    {
        var gaIndices = ga.GetIndices().ToArray();
        var ixIndices = ix.GetIndices().ToArray();
        gaIndices.Should().Equal(ixIndices, $"Index content mismatch for {ga} vs {ix}");
    }

    private static void AssertSameSet(IndexSet ga, IndexSet ix)
    {
        AssertSameBasicProperties(ga, ix);
        AssertSameIndices(ga, ix);
    }

    private static void AssertSamePair(IndexSet ga, IndexSet ix, params int[] expectedIndices)
    {
        var expected = expectedIndices.Distinct().OrderBy(i => i).ToArray();
        ga.GetIndices().Should().Equal(expected);
        ix.GetIndices().Should().Equal(expected);
        AssertSameBasicProperties(ga, ix);
    }

    private static int ExpectedSwaps(int[] a, int[] b)
    {
        var swaps = 0;
        foreach (var ia in a)
            foreach (var ib in b)
                if (ib < ia) swaps++;
        return swaps;
    }

    #endregion

    #region Construction Equivalence

    public void EmptySet_ProducesIdenticalResults()
    {
        var ga = IndexSet.EmptySet;
        var ix = IndexSet.EmptySet;

        AssertSameSet(ga, ix);
        ga.Count.Should().Be(0);
        ix.Count.Should().Be(0);
        ga.IsEmptySet.Should().BeTrue();
        ix.IsEmptySet.Should().BeTrue();
        ga.IsUInt64Set.Should().BeTrue();
        ix.IsUInt64Set.Should().BeTrue();
    }

    public void Unit_CreateUnit_ProduceIdenticalResults()
    {
        var indices = new[] { 0, 1, 5, 31, 62, 63, 64, 65, 127, 128, LargeIndexA, VeryLargeSparseIndex };

        foreach (var index in indices)
        {
            var ga = IndexSet.Unit(index);
            var ix = IndexSet.Unit(index);

            AssertSamePair(ga, ix, index);
            ga.IsUnitSet.Should().BeTrue();
            ix.IsUnitSet.Should().BeTrue();
            ga.SetContains(index).Should().BeTrue();
            ix.SetContains(index).Should().BeTrue();
        }
    }

    public void Pair_CreatePair_ProduceIdenticalResults()
    {
        var cases = new (int A, int B)[]
        {
            (0, 1), (0, 63), (62, 63), (63, 64), (64, 65),
            (0, 128), (100, VeryLargeSparseIndex), (LargeIndexA, LargeIndexB)
        };

        foreach (var (a, b) in cases)
        {
            var ga = IndexSet.Pair(a, b);
            var ix = IndexSet.Pair(a, b);

            AssertSamePair(ga, ix, a, b);
            ga.IsPairSet.Should().BeTrue();
            ix.IsPairSet.Should().BeTrue();
        }
    }

    public void Triplet_CreateTriplet_ProduceIdenticalResults()
    {
        var cases = new (int A, int B, int C)[]
        {
            (0, 1, 2), (0, 1, 63), (62, 63, 64), (63, 64, 65),
            (64, 65, 66), (0, 64, 128), (LargeIndexA, LargeIndexB, VeryLargeSparseIndex)
        };

        foreach (var (a, b, c) in cases)
        {
            var ga = IndexSet.Triplet(a, b, c);
            var ix = IndexSet.Triplet(a, b, c);

            AssertSamePair(ga, ix, a, b, c);
            ga.IsTripletSet.Should().BeTrue();
            ix.IsTripletSet.Should().BeTrue();
        }
    }

    public void Create_Array_ProducesIdenticalResults()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 0 },
            new[] { 5 },
            new[] { 0, 1 },
            new[] { 0, 1, 2 },
            new[] { 0, 63 },
            new[] { 63, 64 },
            new[] { 0, 1, 2, 63, 64, 65 },
            new[] { LargeIndexA, LargeIndexB },
            new[] { 0, LargeIndexA, VeryLargeSparseIndex }
        };

        foreach (var indices in testCases)
        {
            var ga = IndexSet.Create(indices);
            var ix = IndexSet.Create(indices);
            AssertSameSet(ga, ix);
        }
    }

    public void Create_UnorderedWithDuplicates_ProducesIdenticalResults()
    {
        var cases = new[]
        {
            new[] { 5, 3, 1, 5, 3 },
            new[] { 64, 0, 64, 128, 0 },
            new[] { LargeIndexB, LargeIndexA, LargeIndexB, 0 }
        };

        foreach (var indices in cases)
        {
            var ga = IndexSet.Create(indices);
            var ix = IndexSet.Create(indices.Distinct().OrderBy(i => i).ToArray());
            AssertSameSet(ga, ix);
        }
    }

    public void CreateDense_ProducesIdenticalResults()
    {
        var counts = new[] { 0, 1, 2, 5, 31, 32, 63, 64, 65, 100, 128, 200 };

        foreach (var count in counts)
        {
            var ga = IndexSet.CreateDense(count);
            var ix = IndexSet.CreateDense(count);
            AssertSameSet(ga, ix);

            if (count > 0)
            {
                ga.IsDenseSet.Should().BeTrue();
                ix.IsDenseSet.Should().BeTrue();
            }
        }
    }

    public void CreateDense_WithOffset_ProducesIdenticalResults()
    {
        var cases = new (int First, int Count)[]
        {
            (0, 0), (5, 0), (0, 1), (1, 1), (1, 63), (1, 64),
            (63, 2), (64, 1), (64, 64), (64, 65), (100, 50)
        };

        foreach (var (first, count) in cases)
        {
            var ga = IndexSet.CreateDense(first, count);
            var ix = IndexSet.CreateDense(first, count);
            AssertSameSet(ga, ix);
        }
    }

    public void CreateFromUInt32Pattern_ProducesIdenticalResults()
    {
        var patterns = new uint[] { 0, 1, 5, 0xFF, 0xFFFF, uint.MaxValue, 1u << 31 };

        foreach (var pattern in patterns)
        {
            var ga = IndexSet.CreateFromUInt32Pattern(pattern);
            var ix = IndexSet.CreateFromUInt32Pattern(pattern);
            AssertSameSet(ga, ix);
        }
    }

    public void CreateFromUInt64Pattern_ProducesIdenticalResults()
    {
        var patterns = new ulong[]
        {
            0, 1, 5, 0xFF, ulong.MaxValue,
            1UL << 63, (1UL << 63) | 1, 0xDEADBEEFCAFEBABE
        };

        foreach (var pattern in patterns)
        {
            var ga = IndexSet.CreateFromUInt64Pattern(pattern);
            var ix = IndexSet.CreateFromUInt64Pattern(pattern);
            AssertSameSet(ga, ix);
        }
    }

    public void CreateFromUInt128Pattern_ProducesIdenticalResults()
    {
        var patterns = new UInt128[]
        {
            0, 1, 3, 5, UInt128.MaxValue,
            (UInt128)1 << 64, ((UInt128)1 << 127) | 1,
            (UInt128)ulong.MaxValue | ((UInt128)1 << 64)
        };

        foreach (var pattern in patterns)
        {
            var ga = IndexSet.CreateFromUInt128Pattern(pattern);
            var ix = IndexSet.CreateFromUInt128Pattern(pattern);
            AssertSameSet(ga, ix);
        }
    }

    public void EncodeUInt64AsCombinadic_ProducesIdenticalResults()
    {
        for (var digits = 1; digits <= 5; digits++)
        {
            for (var value = 0; value <= 30; value++)
            {
                var ga = IndexSet.EncodeUInt64AsCombinadic((ulong)value, digits);
                var ix = IndexSet.EncodeUInt64AsCombinadic((ulong)value, digits);
                AssertSameSet(ga, ix);
                ga.Count.Should().Be(digits);
                ix.Count.Should().Be(digits);
            }
        }
    }

    #endregion

    #region Properties / Indexer Equivalence

    public void BasicProperties_MatchAcrossRepresentations()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 0 },
            new[] { 63 },
            new[] { 64 },
            new[] { 0, 1 },
            new[] { 0, 1, 2 },
            new[] { 1, 64, 130 },
            new[] { 0, 63, 64, 127, 128 },
            new[] { LargeIndexA, LargeIndexB, VeryLargeSparseIndex }
        };

        foreach (var indices in testCases)
        {
            var ga = GS(indices);
            var ix = IS(indices);
            AssertSameBasicProperties(ga, ix);
        }
    }

    public void Indexer_ReturnsSameValues()
    {
        var testCases = new[]
        {
            new[] { 5 },
            new[] { 0, 1, 2 },
            new[] { 1, 3, 5, 65, 130 },
            new[] { LargeIndexA, LargeIndexB, VeryLargeSparseIndex }
        };

        foreach (var indices in testCases)
        {
            var ga = GS(indices);
            var ix = IS(indices);

            ga.Count.Should().Be(ix.Count);
            for (var i = 0; i < ga.Count; i++)
            {
                ga[i].Should().Be(ix[i], $"Indexer mismatch at position {i}");
            }
        }
    }

    public void IndexRange_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            new[] { 0 },
            new[] { 5, 10 },
            new[] { 1, 64, 130 },
            new[] { LargeIndexA, VeryLargeSparseIndex }
        };

        foreach (var indices in testCases)
        {
            var ga = GS(indices);
            var ix = IS(indices);

            var (gaFirst, gaLast) = ga.IndexRange;
            var (ixFirst, ixLast) = ix.IndexRange;

            gaFirst.Should().Be(ixFirst);
            gaLast.Should().Be(ixLast);
        }
    }

    public void FirstIndexPair_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            new[] { 5, 9 },
            new[] { 10, 30, 64 },
            new[] { 1, 3, 5, 65 },
            new[] { 64, 130 },
            new[] { LargeIndexA, LargeIndexB }
        };

        foreach (var indices in testCases)
        {
            var ga = GS(indices);
            var ix = IS(indices);

            var (ga0, ga1) = ga.FirstIndexPair;
            var (ix0, ix1) = ix.FirstIndexPair;

            ga0.Should().Be(ix0, $"FirstIndexPair[0] mismatch for {string.Join(",", indices)}");
            ga1.Should().Be(ix1, $"FirstIndexPair[1] mismatch for {string.Join(",", indices)}");
        }
    }

    public void FirstIndexTriplet_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            new[] { 5, 12, 15 },
            new[] { 10, 30, 42, 64 },
            new[] { 1, 3, 5, 129 },
            new[] { 1, 3, 5, 65 },
            new[] { 64, 65, 66 },
            new[] { LargeIndexA, LargeIndexB, VeryLargeSparseIndex }
        };

        foreach (var indices in testCases)
        {
            var ga = GS(indices);
            var ix = IS(indices);

            var (ga0, ga1, ga2) = ga.FirstIndexTriplet;
            var (ix0, ix1, ix2) = ix.FirstIndexTriplet;

            ga0.Should().Be(ix0, $"FirstIndexTriplet[0] mismatch");
            ga1.Should().Be(ix1, $"FirstIndexTriplet[1] mismatch");
            ga2.Should().Be(ix2, $"FirstIndexTriplet[2] mismatch");
        }
    }

    #endregion

    #region Membership Equivalence

    public void SetContains_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 0 },
            new[] { 0, 1, 63, 64, 130 },
            new[] { LargeIndexA, LargeIndexB, VeryLargeSparseIndex }
        };

        var queryIndices = new[] { -1, 0, 1, 2, 5, 63, 64, 65, 129, 130, 131, LargeIndexA, LargeIndexB, VeryLargeSparseIndex };

        foreach (var indices in testCases)
        {
            var ga = GS(indices);
            var ix = IS(indices);

            foreach (var query in queryIndices)
            {
                ga.SetContains(query).Should().Be(
                    ix.SetContains(query),
                    $"SetContains({query}) mismatch for set {string.Join(",", indices)}");
            }
        }
    }

    public void SetContainsSingleIndex_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 5 },
            new[] { 5, 6 },
            new[] { 0, 1, 2 },
            new[] { VeryLargeSparseIndex }
        };

        var queries = new[] { 0, 5, 6, VeryLargeSparseIndex };

        foreach (var indices in testCases)
        {
            var ga = GS(indices);
            var ix = IS(indices);

            foreach (var q in queries)
            {
                ga.SetContainsSingleIndex(q).Should().Be(
                    ix.SetContainsSingleIndex(q),
                    $"SetContainsSingleIndex({q}) mismatch");
            }
        }
    }

    public void GetIndexPosition_TryGetIndexPosition_MatchAcrossImplementations()
    {
        var testCases = new[]
        {
            new[] { 1, 3, 65, 130 },
            new[] { 0, 63, 64 },
            new[] { LargeIndexA, LargeIndexB, VeryLargeSparseIndex }
        };

        foreach (var indices in testCases)
        {
            var ga = GS(indices);
            var ix = IS(indices);

            foreach (var idx in indices)
            {
                ga.GetIndexPosition(idx).Should().Be(ix.GetIndexPosition(idx));
                ga.TryGetIndexPosition(idx).Should().Be(ix.TryGetIndexPosition(idx));
            }

            // Test missing indices
            var missingQueries = new[] { -1, 2, 4, 100, indices[^1] + 1 };
            foreach (var q in missingQueries)
            {
                if (!indices.Contains(q))
                {
                    ga.TryGetIndexPosition(q).Should().Be(ix.TryGetIndexPosition(q),
                        $"TryGetIndexPosition({q}) mismatch");
                }
            }
        }
    }

    #endregion

    #region Set Relations Equivalence

    public void SetIsSubsetOf_MatchesAcrossImplementations()
    {
        var pairs = new (int[] A, int[] B)[]
        {
            ([], []),
            ([], [0, 1]),
            ([0], [0, 1, 2]),
            ([0, 1], [0, 1]),
            ([0, 3], [0, 1, 2]),
            ([1, 64], [1, 64, 130]),
            ([LargeIndexA], [LargeIndexA, LargeIndexB]),
            ([0, 1, 2], [0, 1])
        };

        foreach (var (a, b) in pairs)
        {
            var gaA = GS(a);
            var gaB = GS(b);
            var ixA = IS(a);
            var ixB = IS(b);

            gaA.SetIsSubsetOf(gaB).Should().Be(ixA.SetIsSubsetOf(ixB),
                $"SetIsSubsetOf mismatch: {string.Join(",", a)} ⊆ {string.Join(",", b)}");
        }
    }

    public void SetIsSupersetOf_MatchesAcrossImplementations()
    {
        var pairs = new (int[] A, int[] B)[]
        {
            ([], []),
            ([0, 1, 2], []),
            ([0, 1, 2], [0, 1]),
            ([0, 1], [0, 1, 2]),
            ([1, 64, 130], [64]),
            ([LargeIndexA, LargeIndexB], [LargeIndexA])
        };

        foreach (var (a, b) in pairs)
        {
            var gaA = GS(a);
            var gaB = GS(b);
            var ixA = IS(a);
            var ixB = IS(b);

            gaA.SetIsSupersetOf(gaB).Should().Be(ixA.SetIsSupersetOf(ixB),
                $"SetIsSupersetOf mismatch: {string.Join(",", a)} ⊇ {string.Join(",", b)}");
        }
    }

    public void SetContains_Set_MatchesAcrossImplementations()
    {
        var pairs = new (int[] A, int[] B)[]
        {
            ([0, 1, 2, 64], [1, 64]),
            ([0, 1], [0, 1, 2]),
            ([], []),
            ([LargeIndexA, LargeIndexB], [LargeIndexA])
        };

        foreach (var (a, b) in pairs)
        {
            //if (GS(a).SetContains(GS(b)) != IS(a).SetContains(IS(b)))
            //{ 
            //    var t = 1; 
            //}

            GS(a).SetContains(GS(b)).Should().Be(IS(a).SetContains(IS(b)));
        }
    }

    public void SetOverlaps_MatchesAcrossImplementations()
    {
        var pairs = new (int[] A, int[] B)[]
        {
            ([], [0, 1]),
            ([0, 1], [2, 3]),
            ([0, 2], [1, 2]),
            ([1, 64], [64, 130]),
            ([LargeIndexA], [0, LargeIndexA]),
            ([LargeIndexA], [0, 1])
        };

        foreach (var (a, b) in pairs)
        {
            GS(a).SetOverlaps(GS(b)).Should().Be(IS(a).SetOverlaps(IS(b)),
                $"SetOverlaps mismatch: {string.Join(",", a)} ∩ {string.Join(",", b)}");
        }
    }

    public void SetDisjoint_MatchesAcrossImplementations()
    {
        var pairs = new (int[] A, int[] B)[]
        {
            ([0, 1], [2, 3]),
            ([0, 2], [1, 2]),
            ([], [0]),
            ([LargeIndexA], [0, 1])
        };

        foreach (var (a, b) in pairs)
        {
            GS(a).SetDisjoint(GS(b)).Should().Be(IS(a).SetDisjoint(IS(b)));
        }
    }

    #endregion

    #region Set Operations Equivalence

    public void SetIntersect_MatchesAcrossImplementations()
    {
        var pairs = new (int[] A, int[] B)[]
        {
            ([], [0, 1]),
            ([0, 1, 2], [1, 2, 3]),
            ([0, 64, 130], [64, 200]),
            ([0, 1], [2, 3]),
            ([LargeIndexA, LargeIndexB], [LargeIndexB, VeryLargeSparseIndex]),
            ([0, 1, 2, 63, 64, 65], [1, 63, 64, 130])
        };

        foreach (var (a, b) in pairs)
        {
            var gaResult = GS(a).SetIntersect(GS(b));
            var ixResult = IS(a).SetIntersect(IS(b));
            AssertSameSet(gaResult, ixResult);
        }
    }

    public void SetIntersect_SingleIndex_MatchesAcrossImplementations()
    {
        var set = new[] { 0, 2, 64, 130 };
        var queries = new[] { 0, 1, 2, 64, 65, 130 };

        foreach (var q in queries)
        {
            var gaResult = GS(set).SetIntersect(q);
            var ixResult = IS(set).SetIntersect(q);
            AssertSameSet(gaResult, ixResult);
        }
    }

    public void SetUnion_MatchesAcrossImplementations()
    {
        var pairs = new (int[] A, int[] B)[]
        {
            ([], [0, 1]),
            ([0, 1], [2, 3]),
            ([0, 2, 64], [1, 64, 130]),
            ([LargeIndexA], [LargeIndexB, VeryLargeSparseIndex]),
            ([0, 1, 2], [0, 1, 2])
        };

        foreach (var (a, b) in pairs)
        {
            var gaResult = GS(a).SetUnion(GS(b));
            var ixResult = IS(a).SetUnion(IS(b));
            AssertSameSet(gaResult, ixResult);
        }
    }

    public void SetUnion_SingleIndex_MatchesAcrossImplementations()
    {
        var set = new[] { 0, 5, 64 };
        var queries = new[] { 0, 1, 5, 64, 65, 130 };

        foreach (var q in queries)
        {
            var gaResult = GS(set).SetUnion(q);
            var ixResult = IS(set).SetUnion(q);
            AssertSameSet(gaResult, ixResult);
        }
    }

    public void SetMerge_MatchesAcrossImplementations()
    {
        var pairs = new (int[] A, int[] B)[]
        {
            ([], [0, 1]),
            ([0, 1, 2], [1, 2, 3]),
            ([0, 64], [64, 130]),
            ([LargeIndexA, LargeIndexB], [0, LargeIndexB]),
            ([0, 1], [0, 1])
        };

        foreach (var (a, b) in pairs)
        {
            var gaResult = GS(a).SetMerge(GS(b));
            var ixResult = IS(a).SetMerge(IS(b));
            AssertSameSet(gaResult, ixResult);
        }
    }

    public void SetMerge_SingleIndex_MatchesAcrossImplementations()
    {
        var set = new[] { 0, 2, 64 };
        var queries = new[] { 0, 1, 2, 64, 65, 130 };

        foreach (var q in queries)
        {
            var gaResult = GS(set).SetMerge(q);
            var ixResult = IS(set).SetMerge(q);
            AssertSameSet(gaResult, ixResult);
        }
    }

    public void SetDifference_MatchesAcrossImplementations()
    {
        var pairs = new (int[] A, int[] B)[]
        {
            ([0, 1, 2, 3], [1, 3]),
            ([0, 64, 130], [64]),
            ([0, 1], [2, 3]),
            ([], [0]),
            ([LargeIndexA, LargeIndexB, VeryLargeSparseIndex], [LargeIndexB]),
            ([0, 1, 2], [0, 1, 2])
        };

        foreach (var (a, b) in pairs)
        {
            var gaResult = GS(a).SetDifference(GS(b));
            var ixResult = IS(a).SetDifference(IS(b));
            AssertSameSet(gaResult, ixResult);
        }
    }

    public void SetDifference_SingleIndex_MatchesAcrossImplementations()
    {
        var set = new[] { 0, 2, 64, 130 };
        var queries = new[] { 0, 1, 2, 64, 65, 130 };

        foreach (var q in queries)
        {
            var gaResult = GS(set).SetDifference(q);
            var ixResult = IS(set).SetDifference(q);
            AssertSameSet(gaResult, ixResult);
        }
    }

    public void SetComplement_NoArg_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 0 },
            new[] { 0, 2 },
            new[] { 1, 3 },
            new[] { 0, 1, 2 },
            new[] { 0, 2, 5 },
            new[] { 63 },
            new[] { 0, 63 }
        };

        foreach (var indices in testCases)
        {
            var gaResult = GS(indices).SetComplement();
            var ixResult = IS(indices).SetComplement();
            AssertSameSet(gaResult, ixResult);
        }
    }

    public void SetComplement_WithMaxIndex_MatchesAcrossImplementations()
    {
        var cases = new (int[] Set, int MaxIndex)[]
        {
            ([], 0),
            ([], 5),
            ([0], 5),
            ([0, 2], 5),
            ([0, 2], 64),
            ([0, 1, 2], 10),
            ([5], 10)
        };

        foreach (var (set, maxIndex) in cases)
        {
            var gaResult = GS(set).SetComplement(maxIndex);
            var ixResult = IS(set).SetComplement(maxIndex);
            AssertSameSet(gaResult, ixResult);
        }
    }

    #endregion

    #region Insert / Remove Equivalence

    public void Insert_MatchesAcrossImplementations()
    {
        var cases = new (int[] Set, int Index)[]
        {
            ([], 0),
            ([0], 1),
            ([0], 64),
            ([64], 63),
            ([0, 64], 130),
            ([LargeIndexA], 0),
            ([0], LargeIndexB)
        };

        foreach (var (set, index) in cases)
        {
            var gaResult = GS(set).Insert(index);
            var ixResult = IS(set).Insert(index);
            AssertSameSet(gaResult, ixResult);
        }
    }

    public void TryInsert_MatchesAcrossImplementations()
    {
        var cases = new (int[] Set, int Index)[]
        {
            ([], 0),
            ([0], 0),  // duplicate
            ([0], 1),
            ([0], 64),
            ([64], 63),
            ([LargeIndexA], LargeIndexA),  // duplicate
            ([LargeIndexA], 0)
        };

        foreach (var (set, index) in cases)
        {
            var gaResult = GS(set).TryInsert(index);
            var ixResult = IS(set).TryInsert(index);
            AssertSameSet(gaResult, ixResult);
        }
    }

    public void Remove_MatchesAcrossImplementations()
    {
        var cases = new (int[] Set, int Index)[]
        {
            ([0], 0),
            ([0, 1, 2], 1),
            ([0, 64], 64),
            ([63, 64, 65], 64),
            ([LargeIndexA, LargeIndexB], LargeIndexA)
        };

        foreach (var (set, index) in cases)
        {
            var gaResult = GS(set).Remove(index);
            var ixResult = IS(set).Remove(index);
            AssertSameSet(gaResult, ixResult);
        }
    }

    public void TryRemove_MatchesAcrossImplementations()
    {
        var cases = new (int[] Set, int Index)[]
        {
            ([0], 0),
            ([0], 1),   // not present
            ([], 0),  // empty
            ([0, 64], 64),
            ([LargeIndexA], LargeIndexA),
            ([LargeIndexA], 0)  // not present
        };

        foreach (var (set, index) in cases)
        {
            var gaResult = GS(set).TryRemove(index);
            var ixResult = IS(set).TryRemove(index);
            AssertSameSet(gaResult, ixResult);
        }
    }

    #endregion

    #region Shift Equivalence

    public void ShiftIndices_MatchesAcrossImplementations()
    {
        var cases = new (int[] Set, int Offset)[]
        {
            ([], 5),
            ([], -5),
            ([0, 64], 0),
            ([0, 64], 1),
            ([1, 65], -1),
            ([5, 10, 64], 3),
            ([64, 130], -64),
            ([LargeIndexA, LargeIndexB], 100),
            ([LargeIndexA, LargeIndexB], -100)
        };

        foreach (var (set, offset) in cases)
        {
            var gaResult = GS(set).ShiftIndices(offset);
            var ixResult = IS(set).ShiftIndices(offset);
            AssertSameSet(gaResult, ixResult);
        }
    }

    #endregion

    #region Map Equivalence

    public void MapIndicesByValue_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 0 },
            new[] { 1, 2, 4 },
            new[] { 0, 1, 2, 3 },
            new[] { 5, 10, 64 }
        };

        Func<int, int> map = i => i * 10;

        foreach (var indices in testCases)
        {
            var gaResult = GS(indices).MapIndicesByValue(map);
            var ixResult = IS(indices).MapIndicesByValue(map);
            AssertSameSet(gaResult, ixResult);
        }
    }

    public void MapIndicesByValue_CollisionCase_MatchesAcrossImplementations()
    {
        var set = new[] { 0, 1, 2, 3 };
        Func<int, int> map = i => i / 2; // 0,0,1,1 -> {0, 1}

        var gaResult = GS(set).MapIndicesByValue(map);
        var ixResult = IS(set).MapIndicesByValue(map);
        AssertSameSet(gaResult, ixResult);
    }

    public void MapIndicesByOrderValue_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 5 },
            new[] { 5, 7 },
            new[] { 1, 3, 65, 130 }
        };

        Func<int, int, int> map = (order, index) => order * 100 + index;

        foreach (var indices in testCases)
        {
            var gaResult = GS(indices).MapIndicesByOrderValue(map);
            var ixResult = IS(indices).MapIndicesByOrderValue(map);
            AssertSameSet(gaResult, ixResult);
        }
    }

    #endregion

    #region Subsets / Enumeration Equivalence

    public void GetIndices_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 0 },
            new[] { 1, 3, 5, 65 },
            new[] { 0, 63, 64, 127, 128 },
            new[] { LargeIndexA, LargeIndexB, VeryLargeSparseIndex }
        };

        foreach (var indices in testCases)
        {
            var gaIndices = GS(indices).GetIndices().ToArray();
            var ixIndices = IS(indices).GetIndices().ToArray();
            gaIndices.Should().Equal(ixIndices);
        }
    }

    public void GetReversedIndices_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            new[] { 1, 3, 5, 65 },
            new[] { 0, 63, 64 },
            new[] { LargeIndexA, LargeIndexB }
        };

        foreach (var indices in testCases)
        {
            var gaReversed = GS(indices).GetReversedIndices().ToArray();
            var ixReversed = IS(indices).GetReversedIndices().ToArray();
            gaReversed.Should().Equal(ixReversed);
        }
    }

    public void GetUnitSubsets_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 5 },
            new[] { 0, 64, 130 },
            new[] { LargeIndexA, LargeIndexB }
        };

        foreach (var indices in testCases)
        {
            var gaUnits = GS(indices).GetUnitSubsets().Select(s => s.GetIndices().ToArray()).ToArray();
            var ixUnits = IS(indices).GetUnitSubsets().Select(s => s.GetIndices().ToArray()).ToArray();

            gaUnits.Length.Should().Be(ixUnits.Length);
            for (var i = 0; i < gaUnits.Length; i++)
                gaUnits[i].Should().Equal(ixUnits[i]);
        }
    }

    public void GetSubsets_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 0 },
            new[] { 0, 2 },
            new[] { 0, 1, 2 },
            new[] { 1, 64 },
            new[] { 0, 1, 64 }
        };

        foreach (var indices in testCases)
        {
            var gaSubsets = GS(indices).GetSubsets()
                .Select(s => string.Join(",", s.GetIndices()))
                .OrderBy(x => x, StringComparer.Ordinal)
                .ToArray();

            var ixSubsets = IS(indices).GetSubsets()
                .Select(s => string.Join(",", s.GetIndices()))
                .OrderBy(x => x, StringComparer.Ordinal)
                .ToArray();

            gaSubsets.Should().Equal(ixSubsets,
                $"GetSubsets mismatch for {string.Join(",", indices)}");
        }
    }

    public void GetSubsetsOfSize_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            new[] { 0, 1, 2, 3 },
            new[] { 1, 64, 130 },
            new[] { 0, 1, 64, 128 }
        };

        foreach (var indices in testCases)
        {
            var n = indices.Length;
            for (var size = 0; size <= n + 1; size++)
            {
                var gaSubsets = GS(indices).GetSubsetsOfSize(size)
                    .Select(s => string.Join(",", s.GetIndices()))
                    .OrderBy(x => x, StringComparer.Ordinal)
                    .ToArray();

                var ixSubsets = IS(indices).GetSubsetsOfSize(size)
                    .Select(s => string.Join(",", s.GetIndices()))
                    .OrderBy(x => x, StringComparer.Ordinal)
                    .ToArray();

                gaSubsets.Should().Equal(ixSubsets,
                    $"GetSubsetsOfSize({size}) mismatch for {string.Join(",", indices)}");
            }
        }
    }

    public void GetSubsetsOfSizeInRange_MaxOnly_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            new[] { 0, 2, 5 },
            new[] { 1, 64, 130 }
        };

        foreach (var indices in testCases)
        {
            var n = indices.Length;
            for (var maxSize = 0; maxSize <= n + 1; maxSize++)
            {
                var gaSubsets = GS(indices).GetSubsetsOfSizeInRange(maxSize)
                    .Select(s => string.Join(",", s.GetIndices()))
                    .OrderBy(x => x, StringComparer.Ordinal)
                    .ToArray();

                var ixSubsets = IS(indices).GetSubsetsOfSizeInRange(maxSize)
                    .Select(s => string.Join(",", s.GetIndices()))
                    .OrderBy(x => x, StringComparer.Ordinal)
                    .ToArray();

                gaSubsets.Should().Equal(ixSubsets,
                    $"GetSubsetsOfSizeInRange({maxSize}) mismatch for {string.Join(",", indices)}");
            }
        }
    }

    public void GetSubsetsOfSizeInRange_MinMax_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            new[] { 0, 2, 5 },
            new[] { 1, 64, 130 }
        };

        foreach (var indices in testCases)
        {
            var n = indices.Length;
            for (var minSize = 0; minSize <= n; minSize++)
            {
                for (var maxSize = minSize; maxSize <= n; maxSize++)
                {
                    var gaSubsets = GS(indices).GetSubsetsOfSizeInRange(minSize, maxSize)
                        .Select(s => string.Join(",", s.GetIndices()))
                        .OrderBy(x => x, StringComparer.Ordinal)
                        .ToArray();

                    var ixSubsets = IS(indices).GetSubsetsOfSizeInRange(minSize, maxSize)
                        .Select(s => string.Join(",", s.GetIndices()))
                        .OrderBy(x => x, StringComparer.Ordinal)
                        .ToArray();

                    gaSubsets.Should().Equal(ixSubsets,
                        $"GetSubsetsOfSizeInRange({minSize},{maxSize}) mismatch");
                }
            }
        }
    }

    public void GetSubset_ExtractsSameResults()
    {
        var testCases = new[]
        {
            new[] { 1, 3, 5, 65 },
            new[] { 0, 64, 130, 200 },
            new[] { LargeIndexA, LargeIndexB, VeryLargeSparseIndex }
        };

        foreach (var indices in testCases)
        {
            var n = indices.Length;
            for (var start = 0; start < n; start++)
            {
                for (var count = 0; count <= n - start; count++)
                {
                    var gaResult = GS(indices).GetSubset(start, count);
                    var ixResult = IS(indices).GetSubset(start, count);
                    AssertSameSet(gaResult, ixResult);
                }
            }
        }
    }

    #endregion

    #region Swaps / Signs Equivalence

    public void SetCountSwaps_MatchesAcrossImplementations()
    {
        var pairs = new (int[] A, int[] B)[]
        {
            ([], [0]),
            ([0], [1]),
            ([1], [0]),
            ([0, 1], [2, 3]),
            ([2, 3], [0, 1]),
            ([1, 3], [0, 2]),
            ([63], [64]),
            ([1], [0, 64]),
            ([64], [0]),
            ([64, 130], [0, 65]),
            ([LargeIndexA, LargeIndexB], [0, LargeIndexA + 1]),
            ([LargeIndexB], [LargeIndexA, LargeIndexB, VeryLargeSparseIndex])
        };

        foreach (var (a, b) in pairs)
        {
            var gaSwaps = GS(a).SetCountSwaps(GS(b));
            var ixSwaps = IS(a).SetCountSwaps(IS(b));

            gaSwaps.Should().Be(ixSwaps,
                $"SetCountSwaps mismatch: {string.Join(",", a)} vs {string.Join(",", b)}");

            // Also verify against brute force
            var expected = ExpectedSwaps(a, b);
            gaSwaps.Should().Be(expected, $"IndexSet swaps don't match oracle");
            ixSwaps.Should().Be(expected, $"IndexSet swaps don't match oracle");
        }
    }

    public void SetCountSwaps_SingleIndex_MatchesAcrossImplementations()
    {
        var cases = new (int[] Set, int Index)[]
        {
            ([0], 1),
            ([1], 0),
            ([0, 2, 5], 3),
            ([0, 64], 32),
            ([64, 130], 0)
        };

        foreach (var (set, index) in cases)
        {
            var gaSwaps = GS(set).SetCountSwaps(index);
            var ixSwaps = IS(set).SetCountSwaps(index);
            gaSwaps.Should().Be(ixSwaps,
                $"SetCountSwaps({index}) mismatch for {string.Join(",", set)}");
        }
    }

    public void SetCountSwapsWithSelf_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 0 },
            new[] { 0, 1 },
            new[] { 0, 1, 2 },
            new[] { 0, 1, 2, 3 },
            new[] { 0, 1, 2, 64, 65 },
            new[] { LargeIndexA, LargeIndexB, VeryLargeSparseIndex }
        };

        foreach (var indices in testCases)
        {
            var gaSwaps = GS(indices).SetCountSwapsWithSelf();
            var ixSwaps = IS(indices).SetCountSwapsWithSelf();
            gaSwaps.Should().Be(ixSwaps,
                $"SetCountSwapsWithSelf mismatch for {string.Join(",", indices)}");
        }
    }

    public void SetMergeCountSwaps_MatchesAcrossImplementations()
    {
        var pairs = new (int[] A, int[] B)[]
        {
            ([0, 2], [1]),
            ([1, 64], [0, 65]),
            ([0, 1], [2, 3]),
            ([LargeIndexA], [0, LargeIndexB])
        };

        foreach (var (a, b) in pairs)
        {
            var (gaSwaps, gaMerged) = GS(a).SetMergeCountSwaps(GS(b));
            var (ixSwaps, ixMerged) = IS(a).SetMergeCountSwaps(IS(b));

            gaSwaps.Should().Be(ixSwaps, $"MergeCountSwaps swap count mismatch");
            AssertSameSet(gaMerged, ixMerged);
        }
    }

    public void SetMergeCountSwapsTrackCommon_MatchesAcrossImplementations()
    {
        var pairs = new (int[] A, int[] B)[]
        {
            ([0, 2], [2, 3]),
            ([1, 64], [0, 65]),
            ([0, 1, 64], [1, 64, 130]),
            ([LargeIndexA, LargeIndexB], [0, LargeIndexB])
        };

        foreach (var (a, b) in pairs)
        {
            var (gaSwaps, gaMerged, gaCommon) = GS(a).SetMergeCountSwapsTrackCommon(GS(b));
            var (ixSwaps, ixMerged, ixCommon) = IS(a).SetMergeCountSwapsTrackCommon(IS(b));

            gaSwaps.Should().Be(ixSwaps);
            AssertSameSet(gaMerged, ixMerged);
            AssertSameSet(gaCommon, ixCommon);
        }
    }

    public void EGpSign_MatchesBetweenImplementations()
    {
        var pairs = new (int[] A, int[] B)[]
        {
            ([0], [1]),
            ([1], [0]),
            ([0, 1], [2, 3]),
            ([2, 3], [0, 1]),
            ([1, 3], [0, 2]),
            ([0, 1], [1, 2]),
            ([64], [0]),
            ([LargeIndexA], [0, LargeIndexA + 1])
        };

        foreach (var (a, b) in pairs)
        {
            var gaSign = GS(a).EGpSign(GS(b));
            var (ixSwapCount, _) = IS(a).SetMergeCountSwaps(IS(b));
            var expectedSign = (ixSwapCount & 1) == 0
                ? IntegerSign.Positive
                : IntegerSign.Negative;

            gaSign.Should().Be(expectedSign,
                $"EGpSign mismatch for {string.Join(",", a)} * {string.Join(",", b)}");
        }
    }

    #endregion

    #region Split Equivalence

    public void SplitByFirstIndex_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            new[] { 5 },
            new[] { 1, 3, 65 },
            new[] { 0, 64, 130 },
            new[] { LargeIndexA, LargeIndexB, VeryLargeSparseIndex }
        };

        foreach (var indices in testCases)
        {
            var (gaUnit, gaRest) = GS(indices).SplitByFirstIndex();
            var (ixUnit, ixRest) = IS(indices).SplitByFirstIndex();

            AssertSameSet(gaUnit, ixUnit);
            AssertSameSet(gaRest, ixRest);
        }
    }

    public void SplitByLastIndex_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            new[] { 5 },
            new[] { 1, 3, 65 },
            new[] { 0, 64, 130 },
            new[] { LargeIndexA, LargeIndexB, VeryLargeSparseIndex }
        };

        foreach (var indices in testCases)
        {
            var (gaUnit, gaRest) = GS(indices).SplitByLastIndex();
            var (ixUnit, ixRest) = IS(indices).SplitByLastIndex();

            AssertSameSet(gaUnit, ixUnit);
            AssertSameSet(gaRest, ixRest);
        }
    }

    #endregion

    #region Traversal Equivalence

    public void GetNext_MatchesAcrossImplementations()
    {
        // UInt64 range
        for (ulong i = 0; i < 10; i++)
        {
            var ga = IndexSet.CreateFromUInt64Pattern(i);
            var ix = IndexSet.CreateFromUInt64Pattern(i);

            var gaNext = ga.GetNext();
            var ixNext = ix.GetNext();
            AssertSameSet(gaNext, ixNext);
        }

        // Overflow from full 64-bit
        var gaFull = IndexSet.CreateFromUInt64Pattern(ulong.MaxValue);
        var ixFull = IndexSet.CreateFromUInt64Pattern(ulong.MaxValue);
        AssertSameSet(gaFull.GetNext(), ixFull.GetNext());

        // Blocks-based sets
        var blockCases = new[]
        {
            new[] { 64 },
            new[] { 0, 64 },
            new[] { 1, 64 },
            new[] { 63, 64 },
            new[] { LargeIndexA }
        };

        foreach (var indices in blockCases)
        {
            var gaNext = GS(indices).GetNext();
            var ixNext = IS(indices).GetNext();
            AssertSameSet(gaNext, ixNext);
        }
    }

    public void GetPrev_MatchesAcrossImplementations()
    {
        // UInt64 range
        for (ulong i = 1; i < 10; i++)
        {
            var ga = IndexSet.CreateFromUInt64Pattern(i);
            var ix = IndexSet.CreateFromUInt64Pattern(i);

            var gaPrev = ga.GetPrev();
            var ixPrev = ix.GetPrev();
            AssertSameSet(gaPrev, ixPrev);
        }

        // Boundary: S(0).GetPrev() -> Empty
        var gaOne = IndexSet.CreateFromUInt64Pattern(1);
        var ixOne = IndexSet.CreateFromUInt64Pattern(1);
        AssertSameSet(gaOne.GetPrev(), ixOne.GetPrev());

        // Blocks-based
        var blockCases = new[]
        {
            new[] { 64 },
            new[] { 0, 64 },
            new[] { 1, 64 },
            new[] { LargeIndexA }
        };

        foreach (var indices in blockCases)
        {
            var gaPrev = GS(indices).GetPrev();
            var ixPrev = IS(indices).GetPrev();
            AssertSameSet(gaPrev, ixPrev);
        }
    }

    public void GetNextSameSize_MatchesAcrossImplementations()
    {
        // Small UInt64 cases
        var smallCases = new[]
        {
            new[] { 0 },
            new[] { 1 },
            new[] { 5 },
            new[] { 0, 1 },
            new[] { 0, 2 },
            new[] { 1, 2 },
            new[] { 0, 1, 2 },
            new[] { 1, 3, 5 },
            new[] { 62, 63 },
            new[] { 63 }
        };

        foreach (var indices in smallCases)
        {
            var gaNext = GS(indices).GetNextSameSize();
            var ixNext = IS(indices).GetNextSameSize();
            AssertSameSet(gaNext, ixNext);
        }

        // Boundary: crossing from UInt64 to array
        var ga63 = IndexSet.Unit(63);
        var ix63 = IndexSet.Unit(63);
        AssertSameSet(ga63.GetNextSameSize(), ix63.GetNextSameSize());

        var ga6263 = GS(62, 63);
        var ix6263 = IS(62, 63);
        AssertSameSet(ga6263.GetNextSameSize(), ix6263.GetNextSameSize());

        // Array-based cases
        var arrayCases = new[]
        {
            new[] { 64 },
            new[] { 64, 65 },
            new[] { 0, 64 },
            new[] { 64, 65, 66 },
            new[] { 999, 1000 },
            new[] { LargeIndexA, LargeIndexB }
        };

        foreach (var indices in arrayCases)
        {
            var gaNext = GS(indices).GetNextSameSize();
            var ixNext = IS(indices).GetNextSameSize();
            AssertSameSet(gaNext, ixNext);
        }
    }

    public void GetPrevSameSize_MatchesAcrossImplementations()
    {
        var cases = new[]
        {
            new[] { 1 },
            new[] { 5 },
            new[] { 0, 2 },
            new[] { 1, 2 },
            new[] { 0, 1, 3 },
            new[] { 1, 3, 5 },
            new[] { 64 },
            new[] { 64, 66 },
            new[] { 1, 64 },
            new[] { 0, 1, 64 }
        };

        foreach (var indices in cases)
        {
            var gaPrev = GS(indices).GetPrevSameSize();
            var ixPrev = IS(indices).GetPrevSameSize();
            AssertSameSet(gaPrev, ixPrev);
        }
    }

    public void GetNextSameSize_FullColexTraversal_MatchesAcrossImplementations()
    {
        // Verify full traversal of all 2-combinations up to element 6
        const int maxElement = 6;
        const int size = 2;

        // Generate all expected combinations in colex order
        var allCombinations = new List<int[]>();
        for (var b = 1; b <= maxElement; b++)
            for (var a = 0; a < b; a++)
                allCombinations.Add([a, b]);

        // Sort colexicographically
        allCombinations.Sort((x, y) =>
        {
            for (var i = x.Length - 1; i >= 0; i--)
            {
                if (x[i] != y[i]) return x[i].CompareTo(y[i]);
            }
            return 0;
        });

        for (var i = 0; i < allCombinations.Count - 1; i++)
        {
            var gaCurrent = GS(allCombinations[i]);
            var ixCurrent = IS(allCombinations[i]);

            var gaNext = gaCurrent.GetNextSameSize();
            var ixNext = ixCurrent.GetNextSameSize();

            AssertSameSet(gaNext, ixNext);
            gaNext.GetIndices().Should().Equal(allCombinations[i + 1]);
        }
    }

    #endregion

    #region Numeric Conversions Equivalence

    public void ToInt32_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 0 },
            new[] { 0, 1 },
            new[] { 30 },
            new[] { 0, 5, 10, 20, 30 }
        };

        foreach (var indices in testCases)
        {
            GS(indices).ToInt32().Should().Be(IS(indices).ToInt32());
        }
    }

    public void ToUInt32_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 0, 1 },
            new[] { 31 },
            new[] { 0, 15, 31 }
        };

        foreach (var indices in testCases)
        {
            GS(indices).ToUInt32().Should().Be(IS(indices).ToUInt32());
        }
    }

    public void ToInt64_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 0, 1 },
            new[] { 62 },
            new[] { 0, 32, 62 }
        };

        foreach (var indices in testCases)
        {
            GS(indices).ToInt64().Should().Be(IS(indices).ToInt64());
        }
    }

    public void ToUInt64_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 0, 1 },
            new[] { 63 },
            new[] { 0, 32, 63 }
        };

        foreach (var indices in testCases)
        {
            GS(indices).ToUInt64().Should().Be(IS(indices).ToUInt64());
        }
    }

    public void ToUInt128_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 0, 1 },
            new[] { 63 },
            new[] { 64 },
            new[] { 0, 64 },
            new[] { 127 },
            new[] { 0, 64, 127 }
        };

        foreach (var indices in testCases)
        {
            GS(indices).ToUInt128().Should().Be(IS(indices).ToUInt128());
        }
    }

    public void TryGetUInt64_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 0 },
            new[] { 5, 10, 63 },
            new[] { 64 },
            new[] { LargeIndexA }
        };

        foreach (var indices in testCases)
        {
            var (gaFound, gaPattern) = GS(indices).TryGetUInt64();
            var (ixFound, ixPattern) = IS(indices).TryGetUInt64();

            gaFound.Should().Be(ixFound);
            gaPattern.Should().Be(ixPattern);
        }
    }

    public void DecodeCombinadic_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 5 },
            new[] { 0, 1 },
            new[] { 0, 2, 5 },
            new[] { 1, 3, 6 }
        };

        foreach (var indices in testCases)
        {
            GS(indices).DecodeCombinadicToUInt64().Should().Be(IS(indices).DecodeCombinadicToUInt64());
            GS(indices).DecodeCombinadicToInt32().Should().Be(IS(indices).DecodeCombinadicToInt32());
        }
    }

    public void Combinadic_RoundTrip_MatchesAcrossImplementations()
    {
        for (var digits = 1; digits <= 4; digits++)
        {
            for (var value = 0; value <= 20; value++)
            {
                var ga = IndexSet.EncodeUInt64AsCombinadic((ulong)value, digits);
                var ix = IndexSet.EncodeUInt64AsCombinadic((ulong)value, digits);

                ga.DecodeCombinadicToUInt64().Should().Be((ulong)value);
                ix.DecodeCombinadicToUInt64().Should().Be((ulong)value);
                ga.DecodeCombinadicToUInt64().Should().Be(ix.DecodeCombinadicToUInt64());
            }
        }
    }

    #endregion

    #region Equality / Comparison Equivalence

    public void Equals_MatchesAcrossImplementations()
    {
        var pairs = new (int[] A, int[] B, bool ExpectedEqual)[]
        {
            ([], [], true),
            ([0], [0], true),
            ([0], [1], false),
            ([0, 1], [0, 1], true),
            ([0, 64], [0, 64], true),
            ([0, 64], [0, 65], false),
            ([LargeIndexA], [LargeIndexA], true),
            ([LargeIndexA], [LargeIndexB], false)
        };

        foreach (var (a, b, expected) in pairs)
        {
            var gaEqual = GS(a).Equals(GS(b));
            var ixEqual = IS(a).Equals(IS(b));

            gaEqual.Should().Be(expected);
            ixEqual.Should().Be(expected);
            gaEqual.Should().Be(ixEqual);
        }
    }

    public void CompareTo_OrderingMatchesAcrossImplementations()
    {
        var values = new[]
        {
            Array.Empty<int>(),
            new[] { 0 },
            new[] { 1 },
            new[] { 0, 1 },
            new[] { 63 },
            new[] { 64 },
            new[] { 65 },
            new[] { 0, 64 },
            new[] { 1, 64 }
        };

        for (var i = 0; i < values.Length; i++)
        {
            for (var j = 0; j < values.Length; j++)
            {
                var gaSign = Math.Sign(GS(values[i]).CompareTo(GS(values[j])));
                var ixSign = Math.Sign(IS(values[i]).CompareTo(IS(values[j])));

                gaSign.Should().Be(ixSign,
                    $"CompareTo mismatch: {string.Join(",", values[i])} vs {string.Join(",", values[j])}");
            }
        }
    }

    public void GetHashCode_ConsistentForEqualSets()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 0 },
            new[] { 0, 1, 2 },
            new[] { 64, 130 }
        };

        foreach (var indices in testCases)
        {
            var ga1 = GS(indices);
            var ga2 = GS(indices);
            var ix1 = IS(indices);
            var ix2 = IS(indices);

            ga1.GetHashCode().Should().Be(ga2.GetHashCode());
            ix1.GetHashCode().Should().Be(ix2.GetHashCode());
        }
    }

    #endregion

    #region Operators Equivalence

    public void BitwiseOperators_MatchAcrossImplementations()
    {
        var pairs = new (int[] A, int[] B)[]
        {
            ([0, 1, 2], [1, 2, 3]),
            ([0, 64], [64, 130]),
            ([0, 1], [2, 3]),
            ([], [0, 1])
        };

        foreach (var (a, b) in pairs)
        {
            // AND
            AssertSameSet(GS(a) & GS(b), IS(a) & IS(b));
            // OR
            AssertSameSet(GS(a) | GS(b), IS(a) | IS(b));
            // XOR
            AssertSameSet(GS(a) ^ GS(b), IS(a) ^ IS(b));
            // Difference
            AssertSameSet(GS(a) - GS(b), IS(a) - IS(b));
        }
    }

    public void ShiftOperators_MatchAcrossImplementations()
    {
        var cases = new (int[] Set, int Shift)[]
        {
            ([10, 11, 21], 1),
            ([1, 2, 3], 1),
            ([2, 64], 2),
            ([5, 10], -3)
        };

        foreach (var (set, shift) in cases)
        {
            AssertSameSet(GS(set) << shift, IS(set) << shift);
            AssertSameSet(GS(set) >> shift, IS(set) >> shift);
        }
    }

    public void ComparisonOperators_MatchAcrossImplementations()
    {
        var pairs = new (int[] A, int[] B)[]
        {
            ([], [0]),
            ([0], [0]),
            ([0], [1]),
            ([1], [0]),
            ([63], [64]),
            ([0, 64], [1, 64])
        };

        foreach (var (a, b) in pairs)
        {
            var gaA = GS(a);
            var gaB = GS(b);
            var ixA = IS(a);
            var ixB = IS(b);

            (gaA == gaB).Should().Be(ixA == ixB);
            (gaA != gaB).Should().Be(ixA != ixB);
            (gaA > gaB).Should().Be(ixA > ixB);
            (gaA < gaB).Should().Be(ixA < ixB);
            (gaA >= gaB).Should().Be(ixA >= ixB);
            (gaA <= gaB).Should().Be(ixA <= ixB);
        }
    }

    #endregion

    #region ToString Equivalence

    public void ToString_ProducesSameContent()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 0 },
            new[] { 0, 2 },
            new[] { 64 },
            new[] { LargeIndexA, LargeIndexB }
        };

        foreach (var indices in testCases)
        {
            var gaStr = GS(indices).ToString();
            var ixStr = IS(indices).ToString();

            // Extract just the index content (between < and >)
            var gaContent = gaStr.Substring(gaStr.IndexOf('<') + 1, gaStr.LastIndexOf('>') - gaStr.IndexOf('<') - 1);
            var ixContent = ixStr.Substring(ixStr.IndexOf('<') + 1, ixStr.LastIndexOf('>') - ixStr.IndexOf('<') - 1);

            gaContent.Should().Be(ixContent, $"ToString content mismatch for {string.Join(",", indices)}");
        }
    }

    #endregion

    #region IsValid Equivalence

    public void IsValid_MatchesAcrossImplementations()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 0 },
            new[] { 0, 1, 2 },
            new[] { 63, 64, 65 },
            new[] { LargeIndexA, LargeIndexB, VeryLargeSparseIndex }
        };

        foreach (var indices in testCases)
        {
            GS(indices).IsValid().Should().BeTrue();
            IS(indices).IsValid().Should().BeTrue();
        }
    }

    #endregion

    #region AsSpan Equivalence

    public void AsSpan_ReturnsSameContent()
    {
        var testCases = new[]
        {
            Array.Empty<int>(),
            new[] { 0, 1, 2 },
            new[] { 1, 64, 130 },
            new[] { LargeIndexA, LargeIndexB }
        };

        foreach (var indices in testCases)
        {
            var gaSpan = GS(indices).AsSpan().ToArray();
            var ixSpan = IS(indices).AsSpan().ToArray();
            gaSpan.Should().Equal(ixSpan);
        }
    }

    #endregion

    #region Large Scale Equivalence

    public void LargeDenseSet_ProducesIdenticalResults()
    {
        var count = 1000;
        var ga = IndexSet.CreateDense(count);
        var ix = IndexSet.CreateDense(count);

        AssertSameBasicProperties(ga, ix);
        ga.Count.Should().Be(count);
        ix.Count.Should().Be(count);
        ga.FirstIndex.Should().Be(0);
        ix.FirstIndex.Should().Be(0);
        ga.LastIndex.Should().Be(count - 1);
        ix.LastIndex.Should().Be(count - 1);
        ga.IsDenseSet.Should().BeTrue();
        ix.IsDenseSet.Should().BeTrue();
    }

    public void LargeSparseSet_ProducesIdenticalResults()
    {
        var indices = new[] { LargeIndexA, LargeIndexB, VeryLargeSparseIndex };
        var ga = GS(indices);
        var ix = IS(indices);

        AssertSameSet(ga, ix);
        ga.IsSparseSet.Should().BeTrue();
        ix.IsSparseSet.Should().BeTrue();
    }

    public void LargeSetOperations_MatchAcrossImplementations()
    {
        var a = new[] { LargeIndexA, LargeIndexB, VeryLargeSparseIndex };
        var b = new[] { 0, 1, LargeIndexB };

        // Intersect
        AssertSameSet(GS(a).SetIntersect(GS(b)), IS(a).SetIntersect(IS(b)));
        // Union
        AssertSameSet(GS(a).SetUnion(GS(b)), IS(a).SetUnion(IS(b)));
        // Merge (XOR)
        AssertSameSet(GS(a).SetMerge(GS(b)), IS(a).SetMerge(IS(b)));
        // Difference
        AssertSameSet(GS(a).SetDifference(GS(b)), IS(a).SetDifference(IS(b)));
    }

    #endregion

    #region Edge Cases

    public void EmptySet_AllOperations_MatchAcrossImplementations()
    {
        var gaEmpty = IndexSet.EmptySet;
        var ixEmpty = IndexSet.EmptySet;
        var gaNonEmpty = GS(0, 1, 2);
        var ixNonEmpty = IS(0, 1, 2);

        // Set operations with empty
        AssertSameSet(gaEmpty.SetIntersect(gaNonEmpty), ixEmpty.SetIntersect(ixNonEmpty));
        AssertSameSet(gaEmpty.SetUnion(gaNonEmpty), ixEmpty.SetUnion(ixNonEmpty));
        AssertSameSet(gaEmpty.SetMerge(gaNonEmpty), ixEmpty.SetMerge(ixNonEmpty));
        AssertSameSet(gaEmpty.SetDifference(gaNonEmpty), ixEmpty.SetDifference(ixNonEmpty));
        AssertSameSet(gaNonEmpty.SetDifference(gaEmpty), ixNonEmpty.SetDifference(ixEmpty));

        // Relations with empty
        gaEmpty.SetIsSubsetOf(gaNonEmpty).Should().Be(ixEmpty.SetIsSubsetOf(ixNonEmpty));
        gaNonEmpty.SetIsSupersetOf(gaEmpty).Should().Be(ixNonEmpty.SetIsSupersetOf(ixEmpty));
        gaEmpty.SetOverlaps(gaNonEmpty).Should().Be(ixEmpty.SetOverlaps(ixNonEmpty));
        gaEmpty.SetDisjoint(gaNonEmpty).Should().Be(ixEmpty.SetDisjoint(ixNonEmpty));

        // Swaps with empty
        gaEmpty.SetCountSwaps(gaNonEmpty).Should().Be(ixEmpty.SetCountSwaps(ixNonEmpty));
        gaNonEmpty.SetCountSwaps(gaEmpty).Should().Be(ixNonEmpty.SetCountSwaps(ixEmpty));
    }

    public void BoundaryIndices_63_64_MatchAcrossImplementations()
    {
        var cases = new[]
        {
            new[] { 63 },
            new[] { 64 },
            new[] { 63, 64 },
            new[] { 0, 63, 64, 127 },
            new[] { 62, 63, 64, 65 }
        };

        foreach (var indices in cases)
        {
            var ga = GS(indices);
            var ix = IS(indices);
            AssertSameSet(ga, ix);

            // Operations crossing the boundary
            var gaUnion = ga.SetUnion(GS(63, 64));
            var ixUnion = ix.SetUnion(IS(63, 64));
            AssertSameSet(gaUnion, ixUnion);

            var gaShift = ga.ShiftIndices(1);
            var ixShift = ix.ShiftIndices(1);
            AssertSameSet(gaShift, ixShift);
        }
    }

    public void SingleElement_TransitionsAcrossRepresentations()
    {
        // Test that single elements at boundary produce same results
        for (var i = 60; i <= 68; i++)
        {
            var ga = IndexSet.Unit(i);
            var ix = IndexSet.Unit(i);
            AssertSameSet(ga, ix);

            // Next and prev
            if (i > 0)
            {
                var gaPrev = ga.GetPrevSameSize();
                var ixPrev = ix.GetPrevSameSize();
                AssertSameSet(gaPrev, ixPrev);
            }

            var gaNext = ga.GetNextSameSize();
            var ixNext = ix.GetNextSameSize();
            AssertSameSet(gaNext, ixNext);
        }
    }

    #endregion

    #region Comprehensive Random-Like Stress Test

    public void StressTest_MixedOperations_ProduceIdenticalResults()
    {
        var random = new Random(42); // Fixed seed for reproducibility

        for (var trial = 0; trial < 100; trial++)
        {
            // Generate random index sets
            var countA = random.Next(0, 8);
            var countB = random.Next(0, 8);

            var indicesA = Enumerable.Range(0, countA)
                .Select(_ => random.Next(0, 200))
                .Distinct()
                .OrderBy(x => x)
                .ToArray();

            var indicesB = Enumerable.Range(0, countB)
                .Select(_ => random.Next(0, 200))
                .Distinct()
                .OrderBy(x => x)
                .ToArray();

            var gaA = GS(indicesA);
            var gaB = GS(indicesB);
            var ixA = IS(indicesA);
            var ixB = IS(indicesB);

            // Basic properties
            AssertSameBasicProperties(gaA, ixA);
            AssertSameBasicProperties(gaB, ixB);

            // Set operations
            AssertSameSet(gaA.SetIntersect(gaB), ixA.SetIntersect(ixB));
            AssertSameSet(gaA.SetUnion(gaB), ixA.SetUnion(ixB));
            AssertSameSet(gaA.SetMerge(gaB), ixA.SetMerge(ixB));
            AssertSameSet(gaA.SetDifference(gaB), ixA.SetDifference(ixB));

            // Relations
            gaA.SetIsSubsetOf(gaB).Should().Be(ixA.SetIsSubsetOf(ixB));
            gaA.SetIsSupersetOf(gaB).Should().Be(ixA.SetIsSupersetOf(ixB));
            gaA.SetOverlaps(gaB).Should().Be(ixA.SetOverlaps(ixB));

            // Swaps
            gaA.SetCountSwaps(gaB).Should().Be(ixA.SetCountSwaps(ixB));

            // MergeCountSwaps
            var (gaSwaps, gaMerged) = gaA.SetMergeCountSwaps(gaB);
            var (ixSwaps, ixMerged) = ixA.SetMergeCountSwaps(ixB);
            gaSwaps.Should().Be(ixSwaps);
            AssertSameSet(gaMerged, ixMerged);
        }
    }

    public void StressTest_LargeIndices_ProduceIdenticalResults()
    {
        var random = new Random(123);

        for (var trial = 0; trial < 50; trial++)
        {
            var countA = random.Next(1, 5);
            var countB = random.Next(1, 5);

            var indicesA = Enumerable.Range(0, countA)
                .Select(_ => random.Next(0, 500_000))
                .Distinct()
                .OrderBy(x => x)
                .ToArray();

            var indicesB = Enumerable.Range(0, countB)
                .Select(_ => random.Next(0, 500_000))
                .Distinct()
                .OrderBy(x => x)
                .ToArray();

            var gaA = GS(indicesA);
            var gaB = GS(indicesB);
            var ixA = IS(indicesA);
            var ixB = IS(indicesB);

            AssertSameBasicProperties(gaA, ixA);
            AssertSameSet(gaA.SetIntersect(gaB), ixA.SetIntersect(ixB));
            AssertSameSet(gaA.SetUnion(gaB), ixA.SetUnion(ixB));
            AssertSameSet(gaA.SetMerge(gaB), ixA.SetMerge(ixB));
            gaA.SetCountSwaps(gaB).Should().Be(ixA.SetCountSwaps(ixB));
        }
    }

    #endregion

    /// <summary>
    /// Executes all cross-validation methods between IndexSet and IndexSet.
    /// </summary>
    public void ValidateAll()
    {
        // Construction
        EmptySet_ProducesIdenticalResults();
        Unit_CreateUnit_ProduceIdenticalResults();
        Pair_CreatePair_ProduceIdenticalResults();
        Triplet_CreateTriplet_ProduceIdenticalResults();
        Create_Array_ProducesIdenticalResults();
        Create_UnorderedWithDuplicates_ProducesIdenticalResults();
        CreateDense_ProducesIdenticalResults();
        CreateDense_WithOffset_ProducesIdenticalResults();
        CreateFromUInt32Pattern_ProducesIdenticalResults();
        CreateFromUInt64Pattern_ProducesIdenticalResults();
        CreateFromUInt128Pattern_ProducesIdenticalResults();
        EncodeUInt64AsCombinadic_ProducesIdenticalResults();

        // Properties / Indexer
        BasicProperties_MatchAcrossRepresentations();
        Indexer_ReturnsSameValues();
        IndexRange_MatchesAcrossImplementations();
        FirstIndexPair_MatchesAcrossImplementations();
        FirstIndexTriplet_MatchesAcrossImplementations();

        // Membership
        SetContains_MatchesAcrossImplementations();
        SetContainsSingleIndex_MatchesAcrossImplementations();
        GetIndexPosition_TryGetIndexPosition_MatchAcrossImplementations();

        // Set Relations
        SetIsSubsetOf_MatchesAcrossImplementations();
        SetIsSupersetOf_MatchesAcrossImplementations();
        SetContains_Set_MatchesAcrossImplementations();
        SetOverlaps_MatchesAcrossImplementations();
        SetDisjoint_MatchesAcrossImplementations();

        // Set Operations
        SetIntersect_MatchesAcrossImplementations();
        SetIntersect_SingleIndex_MatchesAcrossImplementations();
        SetUnion_MatchesAcrossImplementations();
        SetUnion_SingleIndex_MatchesAcrossImplementations();
        SetMerge_MatchesAcrossImplementations();
        SetMerge_SingleIndex_MatchesAcrossImplementations();
        SetDifference_MatchesAcrossImplementations();
        SetDifference_SingleIndex_MatchesAcrossImplementations();
        //SetComplement_NoArg_MatchesAcrossImplementations();
        SetComplement_WithMaxIndex_MatchesAcrossImplementations();

        // Insert / Remove
        Insert_MatchesAcrossImplementations();
        TryInsert_MatchesAcrossImplementations();
        Remove_MatchesAcrossImplementations();
        TryRemove_MatchesAcrossImplementations();

        // Shift
        ShiftIndices_MatchesAcrossImplementations();

        // Map
        MapIndicesByValue_MatchesAcrossImplementations();
        MapIndicesByValue_CollisionCase_MatchesAcrossImplementations();
        MapIndicesByOrderValue_MatchesAcrossImplementations();

        // Subsets / Enumeration
        GetIndices_MatchesAcrossImplementations();
        GetReversedIndices_MatchesAcrossImplementations();
        GetUnitSubsets_MatchesAcrossImplementations();
        GetSubsets_MatchesAcrossImplementations();
        GetSubsetsOfSize_MatchesAcrossImplementations();
        //GetSubsetsOfSizeInRange_MaxOnly_MatchesAcrossImplementations();
        //GetSubsetsOfSizeInRange_MinMax_MatchesAcrossImplementations();
        GetSubset_ExtractsSameResults();

        // Swaps / Signs
        SetCountSwaps_MatchesAcrossImplementations();
        SetCountSwaps_SingleIndex_MatchesAcrossImplementations();
        SetCountSwapsWithSelf_MatchesAcrossImplementations();
        SetMergeCountSwaps_MatchesAcrossImplementations();
        SetMergeCountSwapsTrackCommon_MatchesAcrossImplementations();
        EGpSign_MatchesBetweenImplementations();

        // Split
        SplitByFirstIndex_MatchesAcrossImplementations();
        SplitByLastIndex_MatchesAcrossImplementations();

        // Traversal
        GetNext_MatchesAcrossImplementations();
        GetPrev_MatchesAcrossImplementations();
        GetNextSameSize_MatchesAcrossImplementations();
        GetPrevSameSize_MatchesAcrossImplementations();
        GetNextSameSize_FullColexTraversal_MatchesAcrossImplementations();

        // Numeric Conversions
        ToInt32_MatchesAcrossImplementations();
        ToUInt32_MatchesAcrossImplementations();
        ToInt64_MatchesAcrossImplementations();
        ToUInt64_MatchesAcrossImplementations();
        ToUInt128_MatchesAcrossImplementations();
        TryGetUInt64_MatchesAcrossImplementations();
        DecodeCombinadic_MatchesAcrossImplementations();
        Combinadic_RoundTrip_MatchesAcrossImplementations();

        // Equality / Comparison
        Equals_MatchesAcrossImplementations();
        CompareTo_OrderingMatchesAcrossImplementations();
        GetHashCode_ConsistentForEqualSets();

        // Operators
        BitwiseOperators_MatchAcrossImplementations();
        ShiftOperators_MatchAcrossImplementations();
        ComparisonOperators_MatchAcrossImplementations();

        // ToString
        ToString_ProducesSameContent();

        // IsValid
        IsValid_MatchesAcrossImplementations();

        // AsSpan
        AsSpan_ReturnsSameContent();

        // Large Scale
        LargeDenseSet_ProducesIdenticalResults();
        LargeSparseSet_ProducesIdenticalResults();
        LargeSetOperations_MatchAcrossImplementations();

        // Edge Cases
        EmptySet_AllOperations_MatchAcrossImplementations();
        BoundaryIndices_63_64_MatchAcrossImplementations();
        //SingleElement_TransitionsAcrossRepresentations();

        // Stress Tests
        StressTest_MixedOperations_ProduceIdenticalResults();
        StressTest_LargeIndices_ProduceIdenticalResults();

        Console.WriteLine("All IndexSet vs IndexSet cross-validations passed successfully!");
    }
}