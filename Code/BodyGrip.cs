using Sandbox;

// One contact per physical segment. Only the host creates these grips.
public sealed class BodyGrip : HandInteractable
{
    internal PlayerBody Rig;
    internal Rigidbody Segment;
    internal BoxCollider Shape;

    public override bool CanGrip( PhysicalHand hand ) =>
        Rig.IsValid() && Rig.Active && hand.GameObject != Rig.GameObject && Shape.IsValid();

    public override Vector3 ClosestGrabPoint( Vector3 palm ) => Shape.FindClosestPoint( palm );

    protected override void OnGrab( PhysicalHand hand )
    {
        // Follow this patch of the limb as it turns, not the nearest point each frame.
        GripOffset = WorldTransform.PointToLocal( ClosestGrabPoint( hand.Palm ) );
    }

    protected override void OnRelease( PhysicalHand hand ) => GripOffset = Vector3.Zero;

    protected override void OnFixedUpdate()
    {
        var hand = Owner;
        if ( hand?.Valid != true ) return;
        var contact = GripPoint;
        var palm = hand.Palm;
        var gap = palm - contact;
        if ( gap.Length > Rig.GripBreakDistance || !hand.GameObject.Active )
        {
            hand.Drop();
            return;
        }

        // A damped spring lets both players resist the pull and keeps ragdolls physical.
        var speed = hand.Forearm.GetVelocityAtPoint( palm ) - Segment.GetVelocityAtPoint( contact );
        var force = gap * 850 + speed * 20;
        if ( force.Length > Rig.GripForceLimit ) force = force.Normal * Rig.GripForceLimit;
        Segment.ApplyForceAt( contact, force );
        hand.Forearm.ApplyForceAt( palm, -force );
    }

    protected override void OnDisabled() => Owner?.Drop();
}
