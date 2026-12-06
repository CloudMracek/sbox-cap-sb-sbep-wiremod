using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Tools;

/// <summary>A constraint-tool object slot (TOOL:SetObject).</summary>
public sealed class ToolObject
{
	public IGameEntity? Ent;
	public int Bone;
	public Vec3 WPos, LPos, Normal;

	/// <summary>SetObject(n, ent, pos, phys, bone, normal): the local position is in the physics object.</summary>
	public static ToolObject From( TraceResult t, Vec3? pos = null )
	{
		var p = pos ?? t.HitPos;
		return new ToolObject
		{
			Ent = t.Entity, Bone = (int)t.PhysicsBone, WPos = p, Normal = t.HitNormal,
			LPos = t.Entity == null ? p : (t.Entity.GetPhysicsObjectNum( (int)t.PhysicsBone ) is { } ph ? ph.WorldToLocal( p ) : t.Entity.WorldToLocal( p )),
		};
	}
}

/// <summary>wire_clutch (lua/wire/stools/clutch.lua). The client link overlay (Send_Links / DrawHUD) is not ported.</summary>
public sealed class ClutchTool : GroupETool
{
	public override string ToolName => "clutch";
	public override string DisplayName => "Clutch";
	public override string WireClass => "gmod_wire_clutch";
	public override string PluralName => "Clutchs";
	public override string Category => "Physics";
	public override int MaxDefault => 8;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["model"] = "models/jaanus/wiretool/wiretool_siren.mdl" };
	public override string? RightHelp => "Select a clutch controller, then link two entities";
	public override string? ReloadHelp => "Remove clutch links of the entity";

	/// <summary>The translated gmod_wire_clutch behind the controller entity.</summary>
	GmodWireClutch? ClutchOf( IGameEntity? e ) => Dev<WireEntDevice>( e )?.Scripted as GmodWireClutch;

	/// <summary>CreateConVar("wire_clutch_maxlinks", 10).</summary>
	public double MaxLinks { get; set; } = 10;
	IGameEntity? ent1;

	void SelectController( IGameEntity? c ) => Controller = c;

	protected override void LeftClickUpdate( TraceResult trace ) => SelectController( trace.Entity );
	protected override void PostMake( IGameEntity ent, TraceResult trace ) => SelectController( ent );

	public override bool RightClick( TraceResult trace )
	{
		if ( !Valid( Controller ) ) { Owner.PrintMessage( 3, "Select a clutch controller with left click first" ); return false; }
		var e = trace.Entity;
		if ( e == null || (!e.IsValid && !e.IsWorld()) || e.IsPlayer() ) return false;
		var clutch = ClutchOf( Controller );
		if ( clutch == null ) return false;
		if ( Stage == 0 )
		{
			if ( e.IsWorld() ) { Owner.PrintMessage( 3, "Select a valid entity" ); return false; }
			if ( clutch.clutch_ballsockets.Count >= MaxLinks )
			{
				Owner.PrintMessage( 3, "A maximum of " + Lua.Num( MaxLinks ) + " links are allowed per clutch controller" );
				return false;
			}
			ent1 = e; Stage = 1;
			return true;
		}
		if ( e == ent1 ) { Owner.PrintMessage( 3, "Select a different entity" ); return false; }
		var gw = GmodWorld.For( Env.World );
		gw.Enter();
		if ( clutch.ClutchExists( gw.Wrap( ent1! ), gw.Wrap( e ) ) ) { Owner.PrintMessage( 3, "Entities have already been registered to this controller!" ); return true; }
		clutch.AddClutch( gw.Wrap( ent1! ), gw.Wrap( e ) );
		Owner.AddNotify( "Entities registered with clutch controller", 0, 7 );
		ent1 = null; Stage = 0;
		return true;
	}

	public override bool Reload( TraceResult trace )
	{
		if ( Stage == 1 ) { ent1 = null; Stage = 0; return false; }
		if ( Valid( Controller ) )
		{
			var e = trace.Entity;
			if ( e != null && e.IsWorld() ) { Stage = 0; Controller = null; }
			else if ( ClutchOf( Controller ) is { } clutch )
			{
				GmodWorld.For( Env.World ).Enter();
				foreach ( var s in clutch.clutch_ballsockets.ToArray() )
					if ( s.Ent1.Backing == e || s.Ent2.Backing == e ) clutch.RemoveClutch( s );
			}
			SelectController( Controller );
			return true;
		}
		return false;
	}

	/// <summary>TOOL:Holster.</summary>
	public void Holster() { ent1 = null; Stage = 0; }
}

/// <summary>wire_hudindicator (lua/wire/stools/hudindicator.lua). The client NWBool of Think is not ported.</summary>
public sealed class HudIndicatorTool : GroupETool
{
	public override string ToolName => "hudindicator";
	public override string DisplayName => "Hud Indicator";
	public override string WireClass => "gmod_wire_hudindicator";
	public override string PluralName => "Hud Indicators";
	public override string Category => "Visuals/Indicators";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_siren.mdl", ["a"] = "0", ["ar"] = "255", ["ag"] = "0", ["ab"] = "0", ["aa"] = "255",
		["b"] = "1", ["br"] = "0", ["bg"] = "255", ["bb"] = "0", ["ba"] = "255", ["rotate90"] = "0", ["material"] = "models/debug/debugwhite",
		["showinhud"] = "0", ["huddesc"] = "", ["hudaddname"] = "0", ["hudshowvalue"] = "0", ["hudx"] = "22", ["hudy"] = "200", ["hudstyle"] = "0",
		["allowhook"] = "1", ["hookhidehud"] = "0", ["fullcircleangle"] = "0", ["registerdelete"] = "0",
	};
	// WireToolSetup.SetupLinking(true, "vehicle"); RightClick, Reload and Think are the tool's own below, as in the Lua
	public override bool? SingleLink => true;
	public override string LinkedName => "vehicle";
	public override string? RightHelp => "Hook/unhook another player's HUD Indicator";
	public override string? ReloadHelp => "Link to a vehicle (use it on the indicator again to unlink)";

	static double Min255( double v ) => Math.Min( v, 255 );
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["a"] = Num( "a" ), ["ar"] = Min255( Num( "ar" ) ), ["ag"] = Min255( Num( "ag" ) ), ["ab"] = Min255( Num( "ab" ) ), ["aa"] = Min255( Num( "aa" ) ),
		["b"] = Num( "b" ), ["br"] = Min255( Num( "br" ) ), ["bg"] = Min255( Num( "bg" ) ), ["bb"] = Min255( Num( "bb" ) ), ["ba"] = Min255( Num( "ba" ) ),
		["material"] = Info( "material" ), ["showinhud"] = Flag( "showinhud" ), ["huddesc"] = Info( "huddesc" ), ["hudaddname"] = Flag( "hudaddname" ),
		["hudshowvalue"] = Num( "hudshowvalue" ), ["hudstyle"] = Num( "hudstyle" ), ["allowhook"] = Flag( "allowhook" ), ["fullcircleangle"] = Num( "fullcircleangle" ),
	};

	public override Ang GetAngle( TraceResult trace )
	{
		var ang = SourceMath.VectorAngles( trace.HitNormal );
		var model = GetModel();
		if ( model == "models/props_borealis/bluebarrel001.mdl" || model == "models/props_junk/PopCan01a.mdl" ) return ang + new Ang( 270, 0, 0 );
		if ( model == "models/props_trainstation/trainstation_clock001.mdl" || model == "models/segment.mdl" || model == "models/segment2.mdl" )
			return ang + new Ang( 0, 0, Num( "rotate90" ) * 90 );
		return ang + new Ang( 90, 0, 0 );
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( !IsClass( trace, WireClass! ) ) return false;
		var ent = trace.Entity!;
		bool hookHide = Num( "hookhidehud" ) > 0;
		if ( ent.GetPlayer() == Owner ) { Env.Notify( "You cannot hook your own HUD Indicators!", 0, 7 ); return false; }
		var dev = Dev<WireHudIndicator>( ent );
		if ( dev == null ) return false;
		if ( !dev.CheckRegister( Owner ) )
		{
			if ( !dev.AllowHook ) { Env.Notify( "You are not allowed to hook this HUD Indicator.", 0, 7 ); return false; }
			dev.RegisterPlayer( Owner, hookHide );
		}
		else dev.UnRegisterPlayer( Owner );
		return true;
	}

	public override bool Reload( TraceResult trace )
	{
		if ( Stage == 0 )
		{
			if ( IsClass( trace, WireClass! ) ) { Controller = trace.Entity; Stage = 1; return true; }
			return false;
		}
		if ( !Valid( Controller ) ) { Stage = 0; Controller = null; return false; }
		var dev = Dev<WireHudIndicator>( Controller );
		if ( dev == null ) { Stage = 0; return false; }
		if ( trace.Entity != Controller )
		{
			var (ok, msg) = dev.LinkEnt( trace.Entity );
			if ( ok ) Env.Notify( "Linked entity: " + trace.Entity + " to the " + DisplayName, 0, 5 );
			else { Env.Notify( msg ?? "Could not link " + DisplayName, 1, 5 ); return false; }
		}
		else
		{
			dev.UnlinkEnt();
			Env.Notify( "Unlinked " + DisplayName, 0, 5 );
		}
		Stage = 0;
		return true;
	}
}

/// <summary>
/// wire_gates (lua/wire/stools/gates.lua). approximation: gmod_wire_gate is not in the entity registry, so the gate is made by
/// <see cref="IToolEnvE.MakeGate"/>.
/// </summary>
public sealed class GatesTool : GroupETool
{
	public override string ToolName => "gates";
	public override string DisplayName => "Gates";
	public override string WireClass => "gmod_wire_gate";
	public override string PluralName => "Gates";
	public override string Category => "Chips, Gates";
	public override int MaxDefault => 100;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_gate.mdl", ["parent"] = "0", ["noclip"] = "1", ["angleoffset"] = "0", ["action"] = "+", ["searchresultnum"] = "28",
	};
	public override string? LeftHelp => "Create/Update Gate";
	public override string? RightHelp => "Copy Gate";
	public override string? ReloadHelp => "Increase angle offset by 45 degrees";

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object> { ["action"] = Info( "action" ), ["noclip"] = Num( "noclip" ) == 1 };

	public override Ang GetAngle( TraceResult trace ) => SourceMath.RotateAroundAxis( base.GetAngle( trace ), trace.HitNormal, Num( "angleoffset" ) );

	protected override IGameEntity? MakeEnt( string model, Ang ang, TraceResult trace )
		=> Host.MakeGate( Info( "action" ), Num( "noclip" ) == 1, trace.HitPos, ang, model );

	protected override void LeftClickUpdate( TraceResult trace )
	{
		if ( Dev<Wire.Gates.WireGate>( trace.Entity ) is { } g ) g.Setup( Info( "action" ), Num( "noclip" ) == 1 );
		else base.LeftClickUpdate( trace );
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( !IsClass( trace, WireClass! ) ) return false;
		var g = Dev<Wire.Gates.WireGate>( trace.Entity );
		if ( g?.ActionKey == null ) return false;
		var name = Wire.Gates.GateActions.Get( g.ActionKey )?.Name ?? g.ActionKey;
		Env.SetConVar( "wire_gates_action", g.ActionKey );
		Owner.ChatPrint( "Gate copied ('" + name + "')." );
		return true;
	}

	public override bool Reload( TraceResult trace )
	{
		if ( Owner.KeyDown( InSpeed ) )
		{
			if ( trace.Hit && trace.Entity is { IsValid: true } e && e.GetParent() is { IsValid: true } )
			{
				Env.Unparent( e, e.GetPos() );
				Owner.ChatPrint( "Entity unparented." );
				return true;
			}
			return false;
		}
		if ( Env.World.Game?.SinglePlayer() == true )
			Env.SetConVar( "wire_gates_angleoffset", Lua.Num( (Num( "angleoffset" ) + 45) % 360 ) );
		return false;
	}
}

/// <summary>wire_vthruster (lua/wire/stools/vthruster.lua).</summary>
public sealed class VThrusterTool : GroupETool
{
	public override string ToolName => "vthruster";
	public override string DisplayName => "Vector Thruster";
	public override string WireClass => "gmod_wire_vectorthruster";
	public override string PluralName => "Vector Thrusters";
	public override string Category => "Physics/Force";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["force"] = "1500", ["force_min"] = "0", ["force_max"] = "10000", ["model"] = "models/jaanus/wiretool/wiretool_speed.mdl", ["bidir"] = "1",
		["soundname"] = "", ["oweffect"] = "fire", ["uweffect"] = "same", ["owater"] = "1", ["uwater"] = "1", ["mode"] = "0", ["angleinputs"] = "0", ["lengthismul"] = "0",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["force"] = Num( "force" ), ["force_min"] = Num( "force_min" ), ["force_max"] = Num( "force_max" ), ["oweffect"] = Info( "oweffect" ), ["uweffect"] = Info( "uweffect" ),
		["owater"] = Num( "owater" ) != 0, ["uwater"] = Num( "uwater" ) != 0, ["bidir"] = Num( "bidir" ) != 0, ["soundname"] = Info( "soundname" ),
		["mode"] = Num( "mode" ), ["angleinputs"] = Num( "angleinputs" ) != 0, ["lengthismul"] = Num( "lengthismul" ) != 0,
	};

	ToolObject? anchor, thruster;
	double degrees;

	public override bool LeftClick( TraceResult trace )
	{
		if ( anchor == null )
		{
			if ( trace.Entity is { IsValid: true } p && p.IsPlayer() ) return false;
			if ( !Env.IsValidPhysicsObject( trace.Entity, (int)trace.PhysicsBone ) ) return false;
			var made = LeftClickMake( trace );
			if ( made.IsTrue ) return true;
			if ( Valid( made.Entity ) )
			{
				var ent = made.Entity!;
				Env.Undo( "WireVThruster", new List<object> { ent } );
				Env.AddCleanup( "wire_vthrusters", ent );
				ent.GetPhysicsObject()?.EnableMotion( false );
				anchor = ToolObject.From( trace );
				thruster = new ToolObject { Ent = ent, Bone = 0, WPos = trace.HitPos, Normal = trace.HitNormal };
				Stage = 1;
			}
		}
		else
		{
			var th = thruster!.Ent!;
			var weld = Env.Weld( th, anchor.Ent, anchor.Bone, false );
			if ( weld != null ) Env.AddCleanup( "wire_vthrusters", th );
			th.GetPhysicsObject()?.EnableMotion( true );
			anchor = thruster = null; Stage = 0;
		}
		return true;
	}

	public override void Think()
	{
		if ( thruster?.Ent is { } th )
		{
			degrees += Host.MouseX() * 0.05;
			double ra = degrees;
			if ( Owner.KeyDown( InSpeed ) ) ra = Math.Round( ra / 45, MidpointRounding.AwayFromZero ) * 45;
			var n = thruster.Normal;
			var ang = SourceMath.VectorAngles( n );
			ang = ang with { P = ang.P + 90 };
			ang = SourceMath.RotateAroundAxis( ang, n, ra );
			th.SetAngles( ang );
			th.GetPhysicsObject()?.Wake();
		}
		else base.Think();
	}

	/// <summary>TOOL:Holster: the unplaced thruster is removed.</summary>
	public void Holster()
	{
		if ( thruster?.Ent is { } th && th.IsValid ) Env.World.Game?.NodeOf( th )?.Remove();
		anchor = thruster = null; Stage = 0;
	}
}

/// <summary>
/// wire_hydraulic (lua/wire/stools/hydraulic.lua). approximation: the constraint itself (MakeWireHydraulic) is made by the host
/// (<see cref="IToolEnvE.MakeHydraulic"/>); the stage machine is ported.
/// </summary>
public sealed class HydraulicTool : GroupETool
{
	public override string ToolName => "hydraulic";
	public override string DisplayName => "Hydraulic";
	public override string WireClass => "gmod_wire_hydraulic";
	public override string PluralName => "Hydraulics";
	public override string Category => "Physics/Constraints";
	public override int MaxDefault => 16;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["material"] = "cable/rope", ["width"] = "3", ["speed"] = "16", ["model"] = "models/beer/wiremod/hydraulic.mdl", ["modelsize"] = "", ["fixed"] = "0", ["stretchonly"] = "0",
	};
	public override string? LeftHelp => "Place hydraulic";
	public override string? RightHelp => "Place hydraulic along the hit normal";

	readonly List<ToolObject> objs = new();
	IWireElasticConstraint? constraint;
	IGameRope? rope;

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["material"] = Info( "material" ) is { Length: > 0 } m ? m : "cable/rope", ["width"] = Num( "width" ), ["speed"] = Num( "speed" ),
		["fixed"] = Num( "fixed" ), ["stretchonly"] = Num( "stretchonly" ) != 0,
	};

	protected override IGameEntity? MakeEnt( string model, Ang ang, TraceResult trace )
	{
		var ent = base.MakeEnt( model, ang, trace );
		if ( ent != null && constraint != null && Dev<WireHydraulic>( ent ) is { } h ) h.SetConstraint( constraint, rope );
		return ent;
	}

	protected override void LeftClickUpdate( TraceResult trace )
	{
		var h = Dev<WireHydraulic>( trace.Entity );
		if ( h?.Constraint is not { IsValid: true } old ) return;
		var c = GetConVars();
		var nc = Host.RemakeHydraulic( old, (double)c["width"], (string)c["material"], (double)c["speed"], (double)c["fixed"], (bool)c["stretchonly"], out var nrope );
		if ( nc != null ) h.SetConstraint( nc, nrope );
	}

	void Clear() { objs.Clear(); Stage = 0; }

	public override bool LeftClick( TraceResult trace )
	{
		if ( !trace.Hit || (trace.Entity is { IsValid: true } p && p.IsPlayer()) ) return false;
		if ( !Env.IsValidPhysicsObject( trace.Entity, (int)trace.PhysicsBone ) ) return false;
		int iNum = objs.Count;
		if ( CheckHitOwnClass( trace ) && iNum == 0 ) { LeftClickUpdate( trace ); return true; }
		objs.Add( ToolObject.From( trace ) );
		if ( iNum > 1 )
		{
			if ( constraint is not { IsValid: true } )
			{
				Env.Notify( "Wire Hydraulic Invalid!", 0, 7 );
				Clear();
				return false;
			}
			var made = LeftClickMake( trace );
			if ( made.IsTrue ) return true;
			LeftClickPostMake( made, trace );
			Clear();
		}
		else if ( iNum == 1 )
		{
			var c = GetConVars();
			var o1 = objs[0]; var o2 = objs[1];
			var nc = Host.MakeHydraulic( o1.Ent!, o2.Ent!, o1.Bone, o2.Bone, o1.LPos, o2.LPos, (double)c["width"], (string)c["material"], (double)c["speed"], (double)c["fixed"], (bool)c["stretchonly"], out var nrope );
			if ( nc is not { IsValid: true } )
			{
				Env.Notify( "Wire Hydraulic Invalid!", 0, 7 );
				Clear();
				return false;
			}
			constraint = nc; rope = nrope;
			Env.Undo( WireClass!, new List<object> { nc } );
			if ( nc is IGameEntity cEnt ) Env.AddCleanup( "ropeconstraints", cEnt );
			Stage = 2;
		}
		else Stage = iNum + 1;
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( objs.Count > 1 )
		{
			if ( constraint is not { IsValid: true } ) Clear();
			else return false;
		}
		var filter = new List<IGameEntity> { Owner };
		if ( Valid( trace.Entity ) ) filter.Add( trace.Entity! );
		var game = Env.World.Game;
		if ( game == null ) return false;
		var trace2 = game.TraceLine( new TraceData { Start = trace.HitPos, EndPos = trace.HitPos + trace.HitNormal * 16384, Filter = filter } );
		if ( (!Valid( trace.Entity ) && !Valid( trace2.Entity )) || trace2.Entity == null || !game.CanTool( Owner, trace2.Entity, "wire_hydraulic" ) ) return false;
		return LeftClick( trace ) && LeftClick( trace2 );
	}

	public override bool Reload( TraceResult trace )
	{
		if ( !Valid( trace.Entity ) || trace.Entity!.IsPlayer() ) return false;
		return Host.RemoveConstraints( trace.Entity, "WireHydraulic" );
	}

	public override void Think() { if ( Stage == 2 ) base.Think(); }
}

/// <summary>wire_motor (lua/wire/stools/motor.lua). approximation: constraint creation and physics alignment go through <see cref="IToolEnvE"/>.</summary>
public sealed class MotorTool : GroupETool
{
	public override string ToolName => "motor";
	public override string DisplayName => "Motor";
	public override string WireClass => "gmod_wire_motor";
	public override string PluralName => "Motors";
	public override string Category => "Physics/Force";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["torque"] = "500", ["friction"] = "1", ["nocollide"] = "1", ["forcelimit"] = "0", ["offset"] = "2", ["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
	};

	readonly List<ToolObject> objs = new();
	IWireMotorConstraint? constraint;
	IGameEntity? axis;

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["torque"] = Num( "torque" ), ["friction"] = Num( "friction" ), ["nocollide"] = Num( "nocollide" ), ["forcelimit"] = Num( "forcelimit" ), ["offset"] = Num( "offset" ),
	};

	protected override IGameEntity? MakeEnt( string model, Ang ang, TraceResult trace )
	{
		var ent = base.MakeEnt( model, ang, trace );
		if ( ent != null && Dev<WireMotor>( ent ) is { } m )
		{
			if ( constraint != null ) m.SetConstraint( constraint );
			if ( axis != null ) m.Axis = axis;
		}
		return ent;
	}

	protected override void LeftClickUpdate( TraceResult trace )
	{
		var m = Dev<WireMotor>( trace.Entity );
		if ( m?.Constraint is not { IsValid: true } old ) return;
		var nc = Host.RemakeMotor( old, Num( "friction" ), Num( "torque" ), Num( "nocollide" ), Num( "forcelimit" ), out var ax );
		if ( nc == null ) return;
		m.SetConstraint( nc );
		if ( ax != null ) m.Axis = ax;
	}

	void Clear() { objs.Clear(); Stage = 0; }

	public override bool LeftClick( TraceResult trace )
	{
		if ( Valid( trace.Entity ) && trace.Entity!.IsPlayer() ) return false;
		if ( !Env.IsValidPhysicsObject( trace.Entity, (int)trace.PhysicsBone ) ) return false;
		int iNum = objs.Count;
		if ( CheckHitOwnClass( trace ) && iNum == 0 ) { LeftClickUpdate( trace ); return true; }
		if ( iNum == 0 && !Valid( trace.Entity ) ) return false;
		if ( iNum == 1 && trace.Entity == objs[0].Ent ) return false;

		if ( iNum > 1 )
		{
			if ( constraint is not { IsValid: true } )
			{
				Env.Notify( "Wire Motor Invalid!", 0, 7 );
				Clear();
				return false;
			}
			var made = LeftClickMake( trace );
			if ( made.IsTrue ) return true;
			LeftClickPostMake( made, trace );
			Clear();
		}
		else if ( iNum == 1 )
		{
			var o2 = ToolObject.From( trace );
			objs.Add( o2 );
			var o1 = objs[0];
			var lpos1 = Host.MotorAlign( o1.Ent!, o1.Bone, o1.Normal, o2.Normal, o1.WPos, o2.WPos );
			var c = Host.MakeMotor( o1.Ent!, o2.Ent!, o1.Bone, o2.Bone, lpos1, o2.LPos, Num( "friction" ), Num( "torque" ), Num( "nocollide" ), Num( "forcelimit" ), out var ax );
			constraint = c; axis = ax;
			var undo = new List<object>();
			if ( ax != null ) undo.Add( ax );
			if ( c != null ) undo.Add( c );
			Env.Undo( "gmod_wire_motor", undo );
			if ( ax != null ) Env.AddCleanup( "constraints", ax );
			if ( c is IGameEntity cEnt ) Env.AddCleanup( "constraints", cEnt );
			Stage = 2;
		}
		else
		{
			var offset = Math.Clamp( Num( "offset" ), 0, 1024 );
			objs.Add( ToolObject.From( trace, trace.HitPos + trace.HitNormal * offset ) );
			Stage = iNum + 1;
		}
		return true;
	}

	public override bool RightClick( TraceResult trace ) => false;

	public override bool Reload( TraceResult trace )
	{
		if ( Stage > 0 ) { Clear(); return false; }
		if ( !Valid( trace.Entity ) || trace.Entity!.IsPlayer() ) return false;
		return Host.RemoveConstraints( trace.Entity, "WireMotor" );
	}

	public override void Think() { }
}
