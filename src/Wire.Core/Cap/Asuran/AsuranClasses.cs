using Wire.Cap.Shield;
using Wire.Gmod;

namespace Wire.Cap.Asuran;

/// <summary>
/// The file level registrations of stargate_asuran, made once per world: list.Set("CAP.Entity", ...) and scripted_ents.Register.
/// The classes the entity makes (stargate_atlantis with its client class, shield, prop_physics, info_particle_system) are registered first.
/// GAP: the Lua file returns when StarGate.CheckModule("devices") is off (a server side module switch the port does not have).
/// </summary>
public static class AsuranClasses
{
	const string Key = "cap.asuran.classes";

	public static GmodWorld Register( WireWorld wire )
	{
		var w = Wire.Cap.Atlantis.AtlantisClasses.Register( wire );
		if ( wire.Globals.ContainsKey( Key ) ) return w.Enter();
		wire.Globals[Key] = true;
		ShieldHost.For( wire ); // the shield entity the satellite spawns
		w.Enter();
		list.Set( "CAP.Entity", new StargateAsuran().PrintName, "stargate_asuran" );
		w.Register( "stargate_asuran", () => new StargateAsuran(), StargateAsuran.SpawnFunction );
		return w;
	}
}
