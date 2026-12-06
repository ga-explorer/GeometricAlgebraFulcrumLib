using System.Text;
using GeometricAlgebraFulcrumLib.Utilities.Web.Html.Media;
using GeometricAlgebraFulcrumLib.Utilities.Web.Svg.Elements;

namespace GeometricAlgebraFulcrumLib.Utilities.Web.Svg.Attributes;

public sealed class SvgEavViewBox<TParentElement> 
    : SvgElementAttributeValue<TParentElement> where TParentElement : SvgElement
{
    public double MinX
    {
        get;
        set
        {
            field = value;
            IsValueComputed = true;
        }
    }

    public double MinY
    {
        get;
        set
        {
            field = value;
            IsValueComputed = true;
        }
    }

    public double Width
    {
        get;
        set
        {
            field = value;
            IsValueComputed = true;
        }
    }

    public double Height
    {
        get;
        set
        {
            field = value;
            IsValueComputed = true;
        }
    }

    protected override string ValueComputedText 
        => new StringBuilder()
            .Append(MinX.ToSvgNumberText())
            .Append(", ")
            .Append(MinY.ToSvgNumberText())
            .Append(", ")
            .Append(Width.ToSvgNumberText())
            .Append(", ")
            .Append(Height.ToSvgNumberText())
            .ToString();


    internal SvgEavViewBox(TParentElement parentElement)
        : base(parentElement, SvgAttributeUtils.ViewBox)
    {
    }


    public override ISvgAttributeValue CreateCopy()
    {
        throw new NotImplementedException();
    }

    public override ISvgAttributeValue UpdateFrom(ISvgAttributeValue sourceAttributeValue)
    {
        throw new NotImplementedException();
    }

    public TParentElement SetMinCorner(double minX, double minY)
    {
        MinX = minX;
        MinY = minY;

        return ParentElement;
    }

    public TParentElement SetSize(double width, double height)
    {
        Width = width;
        Height = height;

        return ParentElement;
    }

    public TParentElement SetTo(double minX, double minY, double width, double height)
    {
        MinX = minX;
        MinY = minY;
        Width = width;
        Height = height;

        return ParentElement;
    }
}