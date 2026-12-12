using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Composite;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Numbers;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Graph;

/// <summary>
/// The kind of a <see cref="McDagNode"/>
/// </summary>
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
    /// <summary>
    /// A unique id inside one <see cref="McDagBuilder"/>; ids grow in creation order,
    /// so arguments always have smaller ids than the nodes that use them
    /// </summary>
    public int Id { get; }

    /// <summary>
    /// Leaf (number or parameter) or composite
    /// </summary>
    public McDagNodeKind Kind { get; }

    /// <summary>
    /// The structural key used for hash-consing: <c>#text</c> for numbers,
    /// <c>$name</c> for parameters, and <c>F:Head(id, id, ...)</c> for composites
    /// (argument ids sorted for commutative operations)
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

    /// <summary>
    /// True if this composite is a function (Plus, Times, Sin, ...) rather than an
    /// operator or array access; only functions are rewritten by <see cref="McDagBuilder"/>
    /// </summary>
    public bool IsFunction { get; }

    /// <summary>
    /// The argument nodes of a composite; empty for leaves
    /// </summary>
    public IReadOnlyList<McDagNode> Args { get; }

    /// <summary>
    /// The longest path from this node to a leaf
    /// </summary>
    public int Height { get; }

    /// <summary>
    /// True for numbers and parameters
    /// </summary>
    public bool IsLeaf
        => Kind != McDagNodeKind.Composite;

    /// <summary>
    /// True for composite expressions
    /// </summary>
    public bool IsComposite
        => Kind == McDagNodeKind.Composite;

    /// <summary>
    /// True for literal numbers (not symbolic numbers such as Pi)
    /// </summary>
    public bool IsLiteralNumber { get; }

    /// <summary>
    /// The value of a literal number leaf; 0 otherwise
    /// </summary>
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


    /// <summary>
    /// Create a number or parameter leaf. Only <see cref="McDagBuilder"/> creates nodes.
    /// </summary>
    internal static McDagNode CreateLeaf(int id, string key, IMetaExpressionAtomic atomic)
    {
        var kind = atomic is IMetaExpressionNumber
            ? McDagNodeKind.Number
            : McDagNodeKind.Parameter;

        return new McDagNode(id, kind, key, atomic, null, atomic.HeadText, Array.Empty<McDagNode>());
    }

    /// <summary>
    /// Create a composite node. Only <see cref="McDagBuilder"/> creates nodes.
    /// </summary>
    internal static McDagNode CreateComposite(int id, string key, IMetaExpressionComposite prototype, string head, McDagNode[] args)
    {
        return new McDagNode(id, McDagNodeKind.Composite, key, null, prototype, head, args);
    }


    /// <summary>
    /// True if this is a function node with the given name
    /// (see <see cref="MetaExpressionFunctionNames"/>)
    /// </summary>
    public bool IsFunctionNamed(string functionName)
    {
        return IsFunction && Head == functionName;
    }

    /// <summary>
    /// True if this is a literal number equal to <paramref name="value"/>
    /// </summary>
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

    /// <summary>
    /// The expression in the meta-expression text form, e.g. <c>Plus[x, Times[2, y]]</c>
    /// </summary>
    public override string ToString()
    {
        if (IsLeaf) return Atomic!.ToString() ?? Key;

        return $"{Head}[{string.Join(", ", Args.Select(a => a.ToString()))}]";
    }
}
