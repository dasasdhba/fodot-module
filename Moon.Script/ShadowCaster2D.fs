namespace Moon

open System
open System.Threading
open Godot

type ShadowInfo2D = {
    Texture : Texture2D
    Transform : Transform2D
    ZIndex : int
    Modulate : Color
    SelfModulate : Color
    Material : Material
}

type IShadowCaster2D =
    abstract member ProcessShadow : float * ShadowInfo2D -> ShadowInfo2D

[<FScript>]
type private ShadowCaster2DScript(caster : ShadowCaster2D) =
    let physics =
        caster.ProcessCallback = ShadowCaster2D.ShadowCaster2DProcessCallback.Physics

    let items =
        caster.ShadowItems
        |> Seq.choose (fun p -> caster |> Node.tryGetNode<CanvasItem> p)
        |> Array.ofSeq

    let processor = lazy (
        caster |> GodotObject.tryGetScript<IShadowCaster2D>
    )

    let processShadow (progress : float) (info : ShadowInfo2D) =
        match processor.Value with
        | Some p -> p.ProcessShadow(progress, info)
        | None ->
            let m = info.Modulate
            let m = m |> Color.withA (m.A * float32 (1.0 - progress))
            { info with Modulate = m }

    let root =
        caster |> Node.tryGetNode<CanvasItem> caster.Root

    let mutable cleared = false

    let clear (drawer : DrawProcess2D) =
        let a = AsyncNode.New drawer physics CancellationToken.None
        task {
            if cleared then () else
            cleared <- true

            do! a.Until (Unit (fun _ -> drawer.GetQueuedTaskCount() <= 0))
            drawer.QueueFree ()
        }

    let mutable idx = 0

    let emit (drawer : DrawProcess2D) =
        let infos =
            items
            |> Array.filter (fun c ->
                caster.ForceVisible |> not || c.IsVisibleInTree ()
            )
            |> Array.choose (fun c ->
                match c |> CanvasItem.tryGetTexture with
                | Some t ->
                    let material =
                        if c.Material = null then
                            null
                        elif caster.DuplicateMaterial then
                            c.Material.Duplicate(true) :?> Material
                        else
                            c.Material

                    {
                        Transform = c.GetGlobalTransform()
                        ZIndex = c.ZIndex + caster.ZIndex
                        Modulate = c.Modulate
                        SelfModulate = c.SelfModulate
                        Material = material
                        Texture = t
                    } |> Some
                | _ -> None
            )

        if infos.Length = 0 then () else

        let index = idx
        let time = caster.ShadowTime
        let mutable timer = 0.0
        drawer.AddDrawProcess (fun delta ->
            timer <- timer + delta
            let s = timer / time
            for info in infos do
                let info = processShadow s info
                drawer.SetDrawGlobal true
                drawer.SetDrawIndex index
                drawer.SetDrawTransform info.Transform
                drawer.SetDrawZIndex info.ZIndex
                drawer.SetDrawModulate info.Modulate
                drawer.SetDrawSelfModulate info.SelfModulate
                drawer.SetDrawMaterial info.Material
                drawer.QueuedDrawTexture(info.Texture, Vector2.Zero)

            s >= 1.0
        )

    let update (drawer : DrawProcess2D) =
        drawer |> Action.repeat caster.Interval physics (fun _ ->
            if caster.Emitting then
                emit drawer
                idx <- idx + 1
            else
                idx <- 0
        )

    do caster |> Node.whenReady (fun _ ->
        root |> Option.iter (fun r ->
            let draw = new DrawProcess2D()
            draw.MaxDrawingTask <-
                (Math.Ceiling(caster.ShadowTime / caster.Interval) |> uint) + 1u
            r |> Node.addSibling draw
            r
            |> Node.getDeleteEvent
            |> _.Add(fun _ -> clear draw |> ignore)

            update draw |> ignore
        )
    )
