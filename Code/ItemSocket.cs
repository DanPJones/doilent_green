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
    public Grabbable Installed { get; private set; }
    public Vector3 Opening => WorldPosition + WorldRotation * Offset;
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
        Installed = part;
        part.Socket = this;
        other.Drop();
        part.Attach( GameObject, Offset, Orientation.ToRotation() );
    }

    internal void Remove( Grabbable part )
    {
        if ( Installed != part ) return;
        removed = part;
        Installed = null;
        part.Socket = null;
    }
}
