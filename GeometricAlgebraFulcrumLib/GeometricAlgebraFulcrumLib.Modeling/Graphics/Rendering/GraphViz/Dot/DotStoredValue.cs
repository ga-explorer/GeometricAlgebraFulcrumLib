namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.GraphViz.Dot;

/// <summary>
/// This abstract class represents a dot value stored internally as a string
/// </summary>
public abstract class DotStoredValue(string value) : DotValue
{
    public override string Value { get; } = value;
}