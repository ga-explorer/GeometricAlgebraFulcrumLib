namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search.Problems;

/// <summary>
/// An immutable bit string, the state type of subset selection problems
/// </summary>
public sealed class McOptBitVector : IEquatable<McOptBitVector>
{
    private readonly bool[] _bits;


    public int Length
        => _bits.Length;

    public bool this[int index]
        => _bits[index];

    public int OnesCount
        => _bits.Count(b => b);

    /// <summary>
    /// Text of the bits, e.g. "0110"
    /// </summary>
    public string Key { get; }


    public McOptBitVector(int length)
        : this(new bool[length])
    {
    }

    public McOptBitVector(bool[] bits)
    {
        _bits = bits;
        Key = new string(bits.Select(b => b ? '1' : '0').ToArray());
    }


    public IEnumerable<int> OnesIndices
        => Enumerable.Range(0, _bits.Length).Where(i => _bits[i]);

    public McOptBitVector FlipBits(IEnumerable<int> indices)
    {
        var bits = (bool[])_bits.Clone();

        foreach (var index in indices)
            bits[index] = !bits[index];

        return new McOptBitVector(bits);
    }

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

    public static McOptBitVector UniformCrossover(McOptBitVector a, McOptBitVector b, Random random)
    {
        if (a.Length != b.Length)
            throw new ArgumentException("Bit vectors must have the same length");

        return new McOptBitVector(
            Enumerable.Range(0, a.Length).Select(i => random.Next(2) == 0 ? a[i] : b[i]).ToArray()
        );
    }

    public bool Equals(McOptBitVector? other)
        => other is not null && Key == other.Key;

    public override bool Equals(object? obj)
        => obj is McOptBitVector other && Equals(other);

    public override int GetHashCode()
        => Key.GetHashCode();

    public override string ToString()
        => Key;
}
