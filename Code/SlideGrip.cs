using Sandbox;

// The moving child supplies the physical palm target throughout the stroke.
public sealed class SlideGrip : HandInteractable
{
    [Property] public PistolProp Pistol { get; set; }
    [Property, Range( 5, 60 )] public float MouseTravel { get; set; } = 21;

    // Glove fingers run along local -Z and the left palm faces local -Y.
    // Ignore muzzle pitch and roll so the hand lies flat across the slide.
    public override Rotation? WristRotation =>
        Rotation.FromYaw( WorldRotation.Angles().yaw ) * Rotation.LookAt( Vector3.Backward, Vector3.Left );

    public override Vector3 ElbowDirection => WorldRotation * new Vector3( 0, 1, -.25f );
    public override bool RequiresHeldButton => true;

    public override bool KeepGrip( PhysicalHand hand, bool manual ) =>
        manual && hand.IsLeft && Pistol.IsValid() && hand.Other.Held == Pistol && !Pistol.Storage.IsValid();

    public override bool CanGrip( PhysicalHand hand ) => KeepGrip( hand, hand.Controlling ) && Pistol.CanRack;

    public override Vector3 ClosestGrabPoint( Vector3 palm )
    {
        var local = WorldTransform.PointToLocal( palm );
        local.x = System.Math.Clamp( local.x, -1.9f, .65f );
        local.y = System.Math.Clamp( local.y, -.8f, .8f );
        local.z = System.Math.Clamp( local.z, 2, 3.5f );
        return WorldTransform.PointToWorld( local );
    }

    protected override void OnGrab( PhysicalHand hand ) => Pistol.BeginRack();
    protected override void OnRelease( PhysicalHand hand )
    {
        if ( Pistol.IsValid() ) Pistol.EndRack();
    }

    public override bool MoveGrip( Angles look, float wheel )
    {
        Pistol.Pull( look.pitch / MouseTravel );
        return true;
    }
}
