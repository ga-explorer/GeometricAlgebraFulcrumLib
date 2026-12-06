I have a code generator that takes a set of constant values and variable names as inputs (for example, invar1, invar2, invar3, ...) and a sequence of assignment expressions (for example, var1 = invar1 + invar2; var2 = sin(3 * pi * invar3), etc.). Some assignment variables perform intermediate computations, and a few are required outputs. I want to create a powerful code optimization and generation library that optimizes the structure and sequence of computations to produce, for example, the fastest C#/Python/JavaScript/etc. sequence of assignment expressions from the given inputs. The optimizations should include things such as constant value propagation, common sub-expression elimination, reorganization of order of assignments, equivalent expression substitution, etc. At a later stage, I intend to add an optimization layer that uses genetic optimization techniques to make the computational graph between the inputs and outputs as efficient or as numerically accurate as possible.

My code generator is to be written in modern C#, and I need it to preserve the original computational relation between input and output variables, regardless of the actual intermediate values.

I need you to suggest the architecture and the underlying libraries I should be using for this task. For example,, should I use LLVM or something similar or should I write my computational graph data structure and optimization from scratch?

## Short answer

Don't use LLVM. Build your own small, domain-specific **SSA-style dataflow DAG** as the IR, and implement your passes over it. Borrow LLVM's *concepts* (pass pipeline, value numbering, canonicalization, verification, IR dumping), but not the machinery. LLVM's product is machine code for one ABI; your product is readable source in C#/Python/JS, and your program shape is a straight-line scalar arithmetic DAG — the 20% of LLVM you'd actually use (constant folding, GVN/CSE, reassociation, DCE) is a few hundred lines of code over a hash-consed graph, while round-tripping LLVM IR back into idiomatic source would cost you more than writing everything yourself.

The one thing you *should* reuse heavily is the C# ecosystem at the edges: parsing, symbolic rewrite rules, in-process compilation of each target for validation/benchmarking, and GA frameworks later.

## Recommended architecture

```
Input DSL text
  → Parser                       (Sprache / Pidgin / hand-written)
  → AST (surface syntax)
  → Lowering to IR               (SSA dataflow DAG, hash-consed)
  → Target-agnostic passes       (canonicalize, fold, propagate, CSE, DCE, algebraic rewrites)
  → Per-target passes            (cost model, strength reduction, temp materialization, scheduling)
  → Verifier                     (structural invariants + differential testing vs. original)
  → Emitters                     (C# / Python / JS / ... printers, ICodeTarget)
  → [Later] Genetic layer        (rewrite rules as genotype, fitness = speed + accuracy)
```

### The IR: the single most important design decision

Make it **SSA + hash-consed + immutable**:

- Each input assignment becomes a single-static-assignment binding (`var1_0 = ...`); if your input language allows reassignment, rename through SSA at lowering time.
- Nodes are interned: when you construct `Add(a, b)`, look it up in a dictionary keyed by `(op, operand ids)`; if it exists, return the existing node. **This makes common sub-expression elimination fall out for free** — structural identity is reference identity.
- Canonicalize commutative operands (sort by node id) so `a+b` and `b+a` hash to the same node — that's global value numbering.
- Track use counts (for DCE and for temp-materialization decisions), and keep symbolic constants symbolic (`pi` stays `pi`, not 3.14159265358979) so algebraic rules like `sin(2·π·x)` can fire; materialize numeric values in a late pass.
- Tag every node/rule with an equivalence contract: **strict** (bitwise-identical IEEE-754 results) vs. **algebraic** (same real-valued function, possibly different rounding). This distinction *must* exist in your system, because your "preserve the input→output relation" requirement has two defensible readings and your later accuracy-optimizing GA will operate in the second one.

Sketch:

```csharp
public abstract class Expr { public int Id { get; init; } }

public sealed record Const(SymbolicConst C) : Expr;          // pi, e, or a literal
public sealed record InputVar(string Name) : Expr;
public sealed record Unary(UnaryFn Fn, Expr Arg) : Expr;
public sealed record Binary(BinOp Op, Expr L, Expr R) : Expr; // interned

public sealed class Graph {
    ImmutableArray<Binding> Body;    // SSA bindings, topologically valid
    ImmutableHashSet<string> Outputs; // names that must survive
}
```

Use C# records (structural equality), `ImmutableArray`, and a `DagBuilder` that owns the interning tables.

### Passes

Implement passes as pure `Graph → Graph` functions run by a fixpoint pass manager, with a `Verify()` (acyclicity, all outputs defined, use-counts consistent, id invariants) between passes, plus an IR pretty-printer for snapshot debugging — steal `opt -print-after-all` ergonomics, it will save you enormous amounts of time.

The pass set for your stated goals:

- **Constant folding** — careful: fold arithmetic exactly in IEEE double semantics; do *not* fold transcendentals in strict mode (C# `Math.Sin`, CPython's libm, and V8's fdlibm-derived `sin` can differ in the last bit).
- **Constant/copy propagation** — trivial on SSA.
- **CSE/GVN** — implicit via hash-consing.
- **DCE** — keep only bindings reachable from `Outputs`.
- **Canonicalization + algebraic simplification** — `x+0→x`, `x*1→x`, `pow(x,2)→x*x`, `x/2→x*0.5`, `pow(x,0.5)→sqrt(x)`. Gate dangerous ones by contract: `x*0→0` and `x-x→0` are *unsafe* (NaN/Inf), and reassociation `(a+b)+c ↔ a+(b+c)` changes bits.
- **Scheduling** — the DAG fixes a partial order; your freedom is among independent sub-DAGs. Use it to minimize live ranges (matters for C# JIT register pressure, and for Python you can even insert `del` to release refcounts early).
- **Temp materialization** — the inverse decision of CSE: if a subexpression is cheap and used twice, recomputing may beat a temp. Needs a per-target cost table (`add` ≈ 1, `sin` ≈ 20, `pow` ≈ 30, temp store/load ≈ …). Make `IOpCostTable` pluggable per target.
- **Target lowering** — availability tables per language (e.g., `Math.FusedMultiplyAdd` on .NET, `math.fma` in Python 3.13+, nothing standard in JS), identifier escaping per language's reserved words, literal formatting rules.

### Verifying the input→output relation (your core requirement)

This deserves to be a first-class component, not an afterthought:

1. **Property-based differential testing**: an IR interpreter runs the original and optimized graphs on generated inputs (including 0, ±1, denormals, huge values, and sign-of-zero edge cases). Strict mode demands bit equality; algebraic mode compares against a **higher-precision reference** (double-double arithmetic is easy to implement, ~50 lines for two-sum/two-product). FsCheck works well from C# for input generation.
2. **In-process compile-and-run per target** as a closed loop: C# via Roslyn (`CSharpCompilation` → `Assembly.Load`) or `Expression.Compile()`; JS via Jint; Python via Python.NET (shell out to real CPython for ground truth, since IronPython's math isn't libm-identical).
3. Optionally, **Z3** (the `Microsoft.Z3` NuGet supports IEEE floating-point sorts) for symbolic equivalence proofs on small graphs — nice for hard guarantees, but randomized differential testing is your workhorse.

### Emission

Write `ICodeTarget` implementations (one thin printer per language: operator syntax, function maps, temp naming, statement vs. expression form). One practical trap: don't emit one gigantic nested expression per output — CPython's compiler has nesting-depth limits, and every engine parses deep expressions worse than a few statements with temps. Emit short statement sequences with `t0, t1, …` temps; let the cost model decide the temp/inline boundary.

For C#, `System.Linq.Expressions` is worth using as a *secondary* artifact: build the expression tree from your IR, `Compile()` it, and you have a fast in-process executable for benchmarking — but keep your own IR as the source of truth (expression trees are CLR-bound, have no interning, and no place to hang cost-model metadata).

## Concrete libraries

| Purpose | Library |
|---|---|
| Parsing | Pidgin or Sprache (small DSL); ANTLR4 if the grammar will grow to control flow |
| C# target + closed-loop validation | Roslyn (`Microsoft.CodeAnalysis.CSharp`) |
| .NET fast execution/benchmark | `System.Linq.Expressions` + BenchmarkDotNet |
| JS validation | Jint (pure C#) or ClearScript (V8) |
| Python validation | Python.NET, or shell out to CPython |
| Symbolic rewrite rules (optional) | Math.NET Symbolics — use as a *rule provider*, not as your IR; its CAS simplification doesn't respect your FP contract |
| Property-based testing | FsCheck |
| Formal equivalence (optional) | Microsoft.Z3 |
| GA later | GeneticSharp, or hand-rolled (your search space is small) |

## Designing now for the genetic layer

The key move: implement **every optimization as a declarative rewrite rule** — `(pattern, replacement, precondition, contract tag, cost delta)`. The deterministic pipeline applies rules greedily to fixpoint; the GA later applies the *same rules* stochastically over populations of graphs. You then build one system instead of two, and the genotype is semantically meaningful (sequences of rule applications), which makes mutation, crossover, and fitness evaluation natural. Requirements this imposes now:

- Canonical, deterministic IR (sorted children, stable ids) → content-hashing graphs lets you memoize fitness evaluations and detect isomorphic individuals.
- Pluggable, per-target cost models → fitness can blend *measured* speed (compiled + benchmarked) with *estimated* cost.
- The strict/algebraic contract tags become per-individual flags → multi-objective optimization (speed vs. accuracy vs. code size) fits NSGA-II naturally.

## Bottom line

Scratch-build the IR and pass pipeline — it's the fun 1000 lines that everything else depends on, and nothing off-the-shelf (LLVM, Roslyn, Math.NET Symbolics, MLIR) matches "hash-consed FP expression DAG with multi-language source emission and metaheuristic search." Rent everything else from NuGet: parser, Roslyn for the C# loop, Jint/Python.NET for cross-target validation, FsCheck for equivalence testing, and a GA framework when you get there.

If you'd like, I can sketch the full `DagBuilder` with interning + commutative canonicalization, or the rewrite-rule engine interface, in more detail.

