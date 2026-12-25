using Sandbox;

// Carryable items attach to the physical forearm. The rigidbody takes over on release.
public class Grabbable : HandInteractable
{
    [RequireComponent] public Rigidbody Body { get; set; }
    [Property] public Vector3 ForwardPosition { get; set; } = new( 23, 3, 7 );
    [Property] public Angles ForwardRotation { get; set; }
    [Property, Group( "Support" )] public bool AutomaticSupport { get; set; }
    [Property, Group( "Support" )] public Vector3 SecondaryOffset { get; set; } = new( 0, 9, 0 );
    [Property, Group( "Support" )] public Angles SecondaryAngles { get; set; }
    public Vector3 SecondaryPoint => WorldPosition + WorldRotation * SecondaryOffset;
    public Rotation SecondaryRotation => WorldRotation * SecondaryAngles.ToRotation();
    [Property] public string Connector { get; set; }
    internal ItemSocket Socket { get; set; }
    [Property, Group( "Storage" )] public string StorageType { get; set; }
    [Property, Group( "Storage" )] public Vector3 StorageOffset { get; set; }
    [Property, Group( "Storage" )] public Angles StorageAngles { get; set; }
    internal Holster Storage { get; set; }

    internal void Attach( GameObject parent, Vector3 position, Rotation rotation )
    {
        Body.Enabled = false;
        foreach ( var shape in GetComponents<Collider>( true ) ) shape.Enabled = false;
        GameObject.Parent = parent;
        LocalRotation = rotation;
        LocalPosition = position;
    }

    // Pick up anywhere on the object. GripPoint still defines how it sits in the hand.
    public override Vector3 ClosestGrabPoint( Vector3 palm )
    {
        var closest = GripPoint;
        foreach ( var shape in GetComponents<Collider>( true ) )
        {
            if ( shape.IsTrigger ) continue;
            Vector3 point;
            if ( shape.Enabled ) point = shape.FindClosestPoint( palm );
            else if ( shape is BoxCollider box && (Storage.IsValid() || Socket.IsValid()) )
            {
                // Stored items have no live physics shape. Test their oriented box in local space.
                var half = box.Scale * .5f;
                var local = box.WorldTransform.PointToLocal( palm ) - box.Center;
                point = box.WorldTransform.PointToWorld( box.Center + local.Clamp( -half, half ) );
            }
            else continue;
            if ( (palm - point).Length < (palm - closest).Length ) closest = point;
        }
        return closest;
    }

    public override bool CanGrip( PhysicalHand hand )
    {
        if ( Socket.IsValid() && !Socket.AllowHandRemoval ) return false;
        return !Storage.IsValid() || (Storage.CanReach( hand ) && Storage.State == Holster.SlotState.Seated);
    }

    public override bool KeepGrip( PhysicalHand hand, bool manual )
    {
        if ( !Storage.IsValid() || Storage.WornBy( hand ) ) return true;
        // A moving wearer can pull a partly drawn item out of the thief's reach.
        return Storage.Active && (hand.Palm - GripPoint).Length < 13;
    }

    protected override void OnGrab( PhysicalHand hand )
    {
        if ( Socket.IsValid() ) Socket.Remove( this );
        if ( !Storage.IsValid() ) Carry( hand );
    }

    // Preserve the current pose across the change of parent. The grip settles
    // into the palm as the physical arm catches up with the end of the path.
    internal void Carry( PhysicalHand hand )
    {
        var arm = hand.Forearm;
        var inverse = arm.WorldRotation.Inverse;
        Attach( arm.GameObject, inverse * (WorldPosition - arm.WorldPosition), inverse * WorldRotation );
    }

    public override Vector3 CarryTarget( Vector3 shoulder, Rotation view )
        => shoulder + view * (Owner.IsLeft ? ForwardPosition.WithY( -ForwardPosition.y ) : ForwardPosition);

    public override void UpdateGrip( Rotation view, float forwardBlend )
    {
        if ( Storage.IsValid() || Owner?.Valid != true ) return;
        var aim = Owner.Forearm.WorldRotation.Inverse * view * ForwardRotation.ToRotation();
        var target = Rotation.Slerp( Rotation.Identity, aim, forwardBlend ) * GripAngles.ToRotation().Inverse;
        float follow = 1 - System.MathF.Exp( -32 * Time.Delta );
        LocalRotation = Rotation.Slerp( LocalRotation, target, follow );
        LocalPosition = Vector3.Lerp( LocalPosition, Owner.PalmOffset - LocalRotation * GripOffset, follow );
    }

    protected override void OnRelease( PhysicalHand hand )
    {
        if ( Socket.IsValid() ) return;
        if ( Storage.IsValid() && Storage.ReleaseGrip( this ) ) return;
        DropAt( hand, WorldPosition, Vector3.Zero );
    }

    internal void DropAt( PhysicalHand hand, Vector3 position, Vector3 extraVelocity )
    {
        var rotation = WorldRotation;
        var velocity = hand.Forearm.GetVelocityAtPoint( position ) + extraVelocity;
        var spin = hand.Forearm.AngularVelocity;
        GameObject.Parent = null;
        WorldPosition = position;
        WorldRotation = rotation;
        foreach ( var shape in GetComponents<Collider>( true ) ) shape.Enabled = true;
        Body.Enabled = true;
        Body.Velocity = velocity.Normal * System.MathF.Min( velocity.Length, 260 );
        Body.AngularVelocity = spin.Normal * System.MathF.Min( spin.Length, 12 );
    }
}
