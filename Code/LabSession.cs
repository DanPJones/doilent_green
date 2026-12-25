using Sandbox;
using Sandbox.Network;

// Two-seat listen server. Only the host runs joints, contacts and grip arbitration.
public sealed class LabSession : Component
{
    Walking host, guest;
    Connection peer;
    readonly List<GameObject> nodes = new();
    PlayerBody localView;
    bool spawned;
    float lastInput;
    int sequence, received;
    Transform[] latest;
    Transform camera;
    bool external;
    float fov, originalFov, originalNear;

    public static void StartHost( Walking walker )
    {
        var session = new GameObject( true, "Movement lab session" ).Components.Create<LabSession>();
        session.host = walker;
        if ( !Networking.IsActive && !Networking.IsConnecting )
            Networking.CreateLobby( new LobbyConfig { Hidden = true, MaxPlayers = 2,
                Privacy = LobbyPrivacy.Private, DestroyWhenHostLeaves = true } );
    }

    protected override void OnUpdate()
    {
        if ( !Networking.IsActive ) return;
        if ( !Networking.IsHost )
        {
            SendControls( WalkerInput.Read() );
            return;
        }
        if ( !host.IsValid() ) return;
        if ( !spawned )
        {
            GameObject.NetworkSpawn();
            spawned = true;
            foreach ( var body in Scene.GetAllComponents<Rigidbody>().ToArray() )
                if ( body.GameObject.Parent?.Name == "Movement Lab" )
                    body.GameObject.NetworkSpawn();
        }
        var connection = Connection.All.FirstOrDefault( c => c != Connection.Local && c.IsActive );
        if ( connection != peer )
        {
            if ( guest.IsValid() )
            {
                guest.Hand.Interrupt();
                guest.ApplyInput( default );
                guest.GameObject.Enabled = false;
            }
            peer = connection;
            if ( peer == null ) return;
            if ( !guest.IsValid() ) CreateGuest();
            else guest.GameObject.Enabled = true;
            Log.Info( "Movement lab: second player connected" );
        }
        if ( peer != null && Time.Now - lastInput > .5f && guest.Rig.Hips.IsValid() )
            guest.ApplyInput( default );
    }

    void CreateGuest()
    {
        var root = new GameObject( false, "Second walker" )
        {
            NetworkMode = NetworkMode.Never,
            WorldPosition = new Vector3( -64, 36, 0 )
        };
        guest = root.Components.Create<Walking>();
        guest.Guest = true;
        guest.SpawnInteractionSamples = false;
        root.Enabled = true;
    }

    // Reliable input preserves short grip presses and mouse deltas.
    [Rpc.Host( NetFlags.Reliable )]
    void SendControls( WalkerInput input )
    {
        if ( peer == null || Rpc.Caller != peer || !guest.IsValid() || guest.Hand.Right == null ) return;
        if ( !float.IsFinite( input.Look.pitch ) || !float.IsFinite( input.Look.yaw )
            || !float.IsFinite( input.Move.Length ) || !float.IsFinite( input.Wheel ) ) return;
        input.Look.roll = 0;
        lastInput = Time.Now;
        guest.ApplyInput( input );
    }

    protected override void OnFixedUpdate()
    {
        if ( !Networking.IsHost || peer == null || !guest.IsValid() || guest.Nodes.Count == 0 ) return;
        if ( nodes.Count == 0 )
        {
            // Only simulated bodies need grip points, never the client replicas.
            host.Rig.EnablePlayerGrabs();
            guest.Rig.EnablePlayerGrabs();
            nodes.AddRange( host.Nodes );
            nodes.AddRange( guest.Nodes );
            nodes.AddRange( host.Samples );
        }
        var poses = new Transform[nodes.Count];
        for ( int i = 0; i < nodes.Count; ++i ) poses[i] = nodes[i].WorldTransform;
        Present( ++sequence, poses, guest.CameraPose(), guest.ExternalView, guest.FirstPersonFov, host.SpawnInteractionSamples );
    }

    [Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Unreliable )]
    void Present( int tick, Transform[] poses, Transform eyes, bool thirdPerson, float firstFov, bool samples )
    {
        if ( Networking.IsHost || tick <= received ) return;
        if ( nodes.Count == 0 )
        {
            WalkerView.Build( nodes );
            localView = WalkerView.Build( nodes );
            if ( samples ) nodes.AddRange( InteractionSamples.Build() );
            WalkerView.MakeVisual( nodes );
            originalFov = Scene.Camera.FieldOfView;
            originalNear = Scene.Camera.ZNear;
            Log.Info( $"Movement lab: {nodes.Count} shared transforms, received {poses.Length}" );
        }
        if ( poses.Length != nodes.Count ) return;
        received = tick;
        latest = poses;
        camera = eyes;
        external = thirdPerson;
        fov = firstFov;
    }

    protected override void OnPreRender()
    {
        if ( latest == null || !localView.IsValid() ) return;
        for ( int i = 0; i < nodes.Count; ++i )
            nodes[i].WorldTransform = latest[i];
        foreach ( var mesh in localView.Head.GetComponentsInChildren<ModelRenderer>() )
            mesh.RenderType = external ? ModelRenderer.ShadowRenderType.On : ModelRenderer.ShadowRenderType.ShadowsOnly;
        Scene.Camera.FieldOfView = external ? originalFov : fov;
        Scene.Camera.ZNear = external ? originalNear : 1;
        Scene.Camera.WorldPosition = camera.Position;
        Scene.Camera.WorldRotation = camera.Rotation;
    }
}
