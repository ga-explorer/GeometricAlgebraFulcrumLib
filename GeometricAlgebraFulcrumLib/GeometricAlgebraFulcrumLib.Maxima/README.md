# Maxima support in GA-FuL

`GeometricAlgebraFulcrumLib.Maxima` lets GA-FuL use [Maxima](https://maxima.sourceforge.io), the free
computer algebra system, wherever it used Wolfram Mathematica. It sits next to the Mathematica project
and the built-in AngouriMath support; nothing in them changes.

It gives you:

| Use | Mathematica | Maxima |
|---|---|---|
| Symbolic scalars for every algebra (GA, linear algebra, polynomials, ...) | `ScalarProcessorOfWolframExpr` | `ScalarProcessorOfMaximaExpr` |
| Expression type | `Wolfram.NETLink.Expr` | `MaximaExpr` |
| Expression factory | `Mfs.Plus[a, b]` | `Mxs.Plus[a, b]` |
| Session | `MathematicaInterface.DefaultCas` | `MaximaInterface.DefaultCas` |
| Code optimizer CAS | `context.AttachMathematicaExpressionEvaluator()` | `context.AttachMaximaExpressionEvaluator()` |
| Text and LaTeX output | `TextComposerExpr`, `LaTeXComposerOfWolframExpr` | `TextComposerOfMaximaExpr`, `LaTeXComposerOfMaximaExpr` |
| Multivector helpers | `XGaMathematicaUtils`, `LinMathematicaUtils`, `ComplexAlgebraMathematicaUtils` | `XGaMaximaUtils`, `LinMaximaUtils`, `ComplexAlgebraMaximaUtils` |

The project's `Samples` folder holds the Mathematica project's samples, ported to Maxima.

## Installing Maxima

* Linux: `sudo apt install maxima` (or your distribution's package).
* Windows: the installer from <https://maxima.sourceforge.io/download.html>.
* macOS: `brew install maxima`.

The library finds Maxima from the `MAXIMA_PATH` environment variable (the full path of the executable),
then `maxima` on the `PATH`, then, on Windows, the installer's default `C:\maxima-*\bin\maxima.bat`.
Tested with Maxima 5.47 on SBCL.

## Quick start

```csharp
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Generic.Processors;
using GeometricAlgebraFulcrumLib.Maxima.Algebra;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;

// Expressions
var e = "(x + y)^2 - x^2".ParseExpr().Simplify();   // y^2+2*x*y
var s = Mxs.Sin[e].Simplify();                  // ratsimp + trigsimp
var f = "2*sin(t)*cos(t)".ParseExpr().FullSimplify();   // sin(2*t)
var d = f.DifferentiateScalar("t");             // 2*cos(2*t)
var v = "sqrt(2)*%pi".ToExpr().ToNumber();      // 4.442882938158366
var tex = f.ToLaTeX();                          // \sin \left(2\,t\right)

// Geometric algebra with symbolic scalars
var processor = XGaProcessor<MaximaExpr>.CreateEuclidean(ScalarProcessorOfMaximaExpr.Instance);
var a = processor.Vector("a1", "a2", "a3");
var b = processor.Vector("b1", "b2", "b3");
var ab = a.Gp(b);                               // each scalar computed and simplified by Maxima
```

For code generation, attach Maxima to a `MetaContext` before building the computations:

```csharp
var context = new MetaContext();
context.AttachMaximaExpressionEvaluator();
```

## How it works

### The session

`MaximaConnection` starts `maxima --very-quiet --disable-readline` as a child process on first use and
talks to it over standard input and output. At start-up it switches Maxima to one-line output
(`display2d:false`, a very large `linel`), sets `keepfloat:true` and `ratprint:false`, and defines a
few helper functions (see `MaximaScripts`). Each request is sent as

```
(gaful_r: errcatch(EXPR), if gaful_r = [] then print("GAFUL_ERROR") else print(string(first(gaful_r))), print("GAFUL_END"))$
```

so every request gives exactly one result line, or Maxima's error message and a `MaximaException`. A
request takes well under a millisecond of overhead, so the cost is Maxima's own work.

* Requests are serialized, so one session can be shared by threads.
* A request with no answer within `Timeout` (default 2 minutes) restarts the session and throws. The
  usual cause is Maxima stopping to ask a question such as "Is x positive, negative or zero?". Answer it
  in advance with `MaximaInterface.DefaultCas.Assume("x > 0")`.
* Assumptions and declarations are replayed when a session restarts.
* Set `MaximaInterface.DefaultCas.Connection.Log = Console.Out` to see every request and answer.

### Expressions

`MaximaExpr` is an immutable tree: integers (arbitrary size), floats, symbols, strings, and calls. Calls
keep Maxima's own operator names (`+`, `*`, `-`, `/`, `^`, `=`, `and`, ...), lists use the head `[`,
and subscripted variables such as `u[1]` use the head `[]`. A Pratt parser reads Maxima's output back
with Maxima's binding powers, and `ToString()` writes Maxima syntax with only the parentheses needed.
Two expressions are equal when their text is equal.

Building an expression doesn't evaluate it. `"text".ToExpr()` evaluates text unless it is a single
number or symbol, matching Mathematica's `ToExpr`; `"text".ParseExpr()` only parses. `Evaluate()`,
`Simplify()`, `FullSimplify()`, `Expand()`, `TrigReduce()` and the other extension methods in
`MaximaUtils` send the expression to Maxima.

### Simplification

| Method | Maxima | Notes |
|---|---|---|
| `Evaluate()` | the expression itself | Maxima's automatic simplification only |
| `Simplify()` | `gaful_simplify` | `ratsimp`; then `trigsimp` if there are trig or hyperbolic functions; then, for expressions with roots up to 1500 characters long, factoring under each root and `radcan`. A step is kept only if it shortens the result. |
| `FullSimplify()` | `gaful_fullsimplify` | Tries `ratsimp`, `fullratsimp`, `factor`, `radcan`, root factoring and several `trigsimp`/`trigreduce` combinations, and keeps the shortest result. The counterpart of Mathematica's `FullSimplify`, and much slower than `Simplify`. |

Both accept assumptions, for example
`expr.FullSimplify("a > 0 and u1^2 + u2^2 + u3^2 = 1".ParseExpr())`:

* Facts (`a > 0`, `notequal(b, 0)`, `declare(t, real)`) are given to Maxima's `assume` inside a temporary
  context that is removed afterwards.
* Equations are applied with `ratsubst`. An equation whose left side is a sum is solved for its first
  term, so `u1^2 + u2^2 + u3^2 = 1` replaces `u1^2` with `1 - u2^2 - u3^2`, and the shorter result is kept.

`MaximaInterface.DefaultCas.SetGlobalAssumptions(...)` does the same for every later simplification,
like setting `$Assumptions` in Mathematica.

Maxima treats symbols as real unless told otherwise, so Mathematica assumptions such as
`Element[x, Reals]` aren't needed and were dropped from the samples.

### The scalar processor

`ScalarProcessorOfMaximaExpr` implements `ISymbolicScalarProcessor<MaximaExpr>`, so every algebra in
the library can compute with Maxima scalars. Each operation builds the expression, sends it to Maxima,
and parses the simplified answer:

* `SimplificationMode` picks the simplifier: `Evaluate` (fastest), `Simplify` (default) or
  `FullSimplify`. `SimplificationFunc` replaces it with any function.
* Adding zero, multiplying by zero or one, and negating numbers are answered without Maxima.
* Results are memoized by the request's text (up to `CacheCapacity` entries), so repeated operations,
  which are common in multivector products, cost one dictionary lookup. Call `ClearCache()` after
  changing global assumptions.
* Comparisons such as `IsZero()` or `IsNegative()` use `ToFloat64`, which asks Maxima for
  `float(ev(e, numer))` and gives `NaN` for expressions with free symbols.

### The code optimizer

`MaximaMetaExpressionEvaluator` implements `IMetaExpressionEvaluator<MaximaExpr>`.

* `Simplify` runs `gaful_simplify` and converts the result back.
* `Enhance` runs `expand(gaful_simplify(e))`, then rewrites the result into forms that are cheap to
  compute: `x^2` and `x^3` become products, `x^(1/2)` becomes `sqrt(x)`, negative powers become
  divisions, `sec`, `csc` and `cot` become divisions, and `-a-b` becomes `-(a+b)`.
* `EvaluateToFloat64` uses `float(ev(e, numer))`.

The converters map meta functions to Maxima names and back: `Plus`/`Times`/`Subtract`/`Divide`/`Minus`
to the operators, `Sqrt`, `Exp`, `Log` (natural), `Log2` and `Log10` (as divided logarithms), `Abs`,
`Sign` (`signum`), `UnitStep` (`unit_step`), trigonometric and hyperbolic functions, `ArcCos`/`ArcSin`/
`ArcTan` (`acos`/`asin`/`atan`), and the two-argument `ArcTan[x, y]` to Maxima's `atan2(y, x)`. `Pi` and
`E` become `%pi` and `%e`. Any other meta function is kept as an unevaluated Maxima call with the same
name, and comes back unchanged.

The optimizer equivalence tests in `GeometricAlgebraFulcrumLib.MetaProgramming.UnitTests` run every
scenario with Maxima too (skipped when Maxima isn't installed).

## Moving code from Mathematica

The samples were ported with these rules, which also apply to your own code:

| Mathematica | Maxima |
|---|---|
| `using Wolfram.NETLink;` | remove; add `using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;` |
| `Expr` | `MaximaExpr` |
| `Mfs.X[...]` | `Mxs.X[...]` (same names; `Mxs.D[f, {t, n}]`, `Mxs.ArcTan[x, y]` and `Mxs.Log[b, x]` take Mathematica's argument order) |
| `"Subscript[u, 1]"` | `"u[1]"` |
| `"\[Theta]"` | `"theta"` (Maxima writes Greek names as Greek letters in LaTeX) |
| `"Sqrt[2]"`, `"Cos[t]"` | `"sqrt(2)"`, `"cos(t)"` |
| `Pi`, `E`, `I` | `%pi`, `%e`, `%i` |
| `a == b`, `a && b` | `a = b`, `a and b` |
| `Element[x, Reals]` | nothing (symbols are real by default) |
| `Mfs.ToRadicals[e]` | `e` (Maxima's solvers already answer in radicals) |
| `MathematicaInterface.DefaultCas.SetGlobalAssumptions(e)` | `MaximaInterface.DefaultCas.SetGlobalAssumptions(e)` |
| `context.AttachMathematicaExpressionEvaluator()` | `context.AttachMaximaExpressionEvaluator()` |

Mathematica's `HilbertTransform` has no Maxima counterpart, so `HilbertTransformScalars` wasn't ported.

## Running the samples

```
cd GeometricAlgebraFulcrumLib.Maxima
dotnet run -- list                                    # list the samples
dotnet run -- SymbolicRotorsSample.Example6           # run one (a class name runs all of its samples)
dotnet run -- all                                     # run everything and print a summary
dotnet run -- SymbolicRotorsSample --log              # also print every Maxima request
```

Samples that write files put them under `GAFUL_SAMPLES_OUTPUT`, or `gaful-maxima-samples` in the
temporary folder.
