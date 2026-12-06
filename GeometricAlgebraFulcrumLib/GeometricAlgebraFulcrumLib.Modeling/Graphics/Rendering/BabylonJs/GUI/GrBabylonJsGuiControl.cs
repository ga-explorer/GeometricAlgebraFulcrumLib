using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.BabylonJs.Values;
using GeometricAlgebraFulcrumLib.Utilities.Text;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.BabylonJs.GUI;

/// <summary>
/// https://doc.babylonjs.com/typedoc/classes/BABYLON.GUI.Control
/// </summary>
public abstract class GrBabylonJsGuiControl(string constName, IGrBabylonJsGuiControlContainer parentContainer)
    :
        GrBabylonJsObject(constName)
{
    public IGrBabylonJsGuiControlContainer ParentContainer { get; } = parentContainer;

    public GrBabylonJsGuiFullScreenUiValue ParentUi { get; } = parentContainer.ParentUi;

    public GrBabylonJsSceneValue? ParentScene 
        => ParentUi.Value.ParentScene;

    public override GrBabylonJsObjectOptions? ObjectOptions 
        => null;


    protected override IEnumerable<string> GetConstructorArguments()
    {
        yield return ConstName.DoubleQuote();
    }
}