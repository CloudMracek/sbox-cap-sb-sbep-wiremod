using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Tools;

public static class ToolsGroupB
{
	public static IEnumerable<Func<WireTool>> All => new Func<WireTool>[]
	{
		() => new EmarkerTool(),
		() => new ExitPointTool(),
		() => new ExplosiveTool(),
		() => new ExtBusTool(),
		() => new EyePodTool(),
		() => new ForcerTool(),
		() => new FreezerTool(),
		() => new FriendsListTool(),
		() => new FxEmitterTool(),
		() => new GimbalTool(),
		() => new GpsTool(),
		() => new GpuLibSwitcherTool(),
		() => new GrabberTool(),
		() => new GraphicsTabletTool(),
		() => new GyroscopeTool(),
		() => new HoloEmitterTool(),
		() => new HoloGridTool(),
		() => new HoverballTool(),
		() => new IgniterTool(),
		() => new IndicatorTool(),
		() => new InputTool(),
		() => new InteractivePropTool(),
		() => new KeyboardTool(),
		() => new KeypadTool(),
	};
}

/// <summary>Shared by the SetupLinking tools of group B: the toolgun texts SetupLinking adds, and the device behind an entity.</summary>
public abstract class LinkToolB : WireTool
{
	public override string? RightHelp => "Select a " + DisplayName + " to link";
	public override string? ReloadHelp => "Unlink everything from a " + DisplayName;
	protected T? Dev<T>( IGameEntity e ) where T : class => Env.World.Game?.NodeOf( e ) as T;
}

static class GB
{
	public static T? Dev<T>( IToolEnv env, IGameEntity? e ) where T : class => e == null ? null : env.World.Game?.NodeOf( e ) as T;
	public static readonly IReadOnlyDictionary<string, string> SirenModel = new Dictionary<string, string> { ["model"] = "models/jaanus/wiretool/wiretool_siren.mdl" };
}

/// <summary>wire_emarker (lua/wire/stools/emarker.lua)</summary>
public sealed class EmarkerTool : LinkToolB
{
	public override string ToolName => "emarker";
	public override string DisplayName => "Entity Marker";
	public override string WireClass => "gmod_wire_emarker";
	public override string PluralName => "Entity Markers";
	public override string Category => "Detection";
	public override int MaxDefault => 30;
	public override IReadOnlyDictionary<string, string> ClientConVar => GB.SirenModel;
	public override bool? SingleLink => true;

	protected override (bool Ok, string? Error) Link( IGameEntity controller, IGameEntity target ) => (Dev<WireEntDevice>( controller )?.E2Link( target ) ?? false, null);
	protected override (bool Ok, string? Error) Unlink( IGameEntity controller, IGameEntity target ) => (Dev<WireEntDevice>( controller )?.E2Unlink( target ) ?? false, null);
	protected override void UnlinkAll( IGameEntity controller ) => Dev<WireEntDevice>( controller )?.E2Clear();
}

/// <summary>wire_exit_point (lua/wire/stools/exit_point.lua)</summary>
public sealed class ExitPointTool : LinkToolB
{
	public override string ToolName => "exit_point";
	public override string DisplayName => "Vehicle Exit Point";
	public override string WireClass => "gmod_wire_exit_point";
	public override string PluralName => "Exit Points";
	public override string Category => "Vehicle Control";
	public override int MaxDefault => 6;
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string> { ["model"] = "models/jaanus/wiretool/wiretool_range.mdl" };
	public override bool? SingleLink => false;
	public override string LinkedName => "vehicle";

	protected override (bool Ok, string? Error) Link( IGameEntity controller, IGameEntity target )
	{
		// ENT:LinkEnt returns nothing when the vehicle is already linked: not a success and no message
		var r = Dev<WireExitPoint>( controller )?.LinkEnt( target );
		return r is { } t ? t : (false, null);
	}
	protected override (bool Ok, string? Error) Unlink( IGameEntity controller, IGameEntity target ) => (Dev<WireExitPoint>( controller )?.UnlinkEnt( target ) ?? false, null);
	protected override bool ClearEntities( IGameEntity controller )
	{
		var d = Dev<WireExitPoint>( controller );
		if ( d == null ) return false;
		d.ClearEntities();
		return true;
	}
}

/// <summary>wire_explosive (lua/wire/stools/explosive.lua)</summary>
public sealed class ExplosiveTool : WireTool
{
	public override string ToolName => "explosive";
	public override string DisplayName => "Explosive";
	public override string WireClass => "gmod_wire_explosive";
	public override string PluralName => "Explosives";
	public override string Category => "Physics";
	public override int MaxDefault => 10;
	public override bool ReloadSetsModel => true;
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string>
	{
		["model"] = "models/props_c17/oildrum001_explosive.mdl", ["effect"] = "Explosion", ["trigger"] = "1", ["damage"] = "200", ["radius"] = "300",
		["removeafter"] = "0", ["affectother"] = "0", ["notaffected"] = "0", ["delaytime"] = "0", ["delayreloadtime"] = "0", ["maxhealth"] = "100",
		["bulletproof"] = "0", ["explosionproof"] = "0", ["explodeatzero"] = "1", ["resetatexplode"] = "1", ["fireeffect"] = "1", ["coloreffect"] = "1",
		["invisibleatzero"] = "0",
	};

	// "fallproof" is read by the Lua but has no ClientConVar: GetInfoNum of an unknown convar is 0
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["key"] = Num( "trigger" ), ["damage"] = Num( "damage" ), ["delaytime"] = Num( "delaytime" ), ["removeafter"] = Num( "removeafter" ) != 0,
		["radius"] = Num( "radius" ), ["affectother"] = Num( "affectother" ) != 0, ["notaffected"] = Num( "notaffected" ) != 0,
		["delayreloadtime"] = Num( "delayreloadtime" ), ["maxhealth"] = Num( "maxhealth" ), ["bulletproof"] = Num( "bulletproof" ) != 0,
		["explosionproof"] = Num( "explosionproof" ) != 0, ["fallproof"] = Num( "fallproof" ) != 0, ["explodeatzero"] = Num( "explodeatzero" ) != 0,
		["resetatexplode"] = Num( "resetatexplode" ) != 0, ["fireeffect"] = Num( "fireeffect" ) != 0, ["coloreffect"] = Num( "coloreffect" ) != 0,
		["invisibleatzero"] = Num( "invisibleatzero" ) != 0,
	};
}

/// <summary>wire_extbus (lua/wire/stools/extbus.lua)</summary>
public sealed class ExtBusTool : WireTool
{
	public override string ToolName => "extbus";
	public override string DisplayName => "Data - Extended Bus";
	public override string WireClass => "gmod_wire_extbus";
	public override string PluralName => "Extended Buses";
	public override string Category => "Advanced";
	public override string? LeftHelp => "Create/Update extended bus";
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string> { ["model"] = "models/jaanus/wiretool/wiretool_gate.mdl" };
}

/// <summary>wire_eyepod (lua/wire/stools/eyepod.lua)</summary>
public sealed class EyePodTool : LinkToolB
{
	public override string ToolName => "eyepod";
	public override string DisplayName => "Eye Pod";
	public override string WireClass => "gmod_wire_eyepod";
	public override string PluralName => "Eye Pods";
	public override string Category => "Vehicle Control";
	public override int MaxDefault => 15;
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_siren.mdl", ["DefaultToZero"] = "1", ["CumulativeOutput"] = "0",
		["XMin"] = "0", ["XMax"] = "0", ["YMin"] = "0", ["YMax"] = "0",
	};
	public override bool? SingleLink => true;
	public override string LinkedName => "eyepod";

	static Dictionary<string, object> Values( double dz, double show, double xmin, double xmax, double ymin, double ymax, double cx, double cy ) => new()
	{
		["DefaultToZero"] = dz, ["ShowRateOfChange"] = show, ["ClampXMin"] = xmin, ["ClampXMax"] = xmax, ["ClampYMin"] = ymin, ["ClampYMax"] = ymax,
		["ClampX"] = cx, ["ClampY"] = cy,
	};

	public override IReadOnlyDictionary<string, object> GetConVars()
	{
		double defaultToZero = Num( "DefaultToZero" );
		double cumulative = Num( "CumulativeOutput" );
		double showRateOfChange = cumulative != 0 ? 0 : 1;
		if ( showRateOfChange == 1 ) defaultToZero = 1;
		double xmin = Num( "XMin" ), xmax = Num( "XMax" ), ymin = Num( "YMin" ), ymax = Num( "YMax" );
		double clampX, clampY;
		if ( (xmin != 0 || xmax != 0) && (ymin != 0 || ymax != 0) && xmin != xmax && ymin != ymax && xmin < xmax && ymin < ymax )
		{
			clampX = 1; clampY = 1;
		}
		else if ( (xmin == 0 && xmax == 0) || (ymin == 0 || ymax == 0) )
		{
			if ( xmin == 0 && xmax == 0 && (ymin != 0 || ymax != 0) ) { clampX = 0; clampY = 1; }
			else if ( ymin == 0 && ymax == 0 && (xmin != 0 || xmax != 0) ) { clampX = 1; clampY = 0; }
			else { clampX = 0; clampY = 0; }
		}
		else
		{
			Env.Notify( "Invalid Clamping of Wire EyePod Values!", 1, 5 );
			return Values( 1, 0, 0, 0, 0, 0, 0, 0 );
		}
		return Values( defaultToZero, showRateOfChange, xmin, xmax, ymin, ymax, clampX, clampY );
	}

	protected override (bool Ok, string? Error) Link( IGameEntity controller, IGameEntity target ) => Dev<WireEyePod>( controller )?.LinkEnt( target ) ?? (false, null);
	protected override (bool Ok, string? Error) Unlink( IGameEntity controller, IGameEntity target ) => (Dev<WireEyePod>( controller )?.UnlinkEnt() ?? false, null);
	protected override void UnlinkAll( IGameEntity controller ) => Dev<WireEyePod>( controller )?.UnlinkEnt();
}

/// <summary>wire_forcer (lua/wire/stools/forcer.lua)</summary>
public sealed class ForcerTool : WireTool
{
	public override string ToolName => "forcer";
	public override string DisplayName => "Forcer";
	public override string WireClass => "gmod_wire_forcer";
	public override string PluralName => "Forcers";
	public override string Category => "Physics/Force";
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string>
	{
		["multiplier"] = "1", ["length"] = "100", ["beam"] = "1", ["reaction"] = "0", ["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["Force"] = Num( "multiplier" ), ["Length"] = Num( "length" ), ["ShowBeam"] = Num( "beam" ) == 1, ["Reaction"] = Num( "reaction" ) == 1,
	};

	protected override double? GetGhostMin( Vec3 min, TraceResult trace )
		=> GetModel() == "models/jaanus/wiretool/wiretool_grabber_forcer.mdl" ? min.Z + 20 : min.Z;
}

/// <summary>wire_freezer (lua/wire/stools/freezer.lua)</summary>
public sealed class FreezerTool : LinkToolB
{
	public override string ToolName => "freezer";
	public override string DisplayName => "Freezer";
	public override string WireClass => "gmod_wire_freezer";
	public override string PluralName => "Freezers";
	public override string Category => "Physics/Constraints";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => GB.SirenModel;
	public override bool? SingleLink => false;

	protected override (bool Ok, string? Error) Link( IGameEntity controller, IGameEntity target ) => (Dev<WireFreezer>( controller )?.LinkEnt( target ) ?? false, null);
	protected override (bool Ok, string? Error) Unlink( IGameEntity controller, IGameEntity target ) => (Dev<WireFreezer>( controller )?.UnlinkEnt( target ) ?? false, null);
	protected override bool ClearEntities( IGameEntity controller )
	{
		var d = Dev<WireFreezer>( controller );
		if ( d == null ) return false;
		d.ClearEntities();
		return true;
	}
}
