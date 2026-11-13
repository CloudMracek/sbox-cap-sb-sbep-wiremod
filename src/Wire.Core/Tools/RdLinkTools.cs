using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Space;

namespace Wire.Tools;

/// <summary>
/// The Resource Distribution link stools (weapons/gmod_tool/stools/rd3_dev_link*.lua): they pick up to two (or more, for the
/// cable waypoints) devices and link, unlink or auto-link them to a resource node. The beam cables (Beam_*) are cosmetic and not ported.
/// </summary>
public abstract class RdLinkTool : WireTool
{
	public override string Mode => ToolName;
	public override string Category => "Resource Distribution";
	public override int MaxDefault => 0;
	public override string? LeftHelp => null;
	protected virtual string Material => "cable/cable2";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["material"] = Material, ["width"] = "2", ["color_r"] = "255", ["color_g"] = "255", ["color_b"] = "255", ["color_a"] = "255",
	};

	protected readonly List<ToolObject> Objects = new();
	/// <summary>TOOL:NumObjects().</summary>
	public int NumObjects => Objects.Count;
	protected RdSystem Rd => RdSystem.Of( Env.World );
	protected RdDevice? D( IGameEntity? e ) => e == null ? null : Env.LookupDevice( e ) as RdDevice;
	protected void Note( string text ) => Env.Notify( text, 0, 7 );
	protected void ClearObjects() { Objects.Clear(); Stage = 0; }
	protected static bool IsPlayer( TraceResult t ) => t.Entity is { IsValid: true } e && e.IsPlayer();

	protected static bool IsNode( RdDevice? d ) => d is ResourceNode;
	protected static bool IsValve( RdDevice? d ) => d is RdEntValve or NodeValveBase;
	protected static bool IsPump( RdDevice? d ) => d is RdPump;
	/// <summary>table.Count(RD.GetEntityTable(ent)) > 0.</summary>
	protected bool HasTable( RdDevice? d ) => d != null && Rd.HasUnit( d );

	protected static double Dist( Vec3 a, Vec3 b ) => SourceMath.Distance( a, b );

	/// <summary>The link branch of the first/last clicked devices; false aborts (the objects are cleared and the click fails).</summary>
	protected virtual bool Combine( RdDevice? d1, RdDevice? d2, ToolObject o1, ToolObject o2, bool right ) => false;

	/// <summary>The left (and for the valve tools right) click: collect devices and link the first and the last.</summary>
	protected bool Collect( TraceResult trace, bool right, bool unlinkFirst = true )
	{
		if ( IsPlayer( trace ) ) return false;
		if ( !Env.IsValidPhysicsObject( trace.Entity, (int)trace.PhysicsBone ) ) return false;
		Objects.Add( ToolObject.From( trace ) );
		int n = Objects.Count;
		if ( n == 1 && unlinkFirst && D( Objects[0].Ent ) is { } d ) Rd.Unlink( d );
		if ( n > 1 )
		{
			var o1 = Objects[0]; var o2 = Objects[n - 1];
			if ( !Combine( D( o1.Ent ), D( o2.Ent ), o1, o2, right ) ) { ClearObjects(); return false; }
			ClearObjects();
		}
		else Stage = n;
		return true;
	}

	/// <summary>The cable link of rd3_dev_link / rd3_dev_link_adv: nodes, devices and pumps against a node, within the node range of the clicked points.</summary>
	protected bool LinkCombine( RdDevice? d1, RdDevice? d2, ToolObject o1, ToolObject o2 )
	{
		double length = Dist( o1.WPos, o2.WPos );
		if ( d1 is ResourceNode n1 && d2 is ResourceNode n2 )
		{
			if ( length <= n1.Range || length <= n2.Range ) { Rd.LinkNodes( n1.NetId, n2.NetId ); return true; }
			Note( "These 2 Nodes are too far apart!" ); return false;
		}
		if ( d1 is ResourceNode a && HasTable( d2 ) )
		{
			if ( length <= a.Range ) { Rd.Link( d2!, a.NetId ); return true; }
			Note( "The Entity and the Node are too far apart!" ); return false;
		}
		if ( d2 is ResourceNode b && HasTable( d1 ) )
		{
			if ( length <= b.Range ) { Rd.Link( d1!, b.NetId ); return true; }
			Note( "The Entity and the Node are too far apart!" ); return false;
		}
		if ( d1 is ResourceNode c && d2 is RdPump p2 )
		{
			if ( length <= c.Range ) { p2.SetNetwork( c.NetId ); p2.Node = c; return true; }
			Note( "The Pump and the Node are too far apart!" ); return false;
		}
		if ( d2 is ResourceNode e && d1 is RdPump p1 )
		{
			if ( length <= e.Range ) { p1.SetNetwork( e.NetId ); p1.Node = e; return true; }
			Note( "The Pump and the Node are too far apart!" ); return false;
		}
		Note( "Invalid Combination!" );
		return false;
	}

	/// <summary>Reload / right click on the same device: cut the device off from everything.</summary>
	protected void UnlinkAll( RdDevice? d )
	{
		if ( d == null ) return;
		switch ( d )
		{
			case ResourceNode n: Rd.UnlinkAllFromNode( n.NetId ); break;
			case RdEntValve ev: ev.SetRDEntity( null ); ev.SetNode( null ); break;
			case NodeValveBase nv: nv.SetNode1( null ); nv.SetNode2( null ); break;
			case RdPump p: p.Node = null; p.SetNetwork( 0 ); break;
			default: Rd.Unlink( d ); break;
		}
	}

	/// <summary>The right click of rd3_dev_link and friends: unlink two devices (or everything of one).</summary>
	protected bool UnlinkClick( TraceResult trace )
	{
		if ( IsPlayer( trace ) ) return false;
		if ( !Env.IsValidPhysicsObject( trace.Entity, (int)trace.PhysicsBone ) ) return false;
		Objects.Add( ToolObject.From( trace ) );
		int n = Objects.Count;
		if ( n > 1 )
		{
			UnlinkPair( Objects[0].Ent, Objects[1].Ent );
			ClearObjects();
		}
		else Stage = n;
		return true;
	}

	void UnlinkPair( IGameEntity? e1, IGameEntity? e2 )
	{
		var d1 = D( e1 ); var d2 = D( e2 );
		if ( ReferenceEquals( e1, e2 ) ) { UnlinkAll( d1 ); return; }

		if ( d1 is ResourceNode a && d2 is ResourceNode b ) { Rd.UnlinkNodes( a.NetId, b.NetId ); return; }
		if ( IsValve( d1 ) && d2 is ResourceNode ) { UnlinkValveNode( d1!, (ResourceNode)d2 ); return; }
		if ( IsValve( d2 ) && d1 is ResourceNode ) { UnlinkValveNode( d2!, (ResourceNode)d1 ); return; }
		if ( d1 is RdPump p1 && d2 is ResourceNode ) { p1.Node = null; p1.SetNetwork( 0 ); return; }
		if ( d2 is RdPump p2 && d1 is ResourceNode ) { p2.Node = null; p2.SetNetwork( 0 ); return; }
		if ( d1 is RdEntValve v1 && HasTable( d2 ) ) { UnlinkValveEntity( v1, d2! ); return; }
		if ( d2 is RdEntValve v2 && HasTable( d1 ) ) { UnlinkValveEntity( v2, d1! ); return; }
		if ( d1 is ResourceNode n1 && HasTable( d2 ) && Rd.NetworkOf( d2! ) == n1.NetId ) { Rd.Unlink( d2! ); return; }
		if ( d2 is ResourceNode n2 && HasTable( d1 ) && Rd.NetworkOf( d1! ) == n2.NetId ) { Rd.Unlink( d1! ); return; }
		Note( "Invalid Combination!" );
	}

	void UnlinkValveNode( RdDevice valve, ResourceNode node )
	{
		if ( valve is RdEntValve ev )
		{
			if ( ev.Node != null && ev.Node == node ) ev.SetNode( null );
			else Note( "This Entity Valve and Resource Node weren't connected!" );
		}
		else if ( valve is NodeValveBase nv )
		{
			if ( nv.Node1 == node ) nv.SetNode1( null );
			else if ( nv.Node2 == node ) nv.SetNode2( null );
			else Note( "This Resource Node Valve and Resource Node weren't connected!" );
		}
	}

	void UnlinkValveEntity( RdEntValve ev, RdDevice other )
	{
		if ( ev.Ent != null && ev.Ent == other ) ev.SetRDEntity( null );
		else Note( "This Entity Valve and Entity weren't connected!" );
	}

	public override bool Reload( TraceResult trace )
	{
		if ( IsPlayer( trace ) ) return false;
		UnlinkAll( D( trace.Entity ) );
		ClearObjects();
		return true;
	}
}

/// <summary>rd3_dev_link: left click two devices to link them to a node, right click to unlink two (or one from everything), reload to unlink one.</summary>
public sealed class RdDevLinkTool : RdLinkTool
{
	public override string ToolName => "rd3_dev_link";
	public override string DisplayName => "Link Tool";
	public override string? RightHelp => "Unlink Two Devices";
	public override string? ReloadHelp => "Unlink Device from All";
	public override bool LeftClick( TraceResult trace ) => Collect( trace, false );
	public override bool RightClick( TraceResult trace ) => UnlinkClick( trace );
	protected override bool Combine( RdDevice? d1, RdDevice? d2, ToolObject o1, ToolObject o2, bool right ) => LinkCombine( d1, d2, o1, o2 );
}

/// <summary>rd3_dev_link_adv: like rd3_dev_link, but right click adds cable waypoints instead of unlinking.</summary>
public sealed class RdDevLinkAdvTool : RdLinkTool
{
	public override string ToolName => "rd3_dev_link_adv";
	public override string DisplayName => "Advanced Link Tool";
	protected override string Material => "cable/cable";
	public override string? RightHelp => "Add a cable waypoint";
	public override string? ReloadHelp => "Unlink Device from All";
	public override bool LeftClick( TraceResult trace ) => Collect( trace, false );

	public override bool RightClick( TraceResult trace )
	{
		if ( trace.Entity is not { IsValid: true } e || e.IsPlayer() || e.IsWorld() ) return false;
		if ( !Env.IsValidPhysicsObject( e, (int)trace.PhysicsBone ) ) return false;
		Objects.Add( ToolObject.From( trace ) );
		Stage = Objects.Count;
		return true;
	}

	protected override bool Combine( RdDevice? d1, RdDevice? d2, ToolObject o1, ToolObject o2, bool right ) => LinkCombine( d1, d2, o1, o2 );
}

/// <summary>rd3_dev_link_valve: left click links a node to the valve's first connection, right click to its second.</summary>
public sealed class RdDevLinkValveTool : RdLinkTool
{
	public override string ToolName => "rd3_dev_link_valve";
	public override string DisplayName => "Valve Link Tool";
	public override string? RightHelp => "Link Resource Node 2 to the Valve";
	public override string? ReloadHelp => "Unlink Device from All";
	public override bool LeftClick( TraceResult trace ) => Collect( trace, false );
	public override bool RightClick( TraceResult trace ) => Collect( trace, true );

	protected override bool Combine( RdDevice? d1, RdDevice? d2, ToolObject o1, ToolObject o2, bool right )
	{
		ResourceNode? node = null; NodeValveBase? valve = null; IGameEntity? ne = null, ve = null;
		if ( d1 is ResourceNode n1 && d2 is NodeValveBase v2 ) { node = n1; valve = v2; ne = o1.Ent; ve = o2.Ent; }
		else if ( d2 is ResourceNode n2 && d1 is NodeValveBase v1 ) { node = n2; valve = v1; ne = o2.Ent; ve = o1.Ent; }
		if ( node == null || valve == null || ne == null || ve == null ) { Note( "Invalid Combination!" ); return false; }
		if ( Dist( ne.GetPos(), ve.GetPos() ) <= node.Range )
		{
			if ( right ) valve.SetNode2( node ); else valve.SetNode1( node );
		}
		else Note( "The Resource Node and Valve are too far apart!" );
		return true;
	}
}

/// <summary>rd3_dev_link_en_valve: links an entity valve to a node or to the entity it controls; right click unlinks.</summary>
public sealed class RdDevLinkEnValveTool : RdLinkTool
{
	public override string ToolName => "rd3_dev_link_en_valve";
	public override string DisplayName => "Entity Valve Link Tool";
	public override string? RightHelp => "Unlink Two Devices";
	public override string? ReloadHelp => "Unlink Device from All";
	public override bool LeftClick( TraceResult trace ) => Collect( trace, false );
	public override bool RightClick( TraceResult trace ) => UnlinkClick( trace );

	protected override bool Combine( RdDevice? d1, RdDevice? d2, ToolObject o1, ToolObject o2, bool right )
	{
		if ( o1.Ent == null || o2.Ent == null ) { Note( "Invalid Combination!" ); return false; }
		double dist = Dist( o1.Ent.GetPos(), o2.Ent.GetPos() );
		if ( d1 is ResourceNode n1 && d2 is RdEntValve v2 ) { Valve( dist <= n1.Range, "The Resource Node and Valve are too far apart!", () => v2.SetNode( n1 ) ); return true; }
		if ( d2 is ResourceNode n2 && d1 is RdEntValve v1 ) { Valve( dist <= n2.Range, "The Resource Node and Valve are too far apart!", () => v1.SetNode( n2 ) ); return true; }
		if ( d1 is RdEntValve w1 && HasTable( d2 ) ) { Valve( dist <= w1.Range, "The Entity and Valve are too far apart!", () => w1.SetRDEntity( d2 ) ); return true; }
		if ( d2 is RdEntValve w2 && HasTable( d1 ) ) { Valve( dist <= w2.Range, "The Entity and Valve are too far apart!", () => w2.SetRDEntity( d1 ) ); return true; }
		Note( "Invalid Combination!" );
		return false;
	}

	void Valve( bool near, string tooFar, Action link ) { if ( near ) link(); else Note( tooFar ); }
}

/// <summary>rd3_dev_link2: left click marks devices (blue), right click on a node links all of them to it, reload clears the marks.</summary>
public sealed class RdDevLink2Tool : RdLinkTool
{
	public override string ToolName => "rd3_dev_link2";
	public override string DisplayName => "Link Tool 2";
	public override string? RightHelp => "Link the marked devices to the clicked Resource Node";
	public override string? ReloadHelp => "Clear the selection";

	public override bool LeftClick( TraceResult trace )
	{
		if ( trace.Entity is not { IsValid: true } e || e.IsPlayer() ) return false;
		var d = D( e );
		if ( HasTable( d ) || IsNode( d ) || IsValve( d ) || IsPump( d ) )
		{
			Objects.Add( ToolObject.From( trace ) );
			e.SetColor( new WireColor( 0, 0, 255, 200 ) );
		}
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( trace.Entity is not { IsValid: true } e || e.IsPlayer() ) return false;
		if ( Objects.Count > 0 && D( e ) is ResourceNode target )
		{
			foreach ( var o in Objects.ToArray() )
			{
				var d1 = D( o.Ent );
				double length = Dist( o.WPos, e.GetPos() );
				o.Ent?.SetColor( new WireColor( 255, 255, 255, 255 ) );
				if ( d1 is ResourceNode n1 )
				{
					if ( length <= n1.Range || length <= target.Range ) Rd.LinkNodes( n1.NetId, target.NetId );
					else Note( "The two Nodes are too far apart!" );
				}
				else if ( HasTable( d1 ) )
				{
					if ( length <= target.Range ) Rd.Link( d1!, target.NetId );
					else Note( "The Entity and the Node are too far apart!" );
				}
				else if ( d1 is RdPump p )
				{
					if ( length <= target.Range ) { p.SetNetwork( target.NetId ); p.Node = target; }
					else Note( "The Pump and the Node are too far apart!" );
				}
				else Note( "Invalid Combination!" );
			}
			ClearObjects();
		}
		else Note( "You didn't click on a Resource node to link to!" );
		return true;
	}

	public override bool Reload( TraceResult trace )
	{
		foreach ( var o in Objects ) o.Ent?.SetColor( new WireColor( 255, 255, 255, 255 ) );
		ClearObjects();
		return true;
	}
}

/// <summary>rd3_dev_link3: left click a node to auto-link every unlinked device of the same owner within twice its range; right click and reload unlink as rd3_dev_link does.</summary>
public sealed class RdDevLink3Tool : RdLinkTool
{
	public override string ToolName => "rd3_dev_link3";
	public override string DisplayName => "Auto Link Tool";
	public override string? LeftHelp => "Auto-link devices around a Resource Node";
	public override string? RightHelp => "Unlink Two Devices";
	public override string? ReloadHelp => "Unlink Device from All";

	public override bool LeftClick( TraceResult trace )
	{
		if ( trace.Entity is not { IsValid: true } e || e.IsPlayer() ) return false;
		if ( D( e ) is ResourceNode node )
		{
			var game = Env.World.Game;
			if ( game != null )
				foreach ( var v in game.FindInSphere( e.GetPos(), node.Range * 2 ) )
				{
					var d = D( v );
					if ( v.IsValid && HasTable( d ) && Rd.NetworkOf( d! ) == 0 && ReferenceEquals( v.GetPlayer(), e.GetPlayer() ) )
						Rd.Link( d!, node.NetId );
				}
		}
		else Note( "You need to select a Resource Node to auto-link!" );
		return true;
	}

	public override bool RightClick( TraceResult trace ) => UnlinkClick( trace );
}

/// <summary>rd3_resdebug: prints the resource table of the clicked entity to the console.</summary>
public sealed class RdResDebugTool : WireTool
{
	public override string ToolName => "rd3_resdebug";
	public override string Mode => ToolName;
	public override string DisplayName => "Res. Debuger";
	public override string Category => "Resource Distribution";
	public override int MaxDefault => 0;
	public override string? LeftHelp => null;

	public override bool LeftClick( TraceResult trace )
	{
		if ( trace.Entity is not { IsValid: true } e ) return false;
		var rd = RdSystem.Of( Env.World );
		var d = Env.LookupDevice( e );
		string text = d is ResourceNode n && rd.Net( n.NetId ) is { } net
			? $"network {n.NetId}: " + string.Join( ", ", net.Resources.Select( kv => $"{kv.Key}: {kv.Value.Value}/{kv.Value.Max}" ) )
			: rd.DebugText( d ?? (object)e );
		Owner.PrintMessage( 2, text );
		return true;
	}

	/// <summary>The client-side print: nothing on the server.</summary>
	public override bool RightClick( TraceResult trace ) => trace.Entity is { IsValid: true };
	public override bool Reload( TraceResult trace ) => trace.Entity is { IsValid: true };
}

/// <summary>startup_tool: the CAF Tools Startup stool, which exists to load the CAF tool manifest; every click only validates the entity.</summary>
public sealed class StartupTool : WireTool
{
	public override string ToolName => "startup_tool";
	public override string Mode => ToolName;
	public override string DisplayName => "CAF Tools Startup";
	public override string Category => "CAF";
	public override int MaxDefault => 0;
	public override string? LeftHelp => null;
	public override bool LeftClick( TraceResult trace ) => trace.Entity is { IsValid: true };
	public override bool RightClick( TraceResult trace ) => trace.Entity is { IsValid: true };
	public override bool Reload( TraceResult trace ) => trace.Entity is { IsValid: true };
}

/// <summary>grav_plate: gives a prop Gravity Plating (ent.grav_plate = 1), so players can walk on it in low gravity.</summary>
public sealed class GravPlateTool : WireTool
{
	public override string ToolName => "grav_plate";
	public override string Mode => ToolName;
	public override string DisplayName => "Gravity Plating";
	public override string Category => "Life Support";
	public override int MaxDefault => 0;
	public override string? LeftHelp => "Attach Gravity Plating";
	public override string? RightHelp => "Take it off";

	static bool Bad( TraceResult t ) => t.Entity is not { IsValid: true } e || e.IsPlayer() || e.IsWorld() || e.IsNPC();

	public override bool LeftClick( TraceResult trace )
	{
		if ( Bad( trace ) ) return false;
		Save( trace.Entity!, 1 );
		Env.Notify( "Surface has received Gravity Plating.", 0, 7 );
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( Bad( trace ) ) return false;
		Save( trace.Entity!, 0 );
		Env.Notify( "Gravity Plating removed from surface.", 0, 7 );
		return true;
	}

	/// <summary>SaveGravPlating: upstream tests `if Data.GravPlating`, and 0 is truthy in Lua, so the right click keeps the plating (the stored modifier says 0).</summary>
	void Save( IGameEntity ent, double value )
	{
		SbSystem.Of( Env.World ).GravPlates.Add( ent );
		Env.StoreEntityModifier( ent, "gravplating", new Dictionary<string, object> { ["GravPlating"] = value } );
	}
}
