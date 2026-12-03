using Wire.Cap.Stargate;
using Wire.Gmod;

namespace Wire.Cap.Movie;

/// <summary>
/// The file level registrations of stargate_movie (shared.lua, init.lua, cl_init.lua), made once per world:
/// list.Set("CAP.Entity", ...) and scripted_ents.Register of the server and client classes.
/// </summary>
public static class MovieClasses
{
	const string Key = "cap.movie.classes";

	public static GmodWorld Register( WireWorld wire )
	{
		var w = StargateClasses.Register( wire );
		if ( wire.Globals.ContainsKey( Key ) ) return w.Enter();
		wire.Globals[Key] = true;
		w.Enter();
		list.Set( "CAP.Entity", new StargateMovie().PrintName, "stargate_movie" );
		w.Register( "stargate_movie", () => new StargateMovie(), StargateMovie.SpawnFunction );
		w.Register( "stargate_movie#cl", () => new StargateMovieCl() );
		return w;
	}
}
