using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Tools;

/// <summary>What the lamp and light tools share: the rope that hangs the device from the clicked entity.</summary>
static class GroupCRope
{
	/// <summary>
	/// The local position on the clicked entity the rope ends at: the physics object's WorldToLocal when it has one,
	/// else the entity's (the world entity too).
	/// </summary>
	public static Vec3 Pos2( TraceResult trace )
	{
		var te = trace.Entity;
		if ( te is { IsValid: true } )
		{
			var phys = te.GetPhysicsObjectNum( (int)trace.PhysicsBone );
			if ( phys is { IsValid: true } ) return phys.WorldToLocal( trace.HitPos );
			return te.WorldToLocal( trace.HitPos );
		}
		return te != null ? te.WorldToLocal( trace.HitPos ) : trace.HitPos;
	}

	/// <summary>constraint.Rope( ent, trace.Entity, 0, bone, pos1, pos2, 0, addLength, 0, 1.5, material ).</summary>
	public static (IGameConstraint Constraint, IGameEntity? Rope)? Make( IToolEnv env, IGameEntity ent, TraceResult trace, Vec3 pos1, double addLength, string material )
	{
		if ( trace.Entity == null ) return null;
		return env.World.Game?.CreateRope( ent, trace.Entity, (int)trace.PhysicsBone, pos1, Pos2( trace ), 0, addLength, 0, 1.5, material );
	}
}

/// <summary>wire_lamp (lua/wire/stools/lamp.lua): left click hangs the lamp (weld, rope or free), right click makes an unattached one.</summary>
public sealed class LampTool : WireTool
{
	public override string ToolName => "lamp";
	public override string DisplayName => "Lamp";
	public override string WireClass => "gmod_wire_lamp";
	public override string PluralName => "Lamps";
	public override string Category => "Visuals/Lights";
	public override int MaxDefault => 10;
	public override string? LeftHelp => "Create hanging lamp";
	public override string? RightHelp => "Create unattached lamp";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["ropelength"] = "64", ["ropematerial"] = "cable/rope", ["r"] = "255", ["g"] = "255", ["b"] = "255", ["const"] = "none",
		["texture"] = "effects/flashlight001", ["fov"] = "90", ["distance"] = "1024", ["brightness"] = "4",
		["model"] = "models/lamps/torch.mdl", ["on"] = "1",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["r"] = Num( "r" ), ["g"] = Num( "g" ), ["b"] = Num( "b" ), ["Texture"] = Info( "texture" ), ["FOV"] = Num( "fov" ),
		["Dist"] = Num( "distance" ), ["Brightness"] = Num( "brightness" ), ["on"] = Flag( "on" ),
	};

	/// <summary>TOOL:GetAngle: the plain surface angle, no pitch correction.</summary>
	public override Ang GetAngle( TraceResult trace ) => SourceMath.VectorAngles( trace.HitNormal );
	/// <summary>TOOL:SetPos: 10 units off the surface.</summary>
	protected override void PostMakeSetPos( IGameEntity ent, TraceResult trace ) => Env.SetPos( ent, trace.HitPos + trace.HitNormal * 10 );

	protected override bool LeftClickPostMake( Made made, TraceResult trace )
	{
		if ( made.IsTrue ) return true;
		if ( made.Entity is not { IsValid: true } ent ) return false;
		var constType = Info( "const" );
		var undo = new List<object> { ent };
		if ( constType == "weld" )
		{
			var weld = Env.Weld( ent, trace.Entity, (int)trace.PhysicsBone, true );
			if ( weld != null ) undo.Add( weld );
			Env.Undo( WireClass, undo );
			if ( weld != null ) Env.AddCleanupConstraint( WireClass, weld );
		}
		else if ( constType == "rope" )
		{
			var r = GroupCRope.Make( Env, ent, trace, new Vec3( -15, 0, 0 ), Num( "ropelength" ), Info( "ropematerial" ) );
			if ( r is { } rr )
			{
				if ( rr.Constraint.IsValid ) undo.Add( rr.Constraint );
				if ( rr.Rope is { IsValid: true } rope ) undo.Add( rope );
			}
			Env.Undo( WireClass, undo );
			if ( r is { } r2 )
			{
				if ( r2.Constraint.IsValid ) Env.AddCleanupConstraint( WireClass, r2.Constraint );
				if ( r2.Rope is { IsValid: true } rope2 ) Env.AddCleanup( WireClass, rope2 );
			}
		}
		else
		{
			if ( ent.GetPhysicsObject() is { IsValid: true } phys ) phys.EnableMotion( false );
			Env.Undo( WireClass, undo );
		}
		Env.AddCleanup( WireClass, ent );
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		var made = LeftClickMake( trace );
		if ( made.IsTrue ) return true;
		if ( made.Entity is not { IsValid: true } ent ) return false;
		Env.Undo( WireClass, new List<object> { ent } );
		Env.AddCleanup( WireClass, ent );
		return true;
	}
}



/// <summary>
/// wire_plug (lua/wire/stools/plug.lua): left click makes a socket, right click a plug; reload bumps the angle offset.
/// The plug model and rotation come from list.Get("Wire_Socket_Models").
/// </summary>
public sealed class PlugTool : WireTool
{
	public override string ToolName => "plug";
	public override string DisplayName => "Plug";
	public override string WireClass => "gmod_wire_socket";
	public override string PluralName => "Plugs";
	public override string Category => "Input, Output/Data Transfer";
	public override string? LeftHelp => "Create/Update Socket";
	public override string? RightHelp => "Create/Update Plug";
	public override string? ReloadHelp => "Increase angle offset by 45 degrees";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/props_lab/tpplugholder_single.mdl", ["array"] = "0", ["weldforce"] = "5000", ["attachrange"] = "5",
		["drawoutline"] = "1", ["angleoffset"] = "0",
	};

	const string DefaultModel = "models/props_lab/tpplugholder_single.mdl";

	/// <summary>The "ang" of the model's Wire_Socket_Models entry.</summary>
	static Ang SocketAng( string model ) => WireSocketModels.Models[model].Ang;

	public override string GetModel()
	{
		var model = Info( "model" );
		if ( !Env.IsValidModel( model ) || !WireSocketModels.Models.ContainsKey( model ) ) return DefaultModel;
		return model;
	}

	public override Ang GetAngle( TraceResult trace )
	{
		var n = trace.HitNormal;
		var add = SocketAng( GetModel() );
		Ang ang;
		if ( Math.Abs( n.X ) < 0.001 && Math.Abs( n.Y ) < 0.001 ) ang = SourceMath.VectorAngles( new Vec3( 0, 0, n.Z ) ) + add;
		else ang = SourceMath.VectorAngles( n ) + add;
		return SourceMath.RotateAroundAxis( ang, n, Num( "angleoffset" ) );
	}

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["ArrayInput"] = Num( "array" ) != 0, ["WeldForce"] = Num( "weldforce" ), ["AttachRange"] = Math.Clamp( Num( "attachrange" ), 1, 100 ),
	};

	public override bool RightClick( TraceResult trace )
	{
		if ( trace.Entity is { } e )
		{
			if ( e.IsPlayer() ) return false;
			if ( e.ClassName == "gmod_wire_plug" )
			{
				Env.Setup( e, new Dictionary<string, object> { ["ArrayInput"] = Num( "array" ) != 0 } );
				return true;
			}
		}
		if ( !Env.IsValidPhysicsObject( trace.Entity, (int)trace.PhysicsBone ) ) return false;

		var plugModel = WireSocketModels.Models[GetModel()].Plug;
		var plug = Env.MakeWireEnt( "gmod_wire_plug", trace.HitPos, GetAngle( trace ), plugModel,
			new Dictionary<string, object> { ["ArrayInput"] = Num( "array" ) != 0 } );
		if ( plug is not { IsValid: true } ) return false;

		Env.SetPos( plug, trace.HitPos - trace.HitNormal * Env.ObbMins( plug ).X );
		Env.Undo( "wireplug", new List<object> { plug } );
		Env.AddCleanup( "wire_plugs", plug );
		return true;
	}

	/// <summary>
	/// Reload: the angle offset convar grows by 45 degrees (the Lua does it on the server in single player and on the client otherwise;
	/// either way the player's convar ends up changed).
	/// </summary>
	public override bool Reload( TraceResult trace )
	{
		Env.SetConVar( "wire_plug_angleoffset", Lua.Num( Lua.Mod( Num( "angleoffset" ) + 45, 360 ) ) );
		return false;
	}
}



