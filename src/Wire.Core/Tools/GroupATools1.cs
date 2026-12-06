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




