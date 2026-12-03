namespace Moon

[<FScript>]
type private NodeToggleScript(node: NodeToggle) =

    let toggle =
        SmoothToggle(node, node.EditorFlag, node.EditorTime, node.EditorPhysics)

    let update v =
        let iv =
            match node.Interpolation with
            | NodeToggle.InterpMode.Quad -> (2.0 - v) * v
            | NodeToggle.InterpMode.Cubic -> (3.0 - 2.0 * v) * v * v
            | _ -> v
        node.OnValueUpdated v

    do
        toggle.Bind update
        toggle.FullyOn.Add node.EmitSignalFullyOn
        toggle.FullyOff.Add node.EmitSignalFullyOff

        node.Toggle <- toggle

        node.add_Ready (fun _ ->
            toggle.Value <- node.EditorValue
            toggle.Paused <- node.EditorPaused
        )
