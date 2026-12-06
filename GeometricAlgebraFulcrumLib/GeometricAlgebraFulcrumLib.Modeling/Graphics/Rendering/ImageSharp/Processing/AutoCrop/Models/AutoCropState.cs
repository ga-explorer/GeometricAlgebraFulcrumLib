using SixLabors.ImageSharp;


namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ImageSharp.Processing.AutoCrop.Models;

public sealed class AutoCropState(ICropAnalysis analysis, Image image)
{
    public readonly Rectangle Bounds = analysis.BoundingBox;
    public readonly Color BorderColor = analysis.Background;
    public readonly Rectangle OriginalDimensions = new Rectangle(0, 0, image.Width, image.Height);

    public Rectangle TargetDimensions;
    public Size Padding;
    public int BytesPerPixel = image.PixelType.BitsPerPixel / 8;

    public bool ShouldPreRender;
    public RenderInstructions Instructions;
}