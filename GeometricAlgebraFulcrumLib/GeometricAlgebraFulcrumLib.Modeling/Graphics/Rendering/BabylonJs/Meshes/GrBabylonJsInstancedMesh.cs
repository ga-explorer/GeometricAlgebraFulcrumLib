using GeometricAlgebraFulcrumLib.Utilities.Text;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.BabylonJs.Meshes;

/// <summary>
/// https://doc.babylonjs.com/typedoc/classes/BABYLON.InstancedMesh
/// </summary>
public sealed class GrBabylonJsInstancedMesh(string constName, GrBabylonJsMesh sourceMesh) :
    GrBabylonJsMesh(constName)
{
    protected override string ConstructorName
        => "BABYLON.InstancedMesh";
        
    public override GrBabylonJsObjectOptions? ObjectOptions 
        => null;

    public GrBabylonJsMesh SourceMesh { get; } = sourceMesh;


    public GrBabylonJsInstancedMesh SetProperties(GrBabylonJsMeshProperties properties)
    {
        Properties = properties;

        return this;
    }

    
    protected override IEnumerable<string> GetConstructorArguments()
    {
        yield return ConstName.DoubleQuote();
        
        yield return SourceMesh.ConstName;
    }
}