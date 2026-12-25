using Sandbox;
using System;
using Sandbox.Physics;

// Physics shapes are independent of the visual layers.
// All segments are siblings so moving one never teleports its children.
public sealed class PlayerBody : Component
{
    [Property, Group( "Wardrobe" )] public bool Overcoat { get; set; }
    [Property, Group( "Wardrobe" )] public bool Balaclava { get; set; }
    [Property, Group( "Wardrobe" )] public Color Shirt { get; set; } = new( .095f, .115f, .16f );
    [Property, Group( "Wardrobe" )] public Color Jeans { get; set; } = new( .43f, .56f, .69f );
    [Property, Group( "Wardrobe" )] public Color Wool { get; set; } = new( .135f, .175f, .17f );
    [Property, Group( "Wardrobe" )] public Color Knit { get; set; } = new( .35f, .13f, .17f );
    [Property, Group( "Wardrobe" )] public Color Denim { get; set; } = new( .17f, .18f, .215f );


    public const float HeadHeight = 10;
    public const float HeadScaleZ = HeadHeight / 12f;
    public const float HipOffset = 3.8f;
    public Rigidbody Spine { get; private set; }
    public Rigidbody Chest { get; private set; }
    public Rigidbody Hips { get; private set; }
    public Rigidbody Head { get; private set; }

    public readonly List<BodySide> Sides = new();

    public sealed class BodySide
    {
        public int Side;
        public GameObject Wrist;
        public Rigidbody Thigh, Shin, Foot, Arm, Forearm;
    }

    readonly List<Rigidbody> parts = new();
    readonly List<PhysicsJoint> filters = new();

    [Property, Group( "Falls" ), Range( .4f, 1 )] public float FallGravity { get; set; } = .76f;
    [Property, Group( "Falls" ), Range( .05f, 1 )] public float RagdollDrag { get; set; } = .25f;
    float previousGravity, previousDrag;
    bool? wasDown;

    internal void Jump( float speed )
    {
        // Give every segment the same lift without wrenching the hip joints.
        var kick = Vector3.Up * System.MathF.Max( 0, speed - Hips.Velocity.z );
        foreach ( var part in parts ) part.ApplyImpulse( kick * part.Mass );
    }

    public void UpdateFallPhysics( bool down, bool airborne, float tipping )
    {
        // Keep full weight on planted boots. Lighten the whole connected rig together.
        float gravity = down || airborne ? FallGravity : 1 - (1 - FallGravity) * tipping;
        if ( gravity != previousGravity )
        {
            foreach ( var part in parts ) part.GravityScale = gravity;
            previousGravity = gravity;
        }

        float drag = down ? RagdollDrag : 1;
        if ( wasDown == down && drag == previousDrag ) return;
        wasDown = down;
        previousDrag = drag;
        foreach ( var part in parts )
        {
            part.AngularDamping = 2 * drag;
            var box = part.GetComponent<BoxCollider>();
            bool boot = part == Sides[0].Foot || part == Sides[1].Foot;
            box.Friction = (boot ? .42f : .25f) * drag;
            box.Elasticity = down ? .32f : null;
            if ( part.GetComponent<BallJoint>() is { } joint )
            {
                bool upper = part == Head || part == Sides[0].Arm || part == Sides[1].Arm
                    || part == Sides[0].Forearm || part == Sides[1].Forearm;
                joint.Friction = upper && !down ? .025f : .5f * drag;
            }
        }
    }

    protected override void OnDestroy()
    {
        foreach ( var filter in filters )
            if ( filter.IsValid() ) filter.Remove();
    }

    internal IEnumerable<GameObject> Segments => parts.Select( p => p.GameObject );
    [Property, Group( "Player grabs" ), Range( 1000, 12000 )] public float GripForceLimit { get; set; } = 6500;
    [Property, Group( "Player grabs" ), Range( 9, 28 )] public float GripBreakDistance { get; set; } = 15;

    internal void EnablePlayerGrabs()
    {
        foreach ( var segment in parts )
        {
            if ( segment.GetComponent<BodyGrip>().IsValid() ) continue;
            var grip = segment.GameObject.Components.Create<BodyGrip>();
            grip.Rig = this;
            grip.Segment = segment;
            grip.Shape = segment.GetComponent<BoxCollider>();
        }
    }

    bool visualOnly;
    public void Build( bool replica = false )
    {
        visualOnly = replica;
        Hips = Box( "Pelvis", new( 0, 0, 35 ), new( 8.8f, 12.6f, 8 ), 15 );
        Spine = Box( "Lower spine", new( 0, 0, 43 ), new( 8.6f, 12, 8 ), 9, Hips, new( 0, 0, 39 ) );
        Chest = Box( "Ribcage", new( 0, 0, 53 ), new( 9.2f, 14, 11.6f ), 16, Spine, new( 0, 0, 47 ) );
        Head = Box( "Head", new( 0, 0, 61 + HeadHeight / 2 ), new( 9, 7.8f, HeadHeight ), 6, Chest, new( 0, 0, 60.5f ) );
        foreach ( int side in new[] { -1, 1 } )
        {
            var leg = new BodySide { Side = side };
            Sides.Add( leg );
            float y = side * HipOffset;
            leg.Thigh = Box( "Thigh", new( 0, y, 24 ), new( 5.8f, 5.2f, 14 ), 7, Hips, new( 0, y, 31 ) );
            leg.Shin = Box( "Shin", new( 0, y, 10.5f ), new( 5, 4.6f, 13 ), 4, leg.Thigh, new( 0, y, 17 ) );
            leg.Foot = Box( "Boot", new( 3, y, 2.5f ), new( 11.8f, 5.5f, 5 ), 2, leg.Shin, new( 0, y, 4 ) );
            // Seat the sleeve inside the coat and keep the shoulder just behind the chest centre.
            const float shoulderX = -.45f;
            y = side * 8.65f;
            leg.Arm = Box( "Upper arm", new( shoulderX, y, 48.2f ), new( 4.3f, 4, 13 ), 3, Chest, new( shoulderX, y, 54.2f ) );
            leg.Forearm = Box( "Forearm", new( shoulderX, y, 35.2f ), new( 4.3f, 4, 13 ), 2, leg.Arm, new( shoulderX, y, 41.7f ) );
        }
        new WalkerOutfit( this ).Dress();
    }

    Rigidbody Box( string name, Vector3 center, Vector3 size, float mass,
        Rigidbody parent = null, Vector3 anchor = default )
    {
        var part = new GameObject( true, name ) { Parent = GameObject };
        part.LocalPosition = center;
        if ( visualOnly )
        {
            // The outfit builder needs segment references, but no client physics.
            var replica = part.Components.Create<Rigidbody>( false );
            parts.Add( replica );
            return replica;
        }
        var shape = part.Components.Create<BoxCollider>();
        shape.Scale = size;
        shape.Friction = name == "Boot" ? 0.42f : 0.25f;
        var body = part.Components.Create<Rigidbody>();
        body.MassOverride = mass;
        body.AngularDamping = 2;
        if ( name is "Pelvis" or "Ribcage" or "Upper arm" )
        {
            body.CollisionEventsEnabled = true;
            part.Components.Create<WalkerContact>().Balance = GetComponent<PlayerBalance>();
        }
        if ( name is "Boot" or "Shin" )
        {
            body.CollisionEventsEnabled = true;
            part.Components.Create<LegContact>().Balance = GetComponent<PlayerBalance>();
        }

        // The parent joint already disables its own contact pair.
        // Filter the remaining pairs within this rig only.
        foreach ( var other in parts )
        {
            if ( other == parent ) continue;
            var filter = PhysicsJoint.CreateFilter( body.PhysicsBody, other.PhysicsBody );
            filter.Collisions = false;
            filters.Add( filter );
        }
        parts.Add( body );
        if ( parent is null ) return body;
        if ( name == "Shin" )
        {
            // Local up is the hinge axis. Run it across the knee, hip to hip.
            var axis = Rotation.FromToRotation( Vector3.Up, Vector3.Left );
            var knee = part.Components.Create<Sandbox.HingeJoint>( false );
            knee.Attachment = Joint.AttachmentMode.LocalFrames;
            knee.LocalFrame1 = new Transform( anchor - center, axis );
            knee.LocalFrame2 = new Transform( anchor - parent.LocalPosition, axis );
            knee.Body = parent.GameObject;
            knee.EnableCollision = false;
            knee.MinAngle = -130;
            knee.MaxAngle = 1; // Prevent backward knee bend.
            knee.LimitEnabled = true;
            knee.Enabled = true;
            return body;
        }

        var joint = part.Components.Create<BallJoint>( false );
        joint.Attachment = Joint.AttachmentMode.LocalFrames;
        joint.LocalFrame1 = new Transform( anchor - center, Rotation.Identity );
        joint.LocalFrame2 = new Transform( anchor - parent.LocalPosition, Rotation.Identity );
        joint.Body = parent.GameObject;
        joint.EnableCollision = false;
        joint.SwingLimitEnabled = true;
        joint.SwingLimit = name == "Thigh" ? new Vector2( 95, 95 ) : new Vector2( 65, 65 );
        joint.TwistLimitEnabled = true;
        joint.TwistLimit = name == "Thigh" ? new Vector2( -22, 22 ) : new Vector2( -35, 35 );
        if ( name == "Head" )
        {
            // Give the neck room to turn while the shoulders catch up.
            joint.TwistLimit = new Vector2( -55, 55 );
        }
        if ( name is "Lower spine" or "Ribcage" )
        {
            joint.SwingLimit = new Vector2( 22, 22 );
            joint.TwistLimit = new Vector2( -18, 18 );
        }
        joint.Enabled = true;
        return body;
    }
}


// Keep ordinary wall contacts and self contacts out of player knockdowns.
public sealed class WalkerContact : Component, Component.ICollisionListener
{
    public PlayerBalance Balance { get; set; }

    public void OnCollisionStart( Collision hit )
    {
        var other = hit.Other.GameObject?.Parent;
        if ( !other.IsValid() || other == GameObject.Parent || !Balance.IsValid() ) return;
        if ( !other.GetComponent<PlayerBody>().IsValid() || MathF.Abs( hit.Contact.Normal.z ) > .7f ) return;
        Balance.Bump( MathF.Abs( hit.Contact.NormalSpeed ) );
    }
}

// Listen on the colliding limb so a boot strike is distinct from a torso hit.
public sealed class LegContact : Component, Component.ICollisionListener
{
    public PlayerBalance Balance { get; set; }

    public void OnCollisionStart( Collision hit )
    {
        if ( !Balance.IsValid() || MathF.Abs( hit.Contact.Normal.z ) > 0.4f ) return;
        if ( !hit.Other.GameObject.IsValid() || hit.Other.GameObject.Parent == GameObject.Parent ) return;
        if ( hit.Other.GameObject.GetComponent<Rigidbody>() is { Mass: < 20 } ) return;
        Balance.RecordStrike( hit.Contact.Point, hit.Contact.Normal );
    }
}


