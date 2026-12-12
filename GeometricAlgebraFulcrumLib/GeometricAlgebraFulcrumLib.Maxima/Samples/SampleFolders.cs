namespace GeometricAlgebraFulcrumLib.Maxima.Samples;

/// <summary>
/// Folders the samples write to. Set <c>GAFUL_SAMPLES_OUTPUT</c> to choose the root; the default
/// is a <c>gaful-maxima-samples</c> folder in the system's temporary folder.
/// </summary>
public static class SampleFolders
{
    /// <summary>The root folder for sample output.</summary>
    public static string OutputRoot
    {
        get
        {
            var root = Environment.GetEnvironmentVariable("GAFUL_SAMPLES_OUTPUT");

            return string.IsNullOrWhiteSpace(root)
                ? Path.Combine(Path.GetTempPath(), "gaful-maxima-samples")
                : root;
        }
    }

    /// <summary>A sub-folder of <see cref="OutputRoot"/>, created if missing.</summary>
    public static string GetOutputFolder(string name)
    {
        var folder = Path.Combine(OutputRoot, name);
        Directory.CreateDirectory(folder);
        return folder;
    }
}
