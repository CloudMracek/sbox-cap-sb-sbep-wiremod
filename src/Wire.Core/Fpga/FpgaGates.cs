using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gates;

namespace Wire.Fpga;

/// <summary>Per-node gate state (the `gate` table of fpga_gates / cpu_gates in Lua).</summary>
public sealed class FpgaGateState
{
	public required Entities.WireFpga Fpga { get; init; }
	public object? Value, Memory;
	public readonly Dictionary<string, object?> Vars = new();
	/// <summary>The backing wire gate for node type "wire" (holds the gate.Memory style state of GateActions).</summary>
	public WireGate? Wire;
	public object? this[string k] { get => Vars.TryGetValue( k, out var v ) ? v : null; set { if ( value == null ) Vars.Remove( k ); else Vars[k] = value; } }
}

/// <summary>One gate of fpga_gates / cpu_gates, or a wrapped wire gate.</summary>
public sealed class FpgaGateDef
{
	public required string Key { get; init; }
	public required string Name { get; init; }
	public string[] Inputs { get; init; } = Array.Empty<string>();
	public string[] InputTypes { get; init; } = Array.Empty<string>();
	public string[] Outputs { get; init; } = { "Out" };
	public string[] OutputTypes { get; init; } = { WireTypes.Normal };
	/// <summary>Computes one value per output.</summary>
	public Func<FpgaGateState, object[], object?[]>? Run { get; init; }
	public bool IsInput, IsOutput, IsConstant, AlwaysActive, NeverActive, Timed;
	public int CompactInputs;
	public bool IsBanned { get; init; }
	public Action<FpgaGateState>? Reset { get; init; }
	/// <summary>Runs after each execution cycle.</summary>
	public Action<FpgaGateState>? PostCycle { get; init; }
	/// <summary>Runs every think; true queues the node for execution.</summary>
	public Func<FpgaGateState, bool>? PostExecution { get; init; }
}

public static class FpgaGates
{
	static readonly Dictionary<string, FpgaGateDef> fpga = new();
	static readonly Dictionary<string, FpgaGateDef> cpu = new();
	static readonly Dictionary<string, FpgaGateDef?> wire = new();

	public static IReadOnlyDictionary<string, FpgaGateDef> FpgaTable => fpga;
	public static IReadOnlyDictionary<string, FpgaGateDef> CpuTable => cpu;

	/// <summary>Node type ("wire", "fpga", "cpu") + gate key; null when the gate does not exist.</summary>
	public static FpgaGateDef? Get( string type, string key )
	{
		switch ( type )
		{
			case "fpga": return fpga.GetValueOrDefault( key );
			case "cpu": return cpu.GetValueOrDefault( key );
			case "wire":
				lock ( wire )
				{
					if ( wire.TryGetValue( key, out var d ) ) return d;
					var a = GateActions.Get( key );
					return wire[key] = a == null ? null : FromWire( a );
				}
		}
		return null;
	}

	static FpgaGateDef FromWire( GateAction a )
	{
		var ins = a.Inputs.Select( s => WireLib.ParsePortName( s, WireTypes.Normal, null ) ).ToArray();
		var types = ins.Select( ( p, i ) => a.InputTypes != null && i < a.InputTypes.Length ? a.InputTypes[i] : p.Type ).ToArray();
		var outNames = (a.Outputs ?? new[] { "Out" }).Select( s => WireLib.ParsePortName( s, WireTypes.Normal, null ) ).ToArray();
		var outTypes = outNames.Select( ( p, i ) => a.OutputTypes != null && i < a.OutputTypes.Length ? a.OutputTypes[i] : p.Type ).ToArray();
		var multi = a.Outputs != null && a.OutputMulti != null;
		return new FpgaGateDef
		{
			Key = a.Key, Name = a.Name, Inputs = ins.Select( p => p.Name ).ToArray(), InputTypes = types,
			Outputs = outNames.Select( p => p.Name ).ToArray(), OutputTypes = outTypes,
			Timed = a.Timed, CompactInputs = a.CompactInputs, IsBanned = a.IsBanned,
			Run = ( s, args ) => multi ? a.OutputMulti!( s.Wire!, args ) : new[] { a.Output?.Invoke( s.Wire!, args ) },
		};
	}

	static void Add( FpgaGateDef d ) => fpga[d.Key] = d;
	static void AddC( FpgaGateDef d ) => cpu[d.Key] = d;
	static double D( object? o ) => o is double d ? d : 0;
	static object Z( string type ) => WireTypes.GetDefault( type );
	static double Bool( bool b ) => b ? 1 : 0;

	static FpgaGates()
	{
		// ---- constants ----
		foreach ( var (k, n, t) in new[] { ("normal", "Constant Number", WireTypes.Normal), ("vector", "Constant Vector", WireTypes.Vector), ("angle", "Constant Angle", WireTypes.Angle), ("string", "Constant String", WireTypes.String) } )
			Add( new FpgaGateDef { Key = k + "-constant", Name = n, OutputTypes = new[] { t }, IsConstant = true } );
		Add( new FpgaGateDef { Key = "entity-self", Name = "Self", OutputTypes = new[] { WireTypes.Entity }, Run = ( s, a ) => new object?[] { s.Fpga.GameEntity } } );
		Add( new FpgaGateDef { Key = "entity-owner", Name = "Owner", OutputTypes = new[] { WireTypes.Entity }, Run = ( s, a ) => new object?[] { s.Fpga.Ply } } );
		Add( new FpgaGateDef { Key = "server-tickrate", Name = "Tickrate", Run = ( s, a ) => new object?[] { 1.0 / s.Fpga.World.TickInterval } } );

		// ---- IO ----
		foreach ( var (k, t) in new[] { ("normal", WireTypes.Normal), ("vector", WireTypes.Vector), ("angle", WireTypes.Angle), ("string", WireTypes.String), ("entity", WireTypes.Entity), ("array", WireTypes.Array), ("ranger", WireTypes.Ranger) } )
		{
			var cap = char.ToUpperInvariant( k[0] ) + k[1..];
			Add( new FpgaGateDef { Key = k + "-input", Name = cap + " Input", OutputTypes = new[] { t }, IsInput = true } );
			Add( new FpgaGateDef { Key = k + "-output", Name = cap + " Output", Inputs = new[] { "A" }, InputTypes = new[] { t }, Outputs = Array.Empty<string>(), OutputTypes = Array.Empty<string>(), IsOutput = true } );
		}
		Add( new FpgaGateDef { Key = "wirelink-input", Name = "Wirelink Input", Outputs = new[] { "Wirelink" }, OutputTypes = new[] { WireTypes.Wirelink }, IsInput = true } );
		Add( new FpgaGateDef { Key = "wirelink-output", Name = "Wirelink Output", Inputs = new[] { "A" }, InputTypes = new[] { WireTypes.Wirelink }, Outputs = Array.Empty<string>(), OutputTypes = Array.Empty<string>(), IsOutput = true } );

		// ---- execution ----
		Add( new FpgaGateDef { Key = "execution-delta", Name = "Execution Delta", AlwaysActive = true, Run = ( s, a ) => new object?[] { s.Fpga.CurrentExecution - s.Fpga.LastExecution } } );
		Add( new FpgaGateDef { Key = "execution-count", Name = "Execution Count", AlwaysActive = true, Run = ( s, a ) => new object?[] { (double)s.Fpga.ExecutionCount } } );
		foreach ( var t in new[] { WireTypes.Normal, WireTypes.Vector, WireTypes.Angle, WireTypes.String } )
		{
			var k = t.ToLowerInvariant();
			var tt = t;
			void Zero( FpgaGateState s ) { s.Value = Z( tt ); s.Memory = Z( tt ); }
			Add( new FpgaGateDef
			{
				Key = "execution-last-" + k, Name = "Last Value", Inputs = new[] { "A" }, InputTypes = new[] { t }, OutputTypes = new[] { t }, NeverActive = true,
				Run = ( s, a ) => { s.Memory = a[0]; return new[] { s.Value }; }, Reset = Zero, PostCycle = s => s.Value = s.Memory,
			} );
			Add( new FpgaGateDef
			{
				Key = "execution-timed-last-" + k, Name = "Timed Last Value", Inputs = new[] { "A" }, InputTypes = new[] { t }, OutputTypes = new[] { t }, NeverActive = true, Timed = true,
				Run = ( s, a ) => { var old = s.Value; s.Value = a[0]; return new[] { old }; }, Reset = Zero,
			} );
			Add( new FpgaGateDef
			{
				Key = "execution-previous-" + k, Name = "Previous Value", Inputs = new[] { "A" }, InputTypes = new[] { t }, OutputTypes = new[] { t }, NeverActive = true,
				Run = ( s, a ) => { s.Memory = a[0]; return new[] { s.Value }; }, Reset = Zero,
				PostExecution = s => { var changed = !Equals( s.Value, s.Memory ); s.Value = s.Memory; return changed; },
			} );
		}

		RegisterCpu();
	}

	static readonly string Letters = "ABCDEFGHIJKLMNOP";

	static FpgaGateDef Cpu( string key, string name, string[] ins, string[] outs, Func<FpgaGateState, double[], double[]> f, string[]? inTypes = null, string[]? outTypes = null, Action<FpgaGateState>? reset = null )
		=> new()
		{
			Key = key, Name = name, Inputs = ins, InputTypes = inTypes ?? ins.Select( _ => WireTypes.Normal ).ToArray(),
			Outputs = outs, OutputTypes = outTypes ?? outs.Select( _ => WireTypes.Normal ).ToArray(), Reset = reset,
			Run = ( s, a ) => f( s, a.Select( D ).ToArray() ).Cast<object?>().ToArray(),
		};

	static void RegisterCpu()
	{
		string[] L( int n ) => Letters.Take( n ).Select( c => c.ToString() ).ToArray();
		AddC( Cpu( "logic-buffer", "Buffer", L( 1 ), new[] { "A" }, ( s, a ) => new[] { Bool( a[0] != 0 ) } ) );
		AddC( Cpu( "logic-not", "NOT", L( 1 ), new[] { "~A" }, ( s, a ) => new[] { Bool( a[0] == 0 ) } ) );
		AddC( Cpu( "logic-and", "AND", L( 2 ), new[] { "A&B" }, ( s, a ) => new[] { Bool( a[0] != 0 && a[1] != 0 ) } ) );
		AddC( Cpu( "logic-or", "OR", L( 2 ), new[] { "A|B" }, ( s, a ) => new[] { Bool( a[0] != 0 || a[1] != 0 ) } ) );
		AddC( Cpu( "logic-nand", "NAND", L( 2 ), new[] { "~(A|B)" }, ( s, a ) => new[] { Bool( !(a[0] != 0 && a[1] != 0) ) } ) );
		AddC( Cpu( "logic-nor", "NOR", L( 2 ), new[] { "~(A|B)" }, ( s, a ) => new[] { Bool( !(a[0] != 0 || a[1] != 0) ) } ) );
		AddC( Cpu( "logic-xor", "XOR", L( 2 ), new[] { "A^B" }, ( s, a ) => new[] { Bool( (a[0] != 0) != (a[1] != 0) ) } ) );
		AddC( Cpu( "logic-xnor", "XNOR", L( 2 ), new[] { "~(A^B)" }, ( s, a ) => new[] { Bool( (a[0] != 0) == (a[1] != 0) ) } ) );
		foreach ( var n in new[] { 4, 8, 16 } )
			AddC( Cpu( $"logic-not-{n}", $"{n}-bit NOT", L( n ), L( n ).Select( c => "~" + c ).ToArray(), ( s, a ) => a.Select( v => Bool( v == 0 ) ).ToArray() ) );
		foreach ( var n in new[] { 3, 4, 8 } )
		{
			var names = string.Join( "&", L( n ) );
			AddC( Cpu( $"logic-and-{n}", $"{n}-way AND", L( n ), new[] { names }, ( s, a ) => new[] { Bool( a.All( v => v != 0 ) ) } ) );
			AddC( Cpu( $"logic-or-{n}", $"{n}-way OR", L( n ), new[] { string.Join( "|", L( n ) ) }, ( s, a ) => new[] { Bool( a.Any( v => v != 0 ) ) } ) );
		}

		// arithmetic
		AddC( Cpu( "arithmetic-half-adder", "Half Adder", L( 2 ), new[] { "Sum", "Carry" }, ( s, a ) => a[0] != 0 && a[1] != 0 ? new[] { 0.0, 1 } : a[0] != 0 || a[1] != 0 ? new[] { 1.0, 0 } : new[] { 0.0, 0 } ) );
		AddC( Cpu( "arithmetic-full-adder", "Full Adder", new[] { "A", "B", "Carry" }, new[] { "Sum", "Carry" }, ( s, a ) =>
		{
			var v = a.Count( x => x != 0 );
			return new[] { Bool( v == 1 || v == 3 ), Bool( v >= 2 ) };
		} ) );
		AddC( Cpu( "arithmetic-half-subtractor", "Half Subtractor", L( 2 ), new[] { "Difference", "Borrow" }, ( s, a ) =>
			a[0] == 0 && a[1] != 0 ? new[] { 1.0, 1 } : a[0] != 0 && a[1] == 0 ? new[] { 1.0, 0 } : new[] { 0.0, 0 } ) );
		AddC( Cpu( "arithmetic-full-subtractor", "Full Subtractor", new[] { "A", "B", "Borrow" }, new[] { "Difference", "Borrow" }, ( s, a ) =>
		{
			bool x = a[0] != 0, y = a[1] != 0, c = a[2] != 0;
			if ( !x && !y && c ) return new[] { 1.0, 1 };
			if ( !x && y && !c ) return new[] { 1.0, 1 };
			if ( !x && y && c ) return new[] { 0.0, 1 };
			if ( x && !y && !c ) return new[] { 1.0, 0 };
			if ( x && y && c ) return new[] { 1.0, 1 };
			return new[] { 0.0, 0 };
		} ) );
		foreach ( var n in new[] { 4, 8, 16 } )
		{
			int mask = (1 << n) - 1;
			AddC( Cpu( $"arithmetic-{n}-bit-adder", $"{n}-bit Adder", new[] { $"[{n}-bit] A", $"[{n}-bit] B", "Carry" }, new[] { $"Sum [{n}-bit]", "Carry" }, ( s, a ) =>
			{
				long v = ((long)a[0] & mask) + ((long)a[1] & mask) + (a[2] != 0 ? 1 : 0);
				return new[] { (double)(v & mask), Bool( v > mask ) };
			} ) );
		}

		// bitwise (bit-xor reproduces the original bug: it returns bor)
		AddC( Cpu( "bit-not", "Not", L( 1 ), new[] { "~A" }, ( s, a ) => new[] { (double)~(int)(long)a[0] } ) );
		AddC( Cpu( "bit-or", "Or", L( 2 ), new[] { "A|B" }, ( s, a ) => new[] { (double)((int)(long)a[0] | (int)(long)a[1]) } ) );
		AddC( Cpu( "bit-and", "And", L( 2 ), new[] { "A&B" }, ( s, a ) => new[] { (double)((int)(long)a[0] & (int)(long)a[1]) } ) );
		AddC( Cpu( "bit-xor", "Xor", L( 2 ), new[] { "A^B" }, ( s, a ) => new[] { (double)((int)(long)a[0] | (int)(long)a[1]) } ) );

		// conversion
		foreach ( var n in new[] { 4, 8, 16 } )
		{
			var bits = Enumerable.Range( 1, n ).Reverse().Select( i => $"Bit {i}" ).ToArray();
			int nn = n;
			AddC( Cpu( $"normal-to-{n}bit", $"To {n}-bit", L( 1 ), bits, ( s, a ) =>
				Enumerable.Range( 0, nn ).Select( i => Bool( (((long)a[0]) & (1L << (nn - 1 - i))) > 0 ) ).ToArray() ) );
			AddC( Cpu( $"{n}bit-to-normal", $"From {n}-bit", bits, new[] { "Out" }, ( s, a ) =>
				new[] { Enumerable.Range( 0, nn ).Sum( i => a[i] != 0 ? (double)(1L << (nn - 1 - i)) : 0 ) } ) );
			AddC( Cpu( $"{n}bit-to-signed-normal", $"From signed {n}-bit", bits, new[] { "Out" }, ( s, a ) =>
				new[] { Enumerable.Range( 0, nn ).Sum( i => a[i] == 0 ? 0 : i == 0 ? -(double)(1L << (nn - 1)) : (double)(1L << (nn - 1 - i)) ) } ) );
		}

		// memory
		AddC( Cpu( "memory-program-counter-edge-trigger", "Program Counter (Edge Triggered)", new[] { "Increment", "Load", "LoadAddress", "Reset", "Clock" }, new[] { "Address" }, ( s, a ) =>
		{
			bool clock = a[4] != 0;
			var addr = D( s["Address"] );
			if ( s["PrevClock"] is bool prev ? prev != clock && clock : clock )
			{
				if ( a[0] != 0 ) addr += 1;
				if ( a[1] != 0 ) addr = Math.Floor( a[2] );
				if ( a[3] != 0 ) addr = 0;
			}
			s["Address"] = addr; s["PrevClock"] = clock;
			return new[] { addr };
		}, reset: s => { s["Address"] = 0.0; s["PrevClock"] = null; } ) );
		AddC( Cpu( "memory-register", "Register", new[] { "Data", "Clock" }, new[] { "Out" }, ( s, a ) =>
		{
			if ( a[1] != 0 ) s["Value"] = a[0];
			return new[] { D( s["Value"] ) };
		}, reset: s => s["Value"] = 0.0 ) );
		AddC( Cpu( "memory-register-edge-trigger", "Register (Edge Triggered)", new[] { "Data", "Clock" }, new[] { "Out" }, ( s, a ) =>
		{
			bool clock = a[1] != 0;
			if ( s["PrevClock"] is not bool prev || prev != clock )
			{
				s["PrevClock"] = clock;
				if ( clock ) s["Value"] = a[0];
			}
			return new[] { D( s["Value"] ) };
		}, reset: s => { s["Value"] = 0.0; s["PrevClock"] = null; } ) );

		// selection
		foreach ( var n in new[] { 2, 4, 8, 16 } )
		{
			int nn = n;
			AddC( Cpu( $"selection-{n}-mux", $"{n}-to-1 Mux", new[] { "Select" }.Concat( L( n ) ).ToArray(), new[] { "Out" }, ( s, a ) =>
			{
				var sel = (int)Math.Floor( a[0] );
				return new[] { sel >= 0 && sel < nn ? a[1 + sel] : 0 };
			} ) );
			AddC( Cpu( $"selection-{n}-demux", $"1-to-{n} Demux", new[] { "Select", "In" }, L( n ), ( s, a ) =>
			{
				var r = new double[nn];
				var sel = (int)Math.Floor( a[0] );
				if ( sel >= 0 && sel < nn ) r[sel] = a[1];
				return r;
			} ) );
		}
	}
}
