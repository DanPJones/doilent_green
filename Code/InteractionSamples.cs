using Sandbox;

// Standalone fixtures for the movement lab. Spawn once for the local walker.
internal static class InteractionSamples
{
    public static List<GameObject> Build()
    {
        Box( "Test table", new( 54, -62, 32 ), new( 28, 64, 3 ), new( .36f, .28f, .22f ) );
        foreach ( int x in new[] { 44, 64 } )
            foreach ( int y in new[] { -36, -88 } )
                Box( "Leg", new( x, y, 15.25f ), new( 3, 3, 30.5f ), new( .22f, .2f, .18f ) );
        var carton = Box( "Pizza carton", new( 53, -74, 35 ), new( 17, 17, 3 ), new( .91f, .76f, .52f ), new Vector3( -6, -5, 1 ) );
        carton.AutomaticSupport = true;
        carton.SecondaryOffset = new( -6, 5, 1 );
        carton.ForwardPosition = new( 18, 3, -6 );
        var sample = Box( "Table sample", new( 48, -47, 38 ), new( 6, 6, 9 ), new( .15f, .68f, .75f ), new Vector3( -3, 0, 2 ) );
        var floor = Box( "Floor sample", new( 19, -39, 7 ), new( 10, 10, 14 ), new( .67f, .87f, .26f ), new Vector3( -5, 0, 3 ) );

        // From spawn, face forward with the light on the right and cell on the left.
        Box( "Worktop", new( 68, 48, 32 ), new( 26, 60, 3 ), new( .31f, .32f, .34f ) );
        foreach ( int y in new[] { 22, 74 } )
            Box( "Trestle", new( 68, y, 15.25f ), new( 21, 3, 30.5f ), new( .24f, .25f, .26f ) );
        var bar = Box( "Long case", new( 71, 62, 36 ), new( 6, 23, 5 ), new( .24f, .51f, .32f ), new Vector3( -3, -6, 1 ) );
        bar.AutomaticSupport = true;
        bar.SecondaryOffset = new( -3, 6, 1 );
        bar.ForwardPosition = new( 19, 3, -4 );

        var light = Box( "Flashlight", new( 64, 28, 36 ), new( 13, 5, 5 ), new( .95f, .61f, .12f ), new Vector3( -4, 0, 2 ) );
        light.AutomaticSupport = true;
        light.SecondaryOffset = new( 2, 2, 1 );
        light.ForwardPosition = new( 16, 5, -5 );
        var socket = light.Components.Create<ItemSocket>();
        socket.Receiver = light;
        socket.Accepts = "cell";
        socket.Offset = new( -8, 1, 0 );
        var cell = Box( "Battery", new( 62, 45, 36 ), new( 4, 4, 5 ), new( .85f, .16f, .12f ), new Vector3( -2, 0, 2 ) );
        cell.Connector = "cell";
        return new() { carton.GameObject, sample.GameObject, floor.GameObject,
            bar.GameObject, light.GameObject, cell.GameObject };
    }

    static Grabbable Box( string name, Vector3 position, Vector3 size, Color color, Vector3? grip = null )
    {
        var obj = new GameObject( true, name ) { WorldPosition = position, NetworkMode = NetworkMode.Never };
        var mesh = new GameObject( true, "Mesh" ) { Parent = obj };
        var renderer = mesh.Components.Create<ModelRenderer>();
        renderer.Model = Model.Load( "models/dev/box.vmdl" );
        renderer.Tint = color;
        mesh.LocalScale = size / renderer.Model.Bounds.Size;
        mesh.LocalPosition = -renderer.Model.Bounds.Center * mesh.LocalScale;
        obj.Components.Create<BoxCollider>().Scale = size;
        if ( !grip.HasValue ) return null;
        var body = obj.Components.Create<Rigidbody>();
        body.MassOverride = 2;
        var item = obj.Components.Create<Grabbable>();
        item.Body = body;
        item.GripOffset = grip.Value;
        return item;
    }
}
