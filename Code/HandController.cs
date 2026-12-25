using Sandbox;

public enum GripBehavior { Hold, Toggle }

public sealed class HandController : Component
{
    [Property, Range( .05f, 1 )] public float HorizontalSensitivity { get; set; } = .85f;
    [Property, Range( 24, 26.4f )] public float MaxReach { get; set; } = 26.4f;
    [Property, Range( 8, 48 )] public float FollowStrength { get; set; } = 31;
    [Property, Range( 0, 1 )] public float HandDamping { get; set; } = .65f;
    [Property, Range( 1, 8 )] public float GrabDistance { get; set; } = 4.3f;
    [Property, Range( 2, 18 )] public float BlendSpeed { get; set; } = 8;
    [Property] public bool ShowDebug { get; set; }

    [Property, Range( .1f, 2 )] public float VerticalSensitivity { get; set; } = 1;
    [Property, Range( 14.5f, 22 )] public float MinReach { get; set; } = 14.7f;
    [Property, Range( .2f, 5 )] public float ScrollSensitivity { get; set; } = 1.6f;
    [Property, Range( 0, 1 )] public float DepthAssist { get; set; } = .35f;

    [Property, Group( "View" ), Range( .1f, .85f )] public float HorizontalDeadZone { get; set; } = .48f;
    [Property, Group( "View" ), Range( .1f, .85f )] public float VerticalDeadZone { get; set; } = .36f;
    [Property, Group( "View" ), Range( 0, 2 )] public float HorizontalFollow { get; set; } = .82f;
    [Property, Group( "View" ), Range( 0, 2 )] public float VerticalFollow { get; set; } = 1.15f;
    [Property, Group( "View" ), Range( 1, 4 )] public float FollowExponent { get; set; } = 1.55f;
    [Property, Group( "View" ), Range( 50, 600 )] public float MaxFollowSpeed { get; set; } = 320;
    [Property, Group( "View" ), Range( 0, .15f )] public float CameraSmoothing { get; set; } = .025f;
    [Property, Group( "View" ), Range( 75, 89 )] public float MaxHeadPitch { get; set; } = 86;
    [Property, Group( "View" ), Range( 10, 65 )] public float MaxHeadYaw { get; set; } = 50;
    [Property, Group( "View" )] public bool ReturnCamera { get; set; } = true;
    [Property, Group( "View" ), Range( 2, 22 )] public float ReturnSpeed { get; set; } = 9;

    [Property, Group( "Left hand" ), Range( 14.5f, 22 )] public float LeftMinReach { get; set; } = 14.7f;
    [Property, Group( "Left hand" ), Range( 24, 26.4f )] public float LeftMaxReach { get; set; } = 26.4f;
    [Property, Group( "Left hand" ), Range( 8, 48 )] public float LeftStrength { get; set; } = 31;
    [Property, Group( "Left hand" ), Range( 0, 1 )] public float LeftDamping { get; set; } = .65f;

    [Property, Group( "Left hand" ), Range( 2, 18 )] public float SupportSpeed { get; set; } = 5;
    [Property, Group( "Left hand" ), Range( 2, 20 )] public float OverrideSpeed { get; set; } = 11;

    [Property] public GripBehavior RightGrip { get; set; } = GripBehavior.Hold;
    [Property, Group( "Left hand" )] public GripBehavior LeftGrip { get; set; } = GripBehavior.Toggle;

    public PhysicalHand Right { get; private set; }
    public PhysicalHand Left { get; private set; }
    public PhysicalHand Manual { get; private set; }
    public bool Controlling => Manual != null;
    public bool Holding => Right.Holding;
    public Angles Follow => Manual?.Follow ?? default;
    Holster slot;
    Rotation rightView, leftView;

    enum ButtonOwner { None, Primary, Left, Blocked }
    ButtonOwner lmb;
    HandInteractable primary;
    bool previousRight, previousLeft;

    public void Initialize( PlayerBody rig, Holster holster )
    {
        slot = holster;
        Right = new( this, rig, slot, false );
        Left = new( this, rig, slot, true );
        rightView = leftView = rig.Chest.WorldRotation;
    }

    public void ReadInput( bool allowed, WalkerInput input, Angles view, float headYaw )
    {
        if ( !allowed ) { Interrupt(); return; }
        Route( input.RightArm, input.LeftArm, input.RightDown, input.RightPress,
            input.LeftDown, input.LeftPress, input.Look, view, headYaw, input.Wheel );
        var recipient = Right.Holding ? Right : Left;
        recipient.Forward( "AuxiliaryAction1", HandAction.Auxiliary1, input.Aux1 );
        recipient.Forward( "AuxiliaryAction2", HandAction.Auxiliary2, input.Aux2 );
        if ( !Controlling && Holding && input.Wheel != 0 )
            Right.Held.Action( HandAction.Adjust, HandPhase.Held, input.Wheel );
    }

    internal void Route( bool rightKey, bool leftKey, bool rmb, bool rightPress, bool down, bool press,
        Angles look, Angles view, float headYaw, float wheel )
    {
        if ( !rightKey || !leftKey ) Manual = rightKey ? Right : leftKey ? Left : null;
        else if ( !previousLeft ) Manual = Left;
        else if ( !previousRight ) Manual = Right;
        previousRight = rightKey;
        previousLeft = leftKey;

        // A press stays with its original recipient. Never synthesize a press on a mode change.
        bool releasingRight = RightGrip == GripBehavior.Hold ? !rmb : Manual == Right && rightPress && rmb && Holding;
        if ( lmb == ButtonOwner.Primary && (!down || Manual == Left || releasingRight || primary != Right.Held) )
        {
            if ( primary.IsValid() && primary == Right.Held )
                primary.Action( HandAction.Primary, HandPhase.Released, 0 );
            primary = null;
            lmb = ButtonOwner.Blocked;
        }
        if ( !down ) lmb = ButtonOwner.None;
        bool fresh = press && down && lmb == ButtonOwner.None;
        if ( fresh ) lmb = Manual == Left ? ButtonOwner.Left : ButtonOwner.Primary;

        Right.Command( Manual == Right, rmb, rightPress, look, view, wheel, headYaw, rightKey && leftKey );
        Left.Command( Manual == Left, down && lmb == ButtonOwner.Left, fresh && lmb == ButtonOwner.Left,
            look, view, wheel, headYaw );
        if ( lmb != ButtonOwner.Primary ) return;
        if ( fresh ) primary = Right.Held;
        if ( !primary.IsValid() || primary != Right.Held ) { lmb = ButtonOwner.Blocked; return; }
        primary.Action( HandAction.Primary, fresh ? HandPhase.Pressed : HandPhase.Held, 1 );
    }

    public void Step( PlayerBody rig, Rotation yaw, Rotation view )
    {
        // Following one hand with the head must not steer the opposite carry pose.
        if ( Manual != Left ) rightView = view;
        if ( Manual != Right ) leftView = view;
        Right.Step( rig, yaw, rightView );
        var item = Right.Held as Grabbable;
        bool assist = item.IsValid() && item.AutomaticSupport && !item.Storage.IsValid()
            && !Left.Controlling && !Left.Holding;
        Left.Step( rig, yaw, leftView, assist ? item : null );
    }

    public void Interrupt()
    {
        if ( primary.IsValid() && primary == Right?.Held )
            primary.Action( HandAction.Primary, HandPhase.Released, 0 );
        Right?.Interrupt();
        Left?.Interrupt();
        Manual = null;
        primary = null;
        previousRight = previousLeft = false;
        lmb = ButtonOwner.None;
    }

    protected override void OnDisabled() => Interrupt();

    protected override void OnUpdate()
    {
        if ( IsProxy || !ShowDebug || Right?.Valid != true ) return;
        Right.DrawDebug();
        Left.DrawDebug();
        string mode = Manual == Left ? "Left" : Manual == Right ? "Right" : "Look";
        DebugOverlay.ScreenText( new Vector2( 28, 58 ), $"{mode} | LMB {lmb} | {slot.State} {slot.Progress:P0}", 17 );
        string right = Holding ? $"holding {Right.Held.GameObject.Name}" : "empty";
        string left = Left.Holding ? $"holding {Left.Held.GameObject.Name}" : Left.Supporting ? "supporting" : "empty";
        DebugOverlay.ScreenText( new Vector2( 28, 82 ), $"Right {right} ({RightGrip}) | Left {left} ({LeftGrip})", 17 );
        foreach ( var pocket in slot.Slots )
            if ( pocket.IsValid() && pocket.State == Holster.SlotState.Empty )
                DebugOverlay.Sphere( new Sphere( pocket.Opening, pocket.InsertionRadius ), Color.Cyan, overlay: true );
    }
}
