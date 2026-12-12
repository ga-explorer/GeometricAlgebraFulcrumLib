using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Composite;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Numbers;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Graph;

internal enum McDagNodeKind
{
    /// <summary>
    /// A number (literal or symbolic like Pi)
    /// </summary>
    Number,

    /// <summary>
    /// An independent input variable (parameter)
    /// </summary>
    Parameter,

    /// <summary>
    /// A composite expression (function, operator, array access) over other nodes
    /// </summary>
    Composite
}

/// <summary>
/// A node of the optimizer's expression DAG.
/// </summary>
/// <remarks>
/// Nodes are immutable and hash-consed by <see cref="McDagBuilder"/>: structurally
/// equal expressions (up to argument order of commutative operations) are always
/// represented by the same node object. This makes common sub-expression detection
/// a by-product of graph construction, and makes node identity a valid equality test.
/// Computed variables never appear as nodes: they are only names for nodes, so a
/// chain of variable assignments collapses to a single node (copy propagation).
/// </remarks>
internal sealed class McDagNode
{
    public int Id { get; }

    public McDagNodeKind Kind { get; }

    /// <summary>
    /// The structural key used for hash-consing
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// The atomic expression of a number or parameter leaf
    /// </summary>
    public IMetaExpressionAtomic? Atomic { get; }

    /// <summary>
    /// A composite expression used as a template to rebuild meta-expressions
    /// with the same head from new arguments
    /// </summary>
    public IMetaExpressionComposite? Prototype { get; }

    /// <summary>
    /// The function name of a function node, or the head text of other composites
    /// </summary>
    public string Head { get; }

    public bool IsFunction { get; }

    public IReadOnlyList<McDagNode> Args { get; }

    /// <summary>
    /// The longest path from this node to a leaf
    /// </summary>
    public int Height { get; }

    public bool IsLeaf
        => Kind != McDagNodeKind.Composite;

    public bool IsComposite
        => Kind == McDagNodeKind.Composite;

    public bool IsLiteralNumber { get; }

    public double LiteralValue { get; }


    private McDagNode(int id, McDagNodeKind kind, string key, IMetaExpressionAtomic? atomic, IMetaExpressionComposite? prototype, string head, IReadOnlyList<McDagNode> args)
    {
        Id = id;
        Kind = kind;
        Key = key;
        Atomic = atomic;
        Prototype = prototype;
        Head = head;
        Args = args;
        IsFunction = prototype is IMetaExpressionFunction;
        Height = args.Count == 0 ? 0 : args.Max(a => a.Height) + 1;

        if (atomic is IMetaExpressionNumber { IsLiteralNumber: true } number)
        {
            IsLiteralNumber = true;
            LiteralValue = number.NumberHeadSpecs.NumberFloat64Value;
        }
    }


    internal static McDagNode CreateLeaf(int id, string key, IMetaExpressionAtomic atomic)
    {
        var kind = atomic is IMetaExpressionNumber
            ? McDagNodeKind.Number
            : McDagNodeKind.Parameter;

        return new McDagNode(id, kind, key, atomic, null, atomic.HeadText, Array.Empty<McDagNode>());
    }

    internal static McDagNode CreateComposite(int id, string key, IMetaExpressionComposite prototype, string head, McDagNode[] args)
    {
        return new McDagNode(id, McDagNodeKind.Composite, key, null, prototype, head, args);
    }


    public bool IsFunctionNamed(string functionName)
    {
        return IsFunction && Head == functionName;
    }

    public bool IsLiteral(double value)
    {
        return IsLiteralNumber && LiteralValue == value;
    }

    /// <summary>
    /// The number of arithmetic operations needed to compute this node from its
    /// arguments. A unary minus is considered free since it can almost always be
    /// absorbed into the consuming operation by the target language compiler.
    /// </summary>
    public int LocalCost
    {
        get
        {
            if (!IsComposite || Args.Count == 0)
                return 0;

            if (IsFunctionNamed(MetaExpressionFunctionNames.Negative))
                return 0;

            return Math.Max(1, Args.Count - 1);
        }
    }

    /// <summary>
    /// A node is cheap if computing it in place is not worse than reading a
    /// temporary variable (e.g. a unary minus of a leaf, or a nullary function)
    /// </summary>
    public bool IsCheap
    {
        get
        {
            if (!IsComposite || Args.Count == 0)
                return true;

            return IsFunctionNamed(MetaExpressionFunctionNames.Negative) && Args[0].IsLeaf;
        }
    }

    public override string ToString()
    {
        if (IsLeaf) return Atomic!.ToString() ?? Key;

        return $"{Head}[{string.Join(", ", Args.Select(a => a.ToString()))}]";
    }
}
