[<AutoOpen>]
module Moon.PhysicsMotion

open Godot

type CollisionObject2D with

    member this.CastMotionBy (q : PhysicsShapeQuerier2D, motion : Vector2, ?maxDepth: float32, ?offset : Vector2, ?maxResult : int, ?margin : float32) =
        let result =
            q.Collide(motion, ?maxDepth = maxDepth, ?offset = offset, ?maxResult = maxResult, ?margin = margin)
        let travel =
            result
            |> Option.map _.Result.SafeFraction
            |> Option.defaultValue 1f
        let motion = motion * travel
        this.GlobalPosition <- this.GlobalPosition + motion
        motion, result

    member this.CastMotion (motion : Vector2, ?maxDepth: float32, ?offset : Vector2, ?maxResult : int, ?margin : float32, ?updateMask : bool) =
        let query = this.GetShapeCast(?updateMask = updateMask)
        let q = query.Build()
        this.CastMotionBy(q, motion, ?maxDepth = maxDepth, ?offset = offset, ?maxResult = maxResult, ?margin = margin)

    member this.Slide (motion : Vector2, ?maxCount : int, ?shiftLen : float32, ?shift : Vector2, ?terminate : Vector2 -> bool, ?maxDepth : float32, ?offset : Vector2, ?maxResult : int, ?margin : float32) =
        let maxCount = defaultArg maxCount 8
        let shiftLen = defaultArg shiftLen MoonPhysics2D.slideShiftLen
        let shift = defaultArg shift Vector2.Zero
        let totaloff = shiftLen * shift + defaultArg offset Vector2.Zero
        let travel, result =
            this.CastMotion (motion, offset = totaloff, ?maxDepth = maxDepth, ?maxResult = maxResult, ?margin = margin)
        this.GlobalPosition <- this.GlobalPosition + totaloff
        this.CastMotion -totaloff |> ignore

        let terminate = defaultArg terminate (fun _ -> false)

        match result with
        | v when maxCount <= 1 -> v
        | Some r when terminate r.Result.Normal |> not ->
            let n = r.Result.Normal
            let remain = motion - travel
            let sliding = remain.Slide n
            this.Slide (sliding, maxCount = maxCount - 1, shift = n, shiftLen = shiftLen, terminate = terminate, ?maxDepth = maxDepth, ?offset = offset, ?maxResult = maxResult, ?margin = margin)
        | v -> v

type CollisionObject3D with

    member this.CastMotionBy (q : PhysicsShapeQuerier3D, motion : Vector3, ?maxDepth: float32, ?offset : Vector3, ?maxResult : int, ?margin : float32) =
        let result =
            q.Collide(motion, ?maxDepth = maxDepth, ?offset = offset, ?maxResult = maxResult, ?margin = margin)
        let travel =
            result
            |> Option.map _.Result.SafeFraction
            |> Option.defaultValue 1f
        let motion = motion * travel
        this.GlobalPosition <- this.GlobalPosition + motion
        motion, result

    member this.CastMotion (motion : Vector3, ?maxDepth: float32, ?offset : Vector3, ?maxResult : int, ?margin : float32, ?updateMask : bool) =
        let query = this.GetShapeCast(?updateMask = updateMask)
        let q = query.Build()
        this.CastMotionBy(q, motion, ?maxDepth = maxDepth, ?offset = offset, ?maxResult = maxResult, ?margin = margin)

    member this.Slide (motion : Vector3, ?maxCount : int, ?shiftLen : float32, ?shift : Vector3, ?terminate : Vector3 -> bool, ?maxDepth : float32, ?offset : Vector3, ?maxResult : int, ?margin : float32) =
        let maxCount = defaultArg maxCount 8
        let shiftLen = defaultArg shiftLen MoonPhysics3D.slideShiftLen
        let shift = defaultArg shift Vector3.Zero
        let totaloff = shiftLen * shift + defaultArg offset Vector3.Zero
        let travel, result =
            this.CastMotion (motion, offset = totaloff, ?maxDepth = maxDepth, ?maxResult = maxResult, ?margin = margin)
        this.GlobalPosition <- this.GlobalPosition + totaloff
        this.CastMotion -totaloff |> ignore

        let terminate = defaultArg terminate (fun _ -> false)

        match result with
        | v when maxCount <= 1 -> v
        | Some r when terminate r.Result.Normal |> not ->
            let n = r.Result.Normal
            let remain = motion - travel
            let sliding = remain.Slide n
            this.Slide (sliding, maxCount = maxCount - 1, shift = n, shiftLen = shiftLen, terminate = terminate, ?maxDepth = maxDepth, ?offset = offset, ?maxResult = maxResult, ?margin = margin)
        | v -> v
