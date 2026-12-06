using System.Collections;
using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Combinations;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets
{
    /// <summary>
    ///   <para>
    ///     Represents an ordered set of distinct, non-negative integer indices that is
    ///     used throughout the GeometricAlgebraFulcrumLib library to denote the basis
    ///     blade <c>e_A = e_{a_0} ∧ e_{a_1} ∧ … ∧ e_{a_{k-1}}</c> in a geometric algebra.
    ///   </para>
    ///   <para>
    ///     <b>Storage strategy.</b> The set is stored efficiently as either:
    ///   </para>
    ///   <list type="bullet">
    ///     <item>A single 64-bit bitmask (<see cref="IndexBitSet.IsUInt64"/>) when every
    ///           index is strictly less than 64. This is the fast path and is used by
    ///           virtually every realistic geometric algebra computation in dimensions
    ///           <c>n &lt; 64</c>.</item>
    ///     <item>An array of 64-bit blocks (<see cref="IndexBitSet.Blocks"/>) when at
    ///           least one index is ≥ 64, providing arbitrary-precision support.</item>
    ///   </list>
    ///   <para>
    ///     <b>Immutability.</b> The struct is a <c>readonly</c> value type. Every
    ///     "mutating" operation returns a fresh <see cref="IndexSet"/> instance so
    ///     the original is never modified. This is critical for correctness when the
    ///     same index set is referenced from multiple computational threads.
    ///   </para>
    ///   <para>
    ///     <b>Ordering.</b> All operations preserve the natural ascending order of
    ///     indices, which is required for canonical blade representation.
    ///   </para>
    ///   <para>
    ///     <b>Interfaces implemented.</b>
    ///     <list type="bullet">
    ///       <item><see cref="IReadOnlyList{T}"/> — enables LINQ-style iteration
    ///             and indexed access over the sorted indices.</item>
    ///       <item><see cref="IEquatable{T}"/> — value-based equality via
    ///             <see cref="IndexBitSet.Equals(IndexBitSet)"/>.</item>
    ///       <item><see cref="IComparable{T}"/> — lexicographic ordering of the
    ///             underlying bit representation.</item>
    ///     </list>
    ///   </para>
    /// </summary>
    public readonly struct IndexSet :
        IReadOnlyList<int>,
        IEquatable<IndexSet>,
        IComparable<IndexSet>
    {
        // =================================================================================
        //                              NESTED TYPES
        // =================================================================================

        #region Nested Types

        /// <summary>
        ///   <para>
        ///     A pre-computed, singleton equality comparer for <see cref="IndexSet"/>
        ///     suitable for use with <see cref="Dictionary{TKey,TValue}"/>,
        ///     <see cref="HashSet{T}"/>, and other generic collections.
        ///   </para>
        ///   <para>
        ///     <b>Rationale.</b> The default <see cref="EqualityComparer{T}"/> for value
        ///     types uses reflection-based equality, which is significantly slower than
        ///     a hand-written comparer that delegates directly to
        ///     <see cref="IndexSet.Equals(IndexSet)"/> and
        ///     <see cref="IndexSet.GetHashCode"/>.
        ///   </para>
        /// </summary>
        public sealed class EqualityComparer :
            IEqualityComparer<IndexSet>
        {
            /// <summary>
            /// The cached singleton instance. Accessed once per type load; safe for
            /// concurrent readers because the type is stateless.
            /// </summary>
            public static EqualityComparer Instance { get; }
                = new EqualityComparer();

            /// <summary>Private constructor — enforces singleton usage.</summary>
            private EqualityComparer()
            {
            }

            /// <summary>
            /// Delegates to <see cref="IndexSet.Equals(IndexSet)"/> for value equality.
            /// Marked aggressive-inlining because the body is a single method call.
            /// </summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool Equals(IndexSet indexSet1, IndexSet indexSet2)
            {
                return indexSet1.Equals(indexSet2);
            }

            /// <summary>
            /// Delegates to <see cref="IndexSet.GetHashCode"/> so dictionary buckets
            /// are consistent with the equality definition.
            /// </summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public int GetHashCode(IndexSet indexSet)
            {
                return indexSet.GetHashCode();
            }
        }

        #endregion

        // =================================================================================
        //                          PRIVATE STATIC HELPERS
        // =================================================================================

        #region Private Static Helpers

        /// <summary>
        ///   <para>
        ///     Enumerates every <c>setSize</c>-element combination of <paramref name="items"/>
        ///     in lexicographic order without allocating any intermediate lists.
        ///   </para>
        ///   <para>
        ///     <b>Algorithm.</b> A classic lexicographic-index-iterator:
        ///     start with <c>[0,1,...,setSize-1]</c> and repeatedly:
        ///   </para>
        ///   <list type="number">
        ///     <item>Find the rightmost index <c>loc</c> that can still be incremented
        ///           (i.e., <c>indices[loc] &lt; n - setSize + loc</c>).</item>
        ///     <item>Increment <c>indices[loc]</c>.</item>
        ///     <item>Reset all subsequent positions to consecutive increasing values
        ///           starting from <c>indices[loc]+1</c>.</item>
        ///   </list>
        ///   <para>
        ///     <b>Complexity.</b> <c>O(C(n, setSize) · setSize)</c> time, <c>O(setSize)</c>
        ///     scratch space per yielded combination.
        ///   </para>
        ///   <para>
        ///     Used as the fallback enumerator when an <see cref="IndexSet"/> is stored
        ///     as an arbitrary-precision block array (the UInt64 case uses direct
        ///     bit-pattern iteration instead).
        ///   </para>
        /// </summary>
        /// <param name="items">Source list of distinct items. Must not be null.</param>
        /// <param name="setSize">Desired size of each combination. A value of 0 yields a
        /// single empty array; values outside <c>[0, n]</c> produce no results.</param>
        /// <returns>Yielded arrays, each containing one combination.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown if <paramref name="items"/> is null.
        /// </exception>
        private static IEnumerable<int[]> GetDistinctCombinations(
            IReadOnlyList<int> items,
            int setSize)
        {
            if (items == null)
                throw new ArgumentNullException(nameof(items));

            int n = items.Count;

            // Out-of-range sizes produce an empty enumeration rather than throwing,
            // matching the standard combinatorial convention.
            if (setSize < 0 || setSize > n)
                yield break;

            // The empty combination is unique and is yielded once.
            if (setSize == 0)
            {
                yield return [];
                yield break;
            }

            // Lexicographic index vector: indices[i] is the position in `items`
            // currently selected for slot i. Starts as [0, 1, ..., setSize-1].
            int[] indices = new int[setSize];
            for (int i = 0; i < setSize; i++)
                indices[i] = i;

            while (true)
            {
                // Materialize one combination by mapping indices back to items.
                int[] combination = new int[setSize];
                for (int i = 0; i < setSize; i++)
                    combination[i] = items[indices[i]];
                yield return combination;

                // Find the rightmost position that is not yet at its maximum value
                // (which is n - setSize + loc).
                int loc = setSize - 1;
                while (loc >= 0 && indices[loc] == n - setSize + loc)
                    loc--;

                // If no position can advance, enumeration is complete.
                if (loc < 0)
                    yield break;

                // Advance that position, then reset the suffix to consecutive values.
                indices[loc]++;
                for (int j = loc + 1; j < setSize; j++)
                    indices[j] = indices[j - 1] + 1;
            }
        }

        /// <summary>
        ///   <para>
        ///     Computes the minimum number of adjacent transpositions (swaps of adjacent
        ///     basis vectors) required to reorder the concatenated sequence
        ///     <c>(a_0, a_1, …, a_{k-1}, b_0, b_1, …, b_{m-1})</c> into sorted order.
        ///   </para>
        ///   <para>
        ///     This is the sign-defining quantity for the Euclidean geometric product
        ///     of two basis blades:
        ///   </para>
        ///   <para>
        ///     <c>e_A · e_B = (-1)^s · e_{A XOR B}</c>, where <c>s = swaps</c>.
        ///   </para>
        ///   <para>
        ///     <b>Algorithm (block-aligned).</b> For each block <c>i</c>:
        ///   </para>
        ///   <list type="number">
        ///     <item>For every set bit in block <c>A[i]</c> at position <c>p</c>,
        ///           count the set bits in <c>B[i]</c> strictly below <c>p</c>
        ///           (those are the indices that must "pass through" this bit).
        ///           This uses <c>(1UL &lt;&lt; p) - 1</c> as a low-mask.</item>
        ///     <item>Accumulate <c>PopCount(A[i]) × PopCount(B[j]</c> for all
        ///           blocks <c>j &lt; i</c> — every bit in earlier B-blocks must
        ///           swap past every bit in this A-block.</item>
        ///   </list>
        ///   <para>
        ///     <b>Complexity.</b> <c>O(PopCount(A) · PopCount(B))</c> for the UInt64
        ///     path; <c>O(L · 64)</c> for the block-array path where <c>L</c> is
        ///     the maximum block count.
        ///   </para>
        /// </summary>
        /// <param name="a">First index set.</param>
        /// <param name="b">Second index set.</param>
        /// <returns>The number of adjacent swaps. Zero if either set is empty.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int CalculateExactSwaps(IndexSet a, IndexSet b)
        {
            // Trivial cases: merging with the empty set requires no transpositions.
            if (a.IsEmptySet || b.IsEmptySet) return 0;

            int swaps = 0;
            int lenA = a.IsUInt64Set ? 1 : a.Index.Blocks!.Length;
            int lenB = b.IsUInt64Set ? 1 : b.Index.Blocks!.Length;

            // ---- Fast path: both operands fit in a single 64-bit block. ----
            if (lenA == 1 && lenB == 1)
            {
                ulong bA = a.IsUInt64Set ? a.Index.BitPattern : a.Index.Blocks![0];
                ulong bB = b.IsUInt64Set ? b.Index.BitPattern : b.Index.Blocks![0];

                // For each set bit p in A, count how many set bits of B are below p.
                while (bA != 0)
                {
                    int bitA = BitOperations.TrailingZeroCount(bA);
                    swaps += BitOperations.PopCount(bB & ((1UL << bitA) - 1));
                    bA &= bA - 1; // clear the lowest set bit
                }
                return swaps;
            }

            // ---- General path: block-array storage. ----
            int popBAccum = 0; // running PopCount of B over all previously-seen blocks.

            for (int i = 0; i < lenA; i++)
            {
                ulong blockA = a.IsUInt64Set ? a.Index.BitPattern : a.Index.Blocks![i];

                if (blockA == 0)
                {
                    // No bits in A to advance, but still account for B-bits in this block.
                    if (i < lenB)
                    {
                        ulong blockBEmptyA = b.IsUInt64Set ? b.Index.BitPattern : b.Index.Blocks![i];
                        popBAccum += BitOperations.PopCount(blockBEmptyA);
                    }
                    continue;
                }

                ulong blockB = i < lenB ? (b.IsUInt64Set ? b.Index.BitPattern : b.Index.Blocks![i]) : 0UL;

                if (blockB != 0)
                {
                    // Same-block contribution: count B-bits below each A-bit in this block.
                    ulong tempA = blockA;
                    while (tempA != 0)
                    {
                        int bitA = BitOperations.TrailingZeroCount(tempA);
                        swaps += BitOperations.PopCount(blockB & ((1UL << bitA) - 1));
                        tempA &= tempA - 1;
                    }
                }

                // Cross-block contribution: every bit of A in this block must
                // swap past every bit of B that appeared in earlier blocks.
                swaps += BitOperations.PopCount(blockA) * popBAccum;
                popBAccum += BitOperations.PopCount(blockB);
            }
            return swaps;
        }

        /// <summary>
        ///   <para>
        ///     Fused computation of (1) the swap count between <paramref name="a"/>
        ///     and <paramref name="b"/>, and (2) their symmetric difference (XOR)
        ///     as a new <see cref="IndexSet"/>.
        ///   </para>
        ///   <para>
        ///     <b>Motivation.</b> Geometric product computation requires both
        ///     <c>swaps</c> (for the sign) and <c>A XOR B</c> (for the resulting blade).
        ///     Computing them in a single pass halves memory traffic and avoids
        ///     a separate bit-pattern XOR call.
        ///   </para>
        ///   <para>
        ///     <b>Output normalization.</b> Trailing zero-blocks are trimmed so the
        ///     returned <see cref="IndexSet"/> uses the most compact storage form.
        ///   </para>
        /// </summary>
        /// <param name="a">First index set.</param>
        /// <param name="b">Second index set.</param>
        /// <param name="abXor">Receives <c>A Δ B</c> as a normalized index set.</param>
        /// <returns>The number of adjacent swaps.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int CalculateExactSwaps(
            IndexSet a,
            IndexSet b,
            out IndexSet abXor)
        {
            // Handle the degenerate empty-set cases explicitly.
            if (a.IsEmptySet)
            {
                abXor = b;
                return 0;
            }
            if (b.IsEmptySet)
            {
                abXor = a;
                return 0;
            }

            int swaps = 0;
            int lenA = a.IsUInt64Set ? 1 : a.Index.Blocks!.Length;
            int lenB = b.IsUInt64Set ? 1 : b.Index.Blocks!.Length;

            // ---- Fast path: both operands are single-block. ----
            if (lenA == 1 && lenB == 1)
            {
                ulong bA = a.IsUInt64Set ? a.Index.BitPattern : a.Index.Blocks![0];
                ulong bB = b.IsUInt64Set ? b.Index.BitPattern : b.Index.Blocks![0];

                abXor = CreateFromUInt64Pattern(bA ^ bB);

                while (bA != 0)
                {
                    int bitA = BitOperations.TrailingZeroCount(bA);
                    swaps += BitOperations.PopCount(bB & ((1UL << bitA) - 1));
                    bA &= bA - 1;
                }
                return swaps;
            }

            // ---- General path: block-array storage. ----
            int maxLen = Math.Max(lenA, lenB);
            ulong[] xorBlocks = new ulong[maxLen];
            int validXorLength = 0; // length of the meaningful prefix (last nonzero block + 1)

            int popBAccum = 0;

            for (int i = 0; i < maxLen; i++)
            {
                ulong blockA = i < lenA ? (a.IsUInt64Set ? a.Index.BitPattern : a.Index.Blocks![i]) : 0UL;
                ulong blockB = i < lenB ? (b.IsUInt64Set ? b.Index.BitPattern : b.Index.Blocks![i]) : 0UL;

                ulong xorVal = blockA ^ blockB;
                xorBlocks[i] = xorVal;
                if (xorVal != 0) validXorLength = i + 1;

                if (blockA == 0)
                {
                    if (i < lenB)
                        popBAccum += BitOperations.PopCount(blockB);
                    continue;
                }

                if (blockB != 0)
                {
                    ulong tempA = blockA;
                    while (tempA != 0)
                    {
                        int bitA = BitOperations.TrailingZeroCount(tempA);
                        swaps += BitOperations.PopCount(blockB & ((1UL << bitA) - 1));
                        tempA &= tempA - 1;
                    }
                }

                swaps += BitOperations.PopCount(blockA) * popBAccum;
                if (i < lenB)
                    popBAccum += BitOperations.PopCount(blockB);
            }

            // Pack the XOR result into the most compact storage form.
            if (validXorLength == 0)
            {
                abXor = EmptySet;
            }
            else if (validXorLength == 1)
            {
                abXor = CreateFromUInt64Pattern(xorBlocks[0]);
            }
            else
            {
                if (validXorLength < maxLen)
                {
                    // Trim trailing zero blocks to keep storage canonical.
                    ulong[] trimmed = new ulong[validXorLength];
                    Array.Copy(xorBlocks, trimmed, validXorLength);
                    abXor = new IndexSet(IndexBitSet.FromTrustedArray(trimmed));
                }
                else
                {
                    abXor = new IndexSet(IndexBitSet.FromTrustedArray(xorBlocks));
                }
            }

            return swaps;
        }

        /// <summary>
        ///   <para>
        ///     Fused computation of three quantities in a single pass:
        ///   </para>
        ///   <list type="number">
        ///     <item>Swap count between <paramref name="a"/> and <paramref name="b"/>.</item>
        ///     <item>Symmetric difference <c>A Δ B</c> (output as <paramref name="abXor"/>).</item>
        ///     <item>Intersection <c>A ∩ B</c> (output as <paramref name="abAnd"/>).</item>
        ///   </list>
        ///   <para>
        ///     Used by sign computations that need both the merged blade and the common
        ///     blade, such as the symmetric anti-commutator or Hodge-dual sandwich.
        ///   </para>
        /// </summary>
        /// <param name="a">First index set.</param>
        /// <param name="b">Second index set.</param>
        /// <param name="abXor">Receives <c>A Δ B</c>.</param>
        /// <param name="abAnd">Receives <c>A ∩ B</c>.</param>
        /// <returns>The number of adjacent swaps.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int CalculateExactSwaps(
            IndexSet a,
            IndexSet b,
            out IndexSet abXor,
            out IndexSet abAnd)
        {
            if (a.IsEmptySet || b.IsEmptySet)
            {
                abXor = a.IsEmptySet ? b : a;
                abAnd = EmptySet;
                return 0;
            }

            int swaps = 0;
            int lenA = a.IsUInt64Set ? 1 : a.Index.Blocks!.Length;
            int lenB = b.IsUInt64Set ? 1 : b.Index.Blocks!.Length;

            // ---- Fast path: both operands are single-block. ----
            if (lenA == 1 && lenB == 1)
            {
                ulong bA = a.IsUInt64Set ? a.Index.BitPattern : a.Index.Blocks![0];
                ulong bB = b.IsUInt64Set ? b.Index.BitPattern : b.Index.Blocks![0];

                abXor = CreateFromUInt64Pattern(bA ^ bB);
                abAnd = CreateFromUInt64Pattern(bA & bB);

                while (bA != 0)
                {
                    int bitA = BitOperations.TrailingZeroCount(bA);
                    swaps += BitOperations.PopCount(bB & ((1UL << bitA) - 1));
                    bA &= bA - 1;
                }
                return swaps;
            }

            // ---- General path: block-array storage. ----
            int maxLen = Math.Max(lenA, lenB);
            int minLen = Math.Min(lenA, lenB);

            ulong[] xorBlocks = new ulong[maxLen];
            ulong[] andBlocks = new ulong[minLen];

            int validXorLength = 0;
            int validAndLength = 0;

            int popBAccum = 0;

            for (int i = 0; i < maxLen; i++)
            {
                ulong blockA = i < lenA ? (a.IsUInt64Set ? a.Index.BitPattern : a.Index.Blocks![i]) : 0UL;
                ulong blockB = i < lenB ? (b.IsUInt64Set ? b.Index.BitPattern : b.Index.Blocks![i]) : 0UL;

                ulong xorVal = blockA ^ blockB;
                xorBlocks[i] = xorVal;
                if (xorVal != 0) validXorLength = i + 1;

                if (i < minLen)
                {
                    ulong andVal = blockA & blockB;
                    andBlocks[i] = andVal;
                    if (andVal != 0) validAndLength = i + 1;
                }

                if (blockA == 0)
                {
                    if (i < lenB)
                        popBAccum += BitOperations.PopCount(blockB);
                    continue;
                }

                if (blockB != 0)
                {
                    ulong tempA = blockA;
                    while (tempA != 0)
                    {
                        int bitA = BitOperations.TrailingZeroCount(tempA);
                        swaps += BitOperations.PopCount(blockB & ((1UL << bitA) - 1));
                        tempA &= tempA - 1;
                    }
                }

                swaps += BitOperations.PopCount(blockA) * popBAccum;
                if (i < lenB)
                    popBAccum += BitOperations.PopCount(blockB);
            }

            // Wrap XOR result into the most compact IndexSet form.
            if (validXorLength == 0) abXor = EmptySet;
            else if (validXorLength == 1) abXor = CreateFromUInt64Pattern(xorBlocks[0]);
            else
            {
                if (validXorLength < maxLen)
                {
                    ulong[] trimmedXor = new ulong[validXorLength];
                    Array.Copy(xorBlocks, trimmedXor, validXorLength);
                    abXor = new IndexSet(IndexBitSet.FromTrustedArray(trimmedXor));
                }
                else abXor = new IndexSet(IndexBitSet.FromTrustedArray(xorBlocks));
            }

            // Wrap AND result into the most compact IndexSet form.
            if (validAndLength == 0) abAnd = EmptySet;
            else if (validAndLength == 1) abAnd = CreateFromUInt64Pattern(andBlocks[0]);
            else
            {
                if (validAndLength < minLen)
                {
                    ulong[] trimmedAnd = new ulong[validAndLength];
                    Array.Copy(andBlocks, trimmedAnd, validAndLength);
                    abAnd = new IndexSet(IndexBitSet.FromTrustedArray(trimmedAnd));
                }
                else abAnd = new IndexSet(IndexBitSet.FromTrustedArray(andBlocks));
            }

            return swaps;
        }

        #endregion

        // =================================================================================
        //                          STATIC FIELDS & CONSTANTS
        // =================================================================================

        #region Static Fields & Constants

        /// <summary>
        ///   <para>
        ///     The canonical empty index set, also interpreted as the scalar identity
        ///     blade <c>e_∅ = 1</c> in geometric algebra.
        ///   </para>
        ///   <para>
        ///     Cached as a static singleton so that all empty sets share the same
        ///     underlying storage reference, reducing GC pressure.
        ///   </para>
        /// </summary>
        public static IndexSet EmptySet { get; } = new IndexSet(IndexBitSet.Zero);

        #endregion

        // =================================================================================
        //                              FACTORY METHODS
        // =================================================================================

        #region Factory Methods — Size-Specific

        /// <summary>
        /// Creates a unit index set containing exactly one index. This represents a
        /// grade-1 basis vector <c>e_index</c>.
        /// </summary>
        /// <param name="index">The non-negative index (must be ≥ 0).</param>
        /// <returns>A unit <see cref="IndexSet"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet Unit(int index)
        {
            return new IndexSet(IndexBitSet.FromPosition(index));
        }

        /// <summary>
        /// Creates an index set containing exactly two indices. Represents a grade-2
        /// basis bivector <c>e_index1 ∧ e_index2</c>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet Pair(int index1, int index2)
        {
            return new IndexSet(IndexBitSet.FromPositionPair(index1, index2));
        }

        /// <summary>
        /// Creates an index set containing exactly three indices. Represents a grade-3
        /// basis trivector.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet Triplet(int index1, int index2, int index3)
        {
            return new IndexSet(IndexBitSet.FromPositionTriplet(index1, index2, index3));
        }

        #endregion

        #region Factory Methods — From Collections

        /// <summary>
        /// Creates an index set from an array of indices. The array may contain duplicates
        /// and need not be sorted; the result is the distinct sorted set.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet Create(params int[] indexArray)
        {
            return new IndexSet(IndexBitSet.FromPositionList(indexArray));
        }

        /// <summary>
        /// Creates an index set from a mutable <see cref="Span{T}"/> of indices.
        /// Duplicates are removed and the result is sorted.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet Create(Span<int> indexArray)
        {
            return new IndexSet(IndexBitSet.FromPositionList(indexArray));
        }

        /// <summary>
        /// Creates an index set from a <see cref="ReadOnlySpan{T}"/> of indices.
        /// Duplicates are removed and the result is sorted.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet Create(ReadOnlySpan<int> indexArray)
        {
            return new IndexSet(IndexBitSet.FromPositionList(indexArray));
        }

        /// <summary>
        ///   <para>
        ///     Creates an index set from a list of indices.
        ///   </para>
        ///   <para>
        ///     If <paramref name="assumeOrderedDistinct"/> is <c>true</c>, the input is
        ///     taken as-is — the caller asserts the list is sorted and duplicate-free.
        ///     This bypasses an <c>O(k log k)</c> sort and an <c>O(k)</c> dedup pass.
        ///   </para>
        ///   <para>
        ///     If <c>false</c>, duplicates are removed and the list is sorted.
        ///   </para>
        /// </summary>
        /// <param name="indexArray">List of indices.</param>
        /// <param name="assumeOrderedDistinct">If true, the caller guarantees ordering.</param>
        /// <returns>A new index set.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet Create(IReadOnlyList<int> indexArray, bool assumeOrderedDistinct)
        {
            return Create(
                assumeOrderedDistinct
                    ? indexArray.ToArray()
                    : indexArray.Distinct().OrderBy(i => i).ToArray());
        }

        /// <summary>
        /// Same as <see cref="Create(IReadOnlyList{int}, bool)"/> but accepts any
        /// <see cref="IEnumerable{T}"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet Create(IEnumerable<int> indexArray, bool assumeOrderedDistinct)
        {
            return Create(
                assumeOrderedDistinct
                    ? indexArray.ToArray()
                    : indexArray.Distinct().OrderBy(i => i).ToArray());
        }

        /// <summary>
        /// Creates an index set from an enumerable sequence of indices.
        /// Duplicate indices are collapsed automatically.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet FromIndices(IEnumerable<int> indices)
        {
            return new IndexSet(IndexBitSet.FromIndices(indices));
        }

        /// <summary>
        ///   <para>
        ///     Creates an index set by testing indices <c>[0, length)</c> against
        ///     <paramref name="predicate"/>. Each index for which the predicate returns
        ///     <c>true</c> becomes a member of the set.
        ///   </para>
        ///   <para>
        ///     Useful for constructing blades from functional predicates such as
        ///     "even indices in range [0, n)".
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet FromPredicate(int length, Func<int, bool> predicate)
        {
            return new IndexSet(IndexBitSet.FromPredicate(length, predicate));
        }

        /// <summary>
        /// Creates an index set from a boolean span, where <c>true</c> indicates
        /// membership. Index <c>i</c> is included iff <c>values[i]</c> is true.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet FromBooleanSpan(ReadOnlySpan<bool> values)
        {
            return new IndexSet(IndexBitSet.FromBooleanSpan(values));
        }

        #endregion

        #region Factory Methods — Dense Ranges

        /// <summary>
        /// Creates a dense index set <c>{0, 1, ..., count-1}</c>. Useful for representing
        /// the pseudoscalar of a <c>count</c>-dimensional space.
        /// </summary>
        /// <param name="count">Number of indices (must be non-negative).</param>
        /// <returns>A dense index set.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet CreateDense(int count)
        {
            return new IndexSet(IndexBitSet.FromMaskOfSize(count));
        }

        /// <summary>
        /// Creates a dense index set
        /// <c>{firstIndex, firstIndex+1, ..., firstIndex+count-1}</c>.
        /// </summary>
        /// <param name="firstIndex">The starting (smallest) index.</param>
        /// <param name="count">Number of indices.</param>
        /// <returns>A dense index set.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet CreateDense(int firstIndex, int count)
        {
            return new IndexSet(IndexBitSet.FromMaskOfSize(firstIndex, count));
        }

        #endregion

        #region Factory Methods — From Bit Patterns

        /// <summary>
        /// Creates an index set from a 32-bit bit pattern. Bit <c>i</c> being set
        /// means index <c>i</c> is in the set. A zero pattern yields <see cref="EmptySet"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet CreateFromUInt32Pattern(uint bitPattern)
        {
            return bitPattern == 0 ? EmptySet : new IndexSet(new IndexBitSet(bitPattern));
        }

        /// <summary>
        /// Creates an index set from a 64-bit bit pattern. A zero pattern yields
        /// <see cref="EmptySet"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet CreateFromUInt64Pattern(ulong bitPattern)
        {
            return bitPattern == 0 ? EmptySet : new IndexSet(new IndexBitSet(bitPattern));
        }

        /// <summary>
        ///   <para>
        ///     Creates an index set from a 128-bit pattern.
        ///   </para>
        ///   <para>
        ///     <b>Storage selection.</b> If the pattern fits in 64 bits, the set is
        ///     stored as a single block; otherwise as a two-element block array.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet CreateFromUInt128Pattern(UInt128 bitPattern)
        {
            if (bitPattern == 0) return EmptySet;
            if (bitPattern <= ulong.MaxValue)
                return new IndexSet(new IndexBitSet((ulong)bitPattern));
            return new IndexSet(new IndexBitSet([(ulong)bitPattern, (ulong)(bitPattern >> 64)]));
        }

        /// <summary>
        /// Reconstructs an <see cref="IndexSet"/> from a little-endian byte sequence
        /// produced by <see cref="ToByteArray"/> or <see cref="TryWriteBytes"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet FromBytes(ReadOnlySpan<byte> bytes)
        {
            return new IndexSet(IndexBitSet.FromBytes(bytes));
        }

        #endregion

        #region Factory Methods — Combinadic Encoding

        /// <summary>
        ///   <para>
        ///     Encodes a non-negative integer into a combinadic representation of
        ///     <paramref name="digitsCount"/> digits and returns the corresponding
        ///     index set.
        ///   </para>
        ///   <para>
        ///     <b>Combinadics.</b> The combinadic number system expresses an integer
        ///     <c>N</c> as a strictly-increasing sequence
        ///     <c>(c_1, c_2, …, c_k)</c> such that
        ///     <c>N = Σ C(c_i, i)</c>. This gives a bijection between
        ///     <c>[0, C(n,k)-1]</c> and the set of <c>k</c>-element subsets of
        ///     <c>{0,…,n-1}</c>, which is precisely the set of grade-<c>k</c> blades
        ///     in an <c>n</c>-dimensional space.
        ///   </para>
        ///   <para>
        ///     Used to enumerate blades of a fixed grade in dense iteration order.
        ///   </para>
        /// </summary>
        /// <param name="intValue">Integer to encode (must be non-negative).</param>
        /// <param name="digitsCount">Number of combinadic digits (= grade of the blade).</param>
        /// <returns>The corresponding index set.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown if <paramref name="intValue"/> is negative.
        /// </exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet EncodeUInt64AsCombinadic(int intValue, int digitsCount)
        {
            if (intValue < 0)
                throw new ArgumentOutOfRangeException(nameof(intValue),
                    "Combinadic integers must be non-negative.");

            return Create(((ulong)intValue).IndexToCombinadic(digitsCount), false);
        }

        /// <summary>
        /// 64-bit overload of <see cref="EncodeUInt64AsCombinadic(int, int)"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet EncodeUInt64AsCombinadic(ulong intValue, int digitsCount)
        {
            return Create(intValue.IndexToCombinadic(digitsCount), false);
        }

        #endregion

        // =================================================================================
        //                              INSTANCE STATE
        // =================================================================================

        #region Instance State

        /// <summary>
        ///   <para>
        ///     The underlying bit storage. Either a single <see cref="ulong"/> (when
        ///     <see cref="IndexBitSet.IsUInt64"/> is <c>true</c>) or a <c>ulong[]</c>
        ///     block array. Always accessed through this field for performance-critical
        ///     paths; never mutated.
        ///   </para>
        /// </summary>
        public readonly IndexBitSet Index;

        #endregion

        // =================================================================================
        //                              INSTANCE PROPERTIES
        // =================================================================================

        #region Instance Properties — Cardinality & Topology

        /// <summary>
        /// <c>true</c> if the set is empty (no indices). Equivalent to <c>Grade == 0</c>
        /// and to the scalar blade <c>1</c>.
        /// </summary>
        public bool IsEmptySet => Index.IsEmpty;

        /// <summary>
        /// <c>true</c> if the set is stored as a single <c>ulong</c> bitmask
        /// (i.e., every index &lt; 64). This is the high-performance fast path.
        /// </summary>
        public bool IsUInt64Set => Index.IsUInt64;

        /// <summary><c>true</c> if the set contains exactly one index (grade 1).</summary>
        public bool IsUnitSet => Count == 1;

        /// <summary><c>true</c> if the set contains exactly two indices (grade 2).</summary>
        public bool IsPairSet => Count == 2;

        /// <summary><c>true</c> if the set contains exactly three indices (grade 3).</summary>
        public bool IsTripletSet => Count == 3;

        /// <summary>
        ///   <para>
        ///     <c>true</c> if the set is sparse — i.e., the spread
        ///     <c>(LastIndex - FirstIndex + 1)</c> exceeds <see cref="Count"/>,
        ///     meaning at least one index in the range is missing.
        ///   </para>
        ///   <para>
        ///     Useful for choosing between dense vs sparse iteration strategies.
        ///   </para>
        /// </summary>
        public bool IsSparseSet => LastIndex - FirstIndex + 1 > Count;

        /// <summary>
        /// <c>true</c> if the set is dense — i.e., contains every integer in
        /// <c>[FirstIndex, LastIndex]</c>.
        /// </summary>
        public bool IsDenseSet => LastIndex - FirstIndex + 1 == Count;

        /// <summary>The smallest index in the set.</summary>
        public int FirstIndex => Index.FirstIndex;

        /// <summary>The largest index in the set.</summary>
        public int LastIndex => Index.LastIndex;

        /// <summary>
        ///   <para>
        ///     The number of indices in the set, equal to the grade of the basis blade.
        ///   </para>
        ///   <para>
        ///     <b>Note.</b> For an <c>n</c>-dimensional geometric algebra, the grade
        ///     satisfies <c>0 ≤ k ≤ n</c>, and there are <c>C(n, k)</c> distinct
        ///     blades of grade <c>k</c>.
        ///   </para>
        /// </summary>
        public int Count => Index.Count;

        /// <summary>
        ///   <para>
        ///     The grade of the basis blade (alias of <see cref="Count"/>).
        ///   </para>
        ///   <para>
        ///     Provided for code clarity when the geometric-algebra meaning is intended.
        ///   </para>
        /// </summary>
        public int Grade => Index.Count;

        /// <summary>
        ///   <para>
        ///     <c>true</c> if the grade is odd. Determines the sign of grade involution:
        ///     <c>^e_A = (-1)^|A| e_A</c>.
        ///   </para>
        /// </summary>
        public bool IsGradeOdd => (Count & 1) != 0;

        /// <summary>
        /// <c>true</c> if the grade is even. See <see cref="IsGradeOdd"/>.
        /// </summary>
        public bool IsGradeEven => (Count & 1) == 0;

        /// <summary>
        ///   <para>
        ///     Returns the index at the specified ordinal position within the sorted set.
        ///   </para>
        ///   <para>
        ///     For example, the set <c>{1, 4, 7}</c> has <c>this[0] == 1</c>,
        ///     <c>this[1] == 4</c>, <c>this[2] == 7</c>.
        ///   </para>
        /// </summary>
        /// <param name="index">Ordinal position (0-based).</param>
        /// <returns>The index at that position.</returns>
        public int this[int index] => Index[index];

        /// <summary>
        /// Convenience pair containing <see cref="FirstIndex"/> and <see cref="LastIndex"/>.
        /// Returns <c>(0, 0)</c> for the empty set (callers should check
        /// <see cref="IsEmptySet"/> first).
        /// </summary>
        public Pair<int> IndexRange => new(FirstIndex, LastIndex);

        /// <summary>
        ///   <para>
        ///     Returns the first two indices of the set as a pair. If the set has fewer
        ///     than two indices, the missing positions are filled with zeros.
        ///   </para>
        ///   <para>
        ///     <b>Implementation.</b> Uses <see cref="BitOperations.TrailingZeroCount"/>
        ///     to find set bits in <c>O(1)</c> on the UInt64 path. For block arrays,
        ///     scans blocks left-to-right until two bits are found.
        ///   </para>
        /// </summary>
        public Pair<int> FirstIndexPair
        {
            get
            {
                if (IsEmptySet) return new Pair<int>(0, 0);

                // Fast path: single-block storage.
                if (IsUInt64Set)
                {
                    ulong bp = Index.BitPattern;
                    int idx1 = BitOperations.TrailingZeroCount(bp);
                    bp &= bp - 1;
                    int idx2 = bp != 0 ? BitOperations.TrailingZeroCount(bp) : 0;
                    return new Pair<int>(idx1, idx2);
                }

                // Slow path: block-array storage.
                int first = 0, second = 0, found = 0;
                var blocks = Index.Blocks!;
                for (int i = 0; i < blocks.Length && found < 2; i++)
                {
                    ulong b = blocks[i];
                    while (b != 0 && found < 2)
                    {
                        int bit = BitOperations.TrailingZeroCount(b);
                        if (found == 0) first = (i * 64) + bit;
                        else second = (i * 64) + bit;
                        found++;
                        b &= b - 1;
                    }
                }
                return new Pair<int>(first, second);
            }
        }

        /// <summary>
        ///   <para>
        ///     Returns the first three indices of the set as a triplet. Missing positions
        ///     are filled with zeros.
        ///   </para>
        ///   <para>
        ///     Useful for fast extraction of <c>e_{a,b,c}</c> trivector signatures
        ///     without enumerating the full set.
        ///   </para>
        /// </summary>
        public Triplet<int> FirstIndexTriplet
        {
            get
            {
                if (IsEmptySet) return new Triplet<int>(0, 0, 0);

                // Fast path: single-block storage.
                if (IsUInt64Set)
                {
                    ulong bp = Index.BitPattern;
                    int idx1 = BitOperations.TrailingZeroCount(bp);
                    bp &= bp - 1;
                    int idx2 = bp != 0 ? BitOperations.TrailingZeroCount(bp) : 0;
                    if (bp != 0) bp &= bp - 1;
                    int idx3 = bp != 0 ? BitOperations.TrailingZeroCount(bp) : 0;
                    return new Triplet<int>(idx1, idx2, idx3);
                }

                // Slow path: block-array storage.
                int first = 0, second = 0, third = 0, found = 0;
                var blocks = Index.Blocks!;
                for (int i = 0; i < blocks.Length && found < 3; i++)
                {
                    ulong b = blocks[i];
                    while (b != 0 && found < 3)
                    {
                        int bit = BitOperations.TrailingZeroCount(b);
                        if (found == 0) first = (i * 64) + bit;
                        else if (found == 1) second = (i * 64) + bit;
                        else third = (i * 64) + bit;
                        found++;
                        b &= b - 1;
                    }
                }
                return new Triplet<int>(first, second, third);
            }
        }

        #endregion

        // =================================================================================
        //                              CONSTRUCTORS
        // =================================================================================

        #region Constructors

        /// <summary>
        /// Internal constructor used by all factory methods. Takes a fully-formed
        /// <see cref="IndexBitSet"/> as-is.
        /// </summary>
        /// <param name="storage">The pre-built bit storage.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal IndexSet(IndexBitSet storage)
        {
            Index = storage;
        }

        /// <summary>
        /// Convenience constructor that wraps a raw <c>ulong</c> bitmask.
        /// </summary>
        /// <param name="bitPattern">Bitmask where bit <c>i</c> set means index <c>i</c> in set.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal IndexSet(ulong bitPattern) : this(new IndexBitSet(bitPattern)) { }

        #endregion

        // =================================================================================
        //                          OPERATORS & CASTS
        // =================================================================================

        #region Operators & Casts — Conversion

        /// <summary>
        ///   <para>
        ///     Explicit conversion to <see cref="int"/> (signed 32-bit). Valid only if
        ///     the set fits in 31 bits (i.e., <c>LastIndex &lt; 31</c>), because the
        ///     high bit is reserved for the integer's sign.
        ///   </para>
        ///   <para>
        ///     Throws <see cref="InvalidOperationException"/> if the set cannot be
        ///     represented.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator int(IndexSet indexSet)
        {
            return indexSet.ToInt32();
        }

        /// <summary>
        /// Explicit conversion to <see cref="uint"/> (unsigned 32-bit). Valid only if
        /// <c>LastIndex &lt; 32</c>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator uint(IndexSet indexSet)
        {
            return indexSet.ToUInt32();
        }

        /// <summary>
        /// Explicit conversion to <see cref="long"/> (signed 64-bit). Valid only if
        /// <c>LastIndex &lt; 63</c>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator long(IndexSet indexSet)
        {
            return indexSet.ToInt64();
        }

        /// <summary>
        /// Explicit conversion to <see cref="ulong"/> (unsigned 64-bit). Valid only if
        /// the set is stored as a single UInt64 block.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator ulong(IndexSet indexSet)
        {
            return indexSet.ToUInt64();
        }

        /// <summary>
        ///   <para>
        ///     Explicit conversion from a non-negative <see cref="int"/> bitmask
        ///     to an <see cref="IndexSet"/>.
        ///   </para>
        ///   <para>
        ///     Negative integers are rejected: they would corrupt the index set
        ///     representation by sign-extension.
        ///   </para>
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown if <paramref name="indexSet"/> is negative.
        /// </exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IndexSet(int indexSet)
        {
            return indexSet < 0
                ? throw new ArgumentOutOfRangeException(nameof(indexSet),
                    "Negative integers cannot represent an index set bitmask.")
                : (indexSet == 0 ? EmptySet : CreateFromUInt32Pattern((uint)indexSet));
        }

        /// <summary>
        /// Explicit conversion from a <see cref="ulong"/> bitmask to an <see cref="IndexSet"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IndexSet(ulong indexSet)
        {
            return indexSet == 0UL ? EmptySet : CreateFromUInt64Pattern(indexSet);
        }

        #endregion

        #region Operators & Casts — Index Shifting

        /// <summary>
        ///   <para>
        ///     Left-shift operator: adds <paramref name="shift"/> to every index in
        ///     <paramref name="operand1"/>.
        ///   </para>
        ///   <para>
        ///     For example, <c>{1, 3} &lt;&lt; 2 = {3, 5}</c>.
        ///   </para>
        ///   <para>
        ///     <b>Use in GA.</b> Used to align blade indices when partitioning a space.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet operator <<(IndexSet operand1, int shift)
        {
            return operand1.ShiftIndices(shift);
        }

        /// <summary>
        /// Right-shift operator: subtracts <paramref name="shift"/> from every index.
        /// Throws if the result would contain negative indices.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet operator >>(IndexSet operand1, int shift)
        {
            return operand1.ShiftIndices(-shift);
        }

        #endregion

        #region Operators & Casts — Set Algebra

        /// <summary>
        /// Symmetric-difference operator: <c>operand1 ^ operand2</c> returns
        /// <c>operand1 Δ operand2</c> (the symmetric difference).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet operator ^(ulong operand1, IndexSet operand2)
        {
            return CreateFromUInt64Pattern(operand1).SetMerge(operand2);
        }

        /// <summary>
        /// Symmetric-difference operator (right-side ulong overload).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet operator ^(IndexSet operand1, ulong operand2)
        {
            return operand1.SetMerge(CreateFromUInt64Pattern(operand2));
        }

        /// <summary>
        /// Symmetric-difference operator for two <see cref="IndexSet"/> operands.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet operator ^(IndexSet operand1, IndexSet operand2)
        {
            return operand1.SetMerge(operand2);
        }

        /// <summary>
        /// Intersection operator: <c>operand1 &amp; operand2</c> returns
        /// <c>operand1 ∩ operand2</c>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet operator &(ulong operand1, IndexSet operand2)
        {
            return CreateFromUInt64Pattern(operand1).SetIntersect(operand2);
        }

        /// <summary>
        /// Intersection operator (right-side ulong overload).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet operator &(IndexSet operand1, ulong operand2)
        {
            return operand1.SetIntersect(CreateFromUInt64Pattern(operand2));
        }

        /// <summary>
        /// Intersection operator for two <see cref="IndexSet"/> operands.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet operator &(IndexSet operand1, IndexSet operand2)
        {
            return operand1.SetIntersect(operand2);
        }

        /// <summary>
        /// Union operator: <c>operand1 | operand2</c> returns <c>operand1 ∪ operand2</c>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet operator |(ulong operand1, IndexSet operand2)
        {
            return CreateFromUInt64Pattern(operand1).SetUnion(operand2);
        }

        /// <summary>
        /// Union operator (right-side ulong overload).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet operator |(IndexSet operand1, ulong operand2)
        {
            return operand1.SetUnion(CreateFromUInt64Pattern(operand2));
        }

        /// <summary>
        /// Union operator for two <see cref="IndexSet"/> operands.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet operator |(IndexSet operand1, IndexSet operand2)
        {
            return operand1.SetUnion(operand2);
        }

        /// <summary>
        /// Set-difference operator: <c>operand1 - operand2</c> returns
        /// <c>operand1 \ operand2</c>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet operator -(ulong operand1, IndexSet operand2)
        {
            return CreateFromUInt64Pattern(operand1).SetDifference(operand2);
        }

        /// <summary>
        /// Set-difference operator (right-side ulong overload).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet operator -(IndexSet operand1, ulong operand2)
        {
            return operand1.SetDifference(CreateFromUInt64Pattern(operand2));
        }

        /// <summary>
        /// Set-difference operator for two <see cref="IndexSet"/> operands.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet operator -(IndexSet operand1, IndexSet operand2)
        {
            return operand1.SetDifference(operand2);
        }

        #endregion

        #region Operators & Casts — Comparison

        /// <summary>
        /// Value-equality operator. Compares the underlying bitmasks block-by-block.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(IndexSet operand1, IndexSet operand2)
        {
            return operand1.Equals(operand2);
        }

        /// <summary>
        /// Value-inequality operator.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(IndexSet operand1, IndexSet operand2)
        {
            return !operand1.Equals(operand2);
        }

        /// <summary>
        ///   <para>
        ///     Greater-than operator using lexicographic ordering of the underlying
        ///     bitmask representation.
        ///   </para>
        ///   <para>
        ///     <b>Note.</b> This ordering is <i>not</i> the same as grade-then-lex
        ///     ordering; it is purely numeric on the bitmask.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator >(IndexSet operand1, IndexSet operand2)
        {
            return operand1.CompareTo(operand2) > 0;
        }

        /// <summary>
        /// Less-than operator (lexicographic).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator <(IndexSet operand1, IndexSet operand2)
        {
            return operand1.CompareTo(operand2) < 0;
        }

        /// <summary>
        /// Greater-than-or-equal operator.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator >=(IndexSet operand1, IndexSet operand2)
        {
            return operand1.CompareTo(operand2) >= 0;
        }

        /// <summary>
        /// Less-than-or-equal operator.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator <=(IndexSet operand1, IndexSet operand2)
        {
            return operand1.CompareTo(operand2) <= 0;
        }

        #endregion

        // =================================================================================
        //                  EQUALITY / HASH / COMPARISON / VALIDATION
        // =================================================================================

        #region Equality, Hash, Comparison, Validation

        /// <summary>
        /// Validates the internal storage. The invariant is: no trailing zero blocks,
        /// and either <see cref="IndexBitSet.IsUInt64"/> is <c>true</c> or
        /// <see cref="IndexBitSet.Blocks"/> is non-null and non-empty.
        /// </summary>
        /// <returns><c>true</c> if the storage is canonical.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsValid()
        {
            return Index.IsValid();
        }

        /// <summary>
        /// Determines whether the specified <see cref="object"/> is equal to this set.
        /// Returns <c>false</c> for null or non-<see cref="IndexSet"/> operands.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override bool Equals(object? obj)
        {
            return obj is IndexSet other && Equals(other);
        }

        /// <summary>
        /// Value-based equality: two index sets are equal iff they contain exactly
        /// the same indices (which, given canonical storage, is equivalent to
        /// bit-identical storage).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(IndexSet other)
        {
            return Index.Equals(other.Index);
        }

        /// <summary>
        ///   <para>
        ///     Hash code delegating to <see cref="IndexBitSet.GetHashCode"/>.
        ///   </para>
        ///   <para>
        ///     Equal sets produce equal hash codes (required for use as dictionary keys),
        ///     but the converse is not guaranteed.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode()
        {
            return Index.GetHashCode();
        }

        /// <summary>
        ///   <para>
        ///     Lexicographic comparison of two index sets by their underlying bit
        ///     representation. Blocks are compared from most-significant to
        ///     least-significant.
        ///   </para>
        ///   <para>
        ///     <b>Usage.</b> Sorting, ordered dictionaries, deterministic iteration.
        ///   </para>
        /// </summary>
        /// <param name="other">The set to compare against.</param>
        /// <returns>A signed integer indicating relative order.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int CompareTo(IndexSet other)
        {
            return Index.CompareTo(other.Index);
        }

        /// <summary>
        /// Alias of <see cref="Equals(IndexSet)"/> for clarity in set-theoretic contexts.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SetEquals(IndexSet other) => Equals(other);

        #endregion

        // =================================================================================
        //                  INDEX ACCESS, POSITION LOOKUP & ENUMERATION
        // =================================================================================

        #region Index Access, Position Lookup & Enumeration

        /// <summary>
        ///   <para>
        ///     Returns the 0-based ordinal position of <paramref name="index"/> in this
        ///     set — i.e., how many members of the set are strictly smaller than
        ///     <paramref name="index"/>.
        ///   </para>
        ///   <para>
        ///     For example, for <c>{1, 4, 7}</c>, the position of <c>4</c> is <c>1</c>.
        ///   </para>
        /// </summary>
        /// <param name="index">The index to locate.</param>
        /// <returns>The position if the index is in the set.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown if the index is not present.
        /// </exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetIndexPosition(int index)
        {
            int pos = TryGetIndexPosition(index);
            return pos >= 0 ? pos : throw new InvalidOperationException();
        }

        /// <summary>
        ///   <para>
        ///     Attempts to find the ordinal position of <paramref name="index"/> in the set.
        ///   </para>
        ///   <para>
        ///     <b>Performance.</b> On the UInt64 path this is <c>O(1)</c> using a
        ///     precomputed popcount of the low bits. On the block-array path it is
        ///     <c>O(L)</c> where <c>L = ceil(LastIndex / 64)</c>.
        ///   </para>
        /// </summary>
        /// <param name="index">The index to locate.</param>
        /// <returns>The position if found, else <c>-1</c>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int TryGetIndexPosition(int index)
        {
            return Index.TryGetIndexPosition(index);
        }

        /// <summary>
        /// Materializes the indices into a fresh <c>int[]</c> in ascending order.
        /// Allocates one array of length <see cref="Count"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int[] GetInternalIndexArray()
        {
            return GetIndices().ToArray();
        }

        /// <summary>
        ///   <para>
        ///     Returns a <see cref="ReadOnlySpan{T}"/> over the indices.
        ///   </para>
        ///   <para>
        ///     <b>Allocation note.</b> For UInt64 sets the span is over a stack-allocated
        ///     buffer (no allocation). For block-array sets, an array is allocated and
        ///     the span is over that array.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ReadOnlySpan<int> AsSpan()
        {
            return IsUInt64Set
                ? Index.BitPattern.GetSetBitPositionsAsSpan()
                : new ReadOnlySpan<int>(GetInternalIndexArray());
        }

        /// <summary>
        /// Returns a subset of the indices (by ordinal position) as a new index set.
        /// </summary>
        /// <param name="index">Starting ordinal position.</param>
        /// <param name="count">Number of indices to take.</param>
        /// <returns>A new index set with the selected indices, or <see cref="EmptySet"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet GetSubset(int index, int count)
        {
            return count == 0 ? EmptySet : Create(AsSpan().Slice(index, count));
        }

        /// <summary>
        ///   <para>
        ///     Lazily enumerates all indices in ascending order.
        ///   </para>
        ///   <para>
        ///     <b>Implementation.</b> Uses <see cref="BitOperations.TrailingZeroCount"/>
        ///     to extract each set bit in <c>O(1)</c>, giving total complexity
        ///     <c>O(Count)</c> on the UInt64 path.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IEnumerable<int> GetIndices()
        {
            return Index.GetIndices();
        }

        /// <summary>
        /// Lazily enumerates the indices mapped through <paramref name="indexMapFunc"/>.
        /// Useful for converting indices to other representations (e.g., basis-vector names).
        /// </summary>
        /// <typeparam name="T">Result type.</typeparam>
        /// <param name="indexMapFunc">Mapping function.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IEnumerable<T> GetIndices<T>(Func<int, T> indexMapFunc)
        {
            return GetIndices().Select(indexMapFunc);
        }

        /// <summary>
        /// Enumerates the indices in <b>descending</b> order. Useful for canonical
        /// re-orientation of blades.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IEnumerable<int> GetReversedIndices()
        {
            return GetIndices().Reverse();
        }

        /// <summary>
        /// Descending-order variant of <see cref="GetIndices{T}"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IEnumerable<T> GetReversedIndices<T>(Func<int, T> indexMapFunc)
        {
            return GetReversedIndices().Select(indexMapFunc);
        }

        /// <summary>
        ///   <para>
        ///     Enumerates each index of this set as a singleton (unit) <see cref="IndexSet"/>.
        ///   </para>
        ///   <para>
        ///     For example, <c>{1,4,7}.GetUnitSubsets()</c> yields <c>{1}, {4}, {7}</c>.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IEnumerable<IndexSet> GetUnitSubsets()
        {
            return GetIndices().Select(Unit);
        }

        /// <summary>
        ///   <para>
        ///     Returns an enumerator over the indices in ascending order, enabling
        ///     <c>foreach</c> syntax.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IEnumerator<int> GetEnumerator()
        {
            return GetIndices().GetEnumerator();
        }

        /// <summary>
        /// Non-generic enumerator for legacy compatibility.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        /// <summary>
        ///   <para>
        ///     Returns a string representation in the form
        ///     <c>&lt;a, b, c&gt;</c> (e.g., <c>&lt;1, 4, 7&gt;</c>).
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override string ToString()
        {
            return GetIndices().Select(i => i.ToString()).ConcatenateText(", ", "<", ">");
        }

        /// <summary>
        ///   <para>
        ///     Returns a mathematical set notation string, e.g., <c>{0, 2, 5}</c>
        ///     or <c>{}</c> for the empty set.
        ///   </para>
        /// </summary>
        public string ToSetString()
        {
            if (IsEmptySet) return "{}";
            return $"{{{string.Join(", ", GetIndices())}}}";
        }

        /// <summary>
        ///   <para>
        ///     Returns the binary string representation of the underlying bits,
        ///     big-endian: index 0 is the rightmost character, the highest set index
        ///     is the leftmost.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string ToBinaryString()
        {
            return Index.ToBinaryString();
        }

        #endregion

        // =================================================================================
        //                          SUBSETS & COMBINATORICS
        // =================================================================================

        #region Subsets & Combinatorics

        /// <summary>
        ///   <para>
        ///     Enumerates all <c>2^k</c> subsets of this index set in descending
        ///     combinatorial order (so the full set comes first and the empty set last).
        ///   </para>
        ///   <para>
        ///     <b>UInt64 path.</b> Uses Gosper's hack:
        ///     <c>sub = (sub - 1) &amp; mask</c> iterates through all submasks of
        ///     <paramref name="mask"/> in <c>O(1)</c> per step, with zero allocations.
        ///   </para>
        ///   <para>
        ///     <b>Block-array path.</b> Falls back to a binary counter over the indices.
        ///   </para>
        ///   <para>
        ///     <b>Complexity.</b> <c>O(2^k)</c> total enumerations, <c>O(1)</c> work
        ///     each on UInt64 path.
        ///   </para>
        /// </summary>
        /// <returns>An enumerable of all subsets.</returns>
        public IEnumerable<IndexSet> GetSubsets()
        {
            if (IsEmptySet)
            {
                yield return EmptySet;
                yield break;
            }

            if (IsUInt64Set)
            {
                // Gosper's hack: iterate every submask of `mask`, descending.
                ulong mask = Index.BitPattern;
                ulong sub = mask;
                do
                {
                    yield return CreateFromUInt64Pattern(sub);
                    sub = (sub - 1) & mask;
                } while (sub != mask); // wrap-around sentinel
            }
            else
            {
                // Fallback combinatorial counter for arbitrary-precision sets.
                int[] indices = GetInternalIndexArray();
                int subsetsCount = 1 << indices.Length;

                for (int i = subsetsCount - 1; i >= 0; i--)
                {
                    IndexSet currentSubset = EmptySet;
                    int temp = i;
                    int pos = 0;
                    while (temp > 0)
                    {
                        if ((temp & 1) != 0)
                            currentSubset = currentSubset.TryInsert(indices[pos]);
                        temp >>= 1;
                        pos++;
                    }
                    yield return currentSubset;
                }
            }
        }

        /// <summary>
        ///   <para>
        ///     Enumerates all subsets of exactly the given size.
        ///   </para>
        ///   <para>
        ///     <b>UInt64 path.</b> Uses the bit-twiddling
        ///     <see cref="BitPatternExtensions.GetSubBitPatternsOfSize"/> enumerator
        ///     based on Gosper's hack for fixed-Hamming-weight iteration.
        ///   </para>
        ///   <para>
        ///     <b>Block-array path.</b> Uses
        ///     <see cref="GetDistinctCombinations"/> as a fallback.
        ///   </para>
        /// </summary>
        /// <param name="size">The desired subset size.</param>
        public IEnumerable<IndexSet> GetSubsetsOfSize(int size)
        {
            if (IsUInt64Set)
            {
                foreach (var i in Index.BitPattern.GetSubBitPatternsOfSize(size))
                    yield return new IndexSet(i);
            }
            else
            {
                var indices = GetInternalIndexArray();
                if (size < 0 || size > indices.Length) yield break;
                if (size == 0) { yield return EmptySet; yield break; }
                if (size == indices.Length) { yield return this; yield break; }
                foreach (var subset in GetDistinctCombinations(indices, size))
                    yield return Create(subset);
            }
        }

        /// <summary>
        ///   <para>
        ///     Enumerates all subsets of size in the range <c>[0, maxSize]</c>.
        ///   </para>
        ///   <para>
        ///     This is the dense enumeration of all grades up to <paramref name="maxSize"/>,
        ///     used when iterating over a graded subspace of the algebra.
        ///   </para>
        /// </summary>
        /// <param name="maxSize">Maximum subset size (inclusive).</param>
        public IEnumerable<IndexSet> GetSubsetsOfSizeInRange(int maxSize)
        {
            if (IsUInt64Set)
            {
                foreach (var i in Index.BitPattern.GetSubBitPatternsOfSizeInRange(0, maxSize))
                    yield return new IndexSet(i);
            }
            else
            {
                var indices = GetInternalIndexArray();
                int k2 = Math.Min(maxSize, indices.Length);

                yield return EmptySet;

                // Prevent falling through and duplicating EmptySet when maxSize is 0.
                if (k2 == 0) yield break;

                for (var k = 1; k < k2; k++)
                {
                    foreach (var subset in GetDistinctCombinations(indices, k))
                        yield return Create(subset);
                }

                if (k2 == indices.Length)
                    yield return this;
                else
                    foreach (var subset in GetDistinctCombinations(indices, k2))
                        yield return Create(subset);
            }
        }

        /// <summary>
        /// Enumerates all subsets whose size lies in the inclusive range
        /// <c>[minSize, maxSize]</c>.
        /// </summary>
        /// <param name="minSize">Minimum subset size (inclusive).</param>
        /// <param name="maxSize">Maximum subset size (inclusive).</param>
        public IEnumerable<IndexSet> GetSubsetsOfSizeInRange(int minSize, int maxSize)
        {
            if (IsUInt64Set)
            {
                foreach (var i in Index.BitPattern.GetSubBitPatternsOfSizeInRange(minSize, maxSize))
                    yield return new IndexSet(i);
            }
            else
            {
                var indices = GetInternalIndexArray();
                int k1 = Math.Max(minSize, 0);
                int k2 = Math.Min(maxSize, indices.Length);

                // Fast exit for inverse ranges.
                if (k1 > k2) yield break;

                if (k1 == 0)
                {
                    yield return EmptySet;
                    // Increment k1 to prevent repeating the EmptySet evaluation later
                    // if k1 == k2 == 0.
                    k1 = 1;
                }

                // Re-evaluate after the increment.
                if (k1 > k2) yield break;

                for (var k = k1; k < k2; k++)
                {
                    foreach (var subset in GetDistinctCombinations(indices, k))
                        yield return Create(subset);
                }

                if (k2 == indices.Length)
                    yield return this;
                else
                    foreach (var subset in GetDistinctCombinations(indices, k2))
                        yield return Create(subset);
            }
        }

        #endregion

        // =================================================================================
        //                  BITMASK CONVERSIONS & COMBINADIC DECODING
        // =================================================================================

        #region Bitmask Conversions & Combinadic Decoding

        /// <summary>
        /// Converts the set to a 32-bit signed integer bitmask. Valid only if every
        /// index is &lt; 31.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown if the set does not fit in 31 bits.
        /// </exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int ToInt32()
        {
            return IsEmptySet
                ? 0
                : (IsUInt64Set && LastIndex < 31
                    ? (int)Index.BitPattern
                    : throw new InvalidOperationException());
        }

        /// <summary>
        /// Converts the set to a 32-bit unsigned integer bitmask. Valid only if every
        /// index is &lt; 32.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint ToUInt32()
        {
            return IsEmptySet
                ? 0
                : (IsUInt64Set && LastIndex < 32
                    ? (uint)Index.BitPattern
                    : throw new InvalidOperationException());
        }

        /// <summary>
        /// Converts the set to a 64-bit signed integer bitmask. Valid only if every
        /// index is &lt; 63.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long ToInt64()
        {
            return IsEmptySet
                ? 0
                : (IsUInt64Set && LastIndex < 63
                    ? (long)Index.BitPattern
                    : throw new InvalidOperationException());
        }

        /// <summary>
        /// Converts the set to a 64-bit unsigned integer bitmask. Valid only if the
        /// set is stored as a UInt64 block.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ulong ToUInt64()
        {
            return IsEmptySet ? 0 : (IsUInt64Set ? Index.BitPattern : throw new InvalidOperationException());
        }

        /// <summary>
        ///   <para>
        ///     Converts the set to a 128-bit unsigned integer bitmask. Valid only if
        ///     every index is &lt; 128.
        ///   </para>
        ///   <para>
        ///     <b>Assembly.</b> Block 0 occupies the low 64 bits; block 1 (if any)
        ///     occupies the high 64 bits.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public UInt128 ToUInt128()
        {
            if (IsEmptySet) return 0;
            if (IsUInt64Set) return Index.BitPattern;
            if (LastIndex < 128)
            {
                UInt128 res = Index.Blocks![0];
                if (Index.Blocks.Length > 1) res |= ((UInt128)Index.Blocks[1]) << 64;
                return res;
            }
            throw new InvalidOperationException();
        }

        /// <summary>
        ///   <para>
        ///     Attempts to retrieve the set as a 64-bit bitmask.
        ///   </para>
        ///   <para>
        ///     Returns <c>(false, 0)</c> if the set cannot fit in 64 bits.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (bool found, ulong bitPattern) TryGetUInt64()
        {
            return IsUInt64Set ? (true, Index.BitPattern) : (false, 0UL);
        }

        /// <summary>
        ///   <para>
        ///     Decodes this index set to its combinadic integer representation
        ///     (32-bit). The combinadic <c>(c_1, c_2, …, c_k)</c> of this set satisfies
        ///     <c>N = Σ C(c_i, i)</c> for <c>i = 1…k</c>.
        ///   </para>
        ///   <para>
        ///     This is the inverse of <see cref="EncodeUInt64AsCombinadic(int, int)"/>.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int DecodeCombinadicToInt32()
        {
            return (int)DecodeCombinadicToUInt64();
        }

        /// <summary>
        ///   <para>
        ///     Decodes this index set to its combinadic integer representation (64-bit).
        ///   </para>
        ///   <para>
        ///     <b>Algorithm.</b> Walk the set bits left to right; for the <c>k</c>-th
        ///     set bit at position <c>n</c>, add <c>C(n, k)</c> to the accumulator.
        ///   </para>
        ///   <para>
        ///     <b>Complexity.</b> <c>O(Count)</c> with <c>O(1)</c> per-iteration using
        ///     <see cref="BitOperations.TrailingZeroCount"/> on the UInt64 path.
        ///   </para>
        /// </summary>
        public ulong DecodeCombinadicToUInt64()
        {
            if (IsEmptySet) return 0;
            if (IsUnitSet) return (ulong)FirstIndex;

            ulong intValue = 0UL;
            if (IsUInt64Set)
            {
                var bp = Index.BitPattern;
                int k = 1;
                while (bp != 0)
                {
                    int n = BitOperations.TrailingZeroCount(bp);
                    intValue += n.GetBinomialCoefficient(k);
                    k++;
                    bp &= bp - 1;
                }
            }
            else
            {
                int k = 1;
                foreach (var index in GetIndices())
                {
                    intValue += index.GetBinomialCoefficient(k);
                    k++;
                }
            }
            return intValue;
        }

        #endregion

        // =================================================================================
        //                          SET MEMBERSHIP & RELATIONS
        // =================================================================================

        #region Set Membership & Relations

        /// <summary>
        ///   <para>
        ///     Determines whether this set contains <paramref name="index"/>.
        ///   </para>
        ///   <para>
        ///     <b>Complexity.</b> <c>O(1)</c> on the UInt64 path.
        ///   </para>
        /// </summary>
        /// <param name="index">Index to test.</param>
        /// <returns><c>true</c> if <paramref name="index"/> is in the set.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SetContains(int index)
        {
            return Index.IsBitSet(index);
        }

        /// <summary>
        /// Convenience alias of <see cref="SetContains"/> for set-theoretic style.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Contains(int index) => SetContains(index);

        /// <summary>
        /// Determines whether the set consists of exactly one index equal to
        /// <paramref name="index"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SetContainsSingleIndex(int index)
        {
            return Count == 1 && SetContains(index);
        }

        /// <summary>
        /// Determines whether this set is a subset of <paramref name="indexSet2"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SetIsSubsetOf(IndexSet indexSet2)
        {
            return indexSet2.Index.IsSupersetOf(Index);
        }

        /// <summary>
        /// Determines whether this set is a superset of <paramref name="indexSet2"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SetIsSupersetOf(IndexSet indexSet2)
        {
            return Index.IsSupersetOf(indexSet2.Index);
        }

        /// <summary>
        /// Alias of <see cref="SetIsSupersetOf"/> — does this set contain all indices
        /// of <paramref name="indexSet2"/>?
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SetContains(IndexSet indexSet2)
        {
            return Index.IsSupersetOf(indexSet2.Index);
        }

        /// <summary>
        /// Determines whether this set is a <b>proper</b> subset of <paramref name="other"/>
        /// (strict inclusion: this ⊊ other).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SetIsProperSubsetOf(IndexSet other)
        {
            return Index.IsProperSubsetOf(other.Index);
        }

        /// <summary>
        /// Determines whether this set is a <b>proper</b> superset of <paramref name="other"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SetIsProperSupersetOf(IndexSet other)
        {
            return Index.IsProperSupersetOf(other.Index);
        }

        /// <summary>
        /// Determines whether this set and <paramref name="other"/> are disjoint.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SetIsDisjoint(IndexSet other)
        {
            return Index.IsDisjoint(other.Index);
        }

        /// <summary>
        /// Determines whether this set contains all indices of <paramref name="other"/>
        /// (alias of <see cref="SetIsSupersetOf"/>).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SetContainsAll(IndexSet other)
        {
            return Index.IsSupersetOf(other.Index);
        }

        /// <summary>
        /// Determines whether this set shares at least one index with <paramref name="other"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SetContainsAny(IndexSet other)
        {
            return Index.Overlaps(other.Index);
        }

        /// <summary>
        /// Determines whether this set shares no indices with <paramref name="other"/>
        /// (alias of <see cref="SetIsDisjoint"/>).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SetContainsNone(IndexSet other)
        {
            return Index.IsDisjoint(other.Index);
        }

        /// <summary>
        /// Determines whether this set overlaps (shares at least one index with)
        /// <paramref name="indexSet2"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SetOverlaps(IndexSet indexSet2)
        {
            return Index.Overlaps(indexSet2.Index);
        }

        /// <summary>
        ///   <para>
        ///     Determines whether this set overlaps with a <see cref="HashSet{T}"/> of
        ///     indices. Chooses the smaller set as the iteration source for efficiency.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SetOverlaps(HashSet<int> indexSet2)
        {
            if (IsEmptySet || indexSet2.Count == 0) return false;

            // Iterate the smaller collection to minimize work.
            if (indexSet2.Count < Count)
            {
                foreach (var idx in indexSet2)
                {
                    if (SetContains(idx)) return true;
                }
                return false;
            }

            foreach (var idx in GetIndices())
            {
                if (indexSet2.Contains(idx)) return true;
            }
            return false;
        }

        /// <summary>
        /// Determines whether this set is disjoint from <paramref name="indexSet2"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SetDisjoint(IndexSet indexSet2)
        {
            return !SetOverlaps(indexSet2);
        }

        #endregion

        // =================================================================================
        //                          SET ALGEBRAIC OPERATIONS
        // =================================================================================

        #region Set Algebraic Operations

        /// <summary>
        ///   <para>
        ///     Maps every index through <paramref name="indexMapping"/> and returns the
        ///     distinct sorted result as a new <see cref="IndexSet"/>.
        ///   </para>
        ///   <para>
        ///     Used for relabeling blade coordinates when partitioning the algebra.
        ///   </para>
        /// </summary>
        /// <param name="indexMapping">A function from old index to new index.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet MapIndicesByValue(Func<int, int> indexMapping)
        {
            return IsEmptySet
                ? this
                : Create(GetIndices().Select(indexMapping).Distinct().OrderBy(i => i).ToArray());
        }

        /// <summary>
        /// Same as <see cref="MapIndicesByValue"/> but the mapping function also
        /// receives the 0-based ordinal position of the index within the sorted set.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet MapIndicesByOrderValue(Func<int, int, int> indexMapping)
        {
            return IsEmptySet
                ? this
                : Create(GetIndices().Select((index, order) => indexMapping(order, index))
                    .Distinct().OrderBy(i => i).ToArray());
        }

        /// <summary>
        ///   <para>
        ///     Shifts every index in the set by <paramref name="offset"/>.
        ///   </para>
        ///   <para>
        ///     Positive offsets shift indices upward; negative offsets downward. The
        ///     operation throws if any index would become negative.
        ///   </para>
        /// </summary>
        /// <param name="offset">Signed shift amount.</param>
        /// <exception cref="InvalidOperationException">
        /// Thrown if a right-shift would push an index below zero.
        /// </exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet ShiftIndices(int offset)
        {
            if (IsEmptySet || offset == 0) return this;

            // Preserve the original contract: throw if a right-shift drops indices below zero.
            if (offset < 0 && FirstIndex < -offset)
                throw new InvalidOperationException("Shift operation would result in negative indices.");

            return new IndexSet(Index.ShiftLeft(offset));
        }

        /// <summary>
        ///   <para>
        ///     Inserts <paramref name="index"/> into the set. The index must not already
        ///     be present and must be non-negative.
        ///   </para>
        ///   <para>
        ///     <b>Fast path.</b> For UInt64 storage and <c>index &lt; 64</c>, performs
        ///     a single bit test and OR with no allocation.
        ///   </para>
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown if <paramref name="index"/> is negative or already present.
        /// </exception>
        public IndexSet Insert(int index)
        {
            if (index < 0) throw new InvalidOperationException();

            // Hot path: cheap bit-test for the common case.
            if (IsUInt64Set && index < 64)
                return (Index.BitPattern & (1UL << index)) == 0
                    ? new IndexSet(Index.BitPattern | (1UL << index))
                    : throw new InvalidOperationException();

            if (SetContains(index)) throw new InvalidOperationException();
            return new IndexSet(Index.TryInsert(index));
        }

        /// <summary>
        /// Inserts <paramref name="index"/> if absent; returns this set otherwise.
        /// Never throws.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet TryInsert(int index)
        {
            return new IndexSet(Index.TryInsert(index));
        }

        /// <summary>
        /// Removes <paramref name="index"/> from the set. Throws if the index is absent.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown if <paramref name="index"/> is not in the set.
        /// </exception>
        public IndexSet Remove(int index)
        {
            if (!SetContains(index)) throw new InvalidOperationException();
            return new IndexSet(Index.TryRemove(index));
        }

        /// <summary>
        /// Removes <paramref name="index"/> if present; returns this set otherwise.
        /// Never throws.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet TryRemove(int index)
        {
            return new IndexSet(Index.TryRemove(index));
        }

        /// <summary>
        /// Returns a new index set with all indices strictly below <paramref name="index"/>
        /// removed.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet ClearIndicesBelow(int index)
        {
            return new IndexSet(Index.ClearBitsBelow(index));
        }

        /// <summary>
        /// Returns a new index set with all indices strictly above <paramref name="index"/>
        /// removed.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet ClearIndicesAbove(int index)
        {
            return new IndexSet(Index.ClearBitsAbove(index));
        }

        /// <summary>
        ///   <para>
        ///     Computes the complement of this set within the universe
        ///     <c>[0, LastIndex]</c>.
        ///   </para>
        ///   <para>
        ///     Returns this same instance if the set is empty.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet SetComplement()
        {
            return IsEmptySet ? this : new IndexSet(Index.BitwiseNot(LastIndex));
        }

        /// <summary>
        /// Computes the complement of this set within the universe <c>[0, maxIndex]</c>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet SetComplement(int maxIndex)
        {
            return new IndexSet(Index.BitwiseNot(maxIndex));
        }

        /// <summary>
        /// Intersection with a single index. Returns the singleton <c>{index}</c> if
        /// <paramref name="index2"/> is present; otherwise <see cref="EmptySet"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet SetIntersect(int index2)
        {
            return SetContains(index2) ? Unit(index2) : EmptySet;
        }

        /// <summary>
        /// Set intersection: <c>this ∩ <paramref name="indexSet2"/></c>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet SetIntersect(IndexSet indexSet2)
        {
            return new IndexSet(Index.BitwiseAnd(indexSet2.Index));
        }

        /// <summary>
        /// Alias of <see cref="SetIntersect(IndexSet)"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet Intersect(IndexSet other) => SetIntersect(other);

        /// <summary>
        /// Union with a single index. Same as <see cref="TryInsert"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet SetUnion(int index2)
        {
            return TryInsert(index2);
        }

        /// <summary>
        /// Set union: <c>this ∪ <paramref name="indexSet2"/></c>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet SetUnion(IndexSet indexSet2)
        {
            return new IndexSet(Index.BitwiseOr(indexSet2.Index));
        }

        /// <summary>
        /// Alias of <see cref="SetUnion(IndexSet)"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet Union(IndexSet other) => SetUnion(other);

        /// <summary>
        ///   <para>
        ///     Symmetric difference (XOR) with a single index: toggles the membership of
        ///     <paramref name="index2"/>.
        ///   </para>
        ///   <para>
        ///     Equivalent to <c>{this Δ {index2}}</c>.
        ///   </para>
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown if <paramref name="index2"/> is negative.
        /// </exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet SetMerge(int index2)
        {
            if (index2 < 0) throw new InvalidOperationException();

            return Index.IsBitSet(index2)
                ? new IndexSet(Index.TryRemove(index2))
                : new IndexSet(Index.TryInsert(index2));
        }

        /// <summary>
        /// Symmetric difference: <c>this Δ <paramref name="indexSet2"/></c>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet SetMerge(IndexSet indexSet2)
        {
            return new IndexSet(Index.BitwiseXor(indexSet2.Index));
        }

        /// <summary>
        /// Alias of <see cref="SetMerge(IndexSet)"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet SymmetricExcept(IndexSet other) => SetMerge(other);

        /// <summary>
        /// Difference with a single index (alias of <see cref="TryRemove"/>).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet SetDifference(int index2)
        {
            return TryRemove(index2);
        }

        /// <summary>
        /// Set difference: <c>this \ <paramref name="indexSet2"/></c>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet SetDifference(IndexSet indexSet2)
        {
            return new IndexSet(Index.BitwiseAndNot(indexSet2.Index));
        }

        /// <summary>
        /// Alias of <see cref="SetDifference(IndexSet)"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet Except(IndexSet other) => SetDifference(other);

        #endregion

        // =================================================================================
        //              SWAP-COUNT, MERGE OPERATIONS & GA SIGN COMPUTATION
        // =================================================================================

        #region Swap Count & Merge Operations

        /// <summary>
        ///   <para>
        ///     Computes the number of adjacent transpositions needed to sort the
        ///     concatenated index sequence of this set with itself, i.e., the number
        ///     of inversions within the set.
        ///   </para>
        ///   <para>
        ///     For a grade-<c>k</c> blade this is <c>k(k-1)/2</c> by direct count.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int SetCountSwapsWithSelf()
        {
            int k = Count;
            return (k * (k - 1)) >> 1;
        }

        /// <summary>
        ///   <para>
        ///     Computes the number of adjacent swaps required to merge this set with a
        ///     single index, i.e., to sort the concatenation of this set's indices
        ///     with <c>[index2]</c>.
        ///   </para>
        ///   <para>
        ///     Equivalent to <see cref="SetCountSwaps(IndexSet)"/> applied to the
        ///     unit set <c>{index2}</c>.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int SetCountSwaps(int index2)
        {
            return CalculateExactSwaps(this, Unit(index2));
        }

        /// <summary>
        /// Fused swap-and-XOR with a single index.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int SetCountSwaps(int index2, out IndexSet xorIndexSet)
        {
            return CalculateExactSwaps(this, Unit(index2), out xorIndexSet);
        }

        /// <summary>
        /// Fused swap, XOR, and AND with a single index.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int SetCountSwaps(int index2, out IndexSet xorIndexSet, out IndexSet andIndexSet)
        {
            return CalculateExactSwaps(this, Unit(index2), out xorIndexSet, out andIndexSet);
        }

        /// <summary>
        /// Computes the number of adjacent swaps required to merge this set with
        /// <paramref name="indexSet2"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int SetCountSwaps(IndexSet indexSet2)
        {
            return CalculateExactSwaps(this, indexSet2);
        }

        /// <summary>
        /// Fused swap-and-XOR with another index set.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int SetCountSwaps(IndexSet indexSet2, out IndexSet xorIndexSet)
        {
            return CalculateExactSwaps(this, indexSet2, out xorIndexSet);
        }

        /// <summary>
        /// Fused swap, XOR, and AND with another index set.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int SetCountSwaps(IndexSet indexSet2, out IndexSet xorIndexSet, out IndexSet andIndexSet)
        {
            return CalculateExactSwaps(this, indexSet2, out xorIndexSet, out andIndexSet);
        }

        /// <summary>
        ///   <para>
        ///     Merges with a single index, returning both the swap count and the
        ///     resulting symmetric-difference set.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (int swapCount, IndexSet xorIndexSet) SetMergeCountSwaps(int index2)
        {
            var swapCount = CalculateExactSwaps(this, Unit(index2), out var xorIndexSet);
            return (swapCount, xorIndexSet);
        }

        /// <summary>
        /// Merges with another index set, returning the swap count and resulting
        /// symmetric-difference set.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (int swapCount, IndexSet mergedIndexSet) SetMergeCountSwaps(IndexSet indexSet2)
        {
            var swapCount = CalculateExactSwaps(this, indexSet2, out var xorIndexSet);
            return (swapCount, xorIndexSet);
        }

        /// <summary>
        ///   <para>
        ///     Merges with a single index, additionally tracking the common
        ///     (intersection) set.
        ///   </para>
        ///   <para>
        ///     Used by outer-product sign computations where a non-trivial common set
        ///     forces the result to be zero.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (int swapCount, IndexSet xorIndexSet, IndexSet andIndexSet) SetMergeCountSwapsTrackCommon(int index2)
        {
            var swapCount = CalculateExactSwaps(this, Unit(index2), out var xorIndexSet, out var andIndexSet);
            return (swapCount, xorIndexSet, andIndexSet);
        }

        /// <summary>
        /// Merges with another index set, additionally tracking the common set.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (int swapCount, IndexSet mergedIndexSet, IndexSet commonIndexSet)
            SetMergeCountSwapsTrackCommon(IndexSet indexSet2)
        {
            var swapCount = CalculateExactSwaps(this, indexSet2, out var xorIndexSet, out var andIndexSet);
            return (swapCount, xorIndexSet, andIndexSet);
        }

        /// <summary>
        ///   <para>
        ///     Splits the set into the first index (as a unit set) and the remaining set.
        ///   </para>
        ///   <para>
        ///     For example, <c>{1, 4, 7}</c> splits into <c>({1}, {4, 7})</c>.
        ///   </para>
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown if the set is empty.
        /// </exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (IndexSet unitIndexSet, IndexSet remainingIndexSet) SplitByFirstIndex()
        {
            if (IsEmptySet)
                throw new InvalidOperationException("Cannot split an empty set.");

            int firstIndex = FirstIndex;
            return (Unit(firstIndex), new IndexSet(Index.TryRemove(firstIndex)));
        }

        /// <summary>
        ///   <para>
        ///     Splits the set into the last index (as a unit set) and the remaining set.
        ///   </para>
        ///   <para>
        ///     For example, <c>{1, 4, 7}</c> splits into <c>({7}, {1, 4})</c>.
        ///   </para>
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown if the set is empty.
        /// </exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (IndexSet unitIndexSet, IndexSet remainingIndexSet) SplitByLastIndex()
        {
            if (IsEmptySet)
                throw new InvalidOperationException("Cannot split an empty set.");

            int lastIndex = LastIndex;
            return (Unit(lastIndex), new IndexSet(Index.TryRemove(lastIndex)));
        }

        #endregion

        // =================================================================================
        //                  GEOMETRIC ALGEBRA SIGN & PRODUCT COMPUTATION
        // =================================================================================

        #region Geometric Algebra — Products and Signs

        /// <summary>
        ///   <para>
        ///     Returns the sign factor <c>(±1)</c> of the Euclidean geometric product
        ///     <c>e_A · e_B</c>.
        ///   </para>
        ///   <para>
        ///     <b>Mathematical definition.</b>
        ///     <c>e_A · e_B = (-1)^s · e_{A Δ B}</c>, where <c>s</c> is the number of
        ///     adjacent swaps needed to sort the concatenated sequence
        ///     <c>(A, B)</c>.
        ///   </para>
        ///   <para>
        ///     <b>Implementation.</b> Delegates to <see cref="SetCountSwaps(IndexSet)"/>
        ///     and tests the parity bit.
        ///   </para>
        /// </summary>
        /// <param name="other">The other blade index set.</param>
        /// <returns>
        /// <see cref="IntegerSign.Positive"/> if <c>s</c> is even,
        /// <see cref="IntegerSign.Negative"/> otherwise.
        /// </returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IntegerSign EGpSign(IndexSet other)
        {
            return SetCountSwaps(other).IsEven()
                ? IntegerSign.Positive
                : IntegerSign.Negative;
        }

        /// <summary>
        ///   <para>
        ///     Returns both the sign and the resulting blade of the Euclidean
        ///     geometric product <c>e_A · e_B = sign · e_{A Δ B}</c>.
        ///   </para>
        ///   <para>
        ///     <b>Fused.</b> Computes sign and XOR in a single pass via
        ///     <see cref="CalculateExactSwaps(IndexSet, IndexSet, out IndexSet)"/>.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (IntegerSign, IndexSet) EGp(IndexSet other)
        {
            var sign = SetCountSwaps(other, out var xorIndexSet).IsEven()
                ? IntegerSign.Positive
                : IntegerSign.Negative;

            return (sign, xorIndexSet);
        }

        /// <summary>
        ///   <para>
        ///     Returns the sign of the outer (wedge) product <c>e_A ∧ e_B</c>.
        ///   </para>
        ///   <para>
        ///     <b>Definition.</b> <c>e_A ∧ e_B = 0</c> if <c>A ∩ B ≠ ∅</c>
        ///     (the blades share a vector); otherwise <c>e_A ∧ e_B = e_A · e_B</c>.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IntegerSign OpSign(IndexSet other)
        {
            return SetOverlaps(other) ? IntegerSign.Zero : EGpSign(other);
        }

        /// <summary>
        /// Returns both the sign and the resulting blade of the outer product.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (IntegerSign, IndexSet) Op(IndexSet other)
        {
            return SetOverlaps(other) ? (IntegerSign.Zero, EmptySet) : EGp(other);
        }

        /// <summary>
        ///   <para>
        ///     Returns the sign of the Euclidean left contraction
        ///     <c>e_A ⌋ e_B</c>.
        ///   </para>
        ///   <para>
        ///     <b>Definition.</b> <c>e_A ⌋ e_B = 0</c> if <c>A ⊄ B</c>;
        ///     otherwise <c>e_A ⌋ e_B = e_A · e_B</c> (since <c>A ⊂ B</c> implies
        ///     <c>A Δ B = B \ A</c>).
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IntegerSign ELcpSign(IndexSet other)
        {
            return !SetIsSubsetOf(other) ? IntegerSign.Zero : EGpSign(other);
        }

        /// <summary>
        /// Returns both the sign and the resulting blade of the left contraction.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (IntegerSign, IndexSet) ELcp(IndexSet other)
        {
            return !SetIsSubsetOf(other) ? (IntegerSign.Zero, EmptySet) : EGp(other);
        }

        /// <summary>
        ///   <para>
        ///     Returns the sign of the Euclidean right contraction
        ///     <c>e_A ⌊ e_B</c>.
        ///   </para>
        ///   <para>
        ///     <b>Definition.</b> <c>e_A ⌊ e_B = 0</c> if <c>B ⊄ A</c>;
        ///     otherwise <c>e_A ⌊ e_B = e_A · e_B</c>.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IntegerSign ERcpSign(IndexSet other)
        {
            return !SetIsSupersetOf(other) ? IntegerSign.Zero : EGpSign(other);
        }

        /// <summary>
        /// Returns both the sign and the resulting blade of the right contraction.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (IntegerSign, IndexSet) ERcp(IndexSet other)
        {
            return !SetIsSupersetOf(other) ? (IntegerSign.Zero, EmptySet) : EGp(other);
        }

        /// <summary>
        ///   <para>
        ///     Returns the sign of the Euclidean scalar product
        ///     <c>&lt;e_A, e_B&gt;_0</c>.
        ///   </para>
        ///   <para>
        ///     <b>Definition.</b> The scalar product is <c>0</c> unless <c>A == B</c>;
        ///     in that case it equals <c>(-1)^(k(k-1)/2)</c> where <c>k = |A|</c>.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IntegerSign ESpSign(IndexSet other)
        {
            if (!Equals(other)) return IntegerSign.Zero;
            // (-1)^(k(k-1)/2): test bit 1 of k(k-1)/2 == (k & 2) != 0.
            return (Count & 2) == 0 ? IntegerSign.Positive : IntegerSign.Negative;
        }

        /// <summary>
        /// Returns both the sign and the (always-empty) resulting blade of the
        /// scalar product.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (IntegerSign, IndexSet) ESp(IndexSet other)
        {
            var sign = ESpSign(other);
            return (sign, EmptySet);
        }

        /// <summary>
        ///   <para>
        ///     Returns the sign factor for the grade-reversal operation
        ///     <c>~e_A</c> (which reverses the order of the wedge factors).
        ///   </para>
        ///   <para>
        ///     <b>Formula.</b> <c>~e_A = (-1)^(k(k-1)/2) · e_A</c>.
        ///   </para>
        ///   <para>
        ///     <b>Effect.</b> Reverses signs for grades <c>2, 3</c> (mod 4 cycle).
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IntegerSign ReverseSign()
        {
            return (Count & 2) == 0 ? IntegerSign.Positive : IntegerSign.Negative;
        }

        /// <summary>
        ///   <para>
        ///     Returns the sign factor for grade involution
        ///     <c>^e_A</c> (which negates each grade-1 vector).
        ///   </para>
        ///   <para>
        ///     <b>Formula.</b> <c>^e_A = (-1)^k · e_A</c>.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IntegerSign GradeInvolutionSign()
        {
            return (Count & 1) == 0 ? IntegerSign.Positive : IntegerSign.Negative;
        }

        /// <summary>
        ///   <para>
        ///     Returns the sign factor for Clifford conjugation
        ///     <c>†e_A = ^(~e_A) = ~(^e_A)</c>.
        ///   </para>
        ///   <para>
        ///     <b>Formula.</b> <c>†e_A = (-1)^(k(k+1)/2) · e_A</c>.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IntegerSign CliffordConjugateSign()
        {
            return ((Count + 1) & 2) == 0 ? IntegerSign.Positive : IntegerSign.Negative;
        }

        /// <summary>
        ///   <para>
        ///     Computes the anti-commutator sign for the product of two blades.
        ///   </para>
        ///   <para>
        ///     <b>Definition.</b> The anti-commutator is
        ///     <c>(e_A e_B + e_B e_A)/2</c>. Its sign relative to <c>e_{A∪B}</c>
        ///     (assuming <c>A ∩ B = ∅</c>) is <c>(-1)^(|A|·|B|)</c>.
        ///   </para>
        ///   <para>
        ///     Returns <see cref="IntegerSign.Positive"/> if the blades commute;
        ///     <see cref="IntegerSign.Negative"/> if they anti-commute.
        ///   </para>
        /// </summary>
        /// <param name="other">The other blade index set.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IntegerSign AntiCommutatorSign(IndexSet other)
        {
            int gradeProduct = Count * other.Count;
            return (gradeProduct & 1) == 0 ? IntegerSign.Positive : IntegerSign.Negative;
        }

        /// <summary>
        ///   <para>
        ///     Computes the commutator sign
        ///     <c>(e_A e_B − e_B e_A)/2</c>.
        ///   </para>
        ///   <para>
        ///     <b>Definition.</b> The commutator vanishes (sign = 0) when
        ///     <c>(-1)^(|A|·|B|) = +1</c>; otherwise it equals <c>±e_A e_B</c>.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IntegerSign CommutatorSign(IndexSet other)
        {
            int gradeProduct = Count * other.Count;
            if ((gradeProduct & 1) == 0)
                return IntegerSign.Zero;
            return EGpSign(other);
        }

        /// <summary>
        ///   <para>
        ///     Computes the regressive product (meet) sign and blade for two blades
        ///     in a space of dimension <paramref name="spaceDimension"/>.
        ///   </para>
        ///   <para>
        ///     <b>Definition.</b> <c>A ∨ B = *((*A) ∧ (*B))</c> where <c>*X</c>
        ///     is the Hodge dual within <c>[0, spaceDimension)</c>.
        ///   </para>
        ///   <para>
        ///     <b>Sign accounting.</b> Each dual contributes a factor
        ///     <c>(-1)^(grade·(n−grade))</c>.
        ///   </para>
        /// </summary>
        /// <param name="other">The other blade index set.</param>
        /// <param name="spaceDimension">Dimension of the ambient space.</param>
        /// <returns>The sign and resulting index set of the regressive product.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (IntegerSign sign, IndexSet result) RegressiveProduct(
            IndexSet other,
            int spaceDimension)
        {
            // Dual: A* = complement of A in [0, spaceDimension).
            var dualA = SetComplement(spaceDimension - 1);
            var dualB = other.SetComplement(spaceDimension - 1);

            var (opSign, opResult) = dualA.Op(dualB);
            if (opSign == IntegerSign.Zero)
                return (IntegerSign.Zero, EmptySet);

            var result = opResult.SetComplement(spaceDimension - 1);

            // Additional sign from dual operations: (-1)^(grade·(n-grade)) for each dual.
            int dualSignA = Count * (spaceDimension - Count);
            int dualSignB = other.Count * (spaceDimension - other.Count);
            int totalDualSign = dualSignA + dualSignB;

            var finalSign = ((totalDualSign & 1) == 0)
                ? opSign
                : (opSign == IntegerSign.Positive ? IntegerSign.Negative : IntegerSign.Positive);

            return (finalSign, result);
        }

        /// <summary>
        ///   <para>
        ///     Computes the sandwich product <c>e_A · e_B · e_A</c> sign and blade
        ///     for unit blades <c>A</c> (used for versor-sandwich transformations
        ///     such as reflections and rotations).
        ///   </para>
        ///   <para>
        ///     <b>Implementation.</b> Two geometric-product evaluations are chained.
        ///   </para>
        /// </summary>
        /// <param name="bladeA">The blade performing the sandwich.</param>
        /// <param name="bladeB">The blade being transformed.</param>
        /// <returns>The sign and resulting index set of the sandwich product.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static (IntegerSign sign, IndexSet result) SandwichProduct(
            IndexSet bladeA,
            IndexSet bladeB)
        {
            // First: e_A · e_B.
            var (sign1, ab) = bladeA.EGp(bladeB);
            // Then: (e_A · e_B) · e_A.
            var (sign2, result) = ab.EGp(bladeA);

            var totalSign = (sign1 == sign2) ? IntegerSign.Positive : IntegerSign.Negative;
            return (totalSign, result);
        }

        #endregion

        // =================================================================================
        //                  RANGE EDITING OPERATIONS
        // =================================================================================

        #region Range Editing Operations

        /// <summary>
        /// Keeps only indices in the range <c>[start, start + count - 1]</c>. All
        /// indices outside the range are removed.
        /// </summary>
        /// <param name="start">Inclusive lower bound of the range.</param>
        /// <param name="count">Number of index positions in the range.</param>
        /// <returns>A new index set with only indices within the range.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet KeepIndicesInRange(int start, int count)
        {
            return new IndexSet(Index.KeepBitsInRange(start, count));
        }

        /// <summary>
        /// Removes all indices in the range <c>[start, start + count - 1]</c>.
        /// Indices outside the range are preserved.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet ClearIndicesInRange(int start, int count)
        {
            return new IndexSet(Index.ClearBitsInRange(start, count));
        }

        /// <summary>
        /// Sets all indices in the range <c>[start, start + count - 1]</c>.
        /// Existing indices outside the range are preserved.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet SetIndicesInRange(int start, int count)
        {
            return new IndexSet(Index.SetBitsInRange(start, count));
        }

        /// <summary>
        /// Toggles all indices in the range <c>[start, start + count - 1]</c>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet ToggleIndicesInRange(int start, int count)
        {
            return new IndexSet(Index.ToggleBitsInRange(start, count));
        }

        /// <summary>
        /// Counts the number of set indices within the range
        /// <c>[start, start + count - 1]</c>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int CountSetIndicesInRange(int start, int count)
        {
            return Index.CountSetBitsInRange(start, count);
        }

        /// <summary>
        /// Determines whether the range <c>[start, start + count - 1]</c> contains
        /// no set indices.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsRangeEmpty(int start, int count)
        {
            return Index.IsRangeEmpty(start, count);
        }

        /// <summary>
        /// Determines whether every index in the range
        /// <c>[start, start + count - 1]</c> is set.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsRangeFull(int start, int count)
        {
            return Index.IsRangeFull(start, count);
        }

        #endregion

        // =================================================================================
        //                          BIT SEARCH OPERATIONS
        // =================================================================================

        #region Bit Search Operations

        /// <summary>
        /// Finds the first set index at or after <paramref name="startIndex"/>.
        /// Returns <c>-1</c> if no further set indices exist.
        /// </summary>
        /// <param name="startIndex">Inclusive lower search bound.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetNextSetIndex(int startIndex)
        {
            return Index.GetNextSetBit(startIndex);
        }

        /// <summary>
        /// Finds the first clear (absent) index at or after <paramref name="startIndex"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetNextClearIndex(int startIndex)
        {
            return Index.GetNextClearBit(startIndex);
        }

        /// <summary>
        /// Finds the last set index at or before <paramref name="startIndex"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetPreviousSetIndex(int startIndex)
        {
            return Index.GetPreviousSetBit(startIndex);
        }

        /// <summary>
        /// Finds the last clear (absent) index at or before <paramref name="startIndex"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetPreviousClearIndex(int startIndex)
        {
            return Index.GetPreviousClearBit(startIndex);
        }

        /// <summary>
        /// Tries to find the first set index at or after <paramref name="startIndex"/>.
        /// </summary>
        /// <returns><c>true</c> if found; <paramref name="index"/> receives the value.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryGetNextSetIndex(int startIndex, out int index)
        {
            return Index.TryGetNextSetBit(startIndex, out index);
        }

        /// <summary>
        /// Tries to find the first clear index at or after <paramref name="startIndex"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryGetNextClearIndex(int startIndex, out int index)
        {
            return Index.TryGetNextClearBit(startIndex, out index);
        }

        /// <summary>
        /// Tries to find the last set index at or before <paramref name="startIndex"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryGetPreviousSetIndex(int startIndex, out int index)
        {
            return Index.TryGetPreviousSetBit(startIndex, out index);
        }

        /// <summary>
        /// Tries to find the last clear index at or before <paramref name="startIndex"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryGetPreviousClearIndex(int startIndex, out int index)
        {
            return Index.TryGetPreviousClearBit(startIndex, out index);
        }

        /// <summary>
        /// Tries to get the first (smallest) index in the set.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryGetFirstIndex(out int index)
        {
            return Index.TryGetFirstIndex(out index);
        }

        /// <summary>
        /// Tries to get the last (largest) index in the set.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryGetLastIndex(out int index)
        {
            return Index.TryGetLastIndex(out index);
        }

        /// <summary>
        /// Tries to get the index at a given ordinal position in the sorted set.
        /// </summary>
        /// <param name="ordinal">0-based position.</param>
        /// <param name="index">Receives the value.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryGetIndexAt(int ordinal, out int index)
        {
            return Index.TryGetIndexAt(ordinal, out index);
        }

        /// <summary>
        /// Tries to get the ordinal position of a given index in the sorted set.
        /// </summary>
        /// <param name="index">Index to locate.</param>
        /// <param name="position">Receives the position.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryGetPosition(int index, out int position)
        {
            return Index.TryGetPosition(index, out position);
        }

        #endregion

        // =================================================================================
        //          ZERO-ALLOCATION CARDINALITY & SIMILARITY QUERIES
        // =================================================================================

        #region Zero-Allocation Cardinality & Similarity Queries

        /// <summary>
        ///   <para>
        ///     Computes <c>|this ∩ other|</c> without allocating an intermediate
        ///     intersection set.
        ///   </para>
        ///   <para>
        ///     <b>Algorithm.</b> ANDs the underlying blocks and accumulates the
        ///     popcount of each block.
        ///   </para>
        /// </summary>
        /// <param name="other">The other index set.</param>
        /// <returns>The count of shared indices.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int IntersectCount(IndexSet other)
        {
            return Index.IntersectCount(other.Index);
        }

        /// <summary>
        /// Computes <c>|this ∪ other|</c> without allocating an intermediate set.
        /// Uses the inclusion-exclusion identity:
        /// <c>|A ∪ B| = |A| + |B| − |A ∩ B|</c>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int UnionCount(IndexSet other)
        {
            return Index.UnionCount(other.Index);
        }

        /// <summary>
        ///   <para>
        ///     Computes the Hamming distance <c>|A Δ B|</c> without allocating an
        ///     intermediate set.
        ///   </para>
        ///   <para>
        ///     <b>Algorithm.</b> XORs the blocks and sums popcounts.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int HammingDistance(IndexSet other)
        {
            return Index.HammingDistance(other.Index);
        }

        /// <summary>
        ///   <para>
        ///     Jaccard similarity: <c>|A ∩ B| / |A ∪ B|</c>.
        ///   </para>
        ///   <para>
        ///     Returns <c>1.0</c> if both sets are empty (convention).
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double JaccardSimilarity(IndexSet other)
        {
            return Index.JaccardSimilarity(other.Index);
        }

        /// <summary>
        ///   <para>
        ///     Overlap coefficient: <c>|A ∩ B| / min(|A|, |B|)</c>.
        ///   </para>
        ///   <para>
        ///     Returns <c>0.0</c> if the smaller set is empty.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double OverlapCoefficient(IndexSet other)
        {
            return Index.OverlapCoefficient(other.Index);
        }

        #endregion

        // =================================================================================
        //                      ORDINAL SLICING OPERATIONS
        // =================================================================================

        #region Ordinal Slicing Operations

        /// <summary>
        ///   <para>
        ///     Takes the first <paramref name="count"/> indices by ordinal position.
        ///   </para>
        ///   <para>
        ///     If <paramref name="count"/> ≥ <see cref="Count"/>, returns this set
        ///     unchanged.
        ///   </para>
        /// </summary>
        /// <param name="count">Number of leading indices to keep.</param>
        /// <returns>A new index set with at most <paramref name="count"/> smallest indices.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet Take(int count)
        {
            return new IndexSet(Index.Take(count));
        }

        /// <summary>
        /// Skips the first <paramref name="count"/> indices by ordinal position.
        /// If <paramref name="count"/> ≥ <see cref="Count"/>, returns <see cref="EmptySet"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet Skip(int count)
        {
            return new IndexSet(Index.Skip(count));
        }

        /// <summary>
        ///   <para>
        ///     Computes the rank of an index: the number of set indices strictly
        ///     less than <paramref name="index"/>.
        ///   </para>
        ///   <para>
        ///     <b>Complementarity.</b> This is the inverse of the indexer
        ///     <see cref="this[int]"/>: <c>this[Rank(i)] == i</c> whenever <c>i</c> is in
        ///     the set.
        ///   </para>
        /// </summary>
        /// <param name="index">Upper-bound index (exclusive).</param>
        /// <returns>The number of indices in this set strictly smaller than
        /// <paramref name="index"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Rank(int index)
        {
            return Index.Rank(index);
        }

        #endregion

        // =================================================================================
        //                  CONTIGUOUS RANGE ENUMERATION
        // =================================================================================

        #region Contiguous Range Enumeration

        /// <summary>
        ///   <para>
        ///     Enumerates contiguous sequences of set indices as
        ///     <c>(Start, Length)</c> pairs.
        ///   </para>
        ///   <para>
        ///     For example, <c>{1, 2, 3, 7, 8}</c> yields <c>(1, 3)</c> and <c>(7, 2)</c>.
        ///   </para>
        /// </summary>
        /// <returns>An enumerable of contiguous range tuples.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IEnumerable<(int Start, int Length)> GetContiguousRanges()
        {
            return Index.GetContiguousRanges();
        }

        /// <summary>
        ///   <para>
        ///     Enumerates contiguous zero-index ranges inside the finite universe
        ///     <c>[0, universeLength)</c>. These are the "gaps" in the set within
        ///     the given universe.
        ///   </para>
        /// </summary>
        /// <param name="universeLength">The size of the universe to scan.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IEnumerable<(int Start, int Length)> GetZeroRanges(int universeLength)
        {
            return Index.GetZeroRanges(universeLength);
        }

        #endregion

        // =================================================================================
        //                  LINQ-LIKE PREDICATE OPERATIONS
        // =================================================================================

        #region LINQ-like Predicate Operations

        /// <summary>
        /// Determines whether any index in the set satisfies
        /// <paramref name="predicate"/>. Returns <c>false</c> for empty sets.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Any(Func<int, bool> predicate)
        {
            return Index.Any(predicate);
        }

        /// <summary>
        ///   <para>
        ///     Determines whether all indices in the set satisfy
        ///     <paramref name="predicate"/>.
        ///   </para>
        ///   <para>
        ///     Returns <c>true</c> for empty sets (vacuous truth).
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool All(Func<int, bool> predicate)
        {
            return Index.All(predicate);
        }

        /// <summary>
        /// Invokes <paramref name="action"/> for every index in the set, in ascending order.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ForEach(Action<int> action)
        {
            Index.ForEach(action);
        }

        /// <summary>
        /// Returns a new index set containing only the indices that satisfy
        /// <paramref name="predicate"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet Where(Func<int, bool> predicate)
        {
            return new IndexSet(Index.Where(predicate));
        }

        /// <summary>
        ///   <para>
        ///     Projects each index through <paramref name="selector"/> and returns
        ///     the resulting set (with duplicates collapsed automatically).
        ///   </para>
        /// </summary>
        /// <param name="selector">The projection function.</param>
        /// <returns>A new index set with projected indices.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown if any projected index is negative.
        /// </exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet SelectIndices(Func<int, int> selector)
        {
            return new IndexSet(Index.Select(selector));
        }

        #endregion

        // =================================================================================
        //                  ELEMENT SELECTION FROM COLLECTIONS
        // =================================================================================

        #region Element Selection from Collections

        /// <summary>
        ///   <para>
        ///     Copies elements from <paramref name="source"/> whose indices are set
        ///     in this index set into <paramref name="destination"/>.
        ///   </para>
        ///   <para>
        ///     Only indices within the source length are considered.
        ///   </para>
        /// </summary>
        /// <typeparam name="T">Element type.</typeparam>
        /// <returns>The number of elements actually copied.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int CopyBySetBitsTo<T>(IReadOnlyList<T> source, Span<T> destination)
        {
            return Index.CopyByOneBitsTo(source, destination);
        }

        /// <summary>
        /// Span overload of <see cref="CopyBySetBitsTo{T}(IReadOnlyList{T}, Span{T})"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int CopyBySetBitsTo<T>(ReadOnlySpan<T> source, Span<T> destination)
        {
            return Index.CopyByOneBitsTo(source, destination);
        }

        /// <summary>
        /// Copies elements whose indices are <b>not</b> set in this index set.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int CopyByClearBitsTo<T>(IReadOnlyList<T> source, Span<T> destination)
        {
            return Index.CopyByZeroBitsTo(source, destination);
        }

        /// <summary>
        /// Span overload of <see cref="CopyByClearBitsTo{T}(IReadOnlyList{T}, Span{T})"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int CopyByClearBitsTo<T>(ReadOnlySpan<T> source, Span<T> destination)
        {
            return Index.CopyByZeroBitsTo(source, destination);
        }

        /// <summary>
        /// Returns a new array containing source elements whose indices are set.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T[] FilterBySetBits<T>(IReadOnlyList<T> source)
        {
            return Index.FilterByOneBits(source);
        }

        /// <summary>
        /// Returns a new array containing source elements whose indices are <b>not</b> set.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T[] FilterByClearBits<T>(IReadOnlyList<T> source)
        {
            return Index.FilterByZeroBits(source);
        }

        #endregion

        // =================================================================================
        //                          ROTATION OPERATIONS
        // =================================================================================

        #region Rotation Operations

        /// <summary>
        ///   <para>
        ///     Rotates indices left by <paramref name="offset"/> positions within the
        ///     finite universe <c>[0, bitLength - 1]</c>.
        ///   </para>
        ///   <para>
        ///     For example, <c>{0, 2}</c> rotated left by 1 in a universe of size 4
        ///     gives <c>{1, 3}</c>.
        ///   </para>
        ///   <para>
        ///     Indices outside the universe are discarded.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet RotateLeft(int offset, int bitLength)
        {
            return new IndexSet(Index.RotateLeft(offset, bitLength));
        }

        /// <summary>
        /// Right-rotation counterpart of <see cref="RotateLeft"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet RotateRight(int offset, int bitLength)
        {
            return new IndexSet(Index.RotateRight(offset, bitLength));
        }

        #endregion

        // =================================================================================
        //                          GRAY CODE OPERATIONS
        // =================================================================================

        #region Gray Code Operations

        /// <summary>
        ///   <para>
        ///     Converts this index set, treated as a standard binary pattern, to its
        ///     corresponding Gray code pattern.
        ///   </para>
        ///   <para>
        ///     <b>Formula.</b> <c>gray = bin XOR (bin &gt;&gt; 1)</c>.
        ///   </para>
        ///   <para>
        ///     Consecutive Gray codes differ in exactly one bit position, which is
        ///     useful for enumerating all blades with minimal transition cost.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet ToGrayCode()
        {
            return new IndexSet(Index.ToGrayCode());
        }

        /// <summary>
        ///   <para>
        ///     Converts a Gray code pattern back to standard binary.
        ///   </para>
        ///   <para>
        ///     <b>Formula.</b> <c>bin = gray XOR (gray &gt;&gt; 1) XOR (gray &gt;&gt; 2) XOR …</c>.
        ///   </para>
        /// </summary>
        /// <param name="grayCode">The Gray code index set.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IndexSet FromGrayCode(IndexSet grayCode)
        {
            return new IndexSet(IndexBitSet.FromGrayCode(grayCode.Index));
        }

        /// <summary>
        ///   <para>
        ///     Returns the next index set in the Gray code sequence.
        ///   </para>
        ///   <para>
        ///     The next Gray code differs from the current one by exactly one bit.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet NextGrayCode()
        {
            return new IndexSet(Index.NextGrayCode());
        }

        /// <summary>
        /// Returns the previous index set in the Gray code sequence.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown if this set is the empty set (Gray code 0 has no predecessor).
        /// </exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet PrevGrayCode()
        {
            return new IndexSet(Index.PrevGrayCode());
        }

        #endregion

        // =================================================================================
        //                          DENSITY & STATISTICS
        // =================================================================================

        #region Density & Statistics

        /// <summary>
        ///   <para>
        ///     Returns the density of this set within the finite universe
        ///     <c>[0, universeLength)</c>, defined as
        ///     <c>Count ∩ [0, universeLength) / universeLength</c>.
        ///   </para>
        ///   <para>
        ///     Useful for diagnosing sparse vs dense representations.
        ///   </para>
        /// </summary>
        /// <param name="universeLength">Universe size.</param>
        /// <returns>Fill ratio in <c>[0, 1]</c>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double Density(int universeLength)
        {
            return Index.Density(universeLength);
        }

        /// <summary>
        /// Returns the density of this set relative to its own range
        /// <c>[0, LastIndex]</c>. Returns <c>0.0</c> for empty sets.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double SelfDensity()
        {
            if (IsEmptySet) return 0.0;
            return (double)Count / (LastIndex + 1);
        }

        #endregion

        // =================================================================================
        //              MASK COMPRESS / DEPOSIT (PEXT / PDEP equivalents)
        // =================================================================================

        #region Mask Compress / Deposit Operations (PEXT / PDEP equivalents)

        /// <summary>
        ///   <para>
        ///     Compresses selected indices from this set into consecutive low
        ///     positions, software-equivalent of the BMI2 <c>PEXT</c> instruction.
        ///   </para>
        ///   <para>
        ///     <b>Operation.</b> For each set index in <paramref name="mask"/> (in
        ///     ascending order), the corresponding bit from this set is copied to
        ///     position 0, 1, 2, … of the output.
        ///   </para>
        /// </summary>
        /// <param name="mask">The mask selecting which positions to extract.</param>
        /// <returns>A new index set with extracted bits packed to the low positions.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet CompressByMask(IndexSet mask)
        {
            return new IndexSet(Index.CompressByMask(mask.Index));
        }

        /// <summary>
        ///   <para>
        ///     Deposits consecutive low indices from this set into the positions
        ///     selected by <paramref name="mask"/>, software-equivalent of BMI2
        ///     <c>PDEP</c>.
        ///   </para>
        ///   <para>
        ///     Index 0 of this set is written to the first mask position,
        ///     index 1 to the second, and so on.
        ///   </para>
        /// </summary>
        /// <param name="mask">The mask selecting which positions to fill.</param>
        /// <returns>A new index set with bits deposited at mask positions.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet DepositByMask(IndexSet mask)
        {
            return new IndexSet(Index.DepositByMask(mask.Index));
        }

        #endregion

        // =================================================================================
        //                          BIT REVERSAL
        // =================================================================================

        #region Bit Reversal

        /// <summary>
        ///   <para>
        ///     Reverses the indices within a universe of size <paramref name="bitLength"/>:
        ///     index <c>i</c> maps to <c>bitLength - 1 - i</c>.
        ///   </para>
        /// </summary>
        /// <param name="bitLength">Universe size.</param>
        /// <returns>A new index set with reflected indices.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet ReverseIndices(int bitLength)
        {
            return new IndexSet(Index.ReverseBits(bitLength));
        }

        /// <summary>
        ///   <para>
        ///     Reverses the indices within the natural range <c>[0, LastIndex]</c>:
        ///     each index <c>i</c> becomes <c>LastIndex - i</c>.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet FlipIndices()
        {
            if (IsEmptySet) return EmptySet;
            return FlipIndices(LastIndex + 1);
        }

        /// <summary>
        ///   <para>
        ///     Reverses the indices within the range <c>[0, setSize - 1]</c>: each
        ///     index <c>i</c> becomes <c>setSize - 1 - i</c>.
        ///   </para>
        ///   <para>
        ///     <paramref name="setSize"/> must be strictly greater than
        ///     <see cref="LastIndex"/>.
        ///   </para>
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown if <paramref name="setSize"/> ≤ <see cref="LastIndex"/>.
        /// </exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet FlipIndices(int setSize)
        {
            if (IsEmptySet) return EmptySet;
            if (setSize <= LastIndex)
                throw new InvalidOperationException(
                    $"setSize ({setSize}) must be strictly greater than LastIndex ({LastIndex}).");

            if (setSize <= 64 && IsUInt64Set)
                return new IndexSet(Index.BitPattern.ReversePrefixBits(setSize));

            return Create(GetIndices().Select(i => setSize - 1 - i).ToArray());
        }

        #endregion

        // =================================================================================
        //                  ARBITRARY-PRECISION ARITHMETIC
        // =================================================================================

        #region Arbitrary-Precision Arithmetic

        /// <summary>
        ///   <para>
        ///     Performs arbitrary-precision addition of this index set (interpreted
        ///     as a binary number) with <paramref name="other"/>.
        ///   </para>
        ///   <para>
        ///     Useful for iterating through combinatorial spaces where the natural
        ///     counter exceeds 64 bits.
        ///   </para>
        /// </summary>
        /// <param name="other">The index set to add (as a binary number).</param>
        /// <returns>A new index set representing the sum.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet Add(IndexSet other)
        {
            return new IndexSet(Index.Add(other.Index));
        }

        /// <summary>
        /// Performs arbitrary-precision subtraction of <paramref name="other"/> from
        /// this set.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown on underflow (result would be negative).
        /// </exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet Subtract(IndexSet other)
        {
            return new IndexSet(Index.Subtract(other.Index));
        }

        /// <summary>
        /// Increments the index set by 1.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet Increment()
        {
            return new IndexSet(Index.NextBinary());
        }

        /// <summary>
        /// Decrements the index set by 1.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown on underflow (set is empty).
        /// </exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet Decrement()
        {
            return new IndexSet(Index.PrevBinary());
        }

        /// <summary>
        ///   <para>
        ///     Returns the next index set in lexicographic order (treating the
        ///     underlying bitmask as a binary integer and adding 1).
        ///   </para>
        /// </summary>
        public IndexSet GetNext()
        {
            return new IndexSet(Index.NextBinary());
        }

        /// <summary>
        /// Returns the previous index set in lexicographic order (binary integer - 1).
        /// </summary>
        public IndexSet GetPrev()
        {
            return new IndexSet(Index.PrevBinary());
        }

        /// <summary>
        ///   <para>
        ///     Returns the next index set with the same cardinality (grade) in
        ///     colexicographic order.
        ///   </para>
        ///   <para>
        ///     <b>UInt64 path.</b> Uses Gosper's hack — a constant-time bit-twiddling
        ///     formula that advances to the next bitmask of the same Hamming weight.
        ///   </para>
        ///   <para>
        ///     <b>Block-array path.</b> Falls back to direct array manipulation.
        ///   </para>
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown if the set is empty.
        /// </exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet GetNextSameSize()
        {
            if (IsEmptySet)
                throw new InvalidOperationException("Empty set has no next of same size");

            if (IsUInt64Set)
            {
                var size = BitOperations.PopCount(Index.BitPattern);
                var trailingZeros = BitOperations.TrailingZeroCount(Index.BitPattern);

                // Edge case: bits fill the entire 64-bit word — must extend.
                if (size + trailingZeros == 64)
                {
                    var indexArray = new int[size];
                    for (var i = 0; i < size - 1; i++) indexArray[i] = i;
                    indexArray[size - 1] = 64;
                    return Create(indexArray);
                }

                // Gosper's hack:
                //   c     <- input pattern
                //   r     <- c + (c & -c)            // ripple the rightmost run up
                //   ones  <- (((c ^ r) >> 2) / (c & -c))
                //   out   <- r | ones
                var rightmostSetBit = 1UL << trailingZeros;
                var ripple = Index.BitPattern + rightmostSetBit;

                // Optimization: replaced integer division with right-shift.
                var ones = ((Index.BitPattern ^ ripple) >> 2) >> trailingZeros;

                return CreateFromUInt64Pattern(ripple | ones);
            }
            else
            {
                // Block-array fallback.
                var arr = GetInternalIndexArray();
                int n = arr.Length;
                if (n == 0) throw new InvalidOperationException();
                if (n == 1) return Unit(arr[0] + 1);
                if (n == 2)
                {
                    var i1 = arr[0];
                    var i2 = arr[1];
                    i1++;
                    if (i1 == i2)
                    {
                        i1 = 0;
                        i2++;
                    }
                    return Pair(i1, i2);
                }

                var indexArray = new int[n];
                Array.Copy(arr, indexArray, n);
                for (var i = 0; i < n - 1; i++)
                {
                    if (indexArray[i] + 1 >= indexArray[i + 1]) continue;
                    indexArray[i] += 1;
                    for (var j = 0; j < i; j++) indexArray[j] = j;
                    return Create(indexArray);
                }

                for (var j = 0; j < n - 1; j++) indexArray[j] = j;
                indexArray[n - 1] = arr[n - 1] + 1;
                return Create(indexArray);
            }
        }

        /// <summary>
        ///   <para>
        ///     Returns the previous index set with the same cardinality in
        ///     colexicographic order.
        ///   </para>
        ///   <para>
        ///     <b>Algorithm.</b> Use the duality <c>prev(C(n,k)) = ~(next(~C))</c>
        ///     within the universe <c>[0, n]</c>.
        ///   </para>
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown if the set is empty or is the lexicographically smallest set of
        /// its size (<c>{0, 1, …, k-1}</c>).
        /// </exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet GetPrevSameSize()
        {
            if (IsEmptySet)
                throw new InvalidOperationException("Empty set has no previous of same size");
            if (IsDenseSet && FirstIndex == 0)
                throw new InvalidOperationException("Set has no previous of same size");

            var n = LastIndex;
            return SetComplement().GetNextSameSize().SetComplement(n);
        }

        #endregion

        // =================================================================================
        //                          SINGLE-BIT CONVENIENCE
        // =================================================================================

        #region Single-Bit Convenience

        /// <summary>
        /// Sets or clears <paramref name="index"/> depending on <paramref name="value"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet SetBit(int index, bool value)
        {
            return new IndexSet(Index.SetBit(index, value));
        }

        /// <summary>
        /// Toggles <paramref name="index"/> in the set (inserts if absent, removes if present).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet Toggle(int index)
        {
            return new IndexSet(Index.ToggleBit(index));
        }

        #endregion

        // =================================================================================
        //                  SERIALIZATION & CONVERSION HELPERS
        // =================================================================================

        #region Serialization & Conversion Helpers

        /// <summary>
        ///   <para>
        ///     Gets the minimal number of bytes needed to serialize this index set.
        ///   </para>
        ///   <para>
        ///     Equals <c>8 · blockCount</c> for block-array storage, or
        ///     <c>ceil((LastIndex+1)/8)</c> for UInt64 storage.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetByteCount()
        {
            return Index.GetByteCount();
        }

        /// <summary>
        ///   <para>
        ///     Serializes this index set into a minimal little-endian byte array.
        ///   </para>
        ///   <para>
        ///     The first byte contains the lowest 8 indices; the high bit of each
        ///     byte is the lowest index of that group.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public byte[] ToByteArray()
        {
            return Index.ToByteArray();
        }

        /// <summary>
        ///   <para>
        ///     Writes this index set into <paramref name="destination"/> using
        ///     little-endian encoding.
        ///   </para>
        ///   <para>
        ///     Returns <c>false</c> if <paramref name="destination"/> is too small
        ///     (i.e., shorter than <see cref="GetByteCount"/>).
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryWriteBytes(Span<byte> destination)
        {
            return Index.TryWriteBytes(destination);
        }

        /// <summary>
        ///   <para>
        ///     Creates a boolean array of length <paramref name="size"/> where
        ///     <c>true</c> indicates a set index.
        ///   </para>
        /// </summary>
        /// <param name="size">Length of the output array.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool[] ToBooleanArray(int size)
        {
            return Index.ToBooleanArray(size);
        }

        /// <summary>
        ///   <para>
        ///     Creates a new array of length <paramref name="size"/> where each
        ///     element is either <paramref name="trueValue"/> (if the corresponding
        ///     index is set) or <paramref name="falseValue"/> (if not).
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T[] ToArray<T>(int size, T trueValue, T falseValue)
        {
            return Index.ToArray(size, trueValue, falseValue);
        }

        /// <summary>
        ///   <para>
        ///     Creates a new array of length <paramref name="size"/> where each
        ///     element is produced by applying <paramref name="bitMapping"/> to the
        ///     boolean state of each index.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T[] ToArray<T>(int size, Func<bool, T> bitMapping)
        {
            return Index.ToArray(size, bitMapping);
        }

        /// <summary>
        ///   <para>
        ///     Attempts to copy the normalized underlying 64-bit blocks into
        ///     <paramref name="destination"/>.
        ///   </para>
        ///   <para>
        ///     Empty sets always succeed and copy nothing.
        ///   </para>
        /// </summary>
        /// <returns><c>true</c> if the destination was large enough.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryCopyBlocksTo(Span<ulong> destination)
        {
            return Index.TryCopyBlocksTo(destination);
        }

        /// <summary>
        ///   <para>
        ///     Returns a normalized copy of the underlying 64-bit blocks. Empty sets
        ///     return an empty array.
        ///   </para>
        ///   <para>
        ///     "Normalized" means: trailing zero blocks are trimmed.
        ///   </para>
        /// </summary>
        /// <returns>An array of 64-bit blocks (least significant first).</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ulong[] ToUInt64Array()
        {
            return Index.ToUInt64Array();
        }

        #endregion

        // =================================================================================
        //                      EXTRACTION HELPERS
        // =================================================================================

        #region Extraction Helpers

        /// <summary>
        ///   <para>
        ///     Extracts a sub-range of the set by shifting right by <paramref name="start"/>
        ///     positions and keeping only the lower <paramref name="count"/> positions.
        ///   </para>
        ///   <para>
        ///     Indices are re-indexed starting at 0, so the result may overlap with
        ///     other parts of the original set under a different indexing scheme.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet ExtractRange(int start, int count)
        {
            return new IndexSet(Index.ExtractRange(start, count));
        }

        /// <summary>
        ///   <para>
        ///     Attempts to extract all set indices into a pre-allocated span to
        ///     guarantee zero heap allocations.
        ///   </para>
        /// </summary>
        /// <param name="destination">Span to write indices into.</param>
        /// <param name="written">Number of indices actually written.</param>
        /// <returns><c>true</c> if the span was large enough.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryGetIndices(Span<int> destination, out int written)
        {
            return Index.TryGetIndices(destination, out written);
        }

        /// <summary>
        /// Extracts all set indices into a newly allocated integer array.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int[] GetIndicesAsArray()
        {
            return Index.GetIndicesAsArray();
        }

        /// <summary>
        ///   <para>
        ///     Gets a read-only span over the extracted indices.
        ///   </para>
        ///   <para>
        ///     <b>Note.</b> Allocates an array internally for block-array storage.
        ///     Prefer <see cref="TryGetIndices"/> for zero-allocation scenarios.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ReadOnlySpan<int> GetIndicesAsSpan()
        {
            return Index.GetIndicesAsSpan();
        }

        #endregion

        // =================================================================================
        //                  ADDITIONAL GEOMETRIC ALGEBRA OPERATIONS
        // =================================================================================

        #region Additional Geometric Algebra Operations — Hodge Dual & Sizes

        /// <summary>
        ///   <para>
        ///     Returns the binomial coefficient <c>C(spaceDimension, Count)</c>:
        ///     the total number of grade-<c>Count</c> basis blades in an
        ///     <paramref name="spaceDimension"/>-dimensional geometric algebra.
        ///   </para>
        /// </summary>
        /// <param name="spaceDimension">Dimension of the space.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ulong GetBladeSpaceSize(int spaceDimension)
        {
            return spaceDimension.GetBinomialCoefficient(Count);
        }

        /// <summary>
        ///   <para>
        ///     Determines whether this blade can exist in a space of dimension
        ///     <paramref name="spaceDimension"/>. A blade with maximum index <c>i</c>
        ///     requires <c>dimension &gt; i</c>.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsValidInSpace(int spaceDimension)
        {
            if (IsEmptySet) return true;
            return LastIndex < spaceDimension;
        }

        /// <summary>
        ///   <para>
        ///     Returns the Hodge dual of this blade in a space of dimension
        ///     <paramref name="spaceDimension"/>. The dual maps a grade-<c>k</c> blade
        ///     to a grade-<c>(n-k)</c> blade.
        ///   </para>
        ///   <para>
        ///     <b>Implementation.</b> <c>*A = complement of A in [0, n-1]</c>.
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet HodgeDual(int spaceDimension)
        {
            if (IsEmptySet)
                return CreateDense(spaceDimension);

            return SetComplement(spaceDimension - 1);
        }

        /// <summary>
        ///   <para>
        ///     Returns the Hodge dual together with its sign factor.
        ///   </para>
        ///   <para>
        ///     <b>Sign.</b> Determined by the permutation needed to move the indices
        ///     of <c>A</c> past the indices of <c>*A</c> (their order in the combined
        ///     sequence).
        ///   </para>
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (IntegerSign sign, IndexSet dual) HodgeDualWithSign(int spaceDimension)
        {
            var dual = HodgeDual(spaceDimension);

            if (IsEmptySet || Count == spaceDimension)
                return (IntegerSign.Positive, dual);

            // The sign of the dual is the sign of A * (*A) restricted to the
            // permutation of indices.
            int swaps = SetCountSwaps(dual);
            var sign = (swaps & 1) == 0 ? IntegerSign.Positive : IntegerSign.Negative;

            return (sign, dual);
        }

        #endregion

        // =================================================================================
        //                          BATCH OPERATIONS
        // =================================================================================

        #region Batch Operations

        /// <summary>
        /// Inserts multiple indices. Indices already present are ignored.
        /// </summary>
        /// <param name="indices">Indices to insert.</param>
        /// <returns>A new index set with all specified indices added.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet InsertRange(ReadOnlySpan<int> indices)
        {
            if (indices.IsEmpty) return this;

            var result = Index;
            for (int i = 0; i < indices.Length; i++)
            {
                result = result.TryInsert(indices[i]);
            }
            return new IndexSet(result);
        }

        /// <summary>
        /// Removes multiple indices. Indices not present are ignored.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet RemoveRange(ReadOnlySpan<int> indices)
        {
            if (indices.IsEmpty) return this;

            var result = Index;
            for (int i = 0; i < indices.Length; i++)
            {
                result = result.TryRemove(indices[i]);
            }
            return new IndexSet(result);
        }

        /// <summary>
        /// Toggles multiple indices.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IndexSet ToggleRange(ReadOnlySpan<int> indices)
        {
            if (indices.IsEmpty) return this;

            var result = Index;
            for (int i = 0; i < indices.Length; i++)
            {
                result = result.ToggleBit(indices[i]);
            }
            return new IndexSet(result);
        }

        /// <summary>
        ///   <para>
        ///     Efficiently computes the union of multiple index sets in a single pass.
        ///   </para>
        /// </summary>
        /// <param name="sets">The index sets to unite.</param>
        /// <returns>A new index set containing all indices from all inputs.</returns>
        public static IndexSet UnionAll(ReadOnlySpan<IndexSet> sets)
        {
            if (sets.IsEmpty) return EmptySet;
            if (sets.Length == 1) return sets[0];

            var result = sets[0].Index;
            for (int i = 1; i < sets.Length; i++)
            {
                result = result.BitwiseOr(sets[i].Index);
            }
            return new IndexSet(result);
        }

        /// <summary>
        ///   <para>
        ///     Efficiently computes the intersection of multiple index sets.
        ///   </para>
        ///   <para>
        ///     <b>Early-exit.</b> Stops as soon as the running intersection becomes
        ///     empty.
        ///   </para>
        /// </summary>
        /// <param name="sets">The index sets to intersect.</param>
        /// <returns>A new index set containing only indices present in all inputs.</returns>
        public static IndexSet IntersectAll(ReadOnlySpan<IndexSet> sets)
        {
            if (sets.IsEmpty) return EmptySet;
            if (sets.Length == 1) return sets[0];

            var result = sets[0].Index;
            for (int i = 1; i < sets.Length; i++)
            {
                result = result.BitwiseAnd(sets[i].Index);
                if (result.IsEmpty) break;
            }
            return new IndexSet(result);
        }

        #endregion
    }
}