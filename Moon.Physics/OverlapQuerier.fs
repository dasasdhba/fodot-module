namespace Moon

open Godot

type OverlapQuerier2D(node : CollisionObject2D, param : PhysicsQueryBasicParameters) =

    let shapeQuery = PhysicsQueryShape2D(node, param)
    
    new (node : CollisionObject2D) = OverlapQuerier2D(node, PhysicsQueryBasicParameters.From node)
    
    interface IPhysicsQuery with
        member this.Param 
            with get () = (shapeQuery :> IPhysicsQuery).Param
            and set p = (shapeQuery :> IPhysicsQuery).Param <- p
            
    member this.Query<'a when 'a :> Node> (?offset : Vector2, ?maxResult : int, ?margin : float32) =
        shapeQuery.Build().QueryInside(?offset = offset, ?maxResult = maxResult, ?margin = margin)
        |> PhysicsQueryResult.chooseAndExclude shapeQuery (fun r ->
            match r.Collider with
            | :? Node as n -> n |> OwnerCompo.tryFind<'a>
            | _ -> None
        )

type OverlapQuerier3D(node : CollisionObject3D, param : PhysicsQueryBasicParameters) =

    let shapeQuery = PhysicsQueryShape3D(node, param)
    
    new (node : CollisionObject3D) = OverlapQuerier3D(node, PhysicsQueryBasicParameters.From node)
    
    interface IPhysicsQuery with
        member this.Param 
            with get () = (shapeQuery :> IPhysicsQuery).Param
            and set p = (shapeQuery :> IPhysicsQuery).Param <- p
            
    member this.Query<'a when 'a :> Node> (?offset : Vector3, ?maxResult : int, ?margin : float32) =
        shapeQuery.Build().QueryInside(?offset = offset, ?maxResult = maxResult, ?margin = margin)
        |> PhysicsQueryResult.chooseAndExclude shapeQuery (fun r ->
            match r.Collider with
            | :? Node as n -> n |> OwnerCompo.tryFind<'a>
            | _ -> None
        )