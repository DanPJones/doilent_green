using Sandbox;
using static System.MathF;

// The fitted underlayer and garments share segment space. No cosmetic mesh
// adds mass or collision to the walker. Change the outfit before pressing Play.
internal sealed partial class WalkerOutfit( PlayerBody rig )
{
    bool Overcoat => rig.Overcoat;
    bool Balaclava => rig.Balaclava;
    Color Wool => rig.Wool;
    Color Knit => rig.Knit;
    Color Denim => rig.Denim;
    readonly Color leather = new( .105f, .09f, .085f );
    readonly Color mask = new( .075f, .08f, .092f );
    readonly Color trim = new( .225f, .285f, .28f );
    readonly Color brass = new( .63f, .46f, .26f );
    readonly Color skin = new( .72f, .49f, .36f );
    readonly Tailor cut = new();

    public void Dress()
    {
        foreach ( var limb in rig.Sides )
        {
            limb.Wrist = new GameObject( true, "Wrist" ) { Parent = limb.Forearm.GameObject };
            limb.Wrist.LocalPosition = Vector3.Down * (Overcoat ? 4.2f : 4.8f);
            limb.Wrist.LocalRotation = Rotation.Identity;
        }
        if ( Overcoat ) WinterOutfit();
        else ShirtAndJeans();
        if ( Balaclava ) Face( rig.Head );
        else Portrait();
    }

    void WinterOutfit()
    {
        cut.Tube( Denim, new(-5,4,6), new(-2,5.8f,9), new(3,5.4f,8.4f), new(6,4.8f,7.7f) );
        cut.Tube( leather, new(2,5.8f,8.9f), new(4,5.8f,8.9f) );
        cut.Attach( rig.Hips, "Waist", .78f, .74f );
        cut.Tube( Knit, new(-11,5.6f,8.4f), new(-7,5.4f,8), new(-1,6,9) );
        cut.Attach( rig.Spine, "Lower knit", .76f, .70f, 6 );
        cut.Tube( Knit, new(-3.5f,5.8f,8.5f), new(2,6.5f,10),
            new(6,5.4f,10), new(8,4.25f,7.5f), new(10,3.6f,4.2f) );
        cut.Tube( Knit, new(8,4,4.5f), new(11,3.7f,3.9f), new(14.8f,3.3f,3.4f) );
        cut.Attach( rig.Chest, "Roll neck", .76f, .70f, -4 );
        Coat();

        foreach ( var limb in rig.Sides ) Limbs( limb );
    }

    void Coat()
    {
        // Straight coat tail rides on the pelvis while the upper coat can twist.
        cut.Tube( Wool, new(-11,7.35f,10.85f,-.65f), new(-10.5f,7.6f,11,-.65f),
            new(-3,7.3f,10.55f,-.5f), new(4,6.7f,9.7f), new(7,6.4f,9.3f) );
        cut.Panel( leather, new(-8.36f,-1.15f,-10.9f), new(-8.36f,1.15f,-10.9f), new(-7.91f,0,-3) );
        cut.Panel( leather, new(7.02f,-1,-11), new(7.02f,1,-11), new(6.92f,0,-2) );
        cut.Attach( rig.Hips, "Coat hem", .77f, .73f );

        cut.Tube( Wool, new(-12,6.9f,10), new(-7,6.45f,9.7f), new(-1,6.92f,10.3f) );
        foreach ( int side in new[] { -1, 1 } )
        {
            Vector3 P( float x, float y, float z ) => new( x, side * y, z );
            cut.Panel( trim, P(6.45f,3,-8), P(4.5f,7.9f,-6), P(4.5f,7.9f,-7.1f), P(6.45f,3,-9.1f) );
        }
        foreach ( float z in new[] { -5f, -8f, -11f } )
            cut.Tube( brass, new(z-.42f,.23f,.42f,7), new(z+.42f,.23f,.42f,7) );
        // Faded centre seam follows the back instead of crossing the waist gap.
        cut.Panel( trim, new(-7.02f,-.12f,-1), new(-7.02f,.12f,-1), new(-6.53f,.12f,-7), new(-6.53f,-.12f,-7) );
        cut.Panel( trim, new(-6.53f,-.12f,-7), new(-6.53f,.12f,-7), new(-6.98f,.12f,-12), new(-6.98f,-.12f,-12) );
        cut.Attach( rig.Spine, "Coat waist", .76f, .71f, 6 );
        cut.Tube( Wool, new(-3.4f,6.95f,10.3f), new(1,7.1f,10.65f),
            new(5,6.6f,12), new(7,5.4f,10.5f), new(10,4.6f,5.5f,.6f) );
        cut.Tube( Wool, new(8,5,6), new(10,5.3f,6.35f,-.3f), new(11.4f,5.15f,6.25f,-.2f) );
        cut.Panel( Knit, new(7.45f,0,-4), new(6.75f,-4,9), new(6.75f,4,9) );
        for ( int sign = -1; sign <= 1; sign += 2 )
        {
            Vector3 P( float x, float y, float z ) => new( x, sign * y, z );
            cut.Panel( trim, P(7.55f,0,-5), P(7.25f,3.7f,6), P(5.65f,8.4f,4) );
            cut.Panel( trim, P(7.25f,3.7f,6), P(5.1f,8.9f,7), P(4.15f,4.1f,11.6f) );
            cut.Panel( Wool, P(7.55f,0,-5), P(7.25f,3.7f,6), P(4.15f,4.1f,11.6f) );
            // Rear shoulder yoke.
            cut.Panel( trim, P(-6.95f,0,5), P(-5.8f,6,5.6f), P(-5.8f,6,5.2f), P(-7,0,4.6f) );
            cut.Panel( trim, P(-5.8f,6,5.6f), P(-3.5f,10.5f,6), P(-3.5f,10.5f,5.6f), P(-5.8f,6,5.2f) );
        }
        cut.Attach( rig.Chest, "Wool coat", .76f, .71f, -4 );
    }

    void Limbs( PlayerBody.BodySide limb )
    {
        float side = limb.Side;
        cut.Tube( Denim, new(-8.7f,3.3f,3.2f), new(-6,3.9f,3.65f,.4f), new(3,4.7f,4.25f),
            new(7,4.7f,4.6f), new(9,3.6f,3.6f) );
        cut.Attach( limb.Thigh, "Trouser leg", .79f, .75f );
        // Gather the trouser leg inside the raised leather shaft. The shaft
        // follows the shin while the toe and sole rotate with the ankle.
        cut.Tube( Denim, new(-2.5f,2.6f,2.55f), new(-.8f,2.9f,2.8f),
            new(.1f,4.15f,4,-.4f), new(.8f,4.25f,3.95f,-.4f), new(1.5f,3.6f,3.6f,-.45f),
            new(2.4f,3.95f,3.75f,-.5f), new(5,3.6f,3.5f), new(7.6f,3.5f,3.45f,.3f) );
        cut.Attach( limb.Shin, "Tucked trousers", .76f, .71f );
        cut.Tube( leather, new(-7.4f,3.05f,2.9f), new(-5,2.95f,2.8f), new(-1,3.35f,3.15f) );
        cut.Tube( mask, new(-1.9f,3.45f,3.25f), new(-.85f,3.5f,3.3f) );
        cut.Attach( limb.Shin, "Boot shaft", .88f, .83f );
        cut.Tube( mask, new(-2.45f,6.55f,3.6f), new(-1.2f,6.75f,3.7f) );
        cut.Tube( leather, new(-1.2f,6.65f,3.6f), new(.6f,6.4f,3.45f), new(1.35f,5.65f,3.35f,-.55f),
            new(3.5f,3.15f,3.15f,-3), new(4.25f,2.5f,2.5f,-3) );
        cut.Attach( limb.Foot, "Work boot", .90f, .78f );

        Color sleeve = Overcoat ? Wool : Knit;
        float r = Overcoat ? 3.85f : 3.25f;
        cut.Tube( sleeve, new(-8,2.9f,2.75f), new(-5,r-.3f,r-.6f), new(2,r+.2f,r-.3f),
            new(5,r+.15f,r,-.3f,-side*.75f), new(6.7f,3.2f,3,-.45f,-side*2),
            new(7.5f,1.5f,1.5f,-.55f,-side*3.65f) );
        cut.Attach( limb.Arm, "Shoulder", .72f, .69f );
        cut.Tube( sleeve, new(-4,3,2.85f), new(-2,3.3f,3.15f), new(3,r-.25f,r-.65f,-.2f), new(7.9f,3.1f,3) );
        if ( Overcoat )
        {
            var patch = new Color(.112f,.121f,.115f);
            cut.Panel( patch, new(-3.8f,-1.4f,3), new(-3.25f,-1.3f,7), new(-3.25f,1.3f,7), new(-3.8f,1.4f,3) );
            cut.Panel( patch, new(-3.8f,-1.4f,3), new(-3.8f,1.4f,3), new(-3.7f,.7f,1.8f), new(-3.7f,-.7f,1.8f) );
        }
        cut.Tube( leather, new(-4.6f,2.7f,2.55f), new(-3.8f,2.75f,2.6f) );
        cut.Attach( limb.Forearm, "Sleeve and cuff", .74f, .70f );
        cut.Tube( leather, new(-10,1.7f,1.15f,.4f), new(-8.7f,2.4f,1.8f), new(-6.5f,2.5f,1.85f), new(-4,1.95f,1.65f) );
        cut.Tube( leather, new(-8,1,1,1.55f,-side), new(-6.1f,1.25f,1.1f,1.9f,-side), new(-5,1,1,1.2f,-side) );
        cut.AttachTo( limb.Wrist, "Glove", new Vector3( .74f, .70f, 1 ), -limb.Wrist.LocalPosition.z );
    }

    void Face( Rigidbody head )
    {
        Color fabric = Balaclava ? mask : skin;
        cut.Tube( fabric, new(-5.8f,3.2f,2.65f,.9f), new(-4.3f,4.3f,3.7f,.4f),
            new(-1,4.85f,4.28f), new(2.6f,4.95f,4.45f,-.1f), new(4.6f,4.35f,3.9f,-.25f),
            new(5.9f,3.1f,2.85f,-.4f), new(6.5f,1.35f,1.25f,-.45f) );
        if ( Balaclava )
        {
            cut.Tube( mask, new(-7.2f,3.85f,3.65f), new(-4,4,3.72f), new(-2,4.4f,4) );
            cut.Tube( mask, new(-1.7f,.7f,1.2f,4.65f), new(-.8f,.95f,.95f,4.8f), new(1.35f,.3f,.36f,4.65f) );
        }
        else cut.Tube( leather, new(2.7f,5,4.52f,-.1f), new(5,4.4f,3.9f,-.3f), new(6.7f,2,2,-.45f) );

        // Faceted inset patches follow the curve of the face.
        void Patch( Color color, float y, float z, float w, float h, float depth )
        {
            Vector3 Point( float u, float v )
            {
                float p = y + w*u;
                // Match the two front facets of the twelve-sided head.
                float edge = Abs( p );
                float inset = Min( edge, 2.18f )*.3f + Max( edge - 2.18f, 0 )*1.12f;
                return new( depth - inset, p, z + h*v + edge*.065f );
            }
            for ( int i = 0; i < 10; i++ )
            {
                float a = Tau*i/10, b = Tau*(i+1)/10;
                cut.Panel( color, Point(0,0), Point(Cos(a),Sin(a)), Point(Cos(b),Sin(b)) );
            }
        }
        foreach ( int sign in new[] { -1, 1 } )
        {
            float y = sign*1.82f;
            if ( Balaclava )
            {
                Patch( new Color(.16f,.16f,.17f), y,.7f,1.6f,.98f,4.97f );
                Patch( skin, y,.7f,1.38f,.76f,5.01f );
            }
            Patch( leather, y,.75f,1.17f,.43f,5.05f );
            Patch( new Color(.83f,.78f,.66f), y,.63f,.97f,.27f,5.09f );
            Patch( mask, y,.63f,.34f,.34f,5.13f );
        }
        Patch( skin, 0,-3.08f,1.62f,.8f,4.89f );
        Patch( leather, 0,-3.08f,1.18f,.17f,4.95f );
        cut.Attach( head, "Face", .91f, .88f, heightScale: PlayerBody.HeadScaleZ );
    }
}
