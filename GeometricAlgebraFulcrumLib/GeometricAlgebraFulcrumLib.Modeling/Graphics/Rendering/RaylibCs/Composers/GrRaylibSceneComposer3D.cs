using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Scene;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Basic;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Curves;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Grids;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Images;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Surfaces;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using SixLabors.ImageSharp;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Composers;

public class GrRaylibSceneComposer3D :
    GrVisualSceneComposer3D<RaylibScene3D>
{

    public override RaylibScene3D SceneObject { get; }
    
    
    public override void AddMaterial(IGrVisualElementMaterial3D material)
    {
        throw new NotImplementedException();
    }

    public override IGrVisualElementMaterial3D AddOrGetColorMaterial(Color color)
    {
        throw new NotImplementedException();
    }

    public override GrVisualImage3D AddImage(GrVisualImage3D visualElement)
    {
        throw new NotImplementedException();
    }

    public override GrVisualSquareGrid3D AddSquareGrid(GrVisualSquareGrid3D visualElement)
    {
        throw new NotImplementedException();
    }

    public override void AddGrid(string name, ITriplet<double> center, LinFloat64Quaternion orientation, int unitCount, double unitSize = 1,
        double opacity = 1)
    {
        throw new NotImplementedException();
    }

    public override void AddAxes(string name, ITriplet<double> origin, LinFloat64Quaternion orientation, double scalingFactor = 1,
        double opacity = 1)
    {
        throw new NotImplementedException();
    }

    public override IGrVisualImage3D AddImage(IGrVisualImage3D visualElement)
    {
        throw new NotImplementedException();
    }

    public override GrVisualPoint3D AddPoint(GrVisualPoint3D visualElement)
    {
        throw new NotImplementedException();
    }

    public override GrVisualArrowHead3D AddArrowHead(GrVisualArrowHead3D visualElement)
    {
        throw new NotImplementedException();
    }

    public override GrVisualCircleCurve3D AddCircleCurve(GrVisualCircleCurve3D visualElement)
    {
        throw new NotImplementedException();
    }

    public override GrVisualParametricCurve3D AddParametricCurve(GrVisualParametricCurve3D visualElement)
    {
        throw new NotImplementedException();
    }

    public override GrVisualCurveWithAnimation3D AddCurve(GrVisualCurveWithAnimation3D visualElement)
    {
        throw new NotImplementedException();
    }

    public override GrVisualRightAngle3D AddRightAngle(GrVisualRightAngle3D visualElement)
    {
        throw new NotImplementedException();
    }

    public override GrVisualTriangleSurface3D AddTriangleSurface(GrVisualTriangleSurface3D visualElement)
    {
        throw new NotImplementedException();
    }

    public override GrVisualParallelogramSurface3D AddParallelogramSurface(GrVisualParallelogramSurface3D visualElement)
    {
        throw new NotImplementedException();
    }

    public override GrVisualParallelepipedSurface3D AddParallelepipedSurface(GrVisualParallelepipedSurface3D visualElement)
    {
        throw new NotImplementedException();
    }

    public override GrVisualSphereSurface3D AddSphere(GrVisualSphereSurface3D visualElement)
    {
        throw new NotImplementedException();
    }

    public override GrVisualCircleSurface3D AddDisc(GrVisualCircleSurface3D visualElement)
    {
        throw new NotImplementedException();
    }

    public override GrVisualCircleArcSurface3D AddDiscSector(GrVisualCircleArcSurface3D visualElement)
    {
        throw new NotImplementedException();
    }

    public override GrVisualCircleRingSurface3D AddRing(GrVisualCircleRingSurface3D visualElement)
    {
        throw new NotImplementedException();
    }
}