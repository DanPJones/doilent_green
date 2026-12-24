using Sandbox;

internal sealed partial class WalkerOutfit
{
    void Portrait()
    {
        var hair = new Color(.105f,.077f,.064f);
        var ash = new Color(.168f,.124f,.09f);
        var beard = new Color(.415f,.29f,.225f);
        var shadow = new Color(.53f,.32f,.225f);
        var lip = new Color(.42f,.195f,.153f);
        cut.Round( beard, 20, new(-5.99f,1.46f,1.4f,2.1f), new(-5.6f,2.44f,2.02f,1.61f),
            new(-4.44f,3.61f,2.92f,.47f), new(-3.2f,3.91f,3.22f,.04f) );
        cut.Round( skin, 20, new(-5.13f,1.92f,1.89f,2.08f), new(-4.26f,3.21f,2.67f,1.02f),
            new(-3.02f,3.97f,3.13f,.35f), new(-1.56f,4.19f,3.59f,.09f),
            new(-.64f,4.27f,3.83f), new(.51f,4.13f,3.69f), new(1.23f,4.46f,3.79f),
            new(3.3f,4.5f,3.79f,-.12f), new(5.65f,3.63f,3.3f,-.43f) );
        foreach ( int s in new[] { -1, 1 } )
        {
            Vector3 P( float x, float y, float z ) => new(x,s*y,z);
            cut.Tube( skin, new(-2.6f,.46f,.37f,-.38f,s*3.51f), new(-1.34f,.85f,.61f,-.51f,s*3.68f),
                new(.48f,.73f,.55f,-.66f,s*3.73f), new(.76f,.32f,.29f,-.64f,s*3.69f) );
            cut.Panel( shadow, P(4.21f,.54f,.3f), P(3.99f,1.63f,.76f), P(3.14f,2.68f,.49f),
                P(3.36f,2.35f,-.24f), P(4,.99f,-.32f) );
            cut.Panel( leather, P(4.24f,.66f,.12f), P(4.02f,1.56f,.49f), P(3.25f,2.53f,.31f), P(3.94f,1.61f,-.14f) );
            cut.Panel( new Color(.72f,.663f,.55f), P(4.24f,.81f,.1f), P(4.05f,1.56f,.34f), P(3.42f,2.34f,.24f), P(3.99f,1.56f,-.065f) );
            cut.Round( hair, 8, new(-.09f,.12f,.17f,4.04f,s*1.54f), new(.17f,.21f,.32f,4.05f,s*1.54f), new(.38f,.14f,.21f,4.08f,s*1.54f) );
            cut.Panel( hair, P(4.5f,.47f,.73f), P(4.42f,1.13f,1.24f), P(3.8f,2.22f,1.37f),
                P(3.06f,2.83f,.88f), P(3.8f,2.03f,1), P(4.28f,1.18f,.62f) );
            cut.Panel( beard, P(4.41f,0,-2.57f), P(4.1f,1.13f,-2.68f), P(3.72f,1.81f,-3.73f), P(4.44f,0,-3.16f) );
            cut.Panel( lip, P(4.47f,0,-3.09f), P(4.37f,.69f,-3.06f), P(3.97f,1.42f,-3.43f), P(4.46f,0,-3.61f) );
            cut.Panel( leather, P(4.53f,0,-3.26f), P(4.04f,1.39f,-3.42f), P(4.53f,0,-3.39f) );
            cut.Panel( beard, P(4.28f,0,-3.88f), P(4.19f,.76f,-3.93f), P(4.12f,0,-4.58f) );
        }
        cut.Tube( skin, new(-2.16f,.34f,.59f,4.36f), new(-1.86f,.67f,.86f,4.61f),
            new(-1.51f,.65f,.57f,4.75f), new(.18f,.48f,.42f,4.23f), new(1.24f,.19f,.58f,4.25f) );
        // The back of the hair extends down to the nape. Separate locks frame the eyes.
        cut.Round( hair, 20, new(-3.99f,1.77f,2.55f,-2.51f), new(-2.09f,2.81f,3.69f,-2.16f),
            new(.51f,3.66f,4.4f,-1.61f), new(2.88f,4.91f,4.63f,-.43f),
            new(4.66f,4.68f,4.25f,-.55f), new(6.11f,3.59f,3.34f,-.52f), new(6.84f,2.45f,2.19f,-.4f), new(7.24f,.92f,.77f,-.49f) );
        void Lock( Color shade, float tip, float x, float y, float sweep, float part )
        {
            cut.Round( shade, 9, new(tip,.09f,.13f,x,y), new(tip+.94f,.42f,.69f,x+.12f,y*.94f),
                new(3.26f,.92f,1.19f,4.11f-.112f*sweep*sweep,sweep),
                new(5.16f,1.34f,1.17f,2.81f,sweep*.78f), new(6.54f,1.53f,.81f,1.18f,part), new(7.21f-part*.14f,.61f,.33f,.64f,part) );
        }
        Lock( hair,-1.84f,1.35f,-3.8f,-3.84f,-1.86f );
        Lock( ash,.18f,3.09f,-2.94f,-2.83f,-1.57f );
        Lock( hair,.64f,3.92f,-2.28f,-2.12f,-1.48f );
        Lock( hair,-1.49f,1.41f,3.88f,3.71f,1.72f );
        Lock( ash,.02f,3.17f,3.13f,2.61f,1.16f );
        Lock( hair,.97f,4.22f,2.41f,1.51f,.47f );
        Lock( hair,.66f,4.58f,.92f,.07f,-.38f );
        Lock( ash,.95f,4.69f,.45f,-.82f,-.86f );
        cut.Attach( rig.Head, "Curtains and stubble", 1, 1, heightScale: PlayerBody.HeadScaleZ );
    }
}
