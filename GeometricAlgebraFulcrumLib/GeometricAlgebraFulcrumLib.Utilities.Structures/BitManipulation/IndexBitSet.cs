using System.Collections;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets;

namespace GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;

/// <summary>
/// Represents the pure low-level bit storage and basic set operations for indices.
/// This structure efficiently stores a set of non-negative integer indices using a compact bit representation,
/// either as a single 64-bit word or as an array of 64-bit blocks for arbitrary precision.
/// </summary>
public readonly record struct IndexBitSet :
    IReadOnlyList<int>,
    //IEquatable<IndexBitSet>,
    IComparable<IndexBitSet>
{
    
    #region Private Helpers

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ValidateIndexRange(int start, int count, out int end)
    {
        if (start < 0)
            throw new ArgumentOutOfRangeException(nameof(start), "Start index cannot be negative.");

        if (count < 0)
            throw new ArgumentOutOfRangeException(nameof(count), "Count cannot be negative.");

        if (count == 0)
        {
            end = -1;
            return;
        }

        long endLong = (long)start + count - 1L;

        if (endLong > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(count), "The range exceeds the supported index space.");

        end = (int)endLong;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong MakeBlockMask(int startBit, int endBit)
    {
        // Requires: 0 <= startBit <= endBit <= 63
        ulong high = endBit == 63
            ? ulong.MaxValue
            : (1UL << (endBit + 1)) - 1UL;

        return high & (ulong.MaxValue << startBit);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void EnsureBlockCapacity(ref ulong[] blocks, int blockIndex)
    {
        if (blockIndex < blocks.Length)
            return;

        int doubled = blocks.Length == 0
            ? 0
            : blocks.Length > int.MaxValue / 2
                ? blockIndex + 1
                : blocks.Length * 2;

        int newSize = Math.Max(blockIndex + 1, doubled);
        Array.Resize(ref blocks, newSize);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int NormalizeRotationOffset(int offset, int length)
    {
        if (length <= 0)
            return 0;

        int normalized = offset % length;

        if (normalized < 0)
            normalized += length;

        return normalized;
    }

    #endregion

    /// <summary>
    /// Returns an empty index set with no bits set.
    /// </summary>
    public static IndexBitSet Zero { get; } = new IndexBitSet(0UL);

    /// <summary>
    /// Creates a ImmutableBitSet from a trusted array of 64-bit blocks,
    /// trimming any trailing zero blocks and normalizing to single-word representation if possible.
    /// </summary>
    /// <param name="blocks">Array of blocks (may contain trailing zeros).</param>
    /// <returns>A normalized index set storage.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IndexBitSet FromTrustedArray(ulong[] blocks)
    {
        int lastNonZero = blocks.Length - 1;
        while (lastNonZero >= 0 && blocks[lastNonZero] == 0) lastNonZero--;
                
        if (lastNonZero < 0) return Zero;
        if (lastNonZero == 0) return new IndexBitSet(blocks[0]);
                
        if (lastNonZero == blocks.Length - 1) return new IndexBitSet(blocks, true);
                
        var trimmed = new ulong[lastNonZero + 1];
        Array.Copy(blocks, trimmed, lastNonZero + 1);
        return new IndexBitSet(trimmed, true);
    }

    /// <summary>
    /// Creates an index set from a 64-bit bit pattern.
    /// </summary>
    /// <param name="bitPattern">The bit pattern.</param>
    /// <returns>A new index set.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IndexBitSet FromUInt64Pattern(ulong bitPattern)
    {
        return bitPattern == 0 ? Zero : new IndexBitSet(bitPattern);
    }

    /// <summary>
    /// Creates an index set from a span of 64-bit blocks.
    /// The input is normalized by trimming trailing zero blocks.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IndexBitSet FromBlocks(ReadOnlySpan<ulong> blocks)
    {
        if (blocks.IsEmpty)
            return Zero;

        var array = new ulong[blocks.Length];
        blocks.CopyTo(array);

        return new IndexBitSet(array);
    }

    /// <summary>
    /// Deserializes a little-endian byte span into an index set.
    /// </summary>
    public static IndexBitSet FromBytes(ReadOnlySpan<byte> bytes)
    {
        if (bytes.IsEmpty)
            return Zero;

        int blockCount = (bytes.Length - 1) / 8 + 1;
        var blocks = new ulong[blockCount];

        int fullBlocks = bytes.Length / 8;
        int offset = 0;

        for (int i = 0; i < fullBlocks; i++)
        {
            blocks[i] = System.Buffers.Binary.BinaryPrimitives.ReadUInt64LittleEndian(
                bytes.Slice(offset, 8));

            offset += 8;
        }

        int remaining = bytes.Length & 7;

        if (remaining != 0)
        {
            ulong value = 0UL;

            for (int i = 0; i < remaining; i++)
                value |= (ulong)bytes[offset + i] << (8 * i);

            blocks[fullBlocks] = value;
        }

        return FromTrustedArray(blocks);
    }

    /// <summary>
    /// Converts a Gray code pattern back into its standard binary pattern.
    /// </summary>
    /// <param name="grayCode">The set representing the Gray code.</param>
    /// <returns>A new set representing the standard binary sequence pattern.</returns>
    public static IndexBitSet FromGrayCode(IndexBitSet grayCode)
    {
        if (grayCode.IsEmpty) return grayCode;

        if (grayCode.IsUInt64)
            return new IndexBitSet(grayCode.BitPattern.GrayCodeToBinary());

        var blocks = grayCode.Blocks!;
        int len = blocks.Length;
        var newBlocks = new ulong[len];
        ulong carry = 0;

        // Binary evaluation must propagate from the most significant block down to the least significant
        for (int i = len - 1; i >= 0; i--)
        {
            ulong localB = blocks[i].GrayCodeToBinary();
            
            // If the LSB of the higher block evaluated to 1, invert all bits in this block
            newBlocks[i] = carry == 1UL ? ~localB : localB;
            carry = newBlocks[i] & 1UL;
        }

        // Just like ToGrayCode, the MSB remains identical, meaning no zero-blocks were introduced.
        return new IndexBitSet(newBlocks, true);
    }

    /// <summary>
    /// Creates a set containing a single index.
    /// </summary>
    /// <param name="index">The non-negative index to include.</param>
    /// <returns>A set with exactly one bit set at the given index.</returns>
    /// <exception cref="InvalidOperationException">Thrown if index is negative.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IndexBitSet FromPosition(int index)
    {
        if (index < 0) throw new InvalidOperationException();
        if (index < 64) return new IndexBitSet(1UL << index);
        var blocks = new ulong[(index / 64) + 1];
        blocks[^1] = 1UL << (index % 64);
        return new IndexBitSet(blocks);
    }

    /// <summary>
    /// Creates a set containing two distinct indices (index1 &lt; index2).
    /// </summary>
    /// <param name="index1">First index (must be non-negative and less than index2).</param>
    /// <param name="index2">Second index (must be greater than index1).</param>
    /// <returns>A set with exactly two bits set.</returns>
    /// <exception cref="InvalidOperationException">Thrown if indices are invalid.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IndexBitSet FromPositionPair(int index1, int index2)
    {
        if (index1 < 0 || index2 <= index1) throw new InvalidOperationException();
        if (index2 < 64) return new IndexBitSet((1UL << index1) | (1UL << index2));
        var blocks = new ulong[(index2 / 64) + 1];
        blocks[index1 / 64] |= 1UL << (index1 % 64);
        blocks[index2 / 64] |= 1UL << (index2 % 64);
        return new IndexBitSet(blocks);
    }

    /// <summary>
    /// Creates a set containing three distinct indices in strictly increasing order.
    /// </summary>
    /// <param name="index1">First index.</param>
    /// <param name="index2">Second index (greater than index1).</param>
    /// <param name="index3">Third index (greater than index2).</param>
    /// <returns>A set with exactly three bits set.</returns>
    /// <exception cref="InvalidOperationException">Thrown if indices are invalid.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IndexBitSet FromPositionTriplet(int index1, int index2, int index3)
    {
        if (index1 < 0 || index2 <= index1 || index3 <= index2) throw new InvalidOperationException();
        if (index3 < 64) return new IndexBitSet((1UL << index1) | (1UL << index2) | (1UL << index3));
        var blocks = new ulong[(index3 / 64) + 1];
        blocks[index1 / 64] |= 1UL << (index1 % 64);
        blocks[index2 / 64] |= 1UL << (index2 % 64);
        blocks[index3 / 64] |= 1UL << (index3 % 64);
        return new IndexBitSet(blocks);
    }

    /// <summary>
    /// Creates a set containing all indices from 0 to count-1 (a dense block of bits).
    /// </summary>
    /// <param name="count">Number of indices to include (must be non-negative).</param>
    /// <returns>A set with the first 'count' indices set.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IndexBitSet FromMaskOfSize(int count)
    {
        if (count == 0) return Zero;
        if (count <= 64) return new IndexBitSet(count.CreateBitMaskUInt64());
                
        var blocks = new ulong[(count - 1) / 64 + 1];
        for (int i = 0; i < blocks.Length - 1; i++) blocks[i] = ulong.MaxValue;
        blocks[^1] = ((count % 64) == 0) ? ulong.MaxValue : (1UL << (count % 64)) - 1;
        return new IndexBitSet(blocks);
    }

    /// <summary>
    /// Creates a set containing a consecutive range of indices starting from firstIndex of given count.
    /// </summary>
    /// <param name="firstIndex">The starting index (must be non-negative).</param>
    /// <param name="count">Number of consecutive indices to include.</param>
    /// <returns>A set with bits set from firstIndex to firstIndex+count-1.</returns>
    /// <exception cref="InvalidOperationException">Thrown if firstIndex is negative.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IndexBitSet FromMaskOfSize(int firstIndex, int count)
    {
        if (firstIndex < 0) 
            throw new InvalidOperationException("First index cannot be negative.");
        if (count == 0) 
            return Zero;

        int lastIndex = firstIndex + count - 1;
        if (lastIndex < 64)
        {
            ulong mask = count == 64 ? ulong.MaxValue : (1UL << count) - 1;
            return new IndexBitSet(mask << firstIndex);
        }

        int startBlock = firstIndex / 64;
        int endBlock = lastIndex / 64;
        var blocks = new ulong[endBlock + 1];

        int startBit = firstIndex % 64;
        int endBit = lastIndex % 64;

        if (startBlock == endBlock)
        {
            // Simplified Mask logic
            ulong mask = (endBit == 63 ? ulong.MaxValue : (1UL << (endBit + 1)) - 1) & (ulong.MaxValue << startBit);
            blocks[startBlock] = mask;
        }
        else
        {
            blocks[startBlock] = ulong.MaxValue << startBit;
            for (int i = startBlock + 1; i < endBlock; i++)
            {
                blocks[i] = ulong.MaxValue;
            }
            blocks[endBlock] = endBit == 63 ? ulong.MaxValue : (1UL << (endBit + 1)) - 1;
        }

        return new IndexBitSet(blocks, true); // Direct trusted bypass
    }

    /// <summary>
    /// Creates a set from an enumerable collection of indices.
    /// </summary>
    /// <param name="indexArray">A span of indices (must be non-negative).</param>
    /// <returns>A set containing exactly the given indices.</returns>
    /// <exception cref="InvalidOperationException">Thrown if any index is negative.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IndexBitSet FromPositionList(ReadOnlySpan<int> indexArray)
    {
        if (indexArray.Length == 0) return Zero;

        int maxIndex = -1;
        foreach (var index in indexArray)
        {
            if (index < 0) throw new InvalidOperationException("Negative indices are not supported.");
            if (index > maxIndex) maxIndex = index;
        }

        if (maxIndex < 64)
        {
            ulong bitPattern = 0UL;
            foreach (var index in indexArray) bitPattern |= 1UL << index;
            return new IndexBitSet(bitPattern);
        }

        var blocks = new ulong[(maxIndex / 64) + 1];
        foreach (var index in indexArray) blocks[index / 64] |= 1UL << (index % 64);
        
        // Because array size depends on maxIndex, the highest block is guaranteed non-zero.
        // We can safely bypass the trailing zero check overhead.
        return new IndexBitSet(blocks, true); 
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator IndexSet(IndexBitSet storage) => new IndexSet(storage);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator IndexBitSet(IndexSet indexSet) => indexSet.Index;

    
    /// <summary>
    /// Computes the bitwise AND (intersection) of two index sets.
    /// </summary>
    /// <param name="left">First set.</param>
    /// <param name="right">Second set.</param>
    /// <returns>A new set containing indices present in both.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IndexBitSet operator &(IndexBitSet left, IndexBitSet right) => left.BitwiseAnd(right);

    /// <summary>
    /// Computes the bitwise OR (union) of two index sets.
    /// </summary>
    /// <param name="left">First set.</param>
    /// <param name="right">Second set.</param>
    /// <returns>A new set containing indices present in either.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IndexBitSet operator |(IndexBitSet left, IndexBitSet right) => left.BitwiseOr(right);

    /// <summary>
    /// Computes the bitwise XOR (symmetric difference) of two index sets.
    /// </summary>
    /// <param name="left">First set.</param>
    /// <param name="right">Second set.</param>
    /// <returns>A new set containing indices present in exactly one of the sets.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IndexBitSet operator ^(IndexBitSet left, IndexBitSet right) => left.BitwiseXor(right);
        
        
    /// <summary>
    /// The 64-bit bit pattern when the set fits in a single word. Otherwise, this field is 0 and <see cref="Blocks"/> is used.
    /// </summary>
    public readonly ulong BitPattern;
    
    /// <summary>
    /// The array of 64-bit blocks for sets that require more than 64 bits. For single-word sets, this is null.
    /// </summary>
    public readonly ulong[]? Blocks;

    /// <summary>
    /// Indicates whether the set contains no indices.
    /// </summary>
    public bool IsEmpty => BitPattern == 0UL && (Blocks == null || Blocks.Length == 0);
        
    /// <summary>
    /// Indicates whether the set is stored as a single 64-bit word (i.e., fits within 64 bits).
    /// </summary>
    public bool IsUInt64 => Blocks == null || Blocks.Length == 0;
        
    /// <summary>
    /// Gets the smallest index present in the set, or 0 if the set is empty.
    /// </summary>
    public int FirstIndex
    {
        get
        {
            if (IsUInt64) return BitPattern == 0UL ? 0 : BitPattern.FirstOneBitPosition();
            for (int i = 0; i < Blocks!.Length; i++)
            {
                if (Blocks[i] != 0) return (i * 64) + Blocks[i].FirstOneBitPosition();
            }
            return 0;
        }
    }

    /// <summary>
    /// Gets the largest index present in the set, or 0 if the set is empty.
    /// </summary>
    public int LastIndex
    {
        get
        {
            if (IsUInt64) return BitPattern == 0UL ? 0 : BitPattern.LastOneBitPosition();
            for (int i = Blocks!.Length - 1; i >= 0; i--)
            {
                if (Blocks[i] != 0) return (i * 64) + Blocks[i].LastOneBitPosition();
            }
            return 0;
        }
    }

    /// <summary>
    /// Gets the number of indices (set bits) in the set.
    /// </summary>
    public int Count
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            if (IsUInt64) return BitOperations.PopCount(BitPattern);
            int count = 0;
            var blocks = Blocks!;
            for (int i = 0; i < blocks.Length; i++) 
                count += BitOperations.PopCount(blocks[i]);
            return count;
        }
    }

    /// <summary>
    /// Gets the index at a given ordinal position within the sorted set (0-based).
    /// For example, this[0] returns the smallest index, this[Count-1] the largest.
    /// </summary>
    /// <param name="index">Ordinal position (0-based) in the sorted set.</param>
    /// <returns>The actual index value at that position.</returns>
    /// <exception cref="IndexOutOfRangeException">Thrown if index is out of range.</exception>
    public int this[int index]
    {
        get
        {
            if (index < 0 || index >= Count) 
                throw new IndexOutOfRangeException($"Index {index} is out of bounds for set of size {Count}.");

            if (IsUInt64) 
                return BitPattern.GetNthSetBitPosition(index);

            int count = 0;
            for (int i = 0; i < Blocks!.Length; i++)
            {
                int pop = BitOperations.PopCount(Blocks[i]);
                if (index < count + pop) 
                    return (i * 64) + Blocks[i].GetNthSetBitPosition(index - count);
                count += pop;
            }
            throw new IndexOutOfRangeException();
        }
    }

        
    /// <summary>
    /// Internal constructor that trusts the caller to provide a valid trimmed blocks array.
    /// </summary>
    /// <param name="trustedBlocks">Array of blocks with no trailing zeros (except maybe empty).</param>
    /// <param name="_">Unused discriminator.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal IndexBitSet(ulong[] trustedBlocks, bool _)
    {
        BitPattern = 0;
        Blocks = trustedBlocks;
            
        Debug.Assert(IsValid());
    }

    /// <summary>
    /// Constructs a set from a single 64-bit pattern.
    /// </summary>
    /// <param name="bitPattern">The bit pattern representing the set (bit i set means index i is included).</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet(ulong bitPattern)
    {
        BitPattern = bitPattern;
        Blocks = null;
            
        Debug.Assert(IsValid());
    }

    /// <summary>
    /// Constructs a set from an array of 64-bit blocks.
    /// The array is normalized by trimming trailing zero blocks and converting to single-word if possible.
    /// </summary>
    /// <param name="blocks">Array of blocks (least significant block first).</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet(ulong[] blocks)
    {
        BitPattern = 0;
        int lastNonZero = blocks.Length - 1;
        while (lastNonZero >= 0 && blocks[lastNonZero] == 0) lastNonZero--;
                
        if (lastNonZero < 0)
        {
            Blocks = null;
        }
        else if (lastNonZero == 0)
        {
            BitPattern = blocks[0];
            Blocks = null;
        }
        else
        {
            Blocks = new ulong[lastNonZero + 1];
            Array.Copy(blocks, Blocks, lastNonZero + 1);
        }
            
        Debug.Assert(IsValid());
    }

        
    /// <summary>
    /// Validates the internal state: if Blocks is not null, it must have no trailing zero blocks.
    /// </summary>
    /// <returns>True if the internal state is valid.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsValid()
    {
        return Blocks == null || Blocks.Length == 0 || Blocks[^1] != 0UL;
    }
        
    /// <summary>
    /// Checks whether the set contains exactly one index.
    /// </summary>
    /// <returns>True if the set is a singleton; false otherwise.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool HasSingleBit()
    {
        if (IsUInt64) return BitPattern != 0UL && BitOperations.IsPow2(BitPattern);

        bool found = false;
        for (int i = 0; i < Blocks!.Length; i++)
        {
            ulong b = Blocks[i];
            if (b == 0) continue;
            if (!BitOperations.IsPow2(b) || found) return false;
            found = true;
        }
        return found;
    }

    /// <summary>
    /// Determines whether the set contains a specific index.
    /// </summary>
    /// <param name="index">The index to test.</param>
    /// <returns>True if the index is present; otherwise false.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsBitSet(int index)
    {
        if (index < 0) return false;
        if (IsUInt64) return index < 64 && (BitPattern & (1UL << index)) != 0;
        int blockIdx = index / 64;
        return blockIdx < Blocks!.Length && (Blocks[blockIdx] & (1UL << (index % 64))) != 0;
    }

    /// <summary>
    /// Tries to get the ordinal position of a given index within the sorted set.
    /// </summary>
    /// <param name="index">The index to locate.</param>
    /// <returns>
    /// If the index is present, returns a non-negative number equal to its position.
    /// If the index is not present, returns the bitwise complement of the position where it would be inserted.
    /// (This follows the same convention as List.BinarySearch.)
    /// </returns>
    public int TryGetIndexPosition(int index)
    {
        if (index < 0) return -1;
    
        if (IsUInt64)
        {
            if (index >= 64) 
                return ~BitOperations.PopCount(BitPattern); 
            
            int pos = BitOperations.PopCount(BitPattern & ((1UL << index) - 1));
            return (BitPattern & (1UL << index)) != 0 ? pos : ~pos;
        }

        int blockIdx = index / 64;
        if (blockIdx >= Blocks!.Length)
        {
            return ~Count;
        }
    
        ulong block = Blocks[blockIdx];
        int bitIdx = index % 64;
    
        int blockPos = 0;
        for (int i = 0; i < blockIdx; i++) 
            blockPos += BitOperations.PopCount(Blocks[i]);
        blockPos += BitOperations.PopCount(block & ((1UL << bitIdx) - 1));
    
        return (block & (1UL << bitIdx)) != 0 ? blockPos : ~blockPos;
    }

    // --- Set Relation Extensions ---

    /// <summary>
    /// Toggles the presence of a given index (adds it if absent, removes it if present).
    /// </summary>
    /// <param name="index">The index to toggle.</param>
    /// <returns>A new set with the bit toggled.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet ToggleBit(int index)
    {
        if (index < 0) return this;
        
        return IsBitSet(index) ? TryRemove(index) : TryInsert(index);
    }

    /// <summary>
    /// Determines whether this set is a subset of another set.
    /// </summary>
    /// <param name="other">The other set.</param>
    /// <returns>True if every index in this set is also in the other set.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsSubsetOf(IndexBitSet other) => other.IsSupersetOf(this);

    /// <summary>
    /// Determines whether this set is a proper superset of another set.
    /// </summary>
    /// <param name="other">The other set.</param>
    /// <returns>True if this set contains all indices of the other and has at least one additional index.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsProperSupersetOf(IndexBitSet other) => IsSupersetOf(other) && !Equals(other);

    /// <summary>
    /// Determines whether this set is a proper subset of another set.
    /// </summary>
    /// <param name="other">The other set.</param>
    /// <returns>True if the other set contains all indices of this set and has at least one additional index.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsProperSubsetOf(IndexBitSet other) => other.IsProperSupersetOf(this);

    /// <summary>
    /// Determines whether this set is disjoint from another set (i.e., they share no indices).
    /// </summary>
    /// <param name="other">The other set.</param>
    /// <returns>True if the intersection is empty.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDisjoint(IndexBitSet other) => !Overlaps(other);
        
    /// <summary>
    /// Determines whether this set is a superset of another set.
    /// </summary>
    /// <param name="other">The other set.</param>
    /// <returns>True if every index in the other set is also in this set.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsSupersetOf(IndexBitSet other)
    {
        int len1 = IsUInt64 ? 1 : Blocks!.Length;
        int len2 = other.IsUInt64 ? 1 : other.Blocks!.Length;
        if (len2 > len1) return false;

        for (int i = 0; i < len2; i++)
        {
            ulong b1 = i < len1 ? (IsUInt64 ? BitPattern : Blocks![i]) : 0UL;
            ulong b2 = other.IsUInt64 ? other.BitPattern : other.Blocks![i];
            if ((b1 & b2) != b2) return false;
        }
        return true;
    }

    /// <summary>
    /// Determines whether this set overlaps with another set (i.e., they share at least one index).
    /// </summary>
    /// <param name="other">The other set.</param>
    /// <returns>True if the intersection is non-empty.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Overlaps(IndexBitSet other)
    {
        int maxLen = Math.Min(IsUInt64 ? 1 : Blocks!.Length, other.IsUInt64 ? 1 : other.Blocks!.Length);
        for (int i = 0; i < maxLen; i++)
        {
            ulong b1 = IsUInt64 ? BitPattern : Blocks![i];
            ulong b2 = other.IsUInt64 ? other.BitPattern : other.Blocks![i];
            if ((b1 & b2) != 0) return true;
        }
        return false;
    }


    /// <summary>
    /// Attempts to insert an index into the set. If the index is already present, the original set is returned.
    /// </summary>
    /// <param name="index">The index to add.</param>
    /// <returns>A new set with the index added, or the same set if the index already existed.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet TryInsert(int index)
    {
        if (index < 0) return this;
        if (IsUInt64 && index < 64) return new IndexBitSet(BitPattern | (1UL << index));

        int targetBlock = index / 64;
        int currentLen = IsUInt64 ? 1 : Blocks!.Length;
        int newLen = Math.Max(currentLen, targetBlock + 1);
            
        var newBlocks = new ulong[newLen];
        if (IsUInt64) newBlocks[0] = BitPattern;
        else Array.Copy(Blocks!, newBlocks, currentLen);
            
        newBlocks[targetBlock] |= (1UL << (index % 64));
        return new IndexBitSet(newBlocks, true);
    }

    /// <summary>
    /// Attempts to remove an index from the set. If the index is not present, the original set is returned.
    /// </summary>
    /// <param name="index">The index to remove.</param>
    /// <returns>A new set with the index removed, or the same set if the index was not present.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet TryRemove(int index)
    {
        if (!IsBitSet(index)) return this;
        if (IsUInt64) return new IndexBitSet(BitPattern & ~(1UL << index));

        var newBlocks = new ulong[Blocks!.Length];
        Array.Copy(Blocks, newBlocks, Blocks.Length);
        newBlocks[index / 64] &= ~(1UL << (index % 64));
        return FromTrustedArray(newBlocks);
    }

        
    #region Zero-Allocation Cardinality & Similarity Queries

    /// <summary>
    /// Computes the number of indices that are common to this set and another (intersection cardinality).
    /// </summary>
    /// <param name="other">The other set.</param>
    /// <returns>The count of indices present in both.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int IntersectCount(IndexBitSet other)
    {
        int maxLen = Math.Min(IsUInt64 ? 1 : Blocks!.Length, other.IsUInt64 ? 1 : other.Blocks!.Length);
        int count = 0;
        for (int i = 0; i < maxLen; i++)
        {
            ulong b1 = IsUInt64 ? BitPattern : Blocks![i];
            ulong b2 = other.IsUInt64 ? other.BitPattern : other.Blocks![i];
            count += BitOperations.PopCount(b1 & b2);
        }
        return count;
    }

    /// <summary>
    /// Computes the number of indices that are in the union of this set and another (union cardinality).
    /// </summary>
    /// <param name="other">The other set.</param>
    /// <returns>The count of indices present in either set.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int UnionCount(IndexBitSet other)
    {
        int len1 = IsUInt64 ? 1 : Blocks!.Length;
        int len2 = other.IsUInt64 ? 1 : other.Blocks!.Length;
        int maxLen = Math.Max(len1, len2);
        int count = 0;
        for (int i = 0; i < maxLen; i++)
        {
            ulong b1 = i < len1 ? (IsUInt64 ? BitPattern : Blocks![i]) : 0UL;
            ulong b2 = i < len2 ? (other.IsUInt64 ? other.BitPattern : other.Blocks![i]) : 0UL;
            count += BitOperations.PopCount(b1 | b2);
        }
        return count;
    }

    /// <summary>
    /// Computes the Hamming distance between this set and another (the number of indices that differ).
    /// </summary>
    /// <param name="other">The other set.</param>
    /// <returns>The symmetric difference cardinality.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int HammingDistance(IndexBitSet other)
    {
        int len1 = IsUInt64 ? 1 : Blocks!.Length;
        int len2 = other.IsUInt64 ? 1 : other.Blocks!.Length;
        int maxLen = Math.Max(len1, len2);
        int count = 0;
        for (int i = 0; i < maxLen; i++)
        {
            ulong b1 = i < len1 ? (IsUInt64 ? BitPattern : Blocks![i]) : 0UL;
            ulong b2 = i < len2 ? (other.IsUInt64 ? other.BitPattern : other.Blocks![i]) : 0UL;
            count += BitOperations.PopCount(b1 ^ b2);
        }
        return count;
    }

    /// <summary>
    /// Computes the Jaccard similarity coefficient between this set and another: |intersection| / |union|.
    /// Returns 1.0 if both sets are empty.
    /// </summary>
    /// <param name="other">The other set.</param>
    /// <returns>A similarity value between 0 and 1.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double JaccardSimilarity(IndexBitSet other)
    {
        int unionCount = UnionCount(other);
        if (unionCount == 0) return 1.0;
        return (double)IntersectCount(other) / unionCount;
    }

    /// <summary>
    /// Computes the overlap coefficient between this set and another: |intersection| / min(|this|, |other|).
    /// Returns 0.0 if the smaller set is empty.
    /// </summary>
    /// <param name="other">The other set.</param>
    /// <returns>A value between 0 and 1.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double OverlapCoefficient(IndexBitSet other)
    {
        int minCount = Math.Min(Count, other.Count);
        if (minCount == 0) return 0.0;
        return (double)IntersectCount(other) / minCount;
    }

    #endregion

    // --- Masking & Slicing Operations ---

    /// <summary>
    /// Extracts a sub-range of the set by first shifting right by 'start' bits and then keeping only the lower 'count' bits.
    /// </summary>
    /// <param name="start">Number of bits to shift right.</param>
    /// <param name="count">Number of bits to keep.</param>
    /// <returns>A new set containing indices from the original set that fell within the range [start, start+count-1], re-indexed starting at 0.</returns>
    public IndexBitSet ExtractRange(int start, int count)
    {
        if (count <= 0 || IsEmpty) return Zero;

        if (IsUInt64)
        {
            if (start >= 64) return Zero;
            ulong shifted = BitPattern >> start;
            if (count >= 64) return new IndexBitSet(shifted);
            ulong mask = (1UL << count) - 1;
            return new IndexBitSet(shifted & mask);
        }

        int blockShift = start / 64;
        int bitShift = start % 64;
        int currentLen = Blocks!.Length;

        if (blockShift >= currentLen) return Zero;

        // Calculate maximum blocks we actually need to fulfill the count
        int reqBlocksForCount = (count - 1) / 64 + 1;
        int newLen = Math.Min(currentLen - blockShift, reqBlocksForCount);
        var shiftedBlocks = new ulong[newLen];

        if (bitShift == 0)
        {
            Array.Copy(Blocks, blockShift, shiftedBlocks, 0, newLen);
        }
        else
        {
            int invShift = 64 - bitShift;
            for (int i = 0; i < newLen; i++)
            {
                ulong lower = Blocks[i + blockShift] >> bitShift;
                ulong upper = (i + blockShift + 1 < currentLen) 
                    ? Blocks[i + blockShift + 1] << invShift 
                    : 0UL;
                shiftedBlocks[i] = lower | upper;
            }
        }

        // Apply ClearBitsAbove logic directly to the highest populated block
        int remainder = count % 64;
        if (remainder != 0)
        {
            shiftedBlocks[newLen - 1] &= (1UL << remainder) - 1;
        }

        return FromTrustedArray(shiftedBlocks);
    }

    /// <summary>
    /// Clears all bits below a given index (i.e., keeps only indices >= index).
    /// </summary>
    /// <param name="index">The lower bound (inclusive).</param>
    /// <returns>A new set with indices less than index removed.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet ClearBitsBelow(int index)
    {
        if (index <= 0 || IsEmpty) return this;
            
        if (IsUInt64)
        {
            if (index >= 64) return Zero;
            return new IndexBitSet(BitPattern & (~0UL << index));
        }

        int blockIdx = index / 64;
        if (blockIdx >= Blocks!.Length) return Zero;

        var newBlocks = new ulong[Blocks.Length];
        Array.Copy(Blocks, newBlocks, Blocks.Length);

        for (int i = 0; i < blockIdx; i++) newBlocks[i] = 0UL;
        newBlocks[blockIdx] &= (~0UL << (index % 64));

        return FromTrustedArray(newBlocks);
    }

    /// <summary>
    /// Clears all bits above a given index (i.e., keeps only indices &lt;= index).
    /// </summary>
    /// <param name="index">The upper bound (inclusive).</param>
    /// <returns>A new set with indices greater than index removed.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet ClearBitsAbove(int index)
    {
        if (index < 0 || IsEmpty) return Zero;
            
        if (IsUInt64)
        {
            if (index >= 63) return this;
            return new IndexBitSet(BitPattern & ((1UL << (index + 1)) - 1));
        }

        int blockIdx = index / 64;
        if (blockIdx >= Blocks!.Length) return this;

        var newBlocks = new ulong[blockIdx + 1];
        Array.Copy(Blocks, newBlocks, blockIdx + 1);
            
        int bitIdx = index % 64;
        if (bitIdx < 63)
        {
            newBlocks[blockIdx] &= ((1UL << (bitIdx + 1)) - 1);
        }

        return FromTrustedArray(newBlocks);
    }

        
    /// <summary>
    /// Performs bitwise AND with another set.
    /// </summary>
    /// <param name="other">The other set.</param>
    /// <returns>A new set representing the intersection.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet BitwiseAnd(IndexBitSet other)
    {
        int maxLen = Math.Min(IsUInt64 ? 1 : Blocks!.Length, other.IsUInt64 ? 1 : other.Blocks!.Length);
        if (maxLen == 0) return Zero;
        if (maxLen == 1) return new IndexBitSet((IsUInt64 ? BitPattern : Blocks![0]) & (other.IsUInt64 ? other.BitPattern : other.Blocks![0]));

        var newBlocks = new ulong[maxLen];
        for (int i = 0; i < maxLen; i++) 
            newBlocks[i] = Blocks![i] & other.Blocks![i];
                
        return FromTrustedArray(newBlocks);
    }

    /// <summary>
    /// Performs bitwise OR with another set.
    /// </summary>
    /// <param name="other">The other set.</param>
    /// <returns>A new set representing the union.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet BitwiseOr(IndexBitSet other)
    {
        int len1 = IsUInt64 ? 1 : Blocks!.Length;
        int len2 = other.IsUInt64 ? 1 : other.Blocks!.Length;
        int maxLen = Math.Max(len1, len2);
            
        if (maxLen <= 1) 
            return new IndexBitSet((IsUInt64 ? BitPattern : 0UL) | (other.IsUInt64 ? other.BitPattern : 0UL));

        var newBlocks = new ulong[maxLen];
        for (int i = 0; i < maxLen; i++)
        {
            ulong b1 = i < len1 ? (IsUInt64 ? BitPattern : Blocks![i]) : 0UL;
            ulong b2 = i < len2 ? (other.IsUInt64 ? other.BitPattern : other.Blocks![i]) : 0UL;
            newBlocks[i] = b1 | b2;
        }
        return new IndexBitSet(newBlocks, true);
    }

    /// <summary>
    /// Performs bitwise XOR with another set.
    /// </summary>
    /// <param name="other">The other set.</param>
    /// <returns>A new set representing the symmetric difference.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet BitwiseXor(IndexBitSet other)
    {
        int len1 = IsUInt64 ? 1 : Blocks!.Length;
        int len2 = other.IsUInt64 ? 1 : other.Blocks!.Length;
        int maxLen = Math.Max(len1, len2);
            
        if (maxLen <= 1) 
            return new IndexBitSet((IsUInt64 ? BitPattern : 0UL) ^ (other.IsUInt64 ? other.BitPattern : 0UL));

        var newBlocks = new ulong[maxLen];
        for (int i = 0; i < maxLen; i++)
        {
            ulong b1 = i < len1 ? (IsUInt64 ? BitPattern : Blocks![i]) : 0UL;
            ulong b2 = i < len2 ? (other.IsUInt64 ? other.BitPattern : other.Blocks![i]) : 0UL;
            newBlocks[i] = b1 ^ b2;
        }
        return FromTrustedArray(newBlocks);
    }

    /// <summary>
    /// Performs bitwise AND NOT with another set (this & ~other).
    /// </summary>
    /// <param name="other">The other set.</param>
    /// <returns>A new set containing indices in this set that are not in the other.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet BitwiseAndNot(IndexBitSet other)
    {
        int len1 = IsUInt64 ? 1 : Blocks!.Length;
        int len2 = other.IsUInt64 ? 1 : other.Blocks!.Length;

        if (len1 <= 1)
        {
            ulong b1 = IsUInt64 ? BitPattern : 0UL;
            ulong b2 = other.IsUInt64 ? other.BitPattern : other.Blocks![0];
            return new IndexBitSet(b1 & ~b2);
        }

        var newBlocks = new ulong[len1];
        for (int i = 0; i < len1; i++)
        {
            ulong b1 = Blocks![i];
            ulong b2 = i < len2 ? (other.IsUInt64 ? other.BitPattern : other.Blocks![i]) : 0UL;
            newBlocks[i] = b1 & ~b2;
        }
        return FromTrustedArray(newBlocks);
    }


    /// <summary>
    /// Computes the bitwise NOT (complement) within the universe [0, maxIndex].
    /// </summary>
    /// <param name="maxIndex">The maximum index in the universe.</param>
    /// <returns>The complement set.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet BitwiseNot(int maxIndex)
    {
        if (maxIndex < 0) throw new ArgumentOutOfRangeException(nameof(maxIndex));
        if (IsEmpty) return FromMaskOfSize(maxIndex + 1);
        if (maxIndex < LastIndex) throw new InvalidOperationException();

        if (IsUInt64 && maxIndex < 64)
        {
            ulong mask = maxIndex == 63 ? ulong.MaxValue : (1UL << (maxIndex + 1)) - 1;
            return new IndexBitSet(~BitPattern & mask);
        }

        int reqBlocks = (maxIndex / 64) + 1;
        var newBlocks = new ulong[reqBlocks];
        for (int i = 0; i < reqBlocks; i++)
        {
            ulong current = i < (IsUInt64 ? 1 : Blocks!.Length) ? (IsUInt64 ? BitPattern : Blocks![i]) : 0UL;
            ulong mask = (i == reqBlocks - 1 && maxIndex % 64 != 63) ? (1UL << ((maxIndex % 64) + 1)) - 1 : ulong.MaxValue;
            newBlocks[i] = ~current & mask;
        }
        return FromTrustedArray(newBlocks);
    }

    /// <summary>
    /// Computes the NAND of this set and another within the universe [0, maxIndex].
    /// </summary>
    /// <param name="other">The other set.</param>
    /// <param name="maxIndex">The maximum index in the universe.</param>
    /// <returns>The complement of the intersection.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet BitwiseNand(IndexBitSet other, int maxIndex) => BitwiseAnd(other).BitwiseNot(maxIndex);

    /// <summary>
    /// Computes the NOR of this set and another within the universe [0, maxIndex].
    /// </summary>
    /// <param name="other">The other set.</param>
    /// <param name="maxIndex">The maximum index in the universe.</param>
    /// <returns>The complement of the union.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet BitwiseNor(IndexBitSet other, int maxIndex) => BitwiseOr(other).BitwiseNot(maxIndex);

    /// <summary>
    /// Computes the XNOR of this set and another within the universe [0, maxIndex].
    /// </summary>
    /// <param name="other">The other set.</param>
    /// <param name="maxIndex">The maximum index in the universe.</param>
    /// <returns>The complement of the symmetric difference.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet BitwiseXnor(IndexBitSet other, int maxIndex) => BitwiseXor(other).BitwiseNot(maxIndex);

    /// <summary>
    /// Computes the OR of this set with the complement of another set within the universe [0, maxIndex].
    /// </summary>
    /// <param name="other">The other set.</param>
    /// <param name="maxIndex">The maximum index in the universe.</param>
    /// <returns>A new set.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet BitwiseOrNot(IndexBitSet other, int maxIndex) => BitwiseOr(other.BitwiseNot(maxIndex));

    /// <summary>
    /// Computes the implication (this → other) within the universe [0, maxIndex]: complement(this) OR other.
    /// </summary>
    /// <param name="other">The other set.</param>
    /// <param name="maxIndex">The maximum index in the universe.</param>
    /// <returns>A new set.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet BitwiseImplies(IndexBitSet other, int maxIndex) => BitwiseNot(maxIndex).BitwiseOr(other);

        
    // --- Fast Bitwise Shifting Operations ---

    /// <summary>
    /// Shifts the bit pattern to the left by a given offset (effectively adding the offset to every index).
    /// </summary>
    /// <param name="offset">The number of positions to shift left (must be non-negative).</param>
    /// <returns>A new set with all indices increased by the offset.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet ShiftLeft(int offset)
    {
        if (offset == 0 || IsEmpty) return this;
        if (offset < 0) return ShiftRight(-offset);

        if (IsUInt64)
        {
            int leadingZeros = BitOperations.LeadingZeroCount(BitPattern);
            if (offset <= leadingZeros) return new IndexBitSet(BitPattern << offset);
                
            // Overflow requires expanding into the Blocks array
            int newBlocksCount = ((LastIndex + offset) / 64) + 1;
            var newBlocks = new ulong[newBlocksCount];
            newBlocks[offset / 64] = BitPattern << (offset % 64);
                
            if (offset % 64 != 0 && (offset / 64) + 1 < newBlocksCount)
            {
                newBlocks[(offset / 64) + 1] = BitPattern >> (64 - (offset % 64));
            }
            return new IndexBitSet(newBlocks, true);
        }

        int blockShift = offset / 64;
        int bitShift = offset % 64;
        int currentLen = Blocks!.Length;
        int reqBlocks = ((LastIndex + offset) / 64) + 1;
            
        var shiftedBlocks = new ulong[reqBlocks];
            
        if (bitShift == 0)
        {
            Array.Copy(Blocks, 0, shiftedBlocks, blockShift, currentLen);
        }
        else
        {
            int invShift = 64 - bitShift;
            shiftedBlocks[blockShift] = Blocks[0] << bitShift;
            for (int i = 1; i < currentLen; i++)
            {
                shiftedBlocks[i + blockShift] = (Blocks[i] << bitShift) | (Blocks[i - 1] >> invShift);
            }
            if (blockShift + currentLen < reqBlocks)
            {
                shiftedBlocks[blockShift + currentLen] = Blocks[currentLen - 1] >> invShift;
            }
        }
            
        return FromTrustedArray(shiftedBlocks);
    }

    /// <summary>
    /// Shifts the bit pattern to the right by a given offset (effectively subtracting the offset from every index).
    /// Indices that become negative are discarded.
    /// </summary>
    /// <param name="offset">The number of positions to shift right (must be non-negative).</param>
    /// <returns>A new set with all indices decreased by the offset (non-negative only).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet ShiftRight(int offset)
    {
        if (offset == 0 || IsEmpty) return this;
        if (offset < 0) return ShiftLeft(-offset);

        if (IsUInt64)
        {
            if (offset >= 64) return Zero;
            return new IndexBitSet(BitPattern >> offset);
        }

        int blockShift = offset / 64;
        int bitShift = offset % 64;
        int currentLen = Blocks!.Length;

        if (blockShift >= currentLen) return Zero;

        int newLen = currentLen - blockShift;
        var shiftedBlocks = new ulong[newLen];

        if (bitShift == 0)
        {
            Array.Copy(Blocks, blockShift, shiftedBlocks, 0, newLen);
        }
        else
        {
            int invShift = 64 - bitShift;
            for (int i = 0; i < newLen - 1; i++)
            {
                shiftedBlocks[i] = (Blocks[i + blockShift] >> bitShift) | (Blocks[i + blockShift + 1] << invShift);
            }
            shiftedBlocks[newLen - 1] = Blocks[currentLen - 1] >> bitShift;
        }

        return FromTrustedArray(shiftedBlocks);
    }


    #region Arbitrary-Precision Arithmetic Operations

    /// <summary>
    /// Performs arbitrary-precision addition of this set (treated as a binary number) with another set.
    /// </summary>
    public IndexBitSet Add(IndexBitSet other)
    {
        if (IsEmpty) return other;
        if (other.IsEmpty) return this;

        if (IsUInt64 && other.IsUInt64)
        {
            ulong sum = BitPattern + other.BitPattern;
            if (sum >= BitPattern) return new IndexBitSet(sum);
            return new IndexBitSet([sum, 1UL], true);
        }

        int len1 = IsUInt64 ? 1 : Blocks!.Length;
        int len2 = other.IsUInt64 ? 1 : other.Blocks!.Length;
        int maxLen = Math.Max(len1, len2);

        var result = new ulong[maxLen + 1];
        ulong carry = 0;

        for (int i = 0; i < maxLen; i++)
        {
            ulong b1 = i < len1 ? (IsUInt64 ? BitPattern : Blocks![i]) : 0UL;
            ulong b2 = i < len2 ? (other.IsUInt64 ? other.BitPattern : other.Blocks![i]) : 0UL;

            ulong sum = b1 + b2 + carry;
            // Constant-time overflow safe check for carry
            carry = (sum < b1 || (sum == b1 && carry == 1UL)) ? 1UL : 0UL;
            result[i] = sum;
        }

        if (carry > 0) result[maxLen] = carry;

        return FromTrustedArray(result);
    }

    /// <summary>
    /// Performs arbitrary-precision subtraction of another set from this set.
    /// </summary>
    public IndexBitSet Subtract(IndexBitSet other)
    {
        if (other.IsEmpty) return this;
        if (CompareTo(other) < 0) throw new InvalidOperationException("Underflow: resulting index set pattern would be negative.");

        if (IsUInt64 && other.IsUInt64) return new IndexBitSet(BitPattern - other.BitPattern);

        int len1 = IsUInt64 ? 1 : Blocks!.Length;
        int len2 = other.IsUInt64 ? 1 : other.Blocks!.Length;

        var result = new ulong[len1];
        ulong borrow = 0;

        for (int i = 0; i < len1; i++)
        {
            ulong b1 = IsUInt64 ? BitPattern : Blocks![i];
            ulong b2 = i < len2 ? (other.IsUInt64 ? other.BitPattern : other.Blocks![i]) : 0UL;

            ulong diff = b1 - b2 - borrow;
            // Constant-time overflow safe check for borrow
            borrow = (b1 < b2 || (b1 == b2 && borrow == 1UL)) ? 1UL : 0UL;
            result[i] = diff;
        }

        return FromTrustedArray(result);
    }

    /// <summary>
    /// Increments the set by one (adds 1 to the underlying binary number).
    /// </summary>
    /// <returns>A new set representing the incremented value.</returns>
    public IndexBitSet NextBinary()
    {
        if (IsUInt64)
            return BitPattern == ulong.MaxValue 
                ? FromPosition(64) 
                : new IndexBitSet(BitPattern + 1);

        int len = Blocks!.Length;
        bool allMax = true;
        for (int i = 0; i < len; i++)
        {
            if (Blocks[i] != ulong.MaxValue)
            {
                allMax = false;
                break;
            }
        }

        var newBlocks = new ulong[allMax ? len + 1 : len];
        Array.Copy(Blocks, newBlocks, len);

        for (int i = 0; i < newBlocks.Length; i++)
        {
            if (newBlocks[i] == ulong.MaxValue)
            {
                newBlocks[i] = 0;
            }
            else
            {
                newBlocks[i]++;
                break;
            }
        }
        
        // By mathematical definition, incrementing never produces trailing zeros.
        // Bypass FromTrustedArray overhead.
        return new IndexBitSet(newBlocks, true);
    }

    /// <summary>
    /// Decrements the set by one (subtracts 1 from the underlying binary number).
    /// </summary>
    /// <returns>A new set representing the decremented value.</returns>
    /// <exception cref="InvalidOperationException">Thrown if underflow occurs.</exception>
    public IndexBitSet PrevBinary()
    {
        if (IsEmpty) throw new InvalidOperationException("Empty set has no previous");
        if (IsUInt64) return new IndexBitSet(BitPattern - 1);

        var newBlocks = new ulong[Blocks!.Length];
        Array.Copy(Blocks, newBlocks, Blocks.Length);

        for (int i = 0; i < newBlocks.Length; i++)
        {
            if (newBlocks[i] == 0)
            {
                newBlocks[i] = ulong.MaxValue;
            }
            else
            {
                newBlocks[i]--;
                break;
            }
        }
        
        int validLength = newBlocks.Length;
        while (validLength > 0 && newBlocks[validLength - 1] == 0UL)
        {
            validLength--;
        }

        if (validLength == 0) return Zero;
        if (validLength == 1) return new IndexBitSet(newBlocks[0]);

        if (validLength < newBlocks.Length)
        {
            var trimmedBlocks = new ulong[validLength];
            Array.Copy(newBlocks, trimmedBlocks, validLength);
            
            // Trust the manual trim, bypass FromTrustedArray overhead
            return new IndexBitSet(trimmedBlocks, true);
        }

        // Trust the exact array, bypass FromTrustedArray overhead
        return new IndexBitSet(newBlocks, true);
    }

    /// <summary>
    /// Gets the next bit pattern in the Gray code sequence from the current bit pattern.
    /// </summary>
    /// <returns>A new set representing the next Gray code.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet NextGrayCode()
    {
        if (IsUInt64)
        {
            // Calculate parity: true if odd, false if even
            bool isOdd = (BitOperations.PopCount(BitPattern) & 1) != 0;
            
            if (!isOdd)
            {
                // Even parity: toggle the 0th bit
                return new IndexBitSet(BitPattern ^ 1UL);
            }
            
            // Odd parity: toggle the bit immediately to the left of the lowest set bit
            int tz = BitOperations.TrailingZeroCount(BitPattern);
            if (tz < 63)
            {
                return new IndexBitSet(BitPattern ^ (1UL << (tz + 1)));
            }
            
            // Fallback: If tz == 63, we must toggle bit 64. 
            // This requires expanding out of IsUInt64 into the Blocks array.
            return ToggleBit(tz + 1);
        }

        // General case for arbitrary-precision array
        bool isOddParity = (Count & 1) != 0;
        return ToggleBit(isOddParity ? FirstIndex + 1 : 0);
    }

    /// <summary>
    /// Gets the previous bit pattern in the Gray code sequence from the current bit pattern.
    /// </summary>
    /// <returns>A new set representing the previous Gray code.</returns>
    /// <exception cref="InvalidOperationException">Thrown if the current set is empty (Gray code 0 has no previous).</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet PrevGrayCode()
    {
        if (IsEmpty) 
            throw new InvalidOperationException("Empty set has no previous Gray code.");

        if (IsUInt64)
        {
            bool isOdd = (BitOperations.PopCount(BitPattern) & 1) != 0;
            
            if (isOdd)
            {
                // Odd parity: it was reached from an even parity state by toggling the 0th bit
                return new IndexBitSet(BitPattern ^ 1UL);
            }
            
            // Even parity: it was reached from an odd parity by toggling the bit left of the lowest set bit.
            // Mathematical Guarantee: If a 64-bit integer has even parity and > 0, tz is at most 62. 
            // (If tz was 63, it would be exactly 1UL << 63, which has odd parity).
            // Therefore, (tz + 1) will never overflow a 64-bit shift here.
            int tz = BitOperations.TrailingZeroCount(BitPattern);
            return new IndexBitSet(BitPattern ^ (1UL << (tz + 1)));
        }

        // General case for arbitrary-precision array
        bool isOddParity = (Count & 1) != 0;
        return ToggleBit(isOddParity ? 0 : FirstIndex + 1);
    }

    /// <summary>
    /// Converts this set, treating it as a standard binary pattern, into its corresponding Gray code pattern.
    /// </summary>
    /// <returns>A new set representing the Gray code sequence pattern.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet ToGrayCode()
    {
        if (IsEmpty) return this;

        if (IsUInt64)
            return new IndexBitSet(BitPattern.BinaryToGrayCode());

        int len = Blocks!.Length;
        var newBlocks = new ulong[len];
        
        for (int i = 0; i < len; i++)
        {
            ulong current = Blocks[i];
            
            // Shift the lowest bit of the next higher block into the highest bit position of the current block
            ulong nextShifted = (i + 1 < len) ? (Blocks[i + 1] << 63) : 0UL;
            newBlocks[i] = current.BinaryToGrayCode() ^ nextShifted;
        }

        // The MSB of the highest block remains unchanged during Gray code conversion.
        // Therefore, we can bypass the trailing zero check overhead.
        return new IndexBitSet(newBlocks, true);
    }
    
    #endregion
    
    /// <summary>
    /// Attempts to extract all set indices into a pre-allocated span to guarantee zero heap allocations.
    /// </summary>
    /// <param name="destination">The span to write the indices into.</param>
    /// <param name="written">The number of indices written.</param>
    /// <returns>True if the span was large enough; otherwise, false.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetIndices(Span<int> destination, out int written)
    {
        written = 0;
        if (destination.Length < Count) return false; // Count uses the existing property

        if (IsUInt64) 
        {
            ulong bp = BitPattern; 
            while (bp != 0)
            {
                destination[written++] = BitOperations.TrailingZeroCount(bp);
                bp &= bp - 1;
            }
        }
        else
        {
            var blocks = Blocks!; 
            for (int i = 0; i < blocks.Length; i++)
            {
                ulong bp = blocks[i];
                if (bp == 0) continue;
        
                int offset = i * 64;
                while (bp != 0)
                {
                    destination[written++] = offset + BitOperations.TrailingZeroCount(bp);
                    bp &= bp - 1;
                }
            }
        }

        return true;
    }
    
    /// <summary>
    /// Finds the index of the first-set bit at or after the specified starting index.
    /// Returns -1 if no further set bits exist.
    /// </summary>
    /// <param name="startIndex">The index to start searching from (inclusive).</param>
    /// <returns>The next set bit's index, or -1 if none.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetNextSetBit(int startIndex)
    {
        if (startIndex < 0) startIndex = 0;

        if (IsUInt64)
        {
            if (startIndex >= 64) return -1;
            ulong mask = ~0UL << startIndex;
            ulong masked = BitPattern & mask;
            return masked == 0 ? -1 : BitOperations.TrailingZeroCount(masked);
        }

        int blockIdx = startIndex / 64;
        if (blockIdx >= Blocks!.Length) return -1;

        ulong firstMask = ~0UL << (startIndex % 64);
        ulong maskedBlock = Blocks![blockIdx] & firstMask;

        if (maskedBlock != 0) return (blockIdx * 64) + BitOperations.TrailingZeroCount(maskedBlock);

        for (int i = blockIdx + 1; i < Blocks.Length; i++)
        {
            if (Blocks[i] != 0) return (i * 64) + BitOperations.TrailingZeroCount(Blocks[i]);
        }

        return -1;
    }
    
    /// <summary>
    /// Returns an enumerable sequence of all indices in the set in increasing order.
    /// </summary>
    /// <returns>An enumerable of the indices.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IEnumerable<int> GetIndices()
    {
        if (IsUInt64)
        {
            foreach (var i in BitPattern.GetSetBitPositions()) yield return i;
        }
        else
        {
            for (int i = 0; i < Blocks!.Length; i++)
            {
                var bp = Blocks[i];
                while (bp != 0)
                {
                    int bit = BitOperations.TrailingZeroCount(bp);
                    yield return (i * 64) + bit;
                    bp &= bp - 1;
                }
            }
        }
    }

    /// <summary>
    /// Extracts all set indices into a newly allocated integer array with optimal performance.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int[] GetIndicesAsArray()
    {
        if (IsEmpty) return [];

        int[] result = new int[Count];
        int pos = 0;

        if (IsUInt64)
        {
            ulong bp = BitPattern;
            while (bp != 0)
            {
                result[pos++] = BitOperations.TrailingZeroCount(bp);
                bp &= bp - 1;
            }
        }
        else
        {
            var blocks = Blocks!;
            for (int i = 0; i < blocks.Length; i++)
            {
                ulong bp = blocks[i];
                if (bp == 0) continue;

                int offset = i * 64;
                while (bp != 0)
                {
                    result[pos++] = offset + BitOperations.TrailingZeroCount(bp);
                    bp &= bp - 1;
                }
            }
        }

        return result;
    }

    /// <summary>
    /// Gets a read-only span over the explicitly extracted indices. 
    /// Note: Callers should prefer <see cref="TryGetIndices"/> for zero-allocation performance.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ReadOnlySpan<int> GetIndicesAsSpan() => GetIndicesAsArray();

    /// <summary>
    /// Copies the underlying bit blocks into a destination span.
    /// </summary>
    /// <param name="destination">The span to copy into (must be large enough).</param>
    /// <exception cref="ArgumentException">Thrown if destination is too small.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CopyTo(Span<ulong> destination)
    {
        if (IsUInt64)
        {
            if (destination.Length < 1) throw new ArgumentException("Destination span is too small.");
            destination[0] = BitPattern;
        }
        else
        {
            if (destination.Length < Blocks!.Length) throw new ArgumentException("Destination span is too small.");
            Blocks.CopyTo(destination);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexSet ToIndexSet() => new IndexSet(this);
    
    /// <summary>
    /// Computes the Rank of the index: the number of set bits strictly less than the given index.
    /// This complements the indexer (Select) operation.
    /// </summary>
    /// <param name="index">The upper-bound index (exclusive).</param>
    /// <returns>The number of indices present in the set that are smaller than the specified index.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Rank(int index)
    {
        if (index <= 0 || IsEmpty) return 0;

        if (IsUInt64)
        {
            if (index >= 64) return BitOperations.PopCount(BitPattern);
            return BitOperations.PopCount(BitPattern & ((1UL << index) - 1));
        }

        int blockIdx = index / 64;
        int count = 0;
        int len = Blocks!.Length;

        // Count fully covered blocks
        int limit = Math.Min(blockIdx, len);
        for (int i = 0; i < limit; i++)
        {
            count += BitOperations.PopCount(Blocks[i]);
        }

        // Count partial block if within bounds
        if (blockIdx < len)
        {
            count += BitOperations.PopCount(Blocks[blockIdx] & ((1UL << (index % 64)) - 1));
        }

        return count;
    }
    
    /// <summary>
    /// Enumerates contiguous sequences of set indices as (Start, Length) pairs.
    /// Highly optimized using bitwise arithmetic to skip intermediate zeros and ones.
    /// </summary>
    /// <returns>An enumerable of contiguous range tuples.</returns>
    public IEnumerable<(int Start, int Length)> GetContiguousRanges()
    {
        if (IsEmpty) yield break;

        if (IsUInt64)
        {
            ulong p = BitPattern;
            while (p != 0)
            {
                int start = BitOperations.TrailingZeroCount(p);
                // Invert, shift down, and find next zero to get the length of the 1-block
                int length = BitOperations.TrailingZeroCount(~(p >> start));
                if (length == 64) length = 64 - start; // Catch overflow bounds

                yield return (start, length);
                
                // Clear the lowest contiguous block of 1s
                p &= p + (1UL << start); 
            }
        }
        else
        {
            int start = -1;
            int currentLength = 0;

            // Fallback to optimized iteration for arbitrary precision
            for (int i = 0; i < Blocks!.Length; i++)
            {
                ulong p = Blocks[i];
                int offset = i * 64;
                
                while (p != 0)
                {
                    int bit = BitOperations.TrailingZeroCount(p);
                    int globalIndex = offset + bit;

                    if (start == -1)
                    {
                        start = globalIndex;
                        currentLength = 1;
                    }
                    else if (globalIndex == start + currentLength)
                    {
                        currentLength++;
                    }
                    else
                    {
                        yield return (start, currentLength);
                        start = globalIndex;
                        currentLength = 1;
                    }
                    p &= p - 1; // Clear lowest set bit
                }
            }
            if (start != -1) yield return (start, currentLength);
        }
    }
    
    /// <summary>
    /// Enumerates all submasks (subsets) of the current index set in descending integer order.
    /// For example, if the set is {0, 2}, yields {0, 2}, {2}, {0}, and {}.
    /// </summary>
    /// <returns>An enumerable of all sub-index sets.</returns>
    public IEnumerable<IndexBitSet> EnumerateSubsets()
    {
        if (IsEmpty)
        {
            yield return Zero;
            yield break;
        }

        if (IsUInt64)
        {
            ulong mask = BitPattern;
            ulong sub = mask;
            do
            {
                yield return new IndexBitSet(sub);
                sub = (sub - 1) & mask;
            } while (sub != mask); // The (0 - 1) & mask wraps around to mask, signaling completion
        }
        else
        {
            // For arbitrary precision, extract to array and generate via combinatorial counter
            int[] indices = GetIndicesAsArray();
            int subsetsCount = 1 << indices.Length; 
            
            for (int i = subsetsCount - 1; i >= 0; i--)
            {
                IndexBitSet currentSubset = Zero;
                int temp = i;
                int pos = 0;
                while (temp > 0)
                {
                    if ((temp & 1) != 0) currentSubset = currentSubset.TryInsert(indices[pos]);
                    temp >>= 1;
                    pos++;
                }
                yield return currentSubset;
            }
        }
    }
    
    /// <summary>
    /// Reverses the bits of the set within a specified universe size. 
    /// Index 0 swaps with (bitLength - 1), 1 with (bitLength - 2), etc.
    /// </summary>
    /// <param name="bitLength">The size of the bit universe to reverse.</param>
    /// <returns>A new set with reflected bits.</returns>
    public IndexBitSet ReverseBits(int bitLength)
    {
        if (bitLength <= 0 || IsEmpty) return Zero;

        if (IsUInt64 && bitLength <= 64)
        {
            ulong p = BitPattern;
            if (bitLength < 64) p &= (1UL << bitLength) - 1;

            // 64-bit SWAR (SIMD Within A Register) reversal
            p = ((p >> 1) & 0x5555555555555555UL) | ((p & 0x5555555555555555UL) << 1);
            p = ((p >> 2) & 0x3333333333333333UL) | ((p & 0x3333333333333333UL) << 2);
            p = ((p >> 4) & 0x0F0F0F0F0F0F0F0FUL) | ((p & 0x0F0F0F0F0F0F0F0FUL) << 4);
            p = ((p >> 8) & 0x00FF00FF00FF00FFUL) | ((p & 0x00FF00FF00FF00FFUL) << 8);
            p = ((p >> 16) & 0x0000FFFF0000FFFFUL) | ((p & 0x0000FFFF0000FFFFUL) << 16);
            p = ((p >> 32) & 0x00000000FFFFFFFFUL) | ((p & 0x00000000FFFFFFFFUL) << 32);

            return new IndexBitSet(p >> (64 - bitLength));
        }

        // Fallback for arbitrary precision
        var reversedBlocks = new ulong[(bitLength - 1) / 64 + 1];
        foreach (int index in GetIndices())
        {
            if (index >= bitLength) break;
            
            int newIndex = bitLength - 1 - index;
            reversedBlocks[newIndex / 64] |= 1UL << (newIndex % 64);
        }

        return FromTrustedArray(reversedBlocks);
    }

    // ---------------------------------------------------------------------
    // Element Selection (by set bits / zero bits)
    // ---------------------------------------------------------------------

    /// <summary>
    /// Copies elements from the source list whose indices are set in this bitset
    /// into the destination span. Only indices within the source length are considered.
    /// </summary>
    /// <typeparam name="T">Element type.</typeparam>
    /// <param name="source">Source list of elements (indexable).</param>
    /// <param name="destination">Destination span to receive selected elements.</param>
    /// <returns>The number of elements actually copied (will not exceed destination.Length).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CopyByOneBitsTo<T>(IReadOnlyList<T> source, Span<T> destination)
    {
        int count = 0;
        int max = source.Count;
        int idx = GetNextSetBit(0);
        while (idx >= 0 && idx < max)
        {
            if (count >= destination.Length) break;
            destination[count++] = source[idx];
            idx = GetNextSetBit(idx + 1);
        }
        return count;
    }

    /// <summary>
    /// Copies elements from the source span whose indices are set in this bitset
    /// into the destination span. Only indices within the source length are considered.
    /// </summary>
    /// <typeparam name="T">Element type.</typeparam>
    /// <param name="source">Source span of elements.</param>
    /// <param name="destination">Destination span to receive selected elements.</param>
    /// <returns>The number of elements actually copied (will not exceed destination.Length).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CopyByOneBitsTo<T>(ReadOnlySpan<T> source, Span<T> destination)
    {
        int count = 0;
        int max = source.Length;
        int idx = GetNextSetBit(0);
        while (idx >= 0 && idx < max)
        {
            if (count >= destination.Length) break;
            destination[count++] = source[idx];
            idx = GetNextSetBit(idx + 1);
        }
        return count;
    }

    /// <summary>
    /// Copies elements from the source list whose indices are <b>not</b> set in this bitset
    /// (i.e., zero bits) into the destination span. Only indices within the source length are considered.
    /// </summary>
    /// <typeparam name="T">Element type.</typeparam>
    /// <param name="source">Source list of elements (indexable).</param>
    /// <param name="destination">Destination span to receive selected elements.</param>
    /// <returns>The number of elements actually copied (will not exceed destination.Length).</returns>
    public int CopyByZeroBitsTo<T>(IReadOnlyList<T> source, Span<T> destination)
    {
        int count = 0;
        int max = source.Count;
        if (max <= 0) return 0;

        if (IsUInt64)
        {
            ulong mask = max < 64 ? ((1UL << max) - 1) : ulong.MaxValue;
            ulong zeroMask = ~BitPattern & mask;
            while (zeroMask != 0)
            {
                int bit = BitOperations.TrailingZeroCount(zeroMask);
                if (bit >= max) break;
                if (count >= destination.Length) break;
                destination[count++] = source[bit];
                zeroMask &= zeroMask - 1;
            }
        }
        else
        {
            int blockCount = (max + 63) >> 6; // /64
            var blocks = Blocks!;
            for (int i = 0; i < blockCount; i++)
            {
                ulong block = (i < blocks.Length) ? blocks[i] : 0UL;
                int bitsInBlock = (i == blockCount - 1) ? ((max - 1) & 63) + 1 : 64;
                ulong mask = (bitsInBlock == 64) ? ulong.MaxValue : ((1UL << bitsInBlock) - 1);
                ulong zeroBlock = (~block) & mask;
                while (zeroBlock != 0)
                {
                    int bit = BitOperations.TrailingZeroCount(zeroBlock);
                    int index = (i << 6) + bit; // i*64
                    if (index >= max) break;
                    if (count >= destination.Length) break;
                    destination[count++] = source[index];
                    zeroBlock &= zeroBlock - 1;
                }
            }
        }
        return count;
    }

    /// <summary>
    /// Copies elements from the source span whose indices are <b>not</b> set in this bitset
    /// (i.e., zero bits) into the destination span. Only indices within the source length are considered.
    /// </summary>
    /// <typeparam name="T">Element type.</typeparam>
    /// <param name="source">Source span of elements.</param>
    /// <param name="destination">Destination span to receive selected elements.</param>
    /// <returns>The number of elements actually copied (will not exceed destination.Length).</returns>
    public int CopyByZeroBitsTo<T>(ReadOnlySpan<T> source, Span<T> destination)
    {
        int count = 0;
        int max = source.Length;
        if (max <= 0) return 0;

        if (IsUInt64)
        {
            ulong mask = max < 64 ? ((1UL << max) - 1) : ulong.MaxValue;
            ulong zeroMask = ~BitPattern & mask;
            while (zeroMask != 0)
            {
                int bit = BitOperations.TrailingZeroCount(zeroMask);
                if (bit >= max) break;
                if (count >= destination.Length) break;
                destination[count++] = source[bit];
                zeroMask &= zeroMask - 1;
            }
        }
        else
        {
            int blockCount = (max + 63) >> 6;
            var blocks = Blocks!;
            for (int i = 0; i < blockCount; i++)
            {
                ulong block = (i < blocks.Length) ? blocks[i] : 0UL;
                int bitsInBlock = (i == blockCount - 1) ? ((max - 1) & 63) + 1 : 64;
                ulong mask = (bitsInBlock == 64) ? ulong.MaxValue : ((1UL << bitsInBlock) - 1);
                ulong zeroBlock = (~block) & mask;
                while (zeroBlock != 0)
                {
                    int bit = BitOperations.TrailingZeroCount(zeroBlock);
                    int index = (i << 6) + bit;
                    if (index >= max) break;
                    if (count >= destination.Length) break;
                    destination[count++] = source[index];
                    zeroBlock &= zeroBlock - 1;
                }
            }
        }
        return count;
    }

    /// <summary>
    /// Returns a new array containing elements from the source list whose indices are set in this bitset.
    /// </summary>
    /// <typeparam name="T">Element type.</typeparam>
    /// <param name="source">Source list of elements.</param>
    /// <returns>An array of selected elements (in increasing index order).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public T[] FilterByOneBits<T>(IReadOnlyList<T> source)
    {
        int count = Rank(source.Count);
        var result = new T[count];
        CopyByOneBitsTo(source, result);
        return result;
    }

    /// <summary>
    /// Returns a new array containing elements from the source list whose indices are <b>not</b> set in this bitset.
    /// </summary>
    /// <typeparam name="T">Element type.</typeparam>
    /// <param name="source">Source list of elements.</param>
    /// <returns>An array of selected elements (in increasing index order).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public T[] FilterByZeroBits<T>(IReadOnlyList<T> source)
    {
        int count = source.Count - Rank(source.Count);
        var result = new T[count];
        CopyByZeroBitsTo(source, result);
        return result;
    }

    #region Conversion / Serialization Helpers

    /// <summary>
    /// Attempts to get the set as a single 64-bit pattern.
    /// Returns false if the set requires more than one 64-bit block.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetUInt64(out ulong pattern)
    {
        if (IsUInt64)
        {
            pattern = BitPattern;
            return true;
        }

        pattern = 0UL;
        return false;
    }

    /// <summary>
    /// Converts the set to a 64-bit pattern.
    /// Throws if the set cannot fit into 64 bits.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ulong ToUInt64()
    {
        if (IsUInt64)
            return BitPattern;

        throw new OverflowException("The index set cannot fit in a UInt64.");
    }

    /// <summary>
    /// Returns a normalized copy of the underlying 64-bit blocks.
    /// Empty sets return an empty array.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ulong[] ToUInt64Array()
    {
        if (IsEmpty)
            return [];

        if (IsUInt64)
            return [BitPattern];

        var result = new ulong[Blocks!.Length];
        Array.Copy(Blocks, result, Blocks.Length);
        return result;
    }

    /// <summary>
    /// Attempts to copy the normalized underlying blocks into a destination span.
    /// Empty sets copy nothing and always succeed.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryCopyBlocksTo(Span<ulong> destination)
    {
        if (IsEmpty)
            return true;

        if (IsUInt64)
        {
            if (destination.Length < 1)
                return false;

            destination[0] = BitPattern;
            return true;
        }

        if (destination.Length < Blocks!.Length)
            return false;

        Blocks.CopyTo(destination);
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool[] ToBooleanArray(int size)
    {
        return ToArray(size, true, false);
    }
    
    /// <summary>
    /// Creates a new array of length <paramref name="size"/> where each element is either
    /// <paramref name="trueValue"/> (if the corresponding index is set) or
    /// <paramref name="falseValue"/> (if not).
    /// </summary>
    /// <typeparam name="T">Element type.</typeparam>
    /// <param name="size">Length of the output array. Must be at least <see cref="LastIndex"/>+1 unless the set is empty.</param>
    /// <param name="trueValue">Value to place for set bits.</param>
    /// <param name="falseValue">Value to place for zero bits.</param>
    /// <returns>A new array of length <paramref name="size"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="size"/> is negative or too small to contain all set bits.</exception>
    public T[] ToArray<T>(int size, T trueValue, T falseValue)
    {
        if (size < 0)
            throw new ArgumentOutOfRangeException(nameof(size), "Size cannot be negative.");

        if (size == 0)
            return [];

        if (!IsEmpty && size < LastIndex + 1)
            throw new ArgumentOutOfRangeException(
                nameof(size),
                $"Size must be at least {LastIndex + 1} to accommodate all set bits.");

        var result = new T[size];

        // Fill everything with falseValue, then overwrite set positions with trueValue.
        Array.Fill(result, falseValue);

        // If the set is empty, just fill with falseValue.
        if (IsEmpty) return result;

        int idx = GetNextSetBit(0);
        while (idx >= 0 && idx < size)
        {
            result[idx] = trueValue;
            idx = GetNextSetBit(idx + 1);
        }

        return result;
    }

    /// <summary>
    /// Creates a new array of length <paramref name="size"/> where each element is
    /// produced by applying <paramref name="bitMapping"/> to the boolean value of
    /// the corresponding bit (true for set, false for zero).
    /// </summary>
    /// <typeparam name="T">Element type.</typeparam>
    /// <param name="size">Length of the output array. Must be at least <see cref="LastIndex"/>+1 unless the set is empty.</param>
    /// <param name="bitMapping">Function that maps a bool (true = set) to the desired output value.</param>
    /// <returns>A new array of length <paramref name="size"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="size"/> is negative or too small to contain all set bits.</exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="bitMapping"/> is null.</exception>
    public T[] ToArray<T>(int size, Func<bool, T> bitMapping)
    {
        if (size < 0)
            throw new ArgumentOutOfRangeException(nameof(size), "Size cannot be negative.");

        if (size == 0)
            return [];

        if (!IsEmpty && size < LastIndex + 1)
            throw new ArgumentOutOfRangeException(
                nameof(size),
                $"Size must be at least {LastIndex + 1} to accommodate all set bits.");

        if (bitMapping is null)
            throw new ArgumentNullException(nameof(bitMapping));

        var result = new T[size];

        // Handle empty set efficiently.
        if (IsEmpty)
        {
            for (int i = 0; i < size; i++)
                result[i] = bitMapping(false);
            return result;
        }

        // Process block by block for speed.
        if (IsUInt64)
        {
            ulong pattern = BitPattern;
            for (int i = 0; i < size; i++)
            {
                bool isSet = ((pattern >> i) & 1UL) != 0;
                result[i] = bitMapping(isSet);
            }
        }
        else
        {
            var blocks = Blocks!;
            int blockCount = (size + 63) >> 6; // ceil(size / 64)

            for (int b = 0; b < blockCount; b++)
            {
                ulong block = b < blocks.Length ? blocks[b] : 0UL;
                int baseIndex = b << 6;
                int maxBit = Math.Min(64, size - baseIndex);

                for (int bit = 0; bit < maxBit; bit++)
                {
                    bool isSet = ((block >> bit) & 1UL) != 0;
                    result[baseIndex + bit] = bitMapping(isSet);
                }
            }
        }

        return result;
    }
    
    /// <summary>
    /// Gets the minimal number of bytes needed to serialize the set
    /// using little-endian byte order.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetByteCount()
    {
        if (IsEmpty)
            return 0;

        return (int)((LastIndex + 8L) / 8L);
    }

    /// <summary>
    /// Writes the set into a byte span using little-endian encoding.
    /// Returns false if the destination is too small.
    /// </summary>
    public bool TryWriteBytes(Span<byte> destination)
    {
        int byteCount = GetByteCount();

        if (destination.Length < byteCount)
            return false;

        if (byteCount == 0)
            return true;

        if (IsUInt64)
        {
            if (byteCount == 8)
            {
                System.Buffers.Binary.BinaryPrimitives.WriteUInt64LittleEndian(destination, BitPattern);
            }
            else
            {
                for (int i = 0; i < byteCount; i++)
                    destination[i] = (byte)(BitPattern >> (8 * i));
            }

            return true;
        }

        var blocks = Blocks!;
        int fullBlocks = byteCount >> 3;
        int offset = 0;

        for (int i = 0; i < fullBlocks; i++)
        {
            System.Buffers.Binary.BinaryPrimitives.WriteUInt64LittleEndian(
                destination.Slice(offset, 8),
                blocks[i]);

            offset += 8;
        }

        int remaining = byteCount & 7;

        if (remaining != 0)
        {
            ulong last = blocks[fullBlocks];

            for (int i = 0; i < remaining; i++)
                destination[offset + i] = (byte)(last >> (8 * i));
        }

        return true;
    }

    /// <summary>
    /// Serializes the set into a minimal little-endian byte array.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte[] ToByteArray()
    {
        byte[] bytes = new byte[GetByteCount()];
        TryWriteBytes(bytes);
        return bytes;
    }

    #endregion

    #region Additional Factory Methods

    /// <summary>
    /// Creates an index set from an enumerable sequence of indices.
    /// Duplicate indices are collapsed automatically.
    /// </summary>
    public static IndexBitSet FromIndices(IEnumerable<int> indices)
    {
        if (indices is null)
            throw new ArgumentNullException(nameof(indices));

        if (indices is IndexBitSet existing)
            return existing;

        ulong[] blocks = [];

        foreach (int index in indices)
        {
            if (index < 0)
                throw new InvalidOperationException("Negative indices are not supported.");

            int blockIndex = index >> 6;

            EnsureBlockCapacity(ref blocks, blockIndex);

            blocks[blockIndex] |= 1UL << (index & 63);
        }

        return FromTrustedArray(blocks);
    }

    /// <summary>
    /// Creates an index set from a predicate over indices [0, length).
    /// </summary>
    public static IndexBitSet FromPredicate(int length, Func<int, bool> predicate)
    {
        if (predicate is null)
            throw new ArgumentNullException(nameof(predicate));

        if (length < 0)
            throw new ArgumentOutOfRangeException(nameof(length), "Length cannot be negative.");

        if (length == 0)
            return Zero;

        var blocks = new ulong[(length - 1) / 64 + 1];

        for (int i = 0; i < length; i++)
        {
            if (predicate(i))
                blocks[i >> 6] |= 1UL << (i & 63);
        }

        return FromTrustedArray(blocks);
    }

    /// <summary>
    /// Creates an index set from a boolean span, where true means the bit is set.
    /// </summary>
    public static IndexBitSet FromBooleanSpan(ReadOnlySpan<bool> values)
    {
        if (values.IsEmpty)
            return Zero;

        int length = values.Length;
        var blocks = new ulong[(length - 1) / 64 + 1];

        for (int i = 0; i < length; i++)
        {
            if (values[i])
                blocks[i >> 6] |= 1UL << (i & 63);
        }

        return FromTrustedArray(blocks);
    }

    #endregion

    #region Set API Aliases

    /// <summary>
    /// Returns the union of this set and another set.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet Union(IndexBitSet other) => BitwiseOr(other);

    /// <summary>
    /// Returns the intersection of this set and another set.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet Intersect(IndexBitSet other) => BitwiseAnd(other);

    /// <summary>
    /// Returns this set minus another set.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet Except(IndexBitSet other) => BitwiseAndNot(other);

    /// <summary>
    /// Returns the symmetric difference of this set and another set.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet SymmetricExcept(IndexBitSet other) => BitwiseXor(other);

    /// <summary>
    /// Determines whether this set equals another set.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SetEquals(IndexBitSet other) => Equals(other);

    /// <summary>
    /// Determines whether this set contains all indices of another set.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Contains(IndexBitSet other) => IsSupersetOf(other);

    /// <summary>
    /// Determines whether this set shares at least one index with another set.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ContainsAny(IndexBitSet other) => Overlaps(other);

    /// <summary>
    /// Determines whether this set shares no indices with another set.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ContainsNone(IndexBitSet other) => IsDisjoint(other);

    #endregion

    #region Range Queries and Range Editing

    /// <summary>
    /// Keeps only bits in the range [start, start + count - 1].
    /// Bits outside the range are cleared.
    /// </summary>
    public IndexBitSet KeepBitsInRange(int start, int count)
    {
        ValidateIndexRange(start, count, out int end);

        if (count == 0 || IsEmpty)
            return Zero;

        if (end < FirstIndex || start > LastIndex)
            return Zero;

        if (IsUInt64)
        {
            if (start >= 64)
                return Zero;

            int effectiveEnd = Math.Min(end, 63);
            return new IndexBitSet(BitPattern & MakeBlockMask(start, effectiveEnd));
        }

        var blocks = Blocks!;
        int startBlock = start >> 6;

        if (startBlock >= blocks.Length)
            return Zero;

        int endBlock = end >> 6;
        int effectiveEndBlock = Math.Min(endBlock, blocks.Length - 1);
        int effectiveEndBit = endBlock >= blocks.Length ? 63 : end & 63;

        var newBlocks = new ulong[effectiveEndBlock + 1];
        Array.Copy(blocks, newBlocks, effectiveEndBlock + 1);

        int startBit = start & 63;

        for (int i = 0; i < startBlock; i++)
            newBlocks[i] = 0UL;

        if (startBlock == effectiveEndBlock)
        {
            newBlocks[startBlock] &= MakeBlockMask(startBit, effectiveEndBit);
        }
        else
        {
            newBlocks[startBlock] &= ulong.MaxValue << startBit;

            for (int i = startBlock + 1; i < effectiveEndBlock; i++)
                newBlocks[i] = 0UL;

            newBlocks[effectiveEndBlock] &= effectiveEndBit == 63
                ? ulong.MaxValue
                : (1UL << (effectiveEndBit + 1)) - 1UL;
        }

        return FromTrustedArray(newBlocks);
    }

    /// <summary>
    /// Clears all bits in the range [start, start + count - 1].
    /// </summary>
    public IndexBitSet ClearBitsInRange(int start, int count)
    {
        ValidateIndexRange(start, count, out int end);

        if (count == 0 || IsEmpty)
            return this;

        int startBlock = start >> 6;
        int currentLength = IsUInt64 ? 1 : Blocks!.Length;

        if (startBlock >= currentLength)
            return this;

        int endBlock = end >> 6;
        int effectiveEndBlock = Math.Min(endBlock, currentLength - 1);
        int effectiveEndBit = endBlock >= currentLength ? 63 : end & 63;
        int startBit = start & 63;

        if (IsUInt64)
        {
            ulong mask = MakeBlockMask(startBit, effectiveEndBit);
            return new IndexBitSet(BitPattern & ~mask);
        }

        var newBlocks = new ulong[currentLength];
        Array.Copy(Blocks!, newBlocks, currentLength);

        if (startBlock == effectiveEndBlock)
        {
            newBlocks[startBlock] &= ~MakeBlockMask(startBit, effectiveEndBit);
        }
        else
        {
            newBlocks[startBlock] &= ~(ulong.MaxValue << startBit);

            for (int i = startBlock + 1; i < effectiveEndBlock; i++)
                newBlocks[i] = 0UL;

            newBlocks[effectiveEndBlock] &= effectiveEndBit == 63
                ? 0UL
                : ~((1UL << (effectiveEndBit + 1)) - 1UL);
        }

        return FromTrustedArray(newBlocks);
    }

    /// <summary>
    /// Sets all bits in the range [start, start + count - 1].
    /// </summary>
    public IndexBitSet SetBitsInRange(int start, int count)
    {
        ValidateIndexRange(start, count, out int end);

        if (count == 0)
            return this;

        int startBlock = start >> 6;
        int endBlock = end >> 6;
        int startBit = start & 63;
        int endBit = end & 63;

        int currentLength = IsUInt64 ? 1 : Blocks!.Length;
        int newLength = Math.Max(currentLength, endBlock + 1);

        if (newLength == 1)
        {
            ulong current = IsUInt64 ? BitPattern : 0UL;
            return new IndexBitSet(current | MakeBlockMask(startBit, endBit));
        }

        var newBlocks = new ulong[newLength];

        if (IsUInt64)
            newBlocks[0] = BitPattern;
        else
            Array.Copy(Blocks!, newBlocks, currentLength);

        if (startBlock == endBlock)
        {
            newBlocks[startBlock] |= MakeBlockMask(startBit, endBit);
        }
        else
        {
            newBlocks[startBlock] |= ulong.MaxValue << startBit;

            for (int i = startBlock + 1; i < endBlock; i++)
                newBlocks[i] = ulong.MaxValue;

            newBlocks[endBlock] |= endBit == 63
                ? ulong.MaxValue
                : (1UL << (endBit + 1)) - 1UL;
        }

        return new IndexBitSet(newBlocks, true);
    }

    /// <summary>
    /// Toggles all bits in the range [start, start + count - 1].
    /// </summary>
    public IndexBitSet ToggleBitsInRange(int start, int count)
    {
        ValidateIndexRange(start, count, out int end);

        if (count == 0)
            return this;

        int startBlock = start >> 6;
        int endBlock = end >> 6;
        int startBit = start & 63;
        int endBit = end & 63;

        int currentLength = IsUInt64 ? 1 : Blocks!.Length;
        int newLength = Math.Max(currentLength, endBlock + 1);

        if (newLength == 1)
        {
            ulong current = IsUInt64 ? BitPattern : 0UL;
            return new IndexBitSet(current ^ MakeBlockMask(startBit, endBit));
        }

        var newBlocks = new ulong[newLength];

        if (IsUInt64)
            newBlocks[0] = BitPattern;
        else
            Array.Copy(Blocks!, newBlocks, currentLength);

        if (startBlock == endBlock)
        {
            newBlocks[startBlock] ^= MakeBlockMask(startBit, endBit);
        }
        else
        {
            newBlocks[startBlock] ^= ulong.MaxValue << startBit;

            for (int i = startBlock + 1; i < endBlock; i++)
                newBlocks[i] ^= ulong.MaxValue;

            newBlocks[endBlock] ^= endBit == 63
                ? ulong.MaxValue
                : (1UL << (endBit + 1)) - 1UL;
        }

        return FromTrustedArray(newBlocks);
    }

    /// <summary>
    /// Counts set bits inside the range [start, start + count - 1].
    /// </summary>
    public int CountSetBitsInRange(int start, int count)
    {
        ValidateIndexRange(start, count, out int end);

        if (count == 0 || IsEmpty)
            return 0;

        if (end < FirstIndex || start > LastIndex)
            return 0;

        int beforeStart = Rank(start);
        int upToEnd = Rank(end);

        if (IsBitSet(end))
            upToEnd++;

        return upToEnd - beforeStart;
    }

    /// <summary>
    /// Determines whether the range [start, start + count - 1] contains no set bits.
    /// </summary>
    public bool IsRangeEmpty(int start, int count)
    {
        ValidateIndexRange(start, count, out int end);

        if (count == 0)
            return true;

        if (IsEmpty || end < FirstIndex || start > LastIndex)
            return true;

        int next = GetNextSetBit(start);
        return next < 0 || next > end;
    }

    /// <summary>
    /// Determines whether every bit in the range [start, start + count - 1] is set.
    /// </summary>
    public bool IsRangeFull(int start, int count)
    {
        ValidateIndexRange(start, count, out _);

        if (count == 0)
            return true;

        return CountSetBitsInRange(start, count) == count;
    }

    /// <summary>
    /// Alias for SetBitsInRange.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet AddRange(int start, int count) => SetBitsInRange(start, count);

    /// <summary>
    /// Alias for ClearBitsInRange.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet RemoveRange(int start, int count) => ClearBitsInRange(start, count);

    /// <summary>
    /// Alias for KeepBitsInRange.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet KeepRange(int start, int count) => KeepBitsInRange(start, count);

    /// <summary>
    /// Alias for ToggleBitsInRange.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet ToggleRange(int start, int count) => ToggleBitsInRange(start, count);

    #endregion

    #region Bit Search Helpers

    /// <summary>
    /// Returns the first clear bit at or after startIndex.
    /// Returns -1 only if no clear bit exists within the supported int index space.
    /// </summary>
    public int GetNextClearBit(int startIndex)
    {
        if (startIndex < 0)
            startIndex = 0;

        if (IsUInt64)
        {
            if (startIndex >= 64)
                return startIndex;

            ulong mask = ~0UL << startIndex;
            ulong zeroMask = ~BitPattern & mask;

            return zeroMask == 0UL
                ? 64
                : BitOperations.TrailingZeroCount(zeroMask);
        }
        else
        {
            var blocks = Blocks!;
            int blockIdx = startIndex >> 6;

            if (blockIdx >= blocks.Length)
                return startIndex;

            int bitIdx = startIndex & 63;
            ulong zeroMask = ~blocks[blockIdx] & (~0UL << bitIdx);

            if (zeroMask != 0UL)
                return (blockIdx << 6) + BitOperations.TrailingZeroCount(zeroMask);

            for (int i = blockIdx + 1; i < blocks.Length; i++)
            {
                if (blocks[i] != ulong.MaxValue)
                    return (i << 6) + BitOperations.TrailingZeroCount(~blocks[i]);
            }

            long next = (long)blocks.Length << 6;
            return next <= int.MaxValue ? (int)next : -1;
        }
    }

    /// <summary>
    /// Returns the last set bit at or before startIndex, or -1 if none exists.
    /// </summary>
    public int GetPreviousSetBit(int startIndex)
    {
        if (startIndex < 0 || IsEmpty)
            return -1;

        if (startIndex >= LastIndex)
            return LastIndex;

        if (IsUInt64)
        {
            ulong mask = startIndex == 63
                ? ulong.MaxValue
                : (1UL << (startIndex + 1)) - 1UL;

            ulong masked = BitPattern & mask;

            return masked == 0UL
                ? -1
                : 63 - BitOperations.LeadingZeroCount(masked);
        }
        else
        {
            var blocks = Blocks!;
            int blockIdx = startIndex >> 6;

            if (blockIdx >= blocks.Length)
                return LastIndex;

            int bitIdx = startIndex & 63;

            ulong mask = bitIdx == 63
                ? ulong.MaxValue
                : (1UL << (bitIdx + 1)) - 1UL;

            ulong masked = blocks[blockIdx] & mask;

            if (masked != 0UL)
                return (blockIdx << 6) + 63 - BitOperations.LeadingZeroCount(masked);

            for (int i = blockIdx - 1; i >= 0; i--)
            {
                if (blocks[i] != 0UL)
                    return (i << 6) + 63 - BitOperations.LeadingZeroCount(blocks[i]);
            }

            return -1;
        }
    }

    /// <summary>
    /// Returns the last clear bit at or before startIndex, or -1 if all bits
    /// in [0, startIndex] are set.
    /// </summary>
    public int GetPreviousClearBit(int startIndex)
    {
        if (startIndex < 0)
            return -1;

        if (IsUInt64)
        {
            if (startIndex >= 64)
                return startIndex;

            ulong mask = startIndex == 63
                ? ulong.MaxValue
                : (1UL << (startIndex + 1)) - 1UL;

            ulong zeroMask = ~BitPattern & mask;

            return zeroMask == 0UL
                ? -1
                : 63 - BitOperations.LeadingZeroCount(zeroMask);
        }
        else
        {
            var blocks = Blocks!;
            int blockIdx = startIndex >> 6;

            if (blockIdx >= blocks.Length)
                return startIndex;

            int bitIdx = startIndex & 63;

            ulong mask = bitIdx == 63
                ? ulong.MaxValue
                : (1UL << (bitIdx + 1)) - 1UL;

            ulong zeroMask = ~blocks[blockIdx] & mask;

            if (zeroMask != 0UL)
                return (blockIdx << 6) + 63 - BitOperations.LeadingZeroCount(zeroMask);

            for (int i = blockIdx - 1; i >= 0; i--)
            {
                if (blocks[i] != ulong.MaxValue)
                {
                    ulong zeros = ~blocks[i];
                    return (i << 6) + 63 - BitOperations.LeadingZeroCount(zeros);
                }
            }

            return -1;
        }
    }

    /// <summary>
    /// Tries to get the first set bit at or after startIndex.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetNextSetBit(int startIndex, out int index)
    {
        index = GetNextSetBit(startIndex);
        return index >= 0;
    }

    /// <summary>
    /// Tries to get the first clear bit at or after startIndex.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetNextClearBit(int startIndex, out int index)
    {
        index = GetNextClearBit(startIndex);
        return index >= 0;
    }

    /// <summary>
    /// Tries to get the last set bit at or before startIndex.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetPreviousSetBit(int startIndex, out int index)
    {
        index = GetPreviousSetBit(startIndex);
        return index >= 0;
    }

    /// <summary>
    /// Tries to get the last clear bit at or before startIndex.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetPreviousClearBit(int startIndex, out int index)
    {
        index = GetPreviousClearBit(startIndex);
        return index >= 0;
    }

    /// <summary>
    /// Tries to get the first index in the set.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetFirstIndex(out int index)
    {
        if (IsEmpty)
        {
            index = 0;
            return false;
        }

        index = FirstIndex;
        return true;
    }

    /// <summary>
    /// Tries to get the last index in the set.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetLastIndex(out int index)
    {
        if (IsEmpty)
        {
            index = 0;
            return false;
        }

        index = LastIndex;
        return true;
    }

    /// <summary>
    /// Tries to get the index at an ordinal position within the sorted set.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetIndexAt(int ordinal, out int index)
    {
        int count = Count;

        if (ordinal < 0 || ordinal >= count)
        {
            index = 0;
            return false;
        }

        index = this[ordinal];
        return true;
    }

    /// <summary>
    /// Tries to get the ordinal position of an index within the sorted set.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetPosition(int index, out int position)
    {
        int result = TryGetIndexPosition(index);
        position = result;
        return result >= 0;
    }

    #endregion

    #region Single-Bit Convenience

    /// <summary>
    /// Sets or clears a bit depending on the given value.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IndexBitSet SetBit(int index, bool value)
    {
        if (index < 0)
            throw new ArgumentOutOfRangeException(nameof(index), "Index cannot be negative.");

        return value ? TryInsert(index) : TryRemove(index);
    }

    #endregion

    #region Rotation Helpers

    /// <summary>
    /// Rotates bits left within a finite bit universe [0, bitLength - 1].
    /// Bits outside the universe are discarded.
    /// </summary>
    public IndexBitSet RotateLeft(int offset, int bitLength)
    {
        if (bitLength < 0)
            throw new ArgumentOutOfRangeException(nameof(bitLength), "Bit length cannot be negative.");

        if (bitLength == 0 || IsEmpty)
            return Zero;

        int normalized = NormalizeRotationOffset(offset, bitLength);

        if (normalized == 0)
            return ClearBitsAbove(bitLength - 1);

        IndexBitSet masked = ClearBitsAbove(bitLength - 1);

        if (masked.IsEmpty)
            return Zero;

        IndexBitSet left = masked.ShiftLeft(normalized);
        IndexBitSet right = masked.ShiftRight(bitLength - normalized);

        return left.BitwiseOr(right).ClearBitsAbove(bitLength - 1);
    }

    /// <summary>
    /// Rotates bits right within a finite bit universe [0, bitLength - 1].
    /// Bits outside the universe are discarded.
    /// </summary>
    public IndexBitSet RotateRight(int offset, int bitLength)
    {
        if (bitLength < 0)
            throw new ArgumentOutOfRangeException(nameof(bitLength), "Bit length cannot be negative.");

        if (bitLength == 0 || IsEmpty)
            return Zero;

        int normalized = NormalizeRotationOffset(offset, bitLength);

        if (normalized == 0)
            return ClearBitsAbove(bitLength - 1);

        return RotateLeft(bitLength - normalized, bitLength);
    }

    #endregion

    #region Density / Statistics

    /// <summary>
    /// Returns the density of set bits inside the finite universe [0, universeLength).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Density(int universeLength)
    {
        if (universeLength < 0)
            throw new ArgumentOutOfRangeException(nameof(universeLength), "Universe length cannot be negative.");

        if (universeLength == 0)
            return 0.0;

        return (double)Rank(universeLength) / universeLength;
    }

    #endregion

    #region Ordinal Slicing Helpers

    /// <summary>
    /// Takes the first count indices by ordinal position.
    /// </summary>
    public IndexBitSet Take(int count)
    {
        if (count < 0)
            throw new ArgumentOutOfRangeException(nameof(count), "Count cannot be negative.");

        if (count == 0)
            return Zero;

        int total = Count;

        if (count >= total)
            return this;

        int lastKept = this[count - 1];
        return ClearBitsAbove(lastKept);
    }

    /// <summary>
    /// Skips the first count indices by ordinal position.
    /// </summary>
    public IndexBitSet Skip(int count)
    {
        if (count < 0)
            throw new ArgumentOutOfRangeException(nameof(count), "Count cannot be negative.");

        if (count == 0)
            return this;

        int total = Count;

        if (count >= total)
            return Zero;

        int lastSkipped = this[count - 1];

        if (lastSkipped == int.MaxValue)
            return Zero;

        return ClearBitsBelow(lastSkipped + 1);
    }

    #endregion

    #region Zero-Run Enumeration

    /// <summary>
    /// Enumerates contiguous zero-bit ranges inside the finite universe
    /// [0, universeLength).
    /// </summary>
    public IEnumerable<(int Start, int Length)> GetZeroRanges(int universeLength)
    {
        if (universeLength < 0)
            throw new ArgumentOutOfRangeException(nameof(universeLength), "Universe length cannot be negative.");

        if (universeLength == 0)
            yield break;

        int position = 0;
        int nextSet = GetNextSetBit(0);

        while (position < universeLength)
        {
            if (nextSet < 0 || nextSet >= universeLength)
            {
                yield return (position, universeLength - position);
                yield break;
            }

            if (nextSet > position)
            {
                yield return (position, nextSet - position);
            }

            int nextZero = GetNextClearBit(nextSet);

            if (nextZero < 0 || nextZero >= universeLength)
                yield break;

            position = nextZero;
            nextSet = GetNextSetBit(position);
        }
    }

    #endregion

    #region Mask Compress / Deposit Operations

    /// <summary>
    /// Compresses selected bits from this set into consecutive low bits.
    /// This is the software equivalent of a PEXT operation.
    ///
    /// For each set bit in the mask, in increasing order, the corresponding
    /// bit from this set is copied into output bit 0, 1, 2, ...
    /// </summary>
    public IndexBitSet CompressByMask(IndexBitSet mask)
    {
        if (mask.IsEmpty || IsEmpty)
            return Zero;

        int outputLength = mask.Count;

        if (outputLength <= 64)
        {
            ulong result = 0UL;
            int outBit = 0;

            if (mask.IsUInt64)
            {
                ulong sourceLow = IsUInt64 ? BitPattern : Blocks![0];
                ulong m = mask.BitPattern;

                while (m != 0UL)
                {
                    ulong lsb = m & (~m + 1UL);

                    if ((sourceLow & lsb) != 0UL)
                        result |= 1UL << outBit;

                    m &= m - 1UL;
                    outBit++;
                }
            }
            else
            {
                var maskBlocks = mask.Blocks!;

                for (int blockIndex = 0; blockIndex < maskBlocks.Length; blockIndex++)
                {
                    ulong m = maskBlocks[blockIndex];

                    if (m == 0UL)
                        continue;

                    int offset = blockIndex << 6;

                    while (m != 0UL)
                    {
                        int bit = BitOperations.TrailingZeroCount(m);

                        if (IsBitSet(offset + bit))
                            result |= 1UL << outBit;

                        m &= m - 1UL;
                        outBit++;
                    }
                }
            }

            return new IndexBitSet(result);
        }

        ulong[] resultBlocks = [];
        int outPosition = 0;

        var blocksMask = mask.Blocks!;

        for (int blockIndex = 0; blockIndex < blocksMask.Length; blockIndex++)
        {
            ulong m = blocksMask[blockIndex];

            if (m == 0UL)
                continue;

            int offset = blockIndex << 6;

            while (m != 0UL)
            {
                int bit = BitOperations.TrailingZeroCount(m);

                if (IsBitSet(offset + bit))
                {
                    int resultBlock = outPosition >> 6;

                    EnsureBlockCapacity(ref resultBlocks, resultBlock);

                    resultBlocks[resultBlock] |= 1UL << (outPosition & 63);
                }

                m &= m - 1UL;
                outPosition++;
            }
        }

        return FromTrustedArray(resultBlocks);
    }

    /// <summary>
    /// Deposits consecutive low bits from this set into the positions selected by the mask.
    /// This is the software equivalent of a PDEP operation.
    ///
    /// Bit 0 of this set is written to the first mask bit,
    /// bit 1 to the second mask bit, and so on.
    /// </summary>
    public IndexBitSet DepositByMask(IndexBitSet mask)
    {
        if (mask.IsEmpty || IsEmpty)
            return Zero;

        int maskCount = mask.Count;
        int maxInputBit = Math.Min(maskCount - 1, LastIndex);

        if (maxInputBit < 0)
            return Zero;

        ulong[] resultBlocks = [];
        int inBit = 0;

        if (mask.IsUInt64)
        {
            ulong m = mask.BitPattern;

            while (m != 0UL && inBit <= maxInputBit)
            {
                int outIndex = BitOperations.TrailingZeroCount(m);

                if (IsBitSet(inBit))
                {
                    int resultBlock = outIndex >> 6;

                    EnsureBlockCapacity(ref resultBlocks, resultBlock);

                    resultBlocks[resultBlock] |= 1UL << (outIndex & 63);
                }

                m &= m - 1UL;
                inBit++;
            }
        }
        else
        {
            var maskBlocks = mask.Blocks!;

            for (int blockIndex = 0;
                 blockIndex < maskBlocks.Length && inBit <= maxInputBit;
                 blockIndex++)
            {
                ulong m = maskBlocks[blockIndex];

                if (m == 0UL)
                    continue;

                int offset = blockIndex << 6;

                while (m != 0UL && inBit <= maxInputBit)
                {
                    int bit = BitOperations.TrailingZeroCount(m);
                    int outIndex = offset + bit;

                    if (IsBitSet(inBit))
                    {
                        int resultBlock = outIndex >> 6;

                        EnsureBlockCapacity(ref resultBlocks, resultBlock);

                        resultBlocks[resultBlock] |= 1UL << (outIndex & 63);
                    }

                    m &= m - 1UL;
                    inBit++;
                }
            }
        }

        return FromTrustedArray(resultBlocks);
    }

    #endregion

    #region LINQ-like Helpers

    /// <summary>
    /// Determines whether any index in the set satisfies the predicate.
    /// </summary>
    public bool Any(Func<int, bool> predicate)
    {
        if (predicate is null)
            throw new ArgumentNullException(nameof(predicate));

        if (IsEmpty)
            return false;

        if (IsUInt64)
        {
            ulong pattern = BitPattern;

            while (pattern != 0UL)
            {
                int index = BitOperations.TrailingZeroCount(pattern);

                if (predicate(index))
                    return true;

                pattern &= pattern - 1UL;
            }

            return false;
        }

        var blocks = Blocks!;

        for (int blockIndex = 0; blockIndex < blocks.Length; blockIndex++)
        {
            ulong pattern = blocks[blockIndex];

            if (pattern == 0UL)
                continue;

            int offset = blockIndex << 6;

            while (pattern != 0UL)
            {
                int index = offset + BitOperations.TrailingZeroCount(pattern);

                if (predicate(index))
                    return true;

                pattern &= pattern - 1UL;
            }
        }

        return false;
    }

    /// <summary>
    /// Determines whether all indices in the set satisfy the predicate.
    /// Empty sets return true.
    /// </summary>
    public bool All(Func<int, bool> predicate)
    {
        if (predicate is null)
            throw new ArgumentNullException(nameof(predicate));

        if (IsEmpty)
            return true;

        if (IsUInt64)
        {
            ulong pattern = BitPattern;

            while (pattern != 0UL)
            {
                int index = BitOperations.TrailingZeroCount(pattern);

                if (!predicate(index))
                    return false;

                pattern &= pattern - 1UL;
            }

            return true;
        }

        var blocks = Blocks!;

        for (int blockIndex = 0; blockIndex < blocks.Length; blockIndex++)
        {
            ulong pattern = blocks[blockIndex];

            if (pattern == 0UL)
                continue;

            int offset = blockIndex << 6;

            while (pattern != 0UL)
            {
                int index = offset + BitOperations.TrailingZeroCount(pattern);

                if (!predicate(index))
                    return false;

                pattern &= pattern - 1UL;
            }
        }

        return true;
    }

    /// <summary>
    /// Invokes an action for every index in the set, in increasing order.
    /// </summary>
    public void ForEach(Action<int> action)
    {
        if (action is null)
            throw new ArgumentNullException(nameof(action));

        if (IsEmpty)
            return;

        if (IsUInt64)
        {
            ulong pattern = BitPattern;

            while (pattern != 0UL)
            {
                action(BitOperations.TrailingZeroCount(pattern));
                pattern &= pattern - 1UL;
            }

            return;
        }

        var blocks = Blocks!;

        for (int blockIndex = 0; blockIndex < blocks.Length; blockIndex++)
        {
            ulong pattern = blocks[blockIndex];

            if (pattern == 0UL)
                continue;

            int offset = blockIndex << 6;

            while (pattern != 0UL)
            {
                action(offset + BitOperations.TrailingZeroCount(pattern));
                pattern &= pattern - 1UL;
            }
        }
    }

    /// <summary>
    /// Returns a new set containing only the indices that satisfy the predicate.
    /// </summary>
    public IndexBitSet Where(Func<int, bool> predicate)
    {
        if (predicate is null)
            throw new ArgumentNullException(nameof(predicate));

        if (IsEmpty)
            return Zero;

        if (IsUInt64)
        {
            ulong result = 0UL;
            ulong pattern = BitPattern;

            while (pattern != 0UL)
            {
                int index = BitOperations.TrailingZeroCount(pattern);

                if (predicate(index))
                    result |= 1UL << index;

                pattern &= pattern - 1UL;
            }

            return new IndexBitSet(result);
        }

        var blocks = Blocks!;
        var newBlocks = new ulong[blocks.Length];

        for (int blockIndex = 0; blockIndex < blocks.Length; blockIndex++)
        {
            ulong pattern = blocks[blockIndex];

            if (pattern == 0UL)
                continue;

            int offset = blockIndex << 6;

            while (pattern != 0UL)
            {
                int bit = BitOperations.TrailingZeroCount(pattern);
                int index = offset + bit;

                if (predicate(index))
                    newBlocks[blockIndex] |= 1UL << bit;

                pattern &= pattern - 1UL;
            }
        }

        return FromTrustedArray(newBlocks);
    }

    /// <summary>
    /// Projects each index to a new non-negative index.
    /// Duplicate projected indices are collapsed.
    /// </summary>
    public IndexBitSet Select(Func<int, int> selector)
    {
        if (selector is null)
            throw new ArgumentNullException(nameof(selector));

        if (IsEmpty)
            return Zero;

        ulong[] newBlocks = [];

        if (IsUInt64)
        {
            ulong pattern = BitPattern;

            while (pattern != 0UL)
            {
                int index = BitOperations.TrailingZeroCount(pattern);
                int newIndex = selector(index);

                if (newIndex < 0)
                    throw new InvalidOperationException("Projected indices cannot be negative.");

                int blockIndex = newIndex >> 6;

                EnsureBlockCapacity(ref newBlocks, blockIndex);

                newBlocks[blockIndex] |= 1UL << (newIndex & 63);

                pattern &= pattern - 1UL;
            }

            return FromTrustedArray(newBlocks);
        }

        var blocks = Blocks!;

        for (int blockIndex = 0; blockIndex < blocks.Length; blockIndex++)
        {
            ulong pattern = blocks[blockIndex];

            if (pattern == 0UL)
                continue;

            int offset = blockIndex << 6;

            while (pattern != 0UL)
            {
                int bit = BitOperations.TrailingZeroCount(pattern);
                int index = offset + bit;
                int newIndex = selector(index);

                if (newIndex < 0)
                    throw new InvalidOperationException("Projected indices cannot be negative.");

                int newBlockIndex = newIndex >> 6;

                EnsureBlockCapacity(ref newBlocks, newBlockIndex);

                newBlocks[newBlockIndex] |= 1UL << (newIndex & 63);

                pattern &= pattern - 1UL;
            }
        }

        return FromTrustedArray(newBlocks);
    }

    #endregion
    
    // /// <inheritdoc />
    // public override bool Equals(object? obj) => obj is IndexBitSet other && Equals(other);

    /// <inheritdoc />
    public bool Equals(IndexBitSet other)
    {
        if (IsUInt64 && other.IsUInt64) return BitPattern == other.BitPattern;
        if (IsUInt64 != other.IsUInt64) return false;
                
        int len = Blocks!.Length;
        if (len != other.Blocks!.Length) return false;
        for (int i = 0; i < len; i++)
        {
            if (Blocks[i] != other.Blocks[i]) return false;
        }
        return true;
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        if (IsEmpty) return 0;
        if (IsUInt64) return BitPattern.GetHashCode();
                
        unchecked
        {
            int hash = 17;
            for (int i = 0; i < Blocks!.Length; i++) 
                hash = hash * 31 + Blocks[i].GetHashCode();
            return hash;
        }
    }

    /// <inheritdoc />
    public int CompareTo(IndexBitSet other)
    {
        if (IsUInt64 && other.IsUInt64) return BitPattern.CompareTo(other.BitPattern);
        if (IsUInt64) return -1;
        if (other.IsUInt64) return 1;

        int n1 = Blocks!.Length;
        int n2 = other.Blocks!.Length;
                
        if (n1 > n2) return 1;
        if (n1 < n2) return -1;

        for (int i = n1 - 1; i >= 0; i--)
        {
            if (Blocks[i] > other.Blocks[i]) return 1;
            if (Blocks[i] < other.Blocks[i]) return -1;
        }
        return 0;
    }
    
    public IEnumerator<int> GetEnumerator()
    {
        return GetIndices().GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    /// <summary>
    /// Returns a mathematical set representation of the indices (e.g., "{0, 2, 5}").
    /// </summary>
    /// <returns>A string representation of the set.</returns>
    public override string ToString()
    {
        return IsEmpty ? "<>" : $"<{string.Join(", ", GetIndices())}>";
    }

    /// <summary>
    /// Returns the binary string representation of the underlying bits (little-endian: lowest index is rightmost bit).
    /// </summary>
    public string ToBinaryString()
    {
        if (IsEmpty) return "0";

        if (IsUInt64)
        {
            int highestBit = LastIndex;
            return Convert.ToString((long)BitPattern, 2).PadLeft(highestBit + 1, '0');
        }

        var sb = new System.Text.StringBuilder(Blocks!.Length * 64);
        for (int i = Blocks.Length - 1; i >= 0; i--)
        {
            string blockBin = Convert.ToString((long)Blocks[i], 2);
            if (i == Blocks.Length - 1)
            {
                sb.Append(blockBin);
            }
            else
            {
                sb.Append(blockBin.PadLeft(64, '0'));
            }
        }
        return sb.ToString();
    }
}