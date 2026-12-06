namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations;

/// <summary>A blade as its Plücker coordinates over the k-subsets of {0, …, n−1} (order of SubspaceReference.Masks).</summary>
internal readonly record struct ReferenceBlade(int Grade, double[] Coordinates)
{
    public static ReferenceBlade Zero { get; } = new(0, [0.0]);

    public double Norm => ReferenceSubspace.Norm(Coordinates);

    public ReferenceBlade Scale(double factor)
    {
        var c = new double[Coordinates.Length];
        for (var i = 0; i < c.Length; i++) c[i] = factor * Coordinates[i];
        return new ReferenceBlade(Grade, c);
    }

    public ReferenceBlade Add(ReferenceBlade other, double otherFactor = 1.0)
    {
        if (other.Grade != Grade || other.Coordinates.Length != Coordinates.Length)
            throw new ArgumentException("Blades of different grades cannot be added coordinate-wise.", nameof(other));

        var c = new double[Coordinates.Length];
        for (var i = 0; i < c.Length; i++) c[i] = Coordinates[i] + otherFactor * other.Coordinates[i];
        return new ReferenceBlade(Grade, c);
    }
}