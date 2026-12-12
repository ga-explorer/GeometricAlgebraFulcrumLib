#nullable enable

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;

namespace GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;

/// <summary>
/// The exception thrown when Maxima reports an error, can't be started, or doesn't answer.
/// </summary>
public sealed class MaximaException : Exception
{
    /// <summary>The Maxima input that caused the error, when known.</summary>
    public string? Input { get; }

    public MaximaException(string message, string? input = null, Exception? innerException = null)
        : base(input is null ? message : $"{message}{Environment.NewLine}Input: {input}", innerException)
    {
        Input = input;
    }
}

/// <summary>
/// A live Maxima session running as a child process and driven through its standard input and
/// output. This is the Maxima counterpart of the Mathematica kernel link.
/// </summary>
/// <remarks>
/// <para>
/// Maxima is started with <c>--very-quiet --disable-readline</c>. The session switches to one-line
/// output (<c>display2d:false</c>, a very large <c>linel</c>), keeps floats inside rational
/// simplification (<c>keepfloat:true</c>) and defines the helper functions in
/// <see cref="MaximaScripts.Startup"/>. Each request is wrapped in <c>errcatch</c> and followed
/// by an end marker, so a request returns exactly one result line or raises a
/// <see cref="MaximaException"/> that carries Maxima's error message.
/// </para>
/// <para>
/// Requests are serialized with a lock, so one connection can be shared between threads. A
/// request that gets no answer within <see cref="Timeout"/> restarts the session and throws;
/// that usually means Maxima stopped to ask a question such as "Is x positive, negative or zero?",
/// which <c>MaximaInterface.Assume</c> can answer in advance. Facts added with
/// <c>MaximaInterface.Assume</c> are replayed after a restart.
/// </para>
/// <para>
/// The executable is found from the <c>MAXIMA_PATH</c> environment variable, then
/// <c>maxima</c> (or <c>maxima.bat</c> on Windows) on the <c>PATH</c>.
/// </para>
/// </remarks>
public sealed class MaximaConnection : IDisposable
{
    private const string EndMarker = "GAFUL_END";
    private const string ErrorMarker = "GAFUL_ERROR";
    private const string ReadyMarker = "GAFUL_READY";

    private readonly object _syncRoot = new();
    private readonly List<string> _replayCommands = new();

    private Process? _process;
    private StreamWriter? _input;
    private BlockingCollection<string>? _lines;
    private readonly StringBuilder _partialLine = new();
    private readonly object _partialLock = new();


    /// <summary>The Maxima executable this connection runs.</summary>
    public string ExecutablePath { get; }

    /// <summary>How long a single request may take before the session is restarted. Default: 2 minutes.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>The number of requests sent since the connection was created.</summary>
    public long RequestsCount { get; private set; }

    /// <summary>
    /// Messages Maxima printed while answering the last request, such as warnings. Errors are
    /// reported through <see cref="MaximaException"/> instead.
    /// </summary>
    public IReadOnlyList<string> LastMessages { get; private set; } = [];

    /// <summary>True while the Maxima process is running.</summary>
    public bool IsRunning
        => _process is { HasExited: false };

    /// <summary>When set, every request and answer is written here. Useful when debugging samples.</summary>
    public TextWriter? Log { get; set; }


    /// <summary>
    /// Creates a connection. The Maxima process starts on the first request.
    /// </summary>
    /// <param name="executablePath">The Maxima executable; null to look it up.</param>
    public MaximaConnection(string? executablePath = null)
    {
        ExecutablePath = executablePath ?? FindExecutable()
            ?? throw new MaximaException(
                "Maxima was not found. Install Maxima (https://maxima.sourceforge.io, or 'apt install maxima') " +
                "and put it on the PATH, or set the MAXIMA_PATH environment variable to the executable."
            );
    }


    /// <summary>
    /// Finds the Maxima executable from <c>MAXIMA_PATH</c> or the <c>PATH</c>; null when not found.
    /// </summary>
    public static string? FindExecutable()
    {
        var envPath = Environment.GetEnvironmentVariable("MAXIMA_PATH");
        if (!string.IsNullOrWhiteSpace(envPath) && File.Exists(envPath))
            return envPath;

        var names = OperatingSystem.IsWindows()
            ? new[] { "maxima.bat", "maxima.exe", "maxima.sh" }
            : new[] { "maxima" };

        var pathDirs = (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);

        foreach (var dir in pathDirs)
        foreach (var name in names)
        {
            var candidate = Path.Combine(dir, name);
            if (File.Exists(candidate)) return candidate;
        }

        if (OperatingSystem.IsWindows())
        {
            // The Windows installer's default location, e.g. C:\maxima-5.47.0\bin\maxima.bat
            foreach (var root in new[] { @"C:\", Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) })
            {
                if (!Directory.Exists(root)) continue;

                var found = Directory.GetDirectories(root, "maxima-*")
                    .OrderByDescending(d => d)
                    .Select(d => Path.Combine(d, "bin", "maxima.bat"))
                    .FirstOrDefault(File.Exists);

                if (found is not null) return found;
            }
        }

        return null;
    }

    /// <summary>True when a Maxima executable can be found on this machine.</summary>
    public static bool IsAvailable()
    {
        return FindExecutable() is not null;
    }


    private void EnsureStarted()
    {
        if (IsRunning) return;

        StopProcess();

        var startInfo = new ProcessStartInfo
        {
            FileName = ExecutablePath,
            Arguments = "--very-quiet --disable-readline",
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        Process process;
        try
        {
            process = Process.Start(startInfo)
                ?? throw new MaximaException($"Could not start Maxima from '{ExecutablePath}'");
        }
        catch (Exception e) when (e is not MaximaException)
        {
            throw new MaximaException($"Could not start Maxima from '{ExecutablePath}'", null, e);
        }

        _process = process;
        _input = process.StandardInput;
        _input.AutoFlush = true;
        _input.NewLine = "\n";

        var lines = new BlockingCollection<string>();
        _lines = lines;

        var output = process.StandardOutput;
        var readerThread = new Thread(() => ReadOutput(output, lines))
        {
            IsBackground = true,
            Name = "Maxima output reader"
        };
        readerThread.Start();

        // Maxima writes start-up warnings to stderr on some systems; drain it so it never blocks
        process.ErrorDataReceived += (_, _) => { };
        process.BeginErrorReadLine();

        _input.WriteLine(MaximaScripts.Startup + $"print(\"{ReadyMarker}\")$");

        WaitFor(ReadyMarker, null);

        foreach (var command in _replayCommands)
            SendAndRead(command, record: false);
    }

    private void ReadOutput(StreamReader output, BlockingCollection<string> lines)
    {
        var buffer = new char[4096];

        try
        {
            while (true)
            {
                var count = output.Read(buffer, 0, buffer.Length);
                if (count <= 0) break;

                lock (_partialLock)
                {
                    for (var i = 0; i < count; i++)
                    {
                        var c = buffer[i];

                        if (c == '\n')
                        {
                            lines.Add(_partialLine.ToString().TrimEnd('\r', ' '));
                            _partialLine.Clear();
                        }
                        else
                        {
                            _partialLine.Append(c);
                        }
                    }
                }
            }
        }
        catch (ObjectDisposedException)
        {
        }
        catch (IOException)
        {
        }
        finally
        {
            lines.CompleteAdding();
        }
    }

    private List<string> WaitFor(string marker, string? input)
    {
        var collected = new List<string>();
        var deadline = DateTime.UtcNow + Timeout;

        while (true)
        {
            var remaining = deadline - DateTime.UtcNow;
            string? line;

            try
            {
                if (remaining <= TimeSpan.Zero || !_lines!.TryTake(out line, remaining))
                {
                    string pending;
                    lock (_partialLock) pending = _partialLine.ToString().Trim();

                    StopProcess();

                    var question = pending.Length > 0
                        ? $" Maxima is waiting on: \"{pending}\". Use MaximaInterface.Assume(...) to answer such questions in advance."
                        : "";

                    throw new MaximaException($"Maxima did not answer within {Timeout.TotalSeconds:0} seconds; the session was restarted.{question}", input);
                }
            }
            catch (InvalidOperationException)
            {
                StopProcess();
                throw new MaximaException("The Maxima process ended unexpectedly. " + string.Join(Environment.NewLine, collected), input);
            }

            if (line == marker)
                return collected;

            collected.Add(line);
        }
    }

    private string SendAndRead(string text, bool record)
    {
        var command =
            $"(gaful_r: errcatch({text}), if gaful_r = [] then print(\"{ErrorMarker}\") else print(string(first(gaful_r))), print(\"{EndMarker}\"))$";

        Log?.WriteLine($"maxima> {text}");

        _input!.WriteLine(command);
        RequestsCount++;

        var lines = WaitFor(EndMarker, text);

        // Drop empty lines and Maxima's echo of nothing
        lines.RemoveAll(string.IsNullOrWhiteSpace);

        if (lines.Count > 0 && lines[^1] == ErrorMarker)
        {
            lines.RemoveAt(lines.Count - 1);
            LastMessages = lines;

            var message = lines.Count > 0
                ? string.Join(Environment.NewLine, lines)
                : "Maxima reported an error";

            Log?.WriteLine($"maxima error: {message}");

            throw new MaximaException(message, text);
        }

        if (lines.Count == 0)
            throw new MaximaException("Maxima returned no result", text);

        var result = lines[^1];
        lines.RemoveAt(lines.Count - 1);
        LastMessages = lines;

        if (record) _replayCommands.Add(text);

        Log?.WriteLine($"maxima< {result}");

        return result;
    }

    /// <summary>
    /// Evaluates Maxima text and returns the result in Maxima linear syntax.
    /// </summary>
    /// <param name="text">A single Maxima expression, without a terminating <c>;</c> or <c>$</c>.</param>
    public string EvaluateToString(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Nothing to evaluate", nameof(text));

        text = text.Trim().TrimEnd(';', '$').Replace('\n', ' ').Replace('\r', ' ');

        lock (_syncRoot)
        {
            EnsureStarted();
            return SendAndRead(text, record: false);
        }
    }

    /// <summary>Evaluates Maxima text and parses the result.</summary>
    public MaximaExpr Evaluate(string text)
    {
        return MaximaExpr.Parse(EvaluateToString(text));
    }

    /// <summary>Evaluates an expression and parses the result.</summary>
    public MaximaExpr Evaluate(MaximaExpr expr)
    {
        return Evaluate(expr.ToString());
    }

    /// <summary>
    /// Evaluates a command for its side effect, such as <c>assume(a &gt; 0)</c>, and keeps it so
    /// that it is replayed if the session restarts.
    /// </summary>
    public string ExecutePersistent(string text)
    {
        text = text.Trim().TrimEnd(';', '$');

        lock (_syncRoot)
        {
            EnsureStarted();
            return SendAndRead(text, record: true);
        }
    }

    /// <summary>Forgets the commands kept by <see cref="ExecutePersistent"/>.</summary>
    public void ClearPersistentCommands()
    {
        lock (_syncRoot)
            _replayCommands.Clear();
    }

    /// <summary>Stops the Maxima process. The next request starts a new one.</summary>
    public void Restart()
    {
        lock (_syncRoot)
            StopProcess();
    }

    private void StopProcess()
    {
        var process = _process;
        _process = null;

        if (process is null) return;

        try
        {
            if (!process.HasExited)
            {
                try
                {
                    _input?.WriteLine("quit()$");
                }
                catch (IOException)
                {
                }

                if (!process.WaitForExit(500))
                    process.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException)
        {
        }
        finally
        {
            process.Dispose();
            _input = null;
        }
    }

    public void Dispose()
    {
        lock (_syncRoot)
            StopProcess();
    }
}
