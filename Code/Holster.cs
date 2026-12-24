using Sandbox;

public sealed class Holster : Component
{
    [Property] public Vector3 Offset { get; set; } = new( 5, -11.5f, -3 );
    [Property] public Angles RotationOffset { get; set; } = new( 0, -8, 0 );
    [Property] public Grabbable Item { get; set; }
    [Property] public Vector3 DrawOffset { get; set; } = new( .5f, -.5f, 7.5f );
    [Property, Range( .25f, 3 )] public float ExtractionSensitivity { get; set; } = 1;
    [Property, Range( 5, 90 )] public float MouseTravel { get; set; } = 34;
    [Property, Range( 0, .7f )] public float Retention { get; set; } = .4f;
    [Property, Range( 2, 9 )] public float InsertionRadius { get; set; } = 5;
    [Property, Range( 0, 1 )] public float AlignmentAssist { get; set; } = .65f;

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
    public Vector3 LocalGrip( float progress ) => Offset + DrawOffset * progress + RotationOffset.ToRotation() * Item.GripOffset;
    public Vector3 Opening => pelvis.WorldPosition + pelvis.WorldRotation * LocalGrip( 1 );
    public bool Constrains( HandInteractable held ) => Item.IsValid() && held == Item && State != SlotState.Empty;

    public void Mount( Rigidbody hips )
    {
        if ( !Item.IsValid() ) Item = Placeholder();
        pelvis = hips;
        Item.Storage = this;
        Item.Attach( hips.GameObject, Offset, RotationOffset.ToRotation() );

        var strap = new GameObject( true, "Belt holder" ) { Parent = hips.GameObject };
        strap.LocalPosition = Offset + RotationOffset.ToRotation() * new Vector3( 0, 1.5f, -1.5f );
        strap.LocalRotation = RotationOffset.ToRotation();
        var leather = new Color( .18f, .105f, .065f );
        Block( strap, new( 5, 5, 2.3f ), leather );

        // Connect the holder to the belt even when its offset is adjusted.
        var loop = new GameObject( true, "Belt loop" ) { Parent = hips.GameObject };
        var belt = new Vector3( 2.3f, -5.4f, 2.5f );
        var delta = strap.LocalPosition - belt;
        loop.LocalPosition = belt + delta * .5f;
        loop.LocalRotation = Rotation.FromToRotation( Vector3.Down, delta.Normal );
        Block( loop, new( 3.4f, 1.15f, delta.Length ), leather );
    }

    public void BeginReach( HandInteractable held ) => insertionArmed = Item.IsValid() && held == Item;

    // RMB alone only grips. Travel is signed mouse displacement, never elapsed time.
    public bool Move( HandInteractable held, float pull, bool canInsert )
    {
        if ( !Item.IsValid() || held != Item ) return false;
        if ( State == SlotState.Empty )
        {
            // Re-enter hand control or clear the opening before starting another insertion.
            float distance = (Item.GripPoint - Opening).Length;
            if ( distance > InsertionRadius + 1 ) insertionArmed = true;
            if ( !canInsert || !insertionArmed || pull >= 0 || distance > InsertionRadius ) return false;
            State = SlotState.Inserting;
            Item.Storage = this;
            var inverse = pelvis.WorldRotation.Inverse;
            entryOffset = inverse * (Item.WorldPosition - pelvis.WorldPosition) - Offset - DrawOffset;
            entryRotation = inverse * Item.WorldRotation;
            Item.Attach( pelvis.GameObject, Offset + DrawOffset + entryOffset, entryRotation );
        }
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
            Free();
            Item.Carry( Item.Owner );
            if ( draw ) Extracted?.Invoke( Item );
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
        Item.LocalPosition = Offset + DrawOffset * Progress + entryOffset * residual;
        Item.LocalRotation = State == SlotState.Inserting
            ? Rotation.Slerp( RotationOffset.ToRotation(), entryRotation, residual )
            : RotationOffset.ToRotation();
    }

    void Free()
    {
        insertionArmed = false;
        Item.Storage = null;
        State = SlotState.Empty;
        stroke = Progress = 1;
    }

    public bool CancelInsertion( HandInteractable held )
    {
        if ( !Constrains( held ) || State != SlotState.Inserting ) return false;
        Free();
        Item.Carry( Item.Owner );
        return true;
    }

    internal bool ReleaseGrip( Grabbable item )
    {
        if ( !Constrains( item ) ) return false;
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

    static Grabbable Placeholder()
    {
        var obj = new GameObject( true, "Orange block" );
        var size = new Vector3( 4, 3, 7 );
        Block( obj, size, new( 1, .35f, .055f ) );
        var box = obj.Components.Create<BoxCollider>( false );
        box.Scale = size;
        var body = obj.Components.Create<Rigidbody>( false );
        body.MassOverride = 1;
        var item = obj.Components.Create<Grabbable>();
        item.Body = body;
        item.GripOffset = new( 0, -1.45f, -.75f );
        return item;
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
