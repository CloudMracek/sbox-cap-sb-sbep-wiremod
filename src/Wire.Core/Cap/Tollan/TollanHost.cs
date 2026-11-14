using Wire.Gmod;

namespace Wire.Cap.Tollan;

/// <summary>
/// Glue of the translated Tollan gate: makes the gate on demand (the same ents.Create and SpawnFunction tail the Lua runs) and holds no gate logic.
/// </summary>
public sealed class TollanHost
{
	const string Key = "cap.tollan.host";
	readonly GmodWorld gw;

	TollanHost( WireWorld w ) { gw = TollanClasses.Register( w ); }

	public static TollanHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (TollanHost)h;
		var host = new TollanHost( w );
		w.Globals[Key] = host;
		return host;
	}

	/// <summary>ents.Create("stargate_tollan") + Spawn + Activate at the position (SpawnFunction without the player's trace, so no CartersRamps).</summary>
	public StargateTollan Create( Vec3 pos, Ang ang )
	{
		gw.Enter();
		var e = (StargateTollan)ents.Create( "stargate_tollan" );
		e.SetPos( pos );
		e.Spawn();
		e.Activate();
		e.SetAngles( ang );
		e.SetGateGroup( "M@" );
		e.SetLocale( true );
		e.SetWire( "Dialing Mode", -1 );
		return e;
	}
}
