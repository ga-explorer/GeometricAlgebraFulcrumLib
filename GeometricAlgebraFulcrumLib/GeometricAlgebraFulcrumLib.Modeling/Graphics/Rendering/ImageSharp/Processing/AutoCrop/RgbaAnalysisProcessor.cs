using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ImageSharp.Processing.AutoCrop.Analyzers;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ImageSharp.Processing.AutoCrop.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ImageSharp.Processing.AutoCrop;

public sealed class RgbaAnalysisProcessor(Configuration configuration, IAutoCropSettings settings, Image<Rgba32> source)
    : AnalysisProcessor<Rgba32>(configuration, settings, source)
{
    private readonly IWeightAnalyzer<Rgba32> _weightAnalyzer = new RgbaWeightAnalyzer();
    private readonly ICropAnalyzer<Rgba32> _cropAnalyzer = new RgbaThresholdAnalyzer();

    public override ICropAnalysis GetCropAnalysis()
    {
        return _cropAnalyzer.GetAnalysis(Source, Settings.ColorThreshold, Settings.BucketThreshold);
    }

    public override IWeightAnalysis GetWeightAnalysis(ICropAnalysis cropAnalysis)
    {
        return _weightAnalyzer.GetAnalysis(Source, cropAnalysis.Background);
    }
}