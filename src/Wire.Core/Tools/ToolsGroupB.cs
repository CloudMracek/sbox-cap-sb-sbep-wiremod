using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Tools;

public static class ToolsGroupB
{
	public static IEnumerable<Func<WireTool>> All => new Func<WireTool>[]
	{
		() => new EyePodTool(),
		() => new ForcerTool(),
		() => new FriendsListTool(),
		() => new FxEmitterTool(),
		() => new GrabberTool(),
		() => new GraphicsTabletTool(),
		() => new HoloEmitterTool(),
		() => new HoloGridTool(),
		() => new HoverballTool(),
		() => new IgniterTool(),
		() => new IndicatorTool(),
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

