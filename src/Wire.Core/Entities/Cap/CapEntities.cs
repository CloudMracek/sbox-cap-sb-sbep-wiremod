using Wire;
using Wire.Cap.Stargate;

namespace Wire.Entities;

// Generated from the CAP entity sources: class name, print name, model, base class and the wire ports of Initialize.

public sealed class Cap302missile : CapEntityDevice
{
	static readonly CapSpec S = new( "Missile", CapKind.Projectile, "drone", "models/Madman07/F302/missile.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "302missile";
	public Cap302missile( WireWorld w ) : base( w ) { }
}

public sealed class Cap302turret : CapEntityDevice
{
	static readonly CapSpec S = new( "302 Turret", CapKind.Turret, "base_anim", "models/sandeno/naquadah_bottle.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "302turret";
	public Cap302turret( WireWorld w ) : base( w ) { }
}

public sealed class CapAg3 : CapEntityDevice
{
	static readonly CapSpec S = new( "AG-3 Satelitte", CapKind.Prop, "base_anim", "models/Madman07/ag_3/ag_3.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "ag_3";
	public CapAg3( WireWorld w ) : base( w ) { }
}

public sealed class CapAncientControlPanel : CapEntityDevice
{
	static readonly CapSpec S = new( "Ancient Control Panel", CapKind.Prop, "base_anim", "models/Iziraider/dakara/console.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "ancient_control_panel";
	public CapAncientControlPanel( WireWorld w ) : base( w ) { }
}

public sealed class CapAncientObelisk : CapEntityDevice
{
	static readonly CapSpec S = new( "Ancient Obelisk", CapKind.Prop, "base_anim", "models/ZsDaniel/ancient-obelisk/obelisk.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "ancient_obelisk";
	public CapAncientObelisk( WireWorld w ) : base( w ) { }
}

public sealed class CapAntiPrior : CapEntityDevice
{
	static readonly CapSpec S = new( "Anti Prior Device", CapKind.Prop, "base_anim", "models/Madman07/anti_priest/anti_priest.mdl", new[] { "Activate", "Immunity Mode" }, new[] { "Activated" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "anti_prior";
	public CapAntiPrior( WireWorld w ) : base( w ) { }
}

public sealed class CapAppleCore : CapEntityDevice
{
	static readonly CapSpec S = new( "Apple Core", CapKind.Energy, "base_anim", "models/Assassin21/apple_core/core.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "apple_core";
	public CapAppleCore( WireWorld w ) : base( w ) { }
}

public sealed class CapArthurMantle : CapEntityDevice
{
	static readonly CapSpec S = new( "Arthurs Mantle", CapKind.Prop, "base_anim", "models/MarkJaw/merlin_device.mdl", new[] { "Secret Code [STRING]" }, System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "arthur_mantle";
	public CapArthurMantle( WireWorld w ) : base( w ) { }
}

public sealed class CapAsgardBeam : CapEntityDevice
{
	static readonly CapSpec S = new( "Asgard Beam Weapon", CapKind.Projectile, "base_anim", "models/Madman07/asgard_turret/asgard_turret.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "asgard_beam";
	public CapAsgardBeam( WireWorld w ) : base( w ) { }
}

public sealed class CapAshenDefence : CapEntityDevice
{
	static readonly CapSpec S = new( "Ashen Defence System", CapKind.Prop, "base_anim", "models/Madman07/ashen_defence/ashen_defence.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "ashen_defence";
	public CapAshenDefence( WireWorld w ) : base( w ) { }
}

public sealed class CapAsuranGateWeapon : CapEntityDevice
{
	static readonly CapSpec S = new( "Gate Weapon", CapKind.Prop, "base_anim", "models/Iziraider/gateweapon/gateweapon.mdl", new[] { "Fire" }, new[] { "Active" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "asuran_gate_weapon";
	public CapAsuranGateWeapon( WireWorld w ) : base( w ) { }
}

public sealed class CapAsuranZpmHub : CapEntityDevice
{
	static readonly CapSpec S = new( "Asuran ZPM Hub Mk2", CapKind.Energy, "base_anim", "models/pg_props/pg_stargate/pg_asuran_hub.mdl", new[] { "Deactivate ZPM", "Eject ZPM", "Disable Use", "Disable Sound" }, new[] { "Active", "ZPM Hub %", "ZPM Hub Energy" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "asuran_zpm_hub";
	public CapAsuranZpmHub( WireWorld w ) : base( w ) { }
}

public sealed class CapAtlantisLight : CapEntityDevice
{
	static readonly CapSpec S = new( "Atlantis Light", CapKind.Prop, "base_anim", "", new[] { "On", "Disable Use", "Brightness", "Size", "RGB [VECTOR]", "R", "G", "B" }, new[] { "Active" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "atlantis_light";
	public CapAtlantisLight( WireWorld w ) : base( w ) { }
}

public sealed class CapAtlantisTransporter : CapEntityDevice
{
	static readonly CapSpec S = new( "atlantis_transporter", CapKind.AtlTransporter, "base_anim", "models/Tiny/ATL_Transporter/atl_transporter.mdl", new[] { "Teleport", "Destination [STRING]", "Group [STRING]", "Toggle Doors", "Lock Doors", "Lock Console", "Should be closed", "Disable auto-open", "Disable auto-close", "Disable Dial Menu", "Disable Edit Menu" }, new[] { "Active", "Doors Opened" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "atlantis_transporter";
	public CapAtlantisTransporter( WireWorld w ) : base( w ) { }
}

public sealed class CapAtlantisTransporterDoors : CapEntityDevice
{
	static readonly CapSpec S = new( "Atlantis Transporter Doors", CapKind.Door, "base_anim", "models/Madman07/doors/atl_door2_part.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "atlantis_transporter_doors";
	public CapAtlantisTransporterDoors( WireWorld w ) : base( w ) { }
}

public sealed class CapBearing : CapEntityDevice
{
	static readonly CapSpec S = new( "Gate bearing", CapKind.Prop, "base_anim", "", System.Array.Empty<string>(), new[] { "Activated" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "bearing";
	public CapBearing( WireWorld w ) : base( w ) { }
}

public sealed class CapBlackHolePower : CapEntityDevice
{
	static readonly CapSpec S = new( "Black Hole", CapKind.Energy, "base_gmodentity", "models/zup/shields/200_shield.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "black_hole_power";
	public CapBlackHolePower( WireWorld w ) : base( w ) { }
}

public sealed class CapBrazier : CapEntityDevice
{
	static readonly CapSpec S = new( "Braziers", CapKind.Prop, "base_anim", "", new[] { "Disable Fire" }, new[] { "Fire ON" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "brazier";
	public CapBrazier( WireWorld w ) : base( w ) { }
}

public sealed class CapCallForwardingDevice : CapEntityDevice
{
	static readonly CapSpec S = new( "CFD", CapKind.Prop, "base_gmodentity", "models/Assassin21/dial_device/dial_device.mdl", new[] { "Activate", "Unlock Code [STRING]" }, new[] { "Active" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "call_forwarding_device";
	public CapCallForwardingDevice( WireWorld w ) : base( w ) { }
}

public sealed class CapCapConsole : CapEntityDevice
{
	static readonly CapSpec S = new( "Cap Console", CapKind.Prop, "base_anim", "", new[] { "Disable Auto-mode", "Pressed", "Disable Use" }, new[] { "Active" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "cap_console";
	public CapCapConsole( WireWorld w ) : base( w ) { }
}

public sealed class CapCapDoors : CapEntityDevice
{
	static readonly CapSpec S = new( "Cap Doors", CapKind.Door, "base_anim", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "cap_doors";
	public CapCapDoors( WireWorld w ) : base( w ) { }
}

public sealed class CapCapDoorsContr : CapEntityDevice
{
	static readonly CapSpec S = new( "Door Controller", CapKind.Door, "base_anim", "", new[] { "Press" }, new[] { "Pressed" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "cap_doors_contr";
	public CapCapDoorsContr( WireWorld w ) : base( w ) { }
}

public sealed class CapCapDoorsFrame : CapEntityDevice
{
	static readonly CapSpec S = new( "Doors", CapKind.Door, "base_anim", "", new[] { "Toggle", "Lockdown", "Disable Buttons Mode" }, new[] { "Opened" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "cap_doors_frame";
	public CapCapDoorsFrame( WireWorld w ) : base( w ) { }
}

public sealed class CapChairDrone : CapEntityDevice
{
	static readonly CapSpec S = new( "Flyable Drone", CapKind.Projectile, "base_anim", "models/Zup/Drone/drone.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "chair_drone";
	public CapChairDrone( WireWorld w ) : base( w ) { }
}

public sealed class CapCloaking : CapEntityDevice
{
	static readonly CapSpec S = new( "Cloaking", CapKind.Prop, "base_anim", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "cloaking";
	public CapCloaking( WireWorld w ) : base( w ) { }
}

public sealed class CapCloakingGenerator : CapEntityDevice
{
	static readonly CapSpec S = new( "Cloaking Generator", CapKind.Prop, "base_gmodentity", "", new[] { "Activate", "Disable Use" }, new[] { "Active" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "cloaking_generator";
	public CapCloakingGenerator( WireWorld w ) : base( w ) { }
}

public sealed class CapComstonesStone : CapEntityDevice
{
	static readonly CapSpec S = new( "Stone", CapKind.Prop, "base_anim", "models/Madman07/com_device/stone.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "comstones_stone";
	public CapComstonesStone( WireWorld w ) : base( w ) { }
}

public sealed class CapComstonesTablet : CapEntityDevice
{
	static readonly CapSpec S = new( "Stone Tablet", CapKind.Prop, "base_anim", "models/Madman07/com_device/device.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "comstones_tablet";
	public CapComstonesTablet( WireWorld w ) : base( w ) { }
}

public sealed class CapControlChair : CapEntityDevice
{
	static readonly CapSpec S = new( "Control Chair", CapKind.Prop, "base_anim", "", new[] { "X", "Y", "Z", "Start X", "Start Y", "Start Z", "Entity [ENTITY]", "Vector [VECTOR]" }, new[] { "X", "Y", "Z", "Vector [VECTOR]" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "control_chair";
	public CapControlChair( WireWorld w ) : base( w ) { }
}

public sealed class CapControlPanel : CapEntityDevice
{
	static readonly CapSpec S = new( "Control Panel", CapKind.Prop, "base_anim", "", new[] { "Press Button", "Valid", "NoDraw" }, new[] { "1", "2", "3", "4", "5", "0", "Button Pressed", "Panel Pressed", "6", "7", "8", "9" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "control_panel";
	public CapControlPanel( WireWorld w ) : base( w ) { }
}

public sealed class CapDakaraBuilding : CapEntityDevice
{
	static readonly CapSpec S = new( "Dakara Weapon", CapKind.Prop, "base_anim", "models/Iziraider/dakara/dakara.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "dakara_building";
	public CapDakaraBuilding( WireWorld w ) : base( w ) { }
}

public sealed class CapDakaraButton : CapEntityDevice
{
	static readonly CapSpec S = new( "Dakara Buttons", CapKind.Prop, "base_anim", "models/beer/wiremod/numpad.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "dakara_button";
	public CapDakaraButton( WireWorld w ) : base( w ) { }
}

public sealed class CapDakaraDoor : CapEntityDevice
{
	static readonly CapSpec S = new( "Dakara Doors", CapKind.Door, "base_anim", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "dakara_door";
	public CapDakaraDoor( WireWorld w ) : base( w ) { }
}

public sealed class CapDakaraWave : CapEntityDevice
{
	static readonly CapSpec S = new( "Dakara Energy Wave", CapKind.Projectile, "base_anim", "models/zup/shields/1024_shield.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "dakara_wave";
	public CapDakaraWave( WireWorld w ) : base( w ) { }
}

public sealed class CapDartHarvester : CapEntityDevice
{
	static readonly CapSpec S = new( "Wraith Harvester", CapKind.Prop, "base_gmodentity", "models/props_c17/pottery03a.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "dart_harvester";
	public CapDartHarvester( WireWorld w ) : base( w ) { }
}

public sealed class CapDestinyConsole : CapEntityDevice
{
	static readonly CapSpec S = new( "Destiny Console", CapKind.Prop, "base_anim", "models/Iziraider/destiny_dhd/body.mdl", new[] { "Alarm [NORMAL]", "A [NORMAL]", "B [NORMAL]", "C [NORMAL]", "D [NORMAL]", "E [NORMAL]", "F [NORMAL]", "G [NORMAL]", "H [NORMAL]", "Name A [STRING]", "Name B [STRING]", "Name C [STRING]", "Name D [STRING]", "Name E [STRING]", "Name F [STRING]", "Name G [STRING]", "Name H [STRING]" }, new[] { "1", "2", "3", "4", "5", "6", "7", "8", "A", "B" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "destiny_console";
	public CapDestinyConsole( WireWorld w ) : base( w ) { }
}

public sealed class CapDestinyTimer : CapEntityDevice
{
	static readonly CapSpec S = new( "Destiny Timer", CapKind.Prop, "base_anim", "models/Iziraider/destinytimer/timer.mdl", new[] { "Count", "Pause", "Reset", "Minutes", "Seconds", "Normal Font", "Auto Start", "Auto Reset", "Auto Close", "Count Up", "Disable Use" }, new[] { "End", "Close Stargate", "Minutes", "Seconds" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "destiny_timer";
	public CapDestinyTimer( WireWorld w ) : base( w ) { }
}

public sealed class CapDhdAtlantis : CapEntityDevice
{
	static readonly CapSpec S = new( "DHD (Atlantis)", CapKind.Dhd, "dhd_base", "", new[] { "Press Button", "Disable Menu", "Hide Letters", "Disable Ring Rotation", "Wire Disable DHD Sound", "Buttons Mode", "Lock Buttons", "Lock Main Button", "Lock to Gate [ENTITY]", "Disable DHD", "Slow Mode", "Disable Iris Toggle" }, new[] { "Pressed Buttons [STRING]" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "dhd_atlantis";
	public CapDhdAtlantis( WireWorld w ) : base( w ) { }
}

public sealed class CapDhdBase : CapEntityDevice
{
	static readonly CapSpec S = new( "DHD_base", CapKind.Dhd, "base_anim", "", new[] { "Press Button", "Disable Menu", "Hide Letters", "Disable Ring Rotation", "Wire Disable DHD Sound", "Buttons Mode", "Lock Buttons", "Lock Main Button", "Lock to Gate [ENTITY]", "Disable DHD", "Slow Mode", "Disable Iris Toggle" }, new[] { "Pressed Buttons [STRING]" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "dhd_base";
	public CapDhdBase( WireWorld w ) : base( w ) { }
}

public sealed class CapDhdCity : CapEntityDevice
{
	static readonly CapSpec S = new( "DHD (City)", CapKind.Dhd, "dhd_base", "", new[] { "Press Button", "Disable Menu", "Hide Letters", "Disable Ring Rotation", "Wire Disable DHD Sound", "Buttons Mode", "Lock Buttons", "Lock Main Button", "Lock to Gate [ENTITY]", "Disable DHD", "Slow Mode", "Disable Iris Toggle" }, new[] { "Pressed Buttons [STRING]" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "dhd_city";
	public CapDhdCity( WireWorld w ) : base( w ) { }
}

public sealed class CapDhdConcept : CapEntityDevice
{
	static readonly CapSpec S = new( "DHD (Concept)", CapKind.Dhd, "dhd_base", "", new[] { "Press Button", "Disable Menu", "Hide Letters", "Disable Ring Rotation", "Wire Disable DHD Sound", "Buttons Mode", "Lock Buttons", "Lock Main Button", "Lock to Gate [ENTITY]", "Disable DHD", "Slow Mode", "Disable Iris Toggle" }, new[] { "Pressed Buttons [STRING]" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "dhd_concept";
	public CapDhdConcept( WireWorld w ) : base( w ) { }
}

public sealed class CapDhdInfinity : CapEntityDevice
{
	static readonly CapSpec S = new( "DHD (Infinity)", CapKind.Dhd, "dhd_base", "", new[] { "Press Button", "Disable Menu", "Hide Letters", "Disable Ring Rotation", "Wire Disable DHD Sound", "Buttons Mode", "Lock Buttons", "Lock Main Button", "Lock to Gate [ENTITY]", "Disable DHD", "Slow Mode", "Disable Iris Toggle" }, new[] { "Pressed Buttons [STRING]" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "dhd_infinity";
	public CapDhdInfinity( WireWorld w ) : base( w ) { }
}

public sealed class CapDhdSg1 : CapEntityDevice
{
	static readonly CapSpec S = new( "DHD (SG1)", CapKind.Dhd, "dhd_base", "", new[] { "Press Button", "Disable Menu", "Hide Letters", "Disable Ring Rotation", "Wire Disable DHD Sound", "Buttons Mode", "Lock Buttons", "Lock Main Button", "Lock to Gate [ENTITY]", "Disable DHD", "Slow Mode", "Disable Iris Toggle" }, new[] { "Pressed Buttons [STRING]" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "dhd_sg1";
	public CapDhdSg1( WireWorld w ) : base( w ) { }
}

public sealed class CapDhdUniverse : CapEntityDevice
{
	static readonly CapSpec S = new( "DHD (Universe)", CapKind.Dhd, "dhd_base", "", new[] { "Press Button", "Disable Menu", "Hide Letters", "Disable Ring Rotation", "Wire Disable DHD Sound", "Buttons Mode", "Lock Buttons", "Lock Main Button", "Lock to Gate [ENTITY]", "Disable DHD", "Slow Mode", "Disable Iris Toggle" }, new[] { "Pressed Buttons [STRING]" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "dhd_universe";
	public CapDhdUniverse( WireWorld w ) : base( w ) { }
}

public sealed class CapDirectionalNuke : CapEntityDevice
{
	static readonly CapSpec S = new( "Shaped Charge", CapKind.Bomb, "base_anim", "models/Madman07/directional_nuke/directional_nuke.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "directional_nuke";
	public CapDirectionalNuke( WireWorld w ) : base( w ) { }
}

public sealed class CapDrone : CapEntityDevice
{
	static readonly CapSpec S = new( "Wired Drone", CapKind.Projectile, "base_anim", "models/zup/drone/drone.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "drone";
	public CapDrone( WireWorld w ) : base( w ) { }
}

public sealed class CapDroneLauncher : CapEntityDevice
{
	static readonly CapSpec S = new( "Drone Launcher", CapKind.Turret, "base_gmodentity", "models/props_phx/box_amraam.mdl", new[] { "Launch", "Lock", "X", "Y", "Z", "LockTime", "Kill", "Disable Use" }, new[] { "Active", "Drones In Air", "Drones Remaining" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "drone_launcher";
	public CapDroneLauncher( WireWorld w ) : base( w ) { }
}

public sealed class CapEnergyBeam : CapEntityDevice
{
	static readonly CapSpec S = new( "Energy Beam", CapKind.Projectile, "base_entity", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "energy_beam";
	public CapEnergyBeam( WireWorld w ) : base( w ) { }
}

public sealed class CapEnergyBeam2 : CapEntityDevice
{
	static readonly CapSpec S = new( "energy_beam2", CapKind.Projectile, "base_entity", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "energy_beam2";
	public CapEnergyBeam2( WireWorld w ) : base( w ) { }
}

public sealed class CapEnergyLaser : CapEntityDevice
{
	static readonly CapSpec S = new( "energy_laser", CapKind.Projectile, "base_anim", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "energy_laser";
	public CapEnergyLaser( WireWorld w ) : base( w ) { }
}

public sealed class CapEnergyPulse : CapEntityDevice
{
	static readonly CapSpec S = new( "energy_pulse", CapKind.Projectile, "base_anim", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "energy_pulse";
	public CapEnergyPulse( WireWorld w ) : base( w ) { }
}

public sealed class CapEnergyPulseStun : CapEntityDevice
{
	static readonly CapSpec S = new( "energy_pulse_stun", CapKind.Projectile, "base_anim", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "energy_pulse_stun";
	public CapEnergyPulseStun( WireWorld w ) : base( w ) { }
}

public sealed class CapEventHorizon : CapEntityDevice
{
	static readonly CapSpec S = new( "Eventhorizon", CapKind.Prop, "base_anim", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "event_horizon";
	public CapEventHorizon( WireWorld w ) : base( w ) { }
}

public sealed class CapFloorchevron : CapEntityDevice
{
	static readonly CapSpec S = new( "Gate bearing", CapKind.Prop, "base_anim", "", new[] { "Bearing Mode" }, new[] { "Activated" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "floorchevron";
	public CapFloorchevron( WireWorld w ) : base( w ) { }
}

public sealed class CapFutureRamp : CapEntityDevice
{
	static readonly CapSpec S = new( "2010 Ramp", CapKind.Ramp, "base_anim", "models/MarkJaw/2010_ramp.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "future_ramp";
	public CapFutureRamp( WireWorld w ) : base( w ) { }
}

public sealed class CapGateNuke : CapEntityDevice
{
	static readonly CapSpec S = new( "Nuke", CapKind.Bomb, "base_entity", "models/player/charple.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "gate_nuke";
	public CapGateNuke( WireWorld w ) : base( w ) { }
}

public sealed class CapGateNukeRings : CapEntityDevice
{
	static readonly CapSpec S = new( "Nuke Rings", CapKind.Prop, "base_entity", "models/player/charple.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "gate_nuke_rings";
	public CapGateNukeRings( WireWorld w ) : base( w ) { }
}

public sealed class CapGateOverloader : CapEntityDevice
{
	static readonly CapSpec S = new( "Gate Overloader", CapKind.Prop, "base_anim", "models/pyro_overloader/overloader.mdl", new[] { "Fire" }, new[] { "Active", "Percent", "Energy", "Time" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "gate_overloader";
	public CapGateOverloader( WireWorld w ) : base( w ) { }
}

public sealed class CapGoauldDhdProp : CapEntityDevice
{
	static readonly CapSpec S = new( "Goa'uld DHD", CapKind.Prop, "base_anim", "models/Boba_Fett/portable_dhd/portable_dhd.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "goauld_dhd_prop";
	public CapGoauldDhdProp( WireWorld w ) : base( w ) { }
}

public sealed class CapGoauldIris : CapEntityDevice
{
	static readonly CapSpec S = new( "Goauld Iris", CapKind.Iris, "base_anim", "models/Madman07/shields/goauld_iris.mdl", new[] { "Activate", "Toggle" }, new[] { "Activated" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "goauld_iris";
	public CapGoauldIris( WireWorld w ) : base( w ) { }
}

public sealed class CapGoauldRamp : CapEntityDevice
{
	static readonly CapSpec S = new( "2010 Ramp", CapKind.Ramp, "base_anim", "models/boba_fett/ramps/ramp8.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "goauld_ramp";
	public CapGoauldRamp( WireWorld w ) : base( w ) { }
}

public sealed class CapGravitycontroller : CapEntityDevice
{
	static readonly CapSpec S = new( "Gravity Controller", CapKind.Prop, "base_gmodentity", "", new[] { "ZPos", "Hovermode", "Add to Z", "Activate", "AirbrakeX", "AirbrakeY", "AirbrakeZ", "GlobalBrake", "Disable Use" }, new[] { "Activated" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "gravitycontroller";
	public CapGravitycontroller( WireWorld w ) : base( w ) { }
}

public sealed class CapHorizon : CapEntityDevice
{
	static readonly CapSpec S = new( "Horizon Missile", CapKind.Prop, "base_anim", "models/Iziraider/Horizon/Horizon.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "horizon";
	public CapHorizon( WireWorld w ) : base( w ) { }
}

public sealed class CapHorizonMissile : CapEntityDevice
{
	static readonly CapSpec S = new( "Missile", CapKind.Projectile, "drone", "models/Iziraider/Horizon/warhead.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "horizon_missile";
	public CapHorizonMissile( WireWorld w ) : base( w ) { }
}

public sealed class CapIcarusRamp : CapEntityDevice
{
	static readonly CapSpec S = new( "Icarus Ramp", CapKind.Ramp, "base_anim", "models/zsdaniel/icarus_ramp/icarus_ramp.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "icarus_ramp";
	public CapIcarusRamp( WireWorld w ) : base( w ) { }
}

/// <summary>
/// iris_computer (lua/entities/iris_computer.lua): finds the gate within 1000 units and its iris, closes the iris on an incoming wormhole (Auto-close),
/// opens it for a known IDC or a GDO status, and reports it on the wire outputs. The physical lock by touching a gate is not modelled: the computer always uses the nearest free gate.
/// </summary>
public sealed class CapIrisComputer : CapEntityDevice
{
	static readonly CapSpec S = new( "Stargate Iris Computer", CapKind.Prop, "base_anim", "models/props_lab/reciever01b.mdl", new[] { "Iris Control", "GDO Status", "GDO Text [STRING]", "Auto-close", "Don't Auto-Open", "Close time", "Disable Menu Mode" }, new[] { "Incoming Wormhole", "Code Status", "Gate Active", "Received Code", "Code Description [STRING]", "Iris Active", "Busy" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "iris_computer";
	public CapIrisComputer( WireWorld w ) : base( w ) { }

	public Dictionary<string, string> Codes = new();
	public bool AutoClose, DoNotAutoOpen, DidClose, CodeBusy, ManualOpen;
	public double CloseTime, GDOStatus;
	public string GDOText = "";
	public int CodeStatus;
	public double WireCode;
	public string WireDesc = "";
	/// <summary>The iris this computer is locked to (null: the iris of the nearest gate).</summary>
	public CapEntityDevice? LockedIris;
	double nextThink, codeReset = -1;
	readonly List<double> autoCloseAt = new();

	/// <summary>The wire inputs of the computer (ENT:TriggerInput); true when handled.</summary>
	public bool Input( string name, double v, StargateHost host )
	{
		var (_, iris) = host.FindGateIris( this );
		switch ( name )
		{
			case "Iris Control":
				if ( iris != null )
				{
					if ( v > 0 && !iris.ActiveFlag || v <= 0 && iris.ActiveFlag ) iris.IrisEntityToggle();
					if ( v == 0 && CloseTime != 0 ) autoCloseAt.Add( World.CurTime + CloseTime );
				}
				return true;
			case "GDO Status": GDOStatus = v; return true;
			case "Don't Auto-Open": DoNotAutoOpen = v > 0; return true;
			case "Auto-close": AutoClose = v > 0; return true;
			case "Close time": CloseTime = v > 0 ? v : 0; return true;
		}
		return false;
	}

	void Put( string name, object v ) { if ( Outputs != null && Outputs.ContainsKey( name ) ) WireLib.TriggerOutput( this, name, v ); }

	/// <summary>ENT:RecieveIrisCode: -1 busy, -2 no gate or iris, 0 wrong code, 1 accepted / opened, 2 accepted but not opened, 3 GDO stand-by.</summary>
	public int RecieveIrisCode( string code, StargateHost host )
	{
		if ( CodeBusy ) return -1;
		var (gate, iris) = host.FindGateIris( this );
		if ( gate == null || iris == null ) return -2;
		int ret = 0;
		WireCode = double.TryParse( code, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var cn ) ? cn : 0;
		Put( "Received Code", WireCode );
		foreach ( var (k, desc) in Codes )
		{
			if ( code != k ) continue;
			WireDesc = desc;
			Put( "Code Description", WireDesc );
			if ( iris.ActiveFlag )
			{
				if ( !DoNotAutoOpen && !ManualOpen )
				{
					iris.IrisEntityToggle(); ret = 1;
					if ( CloseTime != 0 ) autoCloseAt.Add( World.CurTime + CloseTime );
				}
				else { ret = 2; CodeStatus = 1; }
			}
			else { ret = 1; CodeStatus = 1; }
		}
		if ( GDOStatus > 0 )
		{
			CodeStatus = 1; ret = 1;
			if ( iris.ActiveFlag )
			{
				if ( !DoNotAutoOpen && !ManualOpen )
				{
					iris.IrisEntityToggle();
					if ( CloseTime != 0 ) autoCloseAt.Add( World.CurTime + CloseTime );
				}
				else { ret = 2; CodeStatus = 1; }
			}
			if ( GDOStatus == 3 ) ret = 3;
		}
		if ( CodeStatus == 0 && DoNotAutoOpen ) CodeStatus = 2;
		CodeBusy = true; Put( "Busy", 1.0 );
		codeReset = World.CurTime + 4.2;
		return ret;
	}

	/// <summary>ENT:Think every 0.5 s, plus the timers (AutoClose after Close time, the 4.2 s code reset).</summary>
	public void Think( StargateHost host, double now )
	{
		for ( int i = autoCloseAt.Count - 1; i >= 0; i-- )
		{
			if ( now < autoCloseAt[i] ) continue;
			autoCloseAt.RemoveAt( i );
			var (g0, ir0) = host.FindGateIris( this );
			if ( g0 != null && ir0 != null && g0.OpenFlag && !ir0.ActiveFlag ) { ir0.IrisEntityToggle(); DidClose = true; }
			WireCode = 0; CodeStatus = 0;
		}
		if ( codeReset >= 0 && now >= codeReset )
		{
			codeReset += 4.2;
			WireCode = 0; WireDesc = ""; CodeStatus = 0; CodeBusy = false; Put( "Busy", 0.0 );
		}
		if ( now < nextThink ) return;
		nextThink = now + 0.5;
		var (gate, iris) = host.FindGateIris( this );
		bool gateUp = gate != null && (gate.OpenFlag || gate.ActiveFlag && !gate.OpenFlag);
		if ( gate != null && iris != null )
		{
			if ( gateUp && gate.InboundFlag )
			{
				if ( AutoClose && !DidClose && !iris.ActiveFlag && !iris.IrisBusy ) { iris.IrisEntityToggle(); DidClose = true; }
			}
			else { WireCode = 0; CodeStatus = 0; WireDesc = ""; }
			if ( !gateUp && DidClose && iris.ActiveFlag && !iris.IrisBusy ) { DidClose = false; iris.IrisEntityToggle(); }
			if ( DidClose && !gateUp && !iris.IrisBusy ) DidClose = false;
			Put( "Gate Active", gateUp ? 1.0 : 0.0 );
			Put( "Incoming Wormhole", gateUp && gate.InboundFlag ? 1.0 : 0.0 );
			Put( "Iris Active", iris.ActiveFlag ? 1.0 : 0.0 );
			if ( DoNotAutoOpen && !gate.OpenFlag ) CodeStatus = 0;
			Put( "Code Status", (double)CodeStatus );
			Put( "Received Code", WireCode );
			Put( "Code Description", WireDesc );
		}
		else
		{
			Put( "Received Code", 0.0 ); Put( "Iris Active", 0.0 ); Put( "Code Description", "" ); Put( "Code Status", 0.0 );
			Put( "Gate Active", gateUp ? 1.0 : 0.0 );
			Put( "Incoming Wormhole", gateUp && gate!.InboundFlag ? 1.0 : 0.0 );
		}
	}
}

public sealed class CapJammingDevice : CapEntityDevice
{
	static readonly CapSpec S = new( "Jamming Device", CapKind.Jammer, "base_gmodentity", "", new[] { "Activate", "Set Radius" }, new[] { "Activated" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "jamming_device";
	public CapJammingDevice( WireWorld w ) : base( w ) { }
}

public sealed class CapJumperButton : CapEntityDevice
{
	static readonly CapSpec S = new( "Jumper Button", CapKind.Prop, "base_anim", "models/jaanus/thruster_flat.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "jumper_button";
	public CapJumperButton( WireWorld w ) : base( w ) { }
}

public sealed class CapKawooshHurt : CapEntityDevice
{
	static readonly CapSpec S = new( "Kawoosh", CapKind.Prop, "base_entity", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "kawoosh_hurt";
	public CapKawooshHurt( WireWorld w ) : base( w ) { }
}

public sealed class CapKinoBall : CapEntityDevice
{
	static readonly CapSpec S = new( "Kino", CapKind.Prop, "base_anim", "models/Boba_Fett/kino/kino.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "kino_ball";
	public CapKinoBall( WireWorld w ) : base( w ) { }
}

public sealed class CapKinoDispenser : CapEntityDevice
{
	static readonly CapSpec S = new( "Kino Dispenser", CapKind.Prop, "base_anim", "models/Iziraider/kinodispenser/kinodispenser.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "kino_dispenser";
	public CapKinoDispenser( WireWorld w ) : base( w ) { }
}

public sealed class CapKullDisruptor : CapEntityDevice
{
	static readonly CapSpec S = new( "kull_disruptor", CapKind.Prop, "energy_pulse", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "kull_disruptor";
	public CapKullDisruptor( WireWorld w ) : base( w ) { }
}

public sealed class CapLanteanHolo : CapEntityDevice
{
	static readonly CapSpec S = new( "Lantean Holo", CapKind.Prop, "base_anim", "models/MarkJaw/atlantis_holo/holo.mdl", System.Array.Empty<string>(), new[] { "Activated" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "lantean_holo";
	public CapLanteanHolo( WireWorld w ) : base( w ) { }
}

public sealed class CapLauncherDrones : CapEntityDevice
{
	static readonly CapSpec S = new( "Drone Launcher", CapKind.Turret, "base_anim", "models/Madman07/drone_launcher/drone_launcher.mdl", new[] { "Launch", "Lock", "Vector [VECTOR]", "Entity [ENTITY]", "Kill", "Open" }, new[] { "Active", "Drones In Air", "Drones Remaining" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "launcher_drones";
	public CapLauncherDrones( WireWorld w ) : base( w ) { }
}

public sealed class CapLucianDoorOpener : CapEntityDevice
{
	static readonly CapSpec S = new( "Lucian Door Opener", CapKind.Door, "base_anim", "models/gmod4phun/lucian_door_opener.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "lucian_door_opener";
	public CapLucianDoorOpener( WireWorld w ) : base( w ) { }
}

public sealed class CapMalp : CapEntityDevice
{
	static readonly CapSpec S = new( "MALP", CapKind.Prop, "base_anim", "models/madjawa/malp/malp.mdl", new[] { "Forward", "Left", "Right", "Back" }, new[] { "Gravity", "Habitat", "Atmosphere", "Temperature", "O2 Percent", "CO2 Percent", "N2 Percent", "H2 Percent", "Water Level" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "malp";
	public CapMalp( WireWorld w ) : base( w ) { }
}

public sealed class CapMiniDrone : CapEntityDevice
{
	static readonly CapSpec S = new( "Mini Drone", CapKind.Projectile, "drone", "models/miriam/minidrone/minidrone.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "mini_drone";
	public CapMiniDrone( WireWorld w ) : base( w ) { }
}

public sealed class CapMinidroneKeyEnt : CapEntityDevice
{
	static readonly CapSpec S = new( "Minidrone Platform Key", CapKind.Projectile, "base_anim", "models/Madman07/minidrone_platform/key_w.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "minidrone_key_ent";
	public CapMinidroneKeyEnt( WireWorld w ) : base( w ) { }
}

public sealed class CapMinidronePlatform : CapEntityDevice
{
	static readonly CapSpec S = new( "Minidrone Platform", CapKind.Projectile, "base_anim", "models/Madman07/minidrone_platform/platform.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "minidrone_platform";
	public CapMinidronePlatform( WireWorld w ) : base( w ) { }
}

public sealed class CapMobileDhd : CapEntityDevice
{
	static readonly CapSpec S = new( "DHD (Mobile)", CapKind.Prop, "base_gmodentity", "", new[] { "Dial Address", "Dial String [STRING]", "Dial Mode", "Transmit [STRING]", "Start String Dial", "Close", "Disable Autoclose" }, new[] { "Active", "Open", "Inbound", "Chevron", "Chevron Locked", "Chevrons [STRING]", "Dialing Address [STRING]", "Dialing Mode", "Dialing Symbol [STRING]", "Dialed Symbol [STRING]", "Received [STRING]" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "mobile_dhd";
	public CapMobileDhd( WireWorld w ) : base( w ) { }
}

public sealed class CapMolecularConstructionDevice : CapEntityDevice
{
	static readonly CapSpec S = new( "MCD", CapKind.Prop, "base_anim", "models/MarkJaw/mcd/mcd.mdl", new[] { "Alternative Skin", "Effect Color [VECTOR]", "Class Name [STRING]", "Create" }, new[] { "Active", "Creation Class [STRING]", "Percent Completed", "Conscruction Complete" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "molecular_construction_device";
	public CapMolecularConstructionDevice( WireWorld w ) : base( w ) { }
}

public sealed class CapNaqGenMk2 : CapEntityDevice
{
	static readonly CapSpec S = new( "Naquadah Generator Mk2", CapKind.Energy, "base_gmodentity", "models/MarkJaw/naquadah_generator.mdl", new[] { "ON/OFF", "Disable Use" }, new[] { "Active", "Naquadah", "Naquadah %", "Countdown", "Energy" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "naq_gen_mk2";
	public CapNaqGenMk2( WireWorld w ) : base( w ) { }
}

public sealed class CapNaquadahBomb : CapEntityDevice
{
	static readonly CapSpec S = new( "Naquadah Bomb", CapKind.Energy, "base_anim", "models/MarkJaw/gate_buster_cart.mdl", new[] { "Detonate", "Abort", "Detonation Code [STRING]", "Abort Code [STRING]", "Time to Destruct" }, new[] { "Charging", "Charge", "Countdown Timer" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "naquadah_bomb";
	public CapNaquadahBomb( WireWorld w ) : base( w ) { }
}

public sealed class CapNaquadahBottle : CapEntityDevice
{
	static readonly CapSpec S = new( "Naquadah Bottle", CapKind.Energy, "base_gmodentity", "models/sandeno/naquadah_bottle.mdl", new[] { "Disable" }, new[] { "Active", "Naquadah %", "Naquadah Energy" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "naquadah_bottle";
	public CapNaquadahBottle( WireWorld w ) : base( w ) { }
}

public sealed class CapNaquadahGenerator : CapEntityDevice
{
	static readonly CapSpec S = new( "Naquadah Generator", CapKind.Energy, "base_anim", "models/naquada-reactor.mdl", new[] { "ON/OFF", "Disable Use" }, new[] { "Active", "Naquadah", "Naquadah %", "Energy" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "naquadah_generator";
	public CapNaquadahGenerator( WireWorld w ) : base( w ) { }
}

public sealed class CapOriBeamCannon : CapEntityDevice
{
	static readonly CapSpec S = new( "Ori Beam Cannon", CapKind.Projectile, "base_anim", "models/Madman07/ori_main/ori_main.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "ori_beam_cannon";
	public CapOriBeamCannon( WireWorld w ) : base( w ) { }
}

public sealed class CapOriSatellite : CapEntityDevice
{
	static readonly CapSpec S = new( "Ori Satellite", CapKind.Prop, "base_anim", "models/Iziraider/ori_sat/ori_sat.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "ori_satellite";
	public CapOriSatellite( WireWorld w ) : base( w ) { }
}

public sealed class CapPuddleJumper : CapEntityDevice
{
	static readonly CapSpec S = new( "Puddle Jumper", CapKind.Prop, "base_anim", "models/Iziraider/jumper/jumper.mdl", new[] { "X", "Y", "Z", "Target [VECTOR]", "Cloak", "Shield", "Toggle Light", "AutoDestruct" }, new[] { "Shield Strength", "Shield Enabled", "Health", "Driver [ENTITY]" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "puddle_jumper";
	public CapPuddleJumper( WireWorld w ) : base( w ) { }
}

public sealed class CapRamp : CapEntityDevice
{
	static readonly CapSpec S = new( "Ramps", CapKind.Ramp, "base_anim", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "ramp";
	public CapRamp( WireWorld w ) : base( w ) { }
}

public sealed class CapRamp2 : CapEntityDevice
{
	static readonly CapSpec S = new( "Ramp", CapKind.Ramp, "base_anim", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "ramp_2";
	public CapRamp2( WireWorld w ) : base( w ) { }
}

public sealed class CapRingBase : CapEntityDevice
{
	static readonly CapSpec S = new( "Ringtransporter", CapKind.Rings, "base_anim", "", new[] { "Dial Closest", "Dial Address [STRING]", "Set Range", "UnUsable" }, new[] { "Usable", "Active" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "ring_base";
	public CapRingBase( WireWorld w ) : base( w ) { }
}

public sealed class CapRingBaseAncient : CapEntityDevice
{
	static readonly CapSpec S = new( "Rings (Ancient)", CapKind.Rings, "ring_base", "", new[] { "Dial Closest", "Dial Address [STRING]", "Set Range", "UnUsable" }, new[] { "Usable", "Active" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "ring_base_ancient";
	public CapRingBaseAncient( WireWorld w ) : base( w ) { }
}

public sealed class CapRingBaseGoauld : CapEntityDevice
{
	static readonly CapSpec S = new( "Rings (Goauld)", CapKind.Rings, "ring_base", "", new[] { "Dial Closest", "Dial Address [STRING]", "Set Range", "UnUsable" }, new[] { "Usable", "Active" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "ring_base_goauld";
	public CapRingBaseGoauld( WireWorld w ) : base( w ) { }
}

public sealed class CapRingBaseOri : CapEntityDevice
{
	static readonly CapSpec S = new( "Rings (Ori)", CapKind.Rings, "ring_base", "", new[] { "Dial Closest", "Dial Address [STRING]", "Set Range", "UnUsable" }, new[] { "Usable", "Active" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "ring_base_ori";
	public CapRingBaseOri( WireWorld w ) : base( w ) { }
}

public sealed class CapRingPanel : CapEntityDevice
{
	static readonly CapSpec S = new( "Ring Control Panel", CapKind.RingPanel, "base_anim", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "ring_panel";
	public CapRingPanel( WireWorld w ) : base( w ) { }
}

public sealed class CapRingPanelAncient : CapEntityDevice
{
	static readonly CapSpec S = new( "Ring Panel (Ancient)", CapKind.RingPanel, "ring_panel", "models/Madman07/ring_panel/ancient_panel.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "ring_panel_ancient";
	public CapRingPanelAncient( WireWorld w ) : base( w ) { }
}

public sealed class CapRingPanelGoauld : CapEntityDevice
{
	static readonly CapSpec S = new( "Ring Panel (Goauld)", CapKind.RingPanel, "ring_panel", "models/Madman07/ring_panel/goauld_panel.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "ring_panel_goauld";
	public CapRingPanelGoauld( WireWorld w ) : base( w ) { }
}

public sealed class CapRingPanelOri : CapEntityDevice
{
	static readonly CapSpec S = new( "Ring Panel (Ori)", CapKind.RingPanel, "ring_panel", "models/ZsDaniel/ori-ringpanel/panel.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "ring_panel_ori";
	public CapRingPanelOri( WireWorld w ) : base( w ) { }
}

public sealed class CapRingRing : CapEntityDevice
{
	static readonly CapSpec S = new( "ring_ring", CapKind.Prop, "base_anim", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "ring_ring";
	public CapRingRing( WireWorld w ) : base( w ) { }
}

public sealed class CapSatBlastWave : CapEntityDevice
{
	static readonly CapSpec S = new( "sat_blast_wave", CapKind.Projectile, "base_anim", "models/player/charple.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "sat_blast_wave";
	public CapSatBlastWave( WireWorld w ) : base( w ) { }
}

public sealed class CapSgAdrenalineThrown : CapEntityDevice
{
	static readonly CapSpec S = new( "Adrenaline", CapKind.Projectile, "base_entity", "models/pg_props/pg_stargate/pg_shot.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "sg_adrenaline_thrown";
	public CapSgAdrenalineThrown( WireWorld w ) : base( w ) { }
}

public sealed class CapSgTurretBase : CapEntityDevice
{
	static readonly CapSpec S = new( "Stargate Turret Base", CapKind.Turret, "base_anim", "", new[] { "Fire", "Active", "Vector [VECTOR]", "Entity [ENTITY]" }, System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "sg_turret_base";
	public CapSgTurretBase( WireWorld w ) : base( w ) { }
}

public sealed class CapSgTurretDaedalus : CapEntityDevice
{
	static readonly CapSpec S = new( "Daedalus Turret", CapKind.Turret, "base_anim", "", new[] { "Fire", "Active", "Vector [VECTOR]", "Entity [ENTITY]" }, System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "sg_turret_daedalus";
	public CapSgTurretDaedalus( WireWorld w ) : base( w ) { }
}

public sealed class CapSgTurretDestmain : CapEntityDevice
{
	static readonly CapSpec S = new( "Main Weapon", CapKind.Turret, "base_anim", "", new[] { "Fire", "Active", "Vector [VECTOR]", "Entity [ENTITY]" }, System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "sg_turret_destmain";
	public CapSgTurretDestmain( WireWorld w ) : base( w ) { }
}

public sealed class CapSgTurretDestmed : CapEntityDevice
{
	static readonly CapSpec S = new( "Medium Turret", CapKind.Turret, "base_anim", "", new[] { "Fire", "Active", "Vector [VECTOR]", "Entity [ENTITY]" }, System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "sg_turret_destmed";
	public CapSgTurretDestmed( WireWorld w ) : base( w ) { }
}

public sealed class CapSgTurretDestsmall : CapEntityDevice
{
	static readonly CapSpec S = new( "Small Turret", CapKind.Turret, "sg_turret_base", "", new[] { "Fire", "Active", "Vector [VECTOR]", "Entity [ENTITY]" }, System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "sg_turret_destsmall";
	public CapSgTurretDestsmall( WireWorld w ) : base( w ) { }
}

public sealed class CapSgTurretPart : CapEntityDevice
{
	static readonly CapSpec S = new( "Stargate Turret Part", CapKind.Turret, "base_anim", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "sg_turret_part";
	public CapSgTurretPart( WireWorld w ) : base( w ) { }
}

public sealed class CapSgTurretShiprail : CapEntityDevice
{
	static readonly CapSpec S = new( "Ship Railgun", CapKind.Turret, "sg_turret_base", "", new[] { "Fire", "Active", "Vector [VECTOR]", "Entity [ENTITY]" }, System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "sg_turret_shiprail";
	public CapSgTurretShiprail( WireWorld w ) : base( w ) { }
}

public sealed class CapSgTurretTollan : CapEntityDevice
{
	static readonly CapSpec S = new( "Ion Cannon", CapKind.Turret, "sg_turret_base", "", new[] { "Fire", "Active", "Vector [VECTOR]", "Entity [ENTITY]" }, System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "sg_turret_tollan";
	public CapSgTurretTollan( WireWorld w ) : base( w ) { }
}

public sealed class CapSgVehicleBase : CapEntityDevice
{
	static readonly CapSpec S = new( "Stargate Vehicle Base", CapKind.Vehicle, "base_anim", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "sg_vehicle_base";
	public CapSgVehicleBase( WireWorld w ) : base( w ) { }
}

public sealed class CapSgVehicleDaedalus : CapEntityDevice
{
	static readonly CapSpec S = new( "BC-304 Daedalus", CapKind.Prop, "base_anim", "models/Madman07/daedalus/daedalus.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "sg_vehicle_daedalus";
	public CapSgVehicleDaedalus( WireWorld w ) : base( w ) { }
}

public sealed class CapSgVehicleDart : CapEntityDevice
{
	static readonly CapSpec S = new( "Wraith Dart", CapKind.Vehicle, "sg_vehicle_base", "models/miriam/minidrone/minidrone.mdl", System.Array.Empty<string>(), new[] { "Health" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "sg_vehicle_dart";
	public CapSgVehicleDart( WireWorld w ) : base( w ) { }
}

public sealed class CapSgVehicleF302 : CapEntityDevice
{
	static readonly CapSpec S = new( "F-302", CapKind.Vehicle, "sg_vehicle_base", "models/props_junk/PopCan01a.mdl", new[] { "X", "Y", "Z" }, new[] { "Health" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "sg_vehicle_f302";
	public CapSgVehicleF302( WireWorld w ) : base( w ) { }
}

public sealed class CapSgVehicleGateGlider : CapEntityDevice
{
	static readonly CapSpec S = new( "Gate Glider", CapKind.Vehicle, "sg_vehicle_base", "", System.Array.Empty<string>(), new[] { "Health" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "sg_vehicle_gate_glider";
	public CapSgVehicleGateGlider( WireWorld w ) : base( w ) { }
}

public sealed class CapSgVehicleGlider : CapEntityDevice
{
	static readonly CapSpec S = new( "Death Glider", CapKind.Vehicle, "sg_vehicle_base", "", System.Array.Empty<string>(), new[] { "Health" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "sg_vehicle_glider";
	public CapSgVehicleGlider( WireWorld w ) : base( w ) { }
}

public sealed class CapSgVehicleShuttle : CapEntityDevice
{
	static readonly CapSpec S = new( "Destiny Shuttle", CapKind.Vehicle, "sg_vehicle_base", "models/props_phx/carseat2.mdl", new[] { "Shield" }, new[] { "Health", "Shield Strength", "Shield Enabled" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "sg_vehicle_shuttle";
	public CapSgVehicleShuttle( WireWorld w ) : base( w ) { }
}

public sealed class CapSgVehicleTeltac : CapEntityDevice
{
	static readonly CapSpec S = new( "TelTak", CapKind.Vehicle, "sg_vehicle_base", "models/props_c17/door01_left.mdl", new[] { "Hyperspace [VECTOR]", "Hyperspace X", "Hyperspace Y", "Hyperspace Z", "Cloak" }, new[] { "Health" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "sg_vehicle_teltac";
	public CapSgVehicleTeltac( WireWorld w ) : base( w ) { }
}

public sealed class CapSgcMonitor : CapEntityDevice
{
	static readonly CapSpec S = new( "SGC Computer monitor", CapKind.Prop, "base_anim", "", new[] { "Toggle", "Disable Use" }, new[] { "On", "Program", "Program Name [STRING]" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "sgc_monitor";
	public CapSgcMonitor( WireWorld w ) : base( w ) { }
}

public sealed class CapSgcRamp : CapEntityDevice
{
	static readonly CapSpec S = new( "SGC Ramp", CapKind.Ramp, "base_anim", "models/Zup/ramps/sgc_ramp.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "sgc_ramp";
	public CapSgcRamp( WireWorld w ) : base( w ) { }
}

public sealed class CapSgcServer : CapEntityDevice
{
	static readonly CapSpec S = new( "SGC Computer server", CapKind.Prop, "base_anim", "models/props_lab/harddrive02.mdl", new[] { "Power", "Reset", "Disable Use" }, new[] { "On", "Self-destruct" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "sgc_server";
	public CapSgcServer( WireWorld w ) : base( w ) { }
}

public sealed class CapSgcZpmHub : CapEntityDevice
{
	static readonly CapSpec S = new( "SGC Hub Mk2", CapKind.Energy, "base_anim", "models/micropro/zpmslot/zpm_slot.mdl", new[] { "Deactivate ZPM", "Eject ZPM", "Disable Use", "Disable Sound" }, new[] { "Active", "ZPM Hub %", "ZPM Hub Energy" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "sgc_zpm_hub";
	public CapSgcZpmHub( WireWorld w ) : base( w ) { }
}

public sealed class CapSguRamp : CapEntityDevice
{
	static readonly CapSpec S = new( "SGU Ramp", CapKind.Ramp, "base_anim", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "sgu_ramp";
	public CapSguRamp( WireWorld w ) : base( w ) { }
}

public sealed class CapShield : CapEntityDevice
{
	static readonly CapSpec S = new( "Shield", CapKind.Shield, "base_anim", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "shield";
	public CapShield( WireWorld w ) : base( w ) { }
}

public sealed class CapShieldCore : CapEntityDevice
{
	static readonly CapSpec S = new( "Shield Core", CapKind.Shield, "base_anim", "models/Madman07/destiny_emmiter/destiny_emmiter.mdl", new[] { "Activate" }, new[] { "Active", "Strength" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "shield_core";
	public CapShieldCore( WireWorld w ) : base( w ) { }
}

public sealed class CapShieldCoreBuble : CapEntityDevice
{
	static readonly CapSpec S = new( "Shield Core Buble", CapKind.Shield, "base_anim", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "shield_core_buble";
	public CapShieldCoreBuble( WireWorld w ) : base( w ) { }
}

public sealed class CapShieldCoreButton : CapEntityDevice
{
	static readonly CapSpec S = new( "Shield Core Button", CapKind.Shield, "base_anim", "models/jaanus/thruster_flat.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "shield_core_button";
	public CapShieldCoreButton( WireWorld w ) : base( w ) { }
}

public sealed class CapShieldGenerator : CapEntityDevice
{
	static readonly CapSpec S = new( "Shield Generator", CapKind.Shield, "base_gmodentity", "", new[] { "Activate", "Strength", "Disable Use", "Disable Sound", "Allowed Players [ARRAY]", "Frequency", "Fire Frequency" }, new[] { "Active", "Strength", "Players Allowed [ARRAY]" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "shield_generator";
	public CapShieldGenerator( WireWorld w ) : base( w ) { }
}

public sealed class CapShieldIdentifier : CapEntityDevice
{
	static readonly CapSpec S = new( "Shield Identifier", CapKind.Shield, "base_anim", "models/props_lab/reciever01b.mdl", new[] { "Activate", "Frequency", "Disable Use" }, new[] { "Activated", "ActiveFrequency" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "shield_identifier";
	public CapShieldIdentifier( WireWorld w ) : base( w ) { }
}

public sealed class CapShipHangar : CapEntityDevice
{
	static readonly CapSpec S = new( "Ships Hangar", CapKind.Door, "base_anim", "models/Iziraider/capbuild/hangar.mdl", new[] { "Next Ship", "Prev Ship", "Spawn Ship", "Lock Doors", "Toggle Doors" }, new[] { "Doors Open" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "ship_hangar";
	public CapShipHangar( WireWorld w ) : base( w ) { }
}

public sealed class CapShipHangarButton : CapEntityDevice
{
	static readonly CapSpec S = new( "Hangar Buttons", CapKind.Door, "base_anim", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "ship_hangar_button";
	public CapShipHangarButton( WireWorld w ) : base( w ) { }
}

public sealed class CapShipHangarDoor : CapEntityDevice
{
	static readonly CapSpec S = new( "Ships Hangar Doors", CapKind.Door, "base_anim", "models/Iziraider/capbuild/hangardoor.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "ship_hangar_door";
	public CapShipHangarDoor( WireWorld w ) : base( w ) { }
}

public sealed class CapShipShield : CapEntityDevice
{
	static readonly CapSpec S = new( "Ship Shield", CapKind.Shield, "base_anim", "models/Madman07/shields/destiny_shield.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "ship_shield";
	public CapShipShield( WireWorld w ) : base( w ) { }
}

public sealed class CapShipShieldGenerator : CapEntityDevice
{
	static readonly CapSpec S = new( "Ship Shield Generator", CapKind.Prop, "base_gmodentity", "models/micropro/shield_gen.mdl", new[] { "Activate" }, new[] { "Active", "Strength" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "ship_shield_generator";
	public CapShipShieldGenerator( WireWorld w ) : base( w ) { }
}

public sealed class CapShuttleTurret : CapEntityDevice
{
	static readonly CapSpec S = new( "302 Turret", CapKind.Turret, "base_anim", "models/sandeno/naquadah_bottle.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "shuttle_turret";
	public CapShuttleTurret( WireWorld w ) : base( w ) { }
}

public sealed class CapSodanObelisk : CapEntityDevice
{
	static readonly CapSpec S = new( "Sodan Obelisk", CapKind.Prop, "base_anim", "models/ZsDaniel/ancient-obelisk/obelisk.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "sodan_obelisk";
	public CapSodanObelisk( WireWorld w ) : base( w ) { }
}

public sealed class CapStaffStationary : CapEntityDevice
{
	static readonly CapSpec S = new( "Stationary Staff Weapon", CapKind.Prop, "base_anim", "models/Iziraider/staffweapon/stand.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "staff_stationary";
	public CapStaffStationary( WireWorld w ) : base( w ) { }
}

public sealed class CapStaffStationaryPart : CapEntityDevice
{
	static readonly CapSpec S = new( "Stationary Staff Weapon", CapKind.Prop, "base_anim", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "staff_stationary_part";
	public CapStaffStationaryPart( WireWorld w ) : base( w ) { }
}

public sealed class CapStaffWeaponGlider : CapEntityDevice
{
	static readonly CapSpec S = new( "Death Glider Staff Weapon", CapKind.Prop, "base_gmodentity", "models/props_combine/combine_binocular01.mdl", new[] { "Fire", "Distance", "Explode", "Dir_X", "Dir_Y", "Dir_Z", "X", "Y", "Z", "Disable Use" }, new[] { "Can Fire", "Shots Remaining" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "staff_weapon_glider";
	public CapStaffWeaponGlider( WireWorld w ) : base( w ) { }
}

public sealed class CapStargateAsuran : CapEntityDevice
{
	static readonly CapSpec S = new( "Asuran Satellite", CapKind.Prop, "base_anim", "models/Iziraider/asuransat/asuran_sat.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "stargate_asuran";
	public CapStargateAsuran( WireWorld w ) : base( w ) { }
}

public sealed class CapStargateAtlantis : CapEntityDevice
{
	static readonly CapSpec S = new( "Stargate (Atlantis)", CapKind.Gate, "stargate_base", "", new[] { "Dial Address", "Dial String [STRING]", "Dial Mode", "Start String Dial", "Close", "Disable Autoclose", "Disable Menu", "Transmit [STRING]", "Turn on ring light", "Activate chevron numbers [STRING]", "Atlantis Type", "Alternative Slow Dial", "Event Horizon Type [STRING]", "Event Horizon Color [VECTOR]" }, new[] { "Active", "Open", "Inbound", "Chevron", "Chevron Locked", "Chevrons [STRING]", "Dialing Address [STRING]", "Dialing Mode", "Dialing Symbol [STRING]", "Dialed Symbol [STRING]", "Received [STRING]", "Active Glyph", "Atlantis Type", "Alternative Slow Dial" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "stargate_atlantis";
	public CapStargateAtlantis( WireWorld w ) : base( w ) { }
}

public sealed class CapStargateBase : CapEntityDevice
{
	static readonly CapSpec S = new( "stargate_base_entity", CapKind.Gate, "base_anim", "", new[] { "Dial Address", "Dial String [STRING]", "Dial Mode", "Start String Dial", "Close", "Disable Autoclose", "Disable Menu", "Transmit [STRING]" }, new[] { "Active", "Open", "Inbound", "Chevron", "Chevron Locked", "Chevrons [STRING]", "Dialing Address [STRING]", "Dialing Mode", "Dialing Symbol [STRING]", "Dialed Symbol [STRING]", "Received [STRING]" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "stargate_base";
	public CapStargateBase( WireWorld w ) : base( w ) { }
}

public sealed class CapStargateInfinity : CapEntityDevice
{
	static readonly CapSpec S = new( "Stargate (Infinity)", CapKind.Gate, "stargate_base", "", new[] { "Dial Address", "Dial String [STRING]", "Dial Mode", "Start String Dial", "Close", "Disable Autoclose", "Disable Menu", "Transmit [STRING]", "Rotate Ring", "Ring Speed Mode", "Chevron Encode", "Chevron 7 Lock", "Encode Symbol [STRING]", "Lock Symbol [STRING]", "Activate chevron numbers [STRING]", "SGC Type", "9 Chevron Mode", "Set Point of Origin", "Event Horizon Type [STRING]", "Event Horizon Color [VECTOR]" }, new[] { "Active", "Open", "Inbound", "Chevron", "Chevron Locked", "Chevrons [STRING]", "Dialing Address [STRING]", "Dialing Mode", "Dialing Symbol [STRING]", "Dialed Symbol [STRING]", "Received [STRING]", "Ring Symbol [STRING]", "Ring Rotation", "Earth Point of Origin", "SGC Type", "9 Chevron Mode" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "stargate_infinity";
	public CapStargateInfinity( WireWorld w ) : base( w ) { }
}

public sealed class CapStargateIris : CapEntityDevice
{
	static readonly CapSpec S = new( "Iris", CapKind.Iris, "base_anim", "", new[] { "Activate", "Toggle" }, new[] { "Activated" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "stargate_iris";
	public CapStargateIris( WireWorld w ) : base( w ) { }
}

public sealed class CapStargateMovie : CapEntityDevice
{
	static readonly CapSpec S = new( "Stargate (Movie)", CapKind.Gate, "stargate_base", "", new[] { "Dial Address", "Dial String [STRING]", "Dial Mode", "Start String Dial", "Close", "Disable Autoclose", "Disable Menu", "Transmit [STRING]", "Chevron Light", "Classic Mode", "Rotate Ring", "Ring Speed Mode", "Chevron Encode", "Chevrons Lock", "Encode Symbol [STRING]", "Lock Symbol [STRING]", "Activate chevron numbers [STRING]", "SGC Type", "Set Point of Origin", "Event Horizon Type [STRING]", "Event Horizon Color [VECTOR]" }, new[] { "Active", "Open", "Inbound", "Chevron", "Chevron Locked", "Chevrons [STRING]", "Dialing Address [STRING]", "Dialing Mode", "Dialing Symbol [STRING]", "Dialed Symbol [STRING]", "Received [STRING]", "Ring Symbol [STRING]", "Ring Rotation", "Ring Chev7 Symbol [STRING]", "Earth Point of Origin", "SGC Type" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "stargate_movie";
	public CapStargateMovie( WireWorld w ) : base( w ) { }
}

public sealed class CapStargateOrlin : CapEntityDevice
{
	static readonly CapSpec S = new( "Stargate (Orlin)", CapKind.Gate, "stargate_base", "models/ZsDaniel/minigate-ramp/ramp.mdl", new[] { "Dial Address", "Dial String [STRING]", "Dial Mode", "Start String Dial", "Close", "Disable Autoclose", "Disable Menu", "Transmit [STRING]", "Set Point of Origin", "Event Horizon Type [STRING]", "Event Horizon Color [VECTOR]" }, new[] { "Active", "Open", "Inbound", "Chevron", "Chevron Locked", "Chevrons [STRING]", "Dialing Address [STRING]", "Dialing Mode", "Dialing Symbol [STRING]", "Dialed Symbol [STRING]", "Received [STRING]", "Earth Point of Origin" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "stargate_orlin";
	public CapStargateOrlin( WireWorld w ) : base( w ) { }
}

public sealed class CapStargateSg1 : CapEntityDevice
{
	static readonly CapSpec S = new( "Stargate (SG1)", CapKind.Gate, "stargate_base", "", new[] { "Dial Address", "Dial String [STRING]", "Dial Mode", "Start String Dial", "Close", "Disable Autoclose", "Disable Menu", "Transmit [STRING]", "Rotate Ring", "Ring Speed Mode", "Chevron Encode", "Chevron 7 Lock", "Encode Symbol [STRING]", "Lock Symbol [STRING]", "Activate chevron numbers [STRING]", "SGC Type", "9 Chevron Mode", "Set Point of Origin", "Event Horizon Type [STRING]", "Event Horizon Color [VECTOR]" }, new[] { "Active", "Open", "Inbound", "Chevron", "Chevron Locked", "Chevrons [STRING]", "Dialing Address [STRING]", "Dialing Mode", "Dialing Symbol [STRING]", "Dialed Symbol [STRING]", "Received [STRING]", "Ring Symbol [STRING]", "Ring Rotation", "Earth Point of Origin", "SGC Type", "9 Chevron Mode" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "stargate_sg1";
	public CapStargateSg1( WireWorld w ) : base( w ) { }
}

public sealed class CapStargateSupergate : CapEntityDevice
{
	static readonly CapSpec S = new( "Supergate", CapKind.Gate, "stargate_base", "models/Iziraider/supergate/circle.mdl", new[] { "Dial Address", "Dial String [STRING]", "Dial Mode", "Start String Dial", "Close", "Disable Autoclose", "Disable Menu", "Transmit [STRING]", "Event Horizon Color [VECTOR]" }, new[] { "Active", "Open", "Inbound", "Chevron", "Chevron Locked", "Chevrons [STRING]", "Dialing Address [STRING]", "Dialing Mode", "Dialing Symbol [STRING]", "Dialed Symbol [STRING]", "Received [STRING]", "Active Segment" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "stargate_supergate";
	public CapStargateSupergate( WireWorld w ) : base( w ) { }
}

public sealed class CapStargateTollan : CapEntityDevice
{
	static readonly CapSpec S = new( "Stargate (Tollan)", CapKind.Gate, "stargate_base", "", new[] { "Dial Address", "Dial String [STRING]", "Dial Mode", "Start String Dial", "Close", "Disable Autoclose", "Disable Menu", "Transmit [STRING]", "Activate chevron number [STRING]", "Set Point of Origin", "Event Horizon Type [STRING]", "Event Horizon Color [VECTOR]" }, new[] { "Active", "Open", "Inbound", "Chevron", "Chevron Locked", "Chevrons [STRING]", "Dialing Address [STRING]", "Dialing Mode", "Dialing Symbol [STRING]", "Dialed Symbol [STRING]", "Received [STRING]", "Earth Point of Origin" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "stargate_tollan";
	public CapStargateTollan( WireWorld w ) : base( w ) { }
}

public sealed class CapStargateUniverse : CapEntityDevice
{
	static readonly CapSpec S = new( "Stargate (Universe)", CapKind.Gate, "stargate_base", "", new[] { "Dial Address", "Dial String [STRING]", "Dial Mode", "Start String Dial", "Close", "Disable Autoclose", "Disable Menu", "Transmit [STRING]", "Rotate Ring", "Ring Speed Mode", "Encode Symbol", "Symbols Lock", "Force Encode Symbol [STRING]", "Force Lock Symbol [STRING]", "Inbound Symbols", "Activate Chevrons", "Activate All Symbols", "Activate Symbols [STRING]", "Activate Symbols Sound", "Event Horizon Type [STRING]", "Event Horizon Color [VECTOR]" }, new[] { "Active", "Open", "Inbound", "Chevron", "Chevron Locked", "Chevrons [STRING]", "Dialing Address [STRING]", "Dialing Mode", "Dialing Symbol [STRING]", "Dialed Symbol [STRING]", "Received [STRING]", "Ring Symbol [STRING]", "Ring Rotation" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "stargate_universe";
	public CapStargateUniverse( WireWorld w ) : base( w ) { }
}

public sealed class CapStationaryRailgun : CapEntityDevice
{
	static readonly CapSpec S = new( "Stationary Railgun", CapKind.Turret, "base_anim", "models/Madman07/railgun/stand.mdl", new[] { "Fire [NORMAL]", "Active [NORMAL]", "Reload [NORMAL]", "Vector [VECTOR]", "Entity [ENTITY]" }, new[] { "Ammo" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "stationary_railgun";
	public CapStationaryRailgun( WireWorld w ) : base( w ) { }
}

public sealed class CapSupergateDhd : CapEntityDevice
{
	static readonly CapSpec S = new( "DHD (Supergate)", CapKind.Prop, "base_gmodentity", "", new[] { "Dial Address", "Dial String [STRING]", "Dial Mode", "Start String Dial", "Close", "Disable Autoclose" }, new[] { "Active", "Open", "Inbound", "Dialing Address [STRING]", "Dialing Mode" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "supergate_dhd";
	public CapSupergateDhd( WireWorld w ) : base( w ) { }
}

public sealed class CapTacBomb : CapEntityDevice
{
	static readonly CapSpec S = new( "Tac", CapKind.Bomb, "base_anim", "models/boba_fett/tac/w_tac.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "tac_bomb";
	public CapTacBomb( WireWorld w ) : base( w ) { }
}

public sealed class CapTamperedZpm : CapEntityDevice
{
	static readonly CapSpec S = new( "Tampered ZPM", CapKind.Energy, "base_anim", "models/pg_props/pg_zpm/pg_zpm.mdl", System.Array.Empty<string>(), new[] { "Active", "ZPM %", "ZPM Energy" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "tampered_zpm";
	public CapTamperedZpm( WireWorld w ) : base( w ) { }
}

public sealed class CapTelchak : CapEntityDevice
{
	static readonly CapSpec S = new( "Telchak healing device", CapKind.Prop, "base_anim", "models/Madman07/telchak/telchak.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "telchak";
	public CapTelchak( WireWorld w ) : base( w ) { }
}

public sealed class CapTeltakButton : CapEntityDevice
{
	static readonly CapSpec S = new( "Tel'Tak Button", CapKind.Prop, "base_anim", "models/jaanus/thruster_flat.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "teltak_button";
	public CapTeltakButton( WireWorld w ) : base( w ) { }
}

public sealed class CapTokraEmmiter : CapEntityDevice
{
	static readonly CapSpec S = new( "Tokra Shield Emmiter", CapKind.Prop, "base_anim", "", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "tokra_emmiter";
	public CapTokraEmmiter( WireWorld w ) : base( w ) { }
}

public sealed class CapTokraKey : CapEntityDevice
{
	static readonly CapSpec S = new( "Tokra Shield Controller", CapKind.Prop, "base_anim", "", new[] { "Press Button" }, new[] { "Pressed" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "tokra_key";
	public CapTokraKey( WireWorld w ) : base( w ) { }
}

public sealed class CapTokraShield : CapEntityDevice
{
	static readonly CapSpec S = new( "Tokra Shield", CapKind.Shield, "base_anim", "models/Madman07/shields/box.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "tokra_shield";
	public CapTokraShield( WireWorld w ) : base( w ) { }
}

public sealed class CapTollanDisabler : CapEntityDevice
{
	static readonly CapSpec S = new( "Tollan Disabler Device", CapKind.Prop, "base_gmodentity", "", new[] { "Activate" }, new[] { "Activated" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "tollan_disabler";
	public CapTollanDisabler( WireWorld w ) : base( w ) { }
}

public sealed class CapTransporter : CapEntityDevice
{
	static readonly CapSpec S = new( "Asgard Transporter", CapKind.Prop, "base_anim", "models/Boba_Fett/props/asgard_console/asgard_console.mdl", new[] { "Origin [VECTOR]", "Origin X", "Origin Y", "Origin Z", "Dest [VECTOR]", "Dest X", "Dest Y", "Dest Z", "Teleport Everything", "Send", "Retrieve", "Disable Use" }, new[] { "Teleport Distance", "Targets at Origin", "Targets at Destination" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "transporter";
	public CapTransporter( WireWorld w ) : base( w ) { }
}

public sealed class CapVirus : CapEntityDevice
{
	static readonly CapSpec S = new( "Virus", CapKind.Prop, "base_gmodentity", "models/Assassin21/AGV/agv.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "virus";
	public CapVirus( WireWorld w ) : base( w ) { }
}

public sealed class CapWraithBomb : CapEntityDevice
{
	static readonly CapSpec S = new( "Wraith Stun Bomb", CapKind.Bomb, "base_anim", "models/Assassin21/wraith_bomb/stunner_bomb.mdl", new[] { "Detonate", "Yield", "Power", "Timer", "Disable Use" }, System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "wraith_bomb";
	public CapWraithBomb( WireWorld w ) : base( w ) { }
}

public sealed class CapWraithHarvester : CapEntityDevice
{
	static readonly CapSpec S = new( "Wraith Harvester", CapKind.Prop, "base_gmodentity", "models/props_c17/pottery03a.mdl", new[] { "on", "spit" }, new[] { "Objects" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "wraith_harvester";
	public CapWraithHarvester( WireWorld w ) : base( w ) { }
}

public sealed class CapWraithsGrenade : CapEntityDevice
{
	static readonly CapSpec S = new( "Wraith Grenade", CapKind.Projectile, "base_anim", "models/pg_props/pg_weapons/pg_wraith_hands_granate_w.mdl", System.Array.Empty<string>(), System.Array.Empty<string>() );
	protected override CapSpec Spec => S;
	public override string ClassName => "wraiths_grenade";
	public CapWraithsGrenade( WireWorld w ) : base( w ) { }
}

public sealed class CapZpmMk3 : CapEntityDevice
{
	static readonly CapSpec S = new( "Zero Point Module", CapKind.Energy, "base_anim", "models/pg_props/pg_zpm/pg_zpm.mdl", System.Array.Empty<string>(), new[] { "Active", "ZPM %", "ZPM Energy" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "zpm_mk3";
	public CapZpmMk3( WireWorld w ) : base( w ) { }
}

public sealed class CapZpmhub : CapEntityDevice
{
	static readonly CapSpec S = new( "ZPM Hub Mk2", CapKind.Energy, "base_anim", "models/pg_props/pg_zpm/pg_zpm_hub.mdl", new[] { "Deactivate ZPM 1", "Deactivate ZPM 2", "Deactivate ZPM 3", "Eject ZPM 1", "Eject ZPM 2", "Eject ZPM 3", "Unhide ZPM Text", "Disable Use", "Disable Sound" }, new[] { "Active", "ZPM Hub %", "ZPM Hub Energy", "ZPM 1 %", "ZPM 2 %", "ZPM 3 %" } );
	protected override CapSpec Spec => S;
	public override string ClassName => "zpmhub";
	public CapZpmhub( WireWorld w ) : base( w ) { }
}
