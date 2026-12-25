using Sandbox;

// The chamber belongs to the pistol, even when the socket is empty.
public sealed class PistolProp : Grabbable
{
    [Property] public ItemSocket MagazineSocket { get; set; }
    [Property] public GameObject Slide { get; set; }
    [Property] public GameObject Catch { get; set; }
    [Property] public bool Chambered { get; set; }
    [Property, Range( 1, 3 )] public float SlideTravel { get; set; } = 2.75f;
    [Property, Range( 0, 400 )] public float RecoilImpulse { get; set; } = 165;
    [Property, Range( 0, 4000 )] public float ImpactImpulse { get; set; } = 1200;
    [Property, Range( 0, 400 )] public float MaxImpactSpeedChange { get; set; } = 175;
    public bool LockedOpen { get; private set; }
    public bool CanRack => !gripped && !returning && !cycling;
    public int ShotsFired { get; private set; }
    MagazineProp Magazine => MagazineSocket.IsValid() ? MagazineSocket.Installed as MagazineProp : null;
    float travel, catchPulse;
    bool gripped, completed, returning, cycling;

    // Automatic cycling uses only the shot recording.
    enum SlideSound { None, RackForward, Release }
    SlideSound onClose;

    internal void BeginRack()
    {
        gripped = true;
        completed = LockedOpen;
        if ( LockedOpen ) onClose = SlideSound.Release;
        LockedOpen = false;
    }

    internal void Pull( float delta )
    {
        if ( !gripped ) return;
        travel = System.Math.Clamp( travel + delta, 0, 1 );
        if ( travel >= 1 && !completed )
        {
            completed = true;
            Chambered = false;
            Sound.Play( "sounds/harbor_rack_back.sound", WorldPosition );
            onClose = SlideSound.RackForward;
        }
        // A complete forward stroke also closes the action while the hand follows.
        if ( travel == 0 && completed ) Close();
    }

    internal void EndRack()
    {
        gripped = false;
        ReturnSlide();
    }

    void ReturnSlide()
    {
        LockedOpen = completed && Magazine.IsValid() && Magazine.Rounds <= 0;
        if ( LockedOpen ) travel = 1;
        else returning = true;
    }

    void Close()
    {
        if ( onClose == SlideSound.Release ) Sound.Play( "sounds/harbor_slide_release.sound", WorldPosition );
        if ( onClose == SlideSound.RackForward ) Sound.Play( "sounds/harbor_rack_forward.sound", WorldPosition );
        onClose = SlideSound.None;
        returning = false;
        travel = 0;
        var mag = Magazine;
        if ( completed && !Chambered && mag.IsValid() && mag.Rounds > 0 )
        {
            mag.Rounds--;
            Chambered = true;
        }
        completed = false;
    }

    void Fire()
    {
        if ( !CanRack || LockedOpen || !Chambered )
        {
            DebugOverlay.ScreenText( new Vector2( 28, 170 ), LockedOpen ? "Slide open" : "Chamber empty", 18, duration: .65f );
            return;
        }

        Chambered = false;
        ShotsFired++;
        cycling = true;
        var start = WorldPosition + WorldRotation * new Vector3( 6.6f, 0, 2.55f );
        var hit = Scene.Trace.Ray( start, start + WorldRotation.Forward * 4096 )
            .IgnoreGameObjectHierarchy( Owner.GameObject ).Run();
        if ( hit.Hit && hit.GameObject.IsValid() )
        {
            var body = hit.GameObject.Components.GetInAncestorsOrSelf<Rigidbody>();
            if ( body.IsValid() && body.Active && body.MotionEnabled && !body.IsProxy )
            {
                // Limit the kick on light limbs and loose items. Off-center hits also turn the body.
                float impulse = System.MathF.Min( ImpactImpulse, body.Mass * MaxImpactSpeedChange );
                body.ApplyImpulseAt( hit.EndPosition, WorldRotation.Forward * impulse );
            }
        }
        // Push along the bore above the grip so the arm kicks back and rotates.
        Owner.Forearm.ApplyImpulseAt( start, WorldRotation.Backward * RecoilImpulse );
        Sound.Play( "sounds/harbor_shot.sound", start );
        if ( hit.Hit ) DebugOverlay.Sphere( new Sphere( hit.EndPosition, 1 ), Color.Yellow, duration: .35f );
        DebugOverlay.ScreenText( new Vector2( 28, 170 ), $"Shot {ShotsFired}", 18, duration: .45f );
    }

    public override string ActionLabel( HandAction action ) => action switch
    {
        HandAction.Auxiliary1 => MagazineSocket.IsValid() && MagazineSocket.Installed.IsValid()
            ? "Pistol / magazine release" : "Pistol / empty",
        HandAction.Auxiliary2 => "Pistol / slide release",
        _ => base.ActionLabel( action )
    };

    public override void Action( HandAction action, HandPhase phase, float value )
    {
        if ( phase != HandPhase.Pressed || Storage.IsValid() ) return;
        if ( action == HandAction.Auxiliary1 )
        {
            catchPulse = 1;
            if ( MagazineSocket.IsValid() ) MagazineSocket.Eject( Owner );
        }
        if ( action == HandAction.Primary && Owner?.Valid == true ) Fire();
        if ( action == HandAction.Auxiliary2 && LockedOpen && !gripped )
        {
            LockedOpen = false;
            onClose = SlideSound.Release;
            returning = true;
        }
    }

    protected override void OnUpdate()
    {
        if ( cycling )
        {
            travel = System.MathF.Min( 1, travel + Time.Delta * 18 );
            if ( travel == 1 )
            {
                cycling = false;
                completed = true;
                ReturnSlide();
            }
        }
        else if ( returning )
        {
            travel = System.MathF.Max( 0, travel - Time.Delta * 12 );
            if ( travel == 0 ) Close();
        }
        if ( Slide.IsValid() ) Slide.LocalPosition = Vector3.Backward * (travel * SlideTravel);
        if ( Owner?.Valid == true && Owner.GameObject.GetComponent<HandController>().ShowDebug )
        {
            string state = LockedOpen ? "Locked" : Chambered ? "Loaded" : "Empty";
            DebugOverlay.ScreenText( new Vector2( 28, 195 ), $"Chamber {state} | Slide {travel:P0} | Mag {Magazine?.Rounds.ToString() ?? "-"}", 17 );
        }
        if ( catchPulse > 0 && Catch.IsValid() )
        {
            catchPulse = System.MathF.Max( 0, catchPulse - Time.Delta * 6 );
            Catch.LocalPosition = Vector3.Right * (.09f * System.MathF.Sin( catchPulse * System.MathF.PI ));
        }
    }
}
