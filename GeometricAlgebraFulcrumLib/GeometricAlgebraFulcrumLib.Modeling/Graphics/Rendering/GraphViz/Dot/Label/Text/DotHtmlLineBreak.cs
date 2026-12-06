using System.Text;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.GraphViz.Dot.Label.Text;

/// <summary>
/// This class represents an HTML line break with optional alignment
/// See http://www.graphviz.org/content/node-shapes#html for more details
/// </summary>
public sealed class DotHtmlLineBreak : DotHtmlTextItem
{
    public override string Value
    {
        get
        {
            if (String.IsNullOrEmpty(field)) 
                return "<BR/>";

            return 
                new StringBuilder()
                    .Append("<BR ALIGN=")
                    .Append(field)
                    .Append("/>")
                    .ToString();
        }
    }


    internal DotHtmlLineBreak()
    {
        Value = String.Empty;
    }

    internal DotHtmlLineBreak(string align)
    {
        Value = align;
    }
}