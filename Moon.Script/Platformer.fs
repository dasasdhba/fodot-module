namespace Moon

open System
open Godot

[<FScript(typeof<MoonPlatformer2D>)>]
type MoonPlatformer2DScript(body : MoonPlatformer2D) =

    let mutable onFloor = false
    let mutable onCeiling = false
    let mutable onWall = false
    let mutable lastMoveSpeed = 0f
    let mutable lastMotion = Vector2.Zero
    let mutable lastFloorNormal = Vector2.Zero
    let mutable inWaterFirst = false

    let updateGravity (delta : float32) =
        let waterAcc = body.IsInWater() && body.GravityFloatingHeight < 0f
        let gMax = if waterAcc then body.GravityWaterMaxSpeed else body.GravityMaxSpeed
        let gAcc = if waterAcc then body.GravityWaterAccSpeed else body.GravityAccSpeed
        let gDec = if waterAcc then body.GravityWaterDecSpeed else body.GravityDecSpeed
        body.Gravity <- Mathe.Accelerate(body.Gravity, gAcc, gDec, gMax, delta)

        if body.IsInWater() && body.GravityFloatingHeight >= 0f then
            let d = body.GetFloatingHeight() - body.GravityFloatingHeight
            body.Gravity <- body.Gravity - (body.Gravity * body.GravityFloatingDamp + d * body.GravityFloatingSpeed) * delta

    let tick (delta : float32) =
        let onFloorLast = onFloor
        let onCeilingLast = onCeiling
        let onWallLast = onWall
        let inWaterLast = body.IsInWater()
        let startPos = body.GlobalPosition

        onFloor <- false
        onCeiling <- false
        onWall <- false
        lastFloorNormal <- Vector2.Zero

        let mutable floorNormal = None

        let checkFloor (n : Vector2) =
            n.AngleTo(body.UpDirection) |> Math.Abs <= body.SlopeMaxAngle

        let snap motion =
            body.GetShapeCast().Build().QueryCollide(motion)
            |> Seq.tryFind (fun r -> checkFloor r.Normal)
            |> Option.iter (fun r ->
                let travel = motion * r.SafeFraction
                body.GlobalPosition <- body.GlobalPosition + travel
                floorNormal <- Some r.Normal
            )

        if body.EnableGravity then
            updateGravity delta

            let gravityDir = body.GetGravityDirection()
            let motion = gravityDir * body.Gravity * delta
            let down = body.Gravity >= 0f
            let check n =
                if down then
                    checkFloor n
                else
                    n.Dot gravityDir > 0f

            body.Slide(motion = motion, terminate = check)
            |> Option.map (fun c ->
                body.Gravity <- 0f
                if down then
                    floorNormal <- Some c.Result.Normal
                    onFloor <- true
                else
                    onCeiling <- true
            )
            |> Option.defaultWith (fun _ ->
                if onFloorLast && body.Gravity >= 0f then
                    let snapMotion = body.GetGravityDirection()
                    snap snapMotion
            )

        if body.EnableMove then
            let moveSpeed = body.MoveSpeed
            if moveSpeed = 0f then
                lastMoveSpeed <- 0f
            else

            let moveDir = body.GetMoveDirection()
            let dir = moveSpeed |> Math.Sign |> float32
            let realMoveDir = dir * moveDir

            let motionLen = moveSpeed * delta
            let motion = moveDir * motionLen
            let shift =
                floorNormal |> Option.defaultValue Vector2.Zero
            let check (n : Vector2) =
                n.Dot realMoveDir < 0f && (n |> checkFloor |> not)
            body.Slide(motion = motion, shift = shift, terminate = check)
            |> Option.iter (fun _ ->
                onWall <- true
            )

            // snap

            if onFloor && body.Gravity >= 0f then
                let snapMotion = body.GetGravityDirection() * (motionLen + body.SlopeSnapLength)
                snap snapMotion

            // on wall fix

            if onWall && body.EnableGravity && body.Gravity >= 0f then
                let fixOffset = motion + body.UpDirection * body.SlopeFixLength
                let cast = body.GetShapeCast().Build ()
                if cast.QuerySolid fixOffset |> Seq.isEmpty then
                    let fixMotion = body.GetGravityDirection() * body.SlopeFixLength
                    cast.QueryCollide(fixMotion, offset = fixOffset)
                    |> Seq.tryFind (fun r -> checkFloor r.Normal)
                    |> Option.iter (fun r ->
                        let travel = fixMotion * r.SafeFraction
                        body.GlobalPosition <- body.GlobalPosition + fixOffset + travel
                        onWall <- false
                        onFloor <- true
                        floorNormal <- Some r.Normal
                        body.Gravity <- 0f
                    )

            lastMoveSpeed <- if onWall then 0f else moveSpeed

        if onFloor then
            lastFloorNormal <- floorNormal |> Option.defaultValue Vector2.Zero

        if not onFloorLast && onFloor then body.EmitSignalFloorCollided()
        if not onCeilingLast && onCeiling then body.EmitSignalCeilingCollided()
        if not onWallLast && onWall then body.EmitSignalWallCollided(sign body.MoveSpeed)

        lastMotion <- body.GlobalPosition - startPos

        let inWater = body.IsInWater true
        if inWaterFirst then
            if not inWaterLast && inWater then body.EmitSignalWaterEntered()
            if inWaterLast && not inWater then body.EmitSignalWaterExited()
        else
            inWaterFirst <- true

    let param =
        body
        |> Compo.findOrAdd<MoonBody2D> (fun _ ->
            new MoonBody2D()
        )

    let gIndex = param.Snaps.Count
    do param.Snaps.Add(Vector3.Zero)

    let updateSnap () =
        let g = body.GetGravityDirection()
        param.Snaps[gIndex] <- Vector3(g.X, g.Y, Mathf.RadToDeg body.SlopeMaxAngle)

    let update delta =
        if body.AutoProcess then
            updateSnap ()

            let delta =
                if body.CustomFps > 0 then
                    1f / float32 body.CustomFps
                else
                    delta
            tick delta

    do
        updateSnap ()
        body |> Engine.addPhysicsDelta32Process update |> ignore

    [<GDMember>]
    member this.GetLastMoveSpeed() = lastMoveSpeed

    [<GDMember>]
    member this.GetLastMotion() = lastMotion

    [<GDMember>]
    member this.IsOnFloor() = onFloor

    [<GDMember>]
    member this.GetFloorNormal() = lastFloorNormal

    [<GDMember>]
    member this.IsOnCeiling() = onCeiling

    [<GDMember>]
    member this.IsOnWall() = onWall

[<FScript(typeof<MoonPlatformer3D>)>]
type MoonPlatformer3DScript(body : MoonPlatformer3D) =

    let mutable onFloor = false
    let mutable onCeiling = false
    let mutable onWall = false
    let mutable lastMoveVelocity = Vector3.Zero
    let mutable lastMotion = Vector3.Zero
    let mutable lastFloorNormal = Vector3.Zero
    let mutable inWaterFirst = false

    let updateGravity (delta : float32) =
        let waterAcc = body.IsInWater() && body.GravityFloatingHeight < 0f
        let gMax = if waterAcc then body.GravityWaterMaxSpeed else body.GravityMaxSpeed
        let gAcc = if waterAcc then body.GravityWaterAccSpeed else body.GravityAccSpeed
        let gDec = if waterAcc then body.GravityWaterDecSpeed else body.GravityDecSpeed
        body.Gravity <- Mathe.Accelerate(body.Gravity, gAcc, gDec, gMax, delta)

        if body.IsInWater() && body.GravityFloatingHeight >= 0f then
            let d = body.GetFloatingHeight() - body.GravityFloatingHeight
            body.Gravity <- body.Gravity - (body.Gravity * body.GravityFloatingDamp + d * body.GravityFloatingSpeed) * delta

    let tick (delta : float32) =
        let onFloorLast = onFloor
        let onCeilingLast = onCeiling
        let onWallLast = onWall
        let inWaterLast = body.IsInWater()
        let startPos = body.GlobalPosition

        onFloor <- false
        onCeiling <- false
        onWall <- false
        lastFloorNormal <- Vector3.Zero

        let mutable floorNormal = None

        let checkFloor (n : Vector3) =
            n.AngleTo(body.UpDirection) |> Math.Abs <= body.SlopeMaxAngle

        let snap motion =
            body.GetShapeCast().Build().QueryCollide(motion)
            |> Seq.tryFind (fun r -> checkFloor r.Normal)
            |> Option.iter (fun r ->
                let travel = motion * r.SafeFraction
                body.GlobalPosition <- body.GlobalPosition + travel
                floorNormal <- Some r.Normal
            )

        if body.EnableGravity then
            updateGravity delta

            let gravityDir = body.GetGravityDirection()
            let motion = gravityDir * body.Gravity * delta
            let down = body.Gravity >= 0f
            let check n =
                if down then
                    checkFloor n
                else
                    n.Dot gravityDir > 0f

            body.Slide(motion = motion, terminate = check)
            |> Option.map (fun c ->
                body.Gravity <- 0f
                if down then
                    floorNormal <- Some c.Result.Normal
                    onFloor <- true
                else
                    onCeiling <- true
            )
            |> Option.defaultWith (fun _ ->
                if onFloorLast && body.Gravity >= 0f then
                    let snapMotion = body.GetGravityDirection()
                    snap snapMotion
            )

        if body.EnableMove then
            let moveVelocity = body.MoveVelocity
            if moveVelocity = Vector3.Zero then
                lastMoveVelocity <- Vector3.Zero
            else

            let realMoveDir = moveVelocity.Normalized()
            let motion = moveVelocity * delta
            let shift =
                floorNormal |> Option.defaultValue Vector3.Zero
            let check (n : Vector3) =
                n.Dot realMoveDir < 0f && (n |> checkFloor |> not)
            body.Slide(motion = motion, shift = shift, terminate = check)
            |> Option.iter (fun _ ->
                onWall <- true
            )

            // snap

            if onFloor && body.Gravity >= 0f then
                let snapMotion = body.GetGravityDirection() * (motion.Length() + body.SlopeSnapLength)
                snap snapMotion

            // on wall fix

            if onWall && body.EnableGravity && body.Gravity >= 0f then
                let fixOffset = motion + body.UpDirection * body.SlopeFixLength
                let cast = body.GetShapeCast().Build ()
                if cast.QuerySolid fixOffset |> Seq.isEmpty then
                    let fixMotion = body.GetGravityDirection() * body.SlopeFixLength
                    cast.QueryCollide(fixMotion, offset = fixOffset)
                    |> Seq.tryFind (fun r -> checkFloor r.Normal)
                    |> Option.iter (fun r ->
                        let travel = fixMotion * r.SafeFraction
                        body.GlobalPosition <- body.GlobalPosition + fixOffset + travel
                        onWall <- false
                        onFloor <- true
                        floorNormal <- Some r.Normal
                        body.Gravity <- 0f
                    )

            lastMoveVelocity <- if onWall then Vector3.Zero else moveVelocity

        if onFloor then
            lastFloorNormal <- floorNormal |> Option.defaultValue Vector3.Zero

        if not onFloorLast && onFloor then body.EmitSignalFloorCollided()
        if not onCeilingLast && onCeiling then body.EmitSignalCeilingCollided()
        if not onWallLast && onWall then body.EmitSignalWallCollided(body.MoveVelocity.Normalized())

        lastMotion <- body.GlobalPosition - startPos

        let inWater = body.IsInWater true
        if inWaterFirst then
            if not inWaterLast && inWater then body.EmitSignalWaterEntered()
            if inWaterLast && not inWater then body.EmitSignalWaterExited()
        else
            inWaterFirst <- true

    let param =
        body
        |> Compo.findOrAdd<MoonBody3D> (fun _ ->
            new MoonBody3D()
        )

    let gIndex = param.Snaps.Count
    do param.Snaps.Add(Vector4.Zero)

    let updateSnap () =
        let g = body.GetGravityDirection()
        param.Snaps[gIndex] <- Vector4(g.X, g.Y, g.Z, Mathf.RadToDeg body.SlopeMaxAngle)

    let update delta =
        if body.AutoProcess then
            updateSnap ()

            let delta =
                if body.CustomFps > 0 then
                    1f / float32 body.CustomFps
                else
                    delta
            tick delta

    do
        updateSnap ()
        body |> Engine.addPhysicsDelta32Process update |> ignore

    [<GDMember>]
    member this.GetLastMoveVelocity() = lastMoveVelocity

    [<GDMember>]
    member this.GetLastMotion() = lastMotion

    [<GDMember>]
    member this.IsOnFloor() = onFloor

    [<GDMember>]
    member this.GetFloorNormal() = lastFloorNormal

    [<GDMember>]
    member this.IsOnCeiling() = onCeiling

    [<GDMember>]
    member this.IsOnWall() = onWall
