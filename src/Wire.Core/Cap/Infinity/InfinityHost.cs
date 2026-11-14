using Wire.Gmod;

namespace Wire.Cap.Infinity;

/// <summary>
/// Glue of the translated Infinity gate: makes the gate on demand (the same ents.Create and SpawnFunction tail the Lua runs) and holds no gate logic.
/// </summary>
public sealed class InfinityHost
{
	const string Key = "cap.infinity.host";
	readonly GmodWorld gw;

	InfinityHost( WireWorld w ) { gw = InfinityClasses.Register( w ); }

	public static InfinityHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (InfinityHost)h;
		var host = new InfinityHost( w );
		w.Globals[Key] = host;
		return host;
	}

	/// <summary>ents.Create("stargate_infinity") + Spawn + Activate at the position (SpawnFunction without the player's trace).</summary>
	public StargateInfinity Create( Vec3 pos, Ang ang )
	{
		gw.Enter();
		var e = (StargateInfinity)ents.Create( "stargate_infinity" );
		e.SetPos( pos );
		e.DrawShadow( false );
		e.Spawn();
		e.Activate();
		e.SetAngles( ang );
		e.SetGateGroup( "M@" );
		e.SetLocale( true );
		e.SetWire( "Dialing Mode", -1 );
		return e;
	}
}
