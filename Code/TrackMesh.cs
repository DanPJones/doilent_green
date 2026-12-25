using Sandbox;

// Batch the circuit by material. UVs stay in world space across road sections.
internal sealed class TrackMesh
{
    readonly List<Vertex> vertices = new();
    readonly List<int> indices = new();
    readonly List<Vector3> collision = new();

    public void Quad( Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool solid = false )
    {
        if ( (b - a).Cross( c - a ).z < 0 ) (b, d) = (d, b);
        var normal = (b - a).Cross( c - a ).Normal;
        var tangent = (b - a).Normal;
        int first = vertices.Count;
        void Add( Vector3 p )
        {
            vertices.Add( new Vertex( p, normal, tangent, new Vector4( p.x / 128, p.y / 128, 0, 0 ) ) );
            if ( solid ) collision.Add( p );
        }
        Add( a ); Add( b ); Add( c ); Add( d );
        indices.Add( first ); indices.Add( first + 1 ); indices.Add( first + 2 );
        indices.Add( first ); indices.Add( first + 2 ); indices.Add( first + 3 );
    }

    public void Finish( GameObject root, string name, Color tint, Material material = null )
    {
        if ( vertices.Count == 0 ) return;
        var mesh = new Mesh( material ?? Material.Load( "materials/dev/primary_white.vmat" ) );
        mesh.CreateVertexBuffer( vertices.Count, vertices );
        mesh.CreateIndexBuffer( indices.Count, indices );
        mesh.Bounds = BBox.FromPoints( vertices.Select( v => v.Position ) );
        var builder = Model.Builder.AddMesh( mesh );
        if ( collision.Count == vertices.Count ) builder.AddCollisionMesh( collision, indices );
        var obj = new GameObject( true, name ) { Parent = root };
        var renderer = obj.Components.Create<ModelRenderer>();
        renderer.Model = builder.Create();
        renderer.Tint = tint;
        if ( collision.Count == vertices.Count ) obj.Components.Create<ModelCollider>().Model = renderer.Model;
    }

    // Small repeatable aggregate / grass tiles. Keep the palette in the renderer tint.
    public static Material Grain( bool grass )
    {
        const int size = 128;
        var random = new System.Random( grass ? 931 : 174 );
        var pixels = new byte[size * size * 4];
        for ( int i = 0; i < pixels.Length; i += 4 )
        {
            byte value = (byte)random.Next( grass ? 140 : 180, 255 );
            pixels[i] = pixels[i+1] = pixels[i+2] = value;
            pixels[i+3] = 255;
        }
        if ( grass )
        {
            // Wrap short blades across tile edges.
            for ( int blade = 0; blade < 1300; blade++ )
            {
                int x = random.Next( size ), y = random.Next( size );
                byte value = (byte)random.Next( 125, 255 );
                for ( int step = 0; step < 4; step++ )
                {
                    int i = 4 * (((y+step)%size)*size + (x+step/2)%size);
                    pixels[i] = pixels[i+1] = pixels[i+2] = value;
                }
            }
        }
        var texture = Texture.Create( size, size ).WithData( pixels ).WithMips().Finish();
        var mat = Material.Load( "materials/dev/primary_white.vmat" ).CreateCopy();
        mat.Set( "g_tColor", texture );
        return mat;
    }
}
