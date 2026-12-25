using Sandbox;
using static System.MathF;

// Cross sections are specified from bottom to top, relative to a joint's body.
internal sealed class Tailor
{
    public record struct Ring( float Z, float Depth, float Width, float X = 0, float Y = 0 );
    readonly Dictionary<Color, List<Vertex>> batches = new();

    public void Tube( Color cloth, params Ring[] rings )
    {
        Round( cloth, 12, rings );
    }

    public void Round( Color cloth, int sides, params Ring[] rings )
    {
        Vector3 Point( Ring r, int i )
        {
            float angle = i * Tau / sides;
            return new( r.X + r.Depth * Cos( angle ), r.Y + r.Width * Sin( angle ), r.Z );
        }
        for ( int i = 0; i < sides; i++ )
        {
            var a = Point( rings[0], i );
            var b = Point( rings[0], i + 1 );
            Triangle( cloth, new( rings[0].X, rings[0].Y, a.z ), b, a );
            for ( int j = 1; j < rings.Length; j++ )
            {
                var c = Point( rings[j], i + 1 );
                var d = Point( rings[j], i );
                Triangle( cloth, a, b, c );
                Triangle( cloth, a, c, d );
                a = d;
                b = c;
            }
            Triangle( cloth, new( rings[^1].X, rings[^1].Y, a.z ), a, b );
        }
    }

    // Folded panels (lapels, pockets, seams) are visible on both sides.
    public void Panel( Color cloth, params Vector3[] points )
    {
        for ( int i = 2; i < points.Length; i++ )
        {
            Triangle( cloth, points[0], points[i-1], points[i] );
            Triangle( cloth, points[0], points[i], points[i-1] );
        }
    }

    // Extrude a convex side profile ordered counterclockwise in the X/Z plane.
    public void Profile( Color tint, float center, float halfWidth, params Vector2[] outline )
    {
        Vector3 Point( int index, float side ) => new( outline[index].x, center + side, outline[index].y );
        for ( int i = 0; i < outline.Length; i++ )
        {
            int j = (i + 1) % outline.Length;
            var a = Point( i, -halfWidth );
            var b = Point( j, -halfWidth );
            var c = Point( j, halfWidth );
            var d = Point( i, halfWidth );
            Triangle( tint, a, d, c );
            Triangle( tint, a, c, b );
            if ( i == 0 || j == 0 ) continue;
            Triangle( tint, Point( 0, -halfWidth ), a, b );
            Triangle( tint, Point( 0, halfWidth ), c, d );
        }
    }

    void Triangle( Color cloth, Vector3 a, Vector3 b, Vector3 c )
    {
        if ( !batches.TryGetValue( cloth, out var vertices ) )
            batches[cloth] = vertices = new();
        var tangent = (b - a).Normal;
        var normal = tangent.Cross( c - a ).Normal;
        vertices.Add( new Vertex( a, normal, tangent, Vector4.Zero ) );
        vertices.Add( new Vertex( b, normal, tangent, Vector4.Zero ) );
        vertices.Add( new Vertex( c, normal, tangent, Vector4.Zero ) );
    }

    public void Attach( Rigidbody part, string layer, float depth, float width, float offsetZ = 0, float heightScale = 1 )
    {
        AttachTo( part.GameObject, layer, new Vector3( depth, width, heightScale ), offsetZ );
    }

    public void AttachTo( GameObject parent, string layer, Vector3 scale, float offsetZ = 0 )
    {
        var material = Material.Load( "materials/dev/primary_white.vmat" );
        foreach ( var batch in batches )
        {
            var vertices = batch.Value;
            var mesh = new Mesh( material );
            mesh.CreateVertexBuffer( vertices.Count, vertices );
            mesh.CreateIndexBuffer( vertices.Count, Enumerable.Range( 0, vertices.Count ).ToList() );
            mesh.Bounds = BBox.FromPoints( vertices.Select( v => v.Position ) );
            var child = new GameObject( true, layer ) { Parent = parent };
            child.LocalPosition = Vector3.Up * offsetZ;
            child.LocalRotation = Rotation.Identity;
            child.LocalScale = scale;
            var renderer = child.Components.Create<ModelRenderer>();
            renderer.Model = Model.Builder.AddMesh( mesh ).Create();
            renderer.Tint = batch.Key;
        }
        batches.Clear();
    }
}
