using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Tools;

public static class ToolsGroupD
{
	public static IEnumerable<Func<WireTool>> All => new Func<WireTool>[]
	{
		
		
		
		
		() => new TextReceiverTool(),
		() => new TextScreenTool(),
		() => new ThrusterTool(),
		() => new TrailTool(),
		() => new TriggerTool(),
		
		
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
