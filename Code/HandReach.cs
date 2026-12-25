using Sandbox;
using static System.MathF;

public sealed partial class PhysicalHand
{
    public Angles Follow { get; private set; }
    Vector3 Shoulder => body.Chest.WorldPosition + body.Chest.WorldRotation * new Vector3( -.45f, -8.65f * mirror, 1.2f );
    float pitch, lateral, depth;
    bool manualDepth;
    float cursorX, cursorY, gainX, gainY;

    void SetReach( Vector3 point, float yaw )
    {
        var v = Rotation.FromYaw( -yaw ) * (point - Shoulder);
        depth = System.Math.Clamp( v.Length, MinReach, MaxReach );
        pitch = System.Math.Clamp( Atan2( -v.z, v.x ) * 180 / PI, -65, 104 );
        lateral = Asin( System.Math.Clamp( v.Normal.y, -1, 1 ) ) * 180 / PI;
    }

    Vector2 HalfView
    {
        get
        {
            float horizontal = System.Math.Clamp( settings.Scene.Camera.FieldOfView * .5f, 1, 89 );
            float vertical = Atan( Tan( horizontal * PI / 180 ) * Screen.Size.y / Max( 1, Screen.Size.x ) );
            return new( horizontal, Max( 1, vertical * 180 / PI ) );
        }
    }

    void BeginControl( Angles view )
    {
        SetReach( Palm, view.yaw );
        manualDepth = false;
        gainX = gainY = 0;
        var half = HalfView;
        cursorX = lateral / half.x;
        cursorY = (pitch - view.pitch) / half.y;
    }

    // Integrate intent, never the displaced palm. Filter gain, not camera velocity.
    float Edge( ref float position, ref float strength, float delta, float half, float zone, float scale )
    {
        float before = position;
        // An arm resting below the view can come up to centre without looking skyward.
        position = System.Math.Clamp( position + delta / half, Min( before, -1 ), Max( before, 1 ) );
        float t = System.Math.Clamp( (Abs( position ) - zone) / (1 - zone), 0, 1 );
        if ( delta * position <= 0 || t == 0 ) { strength = 0; return 0; }
        float response = settings.CameraSmoothing > 0 ? 1 - Exp( -Time.Delta / settings.CameraSmoothing ) : 1;
        strength += (Pow( t, settings.FollowExponent ) * scale - strength) * response;
        float limit = settings.MaxFollowSpeed * Time.Delta;
        float turn = System.Math.Clamp( delta * strength, -limit, limit );
        // When the arm reaches its limit below the screen the camera can still catch up.
        // Consume that off-screen distance so reversing direction works immediately.
        if ( Abs( before ) > 1 ) position -= turn / half;
        else position = System.Math.Clamp( position - turn / half, Min( before, position ), Max( before, position ) );
        return turn;
    }

    void MoveReach( Angles look, float wheel, Angles view, float headYaw )
    {
        float x = look.yaw * settings.HorizontalSensitivity, y = look.pitch * settings.VerticalSensitivity;
        // Rotate the tangent controls as the head turns, especially when looking down.
        float angle = headYaw * PI / 180 * Sin( view.pitch * PI / 180 );
        float sweep = x * Cos( angle ) - y * Sin( angle );
        float lift = y * Cos( angle ) + x * Sin( angle );
        lateral = System.Math.Clamp( lateral + sweep, IsLeft ? -67 : -78, IsLeft ? 78 : 67 );
        if ( pitch > 80 && lift > 0 ) pitch = Max( 80, pitch - lift );
        else if ( lift != 0 ) pitch = System.Math.Clamp( pitch + lift, -65, Max( pitch, 80 ) );
        if ( wheel != 0 ) manualDepth = true;
        depth = System.Math.Clamp( depth + wheel * settings.ScrollSensitivity, MinReach, MaxReach );
        var half = HalfView;
        float h = Edge( ref cursorX, ref gainX, x, half.x, settings.HorizontalDeadZone, settings.HorizontalFollow );
        float v = Edge( ref cursorY, ref gainY, y, half.y, settings.VerticalDeadZone, settings.VerticalFollow );
        Follow = new Angles( v, h, 0 );
    }

    Vector3 ReachTarget( Rotation yaw )
    {
        float side = lateral * PI / 180;
        var dir = yaw * (Rotation.FromPitch( pitch ).Forward * Cos( side ) + Vector3.Left * Sin( side ));
        float distance = depth;
        if ( Controlling && !manualDepth && Held is not BodyGrip && settings.DepthAssist > 0 && !slot.Constrains( held ) )
        {
            var hit = settings.Scene.Trace.Ray( Shoulder, Shoulder + dir * (MaxReach + 3) )
                .IgnoreGameObjectHierarchy( GameObject ).Run();
            if ( hit.Hit && !hit.StartedSolid )
            {
                float error = (hit.EndPosition - Shoulder).Length - 1.5f - depth;
                distance += error * settings.DepthAssist * Max( 0, 1 - Abs( error ) / 7 );
            }
        }
        return Shoulder + dir * distance;
    }

    void DrawReachDebug()
    {
        var half = Screen.Size * .5f;
        settings.DebugOverlay.ScreenText( new Vector2( 28, 108 ), $"Reach {depth:F1}   Follow {gainX:F2} / {gainY:F2}", 16 );
        if ( !Controlling ) return;
        var zone = new Vector2( settings.HorizontalDeadZone, settings.VerticalDeadZone );
        foreach ( var box in new[] { zone, (zone + Vector2.One) * .5f } )
        {
            var r = half * box;
            for ( int i = -12; i <= 12; ++i )
            {
                for ( int side = -1; side <= 1; side += 2 )
                {
                    settings.DebugOverlay.ScreenText( half + new Vector2( r.x * i / 12, r.y * side ), ".", 12 );
                    settings.DebugOverlay.ScreenText( half + new Vector2( r.x * side, r.y * i / 12 ), ".", 12 );
                }
            }
        }
        settings.DebugOverlay.ScreenText( half + half * new Vector2( System.Math.Clamp( -cursorX, -1, 1 ), System.Math.Clamp( cursorY, -1, 1 ) ), "+", 20 );
        var pixel = settings.Scene.Camera.BBoxToScreenPixels( new BBox( Palm - Vector3.One * .1f, Palm + Vector3.One * .1f ), out _ ).Center;
        if ( (Palm - settings.Scene.Camera.WorldPosition).Dot( settings.Scene.Camera.WorldRotation.Forward ) > 0 )
            settings.DebugOverlay.ScreenText( pixel, IsLeft ? "L palm" : "R palm", 15 );
    }
}
