using Sandbox;

public enum HandAction { Primary, Auxiliary1, Auxiliary2, Adjust }
public enum HandPhase { Pressed, Held, Released }

// A constrained control can implement this without ever changing parent or physics.
public abstract class HandInteractable : Component
{
    [Property] public Vector3 GripOffset { get; set; }
    [Property] public Angles GripAngles { get; set; }
    public Vector3 GripPoint => WorldPosition + WorldRotation * GripOffset;
    public PhysicalHand Owner { get; private set; }

    // Fixed controls can keep a precise handle even when their parent is large.
    public virtual Vector3 ClosestGrabPoint( Vector3 palm ) => GripPoint;

    public virtual bool CanGrip( PhysicalHand hand ) => true;

    public bool TryGrip( PhysicalHand hand )
    {
        if ( Owner?.Valid == true || !Enabled || hand?.Valid != true || !CanGrip( hand ) ) return false;
        Owner = hand;
        OnGrab( hand );
        return true;
    }

    public void Release( PhysicalHand hand )
    {
        if ( Owner != hand ) return;
        Owner = null;
        OnRelease( hand );
    }

    // Controls fixed to the world can supply their own target without being carried.
    public virtual Vector3 CarryTarget( Vector3 shoulder, Rotation view ) => GripPoint;
    public virtual void UpdateGrip( Rotation view, float forwardBlend ) { }

    protected abstract void OnGrab( PhysicalHand hand );
    protected abstract void OnRelease( PhysicalHand hand );
    public virtual void Action( HandAction action, HandPhase phase, float value ) { }
}
