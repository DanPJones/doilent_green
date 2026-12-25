using Sandbox;
using Sandbox.Network;

// The host owns physics. Seats stay stable so a transferred item keeps its
// original replication slot even when its first owner disconnects.
public sealed class LabSession : Component
{
    const int Capacity = 8;
    sealed class Seat
    {
        public Walking Player;
        public Connection Peer;
        public float LastInput;
        public bool Ready;
    }

    readonly List<Seat> seats = new();
    readonly Dictionary<Connection, Seat> guests = new();
    bool spawned;
    int sequence;

    public static void StartHost( Walking walker )
    {
        var session = new GameObject( true, "Movement lab session" ).Components.Create<LabSession>();
        session.seats.Add( new Seat { Player = walker } );
        if ( !Networking.IsActive && !Networking.IsConnecting )
            Networking.CreateLobby( new LobbyConfig { Hidden = true, MaxPlayers = Capacity,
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
        if ( seats.Count == 0 ) return;
        if ( !spawned )
        {
            GameObject.NetworkSpawn();
            spawned = true;
            foreach ( var body in Scene.GetAllComponents<Rigidbody>().ToArray() )
                if ( body.GameObject.Parent?.Name == "Movement Lab" )
                    body.GameObject.NetworkSpawn();
        }
        foreach ( var seat in seats )
        {
            if ( seat.Peer == null ) continue;
            if ( !seat.Peer.IsActive || !Connection.All.Contains( seat.Peer ) )
            {
                guests.Remove( seat.Peer );
                seat.Peer = null;
                seat.Player.Hand.Interrupt();
                seat.Player.ClearInput();
                seat.Player.GameObject.Enabled = false;
            }
            else if ( Time.Now - seat.LastInput > .5f && seat.Ready )
                seat.Player.ClearInput();
        }
        foreach ( var peer in Connection.All )
        {
            if ( peer == Connection.Local || !peer.IsActive || guests.ContainsKey( peer ) ) continue;
            var seat = seats.Skip( 1 ).FirstOrDefault( s => s.Peer == null );
            if ( seat == null )
            {
                if ( seats.Count >= Capacity ) break;
                seat = new Seat { Player = CreateGuest( seats.Count ) };
                seats.Add( seat );
            }
            seat.Peer = peer;
            seat.LastInput = Time.Now;
            guests.Add( peer, seat );
            seat.Player.GameObject.Enabled = true;
            Log.Info( $"Movement lab: {guests.Count + 1}/{Capacity} players" );
        }
    }

    Walking CreateGuest( int index )
    {
        int row = (index - 1) / 2;
        var root = new GameObject( false, $"Walker {index + 1}" )
        {
            NetworkMode = NetworkMode.Never,
            WorldPosition = new Vector3( -64 - 56 * row, index % 2 == 1 ? 36 : -36, 0 )
        };
        var guest = root.Components.Create<Walking>();
        guest.Guest = true;
        guest.SpawnInteractionSamples = false;
        return guest;
    }

    // Reliable input preserves short grip presses and mouse deltas.
    [Rpc.Host( NetFlags.Reliable )]
    void SendControls( WalkerInput input )
    {
        if ( !guests.TryGetValue( Rpc.Caller, out var seat ) || !seat.Ready ) return;
        if ( !float.IsFinite( input.Look.pitch ) || !float.IsFinite( input.Look.yaw )
            || !float.IsFinite( input.Move.Length ) || !float.IsFinite( input.Wheel ) ) return;
        input.Look.roll = 0;
        seat.LastInput = Time.Now;
        seat.Player.ApplyInput( input );
    }

    protected override void OnFixedUpdate()
    {
        if ( !Networking.IsHost || guests.Count == 0 ) return;
        sequence++;
        for ( int i = 0; i < seats.Count; i++ )
        {
            var seat = seats[i];
            var player = seat.Player;
            if ( player.Nodes.Count == 0 ) continue;
            if ( !seat.Ready )
            {
                player.Rig.EnablePlayerGrabs();
                seat.Ready = true;
            }

            // One small packet per walker, independent of lobby size.
            int visible = 0;
            for ( int j = 0; j < player.Nodes.Count; j++ )
                if ( player.Nodes[j].Active ) visible |= 1 << j;
            Present( sequence, i, Snapshot( player.Nodes ), visible );
            if ( seat.Peer == null ) continue;
            using ( Rpc.FilterInclude( seat.Peer ) )
                SetView( sequence, i, player.CameraPose(), player.ExternalView, player.FirstPersonFov );
        }
        var samples = seats[0].Player.Samples;
        if ( samples.Count > 0 ) Present( sequence, -1, Snapshot( samples ), -1 );
    }

    static Transform[] Snapshot( List<GameObject> nodes )
    {
        var poses = new Transform[nodes.Count];
        for ( int i = 0; i < nodes.Count; ++i ) poses[i] = nodes[i].WorldTransform;
        return poses;
    }

    sealed class Replica
    {
        public readonly List<GameObject> Nodes = new();
        public PlayerBody Rig;
        public int Tick;
        public Transform[] Poses;
    }

    readonly Dictionary<int, Replica> replicas = new();
    int viewTick, localSeat = -1;
    Transform camera;
    bool external;
    float fov, originalFov, originalNear;

    [Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Unreliable )]
    void Present( int tick, int index, Transform[] poses, int visible )
    {
        if ( Networking.IsHost ) return;
        if ( !replicas.TryGetValue( index, out var replica ) )
        {
            replica = new Replica();
            if ( index < 0 ) replica.Nodes.AddRange( InteractionSamples.Build() );
            else replica.Rig = WalkerView.Build( replica.Nodes );
            WalkerView.MakeVisual( replica.Nodes );
            replicas.Add( index, replica );
        }
        if ( tick <= replica.Tick || poses.Length != replica.Nodes.Count ) return;
        replica.Tick = tick;
        replica.Poses = poses;
        for ( int i = 0; i < poses.Length; ++i )
        {
            bool enabled = (visible & (1 << i)) != 0;
            if ( replica.Nodes[i].Enabled != enabled ) replica.Nodes[i].Enabled = enabled;
        }
    }

    [Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Unreliable )]
    void SetView( int tick, int index, Transform eyes, bool thirdPerson, float firstFov )
    {
        if ( Networking.IsHost || tick <= viewTick ) return;
        if ( localSeat < 0 )
        {
            originalFov = Scene.Camera.FieldOfView;
            originalNear = Scene.Camera.ZNear;
        }
        viewTick = tick;
        localSeat = index;
        camera = eyes;
        external = thirdPerson;
        fov = firstFov;
    }

    protected override void OnPreRender()
    {
        foreach ( var replica in replicas.Values )
        {
            if ( replica.Poses == null ) continue;
            for ( int i = 0; i < replica.Nodes.Count; ++i )
                replica.Nodes[i].WorldTransform = replica.Poses[i];
        }
        if ( localSeat < 0 || !replicas.TryGetValue( localSeat, out var local ) ) return;
        foreach ( var mesh in local.Rig.Head.GetComponentsInChildren<ModelRenderer>() )
            mesh.RenderType = external ? ModelRenderer.ShadowRenderType.On : ModelRenderer.ShadowRenderType.ShadowsOnly;
        Scene.Camera.FieldOfView = external ? originalFov : fov;
        Scene.Camera.ZNear = external ? originalNear : 1;
        Scene.Camera.WorldPosition = camera.Position;
        Scene.Camera.WorldRotation = camera.Rotation;
    }
}
