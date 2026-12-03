using Wire.Gmod;

namespace Wire.Cap.Dhd;

/// <summary>
/// The file level registrations of dhd_base (init.lua concommands, cl_init.lua font and hooks) and of the dhd_* variants (list.Set("CAP.Entity", ...)
/// and scripted_ents.Register of the server and client classes), made once per world.
/// </summary>
public static class DhdClasses
{
	const string Key = "cap.dhd.classes";

	public static GmodWorld Register( WireWorld wire )
	{
		var w = GmodWorld.For( wire );
		if ( wire.Globals.ContainsKey( Key ) ) return w.Enter();
		wire.Globals[Key] = true;
		w.Enter();
		StarGate.CreateSGConvars();
		DhdBase.RegisterConCommands();
		DhdBaseCl.RegisterCl();
		list.Set( "CAP.Entity", new DhdSg1().PrintName, "dhd_sg1" );
		list.Set( "CAP.Entity", new DhdAtlantis().PrintName, "dhd_atlantis" );
		list.Set( "CAP.Entity", new DhdCity().PrintName, "dhd_city" );
		list.Set( "CAP.Entity", new DhdConcept().PrintName, "dhd_concept" );
		list.Set( "CAP.Entity", new DhdInfinity().PrintName, "dhd_infinity" );
		w.Register( "dhd_sg1", () => new DhdSg1(), DhdSg1.SpawnFunction );
		w.Register( "dhd_sg1#cl", () => new DhdSg1Cl() );
		w.Register( "dhd_atlantis", () => new DhdAtlantis(), DhdAtlantis.SpawnFunction );
		w.Register( "dhd_atlantis#cl", () => new DhdAtlantisCl() );
		w.Register( "dhd_city", () => new DhdCity(), DhdCity.SpawnFunction );
		w.Register( "dhd_city#cl", () => new DhdCityCl() );
		w.Register( "dhd_concept", () => new DhdConcept(), DhdConcept.SpawnFunction );
		w.Register( "dhd_concept#cl", () => new DhdConceptCl() );
		w.Register( "dhd_infinity", () => new DhdInfinity(), DhdInfinity.SpawnFunction );
		w.Register( "dhd_infinity#cl", () => new DhdInfinityCl() );
		return w;
	}
}
