using Sandbox;
using static System.MathF;

public sealed partial class PhysicalHand
{
    readonly HandController settings;
    public PhysicalHand Other => IsLeft ? settings.Right : settings.Left;
    public bool IsLeft { get; }
    float mirror => IsLeft ? -1 : 1;
    public bool Valid => Forearm.IsValid() && settings.IsValid();
    public GameObject GameObject => settings.GameObject;
    float MinReach => IsLeft ? settings.LeftMinReach : settings.MinReach;
    float MaxReach => IsLeft ? settings.LeftMaxReach : settings.MaxReach;
    float FollowStrength => IsLeft ? settings.LeftStrength : settings.FollowStrength;
    float HandDamping => IsLeft ? settings.LeftDamping : settings.HandDamping;
    public HandInteractable Held => Holding ? held : null;
    public Rotation PalmRotation => Forearm.WorldRotation;
    public Rotation DesiredRotation => lowerTarget;
    public bool Supporting { get; private set; }
    float supportBlend, takeover;
    Vector3 takeoverStart;
    Vector3 supportStart;
    public bool Paused { get; private set; }
    public Rigidbody Forearm { get; private set; }
    public Vector3 PalmOffset => new( .3f, .45f * mirror, -7.4f );
    public Vector3 Palm => Forearm.WorldPosition + Forearm.WorldRotation * PalmOffset;
    public bool Controlling { get; private set; }
    public bool Holding => held.IsValid();
    public float Blend { get; private set; }
    public Vector3 Desired { get; private set; }
    HandInteractable held;

    Rotation upperTarget, lowerTarget;
    Holster slot;
    float carry;
    BallJoint elbowJoint;
    Vector2 normalLimit;
    bool folded;
    PlayerBody body;
    BallJoint shoulderJoint;
    Vector2 shoulderLimit;
    internal PhysicalHand( HandController controller, PlayerBody rig, Holster holster, bool left )
    {
        settings = controller;
        IsLeft = left;
        body = rig;
        var side = rig.Sides[left ? 1 : 0];
        var forearm = side.Forearm;
        Forearm = forearm;
        shoulderJoint = side.Arm.GetComponent<BallJoint>();
        shoulderLimit = shoulderJoint.SwingLimit;
        elbowJoint = forearm.GetComponent<BallJoint>();
        normalLimit = elbowJoint.SwingLimit;
        slot = holster;
    }

    internal void Command( bool active, bool grip, bool pressed, Angles look, Angles view, float wheel, float headYaw, bool pause = false )
    {
        Follow = default;
        if ( !active ) gainX = gainY = 0;
        var behavior = IsLeft ? settings.LeftGrip : settings.RightGrip;
        if ( Holding && (!held.Enabled || (behavior == GripBehavior.Hold && !grip)) ) Drop();
        Paused = !active && pause && Holding;
        if ( active && !Controlling )
        {
            if ( Supporting )
            {
                takeoverStart = Palm - Shoulder;
                takeover = 1;
            }
            if ( !IsLeft ) slot.BeginReach( held );
            BeginControl( view );
        }
        Controlling = active;
        if ( !active )
        {
            // A partly drawn item still belongs to storage. A partly inserted
            // item returns to the hand if the grip is still active.
            if ( !Paused && Holding && slot.Constrains( held ) && !slot.CancelInsertion( held ) ) Drop();
            return;
        }
        // The held object is the latch. A transfer or interruption clears it via Drop.
        if ( pressed && grip && Holding && behavior == GripBehavior.Toggle )
        {
            Drop();
            return;
        }
        if ( pressed && grip && !Holding )
        {
            var item = Nearest( settings.GrabDistance );
            if ( item.IsValid() && item.TryGrip( this ) ) held = item;
            if ( Holding ) return;
        }
        if ( !IsLeft && Holding && slot.Move( held, look.pitch, carry < .1f ) )
        {
            if ( Holding ) SetReach( held.GripPoint, view.yaw );
            return;
        }
        MoveReach( look, wheel, view, headYaw );
    }

    internal void Forward( string binding, HandAction action )
    {
        if ( !Holding ) return;
        if ( Input.Pressed( binding ) ) held.Action( action, HandPhase.Pressed, 1 );
        else if ( Input.Down( binding ) ) held.Action( action, HandPhase.Held, 1 );
        else if ( Input.Released( binding ) ) held.Action( action, HandPhase.Released, 0 );
    }

    HandInteractable Nearest( float limit )
    {
        HandInteractable best = null;
        var palm = Palm;
        foreach ( var item in settings.Scene.GetAllComponents<HandInteractable>() )
        {
            if ( !item.Enabled || item.Owner?.Valid == true || !item.CanGrip( this ) ) continue;
            float distance = (palm - item.ClosestGrabPoint( palm )).Length;
            if ( distance > limit ) continue;
            limit = distance;
            best = item;
        }
        return best;
    }

    internal void Drop()
    {
        if ( Holding ) held.Release( this );
        held = null;
    }

    public void Interrupt()
    {
        Drop();
        Paused = Controlling = false;
        Supporting = false;
        Blend = carry = takeover = supportBlend = 0;
        AllowFold( false );
    }

    // Reaching overhead and drawing from the belt require more articulation than walking.
    void AllowFold( bool enable )
    {
        if ( folded == enable || !elbowJoint.IsValid() ) return;
        elbowJoint.SwingLimit = enable ? new Vector2( 115, 115 ) : normalLimit;
        shoulderJoint.SwingLimit = enable ? new Vector2( 145, 145 ) : shoulderLimit;
        folded = enable;
    }

    public void Step( PlayerBody rig, Rotation yaw, Rotation view, Grabbable support = null )
    {
        bool assisting = support.IsValid();
        if ( assisting && !Supporting )
        {
            supportStart = Palm - Shoulder;
            supportBlend = 0;
        }
        Supporting = assisting;
        float speed = assisting ? settings.SupportSpeed : IsLeft && Controlling ? settings.OverrideSpeed : settings.BlendSpeed;
        float delta = speed * Time.Delta;
        Blend += System.Math.Clamp( (Controlling || Holding || assisting ? 1 : 0) - Blend, -delta, delta );
        if ( !Holding ) carry = 0;
        AllowFold( Controlling || Holding || assisting || Blend > .05f );
        if ( !Controlling && !Holding && !assisting ) return; // Fade the last pose back into walking.
        carry += System.Math.Clamp( (Controlling || Paused ? 0 : 1) - carry, -delta, delta );

        // Solve in world space from the physical shoulder. The elbow folds back
        // and out. Restore normal extension as the hand comes forward.
        var shoulder = Shoulder;
        var target = Controlling || Paused ? ReachTarget( yaw ) : Desired;
        if ( Holding )
        {
            if ( slot.Constrains( held ) || held is not Grabbable ) target = held.GripPoint;
            else target = Vector3.Lerp( target, held.CarryTarget( shoulder, view ), carry );
            held.UpdateGrip( view, carry );
        }
        // The second hand follows the object without a second joint or a second owner.
        if ( assisting )
        {
            supportBlend = Min( 1, supportBlend + delta );
            target = Vector3.Lerp( shoulder + supportStart, support.SecondaryPoint, supportBlend );
        }
        if ( Controlling && takeover > 0 )
        {
            takeover = Max( 0, takeover - delta );
            target = Vector3.Lerp( target, shoulder + takeoverStart, takeover );
        }
        else takeover = 0;
        var line = target - shoulder;
        float length = System.Math.Clamp( line.Length, MinReach, MaxReach );
        var direction = line.Normal;
        Desired = shoulder + direction * length;
        var pole = yaw * Vector3.Lerp( new( 0, -.55f * mirror, -1 ), new( -1, -.52f * mirror, 0 ), Max( 0, -direction.z ) );
        var bend = (pole - direction * pole.Dot( direction )).Normal;
        const float upper = 12.5f, lower = 13.9f;
        float along = (length * length + upper * upper - lower * lower) / (2 * length);
        var elbow = direction * along + bend * Sqrt( Max( 0, upper * upper - along * along ) );
        var forearm = direction * length - elbow;
        upperTarget = Rotation.FromToRotation( Vector3.Down, elbow.Normal ) * yaw;
        lowerTarget = Rotation.FromToRotation( Vector3.Down, forearm.Normal ) * yaw;

        if ( assisting )
        {
            // The wrist is part of the forearm. Use only twist about its axis.
            var local = lowerTarget.Inverse * support.SecondaryRotation.Forward;
            float twist = System.Math.Clamp( Atan2( local.y, local.x ) * 180 / PI, -28, 28 );
            lowerTarget *= Rotation.FromYaw( twist * supportBlend );
        }

        // Only correct residual tracking error. Contacts can still displace the limb.
        var relative = Forearm.GetVelocityAtPoint( Palm ) - rig.Hips.Velocity;
        var correction = (Desired - Palm) * FollowStrength - relative * HandDamping;
        Forearm.ApplyForce( correction.Normal * Min( correction.Length * 12, 1500 ) * Forearm.Mass * Blend );
    }

    public void BlendArm( ref Rotation upper, ref Rotation lower )
    {
        if ( Blend <= 0 ) return;
        upper = Rotation.Slerp( upper, upperTarget, Blend );
        lower = Rotation.Slerp( lower, lowerTarget, Blend );
    }

    internal void DrawDebug()
    {
        if ( Controlling ) DrawReachDebug();
        var item = Holding ? held : Nearest( 60 );
        foreach ( var other in settings.Scene.GetAllComponents<HandInteractable>() )
        {
            if ( !other.Enabled || other.Owner?.Valid == true || !other.CanGrip( this ) ) continue;
            var contact = other.ClosestGrabPoint( Palm );
            if ( (Palm - contact).Length <= settings.GrabDistance )
                settings.DebugOverlay.Sphere( new Sphere( contact, .8f ), Color.Green, overlay: true );
        }
        settings.DebugOverlay.Sphere( new Sphere( Palm, .65f ), Color.Green, overlay: true );
        if ( Blend > 0 ) settings.DebugOverlay.Sphere( new Sphere( Desired, .55f ), Color.Cyan, overlay: true );
        if ( !item.IsValid() ) return;
        var socket = item.GetComponent<ItemSocket>();
        if ( socket.IsValid() )
            settings.DebugOverlay.Sphere( new Sphere( socket.Opening, socket.Tolerance ), Color.Cyan, overlay: true );
        if ( item is Grabbable obj && obj.AutomaticSupport )
            settings.DebugOverlay.Sphere( new Sphere( obj.SecondaryPoint, .8f ), Color.Blue, overlay: true );
        settings.DebugOverlay.Sphere( new Sphere( item.GripPoint, .45f ), Color.Yellow, overlay: true );
        settings.DebugOverlay.Sphere( new Sphere( Palm, settings.GrabDistance ), Color.Yellow, overlay: true );
    }
}
