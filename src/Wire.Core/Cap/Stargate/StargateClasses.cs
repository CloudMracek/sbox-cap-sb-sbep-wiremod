using Wire.Gmod;

namespace Wire.Cap.Stargate;

/// <summary>
/// The file level registrations every gate class relies on (stargate_base shared/init/cl_init, event_horizon, dhd_base and its variants), made once per
/// world; the gate class registrations (Sg1Classes, UniverseClasses ...) call it first.
/// </summary>
public static class StargateClasses
{
	const string Key = "cap.stargate.classes";

	public static GmodWorld Register( WireWorld wire )
	{
		var w = GmodWorld.For( wire );
		if ( wire.Globals.ContainsKey( Key ) ) return w.Enter();
		wire.Globals[Key] = true;
		w.Enter();
		// The ConVars of stargate_base that the gate code reads (stargate_group_system, stargate_candial_groups_wire).
		StarGate.CreateSGConvars();
		StargateBase.RegisterEventHorizon();
		StargateBase.RegisterLib();
		StargateBaseCl.RegisterCl();
		Wire.Cap.Horizon.EventHorizonEntity.Register( w );
		Wire.Cap.Dhd.DhdClasses.Register( wire ); // dhd_base and the dhd_* it is derived by
		return w;
	}
}
