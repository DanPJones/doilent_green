using Sandbox;

// One frame of intent. No client-supplied positions, targets or object IDs.
public struct WalkerInput
{
    public Vector3 Move;
    public Angles Look;
    public float Wheel;
    public bool Jump, Sprint, Duck, Shove, View, RightArm, LeftArm, RightDown, RightPress, LeftDown, LeftPress;
    public byte Aux1, Aux2;

    static byte Button( string name ) => (byte)(Input.Pressed( name ) ? 1 :
        Input.Down( name ) ? 2 : Input.Released( name ) ? 3 : 0);

    public static WalkerInput Read() => new()
    {
        Move = Input.AnalogMove, Look = Input.AnalogLook, Wheel = Input.MouseWheel.y,
        Jump = Input.Down( "Jump" ), Sprint = Input.Down( "Run" ), Duck = Input.Down( "Duck" ),
        Shove = Input.Pressed( "Drop" ), View = Input.Pressed( "View" ),
        RightArm = Input.Down( "RightArm" ), LeftArm = Input.Down( "LeftArm" ),
        RightDown = Input.Down( "Attack2" ), RightPress = Input.Pressed( "Attack2" ),
        LeftDown = Input.Down( "Attack1" ), LeftPress = Input.Pressed( "Attack1" ),
        Aux1 = Button( "AuxiliaryAction1" ), Aux2 = Button( "AuxiliaryAction2" )
    };
}
