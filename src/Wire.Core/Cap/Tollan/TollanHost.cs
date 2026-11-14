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
	public StargateTollan Create( Vec3 pos, Ang ang, IGameEntity? backing = null )
	{
		gw.Enter();
		var e = backing == null ? (StargateTollan)ents.Create( "stargate_tollan" ) : gw.Attach<StargateTollan>( "stargate_tollan", backing ); // the engine entity of a spawned device stands for the scripted one
		if ( backing == null ) e.SetPos( pos );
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
