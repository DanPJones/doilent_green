using Sandbox;
using static System.MathF;

// Track ankles in world space. Only the swinging leg may advance its target.
internal sealed class Footsteps
{
    readonly Vector3[] ankles = new Vector3[2];
    int swing;
    Vector3 start, swingVelocity;
    float progress, climb;
    float toeOff, cadenceSpeed, walk;
    public float Standing { get; private set; }
    public float Walk => walk;
    public float Bounce { get; private set; }
    public float Nod { get; private set; }
    public float Jog { get; private set; }
    readonly float[] load = new float[2];
    public float Uphill { get; private set; }
    bool stepping, ready;

    public void Reset()
    {
        ready = false;
        Standing = walk = Bounce = Nod = Jog = climb = toeOff = ArmLead = Uphill = cadenceSpeed = 0;
    }
    public float WeightShift { get; private set; }
    public float ArmLead { get; private set; }
    public float Twist { get; private set; }

    static Vector3 Floor( PlayerBody rig, Vector3 point, float floor )
    {
        var from = point.WithZ( floor + 12 );
        var hit = rig.Scene.Trace.Ray( from, from + Vector3.Down * 24 )
            .IgnoreGameObjectHierarchy( rig.GameObject ).Run();
        if ( hit.Hit && !hit.StartedSolid && hit.Normal.z > 0.65f )
            floor = hit.EndPosition.z;
        return point.WithZ( floor + 4 );
    }

    // Average nearby tread heights for the pelvis only. The boots still
    // target actual surfaces, and large ledges receive no step assistance.
    static float StairRise( PlayerBody rig, Vector3 hips, Vector3 travel, float floor )
    {
        if ( travel.Length < 5 ) return 0;
        var direction = travel.Normal;
        float rise = 0;
        for ( int i = -1; i <= 3; ++i )
        {
            var point = hips + direction * (i * 6);
            float delta = Floor( rig, point, floor ).z - 4 - floor;
            rise += System.Math.Clamp( delta, -9, 9 );
        }
        return rise / 5;
    }

    // Return the pelvis height reachable from the supporting ankle.
    public float Advance( PlayerBody rig, Rotation yaw, Vector3 travel, float floor, float clearance, bool onSlope, float sprint, float stepLength )
    {
        var hips = rig.Hips.WorldPosition;
        Vector3 Rest( int i ) => hips + yaw.Left * (rig.Sides[i].Side * PlayerBody.HipOffset);
        if ( !ready )
        {
            for ( int i = 0; i < 2; i++ ) ankles[i] = Floor( rig, Rest( i ), floor );
            load[0] = load[1] = 1;
            ready = true;
            stepping = false;
            progress = 0;
        }

        cadenceSpeed += (travel.Length - cadenceSpeed) * (1 - Exp( -10 * Time.Delta ));
        float speed = cadenceSpeed;
        float lateral = Abs( travel.Normal.Dot( yaw.Left ) );
        float rise = StairRise( rig, hips, travel, floor );
        // Retain the climb through the flat section of each tread.
        float demand = onSlope ? 0 : System.Math.Clamp( rise / 2, 0, 1 );
        climb = Max( demand, climb - Time.Delta * 3 );
        Uphill += (climb - Uphill) * (1 - Exp( -(climb > Uphill ? 12 : 5) * Time.Delta ));
        // Blend out the jog on stairs and when blocked by an obstacle.
        float effort = sprint * (1 - climb) * System.Math.Clamp( (speed - 55) / 42, 0, 1 );
        Jog += (effort - Jog) * (1 - Exp( -14 * Time.Delta ));
        if ( !stepping )
        {
            float left = (Rest( 1 ) - ankles[1]).WithZ( 0 ).Length;
            float right = (Rest( 0 ) - ankles[0]).WithZ( 0 ).Length;
            if ( speed > 6 || Max( left, right ) > 4 )
            {
                swing = speed > 6 ? 1 - swing : (left > right ? 1 : 0);
                start = ankles[swing];
                stepping = true;
                progress = 0;
            }
        }

        if ( !stepping ) walk = 0;
        // Settle into a taller stance only after the last foot has landed.
        float rest = !stepping && speed < 6 && !onSlope ? 1 - climb : 0;
        Standing += (rest - Standing) * (1 - Exp( -(rest > Standing ? 8 : 20) * Time.Delta ));
        int stance = 1 - swing;
        // Recheck support so a box sliding out from under a foot releases it.
        ankles[stance] = Floor( rig, ankles[stance], floor );
        var drift = (Rest( stance ) - ankles[stance]).WithZ( 0 );
        // Release an unreachable anchor on slides, turns or external pushes.
        if ( drift.Length > 16 )
            ankles[stance] += drift.Normal * (drift.Length - 16);
        if ( stepping )
        {
            // Take longer steps only when walking forward on level ground.
            float forward = System.Math.Clamp( travel.Dot( yaw.Forward ) / 48, 0, 1 );
            walk = onSlope ? 0 : forward * (1 - lateral) * (1 - climb) * (1 - Jog);
            float spacing = 25 + (stepLength - 25) * walk;
            float duration = System.Math.Clamp( spacing / Max( speed, 1 ), .225f, .43f + .12f * walk );
            duration *= 1 - .28f * lateral;
            // Match a stair tread with one shorter, slower step.
            duration -= Max( 0, duration - .4f ) * climb;
            progress = Min( 1, progress + Time.Delta / duration );
            // Bring the ankle through sooner, leaving time for the shin to extend.
            float t = progress + .16f * walk * progress * (1 - progress);
            // Land closer to the hips so the knee stays soft at contact.
            var reach = travel.Normal * Min( 10 + 2 * walk + 3 * climb + 2 * Jog, speed * duration * .5f );
            var landing = Floor( rig, Rest( swing ) + reach, floor );
            if ( climb > .2f )
            {
                var toe = Floor( rig, landing + yaw.Forward * 8, floor );
                landing.z = Max( landing.z, toe.z );
            }
            // Recompute in the moving hip frame, easing into heel contact.
            float u = t * t * (3 - 2 * t);
            var goal = Vector3.Lerp( start, landing + travel * (duration * (1 - t)), u );
            float lift = (clearance + 2 * climb + Jog) * System.Math.Clamp( speed / 48, .45f, 1 ) + Max( 0, landing.z - start.z ) * .6f;
            if ( climb > .2f )
            {
                // Lift early so the front of the boot clears the vertical face.
                goal.z = Max( goal.z, start.z + Max( 0, landing.z - start.z ) * Min( 1, t * 3 ) );
                lift += 2 * climb;
            }
            // Keep the heel clear of the higher tread until the foot passes its edge.
            float drop = Max( 0, start.z - landing.z );
            goal.z += drop * u * (1 - t) * 2;
            // Heel leaves first. The knee folds before the boot passes the planted leg.
            float arc = Sin( PI * t );
            // Peak just before passing the other ankle and settle onto the heel.
            float arcHeight = arc * arc * (1 + .38f * (1 - climb) * Cos( PI * t ));
            // Fold the trailing leg early, then carry the knee through.
            float kick = Jog * arc * arc * (1 + .75f * Cos( PI * t ));
            goal += Vector3.Up * (7 * kick) - travel.Normal * (4 * kick);
            // Fold the knee early and keep the boot clear through the forward swing.
            goal += Vector3.Up * (walk * arc * (2.15f + 1.15f * Cos( PI * t )));
            var next = goal + Vector3.Up * (arcHeight * lift);
            next += yaw.Forward * (arc * (3 * climb - 1) * (1 - t));
            // Clear the planted boot at mid-swing, returning to the same stance width.
            next += yaw.Left * (rig.Sides[swing].Side * 1.35f * walk * arc * arc);
            swingVelocity = (next - ankles[swing]) / Time.Delta;
            ankles[swing] = next;
            if ( t >= 1 ) stepping = false;
        }

        // During a side shuffle keep the trailing ankle on its side of
        // the pelvis, even when the planted foot has to release early.
        for ( int i = 0; i < 2; ++i )
        {
            var outward = yaw.Left * rig.Sides[i].Side;
            float gap = (ankles[i] - hips).Dot( outward );
            if ( gap < 2.9f ) ankles[i] += outward * (2.9f - gap);
        }

        // Brief double support. Unload the rear foot as the leading foot accepts weight.
        for ( int i = 0; i < 2; i++ )
        {
            float target = stepping && i == swing ? 0 : 1;
            load[i] += System.Math.Clamp( target - load[i], -Time.Delta / .07f, Time.Delta / .12f );
        }

        float amount = Min( 1, speed / 65 );
        WeightShift = rig.Sides[stance].Side * Sin( PI * progress ) * amount;
        // Start each arm toward its next extreme before the boot lands.
        float lead = -rig.Sides[swing].Side * Cos( PI * progress + 1.2f )
            * System.Math.Clamp( travel.Dot( yaw.Forward ) / 65, -1, 1 );
        ArmLead = lead;
        // Unload the heel near the end of stance, before the leg swings.
        toeOff = System.Math.Clamp( travel.Dot( yaw.Forward ) / 65, 0, 1 )
            * System.Math.Clamp( (progress - .68f) / .32f, 0, 1 ) * (1 - climb);
        Twist = (ankles[1] - ankles[0]).Dot( yaw.Forward ) / 26;
        float distance = Min( 15, drift.Length );
        float extension = Sqrt( 26.5f * 26.5f - distance * distance );
        float level = System.Math.Clamp( ankles[stance].z - 4 - floor, -5, 6 );
        // Keep the pelvis from dropping abruptly at full leg extension.
        float height = 34.5f + (extension - 26.5f) * (.4f + .6f * climb);
        // Lead the damped support spring by roughly a quarter step.
        // Walking peaks over the planted foot. Jogging peaks near toe-off.
        float phase = 2 * PI * (progress - .33f * Jog);
        float weight = amount * (1 - .65f * climb);
        Bounce = weight * Sin( phase );
        Nod = weight * Cos( phase - .55f );
        height -= .8f * Jog;
        return height + (Abs( rise ) > .1f ? rise : level);
    }

    public void Drive( PlayerBody rig, int i, Rotation yaw, float strength )
    {
        var leg = rig.Sides[i];
        var hip = rig.Hips.WorldPosition + rig.Hips.WorldRotation * new Vector3( 0, leg.Side * PlayerBody.HipOffset, -4 );
        var ankle = ankles[i];
        bool planted = !stepping || i != swing;
        var line = ankle - hip;
        float forward = 1 - Abs( rig.Hips.Velocity.WithZ( 0 ).Normal.Dot( yaw.Left ) );
        line -= yaw.Left * (line.Dot( yaw.Left ) * forward * .85f);
        line -= rig.Hips.Velocity.WithZ( 0 ) * (.018f * load[i]);
        // Let the loaded knee approach full extension without locking the 27-unit leg.
        float length = System.Math.Clamp( line.Length, 14f, 26.55f + .35f * Max( walk, Standing ) * load[i] );
        // Two-link inverse kinematics. Project the knee forward, even in reverse.
        var direction = line.Normal;
        var bend = (yaw.Forward - direction * yaw.Forward.Dot( direction )).Normal;
        float along = (length * length + 14 * 14 - 13 * 13) / (2 * length);
        var thigh = direction * along + bend * Sqrt( Max( 0, 14 * 14 - along * along ) );
        var shin = direction * length - thigh;
        // Lead the boot with the knee instead of dragging the trailing
        // leg upward at the last moment. Keep this bend out of the stance leg.
        float flex = planted ? 0 : Sin( PI * progress );
        float lift = climb * forward * flex * flex;
        var raise = Rotation.FromAxis( yaw.Left, -24 * lift );
        thigh = raise * thigh;
        float response = 1 / (strength * (2.55f + 1.45f * climb));
        leg.Thigh.SmoothRotate( Rotation.FromToRotation( Vector3.Down, thigh.Normal ) * yaw, response, Time.Delta );
        leg.Shin.SmoothRotate( Rotation.FromToRotation( Vector3.Down, shin.Normal ) * yaw, response, Time.Delta );
        // Roll through the toe at lift-off and present the heel at contact.
        float roll = planted ? 0 : Sin( progress * 2 * PI ) * 5 * System.Math.Clamp( (ankle - start).Dot( yaw.Forward ) / 14, -1, 1 );
        if ( planted && i != swing ) roll += toeOff * (10 + 12 * Jog + 8 * walk);
        // Carry toe-off into swing, then tip the toe up for heel contact.
        if ( !planted ) roll += walk * (15 * (1 - progress) + 5 * Sin( 2 * PI * progress ));
        if ( !planted ) roll += Jog * 24 * flex * (1 - progress);
        if ( !planted ) roll -= climb * 14 * Sin( PI * progress );
        leg.Foot.SmoothRotate( yaw * Rotation.FromPitch( roll ), response, Time.Delta );

        // Damp side drift at the knee without resisting an intentional strafe.
        var knee = leg.Thigh.WorldPosition - leg.Thigh.WorldRotation.Up * 7;
        float offset = (knee - hip).Dot( yaw.Left );
        float slip = (leg.Thigh.Velocity - rig.Hips.Velocity).Dot( yaw.Left );
        float guide = System.Math.Clamp( -offset * 240 - slip * 24, -900, 900 );
        leg.Thigh.ApplyForce( yaw.Left * (guide * leg.Thigh.Mass * forward) );

        // A bounded correction leaves the boot free to catch on solid geometry.
        var sole = ankle + yaw.Forward * 3 + Vector3.Down * 1.5f;
        sole += Vector3.Down * (.12f * load[i]);
        if ( planted && i != swing ) sole += Vector3.Up * (toeOff * (1 + walk));
        var correction = (sole - leg.Foot.WorldPosition) * 28 - leg.Foot.Velocity;
        if ( !planted )
        {
            correction += swingVelocity * .6f;
            correction += Vector3.Up * (lift * 65);
        }
        // Brake the descending boot near contact without overriding the physics solver.
        if ( planted || progress > .55f )
        {
            float gap = Max( 0, leg.Foot.WorldPosition.z - sole.z );
            float approach = -4 - 7 * gap;
            correction.z = Max( correction.z, approach - leg.Foot.Velocity.z );
        }
        float sideError = (sole - leg.Foot.WorldPosition).Dot( yaw.Left );
        correction += yaw.Left * (sideError * forward * 26);
        leg.Foot.ApplyImpulse( correction.Normal * Min( correction.Length, 3600 * Time.Delta ) * leg.Foot.Mass );
    }
}
