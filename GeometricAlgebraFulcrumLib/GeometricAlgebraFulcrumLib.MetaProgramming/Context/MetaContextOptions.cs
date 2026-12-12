using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Variables;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context;

/// <summary>
/// Options that control how a <see cref="MetaContext"/> builds, optimizes and
/// generates code. The optimizer options are described in detail in
/// <c>Context/Optimizer/README.md</c>.
/// </summary>
public sealed class MetaContextOptions
{
    /// <summary>
    /// A name for the context, used in generated code and reports
    /// </summary>
    public string ContextName { get; set; } 
        = string.Empty;

    /// <summary>
    /// The scalar type name used in generated code
    /// </summary>
    public string ScalarTypeName { get; set; }
        = "double";

    /// <summary>
    /// Determines the action that should be taken when trying to bind a macro output parameter to a constant
    /// </summary>
    public MetaExpressionBindOutputToConstantBehavior BindOutputToConstantBehavior { get; set; }
        = MetaExpressionBindOutputToConstantBehavior.BindToVariable;

    /// <summary>
    /// If true, any metric products on non-orthogonal derived frames' multivectors are replaced by equivalent
    /// orthogonal operations using derived-to-base and base-to-derived outermorphisms on the derived frames
    /// When this flag is used better compilation time is achieved but more computations are generated.
    /// 
    /// This flag is used during AST basic expressions' generation.
    /// </summary>
    public bool ForceOrthogonalMetricProducts { get; set; }
        = true;

    /// <summary>
    /// Optimizer: produce three-address code. Every non-trivial operation whose
    /// arguments are themselves operations gets its own temporary variable, so each
    /// generated statement performs one operation (operations on leaves stay inline).
    /// When false, only shared sub-expressions become temporary variables.
    /// </summary>
    public bool ReduceLowLevelRhsSubExpressions { get; set; }
        = false;

    /// <summary>
    /// Use the symbolic evaluator (CAS) to simplify RHS expressions, both while the
    /// context is built and during optimization. When false, the CAS is never called
    /// and only the optimizer's own structural rewrites are applied.
    /// </summary>
    public bool SimplifyLowLevelRhsValues { get; set; }
        = true;

    /// <summary>
    /// Optimizer: emit output variables in their definition order instead of
    /// scheduling cheaper outputs first
    /// </summary>
    public bool FixOutputComputationsOrder { get; set; } 
        = false;

    /// <summary>
    /// Allow comments in generated code
    /// </summary>
    public bool AllowGenerateComments { get; set; }
        = true;

    /// <summary>
    /// Allow code generation for this context
    /// </summary>
    public bool AllowGenerateCode { get; set; }
        = true;

    /// <summary>
    /// Fold operations on literal numbers into a single literal, both while building
    /// expressions and in the optimizer
    /// </summary>
    public bool PropagateConstants { get; set; }
        = true;

    /// <summary>
    /// Number of significant digits used when writing 64-bit floating point literals
    /// </summary>
    public int Float64Precision { get; set; }
        = 13;

    /// <summary>
    /// Optimizer: after the code is lowered into temporary and output assignments, ask
    /// the CAS to simplify each final RHS once (memoized) and keep the result only if
    /// it needs fewer computations
    /// </summary>
    public bool RefineFinalExpressionsWithCas { get; set; }
        = true;

    /// <summary>
    /// Optimizer: merge linear sub-expressions (sums, differences, negations and
    /// integer multiples) into their parent sums and combine like terms, when this
    /// reduces the number of operations
    /// </summary>
    public bool CombineLinearSubExpressions { get; set; }
        = true;


    /// <summary>
    /// Default options
    /// </summary>
    public MetaContextOptions()
    {
    }

    /// <summary>
    /// A copy of <paramref name="options"/> (see <see cref="SetOptions"/>)
    /// </summary>
    public MetaContextOptions(MetaContextOptions options)
    {
        SetOptions(options);
    }


    /// <summary>
    /// Copy the options of another instance (except <see cref="ContextName"/> and
    /// <see cref="AllowGenerateComments"/>)
    /// </summary>
    public void SetOptions(MetaContextOptions options)
    {
        ScalarTypeName = options.ScalarTypeName;
        BindOutputToConstantBehavior = options.BindOutputToConstantBehavior;
        ReduceLowLevelRhsSubExpressions = options.ReduceLowLevelRhsSubExpressions;
        SimplifyLowLevelRhsValues = options.SimplifyLowLevelRhsValues;
        FixOutputComputationsOrder = options.FixOutputComputationsOrder;
        ForceOrthogonalMetricProducts = options.ForceOrthogonalMetricProducts;
        AllowGenerateCode = options.AllowGenerateCode;
        PropagateConstants = options.PropagateConstants;
        Float64Precision = options.Float64Precision;
        RefineFinalExpressionsWithCas = options.RefineFinalExpressionsWithCas;
        CombineLinearSubExpressions = options.CombineLinearSubExpressions;
    }
}
