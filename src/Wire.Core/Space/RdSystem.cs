using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Space;

/// <summary>One resource slot of a unit or a network.</summary>
public sealed class RdSlot { public double Max, Value; }

/// <summary>A resource unit (ent_table entry): its slots and the network it is linked to (0 = none).</summary>
public sealed class RdUnit
{
	public readonly Dictionary<string, RdSlot> Resources = new();
	public int Network;
}

/// <summary>A resource network (nettable entry).</summary>
public sealed class RdNet
{
	public readonly Dictionary<string, RdSlot> Resources = new();
	public readonly List<object> Entities = new();
	public readonly List<int> Cons = new();
	public object? Node;
}

/// <summary>
/// resourcedistribution.lua: units hold resources, networks pool the units linked to a node, and networks can be connected
/// to each other (node valves, pumps). One instance per world (<see cref="Of"/>).
/// </summary>
public sealed class RdSystem
{
	/// <summary>CAF.GetAddon("Resource Distribution").GetStatus(): the stools of the addon refuse while it is off.</summary>
	public bool Enabled = true;
	readonly Dictionary<object, RdUnit> units = new();
	readonly Dictionary<int, RdNet> nets = new();
	int nextNet = 1;

	public static RdSystem Of( WireWorld w )
	{
		if ( w.Globals.TryGetValue( "rd", out var o ) && o is RdSystem s ) return s;
		var n = new RdSystem();
		w.Globals["rd"] = n;
		return n;
	}

	public static double Round( double v ) => Math.Floor( v + 0.5 );

	// ---- units ----
	public RdUnit Register( object ent )
	{
		if ( !units.TryGetValue( ent, out var u ) ) units[ent] = u = new RdUnit();
		return u;
	}
	public RdUnit? Unit( object ent ) => units.TryGetValue( ent, out var u ) ? u : null;
	public bool HasUnit( object ent ) => units.TryGetValue( ent, out var u ) && u.Resources.Count > 0;
	/// <summary>RemoveRDEntity</summary>
	public void RemoveEntity( object ent ) => units.Remove( ent );
	public int NetworkOf( object ent ) => Unit( ent )?.Network ?? 0;

	// ---- networks ----
	public int CreateNetwork( object node )
	{
		int id = nextNet++;
		nets[id] = new RdNet { Node = node };
		return id;
	}
	public RdNet? Net( int id ) => nets.TryGetValue( id, out var n ) ? n : null;
	public bool NetExists( int id ) => nets.ContainsKey( id );
	public void RemoveNetwork( int id ) => nets.Remove( id );

	public void AddResource( object ent, string res, double max, double def = 0 )
	{
		var u = Register( ent );
		if ( u.Resources.TryGetValue( res, out var old ) && u.Network != 0 && nets.TryGetValue( u.Network, out var net ) )
		{
			var ns = Slot( net, res );
			ns.Max -= old.Max;
			if ( ns.Max < 0 ) ns.Max = 0;
			ns.Max += max;
			ns.Value = Math.Min( ns.Value + def, ns.Max );
			u.Resources[res] = new RdSlot { Max = max, Value = Math.Min( def, max ) };
			return;
		}
		u.Resources[res] = new RdSlot { Max = max, Value = Math.Min( def, max ) };
	}

	static RdSlot Slot( RdNet n, string res )
	{
		if ( !n.Resources.TryGetValue( res, out var s ) ) n.Resources[res] = s = new RdSlot();
		return s;
	}

	public double ConsumeResource( object ent, string res, double amount )
	{
		var u = Unit( ent );
		if ( u == null ) return 0;
		if ( u.Network == 0 )
		{
			if ( u.Resources.TryGetValue( res, out var s ) && s.Max > 0 )
			{
				double take = Math.Min( s.Value, amount );
				s.Value -= take;
				return take;
			}
			return 0;
		}
		return ConsumeNetResource( u.Network, res, amount );
	}

	public double SupplyResource( object ent, string res, double amount )
	{
		var u = Unit( ent );
		if ( u == null ) return amount;
		if ( u.Network == 0 )
		{
			if ( u.Resources.TryGetValue( res, out var s ) && s.Max > 0 )
			{
				if ( s.Max > s.Value + amount ) { s.Value += amount; return 0; }
				double room = s.Max - s.Value;
				s.Value += room;
				return amount - room;
			}
			return amount;
		}
		return SupplyNetResource( u.Network, res, amount );
	}

	public double ConsumeNetResource( int netid, string res, double amount )
	{
		if ( !nets.TryGetValue( netid, out var net ) ) return 0;
		double consumed = 0;
		if ( net.Resources.TryGetValue( res, out var s ) )
		{
			double take = Math.Min( s.Value, amount );
			s.Value -= take;
			consumed = take;
		}
		if ( consumed >= amount ) return consumed;
		foreach ( var other in ConnectedNets( netid ) )
		{
			if ( other == netid ) continue;
			if ( !nets.TryGetValue( other, out var on ) || !on.Resources.TryGetValue( res, out var os ) ) continue;
			double take = Math.Min( os.Value, amount - consumed );
			os.Value -= take;
			consumed += take;
			if ( consumed >= amount ) break;
		}
		return consumed;
	}

	/// <summary>Returns what could not be stored.</summary>
	public double SupplyNetResource( int netid, string res, double amount )
	{
		if ( !nets.TryGetValue( netid, out var net ) ) return amount;
		double left = amount;
		if ( net.Resources.TryGetValue( res, out var s ) && s.Max > 0 )
		{
			if ( s.Max > s.Value + left ) { s.Value += left; return 0; }
			double room = s.Max - s.Value;
			if ( room < 0 ) room = 0;
			s.Value += room;
			left -= room;
		}
		foreach ( var other in ConnectedNets( netid ) )
		{
			if ( other == netid || left <= 0 ) continue;
			if ( !nets.TryGetValue( other, out var on ) || !on.Resources.TryGetValue( res, out var os ) || os.Max <= 0 ) continue;
			double room = Math.Max( 0, os.Max - os.Value );
			double put = Math.Min( room, left );
			os.Value += put;
			left -= put;
		}
		return left;
	}

	public void Link( object ent, int netid )
	{
		var u = Unit( ent );
		if ( u == null || !nets.TryGetValue( netid, out var net ) ) return;
		Unlink( ent );
		foreach ( var (res, s) in u.Resources )
		{
			var ns = Slot( net, res );
			ns.Max += s.Max;
			ns.Value += s.Value;
		}
		net.Entities.Add( ent );
		u.Network = netid;
	}

	public void Unlink( object ent )
	{
		var u = Unit( ent );
		if ( u == null || u.Network == 0 ) return;
		if ( nets.TryGetValue( u.Network, out var net ) )
		{
			foreach ( var (res, s) in u.Resources )
			{
				var ns = Slot( net, res );
				double percent = ns.Max > 0 ? ns.Value / ns.Max : 0;
				s.Value = s.Max * percent;
				ns.Max -= s.Max;
				ns.Value -= s.Value;
				if ( ns.Max < 0 ) ns.Max = 0;
				if ( ns.Value < 0 ) ns.Value = 0;
			}
			net.Entities.Remove( ent );
		}
		u.Network = 0;
	}

	public void UnlinkAllFromNode( int netid )
	{
		if ( !nets.TryGetValue( netid, out var net ) ) return;
		foreach ( var c in net.Cons.ToArray() ) UnlinkNodes( netid, c );
		foreach ( var e in net.Entities.ToArray() ) Unlink( e );
	}

	public void LinkNodes( int a, int b )
	{
		if ( a == b || !nets.TryGetValue( a, out var na ) || !nets.TryGetValue( b, out var nb ) ) return;
		if ( na.Cons.Contains( b ) ) return;
		na.Cons.Add( b );
		if ( !nb.Cons.Contains( a ) ) nb.Cons.Add( a );
	}

	public void UnlinkNodes( int a, int b )
	{
		if ( a == b ) return;
		if ( nets.TryGetValue( a, out var na ) ) na.Cons.Remove( b );
		if ( nets.TryGetValue( b, out var nb ) ) nb.Cons.Remove( a );
	}

	/// <summary>One-way connection (rd_one_way_valve): only a's consume/supply reaches b.</summary>
	public void LinkOneWay( int from, int to )
	{
		if ( from == to || !nets.TryGetValue( from, out var n ) ) return;
		if ( !n.Cons.Contains( to ) ) n.Cons.Add( to );
	}
	public void UnlinkOneWay( int from, int to ) { if ( nets.TryGetValue( from, out var n ) ) n.Cons.Remove( to ); }

	public List<int> ConnectedNets( int netid )
	{
		var seen = new List<int> { netid };
		for ( int i = 0; i < seen.Count; i++ )
			if ( nets.TryGetValue( seen[i], out var n ) )
				foreach ( var c in n.Cons ) if ( !seen.Contains( c ) ) seen.Add( c );
		return seen;
	}

	public double GetNetResourceAmount( int netid, string res, bool sumConnected = true )
	{
		double sum = 0;
		var ids = sumConnected ? ConnectedNets( netid ) : new List<int> { netid };
		foreach ( var id in ids ) if ( nets.TryGetValue( id, out var n ) && n.Resources.TryGetValue( res, out var s ) ) sum += s.Value;
		return sum;
	}
	public double GetNetNetworkCapacity( int netid, string res, bool sumConnected = true )
	{
		double sum = 0;
		var ids = sumConnected ? ConnectedNets( netid ) : new List<int> { netid };
		foreach ( var id in ids ) if ( nets.TryGetValue( id, out var n ) && n.Resources.TryGetValue( res, out var s ) ) sum += s.Max;
		return sum;
	}
	public double GetResourceAmount( object ent, string res )
	{
		var u = Unit( ent );
		if ( u == null ) return 0;
		if ( u.Network == 0 ) return u.Resources.TryGetValue( res, out var s ) ? s.Value : 0;
		return GetNetResourceAmount( u.Network, res );
	}
	public double GetNetworkCapacity( object ent, string res )
	{
		var u = Unit( ent );
		if ( u == null ) return 0;
		if ( u.Network == 0 ) return u.Resources.TryGetValue( res, out var s ) ? s.Max : 0;
		return GetNetNetworkCapacity( u.Network, res );
	}
	public double GetUnitCapacity( object ent, string res ) => Unit( ent)?.Resources.TryGetValue( res, out var s ) == true ? s!.Max : 0;
	public double GetUnitAmount( object ent, string res ) => Unit( ent )?.Resources.TryGetValue( res, out var s ) == true ? s!.Value : 0;

	/// <summary>BuildDupeInfo: the unit's slots and network node.</summary>
	public Dictionary<string, (double Max, double Value)> DupeInfo( object ent )
		=> Unit( ent )?.Resources.ToDictionary( kv => kv.Key, kv => (kv.Value.Max, kv.Value.Value) ) ?? new();
	/// <summary>PrintDebug text of rd3_resdebug.</summary>
	public string DebugText( object ent )
	{
		var u = Unit( ent );
		if ( u == null ) return "not a resource entity";
		var parts = u.Resources.Select( kv => $"{kv.Key}: {kv.Value.Value}/{kv.Value.Max}" );
		return $"network {u.Network}: " + string.Join( ", ", parts );
	}
}
