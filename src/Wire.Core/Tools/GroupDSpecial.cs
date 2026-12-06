using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Tools;

/// <summary>wire_spawner (lua/wire/stools/spawner.lua): turns a prop into a Prop Spawner; no ghost.</summary>
public sealed class SpawnerTool : GroupDTool
{
	public override string ToolName => "spawner";
	public override string DisplayName => "Prop Spawner";
	public override string WireClass => "gmod_wire_spawner";
	public override string PluralName => "Prop Spawners";
	public override string Category => "Physics";
	public override int MaxDefault => 10;
	public override string? LeftHelp => "Click a prop to turn it into a " + DisplayName;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["delay"] = "0", ["undo_delay"] = "0", ["spawn_effect"] = "0",
	};

	/// <summary>TOOL:Think() end: the ghost is disabled.</summary>
	public override (Ang Angle, Vec3 Pos)? UpdateGhost( IGameEntity ghost, TraceResult trace ) => null;

	public override bool LeftClick( TraceResult trace )
	{
		var ent = trace.Entity;
		if ( ent is not { IsValid: true } ) return false;
		if ( ent.ClassName != "prop_physics" && ent.ClassName != "gmod_wire_spawner" ) return false;

		var delay = Num( "delay" );
		var undoDelay = Num( "undo_delay" );
		var spawnEffect = Num( "spawn_effect" );
		// In multiplayer the delay is clamped
		if ( !Env.World.GameOrEmpty.SinglePlayer() && delay < 0.1 ) delay = 0.1;
		if ( ent.ClassName == "gmod_wire_spawner" )
		{
			Env.Setup( ent, new Dictionary<string, object> { ["delay"] = delay, ["undo_delay"] = undoDelay, ["spawn_effect"] = spawnEffect } );
			return true;
		}

		if ( !Env.CheckLimit( "wire_spawners" ) ) return false;
		var phys = ent.GetPhysicsObject();
		if ( phys is not { IsValid: true } ) return false;

		var c = ent.GetColor();
		var preserveMotion = phys.IsMotionEnabled();
		var spawner = Env.MakeWireEnt( WireClass, ent.GetPos(), ent.GetAngles(), ent.GetModel(), new Dictionary<string, object>
		{
			["delay"] = delay, ["undo_delay"] = undoDelay, ["spawn_effect"] = spawnEffect, ["mat"] = ent.GetMaterial(),
			["r"] = c.R, ["g"] = c.G, ["b"] = c.B, ["a"] = c.A, ["skin"] = ent.GetSkin(),
		} );
		if ( spawner is not { IsValid: true } ) return false;

		if ( spawner.GetPhysicsObject() is { IsValid: true } po ) po.EnableMotion( preserveMotion );
		ent.Remove();
		Env.Undo( "gmod_wire_spawner", new List<object> { spawner } );
		return true;
	}
}

/// <summary>
/// wire_wheel (lua/wire/stools/wheel.lua). approximation: the motor constraint, DeleteOnRemove and the cleanup of constraints are host
/// facilities (<see cref="IToolEnvGroupD"/>); without them the wheel is placed but no motor is made.
/// </summary>
public sealed class WheelTool : GroupDTool
{
	public override string ToolName => "wheel";
	public override string DisplayName => "Wheel";
	public override string WireClass => "gmod_wire_wheel";
	public override string PluralName => "Wheels";
	public override string Category => "Physics/Force";
	public override int MaxDefault => 30;
	public override string? LeftHelp => "Attach a wheel";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["torque"] = "3000", ["friction"] = "1", ["nocollide"] = "1", ["forcelimit"] = "0", ["fwd"] = "1", ["bck"] = "-1", ["stop"] = "0",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["fwd"] = Num( "fwd" ), ["bck"] = Num( "bck" ), ["stop"] = Num( "stop" ), ["BaseTorque"] = Num( "torque" ),
	};

	public override string GetModel()
	{
		var m = Owner.GetInfo( "wheel_model" );
		return CheckValidModel( m ) ? m! : "models/props_c17/oildrum001.mdl";
	}

	public override Ang GetAngle( TraceResult trace )
		=> SourceMath.VectorAngles( trace.HitNormal ) + new Ang( Owner.GetInfoNum( "wheel_rx", 0 ), Owner.GetInfoNum( "wheel_ry", 0 ), Owner.GetInfoNum( "wheel_rz", 0 ) );

	/// <summary>TOOL:SetPos(ent, trace) of the wheel.</summary>
	Vec3 WheelPos( IGameEntity ent, TraceResult trace )
	{
		var p = ent.GetPos();
		var offset = p - ent.NearestPoint( p - trace.HitNormal * 512 );
		return trace.HitPos + offset + trace.HitNormal;
	}

	public override (Ang Angle, Vec3 Pos)? UpdateGhost( IGameEntity ghost, TraceResult trace )
	{
		if ( !trace.Hit ) return null;
		if ( trace.Entity is { IsValid: true } e && (e.IsPlayer() || e.IsNPC() || e.ClassName == WireClass) ) return null;
		return (GetAngle( trace ), WheelPos( ghost, trace ));
	}

	protected override IGameEntity? MakeEnt( string model, Ang ang, TraceResult trace )
	{
		var settings = GetConVars();
		double fwd = Num( "fwd" ), bck = Num( "bck" ), stop = Num( "stop" );
		if ( fwd == stop || bck == stop || fwd == bck ) return null;

		var ent = Env.MakeWireEnt( WireClass, trace.HitPos, ang, model, settings );
		if ( ent is not { IsValid: true } ) return null;
		Env.SetPos( ent, WheelPos( ent, trace ) );
		var phys = ent.GetPhysicsObject();
		phys?.Wake();

		if ( Env is not IToolEnvGroupD gd || trace.Entity is not { IsValid: true } target ) return ent;
		var targetPhys = target.GetPhysicsObjectNum( (int)trace.PhysicsBone );
		if ( phys == null || targetPhys == null ) return ent;

		var lpos1 = phys.WorldToLocal( ent.GetPos() + trace.HitNormal );
		var lpos2 = targetPhys.WorldToLocal( trace.HitPos );
		var m = gd.CreateMotor( ent, target, (int)trace.PhysicsBone, lpos1, lpos2, Num( "friction" ), 1000, 0, Num( "nocollide" ), Num( "forcelimit" ) );
		if ( m == null ) return ent;

		Env.Undo( WireClass, new List<object> { m.Axis, m.Motor, ent } );
		gd.AddCleanup( WireClass, m.Axis );
		gd.AddCleanup( WireClass, (IGameConstraint)m.Motor );
		Env.AddCleanup( WireClass, ent );

		if ( Node<WireWheel>( ent ) is { } wheel )
		{
			gd.DeleteOnRemove( target, ent );
			wheel.SetMotor( m.Motor );
			wheel.Direction = m.Direction;
			wheel.SetAxisFromDirection( trace.HitNormal );
			Env.World.GameOrEmpty.Effect( "wheel_indicator", ent, wheel.Axis );
		}
		return ent;
	}

	/// <summary>The motor is made in MakeEnt, so there is nothing more to do.</summary>
	protected override bool LeftClickPostMake( Made made, TraceResult trace ) => false;
}

/// <summary>wire_value (lua/wire/stools/value.lua): the values the owner has configured live on the server (playerValues).</summary>
public sealed class ValueTool : GroupDTool
{
	const string PlayerValuesKey = "wire_value_playervalues";

	public override string ToolName => "value";
	public override string DisplayName => "Constant Value";
	public override string WireClass => "gmod_wire_value";
	public override string PluralName => "Constant Values";
	public override string Category => "Input, Output";
	public override string? RightHelp => "Copy settings";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/kobilica/value.mdl", ["modelsize"] = "", ["guesstype"] = "1",
	};

	static Dictionary<IGamePlayer, IReadOnlyList<ValueEntry>> Table( WireWorld world )
	{
		if ( !world.Globals.TryGetValue( PlayerValuesKey, out var t ) ) world.Globals[PlayerValuesKey] = t = new Dictionary<IGamePlayer, IReadOnlyList<ValueEntry>>();
		return (Dictionary<IGamePlayer, IReadOnlyList<ValueEntry>>)t;
	}

	/// <summary>net.Receive("wire_value_values"): the client sent its edited values.</summary>
	public static void Receive( WireWorld world, IGamePlayer ply, IReadOnlyList<ValueEntry> values ) => Table( world )[ply] = values;

	/// <summary>The values stored for a player (playerValues[ply]), null when none.</summary>
	public static IReadOnlyList<ValueEntry>? ValuesOf( WireWorld world, IGamePlayer ply ) => Table( world ).TryGetValue( ply, out var v ) ? v : null;

	public override IReadOnlyDictionary<string, object> GetConVars()
		=> new Dictionary<string, object> { ["value"] = ValuesOf( Env.World, Owner ) ?? (IReadOnlyList<ValueEntry>)Array.Empty<ValueEntry>() };

	public override bool RightClick( TraceResult trace )
	{
		if ( !IsClass( trace.Entity, "gmod_wire_value" ) ) return false;
		var values = (Node<WireEntDevice>( trace.Entity )?.Scripted as GmodWireValue)?.value as IReadOnlyList<ValueEntry>; // trace.Entity.value
		Table( Env.World )[Owner] = values ?? Array.Empty<ValueEntry>();
		if ( Env is IToolEnvGroupD gd )
		{
			// netWriteValues: at most 20 rows, each Value cut to 3000 characters
			var send = new List<ValueEntry>();
			var src = values ?? Array.Empty<ValueEntry>();
			var amount = Math.Max( 0, Math.Min( src.Count, 20 ) );
			for ( int i = 0; i < amount; i++ )
				send.Add( new ValueEntry( src[i].DataType, src[i].Value.Length > 3000 ? src[i].Value.Substring( 0, 3000 ) : src[i].Value ) );
			gd.SendValues( send );
		}
		return false;
	}
}

/// <summary>wire_waypoint (lua/wire/stools/waypoint.lua): a two stage tool; right click picks the waypoint to link from.</summary>
public sealed class WaypointTool : GroupDTool
{
	GmodWireWaypoint? srcWaypoint;
	IGameEntity? oldWaypoint;

	/// <summary>The translated waypoint standing on the engine entity.</summary>
	GmodWireWaypoint? Wp( IGameEntity? e ) => e != null && Env.LookupDevice( e ) is WireEntDevice { Scripted: GmodWireWaypoint w } ? w : null;

	public override string ToolName => "waypoint";
	public override string DisplayName => "Waypoint";
	public override string WireClass => "gmod_wire_waypoint";
	public override string PluralName => "Waypoints";
	public override string Category => "Detection/Beacon";
	public override int MaxDefault => 30;
	public override string? LeftHelp => "Create/Update " + DisplayName;
	public override string? RightHelp => "Link to next waypoint";
	public override string? ReloadHelp => "Remove link to next waypoint";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/props_lab/powerbox02d.mdl", ["range"] = "150", ["alink"] = "0", ["createflat"] = "1",
	};
	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object> { ["range"] = Num( "range" ) };

	public override bool LeftClick( TraceResult trace )
	{
		if ( trace.Entity is { IsValid: true } pe && pe.IsPlayer() ) return false;
		if ( !Env.IsValidPhysicsObject( trace.Entity, (int)trace.PhysicsBone ) ) return false;

		if ( Stage == 1 )
		{
			Stage = 0;
			var src = srcWaypoint;
			srcWaypoint = null;
			if ( IsClass( trace.Entity, "gmod_wire_waypoint" ) && src is { } && src.IsValid() )
			{
				src!.SetNextWaypoint( Wp( trace.Entity ) );
				return true;
			}
			return false;
		}

		var made = LeftClickMake( trace );
		if ( made.IsTrue ) return true;
		var ret = LeftClickPostMake( made, trace );

		// Auto-link (itsbth)
		if ( oldWaypoint is { IsValid: true } && Num( "alink" ) == 1 )
			Wp( oldWaypoint )?.SetNextWaypoint( Wp( made.Entity ) );
		oldWaypoint = made.Entity;
		return ret;
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( Stage == 0 && IsClass( trace.Entity, "gmod_wire_waypoint" ) )
		{
			srcWaypoint = Wp( trace.Entity );
			Stage = 1;
			return true;
		}
		return LeftClick( trace );
	}

	public override bool Reload( TraceResult trace )
	{
		if ( Stage != 0 ) return false;
		if ( IsClass( trace.Entity, "gmod_wire_waypoint" ) )
		{
			Wp( trace.Entity )?.SetNextWaypoint( null );
			return true;
		}
		return false;
	}
}

/// <summary>wire_textscreen (lua/wire/stools/textscreen.lua)</summary>
public sealed class TextScreenTool : GroupDTool
{
	public override string ToolName => "textscreen";
	public override string DisplayName => "Text Screen";
	public override string WireClass => "gmod_wire_textscreen";
	public override string PluralName => "Text Screens";
	public override string Category => "Visuals/Screens";
	public override string? RightHelp => "Copy settings";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/kobilica/wiremonitorbig.mdl", ["tsize"] = "10", ["tjust"] = "1", ["valign"] = "0", ["tfont"] = "Arial",
		["tred"] = "255", ["tblue"] = "255", ["tgreen"] = "255", ["tbgred"] = "0", ["tbgblue"] = "0", ["tbggreen"] = "0",
		["ninputs"] = "3", ["createflat"] = "1", ["text"] = "",
	};

	static double Clamp255( double v ) => Math.Max( 0, Math.Min( 255, v ) );

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["text"] = Info( "text" ), ["chrPerLine"] = 16 - Num( "tsize" ), ["textJust"] = Num( "tjust" ), ["valign"] = Num( "valign" ),
		["tfont"] = Info( "tfont" ), ["fgr"] = Clamp255( Num( "tred" ) ), ["fgg"] = Clamp255( Num( "tgreen" ) ), ["fgb"] = Clamp255( Num( "tblue" ) ),
		["bgr"] = Num( "tbgred" ), ["bgg"] = Num( "tbggreen" ), ["bgb"] = Num( "tbgblue" ),
	};

	public override bool RightClick( TraceResult trace )
	{
		if ( trace.Entity is { IsValid: true } p && p.IsPlayer() ) return false;
		if ( !IsClass( trace.Entity, "gmod_wire_textscreen" ) || Node<WireTextScreen>( trace.Entity ) is not { } ts ) return false;
		Env.SetConVar( "wire_textscreen_text", ts.Text );
		Env.SetConVar( "wire_textscreen_model", trace.Entity!.GetModel() );
		Env.SetConVar( "wire_textscreen_tsize", Lua.Num( 16 - ts.CharsPerLine ) );
		Env.SetConVar( "wire_textscreen_tjust", Lua.Num( ts.TextJust ) );
		Env.SetConVar( "wire_textscreen_valign", Lua.Num( ts.VAlign ) );
		Env.SetConVar( "wire_textscreen_tfont", ts.Font );
		Env.SetConVar( "wire_textscreen_tred", Lua.Num( ts.Fg.R ) );
		Env.SetConVar( "wire_textscreen_tgreen", Lua.Num( ts.Fg.G ) );
		Env.SetConVar( "wire_textscreen_tblue", Lua.Num( ts.Fg.B ) );
		Env.SetConVar( "wire_textscreen_tbgred", Lua.Num( ts.Bg.R ) );
		Env.SetConVar( "wire_textscreen_tbggreen", Lua.Num( ts.Bg.G ) );
		Env.SetConVar( "wire_textscreen_tbgblue", Lua.Num( ts.Bg.B ) );
		return true;
	}
}

/// <summary>wire_textreceiver (lua/wire/stools/textreceiver.lua)</summary>
public sealed class TextReceiverTool : GroupDTool
{
	public override string ToolName => "textreceiver";
	public override string DisplayName => "Text Receiver";
	public override string WireClass => "gmod_wire_textreceiver";
	public override string PluralName => "Text Receivers";
	public override string Category => "Input, Output/Keyboard Interaction";
	public override int MaxDefault => 10;
	public override string? RightHelp => "Copy settings";

	public override IReadOnlyDictionary<string, string> ClientConVar
	{
		get
		{
			var d = new Dictionary<string, string> { ["case_insensitive"] = "1", ["use_lua_patterns"] = "0", ["num_matches"] = "1", ["match1"] = "Hello World" };
			for ( int i = 2; i <= 24; i++ ) d["match" + i] = "";
			d["model"] = "models/jaanus/wiretool/wiretool_range.mdl";
			return d;
		}
	}

	public override IReadOnlyDictionary<string, object> GetConVars()
	{
		var n = (int)Math.Max( 0, Math.Min( 24, Num( "num_matches" ) ) );
		var matches = new List<string>();
		for ( int i = 1; i <= n; i++ ) matches.Add( Info( "match" + i ) );
		return new Dictionary<string, object>
		{
			["UseLuaPatterns"] = Flag( "use_lua_patterns" ), ["Matches"] = string.Join( "\n", matches ), ["CaseInsensitive"] = Flag( "case_insensitive" ),
		};
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( !IsClass( trace.Entity, "gmod_wire_textreceiver" ) || Node<WireTextReceiver>( trace.Entity ) is not { } tr ) return false;
		Env.SetConVar( "wire_textreceiver_use_lua_patterns", tr.UseLuaPatterns ? "1" : "0" );
		Env.SetConVar( "wire_textreceiver_case_insensitive", tr.CaseInsensitive ? "1" : "0" );
		for ( int i = 0; i < tr.Matches.Count && i < 24; i++ ) Env.SetConVar( "wire_textreceiver_match" + (i + 1), tr.Matches[i] );
		Owner.ChatPrint( "Text receiver settings copied." );
		return false;
	}
}
