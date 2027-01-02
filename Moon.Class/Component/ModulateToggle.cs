using Godot;
using Godot.Warning;

namespace Moon;

[GlobalClass, ChildOf("CanvasItem")]
public partial class ModulateToggle : NodeToggle, IFScripts
{
    public string[] GetFScripts() => ["component"];
        
    [Export]
    public Color OffModulate  { get; set; } = Colors.Gray;

    [Export]
    public Color OnModulate { get; set; } = Colors.White;

    private CanvasItem _parent;

    public override void OnValueUpdated(double v)
    {
        if (!IsInstanceValid(_parent)) return;

        _parent.Modulate = OffModulate.Lerp(OnModulate, (float)v);
    }

    public override void _EnterTree()
    {
        base._EnterTree();
#if DEBUG
        if (Engine.IsEditorHint()) return;
#endif

        _parent = GetParentOrNull<CanvasItem>();
    }
}
