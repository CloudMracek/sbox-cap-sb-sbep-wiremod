using Wire.Gmod;

namespace Wire.Cap;

/// <summary>
/// The CAP entity files loaded into a world, as GMod loads every lua/entities file at start: each class host makes the scripted_ents.Register of
/// its classes (with ENT:SpawnFunction where the ENT has one) when it is made, so scripted_ents.GetStored answers for every translated class
/// before the first spawn (CAP_Spawn_SENT of the spawn menu asks for it).
/// </summary>
public static class CapSentClasses
{
	public static GmodWorld Load( WireWorld w )
	{
		Stargate.GateHost.For( w );
		Rings.RingsHost.For( w );
		Ramps.RampHost.For( w );
		Transport.TransportHost.For( w );
		Shield.ShieldHost.For( w );
		Weapons.SwepHost.For( w );
		Weapons.RailgunHost.For( w );
		Weapons.OverloaderHost.For( w );
		Weapons.MalpHost.For( w );
		Ships.JumperHost.For( w );
		Asuran.AsuranHost.For( w );
		GateExtras.GateExtrasHost.For( w );
		SgcMonitor.SgcMonitorClasses.Register( w );
		return GmodWorld.For( w ).Enter();
	}
}
