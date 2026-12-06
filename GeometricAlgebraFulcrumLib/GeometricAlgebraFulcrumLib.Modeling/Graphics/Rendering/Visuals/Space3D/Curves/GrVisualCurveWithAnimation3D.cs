using System.Diagnostics;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Meshes.PointsPath;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Animations;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Styles;
using GeometricAlgebraFulcrumLib.Modeling.Signals;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Curves;

public abstract class GrVisualCurveWithAnimation3D(
    string name,
    GrVisualCurveStyle3D style,
    Float64SamplingSpecs samplingSpecs)
    :
        GrVisualElementWithAnimation3D(name, samplingSpecs)
{
    public sealed record KeyPointsPathRecord(
        int FrameIndex, 
        double Time,
        double Visibility,
        IPointsPath3D PointsPath
    ) : GrVisualAnimatedGeometryKeyFrameRecord(
        FrameIndex,
        Time,
        Visibility
    );


    public GrVisualCurveStyle3D Style { get; } = style;

    public abstract int PathPointCount { get; }

    public abstract double Length { get; }


    public abstract IPointsPath3D GetPositionsPath();

    public abstract IPointsPath3D GetPositionsPath(double time);

    
    public IEnumerable<KeyPointsPathRecord> GetKeyPointsPathRecords()
    {
        Debug.Assert(IsValid());

        foreach (var frameIndex in GetValidFrameIndexSet())
        {
            var time = frameIndex / SamplingSpecs.SamplingRate;
                
            yield return new KeyPointsPathRecord(
                frameIndex, 
                time, 
                GetVisibility(time),
                GetPositionsPath(time)
            );
        }
    }
}