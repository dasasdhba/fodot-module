module Moon.GlobalStage

open Moon
open Godot
open Godot.Editor
open FSharp.Generic

// this one works fine for single stage game
// for multiple stage case, it's encouraged to write your own global stage
// and set up some debug config for easy testing

let mutable private instance : Control = null

let getInstance () =
    instance
    |> Option.ofObj
    |> Option.bind (fun c -> c |> FScript.tryGet<Stage>)
    |> Option.defaultWith (fun _ -> failwith "GlobalStage singleton is not created yet.")

[<FScript("global_stage")>]
type private GlobalStage (node : Control) =
    do if Singleton.attach node &instance then
        Logger.push "GlobalStage loaded."

    static let entryCutscene = new NodePath "%EntryCutscene"

    do node.add_Ready (fun _ ->
        let first =
#if DEBUG
            MoonEditor.GetDebugParam("moon_debug_scene")
            |> Dict.tryGetValue "path"
            |> Option.map Variant.toType<string>
            |> Option.defaultValue MoonEditor.ProjectMainScene
#else
            MoonEditor.ProjectMainScene
#endif

        let stage = node |> FScript.attach<Stage>
        let cutscene = node |> Node.getCutsceneConfig entryCutscene
        stage.QueueChange(first, cutscene) |> Task.forget
    )
