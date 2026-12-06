using System.Collections;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Meshes.PointsPath.Space3D;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Sequences.Periodic1D;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Meshes.PointsMesh.Space3D;

public class PlanarPointsMesh3D(
    IPeriodicSequence1D<double> parameters1,
    IPeriodicSequence1D<double> parameters2,
    LinFloat64Vector3D origin,
    LinFloat64Vector3D direction1,
    LinFloat64Vector3D direction2)
    : IPointsMesh3D
{
    public LinFloat64Vector3D Origin { get; set; } = origin;

    public LinFloat64Vector3D Direction1 { get; set; } = direction1;

    public LinFloat64Vector3D Direction2 { get; set; } = direction2;

    public IPeriodicSequence1D<double> Parameters1 { get; } = parameters1;

    public IPeriodicSequence1D<double> Parameters2 { get; } = parameters2;

    public int Count 
        => Parameters1.Count * Parameters2.Count;

    public int Count1 
        => Parameters1.Count;

    public int Count2 
        => Parameters2.Count;

    public LinFloat64Vector3D this[int index]
    {
        get
        {
            index = index.Mod(Count);
            var index1 = index % Count1;
            var index2 = (index - index1) / Count1;

            return this[index1, index2];
        }
    }

    public LinFloat64Vector3D this[int index1, int index2]
    {
        get
        {
            var t1 = Parameters1[index1];
            var t2 = Parameters2[index2];

            return LinFloat64Vector3D.Create(Origin.X + t1 * Direction1.X + t2 * Direction2.X,
                Origin.Y + t1 * Direction1.Y + t2 * Direction2.Y,
                Origin.Z + t1 * Direction1.Z + t2 * Direction2.Z);
        }
    }

    public bool IsBasic 
        => true;

    public bool IsOperator 
        => false;


    public PlanarPointsMesh3D(IPeriodicSequence1D<double> parameters1, IPeriodicSequence1D<double> parameters2) : this(parameters1, parameters2, LinFloat64Vector3D.Create(0, 0, 0), LinFloat64Vector3D.Create(1, 0, 0), LinFloat64Vector3D.Create(0, 1, 0))
    {
    }


    public PSeqSlice1D<LinFloat64Vector3D> GetSliceAt(int dimension, int index)
    {
        return new PointsMeshSlicePointsPath3D(this, dimension, index);
    }

    public PointsMeshSlicePointsPath3D GetSlicePathAt(int dimension, int index)
    {
        return new PointsMeshSlicePointsPath3D(this, dimension, index);
    }

    public IEnumerator<LinFloat64Vector3D> GetEnumerator()
    {
        for (var i2 = 0; i2 < Count2; i2++)
        for (var i1 = 0; i1 < Count1; i1++)
            yield return this[i1, i2];
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public bool IsValid()
    {
        throw new NotImplementedException();
    }
}