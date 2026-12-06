using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Tools;

/// <summary>Shared helpers of the group A tool files.</summary>
static class GroupAHelp
{
	/// <summary>math.Clamp(v, lo, hi).</summary>
	public static double Clamp( double v, double lo, double hi ) => Math.Min( Math.Max( v, lo ), hi );
}

/// <summary>wire_7seg (lua/wire/stools/7seg.lua): seven welded indicators; approximation: the DeleteOnRemove chain and the WireName of each segment are not made.</summary>
public sealed class SevenSegTool : WireTool
{
	public override string ToolName => "7seg";
	public override string DisplayName => "7 Segment Display";
	public override string WireClass => "gmod_wire_indicator";
	public override string PluralName => "7 Segment Displays";
	public override string Category => "Visuals/Indicators";
	public override string MaxLimitName => "wire_indicators";
	public override Ang? GhostAngle => new Ang( 90, 0, 0 );
	public override char? GhostMin => 'x';
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/segment.mdl", ["ar"] = "70", ["ag"] = "70", ["ab"] = "70", ["aa"] = "255",
		["br"] = "255", ["bg"] = "0", ["bb"] = "0", ["ba"] = "255", ["worldweld"] = "1",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["a"] = 0.0,
		["ar"] = GroupAHelp.Clamp( Num( "ar" ), 0, 255 ), ["ag"] = GroupAHelp.Clamp( Num( "ag" ), 0, 255 ),
		["ab"] = GroupAHelp.Clamp( Num( "ab" ), 0, 255 ), ["aa"] = GroupAHelp.Clamp( Num( "aa" ), 0, 255 ),
		["b"] = 1.0,
		["br"] = GroupAHelp.Clamp( Num( "br" ), 0, 255 ), ["bg"] = GroupAHelp.Clamp( Num( "bg" ), 0, 255 ),
		["bb"] = GroupAHelp.Clamp( Num( "bb" ), 0, 255 ), ["ba"] = GroupAHelp.Clamp( Num( "ba" ), 0, 255 ),
	};

	List<IGameEntity>? segments;

	// angle offset and position offset (x, y) of the prototypes of MakeWire7Seg
	static readonly (Ang Ang, double X, double Y)[] Prototypes =
	{
		(new Ang( 0, 0, 0 ), 0, 0), (new Ang( 0, 0, 0 ), 0, 2), (new Ang( 0, 0, 90 ), 1, 1), (new Ang( 0, 0, 90 ), 1, -1),
		(new Ang( 0, 0, 0 ), 0, -2), (new Ang( 0, 0, 90 ), -1, -1), (new Ang( 0, 0, 90 ), -1, 1),
	};

	/// <summary>MakeWire7Seg: null when the limit is hit or the first segment fails; a failing later segment ends the list.</summary>
	List<IGameEntity>? MakeSeven( string model, Ang ang, TraceResult trace )
	{
		if ( !Env.CheckLimit( "wire_indicators" ) ) return null;
		IGameEntity? One( int i, double scale )
		{
			var p = Prototypes[i];
			var (pos, _) = SourceMath.LocalToWorld( new Vec3( 0, p.X, -p.Y ) * scale, new Ang( 0, 0, 0 ), trace.HitPos, ang );
			return Env.MakeWireEnt( WireClass!, pos, ang + p.Ang, model, GetConVars() );
		}
		var list = new List<IGameEntity>();
		var first = One( 0, 0 );
		if ( first is not { IsValid: true } ) return null;
		list.Add( first );
		double scale = Env.ObbMaxs( first ).Y;
		for ( int i = 1; i < 7; i++ )
		{
			var e = One( i, scale );
			if ( e is not { IsValid: true } ) break;
			list.Add( e );
			for ( int y = 0; y < i; y++ ) Env.Weld( e, list[y], 0, false );
		}
		return list;
	}

	protected override Made LeftClickMake( TraceResult trace )
	{
		segments = null;
		if ( CheckHitOwnClass( trace ) ) { LeftClickUpdate( trace ); return Made.True; }
		var model = GetModel();
		if ( !CheckMaxLimit() || !CheckValidModel( model ) ) return Made.None;
		segments = MakeSeven( model, GetAngle( trace ), trace );
		return Made.None;
	}

	// TOOL:PostMake_SetPos does nothing
	protected override void PostMakeSetPos( IGameEntity ent, TraceResult trace ) { }

	protected override bool LeftClickPostMake( Made made, TraceResult trace )
	{
		var list = segments;
		segments = null;
		if ( list == null ) return false; // not istable(wire_indicators)
		bool worldweld = Num( "worldweld" ) == 1;
		var undo = new List<object>();
		foreach ( var seg in list )
		{
			var weld = Env.Weld( seg, trace.Entity, (int)trace.PhysicsBone, worldweld );
			undo.Add( seg );
			if ( weld != null ) undo.Add( weld );
			Env.AddCleanup( "wire_indicators", seg );
		}
		Env.Undo( "Wire7Seg", undo );
		return true;
	}
}

/// <summary>wire_adv_emarker (lua/wire/stools/adv_emarker.lua)</summary>
public sealed class AdvEmarkerTool : WireTool
{
	public override string ToolName => "adv_emarker";
	public override string DisplayName => "Adv Entity Marker";
	public override string WireClass => "gmod_wire_adv_emarker";
	public override string PluralName => "Adv Entity Markers";
	public override string Category => "Detection";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["model"] = "models/jaanus/wiretool/wiretool_siren.mdl" };
	public override bool? SingleLink => false;
	public override string? RightHelp => "Select a " + DisplayName + " to link";
	public override string? ReloadHelp => "Unlink everything from a " + DisplayName;

	protected override (bool Ok, string? Error) Link( IGameEntity c, IGameEntity t ) => Env.LookupDevice( c ) is WireEntDevice d ? (d.E2Link( t ) ?? false, null) : (false, null);
	protected override (bool Ok, string? Error) Unlink( IGameEntity c, IGameEntity t ) => Env.LookupDevice( c ) is WireEntDevice d ? (d.E2Unlink( t ) ?? false, null) : (false, null);
	protected override bool ClearEntities( IGameEntity c ) { if ( Env.LookupDevice( c ) is not WireEntDevice d ) return false; return d.E2Clear(); }
}

/// <summary>wire_adv_input (lua/wire/stools/adv_input.lua)</summary>
public sealed class AdvInputTool : WireTool
{
	public override string ToolName => "adv_input";
	public override string DisplayName => "Adv. Input";
	public override string WireClass => "gmod_wire_adv_input";
	public override string PluralName => "Adv. Inputs";
	public override string Category => "Input, Output/Keyboard Interaction";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/beer/wiremod/numpad.mdl", ["modelsize"] = "", ["keymore"] = "3", ["keyless"] = "1", ["toggle"] = "0",
		["value_min"] = "0", ["value_max"] = "10", ["value_start"] = "5", ["speed"] = "1",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["keymore"] = Num( "keymore" ), ["keyless"] = Num( "keyless" ), ["toggle"] = Num( "toggle" ), ["value_min"] = Num( "value_min" ),
		["value_max"] = Num( "value_max" ), ["value_start"] = Num( "value_start" ), ["speed"] = Num( "speed" ),
	};
}

/// <summary>wire_addressbus (lua/wire/stools/addressbus.lua)</summary>
public sealed class AddressBusTool : WireTool
{
	public override string ToolName => "addressbus";
	public override string DisplayName => "Data - Address Bus";
	public override string WireClass => "gmod_wire_addressbus";
	public override string PluralName => "Address Buses";
	public override string Category => "Advanced";
	public override string? LeftHelp => "Create/Update address bus";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_gate.mdl",
		["addrspace1sz"] = "0", ["addrspace2sz"] = "0", ["addrspace3sz"] = "0", ["addrspace4sz"] = "0",
		["addrspace1st"] = "0", ["addrspace2st"] = "0", ["addrspace3st"] = "0", ["addrspace4st"] = "0",
		["addrspace1rw"] = "0", ["addrspace2rw"] = "0", ["addrspace3rw"] = "0", ["addrspace4rw"] = "0",
	};

	public override IReadOnlyDictionary<string, object> GetConVars()
	{
		var d = new Dictionary<string, object>();
		for ( int i = 1; i <= 4; i++ ) d["Mem" + i + "st"] = Num( "addrspace" + i + "st" );
		for ( int i = 1; i <= 4; i++ ) d["Mem" + i + "sz"] = Num( "addrspace" + i + "sz" );
		for ( int i = 1; i <= 4; i++ ) d["Mem" + i + "rw"] = Num( "addrspace" + i + "rw" );
		return d;
	}

	/// <summary>Right click on an address bus copies its first four address spaces (size and start) into the convars.</summary>
	public override bool RightClick( TraceResult trace )
	{
		if ( trace.Entity is { } p && p.IsPlayer() ) return false;
		if ( trace.Entity is { IsValid: true } e && e.ClassName == WireClass && Env.LookupDevice( e ) is WireEntDevice { Scripted: GmodWireAddressbus bus } )
		{
			for ( int i = 0; i < 4; i++ )
			{
				Env.SetConVar( "wire_addressbus_addrspace" + (i + 1) + "sz", Lua.Num( bus.MemEnd[i] - bus.MemStart[i] + 1 ) );
				Env.SetConVar( "wire_addressbus_addrspace" + (i + 1) + "st", Lua.Num( bus.MemStart[i] ) );
			}
		}
		return true;
	}
}

/// <summary>wire_balloondeployer (lua/wire/stools/balloondeployer.lua)</summary>
public sealed class BalloonDeployerTool : WireTool
{
	public override string ToolName => "balloondeployer";
	public override string DisplayName => "Balloon Deployer";
	public override string WireClass => "gmod_wire_balloondeployer";
	public override string PluralName => "Balloon Deployers";
	public override string Category => "Physics";
	public override int MaxDefault => 5;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["force"] = "500", ["length"] = "64", ["weld"] = "0", ["popable"] = "1", ["ballontype"] = "1", ["model"] = "models/props_junk/propanecanister001a.mdl",
	};

	// GetClientBool is read as a number ~= 0; the model passed as the sixth Setup argument is not used by the entity
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["Force"] = Num( "force" ), ["Length"] = Num( "length" ), ["Weld"] = Flag( "weld" ), ["Popable"] = Flag( "popable" ), ["BalloonType"] = Num( "ballontype" ),
	};
}

/// <summary>wire_buoyancy (lua/wire/stools/buoyancy.lua)</summary>
public sealed class BuoyancyTool : WireTool
{
	public override string ToolName => "buoyancy";
	public override string DisplayName => "Buoyancy";
	public override string WireClass => "gmod_wire_buoyancy";
	public override string PluralName => "Buoyancys";
	public override string Category => "Physics/Force";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["percent"] = "1", ["model"] = "models/jaanus/wiretool/wiretool_siren.mdl" };
	public override bool? SingleLink => false;
	public override string? RightHelp => "Select a " + DisplayName + " to link";
	public override string? ReloadHelp => "Unlink everything from a " + DisplayName;

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object> { ["Percent"] = Num( "percent" ) };

	protected override (bool Ok, string? Error) Link( IGameEntity c, IGameEntity t ) => Env.LookupDevice( c ) is WireBuoyancy d ? (d.LinkEnt( t ), null) : (false, null);
	protected override (bool Ok, string? Error) Unlink( IGameEntity c, IGameEntity t ) => Env.LookupDevice( c ) is WireBuoyancy d ? (d.UnlinkEnt( t ), null) : (false, null);
	protected override bool ClearEntities( IGameEntity c ) { if ( Env.LookupDevice( c ) is not WireBuoyancy d ) return false; d.ClearEntities(); return true; }
}

/// <summary>wire_cam (lua/wire/stools/cam.lua; the secondary category "Visuals" is not kept)</summary>
public sealed class CamTool : WireTool
{
	public override string ToolName => "cam";
	public override string DisplayName => "Cam Controller";
	public override string WireClass => "gmod_wire_cameracontroller";
	public override string PluralName => "Cam Controllers";
	public override string Category => "Vehicle Control";
	public override IReadOnlyList<string>? MultiCategories => new[] { "Visuals" };
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_siren.mdl", ["parentlocal"] = "0", ["automove"] = "0", ["freemove"] = "0", ["localmove"] = "0",
		["allowzoom"] = "0", ["autounclip"] = "0", ["autounclip_ignorewater"] = "0", ["drawplayer"] = "1", ["drawparent"] = "1", ["smooth_amount"] = "18",
	};
	public override bool? SingleLink => false;
	public override string LinkedName => "pod";
	public override string? RightHelp => "Select a " + DisplayName + " to link";
	public override string? ReloadHelp => "Unlink everything from a " + DisplayName;

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["ParentLocal"] = Num( "parentlocal" ), ["AutoMove"] = Num( "automove" ), ["FreeMove"] = Num( "freemove" ), ["LocalMove"] = Num( "localmove" ),
		["AllowZoom"] = Num( "allowzoom" ), ["AutoUnclip"] = Num( "autounclip" ), ["DrawPlayer"] = Num( "drawplayer" ),
		["AutoUnclip_IgnoreWater"] = Num( "autounclip_ignorewater" ), ["DrawParent"] = Num( "drawparent" ),
	};

	protected override (bool Ok, string? Error) Link( IGameEntity c, IGameEntity t ) => Env.LookupDevice( c ) is WireCameraController d ? d.LinkEnt( t ) : (false, null);
	protected override (bool Ok, string? Error) Unlink( IGameEntity c, IGameEntity t ) => Env.LookupDevice( c ) is WireCameraController d ? (d.UnlinkEnt( t ), null) : (false, null);
	protected override bool ClearEntities( IGameEntity c ) { if ( Env.LookupDevice( c ) is not WireCameraController d ) return false; d.ClearEntities(); return true; }
}

/// <summary>wire_cd_disk (lua/wire/stools/cd_disk.lua)</summary>
public sealed class CdDiskTool : WireTool
{
	public override string ToolName => "cd_disk";
	public override string DisplayName => "CD Disk";
	public override string WireClass => "gmod_wire_cd_disk";
	public override string PluralName => "CD Disks";
	public override string Category => "Memory";
	public override string? RightHelp => "Change model";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/venompapa/wirecd_medium.mdl", ["skin"] = "0", ["precision"] = "4", ["iradius"] = "10",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["Precision"] = Num( "precision" ), ["IRadius"] = Num( "iradius" ), ["Skin"] = Num( "skin" ),
	};

	public override bool RightClick( TraceResult trace )
	{
		if ( trace.Entity is { IsValid: true } e && e.ClassName == "prop_physics" )
		{
			Env.SetConVar( "wire_cd_disk_model", e.GetModel() );
			Env.SetConVar( "wire_cd_disk_skin", Lua.Num( e.GetSkin() ) );
		}
		return true;
	}
}

/// <summary>wire_cd_ray (lua/wire/stools/cd_ray.lua): the right click makes a gmod_wire_cd_lock.</summary>
public sealed class CdRayTool : WireTool
{
	public override string ToolName => "cd_ray";
	public override string DisplayName => "CD Ray";
	public override string WireClass => "gmod_wire_cd_ray";
	public override string PluralName => "CD Rays";
	public override string Category => "Memory";
	// no SetupMax: MaxLimitName is the tool's default (Mode .. "s"), the convars are created by the file
	public override string MaxLimitName => Mode + "s";
	public override string? RightHelp => "Create CD lock (to keep CD in same spot)";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_beamcaster.mdl", ["lockmodel"] = "models/venompapa/wirecdlock.mdl", ["Range"] = "64", ["DefaultZero"] = "0",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["Range"] = Num( "Range" ), ["DefaultZero"] = Num( "DefaultZero" ) != 0,
	};

	public override bool RightClick( TraceResult trace )
	{
		if ( trace.Entity is { } p && p.IsPlayer() ) return false;
		if ( trace.Entity is { IsValid: true } e && e.ClassName == "gmod_wire_cd_lock" ) return true;
		if ( !Env.CheckLimit( "wire_cd_locks" ) ) return false;
		var ang = SourceMath.VectorAngles( trace.HitNormal );
		ang = ang with { P = ang.P + 90 };
		var model = Info( "lockmodel" );
		if ( !Env.IsValidModel( model ) ) return false;
		var lockEnt = Env.MakeWireEnt( "gmod_wire_cd_lock", trace.HitPos, ang, model, NoSettings );
		if ( lockEnt == null ) return false;
		Env.SetPos( lockEnt, trace.HitPos - trace.HitNormal * Env.ObbMins( lockEnt ).Z );
		var weld = Env.Weld( lockEnt, trace.Entity, (int)trace.PhysicsBone, false );
		var undo = new List<object> { lockEnt };
		if ( weld != null ) undo.Add( weld );
		Env.Undo( "Wire Data CD Locky", undo );
		Env.AddCleanup( "wire_cd_locks", lockEnt );
		return true;
	}
}

/// <summary>wire_characterlcd (lua/wire/stools/characterlcd.lua)</summary>
public sealed class CharacterLcdTool : WireTool
{
	public override string ToolName => "characterlcd";
	public override string DisplayName => "Character LCD";
	public override string WireClass => "gmod_wire_characterlcd";
	public override string PluralName => "Character LCDs";
	public override string Category => "Visuals/Screens";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/props_lab/monitor01b.mdl", ["width"] = "16", ["height"] = "2", ["createflat"] = "0",
		["bgred"] = "148", ["bggreen"] = "178", ["bgblue"] = "15", ["fgred"] = "45", ["fggreen"] = "91", ["fgblue"] = "45", ["interactive"] = "1",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["ScreenWidth"] = Info( "width" ), ["ScreenHeight"] = Info( "height" ),
		["bgred"] = GroupAHelp.Clamp( Num( "bgred" ), 0, 255 ), ["bggreen"] = GroupAHelp.Clamp( Num( "bggreen" ), 0, 255 ), ["bgblue"] = GroupAHelp.Clamp( Num( "bgblue" ), 0, 255 ),
		["fgred"] = GroupAHelp.Clamp( Num( "fgred" ), 0, 255 ), ["fggreen"] = GroupAHelp.Clamp( Num( "fggreen" ), 0, 255 ), ["fgblue"] = GroupAHelp.Clamp( Num( "fgblue" ), 0, 255 ),
		["IsInteractive"] = Num( "interactive" ),
	};
}

/// <summary>wire_colorer (lua/wire/stools/colorer.lua); its model convar is spelled "Model" (convar names are case-insensitive)</summary>
public sealed class ColorerTool : WireTool
{
	public override string ToolName => "colorer";
	public override string DisplayName => "Colorer";
	public override string WireClass => "gmod_wire_colorer";
	public override string PluralName => "Colorers";
	public override string Category => "Visuals";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["Model"] = "models/jaanus/wiretool/wiretool_siren.mdl", ["outColor"] = "0", ["range"] = "2000",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["outColor"] = Num( "outColor" ) != 0, ["Range"] = Num( "range" ),
	};
}

/// <summary>wire_consolescreen (lua/wire/stools/consolescreen.lua)</summary>
public sealed class ConsoleScreenTool : WireTool
{
	public override string ToolName => "consolescreen";
	public override string DisplayName => "Console Screen";
	public override string WireClass => "gmod_wire_consolescreen";
	public override string PluralName => "Screens";
	public override string Category => "Visuals/Screens";
	public override string? LeftHelp => "Create " + DisplayName;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/props_lab/monitor01b.mdl", ["createflat"] = "0", ["interactive"] = "1",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object> { ["IsInteractive"] = Num( "interactive" ) };
}

/// <summary>wire_damage_detector (lua/wire/stools/damage_detector.lua)</summary>
public sealed class DamageDetectorTool : WireTool
{
	public override string ToolName => "damage_detector";
	public override string DisplayName => "Damage Detector";
	public override string WireClass => "gmod_wire_damage_detector";
	public override string PluralName => "Damage Detectors";
	public override string Category => "Detection";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_siren.mdl", ["includeconstrained"] = "0",
	};
	public override bool? SingleLink => false;
	public override string? RightHelp => "Select a " + DisplayName + " to link";
	public override string? ReloadHelp => "Unlink everything from a " + DisplayName;

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object> { ["includeconstrained"] = Num( "includeconstrained" ) };

	protected override (bool Ok, string? Error) Link( IGameEntity c, IGameEntity t ) => Env.LookupDevice( c ) is WireDamageDetector d ? (d.LinkEnt( t ), null) : (false, null);
	protected override (bool Ok, string? Error) Unlink( IGameEntity c, IGameEntity t ) => Env.LookupDevice( c ) is WireDamageDetector d ? (d.UnlinkEnt( t ), null) : (false, null);
	protected override bool ClearEntities( IGameEntity c ) { if ( Env.LookupDevice( c ) is not WireDamageDetector d ) return false; d.ClearEntities(); return true; }
}
