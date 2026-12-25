using Sandbox;
using static System.MathF;

// Rebuild the static scenery locally. No trees or triangles in network snapshots.
public sealed class RoadCircuit : Component
{
    const float HalfWidth = 220;
    GameObject scenery;

    protected override void OnStart()
    {
        scenery = new GameObject( true, "Circuit scenery" ) { NetworkMode = NetworkMode.Never };
        Scene.Camera.ZFar = 32000;
        var route = Route();
        BuildRoad( route );
        PlantTrees( route );
    }

    protected override void OnDestroy()
    {
        if ( scenery.IsValid() ) scenery.Destroy();
    }

    // A long straight, a 180-degree sweeper, then a left-right offset on the return.
    static List<Vector3> Route()
    {
        var points = new List<Vector3>();
        void Arc( float x, float y, float radius, float angle, int steps )
        {
            for ( int i = 0; i < steps; i++ )
            {
                float a = angle - i * PI / 60;
                points.Add( new Vector3( x + radius * Cos( a ), y + radius * Sin( a ), 0 ) );
            }
        }
        for ( int i = 0; i < 125; i++ ) points.Add( new( -3900 - 100*i, -2200, 0 ) );
        Arc( -16400, 0, 2200, -PI/2, 60 );
        for ( int i = 0; i < 125; i++ )
        {
            float x = -16400 + i*100;
            float u = System.Math.Clamp( (x + 12400) / 4600, 0, 1 );
            points.Add( new( x, 2200 - 1050 * Pow( Sin( PI*u ), 2 ), 0 ) );
        }
        Arc( -3900, 700, 1500, PI/2, 30 );
        for ( int y = 700; y > -700; y -= 100 ) points.Add( new( -2400, y, 0 ) );
        Arc( -3900, -700, 1500, 0, 30 );
        return points;
    }

    void BuildRoad( List<Vector3> path )
    {
        var grass = new TrackMesh();
        var asphalt = new TrackMesh();
        var paint = new TrackMesh();
        var red = new TrackMesh();
        var white = new TrackMesh();
        var black = new TrackMesh();
        var shoulder = new TrackMesh();
        void Ground( float x1, float x2, float y1, float y2 )
        {
            grass.Quad( new(x1,y1,-.5f), new(x2,y1,-.5f), new(x2,y2,-.5f), new(x1,y2,-.5f) );
            var floor = scenery.Components.Create<BoxCollider>();
            floor.Center = new( (x1+x2)/2, (y1+y2)/2, -10 );
            floor.Scale = new( x2-x1, y2-y1, 20 );
        }
        Ground( -24000, -500, -8000, 8000 );
        Ground( -500, 2200, 500, 8000 );
        Ground( -500, 2200, -8000, -500 );
        Ground( 700, 2200, -500, 500 );

        int n = path.Count;
        Vector3 Edge( int i, float offset, float z )
        {
            var along = (path[(i+1)%n] - path[(i+n-1)%n]).Normal;
            return path[i%n] + Vector3.Up.Cross( along ) * offset + Vector3.Up * z;
        }
        for ( int i = 0; i < n; ++i )
        {
            void Strip( TrackMesh batch, float lo, float hi, float z, float endZ, bool solid = false )
            {
                batch.Quad( Edge(i,lo,z), Edge(i+1,lo,z), Edge(i+1,hi,endZ), Edge(i,hi,endZ), solid );
            }
            Strip( asphalt, -HalfWidth, HalfWidth, 0, 0 );
            var p = path[i];
            bool bend = p.x < -16400 || p.x > -3900 || (p.y > 0 && p.x > -12400 && p.x < -7800);
            bool entry = p.x > -2460 && Abs( p.y - 50 ) < 350;
            if ( !bend && i % 3 == 0 ) Strip( paint, -2, 2, .36f, .36f );
            for ( int side = -1; side <= 1; side += 2 )
            {
                if ( entry && side == 1 ) continue;
                float edge = side * HalfWidth;
                Strip( paint, edge - side*12, edge - side*7, .36f, .36f );
                Strip( shoulder, edge + side*30, edge + side*57, -.1f, -.1f );
                if ( !bend || p.x > -2460 )
                {
                    Strip( shoulder, edge, edge + side*30, -.1f, -.1f );
                    continue;
                }
                var curb = i % 2 == 0 ? red : white;
                Strip( curb, edge, edge + side*10, 0, 4, true );
                Strip( curb, edge + side*10, edge + side*22, 4, 4, true );
                Strip( curb, edge + side*22, edge + side*30, 4, 0, true );
            }
        }

        // Access road meets the straight section of the near bend at grade.
        asphalt.Quad( new(-2180,-220,0), new(-500,-220,0), new(-500,220,0), new(-2180,220,0) );
        foreach ( int sign in new[] { -1, 1 } )
        {
            float y = sign*210;
            paint.Quad( new(-2180,y,.36f), new(-500,y,.36f), new(-500,y+sign*5,.36f), new(-2180,y+sign*5,.36f) );
        }
        for ( int i = 0; i < 20; i++ )
        for ( int j = 0; j < 2; j++ )
        {
            float x = -4900 + j*20, y = -2400 + i*20;
            var tile = (i+j)%2 == 0 ? paint : black;
            tile.Quad( new(x,y,.6f), new(x+20,y,.6f), new(x+20,y+20,.6f), new(x,y+20,.6f) );
        }
        grass.Finish( scenery, "Grass", new(.37f,.5f,.22f), TrackMesh.Grain( true ) );
        asphalt.Finish( scenery, "Asphalt", new(.27f,.28f,.30f), TrackMesh.Grain( false ) );
        shoulder.Finish( scenery, "Gravel", new(.53f,.48f,.38f) );
        red.Finish( scenery, "Red rumble strips", new(.78f,.14f,.09f) );
        white.Finish( scenery, "Cream rumble strips", new(.92f,.87f,.73f) );
        paint.Finish( scenery, "Edge lines and grid", new(.94f,.91f,.8f) );
        black.Finish( scenery, "Grid squares", new(.08f,.08f,.09f) );
    }

    void PlantTrees( List<Vector3> path )
    {
        var random = new System.Random( 1994 );
        var trees = new Tailor();
        var bark = new Color( .27f, .18f, .115f );
        Color[] pines = { new(.12f,.27f,.17f), new(.17f,.33f,.18f), new(.21f,.36f,.2f) };
        var planted = new List<Vector3>();
        for ( int i = 0; i < 460; i++ )
        {
            var p = new Vector3( random.Next( -21000, -550 ), random.Next( -4900, 4900 ), 0 );
            if ( p.x > -3050 && Abs( p.y ) < 640 ) continue;
            if ( path.Any( q => (p-q).Length < 555 ) || planted.Any( q => (p-q).Length < 315 ) ) continue;
            planted.Add( p );
            float h = random.Next( 280, 630 );
            float r = h * .025f;
            var needles = pines[random.Next( pines.Length )];
            trees.Round( bark, 7, new(-1,r,r,p.x,p.y), new(h*.62f,r*.6f,r*.6f,p.x,p.y) );
            for ( int layer = 0; layer < 3; layer++ )
            {
                float z = h * (.18f + layer*.2f);
                float w = h * (.224f - layer*.039f);
                trees.Round( needles, 9, new(z,w,w,p.x,p.y), new(z+h*.42f,1,1,p.x,p.y) );
            }
            var trunk = scenery.Components.Create<BoxCollider>();
            trunk.Center = p + Vector3.Up * (h*.3f);
            trunk.Scale = new( r*1.8f, r*1.8f, h*.6f );
        }
        trees.AttachTo( scenery, "Pines", Vector3.One );

        // Direction boards face the access road across the junction.
        var signs = new Tailor();
        foreach ( int sign in new[] { -1, 1 } )
        {
            float y = sign*93;
            signs.Round( bark, 6, new(0,4,4,-2740,y), new(88,4,4,-2740,y) );
            signs.Panel( new Color(.12f,.13f,.12f), new(-2734,y-75,56), new(-2734,y+75,56),
                new(-2734,y+75,122), new(-2734,y-75,122) );
            for ( int i = -1; i <= 1; i++ )
            {
                float a = y + 45*i;
                foreach ( int vertical in new[] { -1, 1 } )
                    signs.Panel( new Color(1,.72f,.1f), new(-2733,a-sign*20,89+vertical*26),
                        new(-2733,a,89+vertical*26), new(-2733,a+sign*19,89), new(-2733,a-sign,89) );
            }
        }
        signs.AttachTo( scenery, "Junction arrows", Vector3.One );
    }
}
