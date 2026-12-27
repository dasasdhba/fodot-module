using Godot;
using Godot.Warning;

namespace Moon;

[GlobalClass, ChildOf("CanvasItem")]
public partial class ScaleToggle : NodeToggle, IFScripts
{
    public string[] GetFScripts() => ["component"];
        
    [Export]
    public float MaxScale { get; set; } = 1.0f;

    private CanvasItem _parent;

    public override void OnValueUpdated(double v)
    {
        if (!IsInstanceValid(_parent)) return;

        CanvasItemModule.setScale((float)v * MaxScale * Vector2.One, _parent);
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
