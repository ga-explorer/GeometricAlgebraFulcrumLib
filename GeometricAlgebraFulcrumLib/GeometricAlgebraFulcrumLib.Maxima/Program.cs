using System.Diagnostics;
using System.Reflection;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;

namespace GeometricAlgebraFulcrumLib.Maxima;

/// <summary>
/// Runs the Maxima samples. Usage:
/// <list type="bullet">
/// <item><c>dotnet run -- list</c> lists the samples.</item>
/// <item><c>dotnet run -- all</c> runs every sample and prints a summary.</item>
/// <item><c>dotnet run -- SymbolicRotorsSample.Example6 Sample1.Example1</c> runs the named samples
/// (a class name alone runs all its samples).</item>
/// </list>
/// Add <c>--log</c> to print every request sent to Maxima.
/// </summary>
internal static class Program
{
    private static IReadOnlyList<MethodInfo> GetSamples()
    {
        return typeof(Program).Assembly
            .GetTypes()
            .Where(t => t.Namespace?.StartsWith("GeometricAlgebraFulcrumLib.Maxima.Samples") == true && t.IsClass)
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(m => m.GetParameters().Length == 0 && m.ReturnType == typeof(void) && !m.IsSpecialName)
            .OrderBy(m => m.DeclaringType!.FullName)
            .ThenBy(m => m.MetadataToken)
            .ToArray();
    }

    private static string GetName(MethodInfo method)
    {
        var ns = method.DeclaringType!.Namespace!["GeometricAlgebraFulcrumLib.Maxima.Samples".Length..].TrimStart('.');
        return $"{ns}/{method.DeclaringType.Name}.{method.Name}";
    }

    private static int Main(string[] args)
    {
        var samples = GetSamples();

        if (args.Contains("--log"))
            MaximaInterface.DefaultCas.Connection.Log = Console.Out;

        var names = args.Where(a => !a.StartsWith("--")).ToArray();

        if (names.Length == 0 || names[0] == "list")
        {
            Console.WriteLine($"{samples.Count} samples. Run one with: dotnet run -- <Class.Method>, or all of them with: dotnet run -- all");
            foreach (var sample in samples)
                Console.WriteLine("  " + GetName(sample));

            return 0;
        }

        var selected = names[0] == "all"
            ? samples
            : samples.Where(m => names.Any(n =>
                    GetName(m).EndsWith("/" + n) ||
                    GetName(m).EndsWith("." + n) ||
                    m.DeclaringType!.Name == n ||
                    GetName(m).EndsWith(n)))
                .ToArray();

        if (selected.Count == 0)
        {
            Console.WriteLine("No sample matches. Use 'list' to see the samples.");
            return 1;
        }

        var results = new List<(string Name, bool Passed, double Seconds, string Message)>();

        foreach (var sample in selected)
        {
            var name = GetName(sample);

            Console.WriteLine();
            Console.WriteLine(new string('=', 80));
            Console.WriteLine(name);
            Console.WriteLine(new string('=', 80));

            var stopwatch = Stopwatch.StartNew();

            try
            {
                sample.Invoke(null, null);
                results.Add((name, true, stopwatch.Elapsed.TotalSeconds, ""));
            }
            catch (TargetInvocationException e)
            {
                var inner = e.InnerException ?? e;
                Console.WriteLine($"FAILED: {inner.GetType().Name}: {inner.Message}");
                Console.WriteLine(inner);
                results.Add((name, false, stopwatch.Elapsed.TotalSeconds, $"{inner.GetType().Name}: {inner.Message.Split('\n')[0]}"));
            }
        }

        Console.WriteLine();
        Console.WriteLine(new string('=', 80));
        Console.WriteLine($"Summary: {results.Count(r => r.Passed)} of {results.Count} samples ran to completion " +
                          $"({MaximaInterface.DefaultCas.Connection.RequestsCount} Maxima requests)");

        foreach (var (name, passed, seconds, message) in results)
            Console.WriteLine($"  {(passed ? "ok  " : "FAIL")} {seconds,8:0.0}s  {name}{(passed ? "" : "  " + message)}");

        return results.All(r => r.Passed) ? 0 : 1;
    }
}
