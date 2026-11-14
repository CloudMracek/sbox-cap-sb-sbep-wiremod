using Wire.Gmod;

namespace Wire.Cap.Sg1;

/// <summary>
/// Glue of the translated SG1 gate: makes the gate on demand (the same ents.Create and SpawnFunction tail the Lua runs) and holds no gate logic.
/// </summary>
public sealed class Sg1Host
{
	const string Key = "cap.sg1.host";
	readonly GmodWorld gw;

	Sg1Host( WireWorld w ) { gw = Sg1Classes.Register( w ); }

	public static Sg1Host For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (Sg1Host)h;
		var host = new Sg1Host( w );
		w.Globals[Key] = host;
		return host;
	}

	/// <summary>ents.Create("stargate_sg1") + Spawn + Activate at the position (SpawnFunction without the player's trace).</summary>
	public StargateSg1 Create( Vec3 pos, Ang ang )
	{
		gw.Enter();
		var e = (StargateSg1)ents.Create( "stargate_sg1" );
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
