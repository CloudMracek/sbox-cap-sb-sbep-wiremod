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
		var w = Wire.Cap.Stargate.StargateClasses.Register( wire ); // stargate_base, event_horizon, dhd_base and the dhd_* it is derived by (dhd_universe is registered below)
		if ( wire.Globals.ContainsKey( Key ) ) return w.Enter();
		wire.Globals[Key] = true;
		w.Enter();
		StargateUniverse.RegisterEventHorizon();
		list.Set( "CAP.Entity", new StargateUniverse().PrintName, "stargate_universe" );
		list.Set( "CAP.Entity", new DhdUniverse().PrintName, "dhd_universe" );
		w.Register( "stargate_universe", () => new StargateUniverse(), StargateUniverse.SpawnFunction );
		w.Register( "stargate_universe#cl", () => new StargateUniverseCl() );
		w.Register( "dhd_universe", () => new DhdUniverse(), DhdUniverse.SpawnFunction );
		w.Register( "dhd_universe#cl", () => new DhdUniverseCl() );
		return w;
	}
}
