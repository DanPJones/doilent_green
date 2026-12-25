using Sandbox;

internal sealed partial class WalkerOutfit
{
    readonly Color belt = new( .265f, .136f, .083f );
    readonly Color button = new( .52f, .51f, .46f );

    void ShirtAndJeans()
    {
        var blue = rig.Jeans;
        var navy = rig.Shirt;
        var seam = blue * .81f;
        cut.Round( blue, 20, new(-5,3.2f,4.9f), new(-3,4.45f,6.65f,-.3f),
            new(-1,4.68f,7.1f,-.3f), new(1.55f,4.38f,6.85f), new(3,4.12f,6.4f) );
        cut.Round( belt, 24, new(1.65f,4.55f,6.93f), new(3.12f,4.35f,6.66f) );
        cut.Panel( brass, new(4.69f,-1.26f,1.7f), new(4.69f,1.26f,1.7f), new(4.5f,1.26f,3.09f), new(4.5f,-1.26f,3.09f) );
        cut.Panel( belt, new(4.72f,-1,1.91f), new(4.72f,1,1.91f), new(4.6f,1,2.86f), new(4.6f,-1,2.86f) );
        cut.Panel( seam, new(4.46f,0,1.6f), new(4.46f,.17f,1.6f), new(4.54f,.17f,-1), new(4.45f,0,-2) );
        foreach ( int s in new[] { -1, 1 } )
        {
            Vector3 P( float x, float y, float z ) => new(x,y*s,z);
            cut.Panel( blue, P(4.24f,2.7f,1.4f), P(4,3.25f,1.4f), P(3.8f,3.25f,3.25f), P(4.03f,2.7f,3.25f) );
            cut.Panel( seam, P(3.84f,3.55f,1.5f), P(3.89f,3.4f,1.5f), P(2.15f,6.2f,-.65f), P(2,6.25f,-.55f) );
            cut.Panel( seam, P(-4.8f,1.25f,1), P(-4.53f,3.23f,.89f), P(-4.81f,3.23f,-2.93f), P(-5.13f,1.48f,-2.35f) );
            cut.Panel( seam, P(-4.53f,3.23f,.89f), P(-3.52f,5.08f,.65f), P(-3.85f,4.94f,-2.27f), P(-4.81f,3.23f,-2.93f) );
        }
        cut.Attach( rig.Hips, "Jeans and belt", 1, 1 );

        // Blouse the fabric above the waistband and overlap the moving ribcage.
        cut.Round( navy, 20, new(-5.2f,4.06f,6.25f), new(-4.81f,4.72f,7.01f),
            new(-4.15f,5.34f,7.72f,.22f), new(-3.22f,5.28f,7.52f,.12f),
            new(-2,4.94f,7.22f), new(.6f,4.82f,7.22f), new(4.4f,5.09f,7.57f), new(5.8f,4.75f,7.3f) );
        Placket(4.42f,5.03f,.3f,4.98f,-3.75f,5.53f);
        cut.Attach( rig.Spine, "Shirt tuck", 1, 1 );
        cut.Round( navy, 20, new(-6,4.86f,7.36f), new(-5,5.14f,7.66f), new(-2,5.36f,8.02f),
            new(.8f,5.4f,8.34f), new(2.8f,5,8.74f), new(4.3f,4.25f,7.56f),
            new(5.48f,3.37f,5.09f), new(6,2.9f,3.44f) );
        Placket(3,5.08f,.6f,5.48f,-5,5.22f);
        cut.Round( skin, 16, new(4,2.97f,3.1f), new(6.65f,2.85f,2.99f),
            new(8.55f,2.6f,2.72f,-.12f), new(10.8f,2.76f,2.85f,-.23f) );
        cut.Round( navy, 20, new(5,3.42f,3.74f), new(6.8f,3.02f,3.29f) );
        foreach ( int s in new[] { -1, 1 } )
        {
            Vector3 P( float x, float y, float z ) => new(x,y*s,z);
            cut.Panel( skin, P(3.24f,1.34f,6.84f), P(3.24f,0,6.84f), P(5.23f,0,2.6f) );
            cut.Panel( navy * 1.32f, P(3.22f,1.05f,6.87f), P(1.04f,3.44f,6.54f), P(4.82f,3.06f,2.11f), P(5.09f,.28f,3.04f) );
            cut.Panel( navy * 1.18f, P(-4.44f,0,4), P(-3.51f,5,3.74f), P(-3.62f,5,3.5f), P(-4.55f,0,3.78f) );
        }
        cut.Panel( navy * 1.13f, new(5.24f,1.98f,1.08f), new(3.88f,5.97f,1.08f),
            new(3.7f,5.97f,-2.46f), new(4.79f,3.87f,-3.2f), new(5.24f,1.98f,-2.46f) );
        cut.Attach( rig.Chest, "Open collar", 1, 1 );
        foreach ( var limb in rig.Sides ) CasualLimbs( limb );
    }

    void Placket( float top, float x, float mid, float y, float bottom, float z )
    {
        var cloth = rig.Shirt * 1.17f;
        cut.Panel( cloth, new(x,-.43f,top), new(x,.43f,top), new(y,.43f,mid), new(y,-.43f,mid) );
        cut.Panel( cloth, new(y,-.43f,mid), new(y,.43f,mid), new(z,.43f,bottom), new(z,-.43f,bottom) );
        void Stud( float d, float h ) => cut.Round( button, 8, new(h-.14f,.14f,.16f,d), new(h+.14f,.14f,.16f,d) );
        Stud( (x+y)/2, (top+mid)/2 );
        Stud( (y+z)/2, (mid+bottom)/2 );
    }

    void CasualLimbs( PlayerBody.BodySide limb )
    {
        float s = limb.Side;
        var blue = rig.Jeans;
        var navy = rig.Shirt;
        cut.Round( blue, 18, new(-8.65f,2.59f,2.68f), new(-7,3.12f,2.96f,.26f),
            new(-5.66f,3.27f,3.03f,.3f), new(-4.96f,3.1f,3), new(-1,3.67f,3.26f),
            new(3.8f,4.06f,3.57f), new(6.8f,4.24f,3.48f,-.12f), new(9,3.36f,3.05f) );
        cut.Attach( limb.Thigh, "Relaxed denim", 1, 1 );
        cut.Round( blue, 18, new(-6.8f,3.18f,2.92f), new(-6,3.28f,3.02f,.18f),
            new(-5.5f,3.04f,2.95f), new(-4.7f,3.55f,3.07f,.38f), new(-3.8f,3.04f,2.9f),
            new(.7f,3.37f,3,-.28f), new(3.9f,3.16f,2.97f,-.16f),
            new(5.41f,2.96f,2.93f,.14f), new(6.6f,3.12f,2.96f,.26f), new(8,2.83f,2.7f) );
        cut.Round( blue * .83f, 18, new(-6.86f,3.23f,2.98f), new(-6.55f,3.28f,3.02f) );
        cut.Attach( limb.Shin, "Straight leg and hem", 1, 1 );
        cut.Round( mask, 18, new(-2.46f,5.72f,2.64f), new(-2.19f,6.04f,2.85f), new(-1.36f,6.05f,2.85f) );
        cut.Round( leather, 18, new(-1.36f,6,2.81f), new(-.39f,5.9f,2.77f),
            new(.58f,5.42f,2.6f,-.4f), new(1.25f,4.28f,2.53f,-1.51f), new(2.97f,2.66f,2.47f,-3) );
        cut.Attach( limb.Foot, "Leather shoes", 1, 1 );

        cut.Round( navy, 18, new(-8,2.54f,2.39f), new(-6.62f,3.07f,2.8f,-.3f), new(-5.7f,2.84f,2.65f),
            new(-4.8f,3.13f,2.94f,-.18f), new(.9f,3.46f,3.12f), new(4.3f,3.49f,3.29f,0,-s*.42f),
            new(6.82f,3.04f,2.91f,0,-s*.98f), new(8.83f,2.16f,2.53f,0,-s*2.75f) );
        cut.Attach( limb.Arm, "Dropped shoulder", 1, 1 );
        cut.Round( navy, 18, new(-3.35f,1.85f,1.72f), new(-2.6f,2.82f,2.47f), new(-1.8f,2.92f,2.61f),
            new(1.58f,2.83f,2.52f,-.16f), new(2.42f,2.6f,2.43f), new(3.5f,3.11f,2.83f,-.22f),
            new(4.41f,2.78f,2.52f), new(6.1f,3.02f,2.72f), new(7.9f,2.62f,2.46f) );
        cut.Round( navy * 1.14f, 16, new(-4.98f,1.93f,1.64f), new(-3.06f,2.04f,1.87f) );
        cut.Round( button, 8, new(-4.2f,.18f,.14f,0,s*1.75f), new(-3.88f,.18f,.14f,0,s*1.75f) );
        cut.Attach( limb.Forearm, "Sleeve and cuff", 1, 1 );
        cut.Tube( skin, new(-10,1.04f,.62f,.41f,-s*.34f), new(-9.4f,1.44f,.85f,.18f,-s*.27f),
            new(-7.8f,1.66f,.97f), new(-6.4f,1.53f,.99f), new(-4.6f,1.24f,1) );
        cut.Round( skin, 8, new(-8.17f,.42f,.43f,1.29f,-s*.82f), new(-6.7f,.68f,.63f,1.58f,-s*.36f), new(-5.8f,.37f,.41f,1.18f) );
        cut.AttachTo( limb.Wrist, "Hand", Vector3.One, -limb.Wrist.LocalPosition.z );
    }
}
