using Wire.Gmod;

namespace Wire.Cap.Movie;

/// <summary>
/// Glue of the translated Movie gate: makes the gate on demand (the same ents.Create and SpawnFunction tail the Lua runs) and holds no gate logic.
/// </summary>
public sealed class MovieHost
{
	const string Key = "cap.movie.host";
	readonly GmodWorld gw;

	MovieHost( WireWorld w ) { gw = MovieClasses.Register( w ); }

	public static MovieHost For( WireWorld w )
	{
		if ( w.Globals.TryGetValue( Key, out var h ) ) return (MovieHost)h;
		var host = new MovieHost( w );
		w.Globals[Key] = host;
		return host;
	}

	/// <summary>ents.Create("stargate_movie") + Spawn + Activate at the position (SpawnFunction without the player's trace).</summary>
	public StargateMovie Create( Vec3 pos, Ang ang, IGameEntity? backing = null )
	{
		gw.Enter();
		var e = backing == null ? (StargateMovie)ents.Create( "stargate_movie" ) : gw.Attach<StargateMovie>( "stargate_movie", backing ); // the engine entity of a spawned device stands for the scripted one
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
