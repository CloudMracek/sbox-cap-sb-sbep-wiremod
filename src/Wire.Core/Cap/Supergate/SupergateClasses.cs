using Wire.Cap.Stargate;
using Wire.Gmod;

namespace Wire.Cap.Supergate;

/// <summary>
/// The file level registrations of stargate_supergate (shared.lua, init.lua, cl_init.lua), made once per world:
/// list.Set("CAP.Entity", ...) and scripted_ents.Register of the server and client classes.
/// </summary>
public static class SupergateClasses
{
	const string Key = "cap.supergate.classes";

	public static GmodWorld Register( WireWorld wire )
	{
		var w = StargateClasses.Register( wire );
		if ( wire.Globals.ContainsKey( Key ) ) return w.Enter();
		wire.Globals[Key] = true;
		w.Enter();
		list.Set( "CAP.Entity", new StargateSupergate().PrintName, "stargate_supergate" );
		w.Register( "stargate_supergate", () => new StargateSupergate(), StargateSupergate.SpawnFunction );
		w.Register( "stargate_supergate#cl", () => new StargateSupergateCl() );
		return w;
	}
}
