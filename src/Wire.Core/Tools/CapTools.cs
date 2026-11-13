using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;

namespace Wire.Tools;

/// <summary>Base of the Carter Addon Pack stools (lua/weapons/gmod_tool/stools + stargate_base_tool.lua): spawn one entity class, weld or freeze it.</summary>
public abstract class CapTool : WireTool
{
	public override string Mode => ToolName;
	public override string Category => "CAP " + CapCategory;
	public virtual string CapCategory => "Tech";
	public override string? LeftHelp => null;
	/// <summary>TOOL.Entity.Class: the entity class made, its sbox_max name and cleanup type.</summary>
	protected abstract string EntityClass { get; }
	public override string? WireClass => EntityClass;
	public override string MaxLimitName => EntityClass;
	public override string DisplayName => ToolName;
	protected static readonly IReadOnlyDictionary<string, object> NoSettings2 = new Dictionary<string, object>();
	/// <summary>The convars that are tool behaviour, not entity data.</summary>
	protected static readonly string[] NotData = { "model", "autoweld", "autolink" };

	/// <summary>The entity class made for this model (ramps and generators choose by model).</summary>
	protected virtual string ClassFor( string model ) => EntityClass;
	/// <summary>An offset added to the placement (the ramps' height).</summary>
	protected virtual Vec3 OffsetFor( string model ) => Vec3.Zero;
	/// <summary>Classes a left click on refuses (the tool's own class by default).</summary>
	protected virtual bool Refuses( IGameEntity e ) => e.ClassName == EntityClass;
	/// <summary>TOOL.CustomSpawnCode ramps face the player instead of the surface.</summary>
	protected virtual bool FacePlayer => false;
	protected virtual string UndoName => EntityClass;

	public override IReadOnlyDictionary<string, object> GetConVars()
	{
		var d = new Dictionary<string, object>();
		foreach ( var k in ClientConVar.Keys )
			if ( Array.IndexOf( NotData, k ) < 0 && Lua.ToNumber( ClientConVar[k] ) != null ) d[k] = Num( k );
		return d;
	}

	protected Ang PlaceAngle( TraceResult trace )
	{
		var aim = SourceMath.VectorAngles( Owner.GetAimVector() );
		if ( FacePlayer ) return new Ang( 0, (aim.Y + 180) % 360, 0 );
		var a = SourceMath.VectorAngles( trace.HitNormal );
		var ang = new Ang( (a.P + 90) % 360, a.Y, a.R );
		// on ground (the surface is within 45 degrees of flat) the prop is turned to face the player
		if ( Math.Abs( trace.HitNormal.Z ) >= 1 / Math.Sqrt( 2 ) ) ang = ang with { Y = (ang.Y + aim.Y + 180) % 360 };
		return ang;
	}

	protected IGameEntity? SpawnAt( TraceResult trace, string cls, string model )
	{
		var ent = Env.MakeWireEnt( cls, trace.HitPos, PlaceAngle( trace ), model, GetConVars() );
		if ( ent == null ) return null;
		var pos = FacePlayer ? trace.HitPos : trace.HitPos - trace.HitNormal * Env.ObbMins( ent ).Z;
		Env.SetPos( ent, pos + OffsetFor( model ) );
		return ent;
	}

	/// <summary>TOOL:Weld(e, e2, weld): a weld to the hit entity, else the new entity is frozen.</summary>
	protected IGameConstraint? WeldOrFreeze( IGameEntity ent, IGameEntity? target, bool weld )
	{
		if ( weld && target is { IsValid: true } ) return Env.Weld( ent, target, 0, false );
		ent.GetPhysicsObject()?.EnableMotion( false );
		return null;
	}

	/// <summary>The common check before any spawn: not a player and not the tool's own class.</summary>
	protected bool Blocked( TraceResult trace ) => trace.Entity is { IsValid: true } e && (e.IsPlayer() || Refuses( e ));

	public override bool LeftClick( TraceResult trace )
	{
		if ( Blocked( trace ) ) return false;
		if ( !Env.CheckLimit( EntityClass ) ) return false;
		var model = Info( "model" );
		var ent = SpawnAt( trace, ClassFor( model ), model );
		if ( ent == null ) return false;
		var c = WeldOrFreeze( ent, trace.Entity, Flag( "autoweld" ) );
		var list = new List<object> { ent };
		if ( c != null ) list.Add( c );
		Env.Undo( UndoName, list );
		Env.AddCleanup( EntityClass, ent );
		return true;
	}
}

/// <summary>The three ramp stools: the model chooses the class and the height offset; they face the player.</summary>
public abstract class CapRampTool : CapTool
{
	public override string CapCategory => "Ramps";
	protected override bool FacePlayer => true;
	protected override string UndoName => "ramp";
}

public sealed class AnimRampsTool : CapRampTool
{
	public override string ToolName => "anim_ramps";
	public override string DisplayName => "Animated Ramps";
	protected override string EntityClass => "anim_ramps";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autoweld"] = "1", ["model"] = CapRamps.AnimDefaultModel };
	protected override string ClassFor( string model ) => CapRamps.Anim.TryGetValue( model.ToLowerInvariant(), out var r ) ? r.Class : CapRamps.AnimDefaultClass;
	protected override Vec3 OffsetFor( string model ) => CapRamps.Anim.TryGetValue( model.ToLowerInvariant(), out var r ) ? r.Offset : CapRamps.AnimDefaultOffset;
	protected override bool Refuses( IGameEntity e ) => e.ClassName == EntityClass;
}

public sealed class NonAnimRampsTool : CapRampTool
{
	public override string ToolName => "non_anim_ramps";
	public override string DisplayName => "Ramps";
	protected override string EntityClass => "ramp";
	public override int MaxDefault => 50;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autoweld"] = "1", ["model"] = CapRamps.NonAnimDefault };
}

public sealed class RingRampsTool : CapRampTool
{
	public override string ToolName => "ring_ramps";
	public override string DisplayName => "Ring Ramps";
	protected override string EntityClass => "ramp";
	public override int MaxDefault => 50;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["autoweld"] = "1", ["model"] = CapRamps.RingDefault };
}

/// <summary>StarGate.Ramps: the model to class and offset table of the animated ramps.</summary>
public static class CapRamps
{
	public const string AnimDefaultModel = "models/markjaw/2010_ramp.mdl";
	public const string AnimDefaultClass = "future_ramp";
	public static readonly Vec3 AnimDefaultOffset = new( 0, 0, 145 );
	public const string NonAnimDefault = "models/iziraider/ramp1/ramp1.mdl";
	public const string RingDefault = "models/madman07/spawn_ramp/spawn_ring.mdl";
	public static readonly IReadOnlyDictionary<string, (string Class, Vec3 Offset)> Anim = new Dictionary<string, (string, Vec3)>
	{
		["models/markjaw/2010_ramp.mdl"] = ("future_ramp", new Vec3( 0, 0, 145 )),
		["models/markjaw/sgu_ramp.mdl"] = ("sgu_ramp", new Vec3( 0, 0, 150 )),
		["models/iziraider/sguramp/sgu_ramp.mdl"] = ("sgu_ramp", new Vec3( 0, 0, 41 )),
		["models/iziraider/ramp2/ramp2.mdl"] = ("ramp_2", new Vec3( 0, 0, -5 )),
		["models/zup/ramps/sgc_ramp.mdl"] = ("sgc_ramp", new Vec3( 0, 0, 148 )),
		["models/zsdaniel/icarus_ramp/icarus_ramp.mdl"] = ("icarus_ramp", new Vec3( 0, 0, 41 )),
		["models/boba_fett/ramps/ramp8.mdl"] = ("goauld_ramp", Vec3.Zero),
		["models/boba_fett/ramps/sgu_ramp/sgu_ramp.mdl"] = ("sgu_ramp", Vec3.Zero),
		["models/boba_fett/ramps/sgu_ramp/sgu_ramp_old.mdl"] = ("sgu_ramp", Vec3.Zero),
		["models/boba_fett/ramps/sgu_ramp/sgu_ramp_small.mdl"] = ("sgu_ramp", Vec3.Zero),
	};
}

/// <summary>naq_gen_mks: the model chooses between the Mk1 and the Mk2 generator; right click refills one.</summary>
public sealed class NaqGenMksTool : CapTool
{
	public override string ToolName => "naq_gen_mks";
	public override string DisplayName => "Naquadah Generators";
	public override string CapCategory => "Energy";
	protected override string EntityClass => "naq_gen_mks";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["autoweld"] = "1", ["autolink"] = "1", ["model"] = "models/MarkJaw/naquadah_generator.mdl",
	};
	protected override string ClassFor( string model ) => model.ToLowerInvariant() == "models/naquada-reactor.mdl" ? "naquadah_generator" : "naq_gen_mk2";
	protected override bool Refuses( IGameEntity e ) => e.ClassName is "naq_gen_mks" or "naquadah_generator" or "naq_gen_mk2";

	readonly Dictionary<IGameEntity, double> lastRefill = new();
	/// <summary>The time the refill is judged against (CurTime).</summary>
	public double Now { get; set; }

	public override bool RightClick( TraceResult trace )
	{
		var e = trace.Entity;
		if ( e is { IsValid: true } p && p.IsPlayer() ) return false;
		if ( e is not { IsValid: true } || e.ClassName is not ("naquadah_generator" or "naq_gen_mk2") ) return false;
		if ( Env.LookupDevice( e ) is not CapEntityDevice dev ) return true;
		lastRefill.TryGetValue( e, out var last );
		var max = e.ClassName == "naquadah_generator" ? 10000.0 : 10000.0;
		if ( dev.Energy < max && last < Now )
		{
			dev.Energy = Math.Clamp( dev.Energy + max * 0.25, 0, max );
			lastRefill[e] = Now + 30;
		}
		return true;
	}
}

/// <summary>sgc_screen: a monitor, or with right click a server; the monitor can come with a keyboard.</summary>
public sealed class SgcScreenTool : CapTool
{
	public override string ToolName => "sgc_screen";
	public override string DisplayName => "SGC Screen";
	protected override string EntityClass => "sgc_monitor";
	public override int MaxDefault => 12;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["conn_sv"] = "1", ["conn_sg"] = "1", ["conn_ic"] = "1", ["conn_nb"] = "1", ["autoweld"] = "1", ["fps"] = "100",
		["model"] = "models/props_lab/monitor01a.mdl", ["keyboard"] = "0", ["keyboard_weld"] = "1", ["program"] = "1",
		["key"] = "83", ["keyd"] = "92",
	};

	public override bool RightClick( TraceResult trace )
	{
		if ( trace.Entity is { IsValid: true } e && (e.IsPlayer() || e.ClassName == "sgc_server") ) return false;
		if ( !Env.CheckLimit( "sgc_server" ) ) return false;
		var ent = SpawnAt( trace, "sgc_server", "models/props_lab/harddrive02.mdl" );
		if ( ent == null ) return false;
		var c = WeldOrFreeze( ent, trace.Entity, Flag( "autoweld" ) );
		var list = new List<object> { ent };
		if ( c != null ) list.Add( c );
		Env.Undo( "sgc_server", list );
		Env.AddCleanup( "sgc_server", ent );
		return true;
	}
}

/// <summary>The gravity controller: a left click on an existing controller only updates it, SGA power nodes get three on a gate.</summary>
public sealed class GravityControllerTool : CapTool
{
	public override string ToolName => "gravitycontroller";
	public override string DisplayName => "Gravity Controller";
	protected override string EntityClass => "gravitycontroller";
	public override int MaxDefault => 15;
	protected override bool Refuses( IGameEntity e ) => false;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["iActivateKey"] = "0", ["fAirbrakeX"] = "0", ["fAirbrakeY"] = "0", ["fAirbrakeZ"] = "0", ["fBrakePercent"] = "0",
		["sModel"] = "models/props_c17/utilityconducter001.mdl", ["sSound"] = "ambient/atmosphere/underground_hall_loop1.wav",
		["bAngularBrake"] = "0", ["bGlobalBrake"] = "1", ["bDrawSprite"] = "1", ["bAlwaysBrake"] = "0", ["bBrakeOnly"] = "0",
		["iKeyUp"] = "42", ["iKeyDown"] = "39", ["iKeyHover"] = "37", ["fHoverSpeed"] = "1", ["bSHHoverDesc"] = "1",
		["bSHLocalDesc"] = "1", ["fAngBrakePerc"] = "20", ["fWeight"] = "0", ["bRelativeToGrnd"] = "0", ["fHeightAboveGrnd"] = "30",
		["bSGAPowerNode"] = "0", ["bLiveGravity"] = "0", ["model"] = "models/props_c17/utilityconducter001.mdl",
	};

	/// <summary>The offsets {up, right, roll} of the three SGA power nodes around a gate.</summary>
	public static readonly (double Up, double Right, double Roll)[] PowerNodes = { (-135, 0, 180), (68, 118, -60), (68, -118, 60) };

	public override bool LeftClick( TraceResult trace )
	{
		if ( trace.Entity is { IsValid: true } p && p.IsPlayer() ) return false;
		if ( !Env.CheckLimit( EntityClass ) ) return false;
		if ( trace.Entity is { IsValid: true } hit && hit.ClassName == "gravitycontroller" )
		{
			Env.Setup( hit, GetConVars() );
			if ( Num( "fWeight" ) != 0 && hit.GetPhysicsObject() is { IsValid: true } ph ) ph.SetMass( Math.Clamp( Num( "fWeight" ), 1, 500 ) );
			return true;
		}
		var model = Info( "model" );
		var ent = SpawnAt( trace, "gravitycontroller", model );
		if ( ent == null ) return false;
		var list = new List<object> { ent };
		if ( trace.Entity is { IsValid: true } target )
		{
			var w = Env.Weld( ent, target, 0, false );
			var n = Env.NoCollide( ent, target, 0 );
			if ( w != null ) list.Add( w );
			if ( n != null ) list.Add( n );
		}
		Env.Undo( "gravitycontroller", list );
		Env.AddCleanup( EntityClass, ent );
		return true;
	}
}

/// <summary>janus_door and shield_door: any prop becomes a fading door (key, toggle, reversed and for the shield door a colour).</summary>
public abstract class CapFadingDoorTool : CapTool
{
	public override string CapCategory => "Tech";
	protected override string EntityClass => ToolName;
	public override int MaxDefault => 0;
	protected abstract string Done { get; }
	protected virtual IEnumerable<(string, double)> Extra() => Array.Empty<(string, double)>();
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["key"] = "5", ["toggle"] = "0", ["reversed"] = "0" };

	/// <summary>checkTrace: a valid entity that is not a player, NPC, vehicle or the world.</summary>
	public static bool CheckTrace( TraceResult t ) => t.Entity is { IsValid: true } e && !(e.IsPlayer() || e.IsNPC() || e.IsVehicle() || e.IsWorld());

	public override bool LeftClick( TraceResult trace )
	{
		if ( !CheckTrace( trace ) ) return false;
		var data = new Dictionary<string, object> { ["key"] = Num( "key" ), ["toggle"] = Num( "toggle" ) == 1, ["reversed"] = Num( "reversed" ) == 1 };
		foreach ( var (k, v) in Extra() ) data[k] = v;
		Env.StoreEntityModifier( trace.Entity!, "FadingDoor", data );
		Env.Undo( "fading_door", new List<object> { trace.Entity! } );
		Env.Notify( Done, 0, 10 );
		return true;
	}
}

public sealed class JanusDoorTool : CapFadingDoorTool
{
	public override string ToolName => "janus_door";
	public override string DisplayName => "Janus Door";
	protected override string Done => "Janus Door has been created!";
}

public sealed class ShieldDoorTool : CapFadingDoorTool
{
	public override string ToolName => "shield_door";
	public override string DisplayName => "Shield Door";
	protected override string Done => "Shield Door has been created!";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["key"] = "5", ["toggle"] = "0", ["reversed"] = "0", ["r"] = "255", ["g"] = "255", ["b"] = "255",
	};
	protected override IEnumerable<(string, double)> Extra() => new[] { ("r", Num( "r" ) / 255), ("g", Num( "g" ) / 255), ("b", Num( "b" ) / 255) };
}

/// <summary>cap_creator: the CAP tab of the spawn menu; type 0 spawns the entity class given by name.</summary>
public sealed class CapCreatorTool : CapTool
{
	public override string ToolName => "cap_creator";
	public override string DisplayName => "CAP Creator";
	protected override string EntityClass => "cap_creator";
	public override int MaxDefault => 0;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["type"] = "0", ["name"] = "0", ["arg"] = "0" };

	/// <summary>The z offset of the class's SpawnFunction above the hit position (0: not a gate that has one).</summary>
	public static double GateSpawnLift( string cls ) => cls switch
	{
		"stargate_sg1" or "stargate_infinity" or "stargate_movie" or "stargate_atlantis" or "stargate_tollan" or "stargate_universe" => 90,
		"stargate_orlin" => 57,
		_ => 0,
	};

	public override bool LeftClick( TraceResult trace )
	{
		if ( Num( "type" ) == 0 )
		{
			var name = Info( "name" );
			if ( name.Length == 0 ) return true;
			// The gates' SpawnFunction: HitPos + (0,0,90) (Orlin 57), yaw facing the player, upright; the base is then frozen.
			var lift = GateSpawnLift( name );
			if ( lift > 0 )
			{
				var aim = SourceMath.VectorAngles( Owner.GetAimVector() );
				var gate = Env.MakeWireEnt( name, trace.HitPos + new Vec3( 0, 0, lift ), new Ang( 0, (aim.Y + 180) % 360, 0 ), "", NoSettings2 );
				if ( gate != null ) Env.SetPos( gate, trace.HitPos + new Vec3( 0, 0, lift ) );
				return true;
			}
			var ent = Env.MakeWireEnt( name, trace.HitPos, PlaceAngle( trace ), "", NoSettings2 );
			if ( ent != null ) Env.SetPos( ent, trace.HitPos - trace.HitNormal * Env.ObbMins( ent ).Z );
		}
		return true;
	}
}
