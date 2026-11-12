using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire;

/// <summary>Breadth-first queue of pending input triggers (WireLib.CreateOutputIterator).</summary>
public sealed class OutputIterator
{
	readonly Queue<(WireNode Entity, string IName, object Value)> queue = new();
	bool processing;

	public void Add( WireNode ent, string iname, object value ) => queue.Enqueue( (ent, iname, value) );

	public void Process()
	{
		if ( processing ) return;
		processing = true;
		while ( queue.Count > 0 )
		{
			var (e, n, v) = queue.Dequeue();
			WireLib.TriggerInput( e, n, v, this );
		}
		processing = false;
	}
}

/// <summary>Port of lua/wire/server/wirelib.lua (ports, links, propagation).</summary>
public static class WireLib
{
	/// <summary>"Name (Description) [TYPE]" parsing with fallbacks, as ParsePortName.</summary>
	public static (string Name, string? Desc, string Type) ParsePortName( string nameDescType, string fallbackType, string? fallbackDesc )
	{
		string nameDesc = nameDescType;
		string type = fallbackType;
		// ^(.+) %[(.+)%]$  (greedy name: the LAST " [" wins)
		if ( nameDescType.EndsWith( "]" ) )
		{
			int i = nameDescType.LastIndexOf( " [", StringComparison.Ordinal );
			if ( i > 0 && nameDescType.Length - i - 3 >= 1 )
			{
				nameDesc = nameDescType[..i];
				type = nameDescType[(i + 2)..^1];
			}
		}
		string name = nameDesc;
		string? desc = fallbackDesc;
		// ^(.+) %((.*)%)$
		if ( nameDesc.EndsWith( ")" ) )
		{
			int i = nameDesc.LastIndexOf( " (", StringComparison.Ordinal );
			if ( i > 0 )
			{
				name = nameDesc[..i];
				desc = nameDesc[(i + 2)..^1];
			}
		}
		return (name, desc, type);
	}

	static string TypeAt( IReadOnlyList<string>? types, int i ) => types != null && i < types.Count && types[i] != null ? types[i] : WireTypes.Normal;
	static string? DescAt( IReadOnlyList<string?>? descs, int i ) => descs != null && i < descs.Count ? descs[i] : null;

	public static Dictionary<string, WireInput> CreateInputs( WireNode ent, IReadOnlyList<string> names, IReadOnlyList<string>? types = null, IReadOnlyList<string?>? descs = null )
	{
		var ports = new Dictionary<string, WireInput>();
		ent.Inputs = ports;
		for ( int n = 0; n < names.Count; n++ )
		{
			var (name, desc, tp) = ParsePortName( names[n], TypeAt( types, n ), DescAt( descs, n ) );
			ports[name] = new WireInput { Entity = ent, Name = name, Desc = desc, Type = tp, Value = WireTypes.GetDefault( tp ), Num = n + 1 };
		}
		return ports;
	}

	public static Dictionary<string, WireOutput> CreateOutputs( WireNode ent, IReadOnlyList<string> names, IReadOnlyList<string>? types = null, IReadOnlyList<string?>? descs = null )
	{
		var ports = new Dictionary<string, WireOutput>();
		ent.Outputs = ports;
		for ( int n = 0; n < names.Count; n++ )
		{
			var (name, desc, tp) = ParsePortName( names[n], TypeAt( types, n ), DescAt( descs, n ) );
			ports[name] = new WireOutput { Entity = ent, Name = name, Desc = desc, Type = tp, Value = WireTypes.GetDefault( tp ), Num = n + 1 };
		}
		return ports;
	}

	/// <summary>
	/// AdjustSpecialInputs: keeps links on ports that survive with the same type; a retyped port gets
	/// its zero value and is unlinked (deferred one tick in GMod, immediate here); vanished ports are cleared.
	/// </summary>
	public static Dictionary<string, WireInput> AdjustInputs( WireNode ent, IReadOnlyList<string> names, IReadOnlyList<string>? types = null, IReadOnlyList<string?>? descs = null )
	{
		var ports = ent.Inputs ??= new Dictionary<string, WireInput>();
		var retyped = new List<string>();
		for ( int n = 0; n < names.Count; n++ )
		{
			var (name, desc, tp) = ParsePortName( names[n], TypeAt( types, n ), DescAt( descs, n ) );
			if ( ports.TryGetValue( name, out var p ) )
			{
				if ( tp != p.Type )
				{
					retyped.Add( name );
					p.Value = WireTypes.GetDefault( tp );
					p.Type = tp;
				}
				p.Keep = true;
				p.Num = n + 1;
				p.Desc = desc;
			}
			else
			{
				ports[name] = new WireInput { Entity = ent, Name = name, Desc = desc, Type = tp, Value = WireTypes.GetDefault( tp ), Num = n + 1, Keep = true };
			}
		}
		foreach ( var (pname, port) in ports.ToArray() )
		{
			if ( port.Keep ) port.Keep = false;
			else
			{
				LinkClear( ent, pname );
				ports.Remove( pname );
			}
		}
		foreach ( var r in retyped ) LinkClear( ent, r );
		return ports;
	}

	public static Dictionary<string, WireOutput> AdjustOutputs( WireNode ent, IReadOnlyList<string> names, IReadOnlyList<string>? types = null, IReadOnlyList<string?>? descs = null )
	{
		var ports = ent.Outputs ??= new Dictionary<string, WireOutput>();
		for ( int n = 0; n < names.Count; n++ )
		{
			var (name, desc, tp) = ParsePortName( names[n], TypeAt( types, n ), DescAt( descs, n ) );
			if ( ports.TryGetValue( name, out var p ) )
			{
				if ( tp != p.Type )
				{
					DisconnectOutput( ent, name );
					p.Type = tp;
				}
				p.Keep = true;
				p.Num = n + 1;
				p.Desc = desc;
			}
			else
			{
				ports[name] = new WireOutput { Entity = ent, Name = name, Desc = desc, Type = tp, Value = WireTypes.GetDefault( tp ), Num = n + 1, Keep = true };
			}
		}
		foreach ( var (pname, port) in ports.ToArray() )
		{
			if ( port.Keep ) port.Keep = false;
			else
			{
				DisconnectOutput( ent, pname );
				ports.Remove( pname );
			}
		}
		return ports;
	}

	/// <summary>Disconnects every input wired to the given output.</summary>
	public static void DisconnectOutput( WireNode ent, string outputName )
	{
		if ( ent.Outputs == null || !ent.Outputs.TryGetValue( outputName, out var output ) ) return;
		foreach ( var (e, n) in output.Connected.ToArray() )
			if ( e.IsValid ) LinkClear( e, n );
		output.Connected.Clear();
	}

	/// <summary>
	/// Sets an input's value and calls the node's TriggerInput. Invalid values become the type's zero.
	/// Each input fires at most 9 times per tick (first call plus 8), guarding self-triggering nodes.
	/// </summary>
	public static void TriggerInput( WireNode ent, string name, object value, OutputIterator? iter = null )
	{
		if ( !ent.IsValid || ent.Inputs == null || !ent.Inputs.TryGetValue( name, out var input ) ) return;

		value = WireTypes.Coerce( input.Type, value );
		input.Value = value;

		double now = ent.World.CurTime;
		if ( input.TriggerTime != now )
		{
			input.TriggerTime = now;
			input.TriggerLimit = 8;
		}
		else if ( input.TriggerLimit <= 0 ) return;
		else input.TriggerLimit--;

		try
		{
			ent.TriggerInput( name, value, iter );
		}
		catch ( Exception e ) when ( e is not OutOfMemoryException )
		{
			ent.World.OnError?.Invoke( ent, $"Wire error ({ent}): {e.Message}" );
		}
	}

	/// <summary>
	/// Sets an output and pushes it to every connected input. Only fires on change (ARRAY, TABLE and
	/// ENTITY always), at most 8 times per tick. With an iterator the inputs are queued (breadth-first)
	/// instead of triggered directly.
	/// </summary>
	public static void TriggerOutput( WireNode ent, string oname, object value, OutputIterator? iter = null, bool force = false )
	{
		if ( !ent.IsValid || ent.Outputs == null || !ent.Outputs.TryGetValue( oname, out var output ) ) return;

		value = WireTypes.Coerce( output.Type, value );

		bool changed = !Lua.RawEq( value, output.Value )
			|| output.Type == WireTypes.Array || output.Type == WireTypes.Table
			|| (output.Type == WireTypes.Entity && !ReferenceEquals( value, output.Value ));
		if ( !changed && !force ) return;

		double now = ent.World.CurTime;
		if ( now != output.TriggerTime )
		{
			output.TriggerLimit = 8;
			output.TriggerTime = now;
		}
		else if ( output.TriggerLimit <= 0 ) return;
		output.TriggerLimit--;

		output.Value = value;

		if ( iter != null )
		{
			foreach ( var (dst, dname) in output.Connected )
				if ( dst.IsValid ) iter.Add( dst, dname, value );
			return;
		}

		iter = new OutputIterator();
		foreach ( var (dst, dname) in output.Connected.ToArray() )
			if ( dst.IsValid ) TriggerInput( dst, dname, value, iter );
		iter.Process();
	}

	/// <summary>
	/// Link_End: connects dst.input to src.output after the same checks as the wire tool
	/// (types must match unless either is ANY; bidirectional types link back). Returns an error
	/// message for the player, or null on success.
	/// </summary>
	public static string? Link( WireNode dst, string dstId, WireNode src, string srcId, List<WirePathPoint>? path = null )
	{
		if ( !dst.IsValid || dst.Inputs == null || !dst.Inputs.TryGetValue( dstId, out var input ) ) return "Invalid destination!";
		if ( !src.IsValid || src.Outputs == null ) return "Selected output not found or no output present.";
		if ( dst.ClassName == "gmod_wire_sensor" && src.ClassName != "gmod_wire_target_finder" )
			return "Beacon Sensor can only be wired to a Target Finder!";
		if ( !src.Outputs.TryGetValue( srcId, out var output ) ) return "Selected output not found or no output present.";
		if ( input.Type != output.Type && input.Type != WireTypes.Any && output.Type != WireTypes.Any )
			return $"Data Type Mismatch! Input takes {input.Type} and Output gives {output.Type}";

		path ??= new List<WirePathPoint>();
		path.Add( new WirePathPoint( src, Vec3.Zero ) );
		RawLink( dst, dstId, src, srcId, path );

		if ( WireTypes.Get( input.Type )?.BiDir == true )
			RawLink( src, srcId, dst, dstId, new List<WirePathPoint>() );
		return null;
	}

	/// <summary>Wire_Link: no type checks. Replaces any existing link on the input, then pushes the current value.</summary>
	static void RawLink( WireNode dst, string dstId, WireNode src, string srcId, List<WirePathPoint> path )
	{
		if ( dst.Inputs == null || !dst.Inputs.TryGetValue( dstId, out var input ) ) return;
		if ( src.Outputs == null || !src.Outputs.TryGetValue( srcId, out var output ) ) return;

		if ( input.Src is { IsValid: true } old && old.Outputs != null && input.SrcId != null && old.Outputs.TryGetValue( input.SrcId, out var oldOut ) )
			oldOut.Connected.RemoveAll( c => c.Entity == dst && c.Name == dstId );

		input.Src = src;
		input.SrcId = srcId;
		input.Path = path;
		output.Connected.Add( (dst, dstId) );

		dst.OnInputWireLink( dstId, input.Type, src, srcId, output.Type );
		src.OnOutputWireLink( srcId, output.Type, dst, dstId, input.Type );

		TriggerInput( dst, dstId, output.Value );
	}

	/// <summary>Link_Clear / Wire_Unlink: drops the link on an input and resets it to the type's zero.</summary>
	public static void LinkClear( WireNode ent, string iname, bool removing = false )
	{
		if ( ent.Inputs == null || !ent.Inputs.TryGetValue( iname, out var input ) ) return;
		if ( input.Src is { IsValid: true } src )
		{
			var outputs = src.Outputs;
			if ( outputs != null && input.SrcId != null && outputs.TryGetValue( input.SrcId, out var output ) )
			{
				output.Connected.RemoveAll( c => c.Entity == ent && c.Name == iname );
				src.OnOutputWireLink( input.SrcId, output.Type, ent, iname, input.Type );
				ent.OnInputWireUnlink( iname, input.Type, src, input.SrcId, output.Type );
			}
		}
		input.Src = null;
		input.SrcId = null;
		input.Path = null;
		if ( removing ) return;
		TriggerInput( ent, iname, WireTypes.GetDefault( input.Type ) );
	}

	/// <summary>WireLib.Remove: clears links in both directions when a node is deleted.</summary>
	public static void Remove( WireNode ent )
	{
		if ( ent.Inputs != null )
		{
			foreach ( var inport in ent.Inputs.Values )
			{
				if ( inport.Src is { IsValid: true } src && src.Outputs != null && inport.SrcId != null && src.Outputs.TryGetValue( inport.SrcId, out var outport ) )
					outport.Connected.RemoveAll( c => c.Entity == ent );
			}
			ent.Inputs = null;
		}
		if ( ent.Outputs != null )
		{
			foreach ( var outport in ent.Outputs.Values )
				foreach ( var (e, n) in outport.Connected.ToArray() )
					if ( e.IsValid ) LinkClear( e, n );
			ent.Outputs = null;
		}
	}

	/// <summary>Ports sorted by declaration order, as the wire tool lists them.</summary>
	public static IEnumerable<T> Sorted<T>( Dictionary<string, T>? ports ) where T : WirePort
		=> ports == null ? Enumerable.Empty<T>() : ports.Values.OrderBy( p => p.Num );
}
