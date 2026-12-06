using System.Text;
using GeometricAlgebraFulcrumLib.Utilities.Code.HTMLold.Elements;

namespace GeometricAlgebraFulcrumLib.Utilities.Code.HTMLold.Attributes;

public sealed class HtmlEavViewBox<TParentElement> 
    : HtmlElementAttributeValue<TParentElement> where TParentElement : HtmlElement
{
    public double MinX
    {
        get { return field; }
        set
        {
            field = value;
            IsValueComputed = true;
        }
    }

    public double MinY
    {
        get { return field; }
        set
        {
            field = value;
            IsValueComputed = true;
        }
    }

    public double Width
    {
        get { return field; }
        set
        {
            field = value;
            IsValueComputed = true;
        }
    }

    public double Height
    {
        get { return field; }
        set
        {
            field = value;
            IsValueComputed = true;
        }
    }

    protected override string ValueComputedText 
        => new StringBuilder()
            .Append(MinX.ToHtmlNumberText())
            .Append(", ")
            .Append(MinY.ToHtmlNumberText())
            .Append(", ")
            .Append(Width.ToHtmlNumberText())
            .Append(", ")
            .Append(Height.ToHtmlNumberText())
            .ToString();


    internal HtmlEavViewBox(TParentElement parentElement)
        : base(parentElement, HtmlAttributeUtils.ViewBox)
    {
    }


    public override IHtmlAttributeValue CreateCopy()
    {
        throw new System.NotImplementedException();
    }

    public override IHtmlAttributeValue UpdateFrom(IHtmlAttributeValue sourceAttributeValue)
    {
        throw new System.NotImplementedException();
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