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

/// <summary>wire_light (lua/wire/stools/light.lua)</summary>
public sealed class LightTool : WireTool
{
	public override string ToolName => "light";
	public override string DisplayName => "Light";
	public override string WireClass => "gmod_wire_light";
	public override string PluralName => "Lights";
	public override string Category => "Visuals/Lights";
	public override int MaxDefault => 8;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_siren.mdl", ["directional"] = "0", ["radiant"] = "0", ["glow"] = "0",
		["ropelength"] = "64", ["brightness"] = "2", ["size"] = "256", ["const"] = "weld", ["r"] = "0", ["g"] = "0", ["b"] = "0",
		["spritesize"] = "128", ["starton"] = "0",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["directional"] = Num( "directional" ) != 0, ["radiant"] = Num( "radiant" ) != 0, ["glow"] = Num( "glow" ) != 0,
		["brightness"] = Num( "brightness" ), ["size"] = Num( "size" ), ["R"] = Num( "r" ), ["G"] = Num( "g" ), ["B"] = Num( "b" ),
		["spritesize"] = Num( "spritesize" ), ["startOn"] = Num( "starton" ) != 0,
	};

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
		}
		else if ( constType == "rope" )
		{
			var length = Math.Clamp( Num( "ropelength" ), 4, 1024 );
			var pos1 = ent.GetModel() == "models/maxofs2d/light_tubular.mdl" ? new Vec3( 0, 0, 5 ) : Vec3.Zero;
			var r = GroupCRope.Make( Env, ent, trace, pos1, length, "cable/rope" );
			ent.GetPhysicsObject()?.Wake();
			if ( r is { } rr )
			{
				if ( rr.Rope is { IsValid: true } rope ) undo.Add( rope );
				undo.Add( rr.Constraint );
			}
		}
		else
			ent.GetPhysicsObject()?.EnableMotion( false ); // freeze
		Env.Undo( WireClass, undo );
		Env.AddCleanup( WireClass, ent );
		return true;
	}
}

/// <summary>
/// wire_latch (lua/wire/stools/latch.lua): three clicks (first entity, second entity, controller). The weld made between the clicks is
/// handed to the controller with SendVars.
/// </summary>
public sealed class LatchTool : WireTool
{
	public override string ToolName => "latch";
	public override string DisplayName => "Weld/Constraint Latch";
	public override string WireClass => "gmod_wire_latch";
	public override string PluralName => "Constraint Latches";
	public override string Category => "Physics/Constraints";
	public override int MaxDefault => 15;
	public override string? LeftHelp => "Choose the first entity to be latched";
	public override string? ReloadHelp => "Cancel";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
	};

	readonly List<IGameEntity?> objects = new();
	IGameEntity? ent1, ent2;
	int bone1, bone2;
	IGameConstraint? constraint;

	/// <summary>TOOL:NumObjects().</summary>
	public int NumObjects => objects.Count;

	void ClearObjects() => objects.Clear();

	/// <summary>MakeWireLatch(Ent1, Ent2, Bone1, Bone2): a weld, null when the two cannot be constrained.</summary>
	IGameConstraint? MakeWireLatch( IGameEntity? e1, IGameEntity? e2, int b1, int b2 )
	{
		var g = Env.World.Game;
		if ( g == null || e1 == null || e2 == null ) return null;
		if ( !g.CanConstrain( e1, b1 ) || !g.CanConstrain( e2, b2 ) ) return null;
		if ( ReferenceEquals( e1.GetPhysicsObjectNum( b1 ), e2.GetPhysicsObjectNum( b2 ) ) ) return null;
		return g.CreateWeld( e1, e2, b1, b2, 0 );
	}

	readonly List<int> bones = new();

	public override bool LeftClick( TraceResult trace )
	{
		if ( trace.Entity is { IsValid: true } pe && pe.IsPlayer() ) return false;
		if ( !Env.IsValidPhysicsObject( trace.Entity, (int)trace.PhysicsBone ) ) return false;

		int num = objects.Count;
		objects.Add( trace.Entity );
		bones.Add( (int)trace.PhysicsBone );

		if ( num > 1 )
		{
			var made = LeftClickMake( trace );
			if ( made.IsTrue ) return true;
			if ( made.Entity == null ) return false; // a boolean: the failure is returned as is
			if ( !made.Entity.IsValid )
			{
				Env.Notify( "Weld latch controller placement failed!", 0, 7 );
				constraint = null;
				ClearObjects();
				Stage = 0;
				return false;
			}
			LeftClickPostMake( made, trace );

			// Send entity and constraint info over to the controller
			if ( Env.DeviceOf( made.Entity ) is WireLatch controller )
			{
				controller.SendVars( ent1, ent2, bone1, bone2, constraint );
				// Initialize controller inputs/outputs
				controller.TriggerInput( "Activate", 1.0, null );
				WireLib.TriggerOutput( controller, "Welded", 1.0 );
			}
			constraint = null;
			ClearObjects();
			Stage = 0;
		}
		else if ( num == 1 )
		{
			ent1 = objects[0]; ent2 = objects[1];
			bone1 = bones[0]; bone2 = bones[1];
			constraint = MakeWireLatch( ent1, ent2, bone1, bone2 );
			if ( constraint is { IsValid: true } ) Stage = 2;
			else
			{
				Env.Notify( "Weld latch invalid!", 0, 7 );
				ClearObjects();
				Stage = 0;
			}
		}
		else Stage = num + 1;
		return true;
	}

	public override bool Reload( TraceResult trace )
	{
		if ( constraint is { IsValid: true } ) constraint.Remove();
		constraint = null;
		ClearObjects();
		Stage = 0;
		return false;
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

/// <summary>wire_pod (lua/wire/stools/pod.lua): links a pod controller to one vehicle.</summary>
public sealed class PodTool : WireTool
{
	public override string ToolName => "pod";
	public override string DisplayName => "Pod Controller";
	public override string WireClass => "gmod_wire_pod";
	public override string PluralName => "Pod Controllers";
	public override string Category => "Vehicle Control";
	public override bool NoLeftOnClass => true;
	public override bool? SingleLink => true;
	public override string LinkedName => "pod";
	public override string? RightHelp => "Select a " + DisplayName + " to link";
	public override string? ReloadHelp => "Unlink everything from a " + DisplayName;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
	};

	protected override (bool Ok, string? Error) Link( IGameEntity controller, IGameEntity target )
		=> Env.DeviceOf( controller ) is WirePod p ? p.LinkEnt( target ) : (false, null);
	protected override (bool Ok, string? Error) Unlink( IGameEntity controller, IGameEntity target )
		=> Env.DeviceOf( controller ) is WirePod p ? (p.UnlinkEnt(), null) : (false, null);
	protected override void UnlinkAll( IGameEntity controller ) => (Env.DeviceOf( controller ) as WirePod)?.UnlinkEnt();
}

/// <summary>wire_sensor (lua/wire/stools/sensor.lua): links a beacon sensor to one beacon.</summary>
public sealed class SensorTool : WireTool
{
	public override string ToolName => "sensor";
	public override string DisplayName => "Beacon Sensor";
	public override string WireClass => "gmod_wire_sensor";
	public override string PluralName => "Beacon Sensors";
	public override string Category => "Detection/Beacon";
	public override string? FallbackModel => "models/props_lab/huladoll.mdl";
	public override bool? SingleLink => true;
	public override string LinkedName => "beacon";
	public override string? RightHelp => "Select a " + DisplayName + " to link";
	public override string? ReloadHelp => "Unlink everything from a " + DisplayName;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["xyz_mode"] = "0", ["outdist"] = "1", ["outbrng"] = "0", ["gpscord"] = "0", ["direction_vector"] = "0",
		["direction_normalized"] = "0", ["target_velocity"] = "0", ["velocity_normalized"] = "0",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["xyz_mode"] = Num( "xyz_mode" ) != 0, ["outdist"] = Num( "outdist" ) != 0, ["outbrng"] = Num( "outbrng" ) != 0,
		["gpscord"] = Num( "gpscord" ) != 0, ["direction_vector"] = Num( "direction_vector" ) != 0,
		["direction_normalized"] = Num( "direction_normalized" ) != 0, ["target_velocity"] = Num( "target_velocity" ) != 0,
		["velocity_normalized"] = Num( "velocity_normalized" ) != 0,
	};

	/// <summary>self.Controller:LinkEnt(ent) / UnlinkEnt(ent): the entity's multiple results (success, message).</summary>
	(bool Ok, string? Error) CallSensor( IGameEntity c, string fn, IGameEntity? t )
	{
		if ( Env.LookupDevice( c ) is not WireEntDevice d ) return (false, null);
		var (has, r) = WireEntHost.For( d.World ).CallLua( d, fn, t );
		if ( !has ) return (false, null);
		return r is System.Collections.IList l ? (Lua.Truthy( l.Count > 0 ? l[0] : null ), l.Count > 1 ? l[1] as string : null) : (Lua.Truthy( r ), null);
	}
	protected override (bool Ok, string? Error) Link( IGameEntity controller, IGameEntity target ) => CallSensor( controller, "LinkEnt", target );
	protected override (bool Ok, string? Error) Unlink( IGameEntity controller, IGameEntity target ) => CallSensor( controller, "UnlinkEnt", target );
	protected override void UnlinkAll( IGameEntity controller ) => CallSensor( controller, "UnlinkEnt", null );
}

/// <summary>wire_rom (lua/wire/stools/rom.lua): a dupeable hard drive flagged as ROM.</summary>
public sealed class RomTool : WireTool
{
	public override string ToolName => "rom";
	public override string DisplayName => "Memory - ROM";
	public override string WireClass => "gmod_wire_dhdd";
	public override string PluralName => "Memory ROMs";
	public override string Category => "Advanced";
	public override string MaxLimitName => "wire_dhdds";
	// the model convar is declared inside `if CLIENT` in the Lua, so the server falls back to the oil drum
	public override string? FallbackModel => "models/props_c17/oildrum001.mdl";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_gate.mdl",
	};

	protected override IGameEntity? MakeEnt( string model, Ang ang, TraceResult trace )
	{
		var rom = Env.MakeWireEnt( "gmod_wire_dhdd", trace.HitPos, ang, model, GetConVars() );
		if ( rom is { IsValid: true } && Env.DeviceOf( rom ) is WireEntDevice { Scripted: GmodWireDhdd d } )
		{
			d.ROM = true; // rom.ROM = true
			d.SetOverlayText( "ROM" );
		}
		return rom;
	}
}
