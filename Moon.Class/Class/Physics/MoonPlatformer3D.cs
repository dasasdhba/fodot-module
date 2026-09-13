using System;
using System.Linq;
using FSharp;
using Godot;

namespace Moon;

[GlobalClass]
public partial class MoonPlatformer3D : StaticBody3D
{
    [ExportCategory("MoonPlatformer3D")]
    [Export]
    public Vector3 UpDirection { get; set; } = Vector3.Up;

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

    [Export(PropertyHint.None, "suffix:m/s")]
    public float GravityMaxSpeed { get; set; } = 15f;

    [Export(PropertyHint.None, "suffix:m/s^2")]
    public float GravityAccSpeed { get; set; } = 40f;

    [Export(PropertyHint.None, "suffix:m/s^2")]
    public float GravityDecSpeed { get; set; } = 40f;

    [Export(PropertyHint.None, "suffix:m/s")]
    public float GravityWaterMaxSpeed { get; set; } = 3f;

    [Export(PropertyHint.None, "suffix:m/s^2")]
    public float GravityWaterAccSpeed { get; set; } = 10f;

    [Export(PropertyHint.None, "suffix:m/s^2")]
    public float GravityWaterDecSpeed { get; set; } = 60f;

    [Export(PropertyHint.None, "suffix:m")]
    public float GravityFloatingHeight { get; set; } = -1f;

    [Export(PropertyHint.None, "suffix:m/s")]
    public float GravityFloatingSpeed { get; set; } = 2f;

    [Export]
    public float GravityFloatingDamp { get; set; } = 4f;

    [ExportGroup("Slope", "Slope")]
    [Export(PropertyHint.Range, "-360,360,0.1,radians_as_degrees")]
    public float SlopeMaxAngle { get; set; } = Mathf.DegToRad(45f);

    [Export(PropertyHint.None, "suffix:m")]
    public float SlopeSnapLength { get; set; } = 0.05f;

    [Export(PropertyHint.None, "suffix:m")]
    public float SlopeFixLength { get; set; } = 0.05f;

    [ExportGroup("Collision")]
    [Export(PropertyHint.Layers3DPhysics)]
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
    public delegate void WallCollidedEventHandler(Vector3 dir);

    [Signal]
    public delegate void WaterEnteredEventHandler();

    [Signal]
    public delegate void WaterExitedEventHandler();

    /// <summary>
    /// This is a movement param, NOT the real move velocity.
    /// Use GetLastMoveVelocity() to get the last accepted velocity.
    /// </summary>
    public Vector3 MoveVelocity { get; set; } = Vector3.Zero;

    public float Gravity { get; set; } = 0f;

    public Vector3 GetGravityDirection() => -UpDirection;

    public void Jump(float height)
    {
        // v^2 = 2ax
        Gravity = -(float)Math.Sqrt(2f * GravityAccSpeed * height);
    }

    [GDMember]
    public partial Vector3 GetLastMoveVelocity();

    [GDMember]
    public partial Vector3 GetLastMotion();

    [GDMember]
    public partial bool IsOnFloor();

    [GDMember]
    public partial Vector3 GetFloorNormal();

    [GDMember]
    public partial bool IsOnCeiling();

    [GDMember]
    public partial bool IsOnWall();

    private PhysicsQueryShape3D WaterOverlap;

    public MoonPlatformer3D() : base()
    {
        Ready += () =>
        {
            WaterOverlap = new(this);
            PhysicsQuery.setCollisionMask(WaterMask, WaterOverlap);
        };
    }

    public bool IsInWater(Vector3 offset)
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

        InWater = IsInWater(Vector3.Zero);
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
