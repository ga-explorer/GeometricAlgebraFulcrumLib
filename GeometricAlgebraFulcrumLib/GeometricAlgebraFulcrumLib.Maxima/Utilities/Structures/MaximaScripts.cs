#nullable enable

namespace GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;

/// <summary>
/// Maxima code that <see cref="MaximaConnection"/> runs when a session starts.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><c>display2d:false</c> and a huge <c>linel</c> make every result a single line of linear syntax.</item>
/// <item><c>keepfloat:true</c> stops rational simplification from turning floats into fractions, and
/// <c>ratprint:false</c> silences its messages.</item>
/// <item><c>gaful_simplify(e)</c>: <c>ratsimp</c>; then <c>trigsimp</c> when the result has trigonometric or
/// hyperbolic functions; then, when it has roots, factoring under each root (which turns
/// <c>sqrt(a^4+2*a^2*b^2+b^4)</c> into <c>b^2+a^2</c>) and <c>radcan</c>. The root steps can be very slow on
/// large expressions, so they run only while the expression's text is at most <c>gaful_rootlimit</c>
/// (1500) characters long. Each step is kept only when it makes the expression shorter. Used by <c>Simplify()</c> and by the scalar processor.</item>
/// <item><c>gaful_fullsimplify(e)</c>: tries <c>ratsimp</c>, <c>fullratsimp</c>, <c>factor</c>, <c>radcan</c>
/// and several <c>trigsimp</c>/<c>trigreduce</c> combinations and keeps the shortest result. This plays the
/// part of Mathematica's <c>FullSimplify</c>.</item>
/// <item><c>gaful_scsimp(e, eqs)</c>: simplifies using equations that are known to hold, such as
/// <c>u1^2+u2^2+u3^2 = 1</c>, by substituting each one with <c>ratsubst</c> and keeping the shorter result.
/// An equation whose left side is a sum is first solved for the sum's first term.</item>
/// </list>
/// Each step runs inside <c>errcatch</c>, so a step that fails leaves the expression unchanged.
/// </remarks>
public static class MaximaScripts
{
    /// <summary>The start-up code, as one line of Maxima statements ending in <c>$</c>.</summary>
    public const string Startup =
        "display2d:false$ linel:1000000$ keepfloat:true$ ratprint:false$ " +
        "gaful_size(e) := slength(string(e))$ " +
        "gaful_rootlimit: 1500$ " +
        "gaful_smaller(a, b) := if gaful_size(a) < gaful_size(b) then a else b$ " +
        "gaful_try(f, e) := block([r: errcatch(apply(f, [e]))], if r = [] then e else first(r))$ " +
        "gaful_hastrig(e) := not freeof(sin, cos, tan, sec, csc, cot, sinh, cosh, tanh, e)$ " +
        "gaful_hasroot(e) := block([s: string(e)], is(ssearch(\"sqrt\", s) # false or ssearch(\"^(\", s) # false))$ " +
        "gaful_rootsimp(x) := ratsimp(scanmap('factor, x))$ " +
        "gaful_simplify(e) := block([r: gaful_try('ratsimp, e)], " +
        "  if gaful_hastrig(r) then r: gaful_smaller(gaful_try('ratsimp, gaful_try('trigsimp, r)), r), " +
        "  if gaful_size(r) <= gaful_rootlimit and gaful_hasroot(r) then " +
        "    (r: gaful_smaller(gaful_try('gaful_rootsimp, r), r), r: gaful_smaller(gaful_try('radcan, r), r)), " +
        "  r)$ " +
        "gaful_fullsimplify(e) := block([best: gaful_simplify(e)], " +
        "  for f in ['ratsimp, 'fullratsimp, 'factor, 'radcan, 'gaful_rootsimp, " +
        "    lambda([x], ratsimp(trigsimp(x))), lambda([x], ratsimp(trigreduce(x))), " +
        "    lambda([x], trigsimp(trigreduce(x))), lambda([x], factor(trigsimp(x)))] do " +
        "    best: gaful_smaller(gaful_try(f, e), best), " +
        "  best)$ " +
        "gaful_solvedeq(q) := if not atom(lhs(q)) and op(lhs(q)) = \"+\" " +
        "  then (first(lhs(q)) = rhs(q) - (lhs(q) - first(lhs(q)))) else q$ " +
        "gaful_scsimp(e, eqs) := block([r: e, s], " +
        "  for q in eqs do (s: gaful_solvedeq(q), " +
        "    r: gaful_smaller(gaful_try(lambda([x], ratsimp(ratsubst(rhs(s), lhs(s), x))), r), r)), " +
        "  r)$ ";
}
