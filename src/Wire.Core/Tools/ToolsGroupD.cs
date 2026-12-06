using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Tools;

public static class ToolsGroupD
{
	public static IEnumerable<Func<WireTool>> All => new Func<WireTool>[]
	{
		() => new SoundEmitterTool(),
		() => new SpawnerTool(),
		() => new SpeedometerTool(),
		() => new TargetFinderTool(),
		() => new TeleporterTool(),
		() => new TextEntryTool(),
		() => new TextReceiverTool(),
		() => new TextScreenTool(),
		() => new ThrusterTool(),
		() => new TrailTool(),
		() => new TriggerTool(),
		() => new TurretTool(),
		() => new TwoWayRadioTool(),
		() => new UserTool(),
		() => new VehicleTool(),
		() => new WaterSensorTool(),
		() => new WaypointTool(),
		() => new WeightTool(),
		() => new WheelTool(),
		() => new ValueTool(),
		() => new HddTool(),
	};
}

/// <summary>
/// Facilities some group D tools need beyond <see cref="IToolEnv"/> (kept apart so the shared interface stays untouched);
/// a host that supports the wheel and constant value tools implements it next to IToolEnv.
/// </summary>
public interface IToolEnvGroupD
{
	/// <summary>constraint.Motor(wheel, target, 0, bone, lpos1, lpos2, friction, torque, forcetime, nocollide, false, ply, forcelimit): the motor and its axis; null when it failed.</summary>
	WheelMotor? CreateMotor( IGameEntity wheel, IGameEntity? target, int bone, Vec3 lpos1, Vec3 lpos2, double friction, double torque, double forcetime, double nocollide, double forcelimit );
	/// <summary>ply:AddCleanup(type, constraint entity).</summary>
	void AddCleanup( string type, IGameConstraint constraint );
	/// <summary>owner:DeleteOnRemove(dependent).</summary>
	void DeleteOnRemove( IGameEntity owner, IGameEntity dependent );
	/// <summary>net.Start("wire_value_values") ... net.Send(ply): the (already clamped) values to the tool owner's client.</summary>
	void SendValues( IReadOnlyList<ValueEntry> values );
}

/// <summary>What constraint.Motor returns: the motor ("constraint"), the axis and the motor's direction field.</summary>
public sealed record WheelMotor( IWireMotorConstraint Motor, IGameConstraint Axis, int Direction );

/// <summary>Base of the group D tools: finds the wire device an engine entity carries.</summary>
public abstract class GroupDTool : WireTool
{
	protected T? Node<T>( IGameEntity? e ) where T : WireNode => e == null ? null : Env.World.GameOrEmpty.NodeOf( e ) as T;
	protected static bool IsClass( IGameEntity? e, string cls ) => e is { IsValid: true } && e.ClassName == cls;
}

/// <summary>wire_soundemitter (lua/wire/stools/soundemitter.lua). The right click only opens the client's sound browser.</summary>
public sealed class SoundEmitterTool : WireTool
{
	public override string ToolName => "soundemitter";
	public override string DisplayName => "Sound Emitter";
	public override string WireClass => "gmod_wire_soundemitter";
	public override string PluralName => "Sound Emitters";
	public override string Category => "Other/Sound";
	public override int MaxDefault => 10;
	public override string? RightHelp => "Open Sound Browser";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/cheeze/wires/speaker.mdl", ["sound"] = "synth/square.wav",
	};
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object> { ["sound"] = Info( "sound" ) };
}

/// <summary>wire_speedometer (lua/wire/stools/speedometer.lua)</summary>
public sealed class SpeedometerTool : WireTool
{
	public override string ToolName => "speedometer";
	public override string DisplayName => "Speedometer";
	public override string WireClass => "gmod_wire_speedometer";
	public override string PluralName => "Speedometers";
	public override string Category => "Detection";
	public override int MaxDefault => 10;
	public override string FallbackModel => "models/jaanus/wiretool/wiretool_speed.mdl";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["xyz_mode"] = "0", ["angvel"] = "0" };
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		// return tobool(xyz_mode), tobool(angvel): ent:Setup's arguments, keyed by the names duplicator.RegisterEntityClass gives them
		["z_only"] = Flag( "xyz_mode" ), ["AngVel"] = Flag( "angvel" ),
	};
}

/// <summary>wire_target_finder (lua/wire/stools/target_finder.lua)</summary>
public sealed class TargetFinderTool : WireTool
{
	public override string ToolName => "target_finder";
	public override string DisplayName => "Target Finder";
	public override string WireClass => "gmod_wire_target_finder";
	public override string PluralName => "Target Finders";
	public override string Category => "Detection/Beacon";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/beer/wiremod/targetfinder.mdl", ["modelsize"] = "", ["minrange"] = "1", ["maxrange"] = "1000", ["players"] = "0",
		["npcs"] = "1", ["npcname"] = "", ["beacons"] = "0", ["hoverballs"] = "0", ["thrusters"] = "0", ["props"] = "0", ["propmodel"] = "",
		["vehicles"] = "0", ["playername"] = "", ["steamname"] = "", ["colorcheck"] = "0", ["colortarget"] = "0", ["pcolR"] = "255",
		["pcolG"] = "255", ["pcolB"] = "255", ["pcolA"] = "255", ["casesen"] = "0", ["rpgs"] = "0", ["painttarget"] = "1", ["maxtargets"] = "1",
		["maxbogeys"] = "1", ["notargetowner"] = "0", ["notownersstuff"] = "0", ["entityfil"] = "", ["checkbuddylist"] = "0", ["onbuddylist"] = "0",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["range"] = Num( "maxrange" ), ["players"] = Flag( "players" ), ["npcs"] = Flag( "npcs" ), ["npcname"] = Info( "npcname" ),
		["beacons"] = Flag( "beacons" ), ["hoverballs"] = Flag( "hoverballs" ), ["thrusters"] = Flag( "thrusters" ), ["props"] = Flag( "props" ),
		["propmodel"] = Info( "propmodel" ), ["vehicles"] = Flag( "vehicles" ), ["playername"] = Info( "playername" ), ["casesen"] = Flag( "casesen" ),
		["rpgs"] = Flag( "rpgs" ), ["painttarget"] = Flag( "painttarget" ), ["minrange"] = Num( "minrange" ), ["maxtargets"] = Num( "maxtargets" ),
		["maxbogeys"] = Num( "maxbogeys" ), ["notargetowner"] = Flag( "notargetowner" ), ["entity"] = Info( "entityfil" ),
		["notownersstuff"] = Flag( "notownersstuff" ), ["steamname"] = Info( "steamname" ), ["colorcheck"] = Flag( "colorcheck" ),
		["colortarget"] = Flag( "colortarget" ), ["pcolR"] = Num( "pcolR" ), ["pcolG"] = Num( "pcolG" ), ["pcolB"] = Num( "pcolB" ),
		["pcolA"] = Num( "pcolA" ), ["checkbuddylist"] = Flag( "checkbuddylist" ), ["onbuddylist"] = Flag( "onbuddylist" ),
	};

	/// <summary>Reload: the entity filter becomes the class of the entity looked at ("" for none).</summary>
	public override bool Reload( TraceResult trace )
	{
		Env.SetConVar( "wire_target_finder_entityfil", trace.Entity is { IsValid: true } e ? e.ClassName : "" );
		return true;
	}
}

/// <summary>wire_teleporter (lua/wire/stools/teleporter.lua)</summary>
public sealed class TeleporterTool : WireTool
{
	public override string ToolName => "teleporter";
	public override string DisplayName => "Teleporter";
	public override string WireClass => "gmod_wire_teleporter";
	public override string PluralName => "Teleporters";
	public override string Category => "Physics";
	public override int MaxDefault => 3;
	public override string? ReloadHelp => "Copy model";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/props_c17/utilityconducter001.mdl", ["sounds"] = "1", ["effects"] = "1",
	};
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["UseSounds"] = Flag( "sounds" ), ["UseEffects"] = Flag( "effects" ),
	};

	public override bool Reload( TraceResult trace )
	{
		if ( trace.Entity is not { IsValid: true } e ) return false;
		Owner.ChatPrint( "Teleporter model set to: " + e.GetModel() );
		return true;
	}
}

/// <summary>wire_textentry (lua/wire/stools/textentry.lua): links to a vehicle (SetupLinking(true, "vehicle")).</summary>
public sealed class TextEntryTool : GroupDTool
{
	public override string ToolName => "textentry";
	public override string DisplayName => "Text Entry";
	public override string WireClass => "gmod_wire_textentry";
	public override string PluralName => "Text Entries";
	public override string Category => "Input, Output/Keyboard Interaction";
	public override bool? SingleLink => true;
	public override string LinkedName => "vehicle";
	public override string? RightHelp => "Select a " + DisplayName + " to link";
	public override string? ReloadHelp => "Unlink everything from a " + DisplayName;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/beer/wiremod/keyboard.mdl", ["hold"] = "1", ["disableuse"] = "1",
	};
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["hold"] = Num( "hold" ), ["disableuse"] = Num( "disableuse" ),
	};

	protected override (bool Ok, string? Error) Link( IGameEntity controller, IGameEntity target )
		=> Node<WireTextEntry>( controller )?.LinkEnt( target ) ?? (false, "That entity cannot be linked");
	protected override (bool Ok, string? Error) Unlink( IGameEntity controller, IGameEntity target )
		=> Node<WireTextEntry>( controller )?.UnlinkEnt( target ) ?? (false, null);
	protected override bool ClearEntities( IGameEntity controller )
	{
		if ( Node<WireTextEntry>( controller ) is not { } d ) return false;
		d.ClearEntities();
		return true;
	}
}

/// <summary>wire_thruster (lua/wire/stools/thruster.lua)</summary>
public sealed class ThrusterTool : WireTool
{
	public override string ToolName => "thruster";
	public override string DisplayName => "Thruster";
	public override string WireClass => "gmod_wire_thruster";
	public override string PluralName => "Thrusters";
	public override string Category => "Physics/Force";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["force"] = "1500", ["force_min"] = "0", ["force_max"] = "10000", ["model"] = "models/props_c17/lampShade001a.mdl", ["bidir"] = "1",
		["soundname"] = "", ["oweffect"] = "fire", ["uweffect"] = "same", ["owater"] = "1", ["uwater"] = "1",
	};
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["force"] = Num( "force" ), ["force_min"] = Num( "force_min" ), ["force_max"] = Num( "force_max" ), ["oweffect"] = Info( "oweffect" ),
		["uweffect"] = Info( "uweffect" ), ["owater"] = Flag( "owater" ), ["uwater"] = Flag( "uwater" ), ["bidir"] = Flag( "bidir" ),
		["soundname"] = Info( "soundname" ),
	};
}

/// <summary>wire_trail (lua/wire/stools/trail.lua)</summary>
public sealed class TrailTool : WireTool
{
	public override string ToolName => "trail";
	public override string DisplayName => "Trail";
	public override string WireClass => "gmod_wire_trail";
	public override string PluralName => "Trails";
	public override string Category => "Visuals";
	public override string FallbackModel => "models/jaanus/wiretool/wiretool_range.mdl";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["material"] = "" };
	/// <summary>{ Material = GetClientInfo("material") } (GetClientInfo takes no default).</summary>
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object> { ["Material"] = Info( "material" ) };
}

/// <summary>wire_trigger (lua/wire/stools/trigger.lua). The right click copies the settings on the client only.</summary>
public sealed class TriggerTool : WireTool
{
	public override string ToolName => "trigger";
	public override string DisplayName => "Trigger";
	public override string WireClass => "gmod_wire_trigger";
	public override string PluralName => "Triggers";
	public override string Category => "Detection";
	public override int MaxDefault => 64;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_siren.mdl", ["filter"] = "0", ["owneronly"] = "0", ["sizex"] = "64", ["sizey"] = "64",
		["sizez"] = "64", ["offsetx"] = "0", ["offsety"] = "0", ["offsetz"] = "0",
	};
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["model"] = Info( "model" ), ["filter"] = Num( "filter" ), ["owneronly"] = Num( "owneronly" ), ["sizex"] = Num( "sizex" ),
		["sizey"] = Num( "sizey" ), ["sizez"] = Num( "sizez" ), ["offsetx"] = Num( "offsetx" ), ["offsety"] = Num( "offsety" ),
		["offsetz"] = Num( "offsetz" ),
	};
}

/// <summary>wire_turret (lua/wire/stools/turret.lua)</summary>
public sealed class TurretTool : WireTool
{
	public override string ToolName => "turret";
	public override string DisplayName => "Turret";
	public override string WireClass => "gmod_wire_turret";
	public override string PluralName => "Turrets";
	public override string Category => "Other";
	public override Ang? GhostAngle => new Ang( -90, 0, 0 );
	protected override double? GetGhostMin( Vec3 min, TraceResult trace ) => -2;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["delay"] = "0.05", ["force"] = "1", ["sound"] = "", ["damage"] = "10", ["spread"] = "0", ["numbullets"] = "1", ["automatic"] = "1",
		["tracer"] = "Tracer", ["tracernum"] = "1", ["model"] = "models/weapons/w_smg1.mdl",
	};
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["delay"] = Num( "delay" ), ["damage"] = Num( "damage" ), ["force"] = Num( "force" ), ["sound"] = Info( "sound" ),
		["numbullets"] = Num( "numbullets" ), ["spread"] = Num( "spread" ), ["tracer"] = Info( "tracer" ), ["tracernum"] = Num( "tracernum" ),
	};
}

/// <summary>wire_twoway_radio (lua/wire/stools/twoway_radio.lua): pairs two radios (SetupLinking(true, "two-way radio")).</summary>
public sealed class TwoWayRadioTool : GroupDTool
{
	public override string ToolName => "twoway_radio";
	public override string DisplayName => "Two-way Radio";
	public override string WireClass => "gmod_wire_twoway_radio";
	public override string PluralName => "Two-way Radios";
	public override string Category => "Input, Output/Data Transfer";
	public override bool? SingleLink => true;
	public override string LinkedName => "two-way radio";
	public override string? RightHelp => "Select a " + DisplayName + " to link";
	public override string? ReloadHelp => "Unlink everything from a " + DisplayName;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["model"] = "models/props_lab/binderblue.mdl" };

	protected override (bool Ok, string? Error) Link( IGameEntity controller, IGameEntity target )
		=> (Env.LookupDevice( controller ) as WireEntDevice)?.CallLink( "LinkEnt", target ) ?? (false, "That entity cannot be linked");
	protected override (bool Ok, string? Error) Unlink( IGameEntity controller, IGameEntity target )
		=> ((Env.LookupDevice( controller ) as WireEntDevice)?.CallLink( "UnlinkEnt", null )?.Ok ?? false, null);
	protected override void UnlinkAll( IGameEntity controller ) => (Env.LookupDevice( controller ) as WireEntDevice)?.CallLink( "UnlinkEnt", null );
}

/// <summary>wire_user (lua/wire/stools/user.lua)</summary>
public sealed class UserTool : WireTool
{
	public override string ToolName => "user";
	public override string DisplayName => "User";
	public override string WireClass => "gmod_wire_user";
	public override string PluralName => "Users";
	public override string Category => "Other";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_siren.mdl", ["range"] = "200",
	};
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object> { ["Range"] = Num( "range" ) };
}

/// <summary>wire_vehicle (lua/wire/stools/vehicle.lua): links to a vehicle (SetupLinking(true, "vehicle")).</summary>
public sealed class VehicleTool : GroupDTool
{
	public override string ToolName => "vehicle";
	public override string DisplayName => "Vehicle Controller";
	public override string WireClass => "gmod_wire_vehicle";
	public override string PluralName => "Vehicle Controllers";
	public override string Category => "Vehicle Control";
	public override bool? SingleLink => true;
	public override string LinkedName => "vehicle";
	public override string? RightHelp => "Select a " + DisplayName + " to link";
	public override string? ReloadHelp => "Unlink everything from a " + DisplayName;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["model"] = "models/jaanus/wiretool/wiretool_siren.mdl" };

	protected override (bool Ok, string? Error) Link( IGameEntity controller, IGameEntity target )
		=> Node<WireVehicle>( controller )?.LinkEnt( target ) ?? (false, "That entity cannot be linked");
	protected override (bool Ok, string? Error) Unlink( IGameEntity controller, IGameEntity target )
		=> (Node<WireVehicle>( controller )?.UnlinkEnt() ?? false, null);
	protected override void UnlinkAll( IGameEntity controller ) => Node<WireVehicle>( controller )?.UnlinkEnt();
}

/// <summary>wire_watersensor (lua/wire/stools/watersensor.lua)</summary>
public sealed class WaterSensorTool : WireTool
{
	public override string ToolName => "watersensor";
	public override string DisplayName => "Water Sensor";
	public override string WireClass => "gmod_wire_watersensor";
	public override string PluralName => "Water Sensors";
	public override string Category => "Detection";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/beer/wiremod/watersensor.mdl", ["modelsize"] = "",
	};
}

/// <summary>wire_weight (lua/wire/stools/weight.lua): GetConVars returns nothing; reload copies the model. Lua also lists "Detection" as a second menu category.</summary>
public sealed class WeightTool : WireTool
{
	public override string ToolName => "weight";
	public override string DisplayName => "Weight (Adjustable)";
	public override string WireClass => "gmod_wire_weight";
	public override string PluralName => "Adjustable Weights";
	public override string Category => "Physics";
	public override IReadOnlyList<string>? MultiCategories => new[] { "Detection" };
	public override bool ReloadSetsModel => true;
	public override string? ReloadHelp => "Copy model";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["model"] = "models/props_interiors/pot01a.mdl" };
}

/// <summary>wire_hdd (lua/wire/stools/hdd.lua). The upload/download console commands in the file are commented out upstream.</summary>
public sealed class HddTool : WireTool
{
	public override string ToolName => "hdd";
	public override string DisplayName => "Memory - Flash EEPROM";
	public override string WireClass => "gmod_wire_hdd";
	public override string PluralName => "Flash EEPROMs";
	public override string Category => "Advanced";
	public override string? LeftHelp => "Create/Update flash memory";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_gate.mdl", ["driveid"] = "0", ["client_driveid"] = "0", ["drivecap"] = "128",
		["packet_bandwidth"] = "100", ["packet_rate"] = "0.4",
	};
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["DriveID"] = Num( "driveid" ), ["DriveCap"] = Num( "drivecap" ),
	};
}
