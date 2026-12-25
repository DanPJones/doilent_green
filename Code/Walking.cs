using Sandbox;
using static System.MathF;

public sealed class Walking : Component
{
    [RequireComponent] public PlayerBody Rig { get; set; }
    [RequireComponent] public PlayerBalance Balance { get; set; }
    [Property, Range( 40, 190 )] public float MaxSpeed { get; set; } = 56;
    [Property, Range( 76, 190 )] public float SprintSpeed { get; set; } = 104;
    float sprint, crouch;
    [Property, Group( "Jump" ), Range( 100, 260 )] public float JumpSpeed { get; set; } = 190;
    [Property, Group( "Jump" ), Range( .15f, 1 )] public float ChargeTime { get; set; } = .4f;
    float charge;
    bool jumping, jumpPressed, waitForRelease;
    [Property, Group( "Crouch" ), Range( 6, 20 )] public float CrouchDepth { get; set; } = 18;
    [Property, Group( "Crouch" ), Range( 1, 6 )] public float CrouchTransition { get; set; } = 2.8f;
    [Property, Group( "Crouch" ), Range( 10, 50 )] public float CrouchSpeed { get; set; } = 26;
    [Property, Group( "Crouch" ), Range( 0, 32 )] public float CrouchLean { get; set; } = 25;
    [Property] public bool SpawnInteractionSamples { get; set; } = true;
    [Property] public float Acceleration { get; set; } = 430;
    [Property] public float Braking { get; set; } = 480;
    [Property, Range( 4, 24 )] public float JointStrength { get; set; } = 14;

    [Property, Range( 0, 1.8f )] public float StandingHipLift { get; set; } = 1.55f;
    [Property, Range( 22, 28 )] public float WalkStepLength { get; set; } = 26;
    [Property, Range( 0, 1.5f )] public float WalkHipLift { get; set; } = 1.15f;
    [Property, Range( 2, 8 )] public float StepHeight { get; set; } = 2.6f;
    [Property, Range( .4f, 1 )] public float StairSpeedScale { get; set; } = .62f;
    [Property, Range( 0, 5 )] public float WalkBounce { get; set; } = 1.8f;
    [Property, Range( 0, 5 )] public float JogBounce { get; set; } = 2.5f;
    [Property, Range( 70, 120 )] public float FirstPersonFov { get; set; } = 112;
    [Property, Range( 0, 3 )] public float FirstPersonEyeLift { get; set; } = 1.25f;
    float? sceneFov, sceneNear;
    float fallFollow;
    const float HeadPitchShare = .55f;
    [Property, Range( 0, 1 )] public float HeadStability { get; set; } = .72f;
    const float RestPitch = 2;
    [RequireComponent] public HandController Hand { get; set; }
    [RequireComponent] public Holster Holster { get; set; }
    Angles savedView;
    bool returning;
    float headYaw;
    Angles gaze => view + new Angles( 0, headYaw, 0 );
    Angles view;
    enum CameraMode { FirstPerson, Rear, FrontLeft }
    CameraMode cameraMode;
    bool ThirdPerson => cameraMode != CameraMode.FirstPerson;
    bool? headVisible;
    Vector3 eye;
    Angles orbit;
    readonly Footsteps feet = new();
    Vector3 travel;
    [Property, Range( 0, 42 )] public float ArmSwingDegrees { get; set; } = 28;
    [Property, Range( 0, 12 )] public float WalkArmBackDegrees { get; set; } = 6;
    [Property, Range( 0, 14 )] public float WalkArmAngle { get; set; } = 7;
    [Property, Range( 0, 26 )] public float JogArmAngle { get; set; } = 19;
    [Property, Group( "Posture" ), Range( 0, 7 )] public float HipTurnDegrees { get; set; } = 3.8f;
    [Property, Group( "Posture" ), Range( 0, 10 )] public float ChestTurnDegrees { get; set; } = 6.5f;
    [Property, Group( "Posture" ), Range( 0, 4 )] public float PelvicRollDegrees { get; set; } = 2.2f;
    [Property, Group( "Posture" ), Range( 0, 6 )] public float WalkLeanDegrees { get; set; } = 2;
    [Property, Group( "Posture" ), Range( 6, 22 )] public float RestElbowBend { get; set; } = 15;
    [Property, Group( "Posture" ), Range( 0, .16f )] public float ForearmLag { get; set; } = .075f;
    float shoulderTurn, armSwing, weightShift, forearmSwing;
    [Property, Range( 0, 15 )] public float Slouch { get; set; } = 6;


    bool shove;
    Vector3 focus;

    protected override void OnStart()
    {
        if ( Networking.IsClient && !Networking.IsHost ) { GameObject.Enabled = false; return; }
        GameObject.NetworkMode = NetworkMode.Never;
        Rig.Build();
        if ( SpawnInteractionSamples ) Samples = InteractionSamples.Build();
        Hand.Initialize( Rig, Holster );
        Holster.Mount( Rig.Hips );
        WalkerView.Collect( Nodes, Rig, Holster );
        if ( !Guest ) LabSession.StartHost( this );
        focus = Rig.Chest.WorldPosition;
        eye = Rig.Head.WorldPosition;
    }

    internal readonly List<GameObject> Nodes = new();
    internal List<GameObject> Samples = new();
    internal bool Guest;
    WalkerInput controls;

    protected override void OnUpdate()
    {
        if ( IsProxy || Guest || !Rig.Hips.IsValid() ) return;
        ApplyInput( WalkerInput.Read() );
    }

    internal void ClearInput()
    {
        charge = 0;
        jumpPressed = false;
        ApplyInput( default );
    }

    internal void ApplyInput( WalkerInput input )
    {
        if ( input.Jump && !controls.Jump && !Balance.Down && !jumping ) jumpPressed = true;
        controls = input;
        if ( Hand.Right == null ) Hand.Initialize( Rig, Holster );
        bool wasActive = Hand.Controlling;
        bool allowed = !Balance.Down && Balance.Tipping == 0;
        var look = input.Look;
        Hand.ReadInput( allowed, input, view, headYaw );
        if ( !allowed ) { returning = false; headYaw = 0; }
        if ( Hand.Controlling && !wasActive )
        {
            savedView = gaze;
            returning = false;
        }
        if ( !Hand.Controlling && wasActive && allowed ) returning = Hand.ReturnCamera;
        if ( !Hand.Controlling && input.View )
        {
            cameraMode = cameraMode switch
            {
                CameraMode.FirstPerson => CameraMode.Rear,
                CameraMode.Rear => CameraMode.FrontLeft,
                _ => CameraMode.FirstPerson
            };
            orbit = default;
        }
        if ( Hand.Controlling )
        {
            orbit = default;
            headYaw = System.Math.Clamp( headYaw + Hand.Follow.yaw, -Hand.MaxHeadYaw, Hand.MaxHeadYaw );
            view.pitch = System.Math.Clamp( view.pitch + Hand.Follow.pitch, -Hand.MaxHeadPitch, Hand.MaxHeadPitch );
        }
        else if ( ThirdPerson && !Hand.Holding && input.RightDown )
        {
            orbit += input.Look;
            orbit.pitch = System.Math.Clamp( orbit.pitch, -60 - view.pitch, 75 - view.pitch );
        }
        else
        {
            orbit = default;
            if ( look.pitch != 0 || look.yaw != 0 ) returning = false;
            if ( returning )
            {
                float f = 1 - Exp( -Hand.ReturnSpeed * Time.Delta );
                view.pitch += (savedView.pitch - view.pitch) * f;
                headYaw += (savedView.yaw - gaze.yaw) * f;
                returning = Abs( savedView.pitch - view.pitch ) + Abs( savedView.yaw - gaze.yaw ) > .05f;
            }
            else
            {
                // Turn the body under the retained gaze without changing the camera direction.
                float turn = headYaw * (1 - Exp( -10 * Time.Delta ));
                view.yaw += turn;
                headYaw -= turn;
                view += look;
            }
        }
        view.pitch = System.Math.Clamp( view.pitch, -Hand.MaxHeadPitch, Hand.MaxHeadPitch );
        shove |= input.Shove;
    }

    void UpdateCrouch( float amount, float floor )
    {
        if ( Balance.Down ) { crouch = 0; return; }
        if ( amount < crouch )
        {
            // Include the path back from leaning forward as well as the upright head.
            var start = Rig.Head.WorldPosition;
            var end = Rig.Hips.WorldPosition.WithZ( floor + 68 );
            var hit = Scene.Trace.Ray( start, end ).Radius( 6 ).IgnoreGameObjectHierarchy( GameObject ).Run();
            if ( hit.Hit || hit.StartedSolid ) return;
        }
        float step = CrouchTransition * Time.Delta;
        crouch += System.Math.Clamp( amount - crouch, -step, step );
    }

    void UpdateJump( ref bool support, float height )
    {
        // A floor trace can still reach the floor well into takeoff.
        if ( Balance.Down ) jumping = false;
        if ( jumping && support && Rig.Hips.Velocity.z <= 0 && height <= 38 ) jumping = false;
        if ( jumping ) support = false;
        bool pressed = jumpPressed;
        jumpPressed = false;
        if ( Balance.Down || Balance.Tipping > 0 || !support || height > 38 )
        {
            charge = 0;
            waitForRelease = controls.Jump;
            return;
        }
        if ( waitForRelease )
        {
            waitForRelease = controls.Jump;
            return;
        }
        if ( pressed || controls.Jump ) charge = Min( 1, charge + Time.Delta / ChargeTime );
        if ( controls.Jump || charge <= 0 ) return;

        Rig.Jump( JumpSpeed * (.66f + .34f * charge) );
        charge = 0;
        jumping = true;
        support = false;
    }

    protected override void OnFixedUpdate()
    {
        if ( IsProxy ) return;
        var hips = Rig.Hips;
        if ( !Rig.Spine.IsValid() || Hand.Right == null ) return;
        var pos = hips.WorldPosition;
        var yaw = Rotation.FromYaw( view.yaw );
        var wish = yaw * controls.Move.WithZ( 0 );
        bool run = controls.Sprint;
        // Preserve partial stick input, cap the combined WASD vector.
        if ( wish.LengthSquared > 1 ) wish = wish.Normal;

        // Shorter backward strides leave time to clear the trailing toe.
        wish *= 1 - .3f * Max( 0, -wish.Dot( yaw.Forward ) );

        var ground = Scene.Trace.Ray( pos, pos + Vector3.Down * 47 )
            .IgnoreGameObjectHierarchy( GameObject ).Run();
        float height = pos.z - ground.EndPosition.z;
        bool support = ground.Hit && ground.Normal.z > 0.6f;
        if ( shove )
        {
            Rig.Chest.ApplyImpulse( yaw.Forward * 11000 );
            shove = false;
        }
        var speed = hips.Velocity.WithZ( 0 );
        UpdateJump( ref support, height );
        UpdateCrouch( controls.Duck ? 1 : .55f * charge, support ? ground.EndPosition.z : pos.z - 35 + crouch * CrouchDepth );
        float lowered = crouch * CrouchDepth;
        bool canSprint = crouch == 0 && run && wish.Dot( yaw.Forward ) > .1f && support && Balance.Control > .85f;
        sprint += System.Math.Clamp( (canSprint ? 1 : 0) - sprint, -5 * Time.Delta, 3 * Time.Delta );
        float topSpeed = MaxSpeed + (Max( MaxSpeed, SprintSpeed ) - MaxSpeed) * sprint;
        float pace = topSpeed + (MaxSpeed * StairSpeedScale - topSpeed) * feet.Uphill;

        pace += (Min( CrouchSpeed, pace ) - pace) * crouch;
        float targetHeight = 34.5f;
        bool walking = support && !Balance.Down && height > 22 - lowered * .65f && Balance.Control > .35f;
        if ( walking )
        {
            var intent = wish * pace * Balance.Control;
            // Let actual ground speed set the cadence. Keep a small lead for starts.
            var motion = Vector3.Lerp( speed, intent, .16f );
            travel = Vector3.Lerp( travel, motion, 1 - Exp( -16 * Time.Delta ) );
            targetHeight = feet.Advance( Rig, yaw, travel, ground.EndPosition.z, StepHeight, ground.Normal.z < .99f, sprint, WalkStepLength );
            targetHeight += WalkHipLift * feet.Walk + StandingHipLift * feet.Standing * Balance.Control;
        }
        else
        {
            feet.Reset();
            travel = Vector3.Zero;
        }
        float bounce = (WalkBounce + (JogBounce - WalkBounce) * feet.Jog) * Balance.Control;
        targetHeight += feet.Bounce * bounce;
        if ( lowered > 0 ) targetHeight = Max( 16, targetHeight - lowered );
        Balance.Step( Rig, height, support, targetHeight, lowered, controls.Jump );
        float tip = Balance.Tipping;
        Rig.UpdateFallPhysics( Balance.Down && Balance.Rise == 0, !support, tip );
        if ( Balance.Down || tip > 0 ) Hand.Interrupt();
        else Hand.Step( Rig, yaw, gaze.ToRotation() );
        if ( Balance.Down )
        {
            shoulderTurn = armSwing = weightShift = forearmSwing = 0;
            if ( Balance.Rise > 0 ) StandUp( yaw, Balance.Rise );
            return;
        }

        float control = Balance.Control;
        float pitchOver = tip * Balance.FallDirection.Dot( yaw.Forward );
        float rollOver = -tip * Balance.FallDirection.Dot( yaw.Left );
        if ( support )
        {
            var delta = wish * pace * control - speed;
            float limit = wish.Length > 0.01f ? Acceleration : Braking;
            var drive = delta.Normal * Min( delta.Length * 9, limit ) * control;
            hips.ApplyForce( drive * 52 );
            Rig.Chest.ApplyForce( drive * 30 );
        }

        float jog = feet.Jog;
        float moving = Min( 1, travel.Length / 40 );
        float idle = 1 - moving;
        // Positive means the left foot is ahead. Blend in the existing phase
        // lead to account for the time the physical trunk takes to turn.
        float twist = System.Math.Clamp( feet.Twist, -1, 1 ) * moving;
        float stride = walking ? (.65f * twist + .35f * feet.ArmLead) * control : 0;
        shoulderTurn += (stride - shoulderTurn) * (1 - Exp( -20 * Time.Delta ));
        float supportSide = walking ? feet.WeightShift * control : 0;
        weightShift += (supportSide - weightShift) * (1 - Exp( -24 * Time.Delta ));
        // Start the shoulder before contact, then let the elbow and hand trail it.
        float lead = walking ? feet.ArmLead * control : 0;
        float shoulderSwing = .68f * lead + .32f * shoulderTurn;
        armSwing += (shoulderSwing - armSwing) * (1 - Exp( -19 * Time.Delta ));
        float catchUp = ForearmLag > 0 ? 1 - Exp( -Time.Delta / ForearmLag ) : 1;
        forearmSwing += (armSwing - forearmSwing) * catchUp;

        float hipTurn = -HipTurnDegrees * shoulderTurn;
        float chestTurn = ChestTurnDegrees * shoulderTurn;
        float roll = PelvicRollDegrees * weightShift;
        float armAngle = (WalkArmAngle + (JogArmAngle - WalkArmAngle) * jog) * (1 - idle);
        for ( int i = 0; i < Rig.Sides.Count; i++ )
        {
            var leg = Rig.Sides[i];
            if ( walking ) feet.Drive( Rig, i, yaw, JointStrength * control );
            else
            {
                Pose( leg.Thigh, yaw );
                Pose( leg.Shin, yaw );
                Pose( leg.Foot, yaw );
            }
            float side = leg.Side;
            float reach = ArmSwingDegrees * side * (1 + .32f * jog);
            float swing = reach * armSwing;
            float trail = reach * (forearmSwing - armSwing);
            // Shift the whole arc back and let the elbow open on the return stroke.
            float back = WalkArmBackDegrees * feet.Walk * (1 + .5f * Max( 0, side * armSwing ));
            // Turn both arm segments inward together. The elbow sweeps out behind
            // the hip and the hand comes toward the chest on the forward stroke.
            var armFrame = yaw * Rotation.FromYaw( chestTurn - side * armAngle );
            float elbowRoll = (3 + .22f * armAngle) * side;
            float upper = 4 + 7 * jog + swing + back;
            // Reach forward to brace, or spread the arms when falling sideways.
            upper = upper * (1 - tip) - 30 * tip - 42 * pitchOver;
            elbowRoll += side * 48 * tip;
            var upperPose = armFrame * new Angles( upper, 0, elbowRoll ).ToRotation();
            var arm = side < 0 ? Hand.Right : Hand.Left;
            float handBlend = arm.Blend;
            // Help the mass of the lower arm follow the opposite stride.
            // Keep the assist aligned with the arm swing so impacts can deflect it.
            var offset = (leg.Forearm.WorldPosition - leg.Arm.WorldPosition).Dot( armFrame.Forward );
            var relative = (leg.Forearm.Velocity - Rig.Chest.Velocity).Dot( armFrame.Forward );
            float pull = (1.5f + 3 * jog - (swing + back + .25f * trail) * .23f - offset) * 310 - relative * 16;
            leg.Forearm.ApplyForce( armFrame.Forward * System.Math.Clamp( pull, -2200, 2200 ) * (1 - handBlend) * control * Min( 1, travel.Length / 45 ) );
            // Flex a little more in front and open the elbow on the backswing.
            float bend = RestElbowBend + moving * 5 - swing * .26f;
            bend += (60 - bend) * jog;
            float forearm = upper - System.Math.Clamp( bend - .55f * trail, 6, 62 );
            // The wrist shares this rigid body. Rotate about the forearm long axis.
            var lower = new Angles( forearm, 0, (-3 + 2.5f * idle) * side ).ToRotation();
            var wrist = Rotation.FromYaw( side * System.Math.Clamp( trail * .4f, -6, 6 ) );
            var lowerPose = armFrame * lower * wrist;
            if ( handBlend > 0 ) arm.BlendArm( ref upperPose, ref lowerPose );
            Pose( leg.Arm, upperPose, 2.5f );
            Pose( leg.Forearm, lowerPose, 1.9f );
        }
        // Raise the supporting hip and incline the spine toward that foot.
        // The connected torso shifts its weight without a lateral drive force.
        Pose( hips, yaw * new Angles( 0, hipTurn, roll ).ToRotation(), 1.45f );
        float lean = crouch * CrouchLean + Slouch * .7f + WalkLeanDegrees * moving + 3 * jog;
        float waistTurn = (hipTurn + chestTurn) * .5f;
        Pose( Rig.Spine, yaw * new Angles( lean * .22f + crouch * CrouchLean * .45f + 18 * pitchOver, waistTurn, -.85f * roll + 18 * rollOver ).ToRotation(), 1.9f );
        float sag = System.Math.Clamp( Rig.Chest.WorldRotation.Angles().pitch - lean, -4, 12 );
        float nod = feet.Nod * bounce;
        float pitch = lean - .85f * sag * (1 - tip) + .45f * nod + 34 * pitchOver;
        float chestRoll = -.55f * roll + 34 * rollOver;
        Pose( Rig.Chest, yaw * new Angles( pitch, chestTurn, chestRoll ).ToRotation(), 1.65f );
        StabilizeHead( yaw, nod, chestTurn, chestRoll );
    }

    void StandUp( Rotation yaw, float rise )
    {
        // Gather the knees, brace forward and straighten as the pelvis rises.
        float drive = .12f + .88f * rise;
        float fold = 58 * (1 - rise);
        Pose( Rig.Hips, yaw, drive );
        Pose( Rig.Spine, yaw * Rotation.FromPitch( fold * .3f ), drive );
        Pose( Rig.Chest, yaw * Rotation.FromPitch( fold * .6f ), drive );
        Pose( Rig.Head, yaw, drive );
        foreach ( var side in Rig.Sides )
        {
            Pose( side.Thigh, yaw * Rotation.FromPitch( -fold ), drive );
            Pose( side.Shin, yaw * Rotation.FromPitch( fold ), drive );
            Pose( side.Foot, yaw, drive );
            Pose( side.Arm, yaw * Rotation.FromPitch( -fold ), drive );
            Pose( side.Forearm, yaw * Rotation.FromPitch( -fold - 15 ), drive );
        }
    }

    void StabilizeHead( Rotation yaw, float nod, float turn, float roll )
    {
        // World-space aim cancels most of the stride, leaving a little follow-through.
        float stability = HeadStability * Balance.Control;
        float follow = 1 - stability;
        float pitch = RestPitch + view.pitch * HeadPitchShare + 1.3f * nod * follow;
        var gaze = new Angles( pitch, headYaw * .8f + turn * follow, roll * follow );
        Pose( Rig.Head, yaw * gaze.ToRotation(), 1 + .8f * stability );
    }

    void Pose( Rigidbody body, Rotation target, float response = 1 )
    {
        body.SmoothRotate( target, 1 / (response * JointStrength * (0.5f + 0.5f * Balance.Control)), Time.Delta );
    }

    protected override void OnPreRender()
    {
        if ( IsProxy || Guest || !Rig.Chest.IsValid() ) return;
        bool showHead = ThirdPerson;
        if ( headVisible != showHead )
        {
            foreach ( var mesh in Rig.Head.GetComponentsInChildren<ModelRenderer>() )
                mesh.RenderType = showHead ? ModelRenderer.ShadowRenderType.On : ModelRenderer.ShadowRenderType.ShadowsOnly;
            headVisible = showHead;
        }

        sceneFov ??= Scene.Camera.FieldOfView;
        sceneNear ??= Scene.Camera.ZNear;
        Scene.Camera.FieldOfView = ThirdPerson ? sceneFov.Value : FirstPersonFov;
        Scene.Camera.ZNear = ThirdPerson ? sceneNear.Value : 1;

        var pose = CameraPose();
        Scene.Camera.WorldPosition = pose.Position;
        Scene.Camera.WorldRotation = pose.Rotation;
    }

    internal bool ExternalView => ThirdPerson;
    internal Transform CameraPose()
    {
        var head = Rig.Head.WorldPosition;
        // Smooth stride motion while keeping the eyes close to the head during impacts.
        float verticalResponse = 20 - 6 * feet.Jog;
        eye = Vector3.Lerp( eye, head, 1 - Exp( -22 * Time.Delta ) )
            .WithZ( eye.z + (head.z - eye.z) * (1 - Exp( -verticalResponse * Time.Delta )) );

        // Follow turns promptly while filtering the rise and fall of a stride.
        var target = Rig.Chest.WorldPosition + Vector3.Down * 3;
        float vertical = Balance.Down ? 14 : 7;
        float z = focus.z + (target.z - focus.z) * (1 - Exp( -vertical * Time.Delta ));
        focus = Vector3.Lerp( focus, target, 1 - Exp( -14 * Time.Delta ) ).WithZ( z );
        // Ease into the tumble even if balance is lost while looking up or down.
        float targetFollow = 1 - Balance.Control;
        fallFollow += System.Math.Clamp( targetFollow - fallFollow, -4 * Time.Delta, 10 * Time.Delta );
        if ( !ThirdPerson )
        {
            var skull = Rig.Head.WorldRotation;
            var origin = Vector3.Lerp( eye, head, fallFollow );
            var desired = origin + skull.Forward * 4.6f + skull.Up * (PlayerBody.HeadScaleZ + FirstPersonEyeLift);
            var wall = Scene.Trace.Ray( head, desired ).Radius( 1.5f )
                .IgnoreGameObjectHierarchy( GameObject ).Run();
            var position = wall.StartedSolid ? head : wall.EndPosition;
            // The neck already supplies part of the look pitch. Add only the eye movement.
            // Keep mouse look responsive upright and follow all three axes when down.
            float eyePitch = view.pitch * (1 - HeadPitchShare) - RestPitch;
            var headView = skull * Rotation.FromPitch( eyePitch * (1 - fallFollow) );
            return new Transform( position, Rotation.Slerp( gaze.ToRotation(), headView, .22f + .78f * fallFollow ) );
        }

        // Offset only the camera so W still walks the character forward.
        var cameraAngles = gaze + orbit;
        if ( cameraMode == CameraMode.FrontLeft ) cameraAngles.yaw -= 135;
        var rotation = cameraAngles.ToRotation();
        var hit = Scene.Trace.Ray( focus, focus - rotation.Forward * 155 )
            .Radius( 4 ).IgnoreGameObjectHierarchy( GameObject ).Run();
        return new Transform( hit.EndPosition, rotation );
    }

}
