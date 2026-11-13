using Sandbox;

namespace Wire.Sbox;

/// <summary>
/// Feeds the numpad impulses wire devices listen to (Wire.Entities.WireNumpad). Approximation: S&amp;box has no
/// numpad keys, so a player drives them with a console command (bind it to keys): "wire_numpad &lt;key&gt; 1" presses
/// the wire key group, "wire_numpad &lt;key&gt; 0" releases it.
/// </summary>
public static class WireNumpadCommands
{
	[ConCmd( "wire_numpad" )]
	public static void Numpad( int key, int down ) => Send( key, down );

	[Rpc.Host]
	static void Send( int key, int down )
	{
		var sys = Game.ActiveScene?.GetSystem<WireSystem>();
		var conn = Rpc.Caller;
		if ( sys == null || conn == null ) return;
		var ply = sys.Game.Wrap( Player.FindForConnection( conn )?.GameObject ) as IGamePlayer;
		if ( ply == null ) return;
		if ( down != 0 ) sys.World.Numpad.Press( ply, key ); else sys.World.Numpad.Release( ply, key );
	}
}
