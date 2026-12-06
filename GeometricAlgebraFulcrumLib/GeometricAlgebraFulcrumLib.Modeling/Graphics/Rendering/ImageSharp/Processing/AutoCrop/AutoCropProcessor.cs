using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ImageSharp.Processing.AutoCrop.Extensions;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ImageSharp.Processing.AutoCrop.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing.Processors;


namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ImageSharp.Processing.AutoCrop;

public class AutoCropProcessor(IAutoCropSettings settings) : CloningImageProcessor
{
    public ICropAnalysis CropAnalysis { get; internal set; }
    public IWeightAnalysis WeightAnalysis { get; internal set; }

    public override ICloningImageProcessor<TPixel> CreatePixelSpecificCloningProcessor<TPixel>(Configuration configuration, Image<TPixel> source, Rectangle sourceRectangle)
    {
        if (source is Image<Rgb24> rgbSource)
        {
            var processor = new RgbAutoCropProcessor(configuration, settings, rgbSource);

            CropAnalysis = processor.CropAnalysis;
            WeightAnalysis = processor.WeightAnalysis;

            return processor as ICloningImageProcessor<TPixel>;
        }
        else if (source is Image<Rgba32> rgbaSource)
        {
            var processor = new RgbaAutoCropProcessor(configuration, settings, rgbaSource);

            CropAnalysis = processor.CropAnalysis;
            WeightAnalysis = processor.WeightAnalysis;

            return processor as ICloningImageProcessor<TPixel>;
        }

        throw new NotSupportedException("Unsupported pixel type");
    }
}

public abstract class AutoCropProcessor<TPixel>(
    Configuration configuration,
    IAutoCropSettings settings,
    Image<TPixel> source)
    : ICloningImageProcessor<TPixel>
    where TPixel : unmanaged, IPixel<TPixel>
{
    protected readonly Configuration Configuration = configuration;
    protected readonly IAutoCropSettings Settings = settings;
    protected readonly Image<TPixel> Source = source;

    public ICropAnalysis CropAnalysis { get; set; }
    public IWeightAnalysis WeightAnalysis { get; set; }

    public Image<TPixel> CloneAndExecute()
    {
        if (!CropAnalysis.Success)
            return null;

        try
        {
            var target = CreateTarget();
            ApplySource(target);

            return target;
        }
        catch (Exception innerException)
        {
            throw new ImageProcessingException($"An error occurred when processing the image using {GetType().Name}. See the inner exception for more detail.", innerException);
        }
    }

    public void Execute()
    {
        Image<TPixel> image = null;
        try
        {
            image = CloneAndExecute();

            if (image != null)
                Source.SwapPixelBuffersFrom(image);
        }
        finally
        {
            image?.Dispose();
        }
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {

    }

    protected virtual void ApplySource(Image<TPixel> image)
    {
        var paddedSource = GetTargetRectangle();
        var targetBox = paddedSource.Bounds();

        // Copy as much of the source image as possible.
        // Mainly to avoid jagged edges

        var offset = GetOffset(paddedSource, targetBox);
        var constrainedSource = paddedSource.Constrain(Source.Bounds);

        image.CopyRect(Source, constrainedSource, offset);
    }

    protected virtual Size GetDestinationSize()
    {
        var paddedSource = GetTargetRectangle();
        return paddedSource.Size();
    }

    protected virtual Rectangle GetTargetRectangle()
    {
        var paddingConstraint = (Rectangle?)null;

        if (Settings.PadMode == PadMode.Contain)
            paddingConstraint = Source.Bounds;

        return GetPaddedRectangle(CropAnalysis.BoundingBox, paddingConstraint);
    }

    protected virtual Point GetOffset(Rectangle source, Rectangle target)
    {
        var x = target.Left - source.Left;
        var y = target.Top - source.Top;

        return new Point(x, y);
    }

    protected virtual Rectangle GetPaddedRectangle(Rectangle rectangle, Rectangle? constraint = null)
    {
        var padding = GetPadSize(rectangle);
        var weight = WeightAnalysis?.Weight ?? new PointF(0, 0);

        var expanded = rectangle.Expand(padding.Width, padding.Height, weight);

        if (constraint.HasValue)
            expanded = expanded.Constrain(constraint.Value);

        return expanded;
    }

    protected virtual Size GetPadSize(Rectangle rectangle)
    {
        var dimension = (rectangle.Width + rectangle.Height) / 2;

        var px = Settings.PadX / 100.0;
        var py = Settings.PadY / 100.0;

        return new Size((int)(dimension * px), (int)(dimension * py));
    }

    private Image<TPixel> CreateTarget()
    {
        var destinationSize = GetDestinationSize();
        var background = CropAnalysis.Background.ToPixel<TPixel>();

        return new Image<TPixel>(Configuration, destinationSize.Width, destinationSize.Height, background);
    }
}