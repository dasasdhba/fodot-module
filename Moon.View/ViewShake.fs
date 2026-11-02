namespace Moon

open System
open Godot

/// Set Time to negative to make it infinite. To stop, update Time to 0.00001 or free node
type ViewShake =
    {
        mutable Radius : Vector2
        mutable LimitGuards : bool
        mutable Frequency : float
        mutable Time : float
    }

    static member New (amp, ?guards, ?freq, ?time) =
        {
            Radius = amp
            LimitGuards = defaultArg guards true
            Frequency = defaultArg freq 0.02
            Time = defaultArg time 0.5
        }

    static member New (amp, ?guards, ?freq, ?time) =
        ViewShake.New (Vector2(amp, amp), ?guards = guards, ?freq = freq, ?time = time)

    member private this.CreateTransformer offset (view: View2D)=
        if this.LimitGuards |> not then
            View2DTransformer.FromOffset offset
        else

        let target = view.CurrentPosition + offset
        let limits = view.GetLimitedPosition target
        let mutable guards = offset

        if limits.X < target.X then
            guards.X <- min 0f guards.X
        elif limits.X > target.X then
            guards.X <- max 0f guards.X

        if limits.Y < target.Y then
            guards.Y <- min 0f guards.Y
        elif limits.Y > target.Y then
            guards.Y <- max 0f guards.Y

        View2DTransformer.FromOffset guards
        
    member this.ApplyBy (ampFactor : float -> float) (node : Node) =
        node
        |> Node.addViewTransformerBy (fun v ->
            let mutable timer = 0.0
            let mutable freq = 0.0
            let mutable offset = Vector2.Zero
            let mutable lastAngle = 360f * Mathe.Randf()
            Delta (fun delta ->
                freq <- freq + delta
                if freq >= this.Frequency then
                    freq <- freq - this.Frequency
                    lastAngle <- lastAngle + Mathe.RandfRange (90f, 270f)
                    offset <- this.Radius * Vector2.Right.Rotated (Mathf.DegToRad lastAngle)

                if this.Time > 0.0 &&
                   (
                       timer <- timer + delta
                       let t = timer / this.Time
                       let t = Math.Clamp (t, 0.0, 1.0)
                       offset <- offset * float32 (ampFactor t)
                       timer >= this.Time
                   )
                then
                    None
                else
                    this.CreateTransformer offset v |> Some
            )
        )

    member this.Apply (node : Node) =
        this.ApplyBy (fun _ -> 1.0) node