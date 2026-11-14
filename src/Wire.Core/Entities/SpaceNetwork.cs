using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Space;

namespace Wire.Entities;

/// <summary>resource_node: owns a network; entities and nodes that drift out of range are unlinked once a second.</summary>
public sealed class ResourceNode : RdDevice, IRdNode
{
	protected override bool RegistersWithRd => false;
	public override string ClassName => "resource_node";
	public override string PrintName => "Resource Distribution Entity";
	public int NetId { get; }
	int IRdNode.netid => NetId;
	public double Range = 512;
	public string NodeName = "";
	public bool IsNode => true;

	public ResourceNode( WireWorld w ) : base( w ) { NetId = Rd.CreateNetwork( this ); }

	public void SetRange( double r ) => Range = r;
	public void SetCustomNodeName( string n ) => NodeName = n;

	public override bool Think()
	{
		var net = Rd.GetNetTable( NetId );
		if ( net.exists )
		{
			foreach ( var e in net.entities.ToArray() )
			{
				if ( e is RdDevice d && (!d.IsValid || Dist( d ) > Range) )
				{
					Rd.Unlink( e );
					Sound( "physics/metal/metal_computer_impact_bullet1.wav" );
				}
			}
			foreach ( var c in net.cons.ToArray() )
			{
				if ( Rd.GetNetTable( c ).nodeent is ResourceNode other )
				{
					double dist = Dist( other );
					if ( dist > Range && dist > other.Range ) Rd.UnlinkNodes( NetId, c );
				}
			}
		}
		return base.Think();
	}

	protected override void OnRemove()
	{
		Rd.UnlinkAllFromNode( NetId );
		base.OnRemove();
	}
}

/// <summary>rd_pump: moves resources over to a paired pump's network.</summary>
public sealed class RdPump : RdDevice
{
	protected override bool RegistersWithRd => false;
	public override string ClassName => "rd_pump";
	public override string PrintName => "RD Pump";
	public int NetId;
	public ResourceNode? Node;
	public RdPump? OtherPump;
	public double WireConnectPump = -1;
	public string PumpName;
	public readonly Dictionary<string, double> ResourcesToSend = new();
	public const double ConnectRange = 512, DisconnectRange = 768;

	public RdPump( WireWorld w ) : base( w )
	{
		PumpName = "Pump_" + EntIndex;
		WireLib.CreateInputs( this, new[] { "On", "Disconnect", "ConnectID", "Connect" } );
		WireLib.CreateOutputs( this, new[] { "On", "PumpID", "ConnectedPumpID" }, new[] { "NORMAL", "NORMAL", "NORMAL" } );
		Out( "PumpID", EntIndex );
		Out( "ConnectedPumpID", -1 );
	}

	public void SetNetwork( int id ) => NetId = id;
	public void SetPumpName( string n ) => PumpName = n;
	public void SetResourceAmount( string res, double amount )
	{
		if ( amount < 0 ) amount = 0;
		if ( amount == 0 ) ResourcesToSend.Remove( res ); else ResourcesToSend[res] = amount;
	}

	public override void TurnOn() { if ( Active == 0 ) { Active = 1; OOO = 1; Out( "On", 1 ); } }
	public override void TurnOff() { if ( Active == 1 ) { Active = 0; OOO = 0; Out( "On", 0 ); } }

	RdPump? FindPump( double id ) => World.Nodes.OfType<RdPump>().FirstOrDefault( p => p.IsValid && p.EntIndex == (int)id );

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		var v = value is double d ? d : 0;
		switch ( name )
		{
			case "On": if ( v == 0 ) TurnOff(); else if ( v == 1 ) TurnOn(); break;
			case "Disconnect": if ( v == 1 ) Disconnect(); break;
			case "ConnectID": if ( v > -1 ) WireConnectPump = v; break;
			case "Connect":
				if ( v != 0 && WireConnectPump >= 0 )
				{
					var other = FindPump( WireConnectPump );
					if ( other == null || other == this ) break;
					if ( other.OtherPump != null || Dist( other ) > ConnectRange ) { Sound( "buttons/button_bad.wav" ); break; }
					Connect( other );
				}
				break;
		}
	}

	public void Connect( RdPump other )
	{
		OtherPump = other; other.OtherPump = this;
		Out( "ConnectedPumpID", other.EntIndex );
		other.Out( "ConnectedPumpID", EntIndex );
		Sound( "buttons/button3.wav" );
	}

	public void Disconnect()
	{
		var o = OtherPump;
		if ( o == null ) return;
		o.OtherPump = null; OtherPump = null;
		Out( "ConnectedPumpID", -1 );
		o.Out( "ConnectedPumpID", -1 );
		Sound( "buttons/button4.wav" );
	}

	public double Receive( string res, double amount ) => Rd.SupplyNetResource( NetId, res, amount );

	void Send( string res, double amount )
	{
		if ( OtherPump == null ) return;
		double left = OtherPump.Receive( res, amount );
		Rd.ConsumeNetResource( NetId, res, amount - left );
	}

	public override bool Think()
	{
		if ( OtherPump != null && Dist( OtherPump ) > DisconnectRange ) Disconnect();
		if ( Node != null && (!Node.IsValid || Dist( Node ) > Node.Range) ) { Node = null; NetId = 0; }
		if ( NetId != 0 && Node == null ) NetId = 0;
		if ( Active == 1 )
		{
			if ( OtherPump == null ) TurnOff();
			else
				foreach ( var (res, amt) in ResourcesToSend.ToArray() )
				{
					double available = Rd.GetNetResourceAmount( NetId, res );
					if ( available > 0 ) Send( res, Math.Min( amt, available ) );
				}
		}
		return base.Think();
	}

	protected override void OnRemove()
	{
		Disconnect();
		base.OnRemove();
	}
}

/// <summary>rd_ent_valve: links one resource entity to a node while open.</summary>
public sealed class RdEntValve : RdDevice
{
	protected override bool RegistersWithRd => false;
	public override string ClassName => "rd_ent_valve";
	public override string PrintName => "Entity Valve";
	public double Range = 512;
	public RdDevice? Ent;
	public ResourceNode? Node;
	public bool IsEntityValve => true;

	public RdEntValve( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Open" } );
		WireLib.CreateOutputs( this, new[] { "Open" }, new[] { "NORMAL" } );
	}

	public RdDevice? GetRDEntity() => Ent;
	public void SetRDEntity( RdDevice? e ) { if ( Ent != null && Active == 1 ) TurnOff(); Ent = e; }
	public void SetNode( ResourceNode? n ) { Node = n; if ( Ent != null && Active == 1 ) TurnOff(); }

	public override void TurnOn()
	{
		if ( Active == 0 && Ent != null && Node != null )
		{
			Rd.Unlink( Ent ); Rd.Link( Ent, Node.NetId );
			Active = 1; OOO = 1; Out( "Open", 1 );
		}
	}

	public override void TurnOff()
	{
		if ( Active == 1 && Ent != null && Node != null )
		{
			Rd.Unlink( Ent );
			Active = 0; OOO = 0; Out( "Open", 0 );
		}
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name != "Open" ) return;
		var v = value is double d ? d : 0;
		if ( v == 0 ) TurnOff(); else if ( v == 1 ) TurnOn();
	}

	public override bool Think()
	{
		if ( Ent != null && !Ent.IsValid ) Ent = null;
		if ( Node != null && !Node.IsValid ) { TurnOff(); Node = null; }
		if ( Ent != null && Dist( Ent ) > Range ) { TurnOff(); Ent = null; }
		if ( Node != null && Dist( Node ) > Node.Range ) { TurnOff(); Node = null; }
		return base.Think();
	}

	protected override void OnRemove() { TurnOff(); base.OnRemove(); }
}

/// <summary>Shared by the two node valves: two nodes whose networks it joins while open.</summary>
public abstract class NodeValveBase : RdDevice
{
	protected override bool RegistersWithRd => false;
	public ResourceNode? Node1, Node2;
	public double Range = 512;
	protected NodeValveBase( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Open" } );
		WireLib.CreateOutputs( this, new[] { "Open" }, new[] { "NORMAL" } );
	}

	protected abstract void Join( ResourceNode a, ResourceNode b );
	protected abstract void Split( ResourceNode a, ResourceNode b );

	public override void TurnOn()
	{
		if ( Active == 0 && Node1 != null && Node2 != null ) { Join( Node1, Node2 ); Active = 1; OOO = 1; Out( "Open", 1 ); }
	}
	public override void TurnOff()
	{
		if ( Active == 1 )
		{
			if ( Node1 != null && Node2 != null ) Split( Node1, Node2 );
			Active = 0; OOO = 0; Out( "Open", 0 );
		}
	}

	public void SetNode1( ResourceNode? n )
	{
		if ( Node1 != null && Active == 1 && Node2 != null )
		{
			Split( Node1, Node2 );
			if ( n != null ) Join( n, Node2 ); else TurnOff();
		}
		Node1 = n;
	}

	public void SetNode2( ResourceNode? n )
	{
		if ( Node2 != null && Active == 1 && Node1 != null )
		{
			Split( Node1, Node2 );
			if ( n != null ) Join( Node1, n ); else TurnOff();
		}
		Node2 = n;
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name != "Open" ) return;
		var v = value is double d ? d : 0;
		if ( v == 0 ) TurnOff(); else if ( v == 1 ) TurnOn();
	}

	public override bool Think()
	{
		if ( Node1 != null && (!Node1.IsValid || Dist( Node1 ) > Node1.Range) ) { TurnOff(); Node1 = null; }
		if ( Node2 != null && (!Node2.IsValid || Dist( Node2 ) > Node2.Range) ) { TurnOff(); Node2 = null; }
		return base.Think();
	}

	protected override void OnRemove() { TurnOff(); base.OnRemove(); }
}

public sealed class RdNodeValve : NodeValveBase
{
	public override string ClassName => "rd_node_valve";
	public override string PrintName => "Resource Node (2-way) Valve";
	public RdNodeValve( WireWorld w ) : base( w ) { }
	protected override void Join( ResourceNode a, ResourceNode b ) => Rd.linkNodes( a.NetId, b.NetId );
	protected override void Split( ResourceNode a, ResourceNode b ) => Rd.UnlinkNodes( a.NetId, b.NetId );
}

public sealed class RdOneWayValve : NodeValveBase
{
	public override string ClassName => "rd_one_way_valve";
	public override string PrintName => "One Way Valve";
	public RdOneWayValve( WireWorld w ) : base( w ) { }
	protected override void Join( ResourceNode a, ResourceNode b ) 
	{ // table.insert(nettable.cons, node2.netid) of rd_one_way_valve
		var t = Rd.GetNetTable( a.NetId ); t.cons.Add( b.NetId ); t.haschanged = true;
	}
	protected override void Split( ResourceNode a, ResourceNode b ) 
	{ // the table.remove loop of rd_one_way_valve
		var t = Rd.GetNetTable( a.NetId ); t.cons.RemoveAll( v => v == b.NetId ); t.haschanged = true;
	}
}
