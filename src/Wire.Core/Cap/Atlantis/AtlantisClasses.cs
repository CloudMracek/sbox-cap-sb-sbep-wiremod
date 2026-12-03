using Wire.Cap.Stargate;
using Wire.Gmod;

namespace Wire.Cap.Atlantis;

/// <summary>
/// The file level registrations of stargate_atlantis (shared.lua, init.lua, cl_init.lua), made once per world:
/// list.Set("CAP.Entity", ...) and scripted_ents.Register of the server and client classes.
/// </summary>
public static class AtlantisClasses
{
	const string Key = "cap.atlantis.classes";

	public static GmodWorld Register( WireWorld wire )
	{
		var w = StargateClasses.Register( wire );
		if ( wire.Globals.ContainsKey( Key ) ) return w.Enter();
		wire.Globals[Key] = true;
		w.Enter();
		list.Set( "CAP.Entity", new StargateAtlantis().PrintName, "stargate_atlantis" );
		w.Register( "stargate_atlantis", () => new StargateAtlantis(), StargateAtlantis.SpawnFunction );
		w.Register( "stargate_atlantis#cl", () => new StargateAtlantisCl() );
		return w;
	}
}
