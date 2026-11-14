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
		StarGate.CreateSGConvars();
		Wire.Cap.Stargate.StargateBase.RegisterEventHorizon();
		Wire.Cap.Stargate.StargateBase.RegisterLib();
		Wire.Cap.Stargate.StargateBaseCl.RegisterCl();
		Wire.Cap.Horizon.EventHorizonEntity.Register( w );
		Wire.Cap.Dhd.DhdClasses.Register( wire ); // dhd_base and the dhd_* it is derived by (dhd_universe is registered below)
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
