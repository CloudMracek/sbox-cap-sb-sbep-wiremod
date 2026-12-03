using Wire.Cap.Stargate;
using Wire.Gmod;

namespace Wire.Cap.Infinity;

/// <summary>
/// The file level registrations of stargate_infinity (shared.lua, init.lua, cl_init.lua), made once per world:
/// list.Set("CAP.Entity", ...) and scripted_ents.Register of the server and client classes.
/// </summary>
public static class InfinityClasses
{
	const string Key = "cap.infinity.classes";

	public static GmodWorld Register( WireWorld wire )
	{
		var w = StargateClasses.Register( wire );
		if ( wire.Globals.ContainsKey( Key ) ) return w.Enter();
		wire.Globals[Key] = true;
		w.Enter();
		StargateInfinity.RegisterEventHorizon();
		list.Set( "CAP.Entity", new StargateInfinity().PrintName, "stargate_infinity" );
		w.Register( "stargate_infinity", () => new StargateInfinity(), StargateInfinity.SpawnFunction );
		w.Register( "stargate_infinity#cl", () => new StargateInfinityCl() );
		return w;
	}
}
