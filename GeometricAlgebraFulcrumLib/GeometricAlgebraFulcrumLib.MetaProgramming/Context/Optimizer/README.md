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

## Tests

`GeometricAlgebraFulcrumLib.MetaProgramming.UnitTests` checks that optimized contexts
compute the same values as the unoptimized computations on random inputs, for both
optimizers, with and without a CAS (AngouriMath), in both code shapes. The tests marked
`Benchmark` print a comparison table (`GAFUL_OPTIMIZER_BENCHMARK_OUTPUT`) and dump the
generated code (`GAFUL_OPTIMIZER_CODE_OUTPUT`).
