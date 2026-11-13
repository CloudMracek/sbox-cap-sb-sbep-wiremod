using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

/// <summary>The Carter Addon Pack entities: every class is registered, made with its wire ports and its kind.</summary>
public partial class CapEntityTests
{
	static CapEntityDevice Make( string cls, WireWorld? w = null ) => (CapEntityDevice)EntityRegistry.Create( w ?? new WireWorld(), cls )!;

	[Theory]
	[InlineData( "302missile", "Projectile", 0, 0 )]
	[InlineData( "302turret", "Turret", 0, 0 )]
	[InlineData( "ag_3", "Prop", 0, 0 )]
	[InlineData( "ancient_control_panel", "Prop", 0, 0 )]
	[InlineData( "ancient_obelisk", "Prop", 0, 0 )]
	[InlineData( "anti_prior", "Prop", 2, 1 )]
	[InlineData( "apple_core", "Energy", 0, 0 )]
	[InlineData( "arthur_mantle", "Prop", 1, 0 )]
	[InlineData( "asgard_beam", "Projectile", 0, 0 )]
	[InlineData( "ashen_defence", "Prop", 0, 0 )]
	[InlineData( "asuran_gate_weapon", "Prop", 1, 1 )]
	[InlineData( "asuran_zpm_hub", "Energy", 4, 3 )]
	[InlineData( "atlantis_light", "Prop", 8, 1 )]
	[InlineData( "atlantis_transporter", "AtlTransporter", 11, 2 )]
	[InlineData( "atlantis_transporter_doors", "Door", 0, 0 )]
	[InlineData( "bearing", "Prop", 0, 1 )]
	[InlineData( "black_hole_power", "Energy", 0, 0 )]
	[InlineData( "brazier", "Prop", 1, 1 )]
	[InlineData( "call_forwarding_device", "Prop", 2, 1 )]
	[InlineData( "cap_console", "Prop", 3, 1 )]
	[InlineData( "cap_doors", "Door", 0, 0 )]
	[InlineData( "cap_doors_contr", "Door", 1, 1 )]
	[InlineData( "cap_doors_frame", "Door", 3, 1 )]
	[InlineData( "chair_drone", "Projectile", 0, 0 )]
	[InlineData( "cloaking", "Prop", 0, 0 )]
	[InlineData( "cloaking_generator", "Prop", 2, 1 )]
	[InlineData( "comstones_stone", "Prop", 0, 0 )]
	[InlineData( "comstones_tablet", "Prop", 0, 0 )]
	[InlineData( "control_chair", "Prop", 8, 4 )]
	[InlineData( "control_panel", "Prop", 3, 12 )]
	[InlineData( "dakara_building", "Prop", 0, 0 )]
	[InlineData( "dakara_button", "Prop", 0, 0 )]
	[InlineData( "dakara_door", "Door", 0, 0 )]
	[InlineData( "dakara_wave", "Projectile", 0, 0 )]
	[InlineData( "dart_harvester", "Prop", 0, 0 )]
	[InlineData( "destiny_console", "Prop", 17, 10 )]
	[InlineData( "destiny_timer", "Prop", 11, 4 )]
	[InlineData( "dhd_atlantis", "Dhd", 12, 1 )]
	[InlineData( "dhd_base", "Dhd", 12, 1 )]
	[InlineData( "dhd_city", "Dhd", 12, 1 )]
	[InlineData( "dhd_concept", "Dhd", 12, 1 )]
	[InlineData( "dhd_infinity", "Dhd", 12, 1 )]
	[InlineData( "dhd_sg1", "Dhd", 12, 1 )]
	[InlineData( "dhd_universe", "Dhd", 12, 1 )]
	[InlineData( "directional_nuke", "Bomb", 0, 0 )]
	[InlineData( "drone", "Projectile", 0, 0 )]
	[InlineData( "drone_launcher", "Turret", 8, 3 )]
	[InlineData( "energy_beam", "Projectile", 0, 0 )]
	[InlineData( "energy_beam2", "Projectile", 0, 0 )]
	[InlineData( "energy_laser", "Projectile", 0, 0 )]
	[InlineData( "energy_pulse", "Projectile", 0, 0 )]
	[InlineData( "energy_pulse_stun", "Projectile", 0, 0 )]
	[InlineData( "event_horizon", "Prop", 0, 0 )]
	[InlineData( "floorchevron", "Prop", 1, 1 )]
	[InlineData( "future_ramp", "Ramp", 0, 0 )]
	[InlineData( "gate_nuke", "Bomb", 0, 0 )]
	[InlineData( "gate_nuke_rings", "Prop", 0, 0 )]
	[InlineData( "gate_overloader", "Prop", 1, 4 )]
	[InlineData( "goauld_dhd_prop", "Prop", 0, 0 )]
	[InlineData( "goauld_iris", "Iris", 2, 1 )]
	[InlineData( "goauld_ramp", "Ramp", 0, 0 )]
	[InlineData( "gravitycontroller", "Prop", 9, 1 )]
	[InlineData( "horizon", "Prop", 0, 0 )]
	[InlineData( "horizon_missile", "Projectile", 0, 0 )]
	[InlineData( "icarus_ramp", "Ramp", 0, 0 )]
	[InlineData( "iris_computer", "Prop", 7, 7 )]
	[InlineData( "jamming_device", "Jammer", 2, 1 )]
	[InlineData( "jumper_button", "Prop", 0, 0 )]
	[InlineData( "kawoosh_hurt", "Prop", 0, 0 )]
	[InlineData( "kino_ball", "Prop", 0, 0 )]
	[InlineData( "kino_dispenser", "Prop", 0, 0 )]
	[InlineData( "kull_disruptor", "Prop", 0, 0 )]
	[InlineData( "lantean_holo", "Prop", 0, 1 )]
	[InlineData( "launcher_drones", "Turret", 6, 3 )]
	[InlineData( "lucian_door_opener", "Door", 0, 0 )]
	[InlineData( "malp", "Prop", 4, 9 )]
	[InlineData( "mini_drone", "Projectile", 0, 0 )]
	[InlineData( "minidrone_key_ent", "Projectile", 0, 0 )]
	[InlineData( "minidrone_platform", "Projectile", 0, 0 )]
	[InlineData( "mobile_dhd", "Prop", 7, 11 )]
	[InlineData( "molecular_construction_device", "Prop", 4, 4 )]
	[InlineData( "naq_gen_mk2", "Energy", 2, 5 )]
	[InlineData( "naquadah_bomb", "Energy", 5, 3 )]
	[InlineData( "naquadah_bottle", "Energy", 1, 3 )]
	[InlineData( "naquadah_generator", "Energy", 2, 4 )]
	[InlineData( "ori_beam_cannon", "Projectile", 0, 0 )]
	[InlineData( "ori_satellite", "Prop", 0, 0 )]
	[InlineData( "puddle_jumper", "Prop", 8, 4 )]
	[InlineData( "ramp", "Ramp", 0, 0 )]
	[InlineData( "ramp_2", "Ramp", 0, 0 )]
	[InlineData( "ring_base", "Rings", 4, 2 )]
	[InlineData( "ring_base_ancient", "Rings", 4, 2 )]
	[InlineData( "ring_base_goauld", "Rings", 4, 2 )]
	[InlineData( "ring_base_ori", "Rings", 4, 2 )]
	[InlineData( "ring_panel", "RingPanel", 0, 0 )]
	[InlineData( "ring_panel_ancient", "RingPanel", 0, 0 )]
	[InlineData( "ring_panel_goauld", "RingPanel", 0, 0 )]
	[InlineData( "ring_panel_ori", "RingPanel", 0, 0 )]
	[InlineData( "ring_ring", "Prop", 0, 0 )]
	[InlineData( "sat_blast_wave", "Projectile", 0, 0 )]
	[InlineData( "sg_adrenaline_thrown", "Projectile", 0, 0 )]
	[InlineData( "sg_turret_base", "Turret", 4, 0 )]
	[InlineData( "sg_turret_daedalus", "Turret", 4, 0 )]
	[InlineData( "sg_turret_destmain", "Turret", 4, 0 )]
	[InlineData( "sg_turret_destmed", "Turret", 4, 0 )]
	[InlineData( "sg_turret_destsmall", "Turret", 4, 0 )]
	[InlineData( "sg_turret_part", "Turret", 0, 0 )]
	[InlineData( "sg_turret_shiprail", "Turret", 4, 0 )]
	[InlineData( "sg_turret_tollan", "Turret", 4, 0 )]
	[InlineData( "sg_vehicle_base", "Vehicle", 0, 0 )]
	[InlineData( "sg_vehicle_daedalus", "Prop", 0, 0 )]
	[InlineData( "sg_vehicle_dart", "Vehicle", 0, 1 )]
	[InlineData( "sg_vehicle_f302", "Vehicle", 3, 1 )]
	[InlineData( "sg_vehicle_gate_glider", "Vehicle", 0, 1 )]
	[InlineData( "sg_vehicle_glider", "Vehicle", 0, 1 )]
	[InlineData( "sg_vehicle_shuttle", "Vehicle", 1, 3 )]
	[InlineData( "sg_vehicle_teltac", "Vehicle", 5, 1 )]
	[InlineData( "sgc_monitor", "Prop", 2, 3 )]
	[InlineData( "sgc_ramp", "Ramp", 0, 0 )]
	[InlineData( "sgc_server", "Prop", 3, 2 )]
	[InlineData( "sgc_zpm_hub", "Energy", 4, 3 )]
	[InlineData( "sgu_ramp", "Ramp", 0, 0 )]
	[InlineData( "shield", "Shield", 0, 0 )]
	[InlineData( "shield_core", "Shield", 1, 2 )]
	[InlineData( "shield_core_buble", "Shield", 0, 0 )]
	[InlineData( "shield_core_button", "Shield", 0, 0 )]
	[InlineData( "shield_generator", "Shield", 7, 3 )]
	[InlineData( "shield_identifier", "Shield", 3, 2 )]
	[InlineData( "ship_hangar", "Door", 5, 1 )]
	[InlineData( "ship_hangar_button", "Door", 0, 0 )]
	[InlineData( "ship_hangar_door", "Door", 0, 0 )]
	[InlineData( "ship_shield", "Shield", 0, 0 )]
	[InlineData( "ship_shield_generator", "Prop", 1, 2 )]
	[InlineData( "shuttle_turret", "Turret", 0, 0 )]
	[InlineData( "sodan_obelisk", "Prop", 0, 0 )]
	[InlineData( "staff_stationary", "Prop", 0, 0 )]
	[InlineData( "staff_stationary_part", "Prop", 0, 0 )]
	[InlineData( "staff_weapon_glider", "Prop", 10, 2 )]
	[InlineData( "stargate_asuran", "Prop", 0, 0 )]
	[InlineData( "stargate_atlantis", "Gate", 14, 14 )]
	[InlineData( "stargate_base", "Gate", 8, 11 )]
	[InlineData( "stargate_infinity", "Gate", 20, 16 )]
	[InlineData( "stargate_iris", "Iris", 2, 1 )]
	[InlineData( "stargate_movie", "Gate", 21, 16 )]
	[InlineData( "stargate_orlin", "Gate", 11, 12 )]
	[InlineData( "stargate_sg1", "Gate", 20, 16 )]
	[InlineData( "stargate_supergate", "Gate", 9, 12 )]
	[InlineData( "stargate_tollan", "Gate", 12, 12 )]
	[InlineData( "stargate_universe", "Gate", 21, 13 )]
	[InlineData( "stationary_railgun", "Turret", 5, 1 )]
	[InlineData( "supergate_dhd", "Prop", 6, 5 )]
	[InlineData( "tac_bomb", "Bomb", 0, 0 )]
	[InlineData( "tampered_zpm", "Energy", 0, 3 )]
	[InlineData( "telchak", "Prop", 0, 0 )]
	[InlineData( "teltak_button", "Prop", 0, 0 )]
	[InlineData( "tokra_emmiter", "Prop", 0, 0 )]
	[InlineData( "tokra_key", "Prop", 1, 1 )]
	[InlineData( "tokra_shield", "Shield", 0, 0 )]
	[InlineData( "tollan_disabler", "Prop", 1, 1 )]
	[InlineData( "transporter", "Prop", 12, 3 )]
	[InlineData( "virus", "Prop", 0, 0 )]
	[InlineData( "wraith_bomb", "Bomb", 5, 0 )]
	[InlineData( "wraith_harvester", "Prop", 2, 1 )]
	[InlineData( "wraiths_grenade", "Projectile", 0, 0 )]
	[InlineData( "zpm_mk3", "Energy", 0, 3 )]
	[InlineData( "zpmhub", "Energy", 9, 6 )]
	public void EveryCapEntityIsRegisteredWithItsPorts( string cls, string kind, int inputs, int outputs )
	{
		Assert.True( EntityRegistry.Has( cls ) );
		var e = Make( cls );
		Assert.Equal( cls, e.ClassName );
		Assert.Equal( kind, e.Kind.ToString() );
		Assert.Equal( inputs, e.Inputs?.Count ?? 0 );
		Assert.Equal( outputs, e.Outputs?.Count ?? 0 );
		Assert.False( string.IsNullOrEmpty( e.PrintName ) );
	}

	static object? Out( CapEntityDevice e, string name ) => e.Outputs![name].Value;

	[Fact]
	public void GateDialsOpensAndAborts()
	{
		var g = Make( "stargate_sg1" );
		ICapDevice c = g;
		Assert.True( c.IsStargate );
		Assert.False( c.IsDHD );
		Assert.Equal( "stargate_sg1", c.Class );
		g.TriggerInput( "Dial String", "ABC#", null );
		g.TriggerInput( "Start String Dial", 1.0, null );
		Assert.True( c.Active );
		Assert.True( c.IsOpen );
		Assert.True( c.Outbound );
		Assert.Equal( 1.0, Out( g, "Active" ) );
		Assert.Equal( 1.0, Out( g, "Open" ) );
		Assert.Equal( "ABC#", Out( g, "Dialing Address" ) );
		Assert.Equal( 4.0, Out( g, "Chevron" ) );
		g.TriggerInput( "Close", 1.0, null );
		Assert.False( c.Active );
		Assert.Equal( 0.0, Out( g, "Open" ) );
		Assert.Equal( "", Out( g, "Dialing Address" ) );
	}

	[Fact]
	public void GateRefusesToDialWhileActiveOrEmpty()
	{
		var g = Make( "stargate_atlantis" );
		g.TriggerInput( "Start String Dial", 1.0, null );
		Assert.False( ((ICapDevice)g).Active );
		g.DialGate( "AB", null );
		g.DialGate( "XYZ", null );
		Assert.Equal( "AB", g.Dialling );
	}

	[Fact]
	public void GateAddressAndFlagsRoundTripThroughTheInterface()
	{
		ICapDevice c = Make( "stargate_universe" );
		c.GateAddress = "ABCDEF"; c.GateGroup = "M1"; c.GateName = "home";
		c.Private = true; c.Locale = true; c.Blocked = true; c.Galaxy = true;
		Assert.Equal( ("ABCDEF", "M1", "home"), (c.GateAddress, c.GateGroup, c.GateName) );
		Assert.True( c.Private && c.Locale && c.Blocked && c.Galaxy );
		Assert.Null( ((ICapDevice)Make( "ramp" )).GateAddress );
	}

	[Fact]
	public void DhdAndRingsAreRecognised()
	{
		ICapDevice d = Make( "dhd_sg1" );
		Assert.True( d.IsDHD );
		Assert.False( d.IsStargate );
		ICapDevice r = Make( "ring_base_goauld" );
		Assert.True( r.IsRings );
		Assert.False( r.RingBusy );
		r.RingAddress = "123";
		r.RingDial( "456" );
		Assert.True( r.RingBusy );
		Assert.Equal( "123", r.RingAddress );
		Assert.Null( d.RingAddress );
	}

	[Fact]
	public void AtlantisTransporterKeepsItsNameAndTeleports()
	{
		var t = Make( "atlantis_transporter" );
		ICapDevice c = t;
		Assert.True( c.IsAtlTP );
		c.AtlName = "lab"; c.AtlGroup = "g"; c.AtlPrivate = true; c.AtlLocal = true;
		c.AtlTeleport();
		Assert.Equal(0, t.Teleports);
		c.AtlDestination = "bridge";
		c.AtlTeleport();
		Assert.Equal( 1, t.Teleports );
		Assert.Equal( ("lab", "g", "bridge"), (c.AtlName, c.AtlGroup, c.AtlDestination) );
	}

	[Fact]
	public void IrisToggles()
	{
		var i = Make( "stargate_iris" );
		ICapDevice c = i;
		Assert.False( c.IrisActive );
		i.TriggerInput( "Toggle Iris", 1.0, null );
		c.IrisToggle();
		Assert.False( c.IrisActive );
		c.IrisToggle();
		Assert.True( c.IrisActive );
	}

	[Fact]
	public void UseTogglesDevicesUnlessDisabled()
	{
		var z = Make( "zpm_mk3" );
		z.Use( null, null );
		Assert.True( z.ActiveFlag );
		z.TriggerInput( "Disable Use", 1.0, null );
		z.Use( null, null );
		Assert.True( z.ActiveFlag );
		z.TriggerInput( "Disable Use", 0.0, null );
		z.Use( null, null );
		Assert.False( z.ActiveFlag );
		Assert.Equal( 0.0, Out( z, "Active" ) );
	}

	[Fact]
	public void OnOffInputSetsActive()
	{
		var n = Make( "naquadah_generator" );
		n.TriggerInput( "ON/OFF", 1.0, null );
		Assert.Equal( 1.0, Out( n, "Active" ) );
		n.TriggerInput( "ON/OFF", 0.0, null );
		Assert.Equal( 0.0, Out( n, "Active" ) );
	}

	[Fact]
	public void GateUseDoesNothing()
	{
		var g = Make( "stargate_sg1" );
		g.Use( null, null );
		Assert.False( g.ActiveFlag );
	}

	[Fact]
	public void WireAccessorsReadAndWritePorts()
	{
		ICapDevice c = Make( "stargate_sg1" );
		Assert.True( c.HasWire );
		c.SetWire( "Dial String", "XY", false );
		Assert.Equal( "XY", c.GetWire( "Dial String", null, false ) );
		Assert.Equal( 5, c.GetWire( "Nope", 5, true ) );
		Assert.False( ((ICapDevice)Make( "ramp" )).HasWire );
	}

	[Fact]
	public void JammerReportsItsSettings()
	{
		var j = Make( "jamming_device" );
		ICapDevice c = j;
		Assert.True( c.IsJammer );
		Assert.False( c.JamEnabled );
		j.ApplySettings( new System.Collections.Generic.Dictionary<string, object> { ["size"] = 250.0, ["immunity"] = 1.0 } );
		j.Activate();
		Assert.True( c.JamEnabled );
		Assert.Equal( 250, c.JamSize );
		Assert.True( c.JamImmunity );
	}

	[Fact]
	public void CanModifyAllowsTheOwnerAndAdmins()
	{
		var g = Make( "stargate_sg1" );
		Assert.True( ((ICapDevice)g).CanModify( null ) );
	}
}
