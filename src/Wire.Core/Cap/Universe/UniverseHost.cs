using Wire.Gmod;

namespace Wire.Cap.Universe;

/// <summary>
/// The glue of the scripted Universe gate. The native stargate simulation (StargateHost) keeps driving the gates the player spawns: the Lua gate
/// makes its own model invisible (SetColor alpha 1) and draws the ring and chevrons as prop_dynamic_override children, which the engine layer does
/// not show yet, so it is NOT attached to the live gates. This host makes the translated gate on demand (the same ents.Create and SpawnFunction
/// tail the Lua runs) and holds no gate logic.
/// </summary>
public sealed class UniverseHost
{
	const string Key = "cap.universe.host";
	readonly WireWorld world;
	readonly GmodWorld gw;

	UniverseHost( WireWorld w ) { world = w; gw = UniverseClasses.Register( w ); }

	public static UniverseHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (UniverseHost)h;
		var host = new UniverseHost( w );
		w.Globals[Key] = host;
		return host;
	}

	/// <summary>ents.Create("stargate_universe") + Spawn + Activate at the position (SpawnFunction without the player's trace).</summary>
	public StargateUniverse Create( Vec3 pos, Ang ang )
	{
		gw.Enter();
		var e = (StargateUniverse)ents.Create( "stargate_universe" );
		e.SetPos( pos );
		e.DrawShadow( false );
		e.Spawn();
		e.Activate();
		e.SetAngles( ang );
		e.SetGateGroup( "U@#" );
		e.SetLocale( true );
		e.SetWire( "Dialing Mode", -1 );
		return e;
	}
}
