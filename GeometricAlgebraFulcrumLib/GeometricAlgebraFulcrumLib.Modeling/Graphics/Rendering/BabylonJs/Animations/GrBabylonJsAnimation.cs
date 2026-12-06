using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.BabylonJs.Constants;
using GeometricAlgebraFulcrumLib.Utilities.Text.Text.Linear;
using Newtonsoft.Json.Linq;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.BabylonJs.Animations;

/// <summary>
/// https://doc.babylonjs.com/typedoc/classes/BABYLON.Animation
/// </summary>
public abstract class GrBabylonJsAnimation(
    string constName,
    string targetPropertyName,
    GrBabylonJsAnimationSpecs samplingSpecs,
    GrBabylonJsKeyFrameDictionaryCache keyFramesCache,
    int keyFramesCacheIndex)
    :
        GrBabylonJsObject(constName)
{
    protected override string ConstructorName
        => "new BABYLON.Animation";
    
    public override GrBabylonJsObjectOptions? ObjectOptions 
        => null;

    public string TargetPropertyName { get; } = targetPropertyName;

    public abstract GrBabylonJsAnimationType TargetPropertyDataType { get; }

    public GrBabylonJsKeyFrameDictionaryCache KeyFramesCache { get; } = keyFramesCache;

    public int KeyFramesIndex { get; } = keyFramesCacheIndex;

    public string KeyFramesName 
        => GrBabylonJsKeyFrameDictionaryCache.GetNameFromIndex(
            KeyFramesIndex, 
            TargetPropertyDataType
        );

    public GrBabylonJsAnimationSpecs SamplingSpecs { get; } = samplingSpecs;

    public override GrBabylonJsObjectProperties? ObjectProperties
        => null;

    public abstract bool IsConstant { get; }


    public abstract JArray GetKeyFramesJson();

    public abstract string GetConstantValueCode();

    public override string GetBabylonJsCode()
    {
        if (IsConstant)
            return string.Empty;

        var composer = new LinearTextComposer();

        var constructorCode = GetConstructorCode();
        var propertiesCode = GetPropertiesCode();
        
        if (!string.IsNullOrEmpty(ConstName))
        {
            var declarationKeyword = UseLetDeclaration ? "let" : "const";

            composer.Append($"{declarationKeyword} {ConstName} = ");
        }

        composer
            .AppendLine(constructorCode)
            .AppendLine(propertiesCode);
        
        composer.AppendLine($"{ConstName}.setKeys({KeyFramesName});");
        
        return composer.ToString();
    }
}
