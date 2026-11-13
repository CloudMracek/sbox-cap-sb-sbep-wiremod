using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;

namespace Wire.Tools;

/// <summary>
/// wire_friendslist (lua/wire/stools/friendslist.lua). The "wire_friendslist" net message is modelled by <see cref="ReceiveFriends"/> (client to server)
/// and <see cref="SendToClient"/> (server to client); the per player table lives in the world's globals (WireLib.RegisterPlayerTable).
/// </summary>
public sealed class FriendsListTool : WireTool
{
	public override string ToolName => "friendslist";
	public override string DisplayName => "Friends List";
	public override string WireClass => "gmod_wire_friendslist";
	public override string PluralName => "Friends Lists";
	public override string Category => "Input, Output";
	public override int MaxDefault => 8;
	public override string? RightHelp => "Copy settings";
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string>
	{
		["model"] = "models/kobilica/value.mdl", ["save_on_entity"] = "0", ["sync_with_steam"] = "0", ["sync_with_cppi"] = "0",
	};

	/// <summary>net.Start("wire_friendslist") + netWriteValues + net.Send(owner): the steam ids (each cut to 32 characters).</summary>
	public event Action<IReadOnlyList<string>>? SendToClient;

	const string GlobalKey = "wire_friendslist_players";
	Dictionary<int, IReadOnlyList<string>> Friends
	{
		get
		{
			if ( !Env.World.Globals.TryGetValue( GlobalKey, out var t ) ) Env.World.Globals[GlobalKey] = t = new Dictionary<int, IReadOnlyList<string>>();
			return (Dictionary<int, IReadOnlyList<string>>)t;
		}
	}

	/// <summary>friends[ply] or {}.</summary>
	public IReadOnlyList<string> FriendsOf( IGamePlayer ply ) => Friends.TryGetValue( ply.EntIndex, out var f ) ? f : Array.Empty<string>();

	/// <summary>netReadValues: each string cut to 32 characters, reading stops once more than 32 * 2^11 bytes came in.</summary>
	public static List<string> ReadValues( IEnumerable<string> raw )
	{
		var t = new List<string>();
		double bytes = 0;
		foreach ( var s in raw )
		{
			bytes += s.Length;
			t.Add( s.Length > 32 ? s.Substring( 0, 32 ) : s );
			if ( bytes > 32 * 2048.0 ) return t;
		}
		return t;
	}

	/// <summary>net.Receive("wire_friendslist") on the server: stores the player's list and updates their friends list entities.</summary>
	public void ReceiveFriends( IGamePlayer ply, IEnumerable<string> raw )
	{
		var list = ReadValues( raw );
		Friends[ply.EntIndex] = list;
		foreach ( var node in Env.World.Nodes.ToList() )
			if ( node is WireFriendsList fl && fl.GetPlayer() is { } p && p.EntIndex == ply.EntIndex ) fl.UpdateFriendslist( list );
	}

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["save_on_entity"] = Num( "save_on_entity" ) != 0, ["steamids"] = string.Join( "\n", FriendsOf( Owner ) ),
		["sync_with_steam"] = Num( "sync_with_steam" ) != 0, ["sync_with_cppi"] = Num( "sync_with_cppi" ) != 0,
	};

	/// <summary>The OnEntityCreated hook ("wait for wire to set the GetPlayer variable") for the entities this tool makes.</summary>
	protected override IGameEntity? MakeEnt( string model, Ang ang, TraceResult trace )
	{
		var ent = base.MakeEnt( model, ang, trace );
		if ( ent != null )
		{
			var world = Env.World;
			world.Timers.Simple( 0, () =>
			{
				if ( ent.IsValid && world.Game?.NodeOf( ent ) is WireFriendsList fl )
					fl.UpdateFriendslist( fl.GetPlayer() is { } p && Friends.TryGetValue( p.EntIndex, out var f ) ? f : Array.Empty<string>() );
			} );
		}
		return ent;
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( !CheckHitOwnClass( trace ) ) return false;
		var fl = GB.Dev<WireFriendsList>( Env, trace.Entity );
		var ids = fl?.SteamIds ?? Array.Empty<string>();
		Friends[Owner.EntIndex] = ids;
		SendToClient?.Invoke( ids.Select( s => s.Length > 32 ? s.Substring( 0, 32 ) : s ).ToList() );
		// the server half returns nothing, the predicted client half returns true: the click counts as handled
		return true;
	}
}

/// <summary>wire_fx_emitter (lua/wire/stools/fx_emitter.lua)</summary>
public sealed class FxEmitterTool : WireTool
{
	public override string ToolName => "fx_emitter";
	public override string DisplayName => "FX Emitter";
	public override string WireClass => "gmod_wire_fx_emitter";
	public override string PluralName => "FX Emitters";
	public override string Category => "Visuals";
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string>
	{
		["model"] = "models/props_lab/tpplug.mdl", ["Effect"] = "sparks", ["Delay"] = "0.07", ["weld"] = "1", ["createflat"] = "1",
	};
	public override char? GhostMin => 'y';

	/// <summary>ComboBox_Wire_FX_Emitter_Options: the effects of wire/fx_emitter_default.lua in registration order (index 1..11).</summary>
	public static readonly string[] Effects =
	{
		"small_sparks", "sparks", "muzzle", "muzzlebig", "bloodimpact", "striderblood", "shotgun shell", "rifle shell", "pistol shell", "metalsparks", "glassimpact",
	};

	public override IReadOnlyDictionary<string, object> GetConVars()
	{
		var r = new Dictionary<string, object> { ["delay"] = Math.Clamp( Num( "Delay" ), 0.05, 20 ) };
		int i = Array.IndexOf( Effects, Info( "Effect" ) );
		if ( i >= 0 ) r["effect"] = (double)(i + 1); // an unknown name is nil in the Lua
		return r;
	}
}

/// <summary>wire_gimbal (lua/wire/stools/gimbal.lua)</summary>
public sealed class GimbalTool : WireTool
{
	public override string ToolName => "gimbal";
	public override string DisplayName => "Gimbal (Facer)";
	public override string WireClass => "gmod_wire_gimbal";
	public override string PluralName => "Gimbals";
	public override string Category => "Physics";
	public override int MaxDefault => 8;
	public override bool ReloadSetsModel => true;
	public override string? LeftHelp => "Create/Update Gimbal";
	public override string? ReloadHelp => "Copy model";
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string> { ["model"] = "models/props_c17/canister01a.mdl" };
}

/// <summary>wire_gps (lua/wire/stools/gps.lua)</summary>
public sealed class GpsTool : WireTool
{
	public override string ToolName => "gps";
	public override string DisplayName => "GPS";
	public override string WireClass => "gmod_wire_gps";
	public override string PluralName => "GPSs";
	public override string Category => "Detection";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string> { ["model"] = "models/beer/wiremod/gps.mdl", ["modelsize"] = "" };
}

/// <summary>wire_gpulib_switcher (lua/wire/stools/gpulib_switcher.lua)</summary>
public sealed class GpuLibSwitcherTool : LinkToolB
{
	public override string ToolName => "gpulib_switcher";
	public override string DisplayName => "GPULib Switcher";
	public override string WireClass => "gmod_wire_gpulib_controller";
	public override string PluralName => "GPULib Switchers";
	public override string Category => "Visuals";
	public override bool NoLeftOnClass => true;
	public override IReadOnlyDictionary<string, string> ClientConVar => GB.SirenModel;
	public override bool? SingleLink => true;
	public override string LinkedName => "screen";

	protected override (bool Ok, string? Error) Link( IGameEntity controller, IGameEntity target ) => Dev<WireGpuLibController>( controller )?.LinkEnt( target ) ?? (false, null);
	protected override (bool Ok, string? Error) Unlink( IGameEntity controller, IGameEntity target ) => (Dev<WireGpuLibController>( controller )?.UnlinkEnt() ?? false, null);
	protected override void UnlinkAll( IGameEntity controller ) => Dev<WireGpuLibController>( controller )?.UnlinkEnt();
}

/// <summary>wire_grabber (lua/wire/stools/grabber.lua)</summary>
public sealed class GrabberTool : LinkToolB
{
	public override string ToolName => "grabber";
	public override string DisplayName => "Grabber";
	public override string WireClass => "gmod_wire_grabber";
	public override string PluralName => "Grabbers";
	public override string Category => "Physics/Constraints";
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_range.mdl", ["Range"] = "100", ["Gravity"] = "1",
	};
	public override bool? SingleLink => true;
	public override string LinkedName => "prop";

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object> { ["Range"] = Num( "Range" ), ["Gravity"] = Num( "Gravity" ) != 0 };

	protected override double? GetGhostMin( Vec3 min, TraceResult trace )
		=> GetModel() == "models/jaanus/wiretool/wiretool_grabber_forcer.mdl" ? min.Z + 20 : min.Z;

	protected override (bool Ok, string? Error) Link( IGameEntity controller, IGameEntity target ) => (Dev<WireGrabber>( controller )?.LinkEnt( target ) ?? false, null);
	protected override (bool Ok, string? Error) Unlink( IGameEntity controller, IGameEntity target ) => (Dev<WireGrabber>( controller )?.UnlinkEnt() ?? false, null);
	protected override void UnlinkAll( IGameEntity controller ) => Dev<WireGrabber>( controller )?.UnlinkEnt();
}

/// <summary>wire_graphics_tablet (lua/wire/stools/graphics_tablet.lua)</summary>
public sealed class GraphicsTabletTool : WireTool
{
	public override string ToolName => "graphics_tablet";
	public override string DisplayName => "Graphics Tablet";
	public override string WireClass => "gmod_wire_graphics_tablet";
	public override string PluralName => "Graphics Tablet";
	public override string Category => "Input, Output/Mouse Interaction";
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string>
	{
		["model"] = "models/kobilica/wiremonitorbig.mdl", ["outmode"] = "0", ["createflat"] = "1", ["draw_background"] = "1",
	};

	public override IReadOnlyDictionary<string, object> GetDataTables() => new Dictionary<string, object>
	{
		["DrawBackground"] = Num( "draw_background" ) != 0, ["CursorMode"] = Num( "outmode" ) != 0,
	};
}

/// <summary>wire_gyroscope (lua/wire/stools/gyroscope.lua)</summary>
public sealed class GyroscopeTool : WireTool
{
	public override string ToolName => "gyroscope";
	public override string DisplayName => "Gyroscope";
	public override string WireClass => "gmod_wire_gyroscope";
	public override string PluralName => "Gyroscopes";
	public override string Category => "Detection";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string> { ["model"] = "models/bull/various/gyroscope.mdl", ["out180"] = "0" };

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object> { ["out180"] = Num( "out180" ) != 0 };
}

/// <summary>wire_holoemitter (lua/wire/stools/holoemitter.lua)</summary>
public sealed class HoloEmitterTool : WireTool
{
	public override string ToolName => "holoemitter";
	public override string DisplayName => "HoloEmitter";
	public override string WireClass => "gmod_wire_holoemitter";
	public override string PluralName => "HoloEmitters";
	public override string Category => "Visuals/Holographic";
	public override int MaxDefault => 10;
	public override string? LeftHelp => "Create emitter";
	public override string? RightHelp => "Link emitter to any entity (makes it draw local to that entity instead)";
	public override string? ReloadHelp => "Cancel linking";
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string> { ["model"] = "models/jaanus/wiretool/wiretool_range.mdl" };

	/// <summary>self.Target: the holoemitter picked by the first right click.</summary>
	public IGameEntity? Target { get; private set; }

	public override bool RightClick( TraceResult trace )
	{
		var ent = trace.Entity;
		if ( Stage == 0 )
		{
			if ( ent != null && ent.ClassName == "gmod_wire_holoemitter" ) { Target = ent; Stage = 1; }
			else { Owner.ChatPrint( "That's not a holoemitter." ); return false; }
		}
		else
		{
			Stage = 0;
			if ( Target is { IsValid: true } target )
			{
				var dev = GB.Dev<WireHoloEmitter>( Env, target );
				if ( ent == null || ReferenceEquals( target, ent ) || target.EntIndex == ent.EntIndex || ent.IsWorld() )
				{
					Owner.ChatPrint( "Holoemitter unlinked." );
					dev?.UnLink();
					return true;
				}
				dev?.Link( ent );
				Owner.ChatPrint( "Holoemitter linked to entity (" + ent + ")" );
			}
		}
		return true;
	}

	public override bool Reload( TraceResult trace )
	{
		if ( Stage == 1 ) { Stage = 0; return false; }
		return false;
	}
}

/// <summary>wire_hologrid (lua/wire/stools/hologrid.lua)</summary>
public sealed class HoloGridTool : WireTool
{
	public override string ToolName => "hologrid";
	public override string DisplayName => "HoloGrid";
	public override string WireClass => "gmod_wire_hologrid";
	public override string PluralName => "HoloGrids";
	public override string Category => "Visuals/Holographic";
	public override string? LeftHelp => "Create grid";
	public override string? RightHelp => "Link HoloGrid with HoloEmitter or reference entity";
	public override string? ReloadHelp => "Unlink HoloEmitter or HoloGrid";
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_siren.mdl", ["usegps"] = "0",
	};

	public IGameEntity? Target { get; private set; }

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object> { ["usegps"] = Num( "usegps" ) != 0 };

	public override bool RightClick( TraceResult trace )
	{
		var ent = trace.Entity;
		if ( Stage == 0 )
		{
			// the Lua checks for a holoemitter here too (it is the holoemitter that gets linked to the grid or entity)
			if ( ent != null && ent.ClassName == "gmod_wire_holoemitter" ) { Target = ent; Stage = 1; }
			else { Owner.ChatPrint( "That's not a holoemitter." ); return false; }
		}
		else
		{
			var dev = GB.Dev<WireHoloEmitter>( Env, Target );
			if ( ent == null || ReferenceEquals( Target, ent ) || (Target != null && Target.EntIndex == ent.EntIndex) || ent.IsWorld() )
			{
				Owner.ChatPrint( "Holoemitter unlinked." );
				dev?.UnLink();
				Stage = 0;
				return true;
			}
			dev?.Link( ent );
			Stage = 0;
			Owner.ChatPrint( "Holoemitter linked to entity (" + ent + ")" );
		}
		return true;
	}

	/// <summary>
	/// The Lua defines "function TOOL.Reload(trace)" with a dot, so its first line indexes the global self and raises an error:
	/// the reload never gets further than that and does nothing.
	/// </summary>
	public override bool Reload( TraceResult trace ) => false;
}

/// <summary>wire_hoverball (lua/wire/stools/hoverball.lua)</summary>
public sealed class HoverballTool : WireTool
{
	public override string ToolName => "hoverball";
	public override string DisplayName => "Hoverball";
	public override string WireClass => "gmod_wire_hoverball";
	public override string PluralName => "Hoverballs";
	public override string Category => "Physics/Force";
	public override int MaxDefault => 30;
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string>
	{
		["model"] = "models/dav0r/hoverball.mdl", ["speed"] = "1", ["resistance"] = "0", ["strength"] = "1", ["starton"] = "1",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["speed"] = Num( "speed" ), ["resistance"] = Math.Clamp( Num( "resistance" ), 0, 20 ), ["strength"] = Math.Clamp( Num( "strength" ), 0.1, 20 ),
		["starton"] = Num( "starton" ) == 1,
	};

	public override Ang GetAngle( TraceResult trace ) => new Ang( 0, 0, 0 );

	protected override double? GetGhostMin( Vec3 min, TraceResult trace ) => trace.Entity != null && trace.Entity.IsWorld() ? -8 : 0;
}
