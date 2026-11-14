using Wire.Gmod;

namespace Wire.Cap.Atlantis;

/// <summary>
/// Glue of the translated Atlantis gate: makes the gate on demand (the same ents.Create and SpawnFunction tail the Lua runs) and holds no gate logic.
/// </summary>
public sealed class AtlantisHost
{
	const string Key = "cap.atlantis.host";
	readonly GmodWorld gw;

	AtlantisHost( WireWorld w ) { gw = AtlantisClasses.Register( w ); }

	public static AtlantisHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (AtlantisHost)h;
		var host = new AtlantisHost( w );
		w.Globals[Key] = host;
		return host;
	}

	/// <summary>ents.Create("stargate_atlantis") + Spawn + Activate at the position (SpawnFunction without the player's trace).</summary>
	public StargateAtlantis Create( Vec3 pos, Ang ang )
	{
		gw.Enter();
		var e = (StargateAtlantis)ents.Create( "stargate_atlantis" );
		e.SetPos( pos );
		e.DrawShadow( false );
		e.Spawn();
		e.Activate();
		e.SetAngles( ang );
		e.SetGateGroup( "P@" );
		e.SetLocale( true );
		e.SetWire( "Dialing Mode", -1 );
		return e;
	}
}
