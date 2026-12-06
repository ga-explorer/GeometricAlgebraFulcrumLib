using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ImageSharp.Processing.AutoCrop.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing.Processors;


namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ImageSharp.Processing.AutoCrop;

internal sealed class AnalysisProcessor(IAutoCropSettings settings) : IImageProcessor
{
    public ICropAnalysis CropAnalysis { get; set; }

    public IWeightAnalysis WeightAnalysis { get; set; }


    public IImageProcessor<TPixel> CreatePixelSpecificProcessor<TPixel>(Configuration configuration, Image<TPixel> source, Rectangle sourceRectangle) where TPixel : unmanaged, IPixel<TPixel>
    {
        if (source is Image<Rgb24> rgbSource)
        {
            var processor = new RgbAnalysisProcessor(configuration, settings, rgbSource);

            CropAnalysis = processor.GetCropAnalysis();

            if (settings.AnalyzeWeights)
                WeightAnalysis = processor.GetWeightAnalysis(CropAnalysis);

            return processor as IImageProcessor<TPixel>;
        }
        else if (source is Image<Rgba32> rgbaSource)
        {
            var processor = new RgbaAnalysisProcessor(configuration, settings, rgbaSource);

            CropAnalysis = processor.GetCropAnalysis();

            return processor as IImageProcessor<TPixel>;
        }

        throw new NotSupportedException("Unsupported pixel type");
    }
}

public abstract class AnalysisProcessor<TPixel>(
    Configuration configuration,
    IAutoCropSettings settings,
    Image<TPixel> source)
    : IImageProcessor<TPixel>
    where TPixel : unmanaged, IPixel<TPixel>
{
    protected readonly Configuration Configuration = configuration;
    protected readonly IAutoCropSettings Settings = settings;
    protected readonly Image<TPixel> Source = source;

    public ICropAnalysis Analysis { get; }

    public void Execute()
    {
        // Do nothing
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    public abstract ICropAnalysis GetCropAnalysis();
    public abstract IWeightAnalysis GetWeightAnalysis(ICropAnalysis cropAnalysis);

    protected virtual void Dispose(bool disposing)
    {

    }
}