using System.Linq;
using Sandbox;
using Wire.Tools;

namespace Wire.Sbox;

/// <summary>Dev command: feeds the wiring tool HUD a sample for a few seconds so the panel can be inspected without aiming at a device.</summary>
public static class WireHudDemo
{
	[ConCmd( "wire_hud_demo" )]
	public static void Run( int stage = 0 )
	{
		var s = new WireAdvSession<string>(
			e => e == "gate" ? new[] { new AdvPort( "A", "NORMAL", "First operand\nsecond line" ), new AdvPort( "B", "NORMAL", null, true ), new AdvPort( "Text", "STRING" ), new AdvPort( "Link", "WIRELINK" ) } : new AdvPort[0],
			e => e == "src" ? new[] { new AdvPort( "Out", "NORMAL", "The result" ), new AdvPort( "Str", "STRING" ), new AdvPort( "Vec", "VECTOR" ) } : new AdvPort[0],
			e => e );
		s.Think( "gate", false );
		s.Scroll( "gate", 1 );
		if ( stage >= 1 ) { s.LeftClick( "gate", default, true, false ); s.Scroll( "gate", 1 ); }
		if ( stage >= 2 ) { s.LeftClick( "gate", default, false, false ); s.LeftClick( "src", default, false, false ); }
		WireToolHud.Ensure( Game.ActiveScene );
		var model = s.BuildHud( stage >= 2 ? "src" : "gate", false, (int)Screen.Width, (int)Screen.Height );
		_ = Pump( model );
	}

	static async System.Threading.Tasks.Task Pump( AdvHudModel m )
	{
		for ( int i = 0; i < 600; i++ ) { WireToolHud.ShowAdv( m ); await System.Threading.Tasks.Task.Delay( 100 ); }
	}
}
