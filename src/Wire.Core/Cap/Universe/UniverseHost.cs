using Wire.Gmod;

namespace Wire.Cap.Universe;

/// <summary>
/// The glue of the scripted Universe gate: makes the translated gate (the same ents.Create and SpawnFunction tail the Lua runs), on the engine
/// entity of the gate the player spawned when GateHost asks for it, and holds no gate logic. The Lua gate makes its own model invisible
/// (SetColor alpha 1) and draws the ring and chevrons as prop_dynamic_override children (GateHost.PartsOf).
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
	public StargateUniverse Create( Vec3 pos, Ang ang, IGameEntity? backing = null )
	{
		gw.Enter();
		var e = backing == null ? (StargateUniverse)ents.Create( "stargate_universe" ) : gw.Attach<StargateUniverse>( "stargate_universe", backing ); // the engine entity of a spawned device stands for the scripted one
		if ( backing == null ) e.SetPos( pos );
		e.DrawShadow( false );
		if ( backing != null ) e.SpawnAngles = new Ang( 0, 0, 0 ); // SpawnFunction runs SetAngles after Spawn: children are made at the identity pose and rotated with the parent afterwards
		e.Spawn();
		e.Activate();
		e.SpawnAngles = null;
		if ( backing == null ) e.SetAngles( ang ); // the pose of an attached gate is its engine entity's
		e.SetGateGroup( "U@#" );
		e.SetLocale( true );
		e.SetWire( "Dialing Mode", -1 );
		return e;
	}
}
