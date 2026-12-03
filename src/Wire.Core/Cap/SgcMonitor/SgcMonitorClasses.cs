using Wire.Gmod;

namespace Wire.Cap.SgcMonitor;

/// <summary>
/// The file level registration of lua/entities/sgc_monitor (init.lua, cl_init.lua), made once per world. GAP: the
/// StarGate.CheckModule("extra") guard of the Lua files is the module switch of the host, not checked here.
/// </summary>
public static class SgcMonitorClasses
{
	const string Key = "cap.sgcmonitor.classes";

	public static GmodWorld Register( WireWorld wire )
	{
		var w = GmodWorld.For( wire );
		if ( wire.Globals.ContainsKey( Key ) ) return w.Enter();
		wire.Globals[Key] = true;
		w.Enter();
		w.Register( "sgc_monitor", () => new SgcMonitor(), SgcMonitor.SpawnFunction );
		w.Register( "sgc_monitor#cl", () => new SgcMonitorCl() );
		w.Register( "sgc_server", () => new SgcServer(), SgcServer.SpawnFunction ); // lua/entities/sgc_server.lua
		w.Register( "sgc_server#cl", () => new SgcServerCl() );
		SgcServer.Register( w );
		return w;
	}
}
