using Godot;

namespace Moon;

[GlobalClass]
public abstract partial class NodeToggle : Node
{
    public enum InterpMode
    {
        Linear,
        Quad,
        Cubic
    }

    [Export]
    public InterpMode Interpolation { get; set; } = InterpMode.Linear;

    [ExportGroup("NodeToggle", "Editor")]
    [Export]
    public bool EditorFlag { get; set; } = true;

    [Export(PropertyHint.Range, "0,1,0.01")]
    public double EditorValue { get; set; } = 1d;

    [Export(PropertyHint.Range, "0,3,0.01,or_greater,suffix:s")]
    public double EditorTime { get; set; } = 0.2d;

    [Export]
    public bool EditorPaused { get; set; } = false;

    [Export]
    public bool EditorPhysics { get; set; } = true;

    [Signal]
    public delegate void FullyOnEventHandler();

    [Signal]
    public delegate void FullyOffEventHandler();

    public SmoothToggle Toggle { get; set; }

    public bool Flag
    {
        get => Toggle?.Flag ?? false;
        set
        {
            if (Toggle != null) Toggle.Flag = value;
        }
    }

    public double Value
    {
        get => Toggle?.Value ?? 0d;
        set
        {
            if (Toggle != null) Toggle.Value = value;
        }
    }

    public double Time
    {
        get => Toggle?.Time ?? 0d;
        set
        {
            if (Toggle != null) Toggle.Time = value;
        }
    }

    public bool Paused
    {
        get => Toggle?.Paused ?? false;
        set
        {
            if (Toggle != null) Toggle.Paused = value;
        }
    }

    public bool IsFullyOn() => Toggle.IsFullyOn();
    public bool IsFullyOff() => Toggle.IsFullyOff();
    public void QuickOn() => Toggle.QuickOn();
    public void QuickOff() => Toggle.QuickOff();

    public abstract void OnValueUpdated(double v);
}
