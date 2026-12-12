# MetaContext optimizer

`MetaContext.OptimizeContext()` turns the computations recorded in a `MetaContext`
into a short, ordered list of temp and output assignments for code generation.

```
MetaContext.OptimizeContext()
  └─ MetaContextOptimizer.Process()           (Optimizer/MetaContextOptimizer.cs)
       ├─ McGraphOptimizer                     (Optimizer/Graph, default)
       └─ MetaContextLegacyOptimizer           (Optimizer/Legacy, ContextOptions.UseLegacyOptimizer = true)
```

After each run, `context.LastOptimizationReport` describes the stages that ran,
their duration, the CAS calls they made and how the code changed.

## Graph optimizer pipeline

| # | Stage | What it does | CAS calls |
|---|---|---|---|
| 1 | Dead-code elimination | Keeps only computed variables that outputs depend on | none |
| 2 | Simplify RHS expressions | Simplifies each live variable's RHS once; other variables are opaque symbols | at most one per distinct expression, memoized |
| 3 | Lift to DAG | Inlines variables into a hash-consed DAG (`McDagBuilder`): copy propagation, common sub-expression elimination (commutative-aware), constant folding, algebraic identities, sign normalization | none |
| 4 | Combine linear sub-expressions | Merges sums/differences/negations/integer multiples and collects like terms when that saves operations (`McDagLinearCombiner`) | none |
| 5 | Reshape to binary operations | Three-address mode only (`ReduceLowLevelRhsSubExpressions`) | none |
| 6 | Lower and schedule | Temps for nodes used more than once, everything else inlined; outputs ordered as before, each preceded by the temps it needs | none |
| 7 | Refine final expressions | Optional (`RefineFinalExpressionsWithCas`): CAS-simplifies each final RHS, keeps it only if cheaper | at most one per distinct expression, memoized |
| 8 | Finalize | Dependency data, computation order, temp naming | none |

### DAG rewrite rules (stage 3)

Applied bottom-up while nodes are created, so every node is already normalized:

- Constant folding of `+ - * / ^` and inverse on literal numbers, in IEEE double
  arithmetic exactly like the generated code (only if `PropagateConstants`).
- `x + 0`, `x * 1`, `x * 0`, `x - 0`, `0 - x`, `x - x`, `x / 1`, `x ^ 1`, `x ^ 0`,
  `-(-x)`, `(-1) * x`, `-(a - b)`, `a - (-b)`.
- Sign normalization: `a + (-b) => a - b`, `(-a) + (-b) => -(a + b)`,
  `(-a) * b => -(a * b)`.
- `Plus` and `Times` arguments are compared as multisets, so `a*b` and `b*a` are one node.

Symbolic numbers (Pi, E) are never folded. Rules like `x * 0 => 0` and `x - x => 0`
follow the CAS (they differ from IEEE only when `x` is infinite or NaN).

## CAS call reduction

- `MetaContext.SimplificationCache` memoizes `Simplify` results by expression text
  (the exact text sent to the CAS) and never sends atomic expressions to the CAS.
- A computed variable remembers that its RHS is already simplified
  (`IsRhsExpressionSimplified`), so repeated requests (for example every time it is used
  as an operand during construction) cost nothing until its RHS changes.
- `McOptDependencyUpdate` no longer simplifies all RHS expressions on every call;
  only the legacy pipeline still does that (`ProcessWithSimplification`).
- `MetaContextOptions.SimplifyLowLevelRhsValues = false` now actually disables CAS
  simplification (the option existed before but was not used).
- Set `context.SimplificationCache.IsEnabled = false` to measure raw CAS usage.
- Copies made by `GetContextCopy()` share their source's cache. A hit produced in
  another context is rebound by symbol name (CAS simplification treats variables as
  opaque symbols, so the result is valid in any context).

## Options

| Option | Default | Effect |
|---|---|---|
| `UseLegacyOptimizer` | `false` | Use the original pipeline (kept for A/B comparison) |
| `ReduceLowLevelRhsSubExpressions` | `false` | Three-address code: one operation per temp (operations on leaves stay inline) |
| `PropagateConstants` | `true` | Constant folding |
| `CombineLinearSubExpressions` | `true` | Stage 4 |
| `RefineFinalExpressionsWithCas` | `true` | Stage 7 |
| `FixOutputComputationsOrder` | `false` | Emit outputs in definition order instead of cheapest first |
| `SimplifyLowLevelRhsValues` | `true` | Use the CAS at all |

## Search-based optimization (`Search/`)

An optional, slower stage that searches for a better context with a metaheuristic.
It replaces the old evolutionary optimizers (`Genetic/`, `Genetic2/`, kept unchanged)
with a generic framework:

```
IMcOptSearchProblem<TState>   what is searched: initial/random states, Mutate(strength),
                              Crossover, GetStateKey, Evaluate (cost to minimize)
IMcOptMetaheuristic           how it is searched: Run(McOptSearchSession<TState>)
McOptSearchSession<TState>    memoized evaluation, budget, best-so-far, history,
                              MutateToUnknown (escapes fully visited neighborhoods)
McOptSearchBudget             max evaluations, max time, target cost, stagnation
McOptSearch.Run(problem, metaheuristic, budget, seed) -> McOptSearchResult<TState>
```

Metaheuristics (`Search/Algorithms`): random search (baseline), hill climbing with
restarts, (mu + lambda) / (mu, lambda) evolution strategy (the old algorithm), a
generational GA, simulated annealing with self-calibrated temperature, and late
acceptance hill climbing (LAHC). The default is the (1 + 4) ES, which was the most
consistent in the benchmarks; on the rotation scenarios all local methods were within noise.

Problem (`Search/Problems/McOptMergeSelectionProblem`): bit i of a state means
"dissolve intermediate variable i of the optimized base context". A state is decoded
from an untouched copy of the base context: inline the selected variables, simplify
each affected RHS once with the CAS, and run the context optimizer again. States whose
inlined expressions are larger than `MaxInlinedRhsComputations` are rejected before any
CAS call.

```csharp
// Optimize, then search; returns the best context (a new one if the search improved it)
var best = context.OptimizeContextWithSearch(
    new McOptSimulatedAnnealing(),
    new McOptSearchBudget { MaxEvaluations = 200, MaxTime = TimeSpan.FromMinutes(2) },
    seed: 1);

// Or with full statistics
var result = McOptMergeSearch.Run(context, new McOptLateAcceptanceHillClimbing());
Console.WriteLine(result.Search);   // cost, evaluations, memo hits, stop reason
```

To try a new metaheuristic, implement `IMcOptMetaheuristic.Run`: generate states with
the problem's operators, score them with `session.Evaluate`, and return when
`session.IsFinished`. To search a different space (for example operand orders or
factorization choices), implement `IMcOptSearchProblem<TState>`; every metaheuristic
works on it unchanged.

## Tests

`GeometricAlgebraFulcrumLib.MetaProgramming.UnitTests` checks that optimized contexts
compute the same values as the unoptimized computations on random inputs, for both
optimizers, with and without a CAS (AngouriMath), in both code shapes. The tests marked
`Benchmark` print a comparison table (`GAFUL_OPTIMIZER_BENCHMARK_OUTPUT`) and dump the
generated code (`GAFUL_OPTIMIZER_CODE_OUTPUT`).

`MetaContextSearchTests` checks every metaheuristic on a toy problem (budget,
memoization, reproducibility) and on the merge selection problem (the decoded best
context must stay numerically equivalent). `CompareMetaheuristics` (explicit) compares
them under the same budget; it reads `GAFUL_SEARCH_BENCHMARK_SCENARIOS`, `_BUDGET`,
`_SECONDS`, `_SEEDS`, `_ALGORITHMS` and writes to `GAFUL_SEARCH_BENCHMARK_OUTPUT`.
