using Wire.Gmod;

namespace Wire.Cap.Universe;

/// <summary>
/// The file level registrations of stargate_universe (shared.lua, init.lua, cl_init.lua) and dhd_universe.lua, made once per world:
/// StarGate.RegisterEventHorizon, list.Set("CAP.Entity", ...) and scripted_ents.Register of the server and client classes.
/// </summary>
public static class UniverseClasses
{
	const string Key = "cap.universe.classes";

	public static GmodWorld Register( WireWorld wire )
	{
		var w = GmodWorld.For( wire );
		if ( wire.Globals.ContainsKey( Key ) ) return w.Enter();
		wire.Globals[Key] = true;
		w.Enter();
		// The ConVars of stargate_base that the Universe code reads (stargate_group_system, stargate_candial_groups_wire).
		Gmod.Gmod.CreateConVar( "stargate_group_system", "1" );
		Gmod.Gmod.CreateConVar( "stargate_candial_groups_wire", "1" );
		StargateUniverse.RegisterEventHorizon();
		list.Set( "CAP.Entity", new StargateUniverse().PrintName, "stargate_universe" );
		list.Set( "CAP.Entity", new DhdUniverse().PrintName, "dhd_universe" );
		w.Register( "stargate_universe", () => new StargateUniverse() );
		w.Register( "stargate_universe#cl", () => new StargateUniverseCl() );
		w.Register( "dhd_universe", () => new DhdUniverse() );
		w.Register( "dhd_universe#cl", () => new DhdUniverseCl() );
		return w;
	}
}
