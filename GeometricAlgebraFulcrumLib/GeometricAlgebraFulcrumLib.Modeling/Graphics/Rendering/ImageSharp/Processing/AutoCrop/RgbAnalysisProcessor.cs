using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ImageSharp.Processing.AutoCrop.Analyzers;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ImageSharp.Processing.AutoCrop.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ImageSharp.Processing.AutoCrop;

public sealed class RgbAnalysisProcessor(Configuration configuration, IAutoCropSettings settings, Image<Rgb24> source)
    : AnalysisProcessor<Rgb24>(configuration, settings, source)
{
    private readonly IWeightAnalyzer<Rgb24> _weightAnalyzer = new RgbWeightAnalyzer();
    private readonly ICropAnalyzer<Rgb24> _cropAnalyzer = new RgbThresholdAnalyzer();

    public override ICropAnalysis GetCropAnalysis()
    {
        return _cropAnalyzer.GetAnalysis(Source, Settings.ColorThreshold, Settings.BucketThreshold);
    }

    public override IWeightAnalysis GetWeightAnalysis(ICropAnalysis cropAnalysis)
    {
        return _weightAnalyzer.GetAnalysis(Source, cropAnalysis.Background);
    }
}