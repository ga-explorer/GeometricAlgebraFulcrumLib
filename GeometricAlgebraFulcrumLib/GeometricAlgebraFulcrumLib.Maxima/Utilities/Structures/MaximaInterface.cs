#nullable enable

namespace GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;

/// <summary>
/// The entry point to Maxima: a shared <see cref="MaximaConnection"/> plus the global assumptions
/// used when simplifying. This is the Maxima counterpart of <c>MathematicaInterface</c>.
/// </summary>
/// <remarks>
/// Maxima keeps two kinds of global knowledge, and so does this class:
/// <list type="bullet">
/// <item>Facts such as <c>a &gt; 0</c> or <c>notequal(b, 0)</c>, given to Maxima's <c>assume</c>, and
/// declarations such as <c>declare(t, real)</c>. Maxima uses them during every evaluation.</item>
/// <item>Equations such as <c>u1^2 + u2^2 + u3^2 = 1</c>. Maxima's <c>assume</c> doesn't accept
/// equations, so they are kept here and applied by <c>Simplify</c> and <c>FullSimplify</c>
/// through <c>ratsubst</c>.</item>
/// </list>
/// <see cref="SetGlobalAssumptions(MaximaExpr)"/> splits an <c>and</c> of conditions into the two kinds.
/// </remarks>
public sealed class MaximaInterface : IDisposable
{
    private static readonly Lazy<MaximaInterface> DefaultCasLazy =
        new(() => new MaximaInterface(new MaximaConnection()), LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    /// The shared Maxima session used by the extension methods, the scalar processor and the
    /// meta-expression evaluator. The process starts on first use.
    /// </summary>
    public static MaximaInterface DefaultCas
        => DefaultCasLazy.Value;


    private readonly List<MaximaExpr> _globalEquations = new();
    private readonly List<MaximaExpr> _globalFacts = new();


    /// <summary>The Maxima session.</summary>
    public MaximaConnection Connection { get; }

    /// <summary>Equations applied by <c>Simplify</c> and <c>FullSimplify</c>.</summary>
    public IReadOnlyList<MaximaExpr> GlobalEquations
        => _globalEquations;

    /// <summary>Facts and declarations currently given to Maxima.</summary>
    public IReadOnlyList<MaximaExpr> GlobalFacts
        => _globalFacts;


    public MaximaInterface(MaximaConnection connection)
    {
        Connection = connection;
    }


    /// <summary>Evaluates Maxima text and parses the result.</summary>
    public MaximaExpr this[string text]
        => Connection.Evaluate(text);

    /// <summary>Evaluates an expression in Maxima.</summary>
    public MaximaExpr Evaluate(MaximaExpr expr)
    {
        return Connection.Evaluate(expr.ToString());
    }

    /// <summary>Evaluates Maxima text and parses the result.</summary>
    public MaximaExpr Evaluate(string text)
    {
        return Connection.Evaluate(text);
    }

    /// <summary>Evaluates Maxima text and returns Maxima's linear output.</summary>
    public string EvaluateToString(string text)
    {
        return Connection.EvaluateToString(text);
    }

    /// <summary>
    /// Adds facts, such as <c>a &gt; 0</c>, for every later evaluation. Equations are kept as
    /// <see cref="GlobalEquations"/> and <c>Element(x, Reals)</c>-style declarations can be given as
    /// <c>declare(x, real)</c>.
    /// </summary>
    public MaximaInterface Assume(params MaximaExpr[] conditions)
    {
        foreach (var condition in conditions)
            AddCondition(condition);

        return this;
    }

    /// <summary>Adds facts given as Maxima text, such as <c>"a &gt; 0"</c>.</summary>
    public MaximaInterface Assume(params string[] conditions)
    {
        return Assume(conditions.Select(MaximaExpr.Parse).ToArray());
    }

    /// <summary>Declares a feature of a symbol, such as <c>Declare("t", "real")</c>.</summary>
    public MaximaInterface Declare(string symbolName, string feature)
    {
        var declaration = MaximaExpr.Call("declare", MaximaExpr.Symbol(symbolName), MaximaExpr.Symbol(feature));

        Connection.ExecutePersistent(declaration.ToString());
        _globalFacts.Add(declaration);

        return this;
    }

    private void AddCondition(MaximaExpr condition)
    {
        if (condition.IsCallTo("and"))
        {
            foreach (var arg in condition.Args)
                AddCondition(arg);

            return;
        }

        if (condition.IsSymbol && condition.Head == "true")
            return;

        if (condition.IsCallTo("=", 2))
        {
            _globalEquations.Add(condition);
            return;
        }

        if (condition.IsCallTo("declare"))
        {
            Connection.ExecutePersistent(condition.ToString());
            _globalFacts.Add(condition);
            return;
        }

        Connection.ExecutePersistent($"assume({condition})");
        _globalFacts.Add(condition);
    }

    /// <summary>
    /// Replaces the global assumptions with the given condition, usually an <c>and</c> of facts
    /// and equations. This is the counterpart of setting <c>$Assumptions</c> in Mathematica.
    /// </summary>
    public MaximaInterface SetGlobalAssumptions(MaximaExpr assumptions)
    {
        ClearGlobalAssumptions();

        return Assume(assumptions);
    }

    /// <summary>Replaces the global assumptions with the given Maxima text.</summary>
    public MaximaInterface SetGlobalAssumptions(string assumptionsText)
    {
        return SetGlobalAssumptions(MaximaExpr.Parse(assumptionsText));
    }

    /// <summary>Removes every global fact, declaration and equation.</summary>
    public MaximaInterface ClearGlobalAssumptions()
    {
        if (_globalFacts.Count > 0)
        {
            foreach (var fact in _globalFacts)
            {
                var command = fact.IsCallTo("declare")
                    ? MaximaExpr.Call("remove", fact.Args[0], fact.Args[1]).ToString()
                    : $"forget({fact})";

                try
                {
                    Connection.EvaluateToString(command);
                }
                catch (MaximaException)
                {
                    // The fact may already be gone, e.g. after a restart
                }
            }

            Connection.ClearPersistentCommands();
        }

        _globalFacts.Clear();
        _globalEquations.Clear();

        return this;
    }

    public void Dispose()
    {
        Connection.Dispose();
    }
}
