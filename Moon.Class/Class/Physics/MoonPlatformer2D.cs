using System;
using System.Linq;
using FSharp;
using Godot;

namespace Moon;

[GlobalClass]
public partial class MoonPlatformer2D : StaticBody2D
{
    [ExportCategory("MoonPlatformer2D")]
    [Export]
    public Vector2 UpDirection { get; set; } = Vector2.Up;

    [ExportGroup("ProcessSetting")]
    [Export]
    public int CustomFps { get; set; } = -1;

    [Export]
    public bool AutoProcess { get; set; } = true;

    [Export]
    public bool EnableGravity { get; set; } = true;

    [Export]
    public bool EnableMove { get; set; } = true;

    [ExportGroup("Gravity", "Gravity")]

    [Export(PropertyHint.None, "suffix:px/s")]
    public float GravityMaxSpeed { get; set; } = 500f;

    [Export(PropertyHint.None, "suffix:px/s^2")]
    public float GravityAccSpeed { get; set; } = 1000f;

    [Export(PropertyHint.None, "suffix:px/s^2")]
    public float GravityDecSpeed { get; set; } = 1000f;

    [Export(PropertyHint.None, "suffix:px/s")]
    public float GravityWaterMaxSpeed { get; set; } = 150f;

    [Export(PropertyHint.None, "suffix:px/s^2")]
    public float GravityWaterAccSpeed { get; set; } = 250f;

    [Export(PropertyHint.None, "suffix:px/s^2")]
    public float GravityWaterDecSpeed { get; set; } = 2125f;

    [Export(PropertyHint.None, "suffix:px")]
    public float GravityFloatingHeight { get; set; } = -1f;

    [Export(PropertyHint.None, "suffix:px/s")]
    public float GravityFloatingSpeed { get; set; } = 50f;

    [Export]
    public float GravityFloatingDamp { get; set; } = 4f;

    [ExportGroup("Slope", "Slope")]
    [Export(PropertyHint.Range, "-360,360,0.1,radians_as_degrees")]
    public float SlopeMaxAngle { get; set; } = Mathf.DegToRad(45f);

    [Export(PropertyHint.None, "suffix:px")]
    public float SlopeSnapLength { get; set; } = 8f;

    [Export(PropertyHint.None, "suffix:px")]
    public float SlopeFixLength { get; set; } = 8f;

    [ExportGroup("Collision")]
    [Export(PropertyHint.Layers2DPhysics)]
    public uint WaterMask
    {
        get => _WaterMask;
        set
        {
            _WaterMask = value;
            if (WaterOverlap != null)
                WaterOverlap.SetCollisionMask(value);
        }
    }

    private uint _WaterMask = 1;

    [Signal]
    public delegate void FloorCollidedEventHandler();

    [Signal]
    public delegate void CeilingCollidedEventHandler();

    [Signal]
    public delegate void WallCollidedEventHandler(int dir);

    [Signal]
    public delegate void WaterEnteredEventHandler();

    [Signal]
    public delegate void WaterExitedEventHandler();

    /// <summary>
    /// This is a movement param, NOT the real move speed.
    /// Use GetLastMoveSpeed() to get the real speed.
    /// </summary>
    public float MoveSpeed { get; set; } = 0f;

    public float Gravity { get; set; } = 0f;

    public Vector2 GetGravityDirection() => -UpDirection;

    public void Jump(float height)
    {
        // v^2 = 2ax
        Gravity = -(float)Math.Sqrt(2f * GravityAccSpeed * height);
    }

    public Vector2 GetMoveDirection() => -UpDirection.Orthogonal();

    [GDMember]
    public partial float GetLastMoveSpeed();

    [GDMember]
    public partial Vector2 GetLastMotion();

    [GDMember]
    public partial bool IsOnFloor();

    [GDMember]
    public partial Vector2 GetFloorNormal();

    [GDMember]
    public partial bool IsOnCeiling();

    [GDMember]
    public partial bool IsOnWall();

    private PhysicsQueryShape2D WaterOverlap;

    public MoonPlatformer2D() : base()
    {
        Ready += () =>
        {
            WaterOverlap = new(this);
            PhysicsQuery.setCollisionMask(WaterMask, WaterOverlap);
        };
    }

    public bool IsInWater(Vector2 offset)
    {
        return WaterOverlap.Build().QueryInside(offset)
            .FilterAndExclude(WaterOverlap,
                result => result.Collider.GetData(result.Rid, "Water", false)
            )
            .Any();
    }

    private bool InWater = false;

    public bool IsInWater(bool forceUpdate = false)
    {
        if (!forceUpdate) return InWater;

        InWater = IsInWater(Vector2.Zero);
        return InWater;
    }

    // Binary search.
    public float GetFloatingHeight()
    {
        var dir = -GetGravityDirection();
        return Mathm.binarySearch(
            32,
            0.001f,
            ((Func<float, bool>)(x => IsInWater(x * dir))).AsFSharpFunc()
        ).Item2;
    }
}

