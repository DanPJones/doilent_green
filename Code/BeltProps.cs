using Sandbox;

// Faceted side profiles share the character mesh builder and its flat tint batches.
internal static class BeltProps
{
    static readonly Color Steel = new( .18f, .205f, .23f );
    static readonly Color Edge = new( .34f, .36f, .37f );
    static readonly Color Frame = new( .115f, .13f, .15f );
    static readonly Color Rubber = new( .068f, .062f, .06f );
    static readonly Color Rib = new( .155f, .145f, .135f );

    static GameObject Part( GameObject parent, string name )
    {
        var part = new GameObject( true, name ) { Parent = parent };
        part.LocalPosition = Vector3.Zero;
        part.LocalRotation = Rotation.Identity;
        return part;
    }

    static void Shape( GameObject root, Vector3 center, Vector3 size )
    {
        var collider = root.Components.Create<BoxCollider>( false );
        collider.Center = center;
        collider.Scale = size;
    }

    static T Prop<T>( GameObject root, float mass ) where T : Grabbable, new()
    {
        root.NetworkMode = NetworkMode.Never;
        var body = root.Components.Create<Rigidbody>( false );
        body.MassOverride = mass;
        var item = root.Components.Create<T>();
        item.Body = body;
        return item;
    }

    public static PistolProp Pistol()
    {
        var root = new GameObject( true, "Harbor 92" );
        Shape( root, new( 2.2f, 0, 2.27f ), new( 8.5f, 1.55f, 2 ) );
        Shape( root, new( -.15f, 0, -.48f ), new( 2.3f, 1.7f, 3.7f ) );
        var prop = Prop<PistolProp>( root, 1 );
        prop.StorageType = "sidearm";
        prop.StorageAngles = new( 77, 0, 0 );
        prop.ForwardPosition = new( 24.57f, 5, 5 );
        prop.Slide = Part( root, "Slide" );
        var grip = prop.Slide.Components.Create<SlideGrip>();
        grip.Pistol = prop;
        grip.GripOffset = new( -1.35f, .2f, 3.95f );
        prop.Catch = Part( root, "Magazine catch" );

        var socket = root.Components.Create<ItemSocket>();
        socket.Receiver = prop;
        socket.Accepts = "magazine";
        socket.InsertSound = ResourceLibrary.Get<SoundEvent>( "sounds/harbor_mag_insert.sound" );
        socket.EjectSound = ResourceLibrary.Get<SoundEvent>( "sounds/harbor_mag_release.sound" );
        socket.AllowHandRemoval = false;
        socket.Offset = new( -.08f, 0, -.12f );
        socket.EntryOffset = new( -.55f, 0, -2.2f );
        socket.Orientation = new( 14, 0, 0 );
        socket.Tolerance = 8;
        prop.MagazineSocket = socket;
        socket.Install( Magazine( 2 ) );

        var mesh = new Tailor();
        mesh.Profile( Frame, 0, .73f, new(-1.88f,-2.18f), new(.54f,-2.28f), new(1.61f,1.75f), new(-1.02f,1.75f) );
        mesh.Profile( Frame, 0, .74f, new(-1.15f,1.1f), new(5.55f,1.1f), new(6.15f,1.6f), new(6.15f,2.05f), new(-2.1f,2.05f), new(-2.1f,1.62f) );
        // Open guard, curved trigger and exposed hammer.
        mesh.Profile( Frame, 0, .38f, new(.86f,-.46f), new(3.05f,-.46f), new(3.25f,-.21f), new(.9f,-.21f) );
        mesh.Profile( Frame, 0, .38f, new(2.94f,-.32f), new(3.2f,-.28f), new(3.54f,1.25f), new(3.22f,1.25f) );
        mesh.Profile( Steel, 0, .18f, new(1.72f,.28f), new(1.92f,.15f), new(2.2f,1.2f), new(1.8f,1.2f) );
        mesh.Profile( Steel, 0, .25f, new(-2,1.9f), new(-1.58f,2.3f), new(-2.28f,3), new(-2.52f,2.78f) );
        foreach ( int sign in new[] { -1, 1 } )
        {
            mesh.Profile( Rubber, sign * .78f, .115f, new(-1.79f,-2.09f), new(.39f,-2.09f), new(1.09f,.72f), new(.74f,1.24f), new(-.85f,1.24f) );
            for ( int i = 0; i < 10; i++ )
            {
                float z = -1.94f + .25f * i;
                float x = -1.57f + .067f * i;
                mesh.Profile( Rib, sign * .9f, .018f, new(x,z), new(x+1.75f,z+.27f), new(x+1.75f,z+.34f), new(x,z+.07f) );
            }
            mesh.Profile( Steel, sign * .8f, .09f, new(-.35f,1.47f), new(1.2f,1.47f), new(1.45f,1.75f), new(-.35f,1.75f) );
        }
        mesh.AttachTo( root, "Alloy frame and ribbed stocks", Vector3.One );
        mesh.Profile( Edge, .93f, .1f, new(.65f,.69f), new(1.14f,.69f), new(1.17f,1.05f), new(.75f,1.05f) );
        mesh.AttachTo( prop.Catch, "Button", Vector3.One );

        mesh.Profile( Steel, 0, .78f, new(-1.96f,1.94f), new(6.54f,1.94f), new(6.54f,3.05f), new(6.28f,3.27f), new(-1.72f,3.27f), new(-1.96f,3) );
        mesh.Profile( Frame, 0, .58f, new(-1.72f,3.26f), new(6.28f,3.26f), new(6.13f,3.42f), new(-1.62f,3.42f) );
        mesh.Profile( Rubber, 0, .12f, new(5.65f,3.4f), new(6.1f,3.4f), new(6.1f,3.69f), new(5.86f,3.69f) );
        mesh.Profile( Rubber, 0, .44f, new(6.53f,2.18f), new(6.6f,2.18f), new(6.6f,2.97f), new(6.53f,2.97f) );
        foreach ( int sign in new[] { -1, 1 } )
        {
            mesh.Profile( Rubber, sign * .37f, .22f, new(-1.54f,3.38f), new(-.88f,3.38f), new(-1.12f,3.73f), new(-1.54f,3.73f) );
            mesh.Profile( Edge, sign * .77f, .021f, new(2.5f,3.19f), new(6.27f,3.19f), new(6.2f,3.26f), new(3.05f,3.26f) );
            for ( int i = 0; i < 6; i++ )
            {
                float x = -1.8f + .23f * i;
                mesh.Profile( Frame, sign * .785f, .016f, new(x,2.06f), new(x+.1f,2.06f), new(x+.32f,3.08f), new(x+.22f,3.08f) );
            }
        }
        mesh.Profile( Edge, 0, .51f, new(.68f,3.39f), new(2.7f,3.39f), new(2.64f,3.44f), new(.72f,3.44f) );
        mesh.AttachTo( prop.Slide, "Blued steel", Vector3.One );
        return prop;
    }

    public static MagazineProp Magazine( int index )
    {
        var root = new GameObject( true, $"Magazine {index + 1}" );
        Shape( root, Vector3.Zero, new( 1.85f, 1.12f, 5 ) );
        var prop = Prop<MagazineProp>( root, .4f );
        prop.Marking = root.Name;
        prop.StorageType = "magazine";
        prop.Connector = "magazine";
        prop.GripOffset = new( 0, 0, .65f );
        prop.ForwardPosition = new( 15, 1, -6 );
        prop.AttachmentPoint = Part( root, "Accessory mount" );
        prop.AttachmentPoint.LocalPosition = Vector3.Up * 2.5f;
        var mesh = new Tailor();
        mesh.Profile( Steel, 0, .52f, new(-.92f,-2.3f), new(.92f,-2.3f), new(.88f,2.16f), new(.6f,2.5f), new(-.84f,2.5f) );
        mesh.Profile( Rubber, 0, .65f, new(-1.08f,-2.58f), new(1.1f,-2.58f), new(1.06f,-2.18f), new(-1.05f,-2.18f) );
        mesh.Profile( Edge, 0, .54f, new(-.85f,2.19f), new(.81f,2.19f), new(.6f,2.4f), new(-.85f,2.4f) );
        for ( int i = 0; i <= index; i++ )
        {
            float z = 1.1f + .27f * i;
            mesh.Profile( new Color(.72f,.59f,.31f), 0, .55f, new(-.93f,z), new(.89f,z), new(.89f,z+.14f), new(-.93f,z+.14f) );
        }
        mesh.AttachTo( root, "Stamped steel", Vector3.One );
        return prop;
    }
}
