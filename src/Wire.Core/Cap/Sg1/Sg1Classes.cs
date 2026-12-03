using Wire.Cap.Stargate;
using Wire.Gmod;

namespace Wire.Cap.Sg1;

/// <summary>
/// The file level registrations of stargate_sg1 (shared.lua, init.lua, cl_init.lua), made once per world:
/// list.Set("CAP.Entity", ...) and scripted_ents.Register of the server and client classes.
/// </summary>
public static class Sg1Classes
{
	const string Key = "cap.sg1.classes";

	public static GmodWorld Register( WireWorld wire )
	{
		var w = StargateClasses.Register( wire );
		if ( wire.Globals.ContainsKey( Key ) ) return w.Enter();
		wire.Globals[Key] = true;
		w.Enter();
		list.Set( "CAP.Entity", new StargateSg1().PrintName, "stargate_sg1" );
		w.Register( "stargate_sg1", () => new StargateSg1(), StargateSg1.SpawnFunction );
		w.Register( "stargate_sg1#cl", () => new StargateSg1Cl() );
		return w;
	}
}
