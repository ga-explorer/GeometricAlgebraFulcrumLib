using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Primitives;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Host;

public static class GpuSdfCompiler
{
    // Pass your raw node list and the root index. It appends the RPN layout to the output list
    // and returns the new PrimitiveIndex to assign to your Instance.
    public static int CompileToRpn(List<GpuSdfNode> sourceNodes, int rootIndex, List<GpuSdfNode> rpnOutput)
    {
        int startIndex = rpnOutput.Count;
        ProcessNode(sourceNodes, rootIndex, rpnOutput);

        // Tag the first node with the total length of the sequence
        GpuSdfNode rootNode = rpnOutput[startIndex];
        rootNode.InstructionCount = rpnOutput.Count - startIndex;
        rpnOutput[startIndex] = rootNode;

        return startIndex;
    }

    private static void ProcessNode(List<GpuSdfNode> source, int index, List<GpuSdfNode> output)
    {
        GpuSdfNode node = source[index];
        if (node.Type > GpuSdfNodeType.Cone) // If it's an operator (Union, Intersect, Subtract)
        {
            ProcessNode(source, node.Left, output);
            ProcessNode(source, node.Right, output);
        }
        // Post-order traversal: push operands first, then the operator
        output.Add(node);
    }
}
