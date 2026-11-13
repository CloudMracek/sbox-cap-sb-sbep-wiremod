using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Wire.Tools;

/// <summary>wire_namer (lua/weapons/gmod_tool/stools/wire_namer.lua): names wire entities (WireLib name of the entity, "WireName" NW2 string).</summary>
public sealed class NamerTool : GroupETool
{
	public override string ToolName => "wire_namer";
	public override string DisplayName => "Namer";
	public override string Category => "Tools";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["name"] = "" };
	public override string? LeftHelp => "Name the component";
	public override string? RightHelp => "Copy the name of the component";
	public override string? ReloadHelp => "Clear the name of the component";

	WireNode? Wire( TraceResult t ) => t.Entity is { IsValid: true } e ? Node( e ) : null;

	public override bool LeftClick( TraceResult trace )
	{
		var n = Wire( trace );
		if ( n == null ) return false;
		n.WireName = Info( "name" );
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		var n = Wire( trace );
		if ( n == null ) return false;
		Env.SetConVar( "wire_namer_name", n.WireName ?? "" );
		return true;
	}

	public override bool Reload( TraceResult trace )
	{
		var n = Wire( trace );
		if ( n == null ) return false;
		n.WireName = null;
		return true;
	}
}

/// <summary>
/// The file-global state of wire_debugger.lua (Components, dbg_line_cache, dbg_linecount_cache) and its "Wire_DebuggerThink" timer.
/// One per world (<see cref="WireWorld.Globals"/>); messages go out through <see cref="Send"/>.
/// </summary>
public sealed class WireDebuggerHub
{
	const string GlobalKey = "wire_debugger_hub";
	public readonly Dictionary<IGamePlayer, List<IGameEntity>> Components = new();
	readonly Dictionary<IGamePlayer, int> lineCount = new();
	readonly Dictionary<IGamePlayer, Dictionary<int, string>> lineCache = new();
	/// <summary>net.Start(name) ... net.Send(ply).</summary>
	public Action<IGamePlayer, string, object[]> Send = ( _, _, _ ) => { };
	readonly WireWorld world;

	WireDebuggerHub( WireWorld world ) => this.world = world;

	public static WireDebuggerHub Get( WireWorld world, Action<IGamePlayer, string, object[]> send )
	{
		if ( !world.Globals.TryGetValue( GlobalKey, out var o ) )
		{
			var hub = new WireDebuggerHub( world );
			world.Globals[GlobalKey] = o = hub;
			world.Timers.Create( "Wire_DebuggerThink", world.GameOrEmpty.SinglePlayer() ? 0.05 : 0.1, 0, hub.Think );
		}
		var h = (WireDebuggerHub)o;
		h.Send = send;
		return h;
	}

	/// <summary>IsWire(entity): WireLib.HasPorts.</summary>
	public bool IsWire( IGameEntity? e )
	{
		if ( e == null ) return false;
		var n = world.Game?.NodeOf( e );
		return n != null && (n.Inputs != null || n.Outputs != null);
	}

	public void UpdateLineCount( IGamePlayer ply, int count )
	{
		if ( !lineCount.TryGetValue( ply, out var c ) || c != count )
		{
			lineCount[ply] = count;
			Send( ply, "WireDbgCount", new object[] { count } );
		}
	}

	public bool IsTracked( IGamePlayer ply, IGameEntity ent ) => Components.TryGetValue( ply, out var l ) && l.Contains( ent );

	public void Add( IGamePlayer ply, IGameEntity ent )
	{
		if ( !Components.TryGetValue( ply, out var l ) ) Components[ply] = l = new List<IGameEntity>();
		l.Add( ent );
	}

	/// <summary>stopDebuggingEntity(ply, ent): true when it was tracked.</summary>
	public bool Stop( IGamePlayer ply, IGameEntity ent )
	{
		var l = Components[ply];
		int k = l.IndexOf( ent );
		if ( k >= 0 ) { l.RemoveAt( k ); lineCache.Remove( ply ); return true; }
		if ( l.Count == 0 )
		{
			UpdateLineCount( ply, 0 );
			Components.Remove( ply );
		}
		return false;
	}

	/// <summary>The Reload: clear the HUD.</summary>
	public void Clear( IGamePlayer ply )
	{
		Components.Remove( ply );
		UpdateLineCount( ply, 0 );
		lineCache.Remove( ply );
	}

	/// <summary>The properties.Add("wire_debugger_start") Receive: adds when the filter holds.</summary>
	public void PropertyStart( IGamePlayer ply, IGameEntity? ent )
	{
		if ( ent is not { IsValid: true } || !IsWire( ent ) || IsTracked( ply, ent ) ) return;
		Add( ply, ent );
	}

	/// <summary>The properties.Add("wire_debugger_stop") Receive.</summary>
	public void PropertyStop( IGamePlayer ply, IGameEntity? ent )
	{
		if ( ent is not { IsValid: true } || !IsWire( ent ) || !IsTracked( ply, ent ) ) return;
		Stop( ply, ent );
	}

	public void Think()
	{
		foreach ( var (ply, cmps) in Components.ToArray() ) UpdateForPlayer( ply, cmps );
	}

	void UpdateForPlayer( IGamePlayer ply, List<IGameEntity> cmps )
	{
		if ( !(ply.IsValid && ply.IsPlayer()) ) { Components.Remove( ply ); return; }
		bool vertical = ply.GetInfoNum( "wire_debugger_orientvertical", 0 ) != 0;
		cmps.RemoveAll( c => !(c.IsValid && IsWire( c )) );
		UpdateLineCount( ply, cmps.Count );
		if ( cmps.Count == 0 ) { Components.Remove( ply ); return; }
		for ( int i = 0; i < cmps.Count; i++ )
		{
			int l = i + 1;
			var text = Describe( cmps[i], vertical );
			if ( !lineCache.TryGetValue( ply, out var cache ) ) lineCache[ply] = cache = new Dictionary<int, string>();
			if ( !cache.TryGetValue( l, out var old ) || old != text )
			{
				Send( ply, "WireDbg", new object[] { vertical, l, text } );
				cache[l] = text;
			}
		}
	}

	/// <summary>The dbginfo line of one component.</summary>
	public string Describe( IGameEntity cmp, bool vertical )
	{
		var node = world.Game!.NodeOf( cmp )!;
		var name = node.WireDebugName;
		if ( string.IsNullOrEmpty( name ) || name == "No Name" ) name = node.ClassName;
		var sb = new StringBuilder( name + " (" + cmp.EntIndex + ") - " );
		bool hasIn = node.Inputs is { Count: > 0 }, hasOut = node.Outputs is { Count: > 0 };
		if ( hasIn )
		{
			if ( vertical ) sb.Append( '\n' );
			sb.Append( "IN: " );
			if ( vertical ) sb.Append( '\n' );
			foreach ( var p in WireLib.Sorted( node.Inputs ) )
			{
				sb.Append( p.Name ).Append( ':' ).Append( FormatPort( p.Type, p.Value, vertical ) );
				sb.Append( vertical ? "\n" : "  " );
			}
		}
		if ( hasOut )
		{
			if ( hasIn ) sb.Append( "\n " );
			if ( node.Inputs == null && vertical ) sb.Append( '\n' );
			sb.Append( "OUT: " );
			if ( vertical ) sb.Append( '\n' );
			foreach ( var p in WireLib.Sorted( node.Outputs ) )
			{
				sb.Append( p.Name ).Append( ':' ).Append( FormatPort( p.Type, p.Value, vertical ) );
				sb.Append( vertical ? "\n" : " " );
			}
		}
		if ( node.Inputs == null && node.Outputs == null ) sb.Append( "No info" );
		return sb.ToString();
	}

	/// <summary>
	/// WireLib.Debugger.formatPort[type](value). approximation: ARRAY, TABLE and the MATRIX types hold E2 values that live outside this
	/// assembly's debugger, so they (like every type without a formatter, e.g. COLOR) show their type name, as the Lua __index default does.
	/// </summary>
	public static string FormatPort( string type, object? value, bool vertical )
	{
		value ??= WireTypes.GetDefault( type );
		switch ( type )
		{
			case "NORMAL": return value is double d ? CPrintf.F( d, 3 ) : type;
			case "STRING": return "\"" + value + "\"";
			case "VECTOR": return value is Vec3 v ? "(" + CPrintf.F( v.X, 1 ) + "," + CPrintf.F( v.Y, 1 ) + "," + CPrintf.F( v.Z, 1 ) + ")" : type;
			case "ANGLE": return value is Ang a ? "(" + CPrintf.F( a.P, 1 ) + "," + CPrintf.F( a.Y, 1 ) + "," + CPrintf.F( a.R, 1 ) + ")" : type;
			case "ENTITY": return value is WireEntityRef { IsValid: true } r ? r.Target!.ToString() ?? "" : "(null)";
			default: return type;
		}
	}
}

/// <summary>wire_debugger (lua/weapons/gmod_tool/stools/wire_debugger.lua), server side: the tracked components, the line cache and the WireDbg net messages.</summary>
public sealed class DebuggerTool : GroupETool
{
	public override string ToolName => "wire_debugger";
	public override string DisplayName => "Debugger";
	public override string Category => "Tools";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["showports"] = "1", ["orientvertical"] = "1" };
	public override string? LeftHelp => "Add component to HUD";
	public override string? RightHelp => "Remove component from HUD";
	public override string? ReloadHelp => "Clear HUD";

	/// <summary>The shared debugger state of this world.</summary>
	public WireDebuggerHub Hub => WireDebuggerHub.Get( Env.World, ( p, m, a ) => Host.Net( p, m, a ) );

	public override bool LeftClick( TraceResult trace )
	{
		var hub = Hub;
		if ( trace.Entity is not { IsValid: true } e || !hub.IsWire( e ) ) return false;
		if ( hub.IsTracked( Owner, e ) ) return false;
		hub.Add( Owner, e );
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		var hub = Hub;
		if ( trace.Entity is not { IsValid: true } e || !hub.IsWire( e ) ) return false;
		if ( !hub.Components.ContainsKey( Owner ) ) return false;
		return hub.Stop( Owner, e );
	}

	public override bool Reload( TraceResult trace )
	{
		Hub.Clear( Owner );
		return false;
	}
}

/// <summary>One wiring of the wire_adv_upload message (flag 1): input name/pos/entity, the nodes, output entity/pos/name.</summary>
public sealed record WireAdvWiring( string InputName, Vec3 InputPos, IGameEntity InputEntity, IReadOnlyList<(IGameEntity Ent, Vec3 Pos)> Nodes, IGameEntity OutputEntity, Vec3 OutputPos, string OutputName );

/// <summary>
/// wire_adv (lua/weapons/gmod_tool/stools/wire_adv.lua), server side: the wire_adv_upload net receiver (upload, unwire, remove
/// Create Wirelink/Entity outputs) on top of WireLib.Link_Start/Link_Node/Link_End. The left/right/reload clicks run on the client
/// only (wiring state machine and drawing), so the server clicks do nothing.
/// approximation: the duplicator entity modifiers CreateWirelinkOutput / CreateEntityOutput are tracked as flags in WireWorld.Globals.
/// </summary>
public sealed class AdvTool : GroupETool
{
	public override string ToolName => "wire_adv";
	public override string DisplayName => "Wire";
	public override string Category => "Tools";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["width"] = "2", ["material"] = "cable/cable2", ["r"] = "255", ["g"] = "255", ["b"] = "255", ["stick"] = "1",
	};
	public override string? LeftHelp => null;

	public override bool LeftClick( TraceResult trace ) => false;
	public override bool RightClick( TraceResult trace ) => false;
	public override bool Reload( TraceResult trace ) => false;

	// ---- WireLib.Link_* (lua/wire/wire_paths.lua) ----
	sealed class CurLink { public WireNode Dst = null!; public string DstId = ""; public List<WirePathPoint> Path = new(); }

	Dictionary<int, CurLink> Links
	{
		get
		{
			const string key = "wire_adv_curlink";
			if ( !Env.World.Globals.TryGetValue( key, out var o ) ) Env.World.Globals[key] = o = new Dictionary<int, CurLink>();
			return (Dictionary<int, CurLink>)o;
		}
	}

	HashSet<(WireNode, string)> Mods
	{
		get
		{
			const string key = "wire_adv_entitymods";
			if ( !Env.World.Globals.TryGetValue( key, out var o ) ) Env.World.Globals[key] = o = new HashSet<(WireNode, string)>();
			return (HashSet<(WireNode, string)>)o;
		}
	}

	/// <summary>WireLib.Link_Start(idx, ent, pos, iname, material, color, width).</summary>
	public bool LinkStart( int idx, IGameEntity ent, Vec3 pos, string iname, string material, WireColor color, double width )
	{
		var n = Node( ent );
		if ( n == null || !n.IsValid || n.Inputs == null || !n.Inputs.TryGetValue( iname, out var input ) ) return false;
		Links[idx] = new CurLink { Dst = n, DstId = iname };
		input.StartPos = pos;
		input.Material = material;
		input.Color = color;
		input.Width = Math.Clamp( width, 0, 5 );
		return true;
	}

	/// <summary>WireLib.Link_Node(idx, ent, pos).</summary>
	public void LinkNode( int idx, IGameEntity ent, Vec3 pos )
	{
		if ( !Links.TryGetValue( idx, out var cur ) || !cur.Dst.IsValid ) return;
		var n = Node( ent );
		if ( n == null || !n.IsValid ) return;
		cur.Path.Add( new WirePathPoint( n, pos ) );
	}

	/// <summary>WireLib.Link_End(idx, ent, pos, oname, ply): connects (with the same checks and notifications as the wire tool); the link session ends either way.</summary>
	public void LinkEnd( int idx, IGameEntity ent, Vec3 pos, string oname, IGamePlayer ply )
	{
		if ( !Links.TryGetValue( idx, out var cur ) ) return;
		Links.Remove( idx );
		var src = Node( ent );
		if ( !cur.Dst.IsValid || src == null || !src.IsValid || src.Outputs == null ) return;
		var err = WireLib.Link( cur.Dst, cur.DstId, src, oname, cur.Path );
		if ( err != null ) { Env.Notify( err, 0, 7 ); return; }
		// WireLib.Link ends the path at the output entity; the tool's end point is where the wire was dropped
		cur.Path[cur.Path.Count - 1] = new WirePathPoint( src, pos );
	}

	/// <summary>WireLib.Link_Cancel(idx).</summary>
	public void LinkCancel( int idx ) => Links.Remove( idx );

	// ---- special outputs (CreateWirelinkOutput / CreateEntityOutput) ----
	void CreateSpecialOutput( WireNode n, string modifier, string port, string type, Func<object> value )
	{
		Mods.Add( (n, modifier) );
		if ( n.Outputs != null )
		{
			var sorted = WireLib.Sorted( n.Outputs ).ToList();
			if ( sorted.Any( o => o.Name == port ) ) return; // we already have this output, abort
			var names = sorted.Select( o => o.Name ).Append( port ).ToList();
			var types = sorted.Select( o => o.Type ).Append( type ).ToList();
			var descs = sorted.Select( o => o.Desc ).Append( (string?)null ).ToList();
			WireLib.AdjustOutputs( n, names, types, descs );
		}
		else WireLib.CreateOutputs( n, new[] { port }, new[] { type } );
		WireLib.TriggerOutput( n, port, value() );
	}

	/// <summary>WireLib.CreateWirelinkOutput(ply, ent, {true}).</summary>
	public void CreateWirelinkOutput( WireNode n ) => CreateSpecialOutput( n, "CreateWirelinkOutput", "wirelink", WireTypes.Wirelink, () => n );

	/// <summary>WireLib.CreateEntityOutput(ply, ent, {true}).</summary>
	public void CreateEntityOutput( WireNode n ) => CreateSpecialOutput( n, "CreateEntityOutput", "entity", WireTypes.Entity, () => new WireEntityRef( n ) );

	void RemoveSpecialOutput( WireNode n, string modifier, string port )
	{
		if ( Mods.Contains( (n, modifier) ) && n.Outputs != null && n.Outputs.ContainsKey( port ) )
		{
			WireLib.DisconnectOutput( n, port );
			n.Outputs.Remove( port );
			Mods.Remove( (n, modifier) );
		}
	}

	/// <summary>Whether the entity modifier flag of CreateWirelinkOutput / CreateEntityOutput is set on the node.</summary>
	public bool HasMod( WireNode n, string modifier ) => Mods.Contains( (n, modifier) );

	bool CanTool( IGamePlayer ply, IGameEntity ent ) => Env.World.Game?.CanTool( ply, ent, "wire_adv" ) ?? false;

	// ---- net.Receive("wire_adv_upload") ----
	/// <summary>Flag 1: wireAdvUpload(ply, wirings).</summary>
	public void ReceiveUpload( IGamePlayer ply, IReadOnlyList<WireAdvWiring> wirings )
	{
		var material = Info( "material" );
		var width = Num( "width" );
		var color = new WireColor( Num( "r" ), Num( "g" ), Num( "b" ), 255 );
		int uid = ply.UserID();

		foreach ( var w in wirings )
		{
			var inEnt = w.InputEntity; var outEnt = w.OutputEntity;
			if ( !(inEnt.IsValid && outEnt.IsValid && CanTool( ply, inEnt ) && CanTool( ply, outEnt )) ) continue;
			if ( !LinkStart( uid, inEnt, w.InputPos, w.InputName, material, color, width ) ) continue;
			foreach ( var node in w.Nodes ) LinkNode( uid, node.Ent, node.Pos );

			var oname = w.OutputName;
			var outNode = Node( outEnt );
			if ( oname == "Create Wirelink" )
			{
				if ( outNode != null && (outNode.Outputs == null || !outNode.Outputs.ContainsKey( "wirelink" )) ) CreateWirelinkOutput( outNode );
				oname = "wirelink";
			}
			else if ( oname == "Create Entity" )
			{
				if ( outNode != null && (outNode.Outputs == null || !outNode.Outputs.ContainsKey( "entity" )) ) CreateEntityOutput( outNode );
				oname = "entity";
			}
			LinkEnd( uid, outEnt, w.OutputPos, oname, ply );
		}
	}

	/// <summary>Flag 2: wireAdvUnwire(ply, ent, names).</summary>
	public void ReceiveUnwire( IGamePlayer ply, IGameEntity ent, IReadOnlyList<string> names )
	{
		if ( !CanTool( ply, ent ) ) return;
		var n = Node( ent );
		if ( n == null ) return;
		foreach ( var name in names ) WireLib.LinkClear( n, name );
	}

	/// <summary>Flag 3: wireAdvRemoveUGLinks(ply, ent).</summary>
	public void ReceiveRemoveUGLinks( IGamePlayer ply, IGameEntity ent )
	{
		if ( !CanTool( ply, ent ) || !ent.IsValid ) return;
		var n = Node( ent );
		if ( n == null ) return;
		RemoveSpecialOutput( n, "CreateEntityOutput", "entity" );
		RemoveSpecialOutput( n, "CreateWirelinkOutput", "wirelink" );
	}
}
