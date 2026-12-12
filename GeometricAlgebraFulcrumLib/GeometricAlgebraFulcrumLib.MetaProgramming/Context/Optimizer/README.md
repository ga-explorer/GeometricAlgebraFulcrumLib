# MetaContext optimization engine

This guide explains how a `MetaContext` is optimized for code generation: what the
optimizer does, in which order, why each step keeps the meaning of the code, and how
to use and extend the optimizer API.

Contents:

1. [Overview](#1-overview)
2. [Quick start](#2-quick-start)
3. [The data being optimized](#3-the-data-being-optimized)
4. [The graph optimizer pipeline](#4-the-graph-optimizer-pipeline)
5. [Symbolic simplification and the CAS cache](#5-symbolic-simplification-and-the-cas-cache)
6. [Options](#6-options)
7. [Optimization reports](#7-optimization-reports)
8. [Search-based post optimization](#8-search-based-post-optimization)
9. [Extending the engine](#9-extending-the-engine)
10. [Source map](#10-source-map)
11. [Tests and benchmarks](#11-tests-and-benchmarks)

## 1. Overview

A `MetaContext` records symbolic computations: parameters (inputs), numbers, and
computed variables, some of which are marked as outputs. Building a geometric
algebra expression in a context usually produces many small computed variables,
with duplicated sub-expressions, trivial operations (`x * 1`, `0 + y`) and values
that no output needs.

Optimization rewrites the computed variables into a short, ordered list of
assignments: intermediate (temporary) variables, followed by the outputs that use
them. The values of the outputs never change; only how they are computed does.

```
context.OptimizeContext()                     MetaContext.cs
  └─ MetaContextOptimizer.Process(context)    Optimizer/MetaContextOptimizer.cs
       └─ McGraphOptimizer.Process(...)       Optimizer/Graph/McGraphOptimizer.cs
            ├─ McDagBuilder                   hash-consed DAG + local rewrite rules
            └─ McDagLinearCombiner            linear term collection

Optional, slower, after OptimizeContext:
McOptMergeSearch.Run(context, metaheuristic, budget)   Optimizer/Search/
```

The engine has two layers:

- **The graph optimizer**, always used by `OptimizeContext`. It is deterministic and
  fast, and it calls the CAS at most once per distinct expression.
- **Search-based post optimization**, which is optional. A metaheuristic explores
  which intermediate variables to dissolve so the CAS can simplify larger
  expressions. It costs many optimizer runs, so it is meant for code that is
  generated once and run many times.

## 2. Quick start

```csharp
var context = new MetaContext();

// 1. Build: define parameters and computations, then mark outputs
var x = context["x"];
var y = context["y"];
// ... build expressions with the context's processors, then:
// result.SetAsOutput("r");

// 2. Optimize in place
context.OptimizeContext();
Console.WriteLine(context.LastOptimizationReport);

// 3. Optionally search for a cheaper version (returns a new context if it improved)
context = context.OptimizeContextWithSearch(
    new McOptEvolutionStrategy(),
    new McOptSearchBudget { MaxEvaluations = 200, MaxTime = TimeSpan.FromMinutes(2) },
    seed: 1
);

// 4. Generate code
context.SetComputedExternalNamesByOrder(index => $"temp{index}");
var composer = context.CreateContextCodeComposer(GaFuLLanguageServerBase.CSharpFloat64());
var code = composer.Generate();
```

Namespaces: `GeometricAlgebraFulcrumLib.MetaProgramming.Context` (context and
options), `...Context.Optimizer` (report), `...Context.Optimizer.Search` (search
framework), `...Context.Optimizer.Search.Algorithms` and
`...Context.Optimizer.Search.Problems`.

## 3. The data being optimized

| Element | Role in optimization |
|---|---|
| Parameter variable | An input. Never changed. A leaf of the DAG. |
| Number | A literal (`2`, `0.5`) or a symbolic number (`Pi`). Literals can be folded; symbolic numbers never are. |
| Computed variable | A name for an expression (`RhsExpression`). It is either an **output**, which is kept with its name, or an **intermediate** variable, which may be removed, merged or replaced by new temps. |
| `ComputationOrder` | The order in which computed variables are evaluated in generated code. Every variable is computed after the variables it reads. |
| `ComputationsCount` | The cost measure. Each composite node with n arguments counts n - 1, so an n-ary sum costs n - 1 and a negation or a one-argument function is free. `MetaContext.ComputationsCount` is the sum over all computed variables. |

Expressions are trees of composite nodes (functions such as `Plus`, `Times`,
`Subtract`, `Negative`, `Divide`, `Power`, `Sin`) over atomic leaves.

## 4. The graph optimizer pipeline

`McGraphOptimizer` runs eight stages. Each one is timed and reported (section 7).

| # | Stage | What it does | CAS calls |
|---|---|---|---|
| 1 | Dead-code elimination | Keeps only computed variables that outputs depend on | none |
| 2 | Simplify RHS expressions | Simplifies each live variable's RHS once; other variables are opaque symbols | at most one per distinct expression (memoized) |
| 3 | Lift to DAG | Inlines variables into a hash-consed DAG: copy propagation, common sub-expression elimination, constant folding, algebraic identities, sign normalization | none |
| 4 | Combine linear sub-expressions | Collects like terms across sums, differences, negations and integer multiples when that saves operations | none |
| 5 | Reshape to binary operations | Three-address mode only | none |
| 6 | Lower and schedule | Chooses temps, rebuilds the computed variables, orders them | none |
| 7 | Refine final expressions | Asks the CAS for a cheaper form of each final RHS and keeps it only if it is cheaper | at most one per distinct expression (memoized) |
| 8 | Finalize | Rebuilds dependency data, computation order and temp numbering | none |

### Stage 1: dead-code elimination

Starting from the output variables, the optimizer follows RHS references and marks
every computed variable it reaches. All other variables are ignored by the later
stages and disappear from the context in stage 6. No CAS call is ever made for dead
code.

### Stage 2: symbolic simplification

Each live computed variable's RHS is simplified once with the context's symbolic
evaluator (AngouriMath by default, Mathematica when configured). Computed variables
that hold a plain number are substituted first, so the CAS can fold them. Other
variables are treated as opaque symbols, which keeps each CAS call small. Results
are memoized (section 5), and a RHS already marked as simplified is skipped. With
`SimplifyLowLevelRhsValues = false`, this stage does nothing.

### Stage 3: lifting into a hash-consed DAG

Every live variable's RHS is converted into nodes of a directed acyclic graph
(`McDagNode`). Computed variables are replaced by the node of their RHS (copy
propagation). Nodes are created by `McDagBuilder`, which guarantees that
structurally equal expressions are the same node object:

- Each node has a key: `#text` for numbers, `$name` for parameters, and
  `F:Head(id1, id2, ...)` for composites. When a key already exists, its node is
  reused.
- For `Plus` and `Times` the argument ids are sorted in the key, so `a*b` and `b*a`
  are one node.

Common sub-expression elimination is therefore a by-product of construction: an
expression used in several places is one node with several parents.

Before a node is created, local rewrite rules are applied to it. Because arguments
are created first, the rules always see already-simplified arguments:

| Head | Rules |
|---|---|
| Plus | Drop zeros and fold literals. If any term is negated, build `Subtract(Plus(positive), Plus(negated))`, or `Negative(Plus(negated))` when all terms are negated. |
| Times | A zero factor gives 0. Negations are pulled out, and an odd count negates the product. Fold literals, drop 1, and rewrite `(-1) * x` as `-x`. |
| Subtract | `x - x = 0`, `x - 0 = x`, `0 - x = -x`, `a - (-b) = a + b`, fold literals |
| Negative | `-(-x) = x`, `-(a - b) = b - a`, fold literals |
| Divide | `x / 1 = x`, fold literals |
| Power | `x ^ 1 = x`, `x ^ 0 = 1`, fold literals |
| Inverse | fold literals |

Constant folding happens only when `PropagateConstants` is true. It uses IEEE double
arithmetic, exactly like the generated code would at run time, and it is skipped
when the result is not finite. Symbolic numbers such as `Pi` are never folded. The
rules `x * 0 = 0` and `x - x = 0` follow the CAS; they differ from IEEE arithmetic
only when `x` is infinite or NaN.

### Stage 4: linear combination

`McDagLinearCombiner` treats `Plus`, `Subtract`, `Negative` and `Times[k, x]` (with
an integer literal `k`) as linear nodes. For each linear node it expands the
children into one linear combination `c0 + c1*x1 + c2*x2 + ...` with exact integer
coefficients, and collects like terms.

Two attempts are made per node:

1. Expand only children that have a single use. No work is ever duplicated.
2. Also expand shared children. Their operations are still needed by their other
   users, so this pays off only when terms cancel. For example, `(x + y) - y`
   becomes `x` even though `x + y` is still used elsewhere.

The better attempt is kept, and only if it saves at least one operation. The result
is rebuilt in the same sign-normalized form as stage 3. Expansion gives up beyond 64
distinct terms or when a coefficient reaches 2^31. This stage runs when
`CombineLinearSubExpressions` is true.

### Stage 5: reshaping to binary operations

In three-address mode (`ReduceLowLevelRhsSubExpressions = true`), n-ary sums and
products are rewritten into left-associative binary chains, so that each temp holds
one operation. The chains are built through the builder, so shared prefixes are
reused.

### Stage 6: lowering and scheduling

The DAG is converted back into computed variables. For every composite node, the
optimizer decides whether it gets its own temp variable ("materialized") or is
written inline into its user:

- A cheap node (a negated leaf, or a function without arguments) is always inline.
- A node used two or more times, by parents or by outputs, gets a temp.
- In three-address mode, a used node that has a composite argument also gets a
  temp. Operations over leaves only, like `a * b`, stay inline in their single user.

Outputs are emitted cheapest first (lowest DAG height), or in definition order when
`FixOutputComputationsOrder` is set. Before each output, the temps it needs are
emitted in post-order, so every temp is defined just before its first use and always
before it is read. Output variables keep their identity and names; intermediate
variables are replaced by new temps.

### Stage 7: CAS refinement

When `RefineFinalExpressionsWithCas` and `SimplifyLowLevelRhsValues` are both true,
each final RHS with at least two operations is simplified once more by the CAS. The
CAS result is kept only if it needs fewer operations. This catches factorizations
that only become visible after CSE and linear combination.

### Stage 8: finalization

`McOptDependencyUpdate` rebuilds the dependency data (which variables read which),
the computation levels and the computation order, and the temps are numbered for
naming. This stage never calls the CAS.

### Why the result is equivalent

Every stage either removes unused code (stage 1), applies an algebraic identity
(stages 2, 3, 4 and 7), or changes only where a value is stored (stages 3, 5, 6 and
8). Copy propagation and CSE compute the same value in fewer places. Constant
folding uses the same arithmetic as the generated code. The unit tests check this
numerically on random inputs for every scenario, mode and evaluator (section 11).

## 5. Symbolic simplification and the CAS cache

The CAS is by far the most expensive part of the engine, so every CAS request goes
through `MetaContext.SimplifyExpression(expr)` and the context's
`SimplificationCache` (`MetaExpressionSimplificationCache`):

- Results are keyed by the expression's text, which is exactly what the CAS sees,
  so each expression is simplified at most once.
- Atomic expressions are never sent to the CAS.
- A computed variable remembers when its RHS is already simplified
  (`IsRhsExpressionSimplified`), so repeated requests cost nothing until the RHS
  changes.
- The cache is cleared automatically when the evaluator type changes.
- Copies made by `GetContextCopy()` share their source's cache. A result produced in
  another context is rebound to the requesting context by symbol name. This is safe
  because the CAS treats variables as opaque symbols, so a simplification result is
  valid whatever the variables mean. If a symbol is missing from the requesting
  context, the request is treated as a cache miss.
- `SimplifyLowLevelRhsValues = false` disables the CAS entirely.
- `SimplificationCache.IsEnabled = false` sends every request to the CAS, which is
  useful to measure raw CAS usage.
- Statistics: `RequestCount`, `HitCount`, `ReboundHitCount`, `CasCallCount` and
  `CasTime`. `ToString()` prints them.

AngouriMath sometimes returns a result with a domain condition, such as
`1 - 1 / (1 + z) provided not z = 0`. The converter keeps the expression part, which
equals the input wherever the input is defined.

## 6. Options

All options are in `context.ContextOptions` (`MetaContextOptions`).

| Option | Default | Effect on optimization |
|---|---|---|
| `SimplifyLowLevelRhsValues` | `true` | Use the CAS at all (stages 2 and 7, and while building) |
| `PropagateConstants` | `true` | Fold arithmetic on literal numbers (while building and in stage 3) |
| `CombineLinearSubExpressions` | `true` | Run stage 4 |
| `ReduceLowLevelRhsSubExpressions` | `false` | Three-address code: run stage 5 and materialize every operation over operations |
| `RefineFinalExpressionsWithCas` | `true` | Run stage 7 |
| `FixOutputComputationsOrder` | `false` | Emit outputs in definition order instead of cheapest first |

## 7. Optimization reports

`OptimizeContext()` stores a `MetaContextOptimizationReport` in
`context.LastOptimizationReport`.

| Member | Meaning |
|---|---|
| `Stages` | Each stage's name, elapsed time, CAS calls and details (node counts, rewrites, temps) |
| `ComputedVariablesBefore`, `ComputedVariablesAfter`, `IntermediateVariablesAfter` | Variable counts |
| `ComputationsCountBefore`, `ComputationsCountAfter` | Operation counts |
| `CasCalls`, `CasCacheHits` | CAS usage during the run |
| `TotalTime` | Sum of the stage times |

`ToString()` prints a readable summary. This is the report for the Rotor3D test
scenario with AngouriMath:

```
Optimizer: Graph
  Computed variables: 63 -> 10 (6 temps)
  Computations count: 82 -> 41
  CAS calls: 11 (cache hits: 0)
  Total time: 38.4 ms
    - Dead-code elimination: 1.4 ms, 0 CAS calls; 29 live, 34 dead computed variables
    - Simplify RHS expressions (CAS, memoized): 0.5 ms, 1 CAS calls; 29 expressions
    - Lift to DAG (CSE, constant folding, identities): 13.9 ms, 0 CAS calls; 62 nodes, 8 shared, 0 folds, 12 identities, cost 45
    - Combine linear sub-expressions: 6.7 ms, 0 CAS calls; 0 sums rewritten, 0 operations saved, cost 45
    - Lower and schedule: 10.3 ms, 0 CAS calls; 6 temps, 4 outputs
    - Refine final expressions (CAS, memoized): 0.5 ms, 10 CAS calls; 0 expressions improved
    - Finalize dependencies and naming: 5.2 ms, 0 CAS calls
```

## 8. Search-based post optimization

### The idea

The graph optimizer simplifies each variable's RHS on its own. Sometimes the CAS can
do better when it sees a larger expression: dissolving an intermediate variable
(inlining it into the variables that read it) can expose cancellations or
factorizations across the old variable boundary. Choosing which variables to
dissolve is a combinatorial problem, so it is solved by search.

### The framework

The framework separates **what** is searched from **how** it is searched:

```
IMcOptSearchProblem<TState>   the search space and the cost
IMcOptMetaheuristic           the search strategy
McOptSearchSession<TState>    bookkeeping shared by both
McOptSearchBudget             stopping rules
McOptSearch.Run(problem, metaheuristic, budget, seed) -> McOptSearchResult<TState>
```

**`IMcOptSearchProblem<TState>`** owns the representation. States are treated as
immutable values.

| Member | Contract |
|---|---|
| `Name` | Used in reports |
| `CreateInitialState()` | The starting point, normally the unchanged input |
| `CreateRandomState(random)` | For population methods and restarts |
| `Mutate(state, random, strength)` | A varied copy. Strength 0 asks for the smallest move (a neighbor); larger values in (0, 1] ask for larger jumps. |
| `Crossover(a, b, random)` | Combines two parents into one child |
| `GetStateKey(state)` | A canonical key; equal keys must mean equal cost. Used for memoization. |
| `Evaluate(state)` | The cost to minimize; infinity for infeasible states |

**`IMcOptMetaheuristic`** has a `Name` and one method, `Run(session)`. It proposes
states, scores them with `session.Evaluate`, and returns when `session.IsFinished`
is true.

**`McOptSearchSession<TState>`** handles everything else:

- **Memoization:** `Evaluate` answers repeated states from a memo, without using the
  budget.
- **Budget:** `IsFinished` becomes true at the first limit reached, and `StopReason`
  says which one. `Progress` (0 to 1) gives the fraction of the budget used, for
  schedules such as annealing.
- **Best tracking:** `BestState`, `BestCost`, and `History` (the convergence curve).
- **Failures:** an evaluation that throws is counted in `FailedEvaluationCount` and
  scored as infinite cost.
- **`MutateToUnknown(state, strength)`:** mutates, preferring states that were not
  evaluated yet. When every nearby state is known, it raises the strength step by
  step, so local search escapes visited neighborhoods.
- **`Random`:** the only source of randomness, so runs are reproducible for a seed.

**`McOptSearchBudget`**:

| Property | Default | Meaning |
|---|---|---|
| `MaxEvaluations` | 200 | Distinct states evaluated |
| `MaxTime` | none | Wall clock limit. A single CAS call cannot be interrupted, so a run can overshoot by one evaluation. |
| `TargetCost` | none | Stop when this cost is reached |
| `MaxEvaluationsWithoutImprovement` | none | Stagnation limit |
| `MaxRequestsFactor` | 20 | Safety limit on evaluation requests (memoized ones included), as a multiple of `MaxEvaluations` |

**`McOptSearchResult<TState>`** holds the initial and best states and costs, the
evaluation, memo and failure counts, the elapsed time, the stop reason, the seed and
the history. `BestCost` is never above `InitialCost`, because the initial state is
always evaluated first.

### Metaheuristics

| Class | Description | Main parameters (defaults) |
|---|---|---|
| `McOptRandomSearch` | Independent random states. The baseline every method should beat. | none |
| `McOptHillClimbing` | Accepts equal or better neighbors, and restarts near the best state after a run of rejections | `RestartAfterRejections` (50), `RestartStrength` (0.1) |
| `McOptEvolutionStrategy` | (μ+λ) or (μ,λ) evolution strategy. Ties go to children, which allows drift across plateaus. **The default.** | `Mu` (1), `Lambda` (4), `PlusSelection` (true), `MutationStrength` (0) |
| `McOptGeneticAlgorithm` | Generational GA with tournament selection, crossover, mutation and elitism | `PopulationSize` (16), `TournamentSize` (2), `CrossoverRate` (0.8), `MutationRate` (1), `EliteCount` (2) |
| `McOptSimulatedAnnealing` | The start temperature is calibrated from sampled uphill moves, cooling is geometric and driven by `Progress`, and it restarts from the best state | `InitialAcceptance` (0.5), `FinalTemperatureRatio` (1e-3), `CalibrationSamples` (10), `RestartAfterMoves` (100) |
| `McOptLateAcceptanceHillClimbing` | Accepts a candidate that is no worse than the current cost or the cost L steps ago | `HistoryLength` (20) |

### The merge selection problem

`McOptMergeSelectionProblem` is the concrete search space:

- **State:** a `McOptBitVector` with one bit per intermediate variable of the
  optimized base context. Bit i means "dissolve intermediate variable i".
- **Decoding** (`Decode` and `TryDecode`): copy the base context, inline all the
  selected variables (`MetaContext.TryRemoveIntermediateVariables`), simplify each
  affected RHS once with the CAS, then run `OptimizeContext()` again, which rebuilds
  the shared sub-expressions. Every state is decoded from an untouched copy, so every
  state is reachable and every move can be undone. The base context is never
  modified.
- **Size cap:** states whose inlined expressions exceed `MaxInlinedRhsComputations`
  (default 48) are rejected with infinite cost before any CAS call, because CAS time
  grows very quickly with expression size.
- **Operators:** strength 0 flips exactly one bit; otherwise each bit flips with
  probability `max(strength, 1/n)`. Random states set each bit with probability
  `RandomStateDensity` (0.2). Crossover is uniform.
- **Cost:** a `McOptCostFunction`. `ComputationsCount` is the default and
  `IntermediateVariablesCount` is also provided. `McOptCostFunction.Create(name,
  func)` builds a custom one, for example a weighted count that charges divisions
  more than additions.

### Entry points

```csharp
// Optimize in place, then search; returns a new context only if it improved
MetaContext best = context.OptimizeContextWithSearch(metaheuristic, budget, seed);

// On an already optimized context, with statistics
McOptMergeSearchResult r = McOptMergeSearch.Run(context, metaheuristic, budget, seed, costFunction);
Console.WriteLine(r.Search);       // costs, evaluations, memo hits, stop reason
MetaContext bestContext = r.BestContext;

// Fully generic
var problem = new McOptMergeSelectionProblem(context) { MaxInlinedRhsComputations = 32 };
var result = McOptSearch.Run(problem, new McOptSimulatedAnnealing(), McOptSearchBudget.Evaluations(300), seed: 7);
var decoded = problem.Decode(result.BestState);
```

### Choosing a budget

Each evaluation costs one context copy, a few CAS calls (memoized across the whole
search) and one optimizer run. Small contexts take milliseconds per evaluation;
large CGA contexts with AngouriMath can take seconds. Set `MaxTime` for large
contexts. With AngouriMath and 100 evaluations, the RotateVector3D test scenario
drops from 160 to 125 operations, while Rotor3D is already optimal for this search
space.

## 9. Extending the engine

### A new metaheuristic

```csharp
public sealed class MyTabuSearch : IMcOptMetaheuristic
{
    public string Name => "Tabu search";

    public void Run<TState>(McOptSearchSession<TState> session)
    {
        var current = session.InitialState;

        while (!session.IsFinished)
        {
            var candidate = session.MutateToUnknown(current);
            var cost = session.Evaluate(candidate);
            // ... acceptance rule ...
        }
    }
}
```

Use only `session.Random`, always evaluate through the session (it memoizes and
counts), and return when `session.IsFinished` is true. Add the class to
`MetaContextSearchTests.Metaheuristics()`: it is then tested automatically for
budget, memoization, reproducibility and numeric equivalence, and it is included in
the `CompareMetaheuristics` benchmark.

### A new search space

Implement `IMcOptSearchProblem<TState>`; every metaheuristic works on it unchanged.
Ideas include which sub-expressions to factor, operand orders for floating-point
accuracy, and which outputs to compute through shared temps. Keep `Evaluate` free of
side effects on shared state, and make `GetStateKey` canonical.

### A new graph rewrite rule

Add it to `McDagBuilder.TryRewrite` or to the head-specific `TryRewrite*` method.
A rule must keep the value for all finite inputs, must return only nodes built
through the builder, and must terminate: each rule should make the expression
smaller or more canonical. Return the result through `Identity(...)` or
`Folded(...)` so it is counted in the report.

### A new pipeline stage

Add a private method to `McGraphOptimizer` that transforms `_roots` (the output
nodes), and register it in `BeginProcessing` with `_report.RunStage(...)`. Stages
between lifting (3) and lowering (6) work on the DAG and should not call the CAS. If
one must, it should go through `Context.SimplifyExpression` so the cache applies.

## 10. Source map

Paths are relative to `GeometricAlgebraFulcrumLib.MetaProgramming/Context/`.

| File | Contents |
|---|---|
| `MetaContext.cs` | `OptimizeContext`, `OptimizeContextWithSearch`, `SimplifyExpression`, `SimplificationCache`, `LastOptimizationReport`, `GetContextCopy`, `TryRemoveIntermediateVariables` |
| `MetaContextOptions.cs` | Options (section 6) |
| `Expressions/Evaluators/MetaExpressionSimplificationCache.cs` | CAS cache (section 5) |
| `Optimizer/MetaContextOptimizer.cs` | Entry point; creates the report |
| `Optimizer/MetaContextOptimizationReport.cs` | Report (section 7) |
| `Optimizer/McOptDependencyUpdate.cs` | Rebuilds dependency data and computation order |
| `Optimizer/Graph/McGraphOptimizer.cs` | The pipeline (section 4) |
| `Optimizer/Graph/McDagNode.cs` | DAG node |
| `Optimizer/Graph/McDagBuilder.cs` | Hash-consing and rewrite rules |
| `Optimizer/Graph/McDagLinearCombiner.cs` | Linear combination |
| `Optimizer/Search/*.cs` | Search framework (section 8) |
| `Optimizer/Search/Algorithms/*.cs` | Metaheuristics |
| `Optimizer/Search/Problems/*.cs` | `McOptBitVector`, `McOptMergeSelectionProblem` |
| `Optimizer/McOptEvaluateCodeBlock.cs` | Numeric evaluation helper used by `Evaluation/`; not part of optimization |

## 11. Tests and benchmarks

The project `GeometricAlgebraFulcrumLib.MetaProgramming.UnitTests` contains:

- `MetaContextOptimizerTests`, which checks that optimized contexts compute the same
  output values as the unoptimized computations on random inputs. It covers every
  scenario, with and without the CAS (AngouriMath), in default and three-address
  modes. It also checks specific rewrites, that the CAS is called at most once per
  distinct expression, and that the CAS cache does not change the result.
- `MetaContextSearchTests`, which checks every metaheuristic on a toy problem
  (budget, memoization, reproducibility, convergence) and on the merge selection
  problem (the base context stays untouched, and every decoded best context is
  equivalent). It also checks that context copies share the CAS cache.
- Benchmarks (category `Benchmark`):
  - `CompareOptimizers` writes a table of temps, operations, CAS calls and time per
    scenario to the file in `GAFUL_OPTIMIZER_BENCHMARK_OUTPUT`.
  - `DumpGeneratedCode` writes the generated code of each scenario to the folder in
    `GAFUL_OPTIMIZER_CODE_OUTPUT`.
  - `CompareMetaheuristics` (explicit) compares the metaheuristics under the same
    budget. It reads `GAFUL_SEARCH_BENCHMARK_SCENARIOS`, `_BUDGET`, `_SECONDS`,
    `_SEEDS` and `_ALGORITHMS`, and writes to `GAFUL_SEARCH_BENCHMARK_OUTPUT`.

```
dotnet test GeometricAlgebraFulcrumLib.MetaProgramming.UnitTests
dotnet test GeometricAlgebraFulcrumLib.MetaProgramming.UnitTests --filter "Name=CompareMetaheuristics"
```
