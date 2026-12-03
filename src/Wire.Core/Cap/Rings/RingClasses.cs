using Wire.Gmod;

namespace Wire.Cap.Rings;

/// <summary>
/// The file level registrations of the ring Lua files (scripted_ents.Register of each ENT, ring_base's concommand "setringname" and duplicator
/// modifier, ring_panel's concommand "doringsdial"), made once per world.
/// </summary>
public static class RingClasses
{
	const string Key = "cap.rings.classes";

	public static GmodWorld Register( WireWorld wire )
	{
		var w = GmodWorld.For( wire );
		if ( wire.Globals.ContainsKey( Key ) ) return w.Enter();
		wire.Globals[Key] = true;
		w.Enter();
		RingBase.Load( w );
		RingPanel.Load( w );
		w.Register( "ring_base_ancient", () => new RingBaseAncient(), RingBaseAncient.SpawnFunction );
		w.Register( "ring_base_goauld", () => new RingBaseGoauld(), RingBaseGoauld.SpawnFunction );
		w.Register( "ring_base_ori", () => new RingBaseOri(), RingBaseOri.SpawnFunction );
		w.Register( "ring_ring", () => new RingRing() );
		w.Register( "energy_laser", () => new EnergyLaser() );
		w.Register( "ring_panel_ancient", () => new RingPanelAncient(), RingPanelAncient.SpawnFunction );
		w.Register( "ring_panel_goauld", () => new RingPanelGoauld(), RingPanelGoauld.SpawnFunction );
		w.Register( "ring_panel_ori", () => new RingPanelOri(), RingPanelOri.SpawnFunction );
		return w;
	}
}
