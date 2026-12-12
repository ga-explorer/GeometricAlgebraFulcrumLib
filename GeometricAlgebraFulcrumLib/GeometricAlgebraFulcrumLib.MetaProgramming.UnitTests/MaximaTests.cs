using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Processors;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Generic;
using GeometricAlgebraFulcrumLib.Maxima.Algebra;
using GeometricAlgebraFulcrumLib.Maxima.MetaProgramming;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context;
using NUnit.Framework;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.UnitTests;

/// <summary>
/// Tests of the Maxima integration. The parser and printer tests run everywhere; the rest need
/// Maxima installed and are skipped otherwise.
/// </summary>
[TestFixture]
public sealed class MaximaTests
{
    private static void RequireMaxima()
    {
        Assume.That(MaximaConnection.IsAvailable(), "Maxima is not installed");
    }


    [TestCase("a-b", "a-b")]
    [TestCase("-a*b", "-a*b")]
    [TestCase("x^-2", "x^(-2)")]
    [TestCase("-(a+b)", "-(a+b)")]
    [TestCase("a/(b*c)", "a/(b*c)")]
    [TestCase("a/b/c", "a/b/c")]
    [TestCase("a-(b-c)", "a-(b-c)")]
    [TestCase("(a+b)^(c+d)", "(a+b)^(c+d)")]
    [TestCase("a^b^c", "a^b^c")]
    [TestCase("(a^b)^c", "(a^b)^c")]
    [TestCase("(-a)^2", "(-a)^2")]
    [TestCase("-a^2", "-a^2")]
    [TestCase("%e^-x", "%e^(-x)")]
    [TestCase("'diff(f(t),t,1)", "'diff(f(t),t,1)")]
    [TestCase("a[1]*b[i,j]", "a[1]*b[i,j]")]
    [TestCase("[1, 2, a]", "[1,2,a]")]
    [TestCase("matrix([1,2],[3,a])", "matrix([1,2],[3,a])")]
    [TestCase("1.5E-20*x", "1.5E-20*x")]
    [TestCase("2.5b3", "2500.0")]
    [TestCase("a < b and c # d", "a < b and c # d")]
    [TestCase("not (a or b)", "not (a or b)")]
    [TestCase("-1/2", "-1/2")]
    [TestCase("x . y", "x . y")]
    [TestCase("\"a \\\"q\\\"\"", "\"a \\\"q\\\"\"")]
    public void ParsePrintRoundTrip(string input, string expected)
    {
        var expr = MaximaExpr.Parse(input);

        Assert.That(expr.ToString(), Is.EqualTo(expected));
        Assert.That(MaximaExpr.Parse(expr.ToString()), Is.EqualTo(expr));
    }

    [Test]
    public void ParserNormalizesDifferencesAndNegativeNumbers()
    {
        var expr = MaximaExpr.Parse("a - b - 3");

        Assert.That(expr.Head, Is.EqualTo("+"));
        Assert.That(expr.ArgsCount, Is.EqualTo(3));
        Assert.That(expr[1].IsNegation(out var b) && b.Head == "b");
        Assert.That(expr[2].IsInteger && expr[2].IntegerValue == -3);

        Assert.That(MaximaExpr.Parse("-2/3").TryGetRational(out var n, out var d) && n == -2 && d == 3);
    }

    [TestCase(1.0)]
    [TestCase(-0.125)]
    [TestCase(1.5e-20)]
    [TestCase(6.02214076e23)]
    [TestCase(Math.PI)]
    public void FloatsSurviveFormatting(double value)
    {
        var expr = MaximaExpr.Parse(MaximaExpr.Float(value).ToString());

        Assert.That(expr.ToLiteralDouble(), Is.EqualTo(value));
    }

    [Test]
    public void ParserRejectsInvalidText()
    {
        Assert.Throws<MaximaParseException>(() => MaximaExpr.Parse("a +"));
        Assert.Throws<MaximaParseException>(() => MaximaExpr.Parse("f(a,"));
        Assert.Throws<MaximaParseException>(() => MaximaExpr.Parse("a @ b"));
    }


    [Test]
    public void EvaluatesAndReportsErrors()
    {
        RequireMaxima();

        Assert.That(MaximaExpr.Parse("ratsimp((x+y)^2-x^2)").Evaluate().ToString(), Is.EqualTo("y^2+2*x*y"));
        Assert.That("sqrt(2)*%pi".ToExpr().ToNumber(), Is.EqualTo(Math.Sqrt(2) * Math.PI).Within(1e-14));

        var error = Assert.Throws<MaximaException>(() => MaximaExpr.Parse("1/0").Evaluate());
        Assert.That(error!.Message, Does.Contain("expt"));

        // The session keeps working after an error
        Assert.That(MaximaExpr.Parse("2+3").Evaluate().ToString(), Is.EqualTo("5"));
    }

    [Test]
    public void SimplifiesWithAndWithoutAssumptions()
    {
        RequireMaxima();

        Assert.That(MaximaExpr.Parse("sin(x)^2+cos(x)^2").Simplify().ToString(), Is.EqualTo("1"));
        Assert.That(MaximaExpr.Parse("2*sin(x)*cos(x)").FullSimplify().ToString(), Is.EqualTo("sin(2*x)"));
        Assert.That(MaximaExpr.Parse("sqrt(a^2)").FullSimplify(MaximaExpr.Parse("a > 0")).ToString(), Is.EqualTo("a"));
        Assert.That(MaximaExpr.Parse("sqrt(a^2)").FullSimplify().ToString(), Is.EqualTo("abs(a)"));

        var unitSphere = MaximaExpr.Parse("u1^2+u2^2+u3^2 = 1");
        Assert.That(MaximaExpr.Parse("(u1^2+u2^2+u3^2)*x").FullSimplify(unitSphere).ToString(), Is.EqualTo("x"));
    }

    [Test]
    public void LaTeXComesFromMaxima()
    {
        RequireMaxima();

        Assert.That(MaximaExpr.Parse("a/b").ToLaTeX(), Is.EqualTo("{{a}\\over{b}}"));
    }

    [Test]
    public void ScalarProcessorComputesSymbolically()
    {
        RequireMaxima();

        var sp = ScalarProcessorOfMaximaExpr.Instance;
        var x = sp.ScalarFromText("x");
        var y = sp.ScalarFromText("y");

        Assert.That(((x + y) * (x - y) + y * y).ScalarValue.ToString(), Is.EqualTo("x^2"));
        Assert.That((x.Sin() * x.Sin() + x.Cos() * x.Cos()).ScalarValue.ToString(), Is.EqualTo("1"));
        Assert.That((x * 0).ScalarValue.IsZero());
    }

    [Test]
    public void GeometricAlgebraWithMaximaScalars()
    {
        RequireMaxima();

        var processor = XGaProcessor<MaximaExpr>.CreateEuclidean(ScalarProcessorOfMaximaExpr.Instance);

        var a = processor.Vector("a1", "a2", "a3");
        var b = processor.Vector("b1", "b2", "b3");

        // a b + b a = 2 (a . b)
        var symmetric = (a.Gp(b) + b.Gp(a)) / 2;
        var dot = a.Sp(b);

        var difference = symmetric - dot;

        Assert.That(difference.IsZero, Is.True, difference.ToString());
        Assert.That(dot.ScalarValue.ToString(), Is.EqualTo("a3*b3+a2*b2+a1*b1"));
    }

    [Test]
    public void MetaExpressionsRoundTripThroughMaxima()
    {
        RequireMaxima();

        var context = new MetaContext();
        context.AttachMaximaExpressionEvaluator();

        var x = context.GetOrDefineParameterVariable("x");
        var y = context.GetOrDefineParameterVariable("y");

        var p = context.MetaExpressionProcessor;
        var expr = p.Subtract(
            p.Times(p.Add(x, y).ScalarValue, p.Add(x, y).ScalarValue).ScalarValue,
            p.Times(y, y).ScalarValue
        ).ScalarValue;

        var simplified = context.SymbolicEvaluator.Simplify(expr);

        // (x + y)^2 - y^2 = x^2 + 2 x y
        var maxima = simplified.ToMaximaExpr();
        Assert.That((maxima - MaximaExpr.Parse("x^2+2*x*y")).Simplify().IsZero(), maxima.ToString());

        // Rationals, constants and atan2 survive both directions
        var back = MaximaExpr.Parse("atan2(y, x) + 2/3*%pi").ToMetaExpression(context);
        Assert.That(back.ToMaximaExpr().Evaluate(), Is.EqualTo(MaximaExpr.Parse("atan2(y,x)+2*%pi/3").Evaluate()));

        Assert.That(context.SymbolicEvaluator.EvaluateToFloat64("sqrt(2)"), Is.EqualTo(Math.Sqrt(2)).Within(1e-14));
    }

    [Test]
    public void EnhanceRewritesPowersForCodeGeneration()
    {
        Assert.That(MaximaMetaExpressionEvaluator.Enhance(MaximaExpr.Parse("x^2")).ToString(), Is.EqualTo("x*x"));
        Assert.That(MaximaMetaExpressionEvaluator.Enhance(MaximaExpr.Parse("x^(1/2)")).ToString(), Is.EqualTo("sqrt(x)"));
        Assert.That(MaximaMetaExpressionEvaluator.Enhance(MaximaExpr.Parse("1/x^2")).ToString(), Is.EqualTo("1/(x*x)"));
        Assert.That(MaximaMetaExpressionEvaluator.Enhance(MaximaExpr.Parse("-a-b")).ToString(), Is.EqualTo("-(a+b)"));
        Assert.That(MaximaMetaExpressionEvaluator.Enhance(MaximaExpr.Parse("sec(t)")).ToString(), Is.EqualTo("1/cos(t)"));
    }
}
