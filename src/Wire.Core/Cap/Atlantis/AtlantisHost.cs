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
	public StargateAtlantis Create( Vec3 pos, Ang ang, IGameEntity? backing = null )
	{
		gw.Enter();
		var e = backing == null ? (StargateAtlantis)ents.Create( "stargate_atlantis" ) : gw.Attach<StargateAtlantis>( "stargate_atlantis", backing ); // the engine entity of a spawned device stands for the scripted one
		if ( backing == null ) e.SetPos( pos );
		e.DrawShadow( false );
		if ( backing != null ) e.SpawnAngles = new Ang( 0, 0, 0 ); // SpawnFunction runs SetAngles after Spawn: children are made at the identity pose and rotated with the parent afterwards
		e.Spawn();
		e.Activate();
		e.SpawnAngles = null;
		if ( backing == null ) e.SetAngles( ang ); // the pose of an attached gate is its engine entity's
		e.SetGateGroup( "P@" );
		e.SetLocale( true );
		e.SetWire( "Dialing Mode", -1 );
		return e;
	}
}
