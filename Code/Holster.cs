using Sandbox;

public sealed class Holster : Component
{
    // Pelvis space: +X is forward, +Y is the wearer's left. The pistol
    // origin is the grip, so its holder sits farther around toward the buckle.
    [Property] public Vector3 Offset { get; set; } = new( 4.45f, -5.35f, 2.7f );
    [Property] public Angles RotationOffset { get; set; } = new( 0, 69, 0 );
    [Property] public Grabbable Item { get; set; }
    [Property] public Vector3 DrawOffset { get; set; } = new( 1.5f, -.5f, 7.5f );
    [Property, Range( .25f, 3 )] public float ExtractionSensitivity { get; set; } = 1;
    [Property, Range( 5, 90 )] public float MouseTravel { get; set; } = 34;
    [Property, Range( 0, .7f )] public float Retention { get; set; } = .4f;
    [Property, Range( 2, 9 )] public float InsertionRadius { get; set; } = 5;
    [Property, Range( 0, 1 )] public float AlignmentAssist { get; set; } = .65f;

    [Property] public string Accepts { get; set; }
    [Property] public bool LeftHand { get; set; }
    [Property] public bool SpawnPouches { get; set; } = true;
    [Property] public Vector3 FirstPouch { get; set; } = new( 4.15f, 4.85f, 1.65f );
    [Property] public Vector3 SecondPouch { get; set; } = new( 5.15f, 2.35f, 1.65f );
    [Property] public List<Holster> ExtraSlots { get; set; } = new();
    readonly List<Holster> slots = new();
    public IEnumerable<Holster> Slots => slots;
    GameObject wearer;
    internal GameObject Wearer => wearer;
    Vector3 lastGrip;
    Grabbable lastReleased;

    public enum SlotState { Seated, Drawing, Returning, Empty, Inserting }
    public SlotState State { get; private set; }
    public float Progress { get; private set; }
    public event System.Action<Grabbable> Extracted;
    public event System.Action<Grabbable> Stored;
    Rigidbody pelvis;
    Vector3 entryOffset;
    Rotation entryRotation;
    bool seatedWithGrip, insertionArmed;
    float stroke;
    Rotation Pose( Grabbable item ) => RotationOffset.ToRotation() * item.StorageAngles.ToRotation();
    Vector3 Seat( Grabbable item ) => Offset + RotationOffset.ToRotation() * item.StorageOffset;
    Vector3 Grip( Grabbable item ) => Seat( item ) + Pose( item ) * item.GripOffset;
    Vector3 Entrance( Vector3 grip ) => pelvis.WorldPosition + pelvis.WorldRotation * (grip + DrawOffset);
    public Vector3 Opening => Entrance( Item.IsValid() ? Grip( Item ) : lastGrip );
    public bool Constrains( HandInteractable held ) => held is Grabbable g && g.Storage.IsValid();
    internal bool WornBy( PhysicalHand hand ) => hand.GameObject == Wearer;
    public bool CanReach( PhysicalHand hand ) => Active && (!WornBy( hand ) || hand.IsLeft == LeftHand);

    public void Mount( Rigidbody hips )
    {
        if ( !Item.IsValid() ) Item = BeltProps.Pistol();
        Register( this, hips );
        foreach ( var extra in ExtraSlots )
            if ( extra.IsValid() && !slots.Contains( extra ) ) Register( extra, hips );
        if ( !SpawnPouches ) return;
        for ( int i = 0; i < 2; i++ )
        {
            var pouch = new GameObject( true, $"Pouch {i+1}" ) { Parent = GameObject };
            var slot = pouch.Components.Create<Holster>();
            slot.SpawnPouches = false;
            slot.LeftHand = true;
            slot.Offset = i == 0 ? FirstPouch : SecondPouch;
            slot.RotationOffset = new( 0, i == 0 ? -63 : -79, 0 );
            slot.DrawOffset = new( 1.25f, .5f, 6 );
            slot.MouseTravel = 24;
            slot.Item = BeltProps.Magazine( i );
            Register( slot, hips );
        }
    }

    void Register( Holster slot, Rigidbody hips )
    {
        slots.Add( slot );
        slot.wearer = GameObject;
        slot.pelvis = hips;
        slot.Setup();
    }

    void Setup()
    {
        lastGrip = Offset;
        if ( Item.IsValid() )
        {
            if ( string.IsNullOrEmpty( Accepts ) ) Accepts = Item.StorageType;
            Item.Storage = this;
            Item.Attach( pelvis.GameObject, Seat( Item ), Pose( Item ) );
        }
        else
        {
            State = SlotState.Empty;
            stroke = Progress = 1;
        }

        var strap = new GameObject( true, "Belt holder" ) { Parent = pelvis.GameObject };
        strap.LocalPosition = Offset + RotationOffset.ToRotation() * (LeftHand ? new Vector3( 0, 0, -.8f ) : new Vector3( 2.45f, 0, -2.65f ));
        strap.LocalRotation = RotationOffset.ToRotation();
        var leather = new Color( .18f, .105f, .065f );
        Block( strap, LeftHand ? new( 2.35f, 1.85f, 3 ) : new( 3.55f, 2.4f, 4.8f ), leather );

        // Connect the holder to the belt even when its offset is adjusted.
        var loop = new GameObject( true, "Belt loop" ) { Parent = pelvis.GameObject };
        // Project each holder onto the jeans' elliptical waistband.
        var center = strap.LocalPosition.WithZ( 0 );
        var radius = new Vector3( center.x / 4.45f, center.y / 6.8f, 0 ).Length;
        var belt = (center / System.MathF.Max( radius, .01f )).WithZ( 2.5f );
        var delta = strap.LocalPosition - belt;
        loop.LocalPosition = belt + delta * .5f;
        loop.LocalRotation = Rotation.FromToRotation( Vector3.Down, delta.Normal );
        Block( loop, new( .85f, .85f, delta.Length ), leather );
    }

    public void BeginReach( HandInteractable held )
    {
        foreach ( var slot in slots )
            if ( slot.IsValid() && slot.lastReleased == held ) slot.insertionArmed = true;
    }

    public bool Move( HandInteractable held, float pull, bool canInsert )
    {
        if ( held is not Grabbable part ) return false;
        if ( part.Storage.IsValid() ) return part.Storage.Travel( pull );
        Holster nearest = null;
        float best = float.MaxValue;
        foreach ( var slot in slots )
        {
            if ( !slot.IsValid() || !slot.Enabled || slot.State != SlotState.Empty || !slot.CanReach( part.Owner ) ) continue;
            if ( string.IsNullOrEmpty( slot.Accepts ) ? slot.lastReleased != part : slot.Accepts != part.StorageType ) continue;
            float distance = (part.GripPoint - slot.Entrance( slot.Grip( part ) )).Length;
            if ( distance > slot.InsertionRadius + 1 ) slot.insertionArmed = true;
            if ( !slot.insertionArmed && slot.lastReleased == part ) continue;
            if ( distance > slot.InsertionRadius || distance >= best ) continue;
            best = distance;
            nearest = slot;
        }
        if ( !canInsert || pull >= 0 || !nearest.IsValid() ) return false;
        nearest.StartInsertion( part );
        return nearest.Travel( pull );
    }

    void StartInsertion( Grabbable part )
    {
        State = SlotState.Inserting;
        Item = part;
        Item.Storage = this;
        var inverse = pelvis.WorldRotation.Inverse;
        entryOffset = inverse * (Item.WorldPosition - pelvis.WorldPosition) - Seat( Item ) - DrawOffset;
        entryRotation = inverse * Item.WorldRotation;
        Item.Attach( pelvis.GameObject, Seat( Item ) + DrawOffset + entryOffset, entryRotation );
    }

    bool Travel( float pull )
    {
        // Once seated, ignore hand jitter until the player releases the grip.
        if ( seatedWithGrip || State == SlotState.Returning ) return true;
        stroke = System.Math.Clamp( stroke + pull * ExtractionSensitivity / MouseTravel, 0, 1 );
        // Shorter movement per mouse unit near the lip gives the last part resistance.
        // Integrate the raw stroke so reversing the mouse always retraces the same path.
        Progress = stroke + Retention * stroke * (1 - stroke);
        ApplyPath();
        if ( Progress >= 1 )
        {
            bool draw = State != SlotState.Inserting;
            var part = Free();
            part.Carry( part.Owner );
            if ( draw ) Extracted?.Invoke( part );
        }
        else if ( Progress <= 0 )
        {
            bool inserted = State == SlotState.Inserting;
            State = SlotState.Seated;
            seatedWithGrip = inserted;
            if ( inserted ) Stored?.Invoke( Item );
        }
        else if ( State != SlotState.Inserting ) State = SlotState.Drawing;
        return true;
    }

    void ApplyPath()
    {
        float residual = State == SlotState.Inserting
            ? System.MathF.Pow( Progress, 1 + 8 * AlignmentAssist ) : 0;
        Item.LocalPosition = Seat( Item ) + DrawOffset * Progress + entryOffset * residual;
        Item.LocalRotation = State == SlotState.Inserting
            ? Rotation.Slerp( Pose( Item ), entryRotation, residual )
            : Pose( Item );
    }

    Grabbable Free()
    {
        insertionArmed = false;
        lastGrip = Grip( Item );
        lastReleased = Item;
        Item.Storage = null;
        Item = null;
        State = SlotState.Empty;
        stroke = Progress = 1;
        return lastReleased;
    }

    public bool CancelInsertion( HandInteractable held )
    {
        if ( held is not Grabbable part || !part.Storage.IsValid() || part.Storage.State != SlotState.Inserting ) return false;
        part.Storage.Free();
        part.Carry( part.Owner );
        return true;
    }

    internal bool ReleaseGrip( Grabbable item )
    {
        if ( Item != item ) return false;
        if ( State == SlotState.Inserting )
        {
            Free();
            return false;
        }
        seatedWithGrip = false;
        stroke = 0;
        if ( Progress > 0 ) State = SlotState.Returning;
        return true;
    }

    protected override void OnFixedUpdate()
    {
        if ( IsProxy ) return;
        if ( !Item.IsValid() )
        {
            State = SlotState.Empty;
            stroke = Progress = 1;
            return;
        }
        if ( State != SlotState.Returning ) return;
        Progress = System.MathF.Max( 0, Progress - Time.Delta * 5 );
        ApplyPath();
        if ( Progress == 0 ) State = SlotState.Seated;
    }

    static void Block( GameObject parent, Vector3 size, Color tint )
    {
        var mesh = new GameObject( true, "Block mesh" ) { Parent = parent };
        var renderer = mesh.Components.Create<ModelRenderer>();
        renderer.Model = Model.Load( "models/dev/box.vmdl" );
        renderer.Tint = tint;
        mesh.LocalScale = size / renderer.Model.Bounds.Size;
        mesh.LocalPosition = -renderer.Model.Bounds.Center * mesh.LocalScale;
    }
}
