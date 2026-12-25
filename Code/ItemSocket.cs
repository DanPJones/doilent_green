using Sandbox;

// A socket accepts one matching part from the opposite hand. Both offsets use
// the receiving object's local frame. The part origin seats at Offset.
public sealed class ItemSocket : Component
{
    [RequireComponent] public Grabbable Receiver { get; set; }
    [Property] public string Accepts { get; set; }
    [Property] public Vector3 Offset { get; set; }
    [Property] public Angles Orientation { get; set; }
    [Property, Range( 1, 12 )] public float Tolerance { get; set; } = 6;
    [Property] public bool AllowHandRemoval { get; set; } = true;
    [Property] public Vector3 EntryOffset { get; set; }
    [Property] public SoundEvent InsertSound { get; set; }
    [Property] public SoundEvent EjectSound { get; set; }
    public Grabbable Installed { get; private set; }
    public Vector3 Opening => WorldPosition + WorldRotation * (Offset + EntryOffset);
    Grabbable removed;

    protected override void OnFixedUpdate()
    {
        if ( IsProxy || Installed.IsValid() || !Receiver.IsValid() ) return;
        var owner = Receiver.Owner;
        if ( owner?.Valid != true || owner.IsLeft || Receiver.Storage.IsValid() ) return;
        var other = owner.Other;
        if ( other.Held is not Grabbable part || string.IsNullOrEmpty( Accepts ) || part.Connector != Accepts ) return;
        float distance = (part.WorldPosition - Opening).Length;
        // Pull a removed part clear before allowing it to seat again.
        if ( distance > Tolerance + 1 ) removed = null;
        if ( !other.Controlling || part == removed || distance > Tolerance || part.Storage.IsValid() ) return;
        Install( part );
        // Only a successful hand insertion makes a sound. Initial assembly is silent.
        if ( Installed == part && InsertSound is not null ) Sound.Play( InsertSound, Opening );
    }

    internal void Install( Grabbable part )
    {
        if ( Installed.IsValid() || !part.IsValid() || part.Connector != Accepts || part.Storage.IsValid() || part.Socket.IsValid() ) return;
        Installed = part;
        part.Socket = this;
        part.Owner?.Drop();
        part.Attach( GameObject, Offset, Orientation.ToRotation() );
    }

    internal void Eject( PhysicalHand hand )
    {
        if ( !Installed.IsValid() || hand?.Valid != true || Receiver.Owner != hand ) return;
        var part = Installed;
        var outward = WorldRotation * EntryOffset.Normal;
        Remove( part );
        removed = null; // A loose part can be picked up and immediately reinserted.
        // Clear the palm before restoring the accessory collider.
        part.DropAt( hand, Opening + outward * 3.4f, outward * 32 );
        if ( EjectSound is not null ) Sound.Play( EjectSound, Opening );
    }

    internal void Remove( Grabbable part )
    {
        if ( Installed != part ) return;
        removed = part;
        Installed = null;
        part.Socket = null;
    }
}
