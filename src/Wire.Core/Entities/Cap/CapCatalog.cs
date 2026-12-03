using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>One spawnable CAP entity class for the CAP tab of the spawn menu: its class, print name, kind and Source model.</summary>
public sealed record CapEntry( string Class, string PrintName, CapKind Kind, string Model );

/// <summary>The CAP entity classes with the model the Lua sets in Initialize (the generated specs only carry ENT.Model, the gates and DHDs set it in code).</summary>
public static class CapCatalog
{
	/// <summary>SetModel(self.Models.Base) and the like, read from lua/entities/*.</summary>
	static readonly Dictionary<string, string> InitModels = new( StringComparer.Ordinal )
	{
		// the wire entities whose Initialize sets a model of its own (wire_sensor / wire_radio: local MODEL, wire_fx_emitter: SetModel in Initialize)
		["gmod_wire_sensor"] = "models/props_lab/huladoll.mdl",
		["gmod_wire_radio"] = "models/props_lab/binderblue.mdl",
		["gmod_wire_fx_emitter"] = "models/props_lab/tpplug.mdl",
		["bearing"] = "models/iziraider/gatebearing/bearing.mdl",
		["control_chair"] = "models/MarkJaw/drone_chair/chair_base.mdl",
		["dhd_atlantis"] = "models/MarkJaw/dhd_new/dhd_base.mdl",
		["dhd_base"] = "models/MarkJaw/dhd_new/dhd_base.mdl",
		["dhd_city"] = "models/ZsDaniel/atlantis_console/dhd.mdl",
		["dhd_concept"] = "models/MarkJaw/dhd/dhd_base.mdl",
		["dhd_infinity"] = "models/MarkJaw/dhd_new/dhd_base.mdl",
		["dhd_sg1"] = "models/MarkJaw/dhd_new/dhd_base.mdl",
		["dhd_universe"] = "models/MarkJaw/dhd_new/dhd_base.mdl",
		["goauld_iris"] = "models/madman07/shields/goauld_iris.mdl",
		["ring_base"] = "models/boba_fett/rings/ring_platform.mdl",
		["ring_base_ancient"] = "models/Madman07/ancient_rings/cover.mdl",
		["ring_base_goauld"] = "models/Madman07/ancient_rings/ring.mdl",
		["ring_base_ori"] = "models/Boba_Fett/rings/ori_base.mdl",
		["ring_panel"] = "models/madman07/ring_panel/goauld_panel.mdl",
		["sg_turret_destmain"] = "models/Madman07/main_weapon/main_stand.mdl",
		["sg_turret_destmed"] = "models/Madman07/middle_cannon/middle_stand.mdl",
		["sg_turret_destsmall"] = "models/Madman07/small_cannon/small_stand.mdl",
		["sg_turret_shiprail"] = "models/Madman07/ship_rail/ship_stand.mdl",
		["sg_turret_tollan"] = "models/Iziraider/ioncannon/ioncannon_stand.mdl",
		["sg_vehicle_gate_glider"] = "models/Iziraider/gateglider/gateglider.mdl",
		["sg_vehicle_glider"] = "models/Iziraider/Deathglider/deathglider.mdl",
		["shield"] = "models/madman07/shields/sphere.mdl",
		["shield_generator"] = "models/madman07/shields/sphere.mdl",
		["stargate_atlantis"] = "models/Madman07/Stargate/base_atlantis.mdl",
		["stargate_infinity"] = "models/Madman07/Stargate/base.mdl",
		["stargate_iris"] = "models/zup/stargate/iris.mdl",
		["stargate_movie"] = "models/Madman07/Stargate/base_movie.mdl",
		["stargate_sg1"] = "models/Madman07/Stargate/base.mdl",
		["stargate_tollan"] = "models/AlexALX/Stargate_Cebt/sgtbase.mdl",
		["stargate_universe"] = "models/The_Sniper_9/Universe/Stargate/universegate.mdl",
	};

	static List<CapEntry>? entries;

	/// <summary>Every CAP class the Q menu spawns (no projectiles, no abstract base classes).</summary>
	public static IReadOnlyList<CapEntry> Entries => entries ??= Build();

	static readonly HashSet<string> NotSpawnable = new( StringComparer.Ordinal )
	{
		"stargate_base", "dhd_base", "ring_ring", "sg_turret_base", "sg_turret_part", "sg_vehicle_base", "staff_stationary_part", "kawoosh_hurt", "shield_core_buble", "energy_pulse", "energy_pulse_stun", "energy_beam", "energy_beam2", "energy_laser", "event_horizon", "drone", "mini_drone", "302missile",
	};

	/// <summary>The model of any registered class, also the ones the spawn menu does not list (projectiles, the NotSpawnable bases): the spec's ENT.Model, else the one Initialize sets.</summary>
	public static string ModelOf( string cls )
	{
		var e = Entries.FirstOrDefault( x => x.Class == cls );
		if ( e != null ) return e.Model;
		if ( !EntityRegistry.Has( cls ) ) return "";
		var dev = EntityRegistry.Create( new WireWorld(), cls );
		if ( dev is not CapEntityDevice d ) return InitModels.GetValueOrDefault( cls, "" ); // the probe of another device is dropped with its world: its Remove is the ENT:Remove of the Lua (base_sb_star: a Lua error)
		var model = d.Model.Length > 0 ? d.Model : InitModels.GetValueOrDefault( cls, "" );
		d.Remove();
		return model;
	}

	static List<CapEntry> Build()
	{
		var list = new List<CapEntry>();
		foreach ( var cls in EntityRegistry.Names )
		{
			if ( NotSpawnable.Contains( cls ) ) continue;
			if ( EntityRegistry.Create( new WireWorld(), cls ) is not CapEntityDevice d || d.Kind == CapKind.Projectile ) continue;
			var model = d.Model.Length > 0 ? d.Model : InitModels.GetValueOrDefault( cls, "" );
			list.Add( new CapEntry( cls, d.PrintName, d.Kind, model ) );
			d.Remove();
		}
		return list.OrderBy( e => e.PrintName, StringComparer.OrdinalIgnoreCase ).ToList();
	}
}
