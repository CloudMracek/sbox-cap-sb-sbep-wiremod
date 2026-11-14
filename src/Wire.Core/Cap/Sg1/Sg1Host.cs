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
	public StargateSg1 Create( Vec3 pos, Ang ang, IGameEntity? backing = null )
	{
		gw.Enter();
		var e = backing == null ? (StargateSg1)ents.Create( "stargate_sg1" ) : gw.Attach<StargateSg1>( "stargate_sg1", backing ); // the engine entity of a spawned device stands for the scripted one
		if ( backing == null ) e.SetPos( pos );
		e.DrawShadow( false );
		if ( backing != null ) e.SpawnAngles = new Ang( 0, 0, 0 ); // SpawnFunction runs SetAngles after Spawn: children are made at the identity pose and rotated with the parent afterwards
		e.Spawn();
		e.Activate();
		e.SpawnAngles = null;
		if ( backing == null ) e.SetAngles( ang ); // the pose of an attached gate is its engine entity's
		e.SetGateGroup( "M@" );
		e.SetLocale( true );
		e.SetWire( "Dialing Mode", -1 );
		return e;
	}
}
