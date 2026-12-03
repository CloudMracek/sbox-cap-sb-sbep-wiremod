using Wire.Cap.Stargate;
using Wire.Gmod;

namespace Wire.Cap.Tollan;

/// <summary>
/// The file level registrations of stargate_tollan (shared.lua, init.lua, cl_init.lua), made once per world:
/// list.Set("CAP.Entity", ...) and scripted_ents.Register of the server and client classes.
/// </summary>
public static class TollanClasses
{
	const string Key = "cap.tollan.classes";

	public static GmodWorld Register( WireWorld wire )
	{
		var w = StargateClasses.Register( wire );
		if ( wire.Globals.ContainsKey( Key ) ) return w.Enter();
		wire.Globals[Key] = true;
		w.Enter();
		list.Set( "CAP.Entity", new StargateTollan().PrintName, "stargate_tollan" );
		w.Register( "stargate_tollan", () => new StargateTollan(), StargateTollan.SpawnFunction );
		w.Register( "stargate_tollan#cl", () => new StargateTollanCl() );
		return w;
	}
}
