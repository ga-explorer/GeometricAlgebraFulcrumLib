namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.BabylonJs.GUI;

/// <summary>
/// https://doc.babylonjs.com/typedoc/classes/BABYLON.GUI.StackPanel
/// </summary>
public sealed class GrBabylonJsGuiStackPanel(string constName, IGrBabylonJsGuiControlContainer parentContainer)
    :
        GrBabylonJsGuiContainer(constName, parentContainer)
{
    protected override string ConstructorName
        => "new BABYLON.GUI.StackPanel";

    public GrBabylonJsGuiStackPanelProperties Properties { get; private set; }

    public override GrBabylonJsObjectProperties ObjectProperties 
        => Properties;


    public GrBabylonJsGuiStackPanel SetProperties(GrBabylonJsGuiStackPanelProperties properties)
    {
        Properties = new GrBabylonJsGuiStackPanelProperties(properties);

        return this;
    }
}