using System.Text;

namespace GeometricAlgebraFulcrumLib.Utilities.Text.Loggers;

public sealed class CompositeTextWriter(TextWriter first, TextWriter second) : TextWriter
{
    private readonly TextWriter _first = first ?? throw new ArgumentNullException(nameof(first));
    private readonly TextWriter _second = second ?? throw new ArgumentNullException(nameof(second));

    public override Encoding Encoding => _first.Encoding;

    public override void Write(char value)
    {
        _first.Write(value);
        _second.Write(value);
    }

    public override void Write(string? value)
    {
        _first.Write(value);
        _second.Write(value);
    }

    public override void WriteLine(string? value)
    {
        _first.WriteLine(value);
        _second.WriteLine(value);
    }

    public override void Flush()
    {
        _first.Flush();
        _second.Flush();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            // Only dispose the file writer if you own it; leave Console.Out open
            _second.Dispose();
        }
        base.Dispose(disposing);
    }
}