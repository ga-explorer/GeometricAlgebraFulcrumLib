using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing.Processors;

namespace GeometricAlgebraFulcrumLib.Utilities.Web.Images.ImageSharp
{
    public class SolidClearImageProcessor : IImageProcessor
    {
        private readonly Color _color;

        public SolidClearImageProcessor(Color color)
        {
            _color = color;
        }

        public IImageProcessor<TPixel> CreatePixelSpecificProcessor<TPixel>(Configuration configuration, Image<TPixel> source, Rectangle sourceRectangle)
            where TPixel : unmanaged, IPixel<TPixel>
        {
            return new SolidClearImageProcessor<TPixel>(
                source, 
                sourceRectangle, 
                _color.ToPixel<TPixel>()
            );
        }
    }

    public class SolidClearImageProcessor<TPixel> : 
        IImageProcessor<TPixel> where TPixel : unmanaged, IPixel<TPixel>
    {
        private readonly Image<TPixel> _source;
        private readonly Rectangle _sourceRectangle;
        private readonly TPixel _clearColor;


        public SolidClearImageProcessor(Image<TPixel> source, Rectangle sourceRectangle, TPixel clearColor)
        {
            _source = source;
            _sourceRectangle = sourceRectangle;
            _clearColor = clearColor;
        }


        public void Execute()
        {
            // The raw pixel processing is abstracted away into the execution step
            _source.ProcessPixelRows(accessor =>
            {
                for (int y = _sourceRectangle.Top; y < _sourceRectangle.Bottom; y++)
                {
                    accessor.GetRowSpan(y).Slice(_sourceRectangle.Left, _sourceRectangle.Width).Fill(_clearColor);
                }
            });
        }

        public void Dispose()
        {
            // No unmanaged resources to dispose
        }
    }
}
