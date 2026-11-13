using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Fpga;
using Wire.Gates;

namespace Wire.Entities;

/// <summary>
/// gmod_wire_fpga: a node-graph chip. The graph (FpgaData) is validated and compiled on upload; nodes are wire gates,
/// FPGA gates (constants, IO, execution state) or CPU gates. Execution follows the original's active-node queue:
/// changed nodes propagate along edges, a node waits until every active source has run, and a cycle without a
/// "last/previous" gate in it is reported as an infinite loop.
/// </summary>
public class WireFpga : WireDevice
{
	public override string ClassName => "gmod_wire_fpga";
	public override string PrintName => "Wire FPGA";
	public override string WireDebugName => "FPGA";

	public FpgaData? Data { get; private set; }
	public string? ErrorMessage { get; private set; }
	public bool HasError => ErrorMessage != null;
	public int ExecutionCount { get; private set; }
	public double LastExecution { get; private set; }
	public double CurrentExecution { get; private set; }

	sealed class Compiled
	{
		public Dictionary<int, FpgaGateDef> Defs = new();
		public Dictionary<int, FpgaGateState> States = new();
		/// <summary>edges[from] = list of (output number, to, input number)</summary>
		public Dictionary<int, List<(int Out, int To, int In)>> Edges = new();
		public Dictionary<string, List<int>> InputNodes = new();
		public List<int> OutputNodes = new(), Timed = new(), NeverActive = new(), AlwaysActive = new(), PostCycle = new(), PostExecution = new();
		public Dictionary<int, object?[]> Values = new();
		public Dictionary<int, object?> InputValues = new();
		public List<WireGate> Gates = new();
	}

	Compiled? c;
	readonly HashSet<int> lazy = new();
	double lastTimed;

	public WireFpga( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, Array.Empty<string>() );
		WireLib.CreateOutputs( this, Array.Empty<string>() );
		SetOverlayText( "(none)" );
	}

	public override bool WantsThink => c != null && !HasError;

	// ---- validation ----

	/// <summary>Returns the first problem of the graph, or null when it can be uploaded.</summary>
	public static string? Validate( FpgaData data )
	{
		if ( data.Nodes.Count == 0 ) return "missing nodes";
		var inTypes = new Dictionary<string, string>();
		var outNames = new HashSet<string>();
		foreach ( var (_, n) in data.Nodes )
		{
			var def = FpgaGates.Get( n.Type, n.Gate );
			if ( def == null ) return "invalid gate";
			if ( def.IsBanned ) return "banned gate";
			if ( n.Type == "fpga" && def.IsInput )
			{
				if ( string.IsNullOrEmpty( n.IoName ) ) return "missing input name";
				if ( data.ExecuteOnTrigger && n.IoName == "Trigger" ) return "'Trigger' input name is reserved";
				if ( inTypes.TryGetValue( n.IoName!, out var t ) && t != def.OutputTypes[0] ) return $"duplicate input name ({n.IoName}) where type differs";
				inTypes[n.IoName!] = def.OutputTypes[0];
			}
			if ( n.Type == "fpga" && def.IsOutput )
			{
				if ( string.IsNullOrEmpty( n.IoName ) ) return "missing output name";
				if ( !outNames.Add( n.IoName! ) ) return $"duplicate output name ({n.IoName})";
			}
		}
		foreach ( var (_, n) in data.Nodes )
		{
			var def = FpgaGates.Get( n.Type, n.Gate )!;
			foreach ( var (inNum, cn) in n.Connections )
			{
				if ( !data.Nodes.TryGetValue( cn.FromNode, out var from ) ) return "connection exists to invalid node";
				if ( inNum < 1 || inNum > def.Inputs.Length ) return "connection on nonexistant input";
				var fdef = FpgaGates.Get( from.Type, from.Gate )!;
				if ( cn.OutputNum < 1 || cn.OutputNum > fdef.Outputs.Length ) return "connection on nonexistant output";
				var a = def.InputTypes[inNum - 1];
				var b = fdef.OutputTypes[cn.OutputNum - 1];
				if ( a != b && a != WireTypes.Any && b != WireTypes.Any )
					return $"type mismatch between input and output ({a} != {b})";
			}
		}
		return null;
	}

	// ---- upload / compile ----

	/// <summary>Validates and compiles the data, rebuilds the ports and runs every node once. Returns the error, or null.</summary>
	public string? Upload( FpgaData data )
	{
		var err = Validate( data );
		if ( err != null ) { Fail( "Compile error: " + err ); return ErrorMessage; }
		Data = data;
		ErrorMessage = null;
		Reset();
		return ErrorMessage;
	}

	/// <summary>Rebuilds ports and state from <see cref="Data"/> and runs everything once (also clears an execution error).</summary>
	public void Reset()
	{
		if ( Data == null ) return;
		ErrorMessage = null;
		ReleaseGates();
		var d = Data;
		var k = new Compiled();
		var inTypes = new Dictionary<string, string>();
		var outTypes = new Dictionary<string, string>();
		foreach ( var (id, n) in d.Nodes.OrderBy( p => p.Key ) )
		{
			var def = FpgaGates.Get( n.Type, n.Gate )!;
			k.Defs[id] = def;
			var st = new FpgaGateState { Fpga = this };
			if ( n.Type == "wire" )
			{
				var g = new WireGate( World, n.Gate );
				g.Remove(); // state only; the node is evaluated by this chip, not by the wire system
				st.Wire = g;
				k.Gates.Add( g );
			}
			def.Reset?.Invoke( st );
			k.States[id] = st;
			k.Values[id] = def.OutputTypes.Select( t => SafeZero( t ) ).ToArray();
			foreach ( var (inNum, cn) in n.Connections )
			{
				if ( !k.Edges.TryGetValue( cn.FromNode, out var l ) ) k.Edges[cn.FromNode] = l = new();
				l.Add( (cn.OutputNum, id, inNum) );
			}
			if ( n.Type == "fpga" && def.IsInput )
			{
				if ( !k.InputNodes.TryGetValue( n.IoName!, out var ids ) ) k.InputNodes[n.IoName!] = ids = new();
				ids.Add( id );
				inTypes[n.IoName!] = def.OutputTypes[0];
				k.InputValues[id] = SafeZero( def.OutputTypes[0] );
			}
			if ( n.Type == "fpga" && def.IsOutput ) { k.OutputNodes.Add( id ); outTypes[n.IoName!] = def.InputTypes[0]; }
			if ( def.Timed ) k.Timed.Add( id );
			if ( def.NeverActive ) k.NeverActive.Add( id );
			if ( def.AlwaysActive ) k.AlwaysActive.Add( id );
			if ( def.PostCycle != null ) k.PostCycle.Add( id );
			if ( def.PostExecution != null ) k.PostExecution.Add( id );
		}

		var inNames = new List<string>(); var inTs = new List<string>();
		if ( d.ExecuteOnTrigger ) { inNames.Add( "Trigger" ); inTs.Add( WireTypes.Normal ); }
		foreach ( var (nm, t) in inTypes.OrderBy( p => k.InputNodes[p.Key][0] ) ) { inNames.Add( nm ); inTs.Add( t ); }
		var outNms = outTypes.OrderBy( p => k.OutputNodes.First( id => d.Nodes[id].IoName == p.Key ) ).ToList();
		c = k;
		lazy.Clear();
		ExecutionCount = 0;
		LastExecution = CurrentExecution = World.CurTime;
		lastTimed = World.CurTime;
		WireLib.AdjustInputs( this, inNames, inTs );
		WireLib.AdjustOutputs( this, outNms.Select( p => p.Key ).ToList(), outNms.Select( p => p.Value ).ToList() );
		UpdateOverlay();
		Execute( k.Defs.Keys );
	}

	static object SafeZero( string t ) { try { return WireTypes.GetDefault( t ); } catch ( WireException ) { return 0.0; } }

	void ReleaseGates() { c = null; }

	void Fail( string msg )
	{
		ErrorMessage = msg;
		UpdateOverlay();
	}

	void UpdateOverlay()
	{
		var name = Data?.Name ?? "";
		SetOverlayText( (name.Length > 0 ? name : "(none)") + (HasError ? "\n" + ErrorMessage : "") );
	}

	// ---- wire interface ----

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( c == null || HasError || Data == null ) return;
		if ( name == "Trigger" )
		{
			if ( Data.ExecuteOnTrigger && value is double t && t != 0 ) Execute( Array.Empty<int>() );
			return;
		}
		if ( !c.InputNodes.TryGetValue( name, out var ids ) ) return;
		foreach ( var id in ids ) c.InputValues[id] = value;
		if ( Data.ExecuteOnInputs ) Execute( ids );
		else foreach ( var id in ids ) lazy.Add( id );
	}

	public override bool Think()
	{
		if ( c == null || HasError || Data == null ) return false;
		NextThink( World.CurTime );
		var k = c;

		// post-execution hooks (e.g. "previous value" gates changing state after a cycle)
		List<int>? changed = null;
		foreach ( var id in k.PostExecution )
			if ( k.Defs[id].PostExecution!( k.States[id] ) ) ( changed ??= new() ).Add( id );
		if ( changed != null ) Execute( changed );
		if ( HasError ) return true;

		var interval = Math.Max( Data.ExecutionInterval, 0.001 );
		if ( World.CurTime >= lastTimed + interval )
		{
			lastTimed = World.CurTime;
			if ( Data.ExecuteOnTimed )
			{
				if ( k.Timed.Count > 0 || lazy.Count > 0 ) Execute( k.Timed );
			}
			else foreach ( var id in k.Timed ) lazy.Add( id );
		}
		return true;
	}

	// ---- execution ----

	object? InputValue( int id, int input )
	{
		var def = c!.Defs[id];
		if ( Data!.Nodes[id].Connections.TryGetValue( input + 1, out var cn ) )
		{
			var vals = c.Values[cn.FromNode];
			if ( cn.OutputNum - 1 < vals.Length ) return vals[cn.OutputNum - 1];
		}
		return SafeZero( def.InputTypes[input] );
	}

	void CalculateNode( int id )
	{
		var k = c!;
		var def = k.Defs[id];
		var node = Data!.Nodes[id];
		object?[] res;
		if ( def.IsInput )
			res = new[] { k.InputValues.GetValueOrDefault( id ) ?? SafeZero( def.OutputTypes[0] ) };
		else if ( def.IsConstant )
			res = new[] { ConstValue( node, def.OutputTypes[0] ) };
		else if ( def.IsOutput )
			res = new[] { InputValue( id, 0 ) };
		else
		{
			object[] args;
			if ( def.CompactInputs > 0 )
			{
				var l = new List<object>();
				for ( int i = 0; i < def.Inputs.Length; i++ )
					if ( node.Connections.ContainsKey( i + 1 ) ) l.Add( InputValue( id, i )! );
				for ( int i = l.Count; i < def.CompactInputs; i++ )
					l.Add( SafeZero( def.InputTypes[Math.Min( i, def.InputTypes.Length - 1 )] ) );
				args = l.ToArray();
			}
			else args = Enumerable.Range( 0, def.Inputs.Length ).Select( i => InputValue( id, i )! ).ToArray();
			var r = def.Run?.Invoke( k.States[id], args );
			res = new object?[def.Outputs.Length];
			for ( int i = 0; i < res.Length; i++ )
				res[i] = r != null && i < r.Length && r[i] != null ? r[i] : SafeZero( def.OutputTypes[i] );
			if ( r == null || r.Length == 0 ) res = def.OutputTypes.Select( t => (object?)SafeZero( t ) ).ToArray();
		}
		k.Values[id] = res;
	}

	static object? ConstValue( FpgaNode n, string type )
	{
		var v = n.Value;
		switch ( type )
		{
			case WireTypes.Normal:
				return v switch { double d => d, int i => (double)i, string s when double.TryParse( s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var p ) => p, _ => 0.0 };
			case WireTypes.String:
				return WireText.ParseEscapes( v as string ?? "" );
			case WireTypes.Vector:
				return v switch { Vec3 x => x, double[] a when a.Length >= 3 => new Vec3( a[0], a[1], a[2] ), _ => new Vec3( 0, 0, 0 ) };
			case WireTypes.Angle:
				return v switch { Ang x => x, double[] a when a.Length >= 3 => new Ang( a[0], a[1], a[2] ), _ => new Ang( 0, 0, 0 ) };
		}
		return SafeZero( type );
	}

	/// <summary>One cycle: the changed nodes (plus queued lazy ones) run, and everything downstream of them in dependency order.</summary>
	void Execute( IEnumerable<int> changedNodes )
	{
		if ( c == null || Data == null || HasError ) return;
		var k = c;
		try
		{
			ExecutionCount++;
			LastExecution = CurrentExecution;
			CurrentExecution = World.CurTime;

			var start = new List<int>();
			var seen = new HashSet<int>();
			foreach ( var id in changedNodes ) if ( seen.Add( id ) ) start.Add( id );
			foreach ( var id in lazy ) if ( seen.Add( id ) ) start.Add( id );
			lazy.Clear();

			// everything reachable from the changed nodes is active
			var active = new HashSet<int>( start );
			var stack = new Stack<int>( start );
			while ( stack.Count > 0 )
			{
				var id = stack.Pop();
				if ( !k.Edges.TryGetValue( id, out var es ) ) continue;
				foreach ( var e in es ) if ( active.Add( e.To ) ) stack.Push( e.To );
			}
			foreach ( var id in k.NeverActive ) active.Remove( id );
			var queue = new Queue<int>();
			var queued = new HashSet<int>();
			foreach ( var id in start ) if ( queued.Add( id ) ) queue.Enqueue( id );
			foreach ( var id in k.AlwaysActive ) { active.Add( id ); if ( queued.Add( id ) ) queue.Enqueue( id ); }

			var visited = new HashSet<int>();
			int stuck = 0, iterations = 0;
			while ( queue.Count > 0 )
			{
				if ( ++iterations > 50000 ) throw new FpgaException( "stuck in loop for too long" );
				var id = queue.Dequeue();
				var node = Data.Nodes[id];
				if ( !(k.Defs[id].NeverActive && seen.Contains( id )) && node.Connections.Values.Any( cn => cn.FromNode != id && active.Contains( cn.FromNode ) && !visited.Contains( cn.FromNode ) ) )
				{
					queue.Enqueue( id );
					if ( ++stuck > queue.Count ) throw new FpgaException( "stuck in infinite loop" );
					continue;
				}
				stuck = 0;
				visited.Add( id );
				try { CalculateNode( id ); }
				catch ( Exception e ) when ( e is not FpgaException ) { throw new FpgaException( "runtime error at gate " + k.Defs[id].Name ); }
				if ( k.Defs[id].IsOutput )
				{
					Out( node.IoName!, k.Values[id][0] ?? SafeZero( k.Defs[id].InputTypes[0] ) );
					continue;
				}
				if ( k.Edges.TryGetValue( id, out var es ) )
					foreach ( var e in es ) if ( queued.Add( e.To ) ) queue.Enqueue( e.To );
			}

			foreach ( var id in k.PostCycle )
			{
				k.Defs[id].PostCycle!( k.States[id] );
				CalculateNode( id );
			}
		}
		catch ( FpgaException e )
		{
			Fail( "Error: " + e.Message );
		}
	}

	sealed class FpgaException : Exception { public FpgaException( string m ) : base( m ) { } }

	// ---- duplicator ----

	public override Dictionary<string, object> Settings => Data == null ? new() : new() { ["Data"] = Data };

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		if ( s.TryGetValue( "Data", out var d ) && d is FpgaData fd ) Upload( fd );
	}

	protected override void OnRemove() { c = null; }
}
