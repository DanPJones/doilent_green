using Sandbox;
using static System.MathF;

public sealed class PlayerBalance : Component
{
    [Property, Range( 8, 24 )] public float BalanceStrength { get; set; } = 18;
    [Property, Range( 0.4f, 1.3f )] public float Damping { get; set; } = 0.92f;
    [Property] public float StumbleThreshold { get; set; } = 85;
    [Property] public float FallThreshold { get; set; } = 210;
    [Property] public float FallAngle { get; set; } = 52;
    [Property, Range( 1, 6 )] public float StandUpTime { get; set; } = 3;
    public float Rise { get; private set; }
    [Property, Range( 0, .6f )] public float TeeterTime { get; set; } = .34f;
    public float Tipping { get; private set; }
    public Vector3 FallDirection { get; private set; }
    float teeter, riseTime, startHeight;

    public bool Down { get; private set; }
    public float Control { get; private set; } = 1;
    float elapsed, caught;
    Vector3 previous, previousChest;

    [Property] public float TripSpeed { get; set; } = 61;
    [Property, Range( 50, 180 )] public float PlayerImpactSpeed { get; set; } = 84;
    float strike;

    // Use the strongest contact this tick rather than adding every limb hit.
    internal void Bump( float closingSpeed )
    {
        strike = Max( strike, TripSpeed * closingSpeed / PlayerImpactSpeed );
    }
    Vector3 approach;

    public void RecordStrike( Vector3 point, Vector3 normal )
    {
        // Stairs have a low riser. A waist-high wall stops the torso too.
        var hips = GetComponent<PlayerBody>().Hips.WorldPosition;
        var toward = approach.Normal;
        if ( (point - hips).Dot( toward ) < 0 ) return;
        // Measure the riser from its own lower tread. The pelvis may
        // still be two steps behind the leading toe.
        var edge = point + normal.WithZ( 0 ).Normal * 3;
        var below = Scene.Trace.Ray( edge + Vector3.Up * 2, edge + Vector3.Down * 14 )
            .IgnoreGameObjectHierarchy( GameObject ).Run();
        var shin = point.WithZ( below.Hit ? below.EndPosition.z + 10 : hips.z - 22 );
        if ( !Scene.Trace.Ray( shin - toward * 4, shin + toward * 4 ).IgnoreGameObjectHierarchy( GameObject ).Run().Hit ) return;
        if ( Scene.Trace.Ray( hips, hips + toward * 24 ).IgnoreGameObjectHierarchy( GameObject ).Run().Hit ) return;
        strike = Max( strike, Abs( approach.Dot( normal ) ) );
    }

    public void Step( PlayerBody rig, float height, bool supported, float targetHeight, float lowered, bool stand )
    {
        float impact = strike;
        strike = 0;
        var hips = rig.Hips;
        var v = hips.Velocity;
        // Preserve approach speed through the first few ticks of contact.
        approach *= Exp( -1.5f * Time.Delta );
        if ( v.WithZ( 0 ).Length > approach.Length ) approach = v.WithZ( 0 );
        float shock = (v - previous).WithZ( 0 ).Length;
        shock = Max( shock, (rig.Chest.Velocity - previousChest).WithZ( 0 ).Length );
        previousChest = rig.Chest.Velocity;
        previous = v;
        elapsed += Time.Delta;
        if ( Down )
        {
            // Only start from a grounded ragdoll. Let go early and the drives relax.
            if ( !stand || !supported || (riseTime == 0 && (height > 24 || v.Length > 85)) )
            {
                riseTime = Rise = Control = 0;
                return;
            }
            if ( riseTime == 0 ) startHeight = height;
            riseTime += Time.Delta;
            float t = Min( 1, riseTime / StandUpTime );
            Rise = t * t * (3 - 2 * t);
            Control = Rise;
            float goal = startHeight + (targetHeight - startHeight) * Rise;
            Support( rig, height, goal, targetHeight - goal );
            if ( t >= 1 && height >= 29 && rig.Chest.WorldRotation.Up.z > .8f )
            {
                Down = false;
                elapsed = riseTime = Rise = 0;
                approach = Vector3.Zero;
            }
            return;
        }

        // A planted boot normally moves behind the hips briefly. Only count
        // persistent drag beyond a normal stride as a snag.
        bool snag = false;
        foreach ( var leg in rig.Sides )
        {
            var lag = (hips.WorldPosition - leg.Foot.WorldPosition).WithZ( 0 );
            // A trailing boot on a higher tread is still unloading.
            if ( hips.WorldPosition.z - leg.Foot.WorldPosition.z < 25 ) continue;
            if ( lag.Length > 20 && lag.Dot( v ) > 600 && leg.Foot.Velocity.Dot( lag.Normal ) < 20 )
                snag = true;
        }
        caught = Max( 0, caught + Time.Delta * (snag ? 1 : -0.5f) );
        float upright = rig.Chest.WorldRotation.Up.z;
        float collapseHeight = Max( 10, 19 - lowered * .6f );
        bool collapsing = upright < Cos( FallAngle * PI / 180 ) || (supported && height < collapseHeight);
        bool tripped = impact > TripSpeed || shock > FallThreshold || caught > .2f;
        if ( elapsed > 1 && (tripped || collapsing || teeter > 0) )
        {
            // Let the chest lead a trip. A body already on its side cannot brace.
            bool starting = teeter == 0;
            if ( starting )
            {
                var momentum = rig.Chest.Velocity.WithZ( 0 );
                FallDirection = (momentum.Length > 25 ? momentum : approach).Normal;
            }
            teeter += Time.Delta;
            if ( (collapsing && starting) || upright < .3f || height < collapseHeight || !supported || teeter >= TeeterTime )
            {
                Down = true;
                teeter = riseTime = Rise = Tipping = elapsed = caught = Control = 0;
                return;
            }
            Tipping = Sin( .5f * PI * teeter / TeeterTime );
            Control = .56f - .38f * Tipping;
            targetHeight -= 5 * Tipping;
        }
        else
        {
            if ( elapsed > 1 && (impact > TripSpeed * .52f || shock > StumbleThreshold || caught > .09f || upright < .84f) )
                Control = Min( Control, .38f );
            Control = Min( 1, Control + Time.Delta * 1.6f );
        }
        if ( supported ) Support( rig, height, targetHeight, lowered );
    }

    void Support( PlayerBody rig, float height, float targetHeight, float lowered )
    {
        var hips = rig.Hips;
        var v = hips.Velocity;

        // A finite spring supports the total mass through the pelvis.
        // During get-up the same spring lifts the still-connected limbs.
        float k = BalanceStrength;
        float assist = height < 25 - lowered ? 800 : 410;
        float lift = assist + (targetHeight - height) * k * k - 2 * Damping * k * v.z;
        // Share the existing support with the ribcage to counter the weight
        // of the arms ahead of the spine without locking the waist.
        float support = 82 * System.Math.Clamp( lift, 0, 1900 );
        float upper = Min( support * .7f, 22000 ) * Control;
        hips.ApplyForce( Vector3.Up * (support - upper) );
        rig.Chest.ApplyForce( Vector3.Up * upper );
    }
}
