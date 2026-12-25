using Sandbox;

// Fixed creation order, independent of subsequent reparenting, drops and transfers.
internal static class WalkerView
{
    public static void Collect( List<GameObject> nodes, PlayerBody rig, Holster belt )
    {
        nodes.AddRange( rig.Segments );
        foreach ( var side in rig.Sides ) nodes.Add( side.Wrist );
        foreach ( var slot in belt.Slots )
        {
            if ( !slot.Item.IsValid() ) continue;
            nodes.Add( slot.Item.GameObject );
            if ( slot.Item is not PistolProp pistol ) continue;
            nodes.Add( pistol.Slide );
            nodes.Add( pistol.Catch );
            nodes.Add( pistol.MagazineSocket.Installed.GameObject );
        }
    }

    public static PlayerBody Build( List<GameObject> nodes )
    {
        var root = new GameObject( true, "Walker replica" ) { NetworkMode = NetworkMode.Never };
        var rig = root.Components.Create<PlayerBody>();
        rig.Build( true );
        var belt = root.Components.Create<Holster>();
        belt.Mount( rig.Hips );
        Collect( nodes, rig, belt );
        foreach ( var slot in belt.Slots ) slot.Enabled = false;
        return rig;
    }

    public static void MakeVisual( List<GameObject> nodes )
    {
        foreach ( var node in nodes )
        {
            if ( node.GetComponent<Grabbable>() is not {} item ) continue;
            item.Enabled = false;
            item.Body.Enabled = false;
            foreach ( var shape in node.GetComponents<Collider>( true ) ) shape.Enabled = false;
            if ( node.GetComponent<ItemSocket>() is {} socket ) socket.Enabled = false;
            // Props can move independently of their initial belt, socket or hand.
            node.Parent = null;
        }
    }
}
