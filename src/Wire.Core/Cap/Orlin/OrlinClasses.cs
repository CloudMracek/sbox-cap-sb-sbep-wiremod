using Wire.Cap.Stargate;
using Wire.Gmod;

namespace Wire.Cap.Orlin;

/// <summary>
/// The file level registrations of stargate_orlin (shared.lua, init.lua, cl_init.lua), made once per world:
/// list.Set("CAP.Entity", ...) and scripted_ents.Register of the server and client classes.
/// </summary>
public static class OrlinClasses
{
	const string Key = "cap.orlin.classes";

	public static GmodWorld Register( WireWorld wire )
	{
		var w = StargateClasses.Register( wire );
		if ( wire.Globals.ContainsKey( Key ) ) return w.Enter();
		wire.Globals[Key] = true;
		w.Enter();
		Wire.Cap.Ramps.RampClasses.Register( wire ); // ramp (lua/entities/ramp.lua) is spawned by SpawnFunction
		w.Enter();
		Wire.Cap.SgcMonitor.SgcMonitorClasses.Register( wire ); // sgc_monitor (lua/entities/sgc_monitor)
		w.Enter();
		Wire.Cap.Dakara.DakaraWave.Register( w ); // dakara_wave (lua/entities/dakara_wave.lua)
		w.Enter();
		Wire.Cap.Settings.CapSettings.Load( w ); // stargate/shared/cap_settings.lua (the server half; a client world loads its own half)
		w.Enter();
		list.Set( "CAP.Entity", new StargateOrlin().PrintName, "stargate_orlin" );
		w.Register( "stargate_orlin", () => new StargateOrlin(), StargateOrlin.SpawnFunction );
		w.Register( "stargate_orlin#cl", () => new StargateOrlinCl() );
		return w;
	}
}
