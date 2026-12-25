using Sandbox;

// Each item keeps its own marking and handling history for the life of the object.
public sealed class MagazineProp : Grabbable, Component.ICollisionListener
{
    [Property] public string Marking { get; set; }
    [Property, Range( 0, 15 )] public int Rounds { get; set; } = 15;
    [Property] public int Pickups { get; set; }
    [Property] public GameObject AttachmentPoint { get; set; }

    float nextImpact;

    public void OnCollisionStart( Collision hit )
    {
        if ( !Body.Enabled || Owner != null || Storage.IsValid() || Socket.IsValid() ) return;
        // The recording already includes a short bounce.
        if ( Time.Now < nextImpact || System.MathF.Abs( hit.Contact.NormalSpeed ) < 12 ) return;
        nextImpact = Time.Now + .42f;
        Sound.Play( "sounds/harbor_mag_impact.sound", hit.Contact.Point );
    }

    protected override void OnGrab( PhysicalHand hand )
    {
        base.OnGrab( hand );
        Pickups++;
    }
}
