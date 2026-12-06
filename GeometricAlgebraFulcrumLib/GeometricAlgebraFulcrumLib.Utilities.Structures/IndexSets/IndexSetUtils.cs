using System.Collections.Immutable;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets
{
    /// <summary>
    ///   <para>
    ///     A static utility class providing extension and factory methods that revolve
    ///     around the <see cref="IndexSet"/> value type. These helpers form a thin
    ///     adapter layer between ordinary CLR collections (arrays, spans,
    ///     enumerables, tuple-like interfaces) and the bit-packed
    ///     <see cref="IndexSet"/> representation used throughout the
    ///     GeometricAlgebraFulcrumLib library.
    ///   </para>
    ///   <para>
    ///     <b>Categories of functionality.</b>
    ///   </para>
    ///   <list type="bullet">
    ///     <item>Allocation-tuned dictionary construction keyed by
    ///           <see cref="IndexSet"/>.</item>
    ///     <item>Bit-pattern construction for single and paired indices,
    ///           optimised for the UInt64 fast path of
    ///           <see cref="IndexSet"/>.</item>
    ///     <item>Conversion of scalar indices, pairs, triplets, quads,
    ///           quints, hexads, arrays, enumerables, and immutable sorted
    ///           sets into canonical <see cref="IndexSet"/> instances.</item>
    ///     <item>Item extraction from arbitrary lists, optionally tolerating
    ///           out-of-range indices.</item>
    ///     <item>Ordering utilities for two or three index sets using the
    ///           canonical lexicographic order of their underlying bitmasks.</item>
    ///     <item>An in-place bubble-sort that simultaneously counts the
    ///           adjacent swaps required to canonicalise an index array,
    ///           returning the sign-defining swap count used in geometric
    ///           product computations.</item>
    ///   </list>
    ///   <para>
    ///     <b>Design notes.</b> All public methods are annotated with
    ///     <see cref="MethodImplAttribute"/>(<see cref="MethodImplOptions.AggressiveInlining"/>)
    ///     because the call sites are typically located inside tight loops
    ///     over basis-blade indices. Inlining these adapters makes their
    ///     overhead effectively zero — they exist purely to keep the public
    ///     API ergonomic without sacrificing the raw performance of the
    ///     underlying <see cref="IndexSet"/> operations.
    ///   </para>
    /// </summary>
    public static class IndexSetUtils
    {
        // =====================================================================
        //                      DICTIONARY FACTORY
        // =====================================================================

        #region Dictionary Factory

        /// <summary>
        ///   <para>
        ///     Creates a new <see cref="Dictionary{TKey, TValue}"/> keyed by
        ///     <see cref="IndexSet"/> that uses the cached
        ///     <see cref="IndexSet.EqualityComparer"/> singleton as its
        ///     equality comparer.
        ///   </para>
        ///   <para>
        ///     <b>Rationale.</b> The default <see cref="EqualityComparer{T}"/>
        ///     for value types falls back to reflection-based equality and
        ///     hashing, which is significantly slower than a hand-tuned
        ///     comparer that delegates directly to
        ///     <see cref="IndexSet.Equals(IndexSet)"/> and
        ///     <see cref="IndexSet.GetHashCode"/>. For coefficient tables,
        ///     blade caches, and memoization maps (which may have tens of
        ///     thousands of entries), using the cached comparer is essential.
        ///   </para>
        ///   <para>
        ///     <b>Typical use.</b> Building a sparse multivector's
        ///     coefficient dictionary where each key is a basis blade.
        ///   </para>
        /// </summary>
        /// <typeparam name="T">The value type.</typeparam>
        /// <returns>A new, empty dictionary using the index-set comparer.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Dictionary<IndexSet, T> CreateIndexSetDictionary<T>()
        {
            return new Dictionary<IndexSet, T>(IndexSet.EqualityComparer.Instance);
        }

        #endregion

        // =====================================================================
        //        BIT-PATTERN CONVERSIONS (UINT64 FAST-PATH HELPERS)
        // =====================================================================

        #region Bit-Pattern Conversions (UInt64 Fast-Path Helpers)

        /// <summary>
        ///   <para>
        ///     Converts a single non-negative index into the 64-bit bitmask
        ///     representation that would be used by an
        ///     <see cref="IndexSet"/> stored in UInt64 mode.
        ///   </para>
        ///   <para>
        ///     <b>Formula.</b> <c>bitPattern = 1UL &lt;&lt; index</c>.
        ///   </para>
        ///   <para>
        ///     <b>Range check.</b> The index must lie in <c>[0, 63]</c>;
        ///     outside this range a 64-bit pattern cannot represent the
        ///     index and the method throws.
        ///   </para>
        ///   <para>
        ///     <b>Use case.</b> Building ad-hoc UInt64 bitmasks for fast
        ///     set-algebra operations without going through a full
        ///     <see cref="IndexSet"/> construction.
        ///   </para>
        /// </summary>
        /// <param name="index">The non-negative index in <c>[0, 63]</c>.</param>
        /// <returns>The bitmask with exactly the <paramref name="index"/>-th bit set.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown if <paramref name="index"/> is outside <c>[0, 63]</c>.
        /// </exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong IndexToUInt64IndexSetBitPattern(this int index)
        {
            // Pattern-matching range check compiles to a single branchless
            // comparison on most JITs. Throw only on the rare out-of-range path.
            return index is >= 0 and < 64
                ? 1UL << index
                : throw new InvalidOperationException();
        }

        /// <summary>
        ///   <para>
        ///     Converts a pair of indices into a 64-bit bitmask with both
        ///     corresponding bits set. The indices need not be ordered; the
        ///     OR operation is commutative.
        ///   </para>
        ///   <para>
        ///     <b>Formula.</b>
        ///     <c>bitPattern = (1UL &lt;&lt; index1) | (1UL &lt;&lt; index2)</c>.
        ///   </para>
        ///   <para>
        ///     <b>Note on duplicates.</b> If <c>index1 == index2</c>, the
        ///     result is identical to <see cref="IndexToUInt64IndexSetBitPattern"/>;
        ///     OR is idempotent so no special handling is required.
        ///   </para>
        /// </summary>
        /// <param name="index1">First index in <c>[0, 63]</c>.</param>
        /// <param name="index2">Second index in <c>[0, 63]</c>.</param>
        /// <returns>The bitmask with both <paramref name="index1"/> and
        /// <paramref name="index2"/> bits set.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown if either index is outside <c>[0, 63]</c>.
        /// </exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong IndexPairToUInt64IndexSetBitPattern(int index1, int index2)
        {
            // Both indices must lie in the UInt64-representable range.
            // The OR is computed only after both checks pass.
            return index1 is >= 0 and < 64 && index2 is >= 0 and < 64
                ? (1UL << index1) | (1UL << index2)
                : throw new InvalidOperationException();
        }

        /// <summary>
        ///   <para>
        ///     Extension-method overload of
        ///     <see cref="IndexPairToUInt64IndexSetBitPattern(int, int)"/>
        ///     that accepts an <see cref="IPair{T}"/> of integers.
        ///   </para>
        ///   <para>
        ///     <b>Allocation profile.</b> Zero allocations — the
        ///     <see cref="IPair{T}"/> is accessed in-place via its
        ///     <see cref="IPair{T}.Item1"/> / <see cref="IPair{T}.Item2"/>
        ///     accessors.
        ///   </para>
        /// </summary>
        /// <param name="indexPair">The pair of indices.</param>
        /// <returns>The bitmask with both pair entries set.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown if either entry is outside <c>[0, 63]</c>.
        /// </exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong IndexPairToUInt64IndexSetBitPattern(this IPair<int> indexPair)
        {
            // Materialize the two items once; this avoids repeated interface
            // dispatch on the indexer accessors.
            var index1 = indexPair.Item1;
            var index2 = indexPair.Item2;

            return index1 is >= 0 and < 64 && index2 is >= 0 and < 64
                ? (1UL << index1) | (1UL << index2)
                : throw new InvalidOperationException();
        }

        #endregion

        // =====================================================================
        //          INDEX-SET CONSTRUCTION: SIZE-SPECIFIC FACTORIES
        // =====================================================================

        #region Index-Set Construction — Size-Specific Factories

        /// <summary>
        ///   <para>
        ///     Lifts a single integer index into a unit
        ///     <see cref="IndexSet"/> — i.e., the grade-1 basis blade
        ///     <c>e_index</c>.
        ///   </para>
        ///   <para>
        ///     This is the canonical way to construct a vector basis blade
        ///     from a raw integer. The underlying storage is selected
        ///     automatically by <see cref="IndexSet.Unit"/>; for indices
        ///     <c>&lt; 64</c> this means a single inline UInt64 block.
        ///   </para>
        /// </summary>
        /// <param name="index">The non-negative basis-vector index.</param>
        /// <returns>A singleton <see cref="IndexSet"/> containing just <paramref name="index"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet ToUnitIndexSet(this int index)
        {
            return IndexSet.Unit(index);
        }

        /// <summary>
        ///   <para>
        ///     Lifts an <see cref="IPair{T}"/> of integers into a 2-element
        ///     <see cref="IndexSet"/> — i.e., the grade-2 basis bivector
        ///     <c>e_index1 ∧ e_index2</c>.
        ///   </para>
        ///   <para>
        ///     <b>Note.</b> The pair need not be sorted; the resulting
        ///     <see cref="IndexSet"/> stores indices canonically in ascending
        ///     order. <see cref="IndexSet.Pair"/> handles the ordering
        ///     internally.
        ///   </para>
        /// </summary>
        /// <param name="indexPair">The pair of indices.</param>
        /// <returns>A bivector <see cref="IndexSet"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet ToPairIndexSet(this IPair<int> indexPair)
        {
            var index1 = indexPair.Item1;
            var index2 = indexPair.Item2;

            return IndexSet.Pair(index1, index2);
        }

        /// <summary>
        ///   <para>
        ///     Lifts an <see cref="ITriplet{T}"/> of integers into a 3-element
        ///     <see cref="IndexSet"/> — i.e., the grade-3 basis trivector
        ///     <c>e_index1 ∧ e_index2 ∧ e_index3</c>.
        ///   </para>
        /// </summary>
        /// <param name="indexTriplet">The triplet of indices.</param>
        /// <returns>A trivector <see cref="IndexSet"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet ToTripletIndexSet(this ITriplet<int> indexTriplet)
        {
            var index1 = indexTriplet.Item1;
            var index2 = indexTriplet.Item2;
            var index3 = indexTriplet.Item3;

            return IndexSet.Triplet(index1, index2, index3);
        }

        /// <summary>
        ///   <para>
        ///     Lifts a bare integer <c>n</c> into a dense
        ///     <see cref="IndexSet"/> <c>{0, 1, ..., n-1}</c>.
        ///   </para>
        ///   <para>
        ///     <b>Typical use.</b> Constructing the pseudoscalar or the
        ///     full-grade subspace of an <c>n</c>-dimensional geometric
        ///     algebra.
        ///   </para>
        /// </summary>
        /// <param name="count">Number of consecutive indices, starting at 0.</param>
        /// <returns>A dense <see cref="IndexSet"/> of size <paramref name="count"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet ToDenseIndexSet(this int count)
        {
            // Debug-only assertion; cheap in DEBUG, elided in RELEASE.
            // Negative counts have no semantic meaning.
            Debug.Assert(
                count >= 0
            );

            return IndexSet.CreateDense(count);
        }

        /// <summary>
        ///   <para>
        ///     Constructs a dense <see cref="IndexSet"/>
        ///     <c>{firstIndex, firstIndex+1, ..., firstIndex+count-1}</c>.
        ///   </para>
        ///   <para>
        ///     <b>Use case.</b> Slicing a contiguous range of basis-vector
        ///     indices out of a larger space, e.g., extracting the
        ///     "vector part" of a higher-dimensional algebra.
        ///   </para>
        /// </summary>
        /// <param name="firstIndex">The starting (smallest) index.</param>
        /// <param name="count">Number of consecutive indices to include.</param>
        /// <returns>A dense <see cref="IndexSet"/> spanning the requested range.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet ToDenseIndexSet(this int firstIndex, int count)
        {
            Debug.Assert(
                firstIndex >= 0 && count >= 0
            );

            return IndexSet.CreateDense(firstIndex, count);
        }

        #endregion

        // =====================================================================
        //          INDEX-SET CONSTRUCTION: FROM BIT PATTERNS
        // =====================================================================

        #region Index-Set Construction — From Bit Patterns

        /// <summary>
        ///   <para>
        ///     Converts a 64-bit bitmask into an <see cref="IndexSet"/> by
        ///     enumerating the positions of its set bits and constructing
        ///     the corresponding index collection.
        ///   </para>
        ///   <para>
        ///     <b>Algorithm.</b>
        ///   </para>
        ///   <list type="number">
        ///     <item>Enumerate the set bits via
        ///           <see cref="BitPatternExtensions.GetSetBitPositions"/>
        ///           (which uses <see cref="System.Numerics.BitOperations.TrailingZeroCount"/>
        ///           for <c>O(1)</c> per-bit extraction).</item>
        ///     <item>Materialise the resulting positions into an
        ///           <c>int[]</c>.</item>
        ///     <item>Construct the <see cref="IndexSet"/> directly from the
        ///           array, asserting that the indices are already distinct
        ///           and sorted (which they are by construction).</item>
        ///   </list>
        ///   <para>
        ///     <b>Allocation profile.</b> One <c>int[]</c> of length
        ///     <c>PopCount(bitPattern)</c> plus the resulting
        ///     <see cref="IndexSet"/> storage.
        ///   </para>
        /// </summary>
        /// <param name="bitPattern">A 64-bit pattern where set bit <c>i</c>
        /// means index <c>i</c> is in the set.</param>
        /// <returns>An <see cref="IndexSet"/> representing the set bits of
        /// <paramref name="bitPattern"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet ToUInt64IndexSet(this ulong bitPattern)
        {
            // The `true` argument asserts that the index array produced by
            // `GetSetBitPositions()` is already distinct and sorted in
            // ascending order — a guaranteed property of bit-position
            // enumeration. Bypassing the redundant sort/dedup pass saves an
            // O(k log k) step.
            return bitPattern.GetSetBitPositions().ToArray().ToIndexSet(true);
        }

        #endregion

        // =====================================================================
        //          INDEX-SET CONSTRUCTION: FROM TUPLE-LIKE INTERFACES
        // =====================================================================

        #region Index-Set Construction — From Tuple-Like Interfaces

        /// <summary>
        ///   <para>
        ///     Converts an <see cref="IPair{T}"/> of integers into an
        ///     <see cref="IndexSet"/>, with a caller-supplied hint on
        ///     whether the items are already distinct and sorted.
        ///   </para>
        ///   <para>
        ///     <b>Fast path</b> (<paramref name="assumeDistinctSorted"/> = <c>true</c>):
        ///     the pair is passed directly to <see cref="IndexSet.Pair"/>,
        ///     which canonicalises it without an additional sort or dedup pass.
        ///   </para>
        ///   <para>
        ///     <b>Safe path</b> (<paramref name="assumeDistinctSorted"/> = <c>false</c>):
        ///     the pair's items are materialised into an array and routed
        ///     through the general
        ///     <see cref="ToIndexSet(int[], bool)"/> conversion, which
        ///     enforces uniqueness and ascending order.
        ///   </para>
        /// </summary>
        /// <param name="indexList">The pair of indices.</param>
        /// <param name="assumeDistinctSorted">If <c>true</c>, the caller
        /// asserts the items are already distinct and sorted.</param>
        /// <returns>An <see cref="IndexSet"/> containing the pair's indices.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet ToIndexSet(this IPair<int> indexList, bool assumeDistinctSorted)
        {
            return assumeDistinctSorted
                ? IndexSet.Pair(
                    indexList.Item1,
                    indexList.Item2
                )
                : indexList.GetItems().ToArray().ToIndexSet(false);
        }

        /// <summary>
        ///   <para>
        ///     Triplet analogue of
        ///     <see cref="ToIndexSet(IPair{int}, bool)"/>.
        ///   </para>
        /// </summary>
        /// <param name="indexList">The triplet of indices.</param>
        /// <param name="assumeDistinctSorted">If <c>true</c>, the caller
        /// asserts the items are already distinct and sorted.</param>
        /// <returns>An <see cref="IndexSet"/> of size 3.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet ToIndexSet(this ITriplet<int> indexList, bool assumeDistinctSorted)
        {
            return assumeDistinctSorted
                ? IndexSet.Triplet(
                    indexList.Item1,
                    indexList.Item2,
                    indexList.Item3
                )
                : indexList.GetItems().ToArray().ToIndexSet(false);
        }

        /// <summary>
        ///   <para>
        ///     Quad (4-tuple) analogue of
        ///     <see cref="ToIndexSet(IPair{int}, bool)"/>.
        ///   </para>
        ///   <para>
        ///     Used to construct grade-4 basis blades directly from a
        ///     4-tuple of indices.
        ///   </para>
        /// </summary>
        /// <param name="indexList">The 4-tuple of indices.</param>
        /// <param name="assumeDistinctSorted">If <c>true</c>, the caller
        /// asserts the items are already distinct and sorted.</param>
        /// <returns>An <see cref="IndexSet"/> of size 4.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet ToIndexSet(this IQuad<int> indexList, bool assumeDistinctSorted)
        {
            return assumeDistinctSorted
                ? IndexSet.Create(
                    indexList.Item1,
                    indexList.Item2,
                    indexList.Item3,
                    indexList.Item4
                )
                : indexList.GetItems().ToArray().ToIndexSet(false);
        }

        /// <summary>
        ///   <para>
        ///     Quint (5-tuple) analogue of
        ///     <see cref="ToIndexSet(IPair{int}, bool)"/>.
        ///   </para>
        /// </summary>
        /// <param name="indexList">The 5-tuple of indices.</param>
        /// <param name="assumeDistinctSorted">If <c>true</c>, the caller
        /// asserts the items are already distinct and sorted.</param>
        /// <returns>An <see cref="IndexSet"/> of size 5.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet ToIndexSet(this IQuint<int> indexList, bool assumeDistinctSorted)
        {
            return assumeDistinctSorted
                ? IndexSet.Create(
                    indexList.Item1,
                    indexList.Item2,
                    indexList.Item3,
                    indexList.Item4,
                    indexList.Item5
                )
                : indexList.GetItems().ToArray().ToIndexSet(false);
        }

        /// <summary>
        ///   <para>
        ///     Hexad (6-tuple) analogue of
        ///     <see cref="ToIndexSet(IPair{int}, bool)"/>.
        ///   </para>
        /// </summary>
        /// <param name="indexList">The 6-tuple of indices.</param>
        /// <param name="assumeDistinctSorted">If <c>true</c>, the caller
        /// asserts the items are already distinct and sorted.</param>
        /// <returns>An <see cref="IndexSet"/> of size 6.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet ToIndexSet(this IHexad<int> indexList, bool assumeDistinctSorted)
        {
            return assumeDistinctSorted
                ? IndexSet.Create(
                    indexList.Item1,
                    indexList.Item2,
                    indexList.Item3,
                    indexList.Item4,
                    indexList.Item5,
                    indexList.Item6
                )
                : indexList.GetItems().ToArray().ToIndexSet(false);
        }

        #endregion

        // =====================================================================
        //          INDEX-SET CONSTRUCTION: FROM COLLECTIONS
        // =====================================================================

        #region Index-Set Construction — From Collections

        /// <summary>
        ///   <para>
        ///     Converts an <see cref="IEnumerable{T}"/> of integers into an
        ///     <see cref="IndexSet"/>.
        ///   </para>
        ///   <para>
        ///     <b>Fast path</b> (<paramref name="assumeDistinctSorted"/> = <c>true</c>):
        ///     the sequence is materialised once via <see cref="Enumerable.ToArray{TSource}"/>
        ///     and passed to <see cref="IndexSet.Create(int[])"/>. The
        ///     underlying constructor trusts the caller's assertion that
        ///     the array is already distinct and sorted.
        ///   </para>
        ///   <para>
        ///     <b>Safe path</b> (<paramref name="assumeDistinctSorted"/> = <c>false</c>):
        ///     applies <see cref="Enumerable.Distinct{TSource}"/> and
        ///     <see cref="Enumerable.OrderBy{TSource, TKey}"/> to canonicalise
        ///     the sequence before materialising and constructing the set.
        ///   </para>
        ///   <para>
        ///     <b>Complexity.</b>
        ///   </para>
        ///   <list type="bullet">
        ///     <item>Fast path: <c>O(k)</c> time, one allocation.</item>
        ///     <item>Safe path: <c>O(k log k)</c> time, multiple allocations
        ///           (one for the sorted distinct sequence, one for the array,
        ///           one for the <see cref="IndexSet"/> storage).</item>
        ///   </list>
        /// </summary>
        /// <param name="indexList">The sequence of indices.</param>
        /// <param name="assumeDistinctSorted">If <c>true</c>, the caller
        /// asserts the sequence is already distinct and ascending.</param>
        /// <returns>A canonical <see cref="IndexSet"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet ToIndexSet(this IEnumerable<int> indexList, bool assumeDistinctSorted)
        {
            return assumeDistinctSorted
                ? IndexSet.Create(indexList.ToArray())
                : IndexSet.Create(indexList.Distinct().OrderBy(i => i).ToArray());
        }

        /// <summary>
        ///   <para>
        ///     Converts an <c>int[]</c> into an <see cref="IndexSet"/>.
        ///   </para>
        ///   <para>
        ///     <b>Empty-array short-circuit.</b> Returns the cached singleton
        ///     <see cref="IndexSet.EmptySet"/> when the input array is empty,
        ///     avoiding any allocation.
        ///   </para>
        ///   <para>
        ///     <b>Fast path.</b> Routes directly to
        ///     <see cref="IndexSet.Create(int[])"/> (which trusts the caller's
        ///     distinct-sorted assertion).
        ///   </para>
        ///   <para>
        ///     <b>Safe path.</b> Deduplicates and sorts before construction.
        ///   </para>
        /// </summary>
        /// <param name="indexArray">The array of indices.</param>
        /// <param name="assumeDistinctSorted">If <c>true</c>, the caller
        /// asserts the array is already distinct and ascending.</param>
        /// <returns>A canonical <see cref="IndexSet"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet ToIndexSet(this int[] indexArray, bool assumeDistinctSorted)
        {
            // Trivial-case fast path: empty input maps to the singleton empty set.
            if (indexArray.Length == 0)
                return IndexSet.EmptySet;

            return assumeDistinctSorted
                ? IndexSet.Create(indexArray)
                : IndexSet.Create(indexArray.Distinct().OrderBy(i => i).ToArray());
        }

        /// <summary>
        ///   <para>
        ///     Converts an <see cref="ImmutableSortedSet{T}"/> of integers
        ///     into an <see cref="IndexSet"/>.
        ///   </para>
        ///   <para>
        ///     <b>Note.</b> Because an <see cref="ImmutableSortedSet{T}"/> is
        ///     already distinct and sorted by construction, no canonicalisation
        ///     step is necessary. The set is materialised into an array and
        ///     passed directly to <see cref="IndexSet.Create(int[])"/> with
        ///     implicit trust of the ordering.
        ///   </para>
        /// </summary>
        /// <param name="indexList">The immutable sorted set.</param>
        /// <returns>An equivalent <see cref="IndexSet"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet ToIndexSet(this ImmutableSortedSet<int> indexList)
        {
            return IndexSet.Create(indexList.ToArray());
        }

        #endregion

        // =====================================================================
        //          ITEM EXTRACTION BY INDEX SET
        // =====================================================================

        #region Item Extraction by Index Set

        /// <summary>
        ///   <para>
        ///     Projects the indices of <paramref name="indexSet"/> onto the
        ///     source list <paramref name="itemList"/> and yields the
        ///     corresponding items.
        ///   </para>
        ///   <para>
        ///     <b>Semantics.</b> For each <c>i</c> in
        ///     <paramref name="indexSet"/> (in ascending order), the item
        ///     <c>itemList[i]</c> is yielded. The result is therefore in
        ///     the same ascending-index order as the index set itself.
        ///   </para>
        ///   <para>
        ///     <b>Empty-set handling.</b> If <paramref name="indexSet"/> is
        ///     empty, an empty sequence is returned without enumerating
        ///     <paramref name="itemList"/> at all.
        ///   </para>
        ///   <para>
        ///     <b>Range safety.</b> <b>None.</b> If any index in
        ///     <paramref name="indexSet"/> is outside <c>[0, itemList.Count)</c>,
        ///     the call will throw <see cref="ArgumentOutOfRangeException"/>.
        ///     For a range-tolerant variant, use
        ///     <see cref="GetExistingItems{T}"/>.
        ///   </para>
        /// </summary>
        /// <typeparam name="T">The item type.</typeparam>
        /// <param name="itemList">Source list.</param>
        /// <param name="indexSet">Index projection.</param>
        /// <returns>The items at the indices of <paramref name="indexSet"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IEnumerable<T> GetItems<T>(this IReadOnlyList<T> itemList, IndexSet indexSet)
        {
            // Fast-exit for the empty-set case so the caller pays zero cost
            // (no enumerator allocation, no list access).
            return indexSet.IsEmptySet
                ? []
                : indexSet.Select(i => itemList[i]);
        }

        /// <summary>
        ///   <para>
        ///     Same as <see cref="GetItems{T}"/> but yields each result as a
        ///     <see cref="Tuple{T1, T2}"/> of <c>(index, item)</c>, preserving
        ///     the index alongside its associated item.
        ///   </para>
        ///   <para>
        ///     <b>Use case.</b> Constructing sparse multivectors where each
        ///     coefficient must remember which basis blade (index) it
        ///     corresponds to.
        ///   </para>
        /// </summary>
        /// <typeparam name="T">The item type.</typeparam>
        /// <param name="itemList">Source list.</param>
        /// <param name="indexSet">Index projection.</param>
        /// <returns>A sequence of <c>(index, item)</c> tuples.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IEnumerable<Tuple<int, T>> GetIndexItems<T>(this IReadOnlyList<T> itemList, IndexSet indexSet)
        {
            if (indexSet.IsEmptySet)
                return [];

            return indexSet.Select(i =>
                new Tuple<int, T>(i, itemList[i])
            );
        }

        /// <summary>
        ///   <para>
        ///     Range-tolerant version of <see cref="GetItems{T}"/>: indices
        ///     outside <c>[0, itemList.Count)</c> are silently skipped rather
        ///     than throwing.
        ///   </para>
        ///   <para>
        ///     <b>Use case.</b> Projection onto an undersized list — for
        ///     example, when the index set is computed from a larger algebra
        ///     than the supplied coefficient list, and only the available
        ///     coefficients are needed.
        ///   </para>
        /// </summary>
        /// <typeparam name="T">The item type.</typeparam>
        /// <param name="itemList">Source list.</param>
        /// <param name="indexSet">Index projection (may include out-of-range indices).</param>
        /// <returns>The available items in ascending-index order.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IEnumerable<T> GetExistingItems<T>(this IReadOnlyList<T> itemList, IndexSet indexSet)
        {
            if (indexSet.IsEmptySet)
                return [];

            // Filter out any indices outside the list's range, then project.
            return indexSet
                .Where(i => i >= 0 && i < itemList.Count)
                .Select(i => itemList[i]);
        }

        /// <summary>
        ///   <para>
        ///     Range-tolerant version of <see cref="GetIndexItems{T}"/>:
        ///     yields <c>(index, item)</c> tuples only for indices that fall
        ///     inside <c>[0, itemList.Count)</c>.
        ///   </para>
        /// </summary>
        /// <typeparam name="T">The item type.</typeparam>
        /// <param name="itemList">Source list.</param>
        /// <param name="indexSet">Index projection (may include out-of-range indices).</param>
        /// <returns>The available <c>(index, item)</c> tuples in ascending-index order.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IEnumerable<Tuple<int, T>> GetExistingIndexItems<T>(this IReadOnlyList<T> itemList, IndexSet indexSet)
        {
            if (indexSet.IsEmptySet)
                return [];

            return indexSet
                .Where(i => i >= 0 && i < itemList.Count)
                .Select(i =>
                    new Tuple<int, T>(i, itemList[i])
                );
        }

        #endregion

        // =====================================================================
        //          ORDERING UTILITIES FOR INDEX SETS
        // =====================================================================

        #region Ordering Utilities for Index Sets

        /// <summary>
        ///   <para>
        ///     Returns the two input <see cref="IndexSet"/> instances sorted
        ///     in ascending lexicographic order of their underlying bitmasks.
        ///   </para>
        ///   <para>
        ///     <b>Ordering.</b> Uses <see cref="IndexSet.CompareTo"/> which
        ///     compares the canonical bitmask representations block-by-block
        ///     from most-significant to least-significant.
        ///   </para>
        ///   <para>
        ///     <b>Use case.</b> Canonicalising pairs of operands for
        ///     symmetric operations (e.g., union, intersection) so that
        ///     memoization keys are independent of input order.
        ///   </para>
        /// </summary>
        /// <param name="a">First index set.</param>
        /// <param name="b">Second index set.</param>
        /// <returns>A <see cref="Pair{T}"/> of the two sets in ascending order.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Pair<IndexSet> Sort(IndexSet a, IndexSet b)
        {
            // Single comparison — lexicographic on the underlying bitmask.
            return a.CompareTo(b) <= 0
                ? new Pair<IndexSet>(a, b)
                : new Pair<IndexSet>(b, a);
        }

        /// <summary>
        ///   <para>
        ///     Returns the three input <see cref="IndexSet"/> instances sorted
        ///     in ascending lexicographic order of their underlying bitmasks.
        ///   </para>
        ///   <para>
        ///     <b>Algorithm.</b> An unrolled comparison network — exactly
        ///     three comparisons in the worst case, with no allocations other
        ///     than the result <see cref="Triplet{T}"/>. This is the minimal
        ///     number of comparisons needed to fully sort three elements.
        ///   </para>
        ///   <para>
        ///     <b>Use case.</b> Canonicalising the three operands of
        ///     ternary geometric-algebra operations (e.g., triple products)
        ///     for memoization and equality testing.
        ///   </para>
        /// </summary>
        /// <param name="a">First index set.</param>
        /// <param name="b">Second index set.</param>
        /// <param name="c">Third index set.</param>
        /// <returns>A <see cref="Triplet{T}"/> of the three sets in ascending order.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Triplet<IndexSet> Sort(IndexSet a, IndexSet b, IndexSet c)
        {
            // Branch on a.CompareTo(b); then either a<=b (sort b vs c) or
            // a>b (sort b vs c with a guaranteed-larger a). Each branch
            // performs at most two more comparisons for a worst-case total
            // of three comparisons — the theoretical minimum for sorting
            // three elements.

            if (a.CompareTo(b) <= 0)
            {
                // a <= b. Determine where c fits.
                if (b.CompareTo(c) <= 0)
                    return new Triplet<IndexSet>(a, b, c); // a <= b <= c

                // a <= b but b > c. So either a <= c < b or c < a <= b.
                return a.CompareTo(c) <= 0
                    ? new Triplet<IndexSet>(a, c, b) // a <= c < b
                    : new Triplet<IndexSet>(c, a, b); // c < a <= b
            }

            // a > b. Determine where c fits.
            if (a.CompareTo(c) <= 0)
                return new Triplet<IndexSet>(b, a, c); // b < a <= c

            // a > b and a > c. So either b <= c < a or c < b < a.
            return b.CompareTo(c) <= 0
                ? new Triplet<IndexSet>(b, c, a) // b <= c < a
                : new Triplet<IndexSet>(c, b, a); // c < b < a
        }

        #endregion

        // =====================================================================
        //          BUBBLE-SORT WITH ADJACENT-SWAP COUNTING
        // =====================================================================

        #region Bubble-Sort with Adjacent-Swap Counting

        /// <summary>
        ///   <para>
        ///     Sorts an integer array in ascending order using bubble sort
        ///     and returns both the corresponding canonical
        ///     <see cref="IndexSet"/> and the number of adjacent swaps that
        ///     were performed.
        ///   </para>
        ///   <para>
        ///     <b>Mathematical significance.</b>
        ///     The parity of the swap count is exactly the sign-defining
        ///     exponent in the Euclidean geometric product of basis blades.
        ///     For a blade <c>e_A = e_{a_0} ∧ … ∧ e_{a_{k-1}}</c> whose
        ///     indices are not yet sorted, the canonical ordered blade
        ///     <c>e_{A'}</c> satisfies
        ///   </para>
        ///   <para>
        ///     <c>e_A = (-1)^s · e_{A'}</c>,
        ///   </para>
        ///   <para>
        ///     where <c>s</c> is the minimum number of adjacent swaps needed
        ///     to sort <c>(a_0, …, a_{k-1})</c> into ascending order. This
        ///     method computes that <c>s</c> directly as a side effect of the
        ///     sort.
        ///   </para>
        ///   <para>
        ///     <b>Duplicate detection.</b> If two indices in the array are
        ///     equal, the corresponding basis blade would be zero (the wedge
        ///     of a vector with itself vanishes). The method signals this by
        ///     returning <c>(<see cref="IndexSet.EmptySet"/>, -1)</c> — the
        ///     sentinel <c>-1</c> indicating an illegal input.
        ///   </para>
        ///   <para>
        ///     <b>Algorithm.</b> Textbook bubble sort with two standard
        ///     optimisations:
        ///   </para>
        ///   <list type="bullet">
        ///     <item><b>Early termination.</b> If a full inner pass completes
        ///           without any swap, the array is already sorted and the
        ///           outer loop exits.</item>
        ///     <item><b>Shrinking window.</b> After the <c>i</c>-th outer
        ///           pass, the last <c>i</c> elements are guaranteed to be in
        ///           their final positions, so the inner loop runs only
        ///           <c>n - i - 1</c> iterations.</item>
        ///   </list>
        ///   <para>
        ///     <b>Complexity.</b>
        ///   </para>
        ///   <list type="bullet">
        ///     <item>Time: <c>O(n²)</c> worst case, <c>O(n)</c> best case
        ///           (already-sorted input).</item>
        ///     <item>Space: <c>O(1)</c> auxiliary (in-place on the input
        ///           array, or on a clone if requested).</item>
        ///   </list>
        ///   <para>
        ///     <b>Why bubble sort?</b> The swap count is, by definition, the
        ///     number of adjacent transpositions — exactly what bubble sort
        ///     performs. Faster algorithms (quicksort, heapsort) perform
        ///     long-range swaps and do not naturally yield the adjacent-swap
        ///     count. For small <c>n</c> (typical basis-blade cardinalities
        ///     are ≤ ~16), the quadratic cost is negligible.
        ///   </para>
        ///   <para>
        ///     <b>Clone option.</b> When <paramref name="cloneArray"/> is
        ///     <c>true</c>, the input array is cloned before sorting so the
        ///     caller's data is preserved. When <c>false</c>, the sort is
        ///     performed in-place on the input array — the caller must not
        ///     rely on the original ordering afterwards.
        ///   </para>
        /// </summary>
        /// <param name="indexArray">The array of indices to sort. May be empty.</param>
        /// <param name="cloneArray">If <c>true</c>, operate on a clone of
        /// <paramref name="indexArray"/>; otherwise sort in-place.</param>
        /// <returns>
        ///   <para>
        ///     A tuple <c>(indexSet, SwapCount)</c>:
        ///   </para>
        ///   <list type="bullet">
        ///     <item><c>indexSet</c>: the canonical <see cref="IndexSet"/>
        ///           built from the sorted indices.</item>
        ///     <item><c>SwapCount</c>: the number of adjacent swaps performed
        ///           during sorting, or <c>-1</c> if duplicates were detected
        ///           (in which case <c>indexSet</c> is
        ///           <see cref="IndexSet.EmptySet"/>).</item>
        ///   </list>
        /// </returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static (IndexSet indexSet, int SwapCount) SortWithAdjacentSwapCount(
            this int[] indexArray,
            bool cloneArray = false)
        {
            // ---- Empty-array fast path. ----
            // An empty input corresponds to the scalar identity blade 1,
            // which requires zero swaps to canonicalise.
            if (indexArray.Length == 0)
                return ([], 0);

            // Choose the working span: either the input array's storage or
            // a fresh clone. Using `AsSpan()` lets us index into the array
            // without bounds-checking overhead (the JIT elides the checks
            // because the loop bounds are derived from `n`).
            var indexSpan = cloneArray
                ? ((int[])indexArray.Clone()).AsSpan()
                : indexArray.AsSpan();

            var n = indexSpan.Length;
            var swapCount = 0;

            // ---- Bubble sort with early-exit and shrinking window. ----
            for (var i = 0; i < n - 1; i++)
            {
                var swapped = false;

                // After i outer iterations, the last i elements are in their
                // final positions, so the inner pass only needs to inspect
                // the first (n - i - 1) adjacent pairs.
                for (var j = 0; j < n - i - 1; j++)
                {
                    var index1 = indexSpan[j];
                    var index2 = indexSpan[j + 1];

                    // No swap needed — the pair is already in ascending order.
                    if (index1 < index2)
                        continue;

                    // Duplicate found during comparison: the corresponding
                    // blade vanishes (wedge of equal vectors is zero).
                    // Signal this by returning the canonical sentinel
                    // (EmptySet, -1).
                    if (index1 == index2)
                        return (IndexSet.EmptySet, -1);

                    // Perform the adjacent swap and tally it.
                    // Tuple deconstruction makes the swap branchless-friendly.
                    (indexSpan[j], indexSpan[j + 1]) = (index2, index1);
                    swapCount++;
                    swapped = true;
                }

                // If no swaps occurred in this pass, the array is fully
                // sorted — terminate early.
                if (!swapped)
                    break;
            }

            // Build the canonical IndexSet from the now-sorted span.
            // The IndexSet.Create overload trusts that the array is already
            // sorted and distinct (which it is, by construction here).
            var indexSet = IndexSet.Create(indexSpan);

            return (indexSet, swapCount);
        }

        #endregion
    }
}