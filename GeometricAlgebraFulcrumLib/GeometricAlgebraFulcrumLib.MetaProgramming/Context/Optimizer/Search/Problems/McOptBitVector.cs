namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search.Problems;

/// <summary>
/// An immutable bit string, the state type of subset selection problems
/// </summary>
public sealed class McOptBitVector : IEquatable<McOptBitVector>
{
    private readonly bool[] _bits;


    /// <summary>
    /// Number of bits
    /// </summary>
    public int Length
        => _bits.Length;

    /// <summary>
    /// The bit at <paramref name="index"/>
    /// </summary>
    public bool this[int index]
        => _bits[index];

    /// <summary>
    /// Number of set bits
    /// </summary>
    public int OnesCount
        => _bits.Count(b => b);

    /// <summary>
    /// Text of the bits, e.g. "0110"
    /// </summary>
    public string Key { get; }


    /// <summary>
    /// A bit vector of the given length with all bits cleared
    /// </summary>
    public McOptBitVector(int length)
        : this(new bool[length])
    {
    }

    /// <summary>
    /// A bit vector over <paramref name="bits"/> (the array is not copied; do not modify it afterwards)
    /// </summary>
    public McOptBitVector(bool[] bits)
    {
        _bits = bits;
        Key = new string(bits.Select(b => b ? '1' : '0').ToArray());
    }


    /// <summary>
    /// Indices of the set bits, ascending
    /// </summary>
    public IEnumerable<int> OnesIndices
        => Enumerable.Range(0, _bits.Length).Where(i => _bits[i]);

    /// <summary>
    /// A copy with the given bits flipped
    /// </summary>
    public McOptBitVector FlipBits(IEnumerable<int> indices)
    {
        var bits = (bool[])_bits.Clone();

        foreach (var index in indices)
            bits[index] = !bits[index];

        return new McOptBitVector(bits);
    }

    /// <summary>
    /// A random bit vector; each bit is set with probability <paramref name="onesProbability"/>
    /// </summary>
    public static McOptBitVector Random(int length, double onesProbability, Random random)
    {
        return new McOptBitVector(
            Enumerable.Range(0, length).Select(_ => random.NextDouble() < onesProbability).ToArray()
        );
    }

    /// <summary>
    /// Flip each bit with the given probability, flipping at least one bit
    /// </summary>
    public McOptBitVector Mutate(Random random, double flipProbability)
    {
        if (_bits.Length == 0) return this;

        var indices = Enumerable.Range(0, _bits.Length)
            .Where(_ => random.NextDouble() < flipProbability)
            .ToList();

        if (indices.Count == 0)
            indices.Add(random.Next(_bits.Length));

        return FlipBits(indices);
    }

    /// <summary>
    /// Each bit is taken from <paramref name="a"/> or <paramref name="b"/> with equal probability
    /// </summary>
    public static McOptBitVector UniformCrossover(McOptBitVector a, McOptBitVector b, Random random)
    {
        if (a.Length != b.Length)
            throw new ArgumentException("Bit vectors must have the same length");

        return new McOptBitVector(
            Enumerable.Range(0, a.Length).Select(i => random.Next(2) == 0 ? a[i] : b[i]).ToArray()
        );
    }

    /// <inheritdoc />
    public bool Equals(McOptBitVector? other)
        => other is not null && Key == other.Key;

    /// <inheritdoc />
    public override bool Equals(object? obj)
        => obj is McOptBitVector other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode()
        => Key.GetHashCode();

    /// <summary>
    /// The bits as text, e.g. "0110"
    /// </summary>
    public override string ToString()
        => Key;
}
