using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodGlobals;

namespace Wire
{

// sources/wiremod_wire lua/wire/wireshared.lua, whole, in the order of the Lua file. The file runs once per Lua state; one process holds the server
// state and the client state here, so the file level is LoadShared (both states, and the SERVER branches) and LoadSharedClient (the CLIENT branches).
// The functions that only exist on one side of the Lua (WireLib.AddNotify, HasPorts, GetPorts, _RemoveWire, GetServerUUID are defined per side)
// are WireLib.* for the server and WireLib.Client.* for the client.

/// <summary>WireLib.GetComputeIfEntityTransformDirty(compute): the table the Lua returns (indexed by entity, callable); data is { pos, ang, result }.</summary>
public sealed class ComputeIfEntityTransformDirty<T>
{
	readonly Func<Entity, T> compute;
	readonly Dictionary<Entity, object?[]> t = new();
	public ComputeIfEntityTransformDirty( Func<Entity, T> compute ) { this.compute = compute; }

	/// <summary>__index=function(t,ent) local r={Vector(math.huge), Angle()} t[ent]=r return r end</summary>
	object?[] Index( Entity ent )
	{
		if ( !t.TryGetValue( ent, out var r ) ) { r = new object?[] { new Vec3( double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity ), new Ang( 0, 0, 0 ), default( T ) }; t[ent] = r; }
		return r;
	}

	/// <summary>__call=function(t,ent)</summary>
	public T Call( Entity ent )
	{
		var data = Index( ent );
		var pos = ent.GetPos(); var ang = ent.GetAngles();
		if ( !pos.Equals( data[0] ) || !ang.Equals( data[1] ) )
		{
			data[0] = pos;
			data[1] = ang;
			data[2] = compute( ent );
		}
		return (T)data[2]!;
	}

	/// <summary>t[ent] = nil</summary>
	public void Remove( Entity ent ) => t.Remove( ent );
}

/// <summary>The file locals of wireshared.lua of one world (the ents_with_inputs / ents_with_outputs of both sides, the queues, the force limits, the server UUID).</summary>
public sealed class WireSharedState
{
	/// <summary>ents_with_inputs / ents_with_outputs of the wire_ports section on the server: eid to { { Name, Type, Desc, Num } ... }.</summary>
	public readonly Dictionary<int, List<object?[]>> ents_with_inputs = new(), ents_with_outputs = new();
	/// <summary>The same two tables on the client: eid to { { name, type, desc, connected (inputs only) } ... }.</summary>
	public readonly Dictionary<int, List<object?[]>> cl_ents_with_inputs = new(), cl_ents_with_outputs = new();
	/// <summary>WirePortQueue of the server and of the client.</summary>
	public WireLib.NetQueue WirePortQueue = null!, ClWirePortQueue = null!;
	/// <summary>max_force, min_force (nil until the timer of WireForceLimit ran).</summary>
	public double? max_force, min_force;
	/// <summary>SERVER_UUID of the client.</summary>
	public string? SERVER_UUID;
}

public static partial class WireLib
{
	static WireSharedState Sh => GmodWorld.Current.WireSharedState ??= new WireSharedState();

	// extra table functions
	// (table.MakeNonIterable, table.Compact, table.RemoveFastByValue and string.GetNormalizedFilepath are in Gmod/ShimWireshared.cs: table.* / string.*)

	// Cheaper string.Trim* functions (when pattern is not used)
	public static string Trim( string line, string? @char = null )
	{
		if ( @char != null )
		{
			return gmstring.Trim( line, @char );
		}

		var length = line.Length;
		int? first = null;

		for ( var i = 1; i <= length; i++ )
		{
			var b = Lua.Byte( line, i )!.Value;

			if ( b != 32 && (b < 9 || b > 13) )
			{
				first = i;
				break;
			}
		}

		if ( first == null )
		{
			return "";
		}

		int? last = null;

		for ( var i = length; i >= 1; i-- )
		{
			var b = Lua.Byte( line, i )!.Value;

			if ( b != 32 && (b < 9 || b > 13) )
			{
				last = i;
				break;
			}
		}

		return Lua.Sub( line, first.Value, last!.Value );
	}

	public static string TrimLeft( string line, string? @char = null )
	{
		if ( @char != null )
		{
			return gmstring.TrimLeft( line, @char );
		}

		for ( var i = 1; i <= line.Length; i++ )
		{
			var b = Lua.Byte( line, i )!.Value;

			if ( b != 32 && (b < 9 || b > 13) )
			{
				return Lua.Sub( line, i );
			}
		}

		return "";
	}

	public static string TrimRight( string line, string? @char = null )
	{
		if ( @char != null )
		{
			return gmstring.TrimRight( line, @char );
		}

		for ( var i = line.Length; i >= 1; i-- )
		{
			var b = Lua.Byte( line, i )!.Value;

			if ( b != 32 && (b < 9 || b > 13) )
			{
				return Lua.Sub( line, 1, i );
			}
		}

		return "";
	}

	// end extra table functions (pairs_sortkeys ... pairs_map are the globals of the Lua file: Wire.Gmod.Gmod, below)

	//------------------------------------------------------------------------------

	/// <summary>do -- containers: the metatables are classes here; WireLib.containers[container_name] = meta is the registry.</summary>
	public static class containers
	{
		/// <summary>WireLib.containers[container_name]: the classes made by newclass.</summary>
		public static readonly Dictionary<string, Type> Registry = new();

		/// <summary>new(metatable, ...): a table of that class, Initialize called with the arguments when it has one.</summary>
		public static T @new<T>( params object?[] args ) where T : IContainer, new()
		{
			var tbl = new T();
			tbl.Initialize( args );
			return tbl;
		}

		/// <summary>newclass(container_name)</summary>
		public static void newclass<T>( string container_name ) where T : IContainer, new()
		{
			Registry[container_name] = typeof( T );
		}
	}

	/// <summary>An instance of a class of WireLib.containers (its metatable has Initialize).</summary>
	public interface IContainer
	{
		void Initialize( object?[] args );
	}

	/// <summary>do -- class autocleanup</summary>
	public sealed class autocleanup : IContainer
	{
		// rawset( self, "depth" / "parent" / "parentindex" / "data" )
		int depth;
		autocleanup? parent;
		object? parentindex;
		Dictionary<object, object?> data = new();

		static autocleanup() { containers.newclass<autocleanup>( "autocleanup" ); }

		public autocleanup() { }

		/// <summary>function autocleanup:Initialize(depth, parent, parentindex)</summary>
		public void Initialize( object?[] args )
		{
			Initialize( args.Length > 0 && args[0] != null ? Convert.ToInt32( args[0] ) : null, args.Length > 1 ? args[1] as autocleanup : null, args.Length > 2 ? args[2] : null );
		}

		public void Initialize( int? depth, autocleanup? parent = null, object? parentindex = null )
		{
			this.depth = depth ?? 0;
			this.parent = parent;
			this.parentindex = parentindex;
			this.data = new();
		}

		static object Key( object index ) => index is int i ? (double)i : index;

		/// <summary>function autocleanup:__index(index) and function autocleanup:__newindex(index, value)</summary>
		public object? this[object index]
		{
			get
			{
				index = Key( index );
				var data = this.data;

				data.TryGetValue( index, out var element );
				if ( Lua.Truthy( element ) ) return element;

				var depth = this.depth;
				if ( depth == 0 ) return null;
				element = containers.@new<autocleanup>( depth - 1, this, index );

				return element;
			}
			set
			{
				index = Key( index );
				var data = this.data;
				var parent = this.parent;
				var parentindex = this.parentindex;

				if ( value != null && data.Count == 0 && parent != null ) parent[parentindex!] = this;
				if ( value == null ) data.Remove( index ); else data[index] = value;
				if ( value == null && data.Count == 0 && parent != null ) parent[parentindex!] = null;
			}
		}

		/// <summary>function autocleanup:__pairs()</summary>
		public IEnumerable<KeyValuePair<object, object?>> __pairs()
		{
			var data = this.data;

			return data.ToArray();
		}
	}

	//------------------------------------------------------------------------------

	/*
	wire_addnotify: send notifications to the client
		WireLib.AddNotify([ply, ]Message, Type, Duration[, Sound])
		If ply is left out, the notification is sent to everyone. If Sound is left out, no sound is played.
		On the client, only the local player can be notified.
	*/

	// The following sounds can be used:
	// NOTIFYSOUND_NONE ... NOTIFYSOUND_CONFIRM4 are in Gmod/ShimWireshared.cs (globals)

	/// <summary>function WireLib.AddNotify(ply, Message, Type, Duration, Sound) (server): ply may be left out (a string first argument), then the notification goes to everyone.</summary>
	public static void AddNotify( object? ply, object? Message, object? Type = null, object? Duration = null, object? Sound = null )
	{
		if ( isstring( ply ) ) { (ply, Message, Type, Duration, Sound) = (null, ply, Message, Type, Duration); }
		if ( ply is Entity pl && !pl.IsValid() ) return;

		net.Start( "wire_addnotify" );
		net.WriteString( (string)Message! );
		net.WriteUInt( Type != null ? Convert.ToDouble( Type ) : 0, 3 );
		net.WriteFloat( Convert.ToDouble( Duration ) );
		net.WriteUInt( Sound != null ? Convert.ToDouble( Sound ) : 0, 4 );
		if ( ply != null ) net.Send( (Entity)ply ); else net.Broadcast();
	}

	/// <summary>wire_clienterror: displays Lua errors on the client. Usage: WireLib.ClientError("Hello", ply)</summary>
	public static void ClientError( string message, Entity? ply )
	{
		net.Start( "wire_clienterror" );
		net.WriteString( Lua.Sub( message, 1, 65532 ) );
		net.Send( ply );
	}

	/// <summary>WireLib.NetQueue: the class (callable: WireLib.NetQueue("name", receivecb)) of the queues that send items in acked batches.</summary>
	/// <summary>queue:add(item): what SendPortInfo / SendDeletePort / SendLinkInfo take (the NetQueue itself or the queue of one player).</summary>
	public interface IQueueAdd { void add( Action item ); }

	public sealed class NetQueue : IQueueAdd
	{
		const int max_items_per_flush = 1024;
		const int queue_limit = 65536;
		const int ack_timeout = 30;

		/// <summary>PlyQueue()</summary>
		public sealed class PlyQueue : IQueueAdd
		{
			public bool __flushing = false;
			public double __ack_timeout = 0;
			public readonly List<Action> items = new();
			public void add( Action item )
			{
				var n = items.Count + 1;
				if ( n > queue_limit ) return;
				items.Add( item );
			}
		}

		/// <summary>The NULL key of the client queue (plyqueues[NULL]).</summary>
		static readonly object NullKey = new();

		public string name;
		public Action? receivecb;
		public bool flushing = false;
		/// <summary>plyqueues = setmetatable({},{__index = function(t,k) local v=PlyQueue() t[k]=v return v end})</summary>
		readonly Dictionary<object, PlyQueue> plyqueues_ = new();
		/// <summary>SERVER or CLIENT: the state of the Lua file this queue was made by.</summary>
		readonly bool server;

		NetQueue( string name, Action? receivecb, bool server ) { this.name = name; this.receivecb = receivecb; this.server = server; }

		public PlyQueue plyqueues( Entity? ply )
		{
			object key = (object?)ply ?? NullKey;
			if ( !plyqueues_.TryGetValue( key, out var v ) ) { v = new PlyQueue(); plyqueues_[key] = v; }
			return v;
		}

		/// <summary>__call = function(t, name, receivecb): server is whether the queue is made by the server state (the client state otherwise).</summary>
		public static NetQueue Call( string name, Action? receivecb = null, bool server = true )
		{
			if ( server ) util.AddNetworkString( name );

			var queue = new NetQueue( name, receivecb, server );

			if ( server ) net.Receive( name, ( int len, Entity? ply ) => queue.receive( ply ) );
			else net.Receive( name, ( int len ) => queue.receive( null ) );

			return queue;
		}

		void net_Send( Entity? ply )
		{
			if ( server ) net.Send( ply ); else net.SendToServer();
		}

		/// <summary>add = SERVER and function(self, item, ply) ... or function(self, item)</summary>
		public void add( Action item ) => add( item, null );

		public void add( Action item, Entity? ply )
		{
			if ( server )
			{
				if ( ply == null )
				{
					foreach ( var p in player.Iterator() ) plyqueues( p ).add( item );
				}
				else
				{
					plyqueues( ply ).add( item );
				}
			}
			else
			{
				plyqueues( null ).add( item );
			}
			notifyFlush();
		}

		public void cleanup( Entity ply )
		{
			plyqueues_.Remove( ply );
		}

		public void notifyFlush()
		{
			if ( flushing ) return;
			flushing = true;
			timer.Simple( 0, () => flush() );
		}

		public void flush()
		{
			foreach ( var kv in plyqueues_.ToArray() ) flushQueue( kv.Key == NullKey ? null : (Entity)kv.Key, kv.Value );
			flushing = false;
		}

		public void flushQueue( Entity? ply, PlyQueue queue )
		{
			if ( queue.items.Count == 0 ) return;
			var t = CurTime();
			if ( queue.__flushing && t < queue.__ack_timeout ) return;
			queue.__flushing = true;
			queue.__ack_timeout = t + ack_timeout;

			net.Start( name );
			var written = 0;
			while ( written < queue.items.Count && written < max_items_per_flush && (net.BytesWritten() ?? 0) < 32768 )
			{
				net.WriteUInt( 1, 1 );
				written = written + 1;
				queue.items[written - 1]();
			}
			net.WriteUInt( 0, 1 );
			// Lua: net.Send(ply) then table.move(queue, written+1, ...). The shim net is synchronous (the Ack of a routed client comes back
			// before net.Send returns), so the sent items leave the queue first; net.Send is asynchronous in the original.
			queue.items.RemoveRange( 0, written );
			net_Send( ply );
		}

		public void receive( Entity? ply )
		{
			if ( net.ReadUInt( 1 ) == 0 ) // An empty message indicates a receive Ack
			{
				var plyqueue = plyqueues( ply );
				plyqueue.__flushing = false;
				flushQueue( ply, plyqueue );
			}
			else
			{
				if ( receivecb != null )
				{
					for ( var i = 1; i <= max_items_per_flush; i++ )
					{
						if ( net.BytesLeft() <= 0 ) break;
						receivecb();
						if ( net.ReadUInt( 1 ) == 0 ) break;
					}
				}
				net.Start( name ); net.WriteUInt( 0, 1 ); net_Send( ply ); // Send an empty message to Ack
			}
		}
	}

	/// <summary>Generate a random version 4 UUID and return it as a string.</summary>
	public static string GenerateUUID()
	{
		// It would be easier to generate this by word rather than by byte, but
		// MSVC's RAND_MAX = 0x7FFF, which means math.random(0, 0xFFFF) won't
		// return all possible values.
		var bytes = new double[17]; // 1 based
		for ( var i = 1; i <= 16; i++ ) bytes[i] = math.random( 0, 0xFF );
		bytes[7] = bit.bor( 0x40, bit.band( bytes[7], 0x0F ) );
		bytes[9] = bit.bor( 0x80, bit.band( bytes[7], 0x3F ) );
		var f = new object[16];
		for ( var i = 0; i < 16; i++ ) f[i] = (int)bytes[i + 1];
		return string.Format( "{0:x2}{1:x2}{2:x2}{3:x2}-{4:x2}{5:x2}-{6:x2}{7:x2}-{8:x2}{9:x2}-{10:x2}{11:x2}{12:x2}{13:x2}{14:x2}{15:x2}", f );
	}

	const string PERSISTENT_UUID_KEY = "WireLib.GetServerUUID";

	/// <summary>Return a persistent UUID associated with the server.</summary>
	public static string GetServerUUID()
	{
		var uuid = cookie.GetString( PERSISTENT_UUID_KEY );
		if ( uuid == null )
		{
			uuid = GenerateUUID();
			cookie.Set( PERSISTENT_UUID_KEY, uuid );
		}
		return uuid;
	}

	/*
	wire_netmsg system
		A basic framework for entities that should send newly connecting players data

		Server requirements: ENT:Retransmit(ply) -- Should send all data to one player
		Client requirements:
			WireLib.netRegister(self) in ENT:Initialize()
			ENT:Receive()

		To send:
		function ENT:Retransmit(ply)
			WireLib.netStart(self) -- This automatically net.WriteEntity(self)'s
				net.Write*...
			WireLib.netEnd(ply) -- you can pass a Player or a table of players to only send to some clients, otherwise it broadcasts
		end

		To receive:
		function ENT:Receive()
			net.Read*...
		end

		To unregister: WireLib.netUnRegister(self) -- Happens automatically on entity removal
	*/

	public static void netStart( Entity self )
	{
		net.Start( "wire_netmsg_registered" );
		net.WriteEntity( self );
	}

	public static void netEnd( Entity? ply = null )
	{
		if ( ply != null ) net.Send( ply ); else net.Broadcast();
	}

	public static void SetConvar( Entity ply, string convar, object? value )
	{
		net.Start( "wire_set_convar" );
		net.WriteString( convar );
		net.WriteString( Lua.ToStr( value ) );
		net.Send( ply );
	}

	/*
	wire_ports: client-side input/output names/types/descs
		umsg format:
		any number of the following:
			Char start
				start==0: break
				start==-1: delete inputs
				start==-2: delete outputs
				start==-3: set eid
				start==-4: connection state
				start > 0:
					Char amount
					abs(amount)*3 strings describing name, type, desc
	*/

	// Checks if the entity has wire ports.
	// Works for every entity that has wire in-/output.
	// Very important and useful for checks!
	// local EntityMeta = FindMetaTable("Entity"); local entGetTable = EntityMeta.GetTable: ent["Key"] is the field of the entity table
	public static bool HasPorts( Entity ent )
	{
		if ( Lua.Truthy( ent["IsWire"] ) ) return true;
		if ( ent["Base"] as string == "base_wire_entity" ) return true;

		// Checks if the entity is in the list, it checks if the entity has self.in-/outputs too.
		var (In, Out) = GetPorts( ent );
		if ( In != null && Lua.Truthy( ent["Inputs"] ) ) return true;
		if ( Out != null && Lua.Truthy( ent["Outputs"] ) ) return true;

		return false;
	}

	const int CMD_DELETE = 0, CMD_PORT = 1, CMD_LINK = 2;
	const int PORT_TYPE_INPUT = 0, PORT_TYPE_OUTPUT = 1;

	/// <summary>WireLib.Debugger (wire/server/debuggerlib.lua): nil until that file is loaded.</summary>
	public static Dictionary<string, object?>? Debugger
	{
		get => GmodWorld.Current.WireLibDebugger;
		set => GmodWorld.Current.WireLibDebugger = value;
	}

	public static (List<object?[]>? Inputs, List<object?[]>? Outputs) GetPorts( Entity ent )
	{
		var eid = ent.EntIndex();
		Sh.ents_with_inputs.TryGetValue( eid, out var i );
		Sh.ents_with_outputs.TryGetValue( eid, out var o );
		return (i, o);
	}

	public static void RemoveOutPort( Entity ent, string name )
	{
		Sh.ents_with_outputs.TryGetValue( ent.EntIndex(), out var outputs );
		if ( outputs != null )
		{
			// for k, v in ipairs(outputs) do ... table.remove(outputs, k) ... end
			for ( var k = 1; k <= outputs.Count; k++ )
			{
				var v = outputs[k - 1];
				if ( (string?)v[0] == name )
				{
					outputs.RemoveAt( k - 1 );
				}
			}
		}
	}

	static void SendDeletePort( IQueueAdd queue, int eid, int porttype )
	{
		queue.add( () =>
		{
			net.WriteUInt( CMD_DELETE, 2 );
			net.WriteUInt( eid, MAX_EDICT_BITS );
			net.WriteUInt( porttype, 1 );
		} );
	}

	static void SendPortInfo( IQueueAdd queue, int eid, int porttype, Dictionary<string, object?> ports )
	{
		queue.add( () =>
		{
			net.WriteUInt( CMD_PORT, 2 );
			net.WriteUInt( eid, MAX_EDICT_BITS );
			net.WriteUInt( porttype, 1 );

			net.WriteUInt( ports.Count, 8 );
			foreach ( var (Name, CurPortO) in pairs_sortvalues( ports, PortComparator ) )
			{
				var CurPort = (Dictionary<string, object?>)CurPortO!;
				net.WriteString( Name );
				net.WriteString( (string)CurPort["Type"]! );
				net.WriteString( (string?)CurPort.GetValueOrDefault( "Desc" ) ?? "" );
				if ( porttype == PORT_TYPE_INPUT )
				{
					net.WriteBool( Lua.Truthy( CurPort.GetValueOrDefault( "SrcId" ) ) );
				}
			}
		} );
	}

	static void SendLinkInfo( IQueueAdd queue, int eid, int num, bool state )
	{
		queue.add( () =>
		{
			net.WriteUInt( CMD_LINK, 2 );
			net.WriteUInt( eid, MAX_EDICT_BITS );
			net.WriteUInt( 1, 8 );
			net.WriteUInt( num, 8 );
			net.WriteBool( state );
		} );
	}

	/// <summary>To remove the inputs without to remove the entity. Very important for IsWire checks!</summary>
	public static void _RemoveWire( int eid, bool DontSend = false )
	{
		if ( Sh.ents_with_inputs.Remove( eid ) )
		{
			if ( !DontSend ) SendDeletePort( Sh.WirePortQueue, eid, PORT_TYPE_INPUT );
		}
		if ( Sh.ents_with_outputs.Remove( eid ) )
		{
			if ( !DontSend ) SendDeletePort( Sh.WirePortQueue, eid, PORT_TYPE_OUTPUT );
		}
	}

	public static void _SetInputs( Entity ent )
	{
		var eid = ent.EntIndex();
		var inputs = ent["Inputs"] as Dictionary<string, object?>;

		var ent_input_array = new List<object?[]>();
		Sh.ents_with_inputs[eid] = ent_input_array;

		if ( inputs != null )
		{
			foreach ( var (Name, CurPortO) in pairs_sortvalues( inputs, PortComparator ) )
			{
				var CurPort = (Dictionary<string, object?>)CurPortO!;
				ent_input_array.Add( new object?[] { Name, CurPort["Type"], CurPort.GetValueOrDefault( "Desc" ) ?? "", CurPort["Num"] } );
			}
			SendPortInfo( Sh.WirePortQueue, eid, PORT_TYPE_INPUT, inputs );
		}
		MirrorPorts( ent, inputs, false );
	}

	public static void _SetOutputs( Entity ent )
	{
		var eid = ent.EntIndex();
		var outputs = ent["Outputs"] as Dictionary<string, object?>;

		var ent_output_array = new List<object?[]>();
		Sh.ents_with_outputs[eid] = ent_output_array;

		if ( outputs != null )
		{
			foreach ( var (Name, CurPortO) in pairs_sortvalues( outputs, PortComparator ) )
			{
				var CurPort = (Dictionary<string, object?>)CurPortO!;
				ent_output_array.Add( new object?[] { Name, CurPort["Type"], CurPort.GetValueOrDefault( "Desc" ) ?? "", CurPort["Num"] } );
			}
			SendPortInfo( Sh.WirePortQueue, eid, PORT_TYPE_OUTPUT, outputs );
		}
		MirrorPorts( ent, outputs, true );
	}

	/// <summary>
	/// Engine layer, no Lua: the ports of a shim entity stand on the engine device of the entity, whose wire links are still the typed ones of
	/// WireLib.cs until the wire entities are migrated (docs/wiremod-parity.md staging note). The port specs ("Name [TYPE]", Num order) go to
	/// Entity.WireInputNames / WireOutputNames and the hosts adjust the device's ports (GmodWorld.OnWirePorts); adjust keeps the links of ports that stay.
	/// </summary>
	static void MirrorPorts( Entity ent, Dictionary<string, object?>? ports, bool outputs )
	{
		var names = new List<string>();
		if ( ports != null )
		{
			foreach ( var (Name, CurPortO) in pairs_sortvalues( ports, PortComparator ) )
			{
				var CurPort = (Dictionary<string, object?>)CurPortO!;
				var tp = (string?)CurPort["Type"];
				names.Add( tp == null || tp == "NORMAL" ? Name : Name + " [" + tp + "]" );
			}
		}
		if ( outputs ) ent.WireOutputNames = names; else ent.WireInputNames = names;
		ent.World?.RaiseWirePorts( ent, outputs, true );
	}

	public static void _SetLink( Dictionary<string, object?> input )
	{
		SendLinkInfo( Sh.WirePortQueue, ((Entity)input["Entity"]!).EntIndex(), Convert.ToInt32( input["Num"] ), Lua.Truthy( input.GetValueOrDefault( "SrcId" ) ) );
	}

	/// <summary>WireLib.Notify of cl_wirelib.lua (the client state's field; the server's is WireLib.Notify in wirelib.lua).</summary>
	public static Action<object?, string, int?, bool?, WireColor?>? ClientNotify;

	/// <summary>The functions of the client side of wireshared.lua that the server side defines differently (the Lua states are two here).</summary>
	public static partial class Client
	{
		static Dictionary<int, List<object?[]>> ents_with_inputs => Sh.cl_ents_with_inputs;
		static Dictionary<int, List<object?[]>> ents_with_outputs => Sh.cl_ents_with_outputs;

		static readonly Dictionary<int, string> sounds = new()
		{
			[NOTIFYSOUND_DRIP1] = "ambient/water/drip1.wav",
			[NOTIFYSOUND_DRIP2] = "ambient/water/drip2.wav",
			[NOTIFYSOUND_DRIP3] = "ambient/water/drip3.wav",
			[NOTIFYSOUND_DRIP4] = "ambient/water/drip4.wav",
			[NOTIFYSOUND_DRIP5] = "ambient/water/drip4.wav", // Non-existent sound, left for compatibility
			[NOTIFYSOUND_ERROR1] = "buttons/button10.wav",
			[NOTIFYSOUND_CONFIRM1] = "buttons/button3.wav",
			[NOTIFYSOUND_CONFIRM2] = "buttons/button14.wav",
			[NOTIFYSOUND_CONFIRM3] = "buttons/button15.wav",
			[NOTIFYSOUND_CONFIRM4] = "buttons/button17.wav",
		};

		/// <summary>function WireLib.AddNotify(ply, Message, Type, Duration, Sound) (client): ply may be left out (a string first argument).</summary>
		public static void AddNotify( object? ply, object? Message, object? Type = null, object? Duration = null, object? Sound = null )
		{
			if ( isstring( ply ) )
			{
				(Message, Type, Duration, Sound) = (ply, Message, Type, Duration);
			}
			else if ( !ReferenceEquals( ply, LocalPlayer() ) )
			{
				return;
			}

			GAMEMODE.AddNotify( (string)Message!, Convert.ToInt32( Type ), Convert.ToDouble( Duration ) );
			if ( Sound != null && sounds.TryGetValue( Convert.ToInt32( Sound ), out var snd ) ) surface.PlaySound( snd );
		}

		/// <summary>The client's WireLib.GetServerUUID: SERVER_UUID.</summary>
		public static string? GetServerUUID() => Sh.SERVER_UUID;

		public static bool HasPorts( Entity ent )
		{
			if ( Lua.Truthy( ent["IsWire"] ) ) return true;
			if ( ent["Base"] as string == "base_wire_entity" ) return true;

			// Checks if the entity is in the list, it checks if the entity has self.in-/outputs too.
			var (In, Out) = GetPorts( ent );
			if ( In != null ) return true;
			if ( Out != null ) return true;

			return false;
		}

		public static (List<object?[]>? Inputs, List<object?[]>? Outputs) GetPorts( Entity ent )
		{
			var eid = ent.EntIndex();
			ents_with_inputs.TryGetValue( eid, out var i );
			ents_with_outputs.TryGetValue( eid, out var o );
			return (i, o);
		}

		/// <summary>To remove the inputs without to remove the entity.</summary>
		public static void _RemoveWire( int eid )
		{
			ents_with_inputs.Remove( eid );
			ents_with_outputs.Remove( eid );
		}

		/// <summary>function WirePortQueue.receivecb()</summary>
		internal static void receivecb()
		{
			var cmd = net.ReadUInt( 2 );
			var eid = net.ReadUInt( MAX_EDICT_BITS );
			if ( cmd == CMD_DELETE )
			{
				if ( net.ReadUInt( 1 ) == PORT_TYPE_INPUT )
				{
					// print("Delete",eid,"input")
					ents_with_inputs.Remove( eid );
				}
				else
				{
					// print("Delete",eid,"output")
					ents_with_outputs.Remove( eid );
				}
			}
			else if ( cmd == CMD_PORT )
			{
				if ( net.ReadUInt( 1 ) == PORT_TYPE_INPUT )
				{
					var entry = new List<object?[]>();
					for ( int i = 1, n = net.ReadUInt( 8 ); i <= n; i++ )
					{
						entry.Add( new object?[] { net.ReadString(), net.ReadString(), net.ReadString(), net.ReadBool() } );
						// print("Port",eid,entry[i][1],entry[i][2],entry[i][3],entry[i][4])
					}
					ents_with_inputs[eid] = entry;
				}
				else
				{
					var entry = new List<object?[]>();
					for ( int i = 1, n = net.ReadUInt( 8 ); i <= n; i++ )
					{
						entry.Add( new object?[] { net.ReadString(), net.ReadString(), net.ReadString() } );
						// print("Port",eid,entry[i][1],entry[i][2],entry[i][3])
					}
					ents_with_outputs[eid] = entry;
				}
			}
			else if ( cmd == CMD_LINK )
			{
				for ( int i = 1, n = net.ReadUInt( 8 ); i <= n; i++ )
				{
					int num = net.ReadUInt( 8 );
					bool state = net.ReadBool();
					// print("Link",eid,num, state)
					ents_with_inputs.TryGetValue( eid, out var entry );
					if ( entry != null && num >= 1 && num <= entry.Count )
					{
						entry[num - 1][3] = state;
					}
				}
			}
		}

		/// <summary>function WireLib.netRegister(self)</summary>
		public static void netRegister( Entity self )
		{
			net.Start( "wire_netmsg_register" ); net.WriteEntity( self ); net.SendToServer();
		}
	}

	/// <summary>The file level of wireshared.lua that both states run (the SERVER branches included; the CLIENT branches are LoadSharedClient).</summary>
	public static void LoadShared()
	{
		var st = Sh;

		util.AddNetworkString( "wire_addnotify" );

		util.AddNetworkString( "wire_clienterror" );

		st.WirePortQueue = NetQueue.Call( "wire_ports", null, true );

		util.AddNetworkString( PERSISTENT_UUID_KEY );

		hook.Add( "PlayerInitialSpawn", PERSISTENT_UUID_KEY, args =>
		{
			var player = (Entity)args[0]!;
			net.Start( PERSISTENT_UUID_KEY );
			net.WriteString( GetServerUUID() );
			net.Send( player );
			return null;
		} );

		util.AddNetworkString( "wire_netmsg_register" );
		util.AddNetworkString( "wire_netmsg_registered" );

		net.Receive( "wire_netmsg_register", ( int netlen, Entity? ply ) =>
		{
			var self = net.ReadEntity();
			if ( IsValid( self ) && self!.Has( "Retransmit" ) ) self.Call( "Retransmit", ply );
		} );

		util.AddNetworkString( "wire_set_convar" );

		timer.Create( "Debugger.PoolTypeStrings", 1, 1, () =>
		{
			var formatPort = Debugger?.GetValueOrDefault( "formatPort" ) as IDictionary;
			if ( formatPort != null )
			{
				foreach ( var typename in formatPort.Keys ) util.AddNetworkString( (string)typename ); // Reduce bandwidth
			}
		} );

		hook.Add( "PlayerInitialSpawn", "wire_ports", args =>
		{
			var ply = (Entity)args[0]!;
			var queue = st.WirePortQueue.plyqueues( ply );
			foreach ( var eid in st.ents_with_inputs.Keys.ToArray() )
			{
				var ports = GmodGlobals.Entity( eid )!["Inputs"] as Dictionary<string, object?>;
				if ( ports == null ) continue;
				SendPortInfo( queue, eid, PORT_TYPE_INPUT, ports );
			}
			foreach ( var eid in st.ents_with_outputs.Keys.ToArray() )
			{
				var ports = GmodGlobals.Entity( eid )!["Outputs"] as Dictionary<string, object?>;
				if ( ports == null ) continue;
				SendPortInfo( queue, eid, PORT_TYPE_OUTPUT, ports );
			}
			st.WirePortQueue.flushQueue( ply, queue );
			return null;
		} );

		hook.Add( "EntityRemoved", "wire_ports", args =>
		{
			var ent = (Entity)args[0]!;
			if ( ent.IsPlayer() )
			{
				st.WirePortQueue.cleanup( ent );
			}
			else
			{
				Remove( ent );
			}
			return null;
		} );

		// WireForceLimit
		hook.Add( "InitPostEntity", "WireForceLimit", args =>
		{
			timer.Simple( 0, () =>
			{
				st.max_force = 100000 * physenv.GetPerformanceSettings().MaxVelocity;
				st.min_force = -st.max_force;
			} );
			return null;
		} );

		// SyncBinds (SERVER)
		util.AddNetworkString( SyncBindsMessage );
		net.Receive( SyncBindsMessage, ( int _, Entity? player ) =>
		{
			var synced = new Dictionary<int, string?>();
			player!["SyncedBindings"] = synced;
			var count = net.ReadUInt( 8 );
			for ( var _i = 1; _i <= count; _i++ )
			{
				var button = net.ReadUInt( 16 );
				var bindingIndex = net.ReadUInt( 5 );
				if ( button > BUTTON_CODE_NONE && button <= BUTTON_CODE_LAST )
				{
					var binding = bindingIndex >= 1 && bindingIndex <= interestingBinds.Length ? interestingBinds[bindingIndex - 1] : null;
					if ( binding == null ) synced.Remove( button ); else synced[button] = binding;
				}
			}
		} );

		hook.Add( "PlayerButtonDown", SyncBindsMessage, args =>
		{
			var ply = (Entity)args[0]!;
			var button = Convert.ToInt32( args[1] );
			if ( ply["SyncedBindings"] is not Dictionary<int, string?> syncedBinds ) return null;

			syncedBinds.TryGetValue( button, out var binding );
			hook.Run( "PlayerBindDown", ply, binding, button );
			return null;
		} );

		hook.Add( "PlayerButtonUp", SyncBindsMessage, args =>
		{
			var ply = (Entity)args[0]!;
			var button = Convert.ToInt32( args[1] );
			if ( ply["SyncedBindings"] is not Dictionary<int, string?> syncedBinds ) return null;

			syncedBinds.TryGetValue( button, out var binding );
			hook.Run( "PlayerBindUp", ply, binding, button );
			return null;
		} );

		// Generic clean-up system for tables with players as keys
		// WireLib.PlayerTables = setmetatable({}, {__mode = "kv"}): per world, GmodWorld.WireLibPlayerTables

		hook.Add( "PlayerDisconnected", "WireLib_PlayerDisconnect", args =>
		{
			var ply = (Entity?)args[0];
			foreach ( var tbl in GmodWorld.Current.WireLibPlayerTables.ToArray() )
			{
				if ( ply != null ) tbl.Remove( ply );
			}
			return null;
		} );
	}

	/// <summary>The file level of wireshared.lua that only the client state runs (the CLIENT branches).</summary>
	public static void LoadSharedClient()
	{
		var st = Sh;

		net.Receive( "wire_addnotify", ( int netlen ) =>
		{
			var Message = net.ReadString();
			var Type = net.ReadUInt( 3 );
			var Duration = net.ReadFloat();
			var Sound = net.ReadUInt( 4 );

			Client.AddNotify( LocalPlayer(), Message, Type, Duration, Sound );
		} );

		net.Receive( "wire_clienterror", ( int netlen ) =>
		{
			var message = net.ReadString();
			print( "sv: " + message );
			var lines = gmstring.Explode( "\n", message, false );
			for ( var i = 1; i <= lines.Count; i++ )
			{
				var line = (string)lines[i - 1]!;
				if ( i == 1 )
				{
					Client.AddNotify( line, NOTIFY_ERROR, 7, NOTIFYSOUND_ERROR1 );
				}
				else
				{
					Client.AddNotify( line, NOTIFY_ERROR, 7 );
				}
			}
		} );

		st.ClWirePortQueue = NetQueue.Call( "wire_ports", Client.receivecb, false );

		net.Receive( PERSISTENT_UUID_KEY, ( int _ ) => { st.SERVER_UUID = net.ReadString(); } );

		net.Receive( "wire_netmsg_registered", ( int netlen ) =>
		{
			var self = net.ReadEntity();
			if ( IsValid( self ) && self!.Has( "Receive" ) ) self.Call( "Receive" );
		} );

		net.Receive( "wire_set_convar", ( int _ ) =>
		{
			RunConsoleCommand( net.ReadString(), net.ReadString() );
		} );

		hook.Add( "InitPostEntity", SyncBindsMessage, args =>
		{
			var data = new List<(int Button, int BindingIndex)>();
			for ( var button = BUTTON_CODE_NONE; button <= BUTTON_CODE_LAST; button++ )
			{
				var binding = input.LookupKeyBinding( button );
				if ( binding != null )
				{
					if ( Lua.Sub( binding, 1, 1 ) == "+" ) binding = Lua.Sub( binding, 2 );
					if ( interestingBindsLookup.TryGetValue( binding, out var bindingIndex ) )
					{
						data.Add( (button, bindingIndex) );
					}
				}
			}

			// update net integer precisions if interestingBinds exceeds 32
			if ( BUTTON_CODE_COUNT >= 65536 ) ErrorNoHalt( "ERROR! BUTTON_CODE_COUNT exceeds 65536!" );
			if ( interestingBinds.Length >= 32 ) ErrorNoHalt( "ERROR! Interesting binds exceeds 32!" );

			net.Start( SyncBindsMessage );
			net.WriteUInt( data.Count, 8 );
			foreach ( var datum in data )
			{
				net.WriteUInt( datum.Button, 16 );
				net.WriteUInt( datum.BindingIndex, 5 );
			}
			net.SendToServer();
			return null;
		} );
	}

	/// <summary>
	/// Returns the "distance" between two strings
	/// ie the amount of character swaps you have to do to get the first string to equal the second
	/// Example:
	///	levenshtein( "test", "toast" ) returns 2, because two steps: 'e' swapped to 'o', and 'a' is added
	///
	/// Very useful for searching algorithms
	/// Used by custom spawn menu search and gate tool search, for example
	/// Credits go to: http://lua-users.org/lists/lua-l/2009-07/msg00461.html
	/// </summary>
	public static double levenshtein( string s, string t )
	{
		// d is a table with the keys 0 ... : a dictionary, #d is the border of its array part
		var d = new Dictionary<int, double>();
		int sn = s.Length, tn = t.Length;
		for ( var i = 0; i <= sn; i++ ) d[i * tn] = i;
		for ( var j = 0; j <= tn; j++ ) d[j] = j;
		for ( var i = 1; i <= sn; i++ )
		{
			var si = Lua.Byte( s, i );
			for ( var j = 1; j <= tn; j++ )
			{
				d[i * tn + j] = math.min( d[(i - 1) * tn + j] + 1, d[i * tn + j - 1] + 1, d[(i - 1) * tn + j - 1] + (si == Lua.Byte( t, j ) ? 0 : 1) );
			}
		}
		var n = 0; // #d
		while ( d.ContainsKey( n + 1 ) ) n++;
		return d[n];
	}

	/// <summary>
	/// nicenumber
	/// by Divran
	///
	/// Adds several functions to format numbers into millions, billions, etc
	/// Adds a function to format a number (assumed seconds) into a duration (weeks, days, hours, minutes, seconds, etc)
	///
	/// This is used, for example, by the wire screen.
	/// </summary>
	public static class nicenumber
	{
		/// <summary>An entry of the table numbers (or `one`): name, short, symbol, prefix, zeroes.</summary>
		public sealed record Number( string name, string @short, string symbol, string prefix, double zeroes );

		/// <summary>setmetatable({value = nn},{__index = numbers[i]}): the value and the entry it inherits from.</summary>
		public sealed record Info( double value, Number number )
		{
			public string name => number.name;
			public string @short => number.@short;
			public string symbol => number.symbol;
			public string prefix => number.prefix;
			public double zeroes => number.zeroes;
		}

		static readonly Number[] numbers =
		{
			new( "septillion", "sep", "Y", "yotta", Math.Pow( 10, 24 ) ),
			new( "sextillion", "sex", "Z", "zetta", Math.Pow( 10, 21 ) ),
			new( "quintillion", "quint", "E", "exa", Math.Pow( 10, 18 ) ),
			new( "quadrillion", "quad", "P", "peta", Math.Pow( 10, 15 ) ),
			new( "trillion", "T", "T", "tera", Math.Pow( 10, 12 ) ),
			new( "billion", "B", "B", "giga", Math.Pow( 10, 9 ) ),
			new( "million", "M", "M", "mega", Math.Pow( 10, 6 ) ),
			new( "thousand", "K", "K", "kilo", Math.Pow( 10, 3 ) ),
		};

		static readonly Number one = new( "ones", "", "", "", 1 );

		// returns a table of tables that inherit from the above info
		public static List<Info> info( double? n_, int? steps_ = null )
		{
			if ( n_ == null || n_ < 0 ) return new List<Info>();
			var n = n_.Value;
			if ( n > Math.Pow( 10, 300 ) ) n = Math.Pow( 10, 300 );

			var t = new List<Info>();

			var steps = steps_ ?? numbers.Length;

			var displayones = true;
			var cursteps = 0;

			for ( var i = 1; i <= numbers.Length; i++ )
			{
				var zeroes = numbers[i - 1].zeroes;

				var nn = math.floor( n / zeroes );
				if ( nn > 0 )
				{
					cursteps = cursteps + 1;
					if ( cursteps > steps ) break;

					t.Add( new Info( nn, numbers[i - 1] ) );

					n = Lua.Mod( n, numbers[i - 1].zeroes );

					displayones = false;
				}
			}

			if ( n >= 0 && displayones )
			{
				t.Add( new Info( n, one ) );
			}

			return t;
		}

		// returns string
		// example 12B 34M
		public static string format( double? n, int? steps_ = null )
		{
			var t = info( n, steps_ );

			var steps = steps_ ?? numbers.Length;

			var str = "";
			for ( var i = 1; i <= t.Count; i++ )
			{
				if ( i > steps ) break;
				str = str + Lua.Num( t[i - 1].value ) + t[i - 1].symbol + " ";
			}

			return Lua.Sub( str, 1, -2 ); // remove trailing space
		}

		// returns string with decimals
		// example 12.34B
		public static string formatDecimal( double n, double? decimals_ = null )
		{
			var t = info( n, 1 );

			var decimals = decimals_ ?? 2;

			var largest = t.Count > 0 ? t[0] : null;
			if ( largest != null )
			{
				n = n / largest.zeroes;
				return Lua.Num( math.Round( n, decimals ) ) + largest.symbol;
			}
			else
			{
				return "0";
			}
		}

		//-----------------------
		// nicetime
		//-----------------------
		static readonly (string, double)[] times =
		{
			( "y", 31556926 ), // years
			( "mon", 2629743.83 ), // months
			( "w", 604800 ), // weeks
			( "d", 86400 ), // days
			( "h", 3600 ), // hours
			( "m", 60 ), // minutes
			( "s", 1 ), // seconds
		};

		public static string nicetime( double n )
		{
			n = math.abs( n );
			if ( n == 0 ) return "0s";

			var prev_name = "";
			double prev_val = 0;
			for ( var i = 1; i <= times.Length; i++ )
			{
				var name = times[i - 1].Item1;
				var num = times[i - 1].Item2;

				var temp = math.floor( n / num );
				if ( temp > 0 || prev_name != "" )
				{
					if ( prev_name != "" )
					{
						return Lua.Num( prev_val ) + prev_name + " " + Lua.Num( temp ) + name;
					}
					else
					{
						prev_name = name;
						prev_val = temp;
						n = Lua.Mod( n, num );
					}
				}
			}

			if ( prev_name != "" )
			{
				return Lua.Num( prev_val ) + prev_name;
			}
			else
			{
				return "0s";
			}
		}
	}

	public static bool isnan( double n )
	{
		return n != n;
	}

	// This function clamps the position before moving the entity
	const double minx = -16384, miny = -16384, minz = -16384;
	const double maxx = 16384, maxy = 16384, maxz = 16384;
	public static Vec3 clampPos( Vec3 pos )
	{
		double x = pos.X, y = pos.Y, z = pos.Z;

		return new Vec3( math.Clamp( x, minx, maxx ), math.Clamp( y, miny, maxy ), math.Clamp( z, minz, maxz ) );
	}

	public static void setPos( Entity ent, Vec3 pos )
	{
		if ( isnan( pos.X ) || isnan( pos.Y ) || isnan( pos.Z ) ) return;
		ent.SetPos( clampPos( pos ) );
	}

	public static void setLocalPos( Entity ent, Vec3 pos )
	{
		if ( isnan( pos.X ) || isnan( pos.Y ) || isnan( pos.Z ) ) return;
		ent.SetLocalPos( clampPos( pos ) );
	}

	public static void setAng( Entity ent, Ang ang )
	{
		if ( isnan( ang.P ) || isnan( ang.Y ) || isnan( ang.R ) ) return;
		ent.SetAngles( ang );
	}

	public static void setLocalAng( Entity ent, Ang ang )
	{
		if ( isnan( ang.P ) || isnan( ang.Y ) || isnan( ang.R ) ) return;
		ent.SetLocalAngles( ang );
	}

	static readonly Dictionary<string, string> escapeChars = new()
	{
		["n"] = "\n", ["r"] = "\r", ["t"] = "\t", ["\\"] = "\\", ["'"] = "'", ["\""] = "\"", ["a"] = "\a",
		["b"] = "\b", ["f"] = "\f", ["v"] = "\v",
	};

	/// <summary>Replaces escape sequences with the appropriate character. Uses Lua escape sequences. Invalid sequences are skipped.</summary>
	public static string ParseEscapes( string str )
	{
		str = LuaPattern.Gsub( str, "\\(.?)([^\\]?[^\\]?[^\\]?[^\\]?[^\\]?[^\\]?[^\\]?}?)", caps =>
		{
			var i = (string)caps[0];
			var arg = (string)caps[1];
			if ( escapeChars.TryGetValue( i, out var esc ) )
			{
				return esc + arg;
			}
			else if ( i == "x" )
			{
				var m = LuaPattern.Match( arg, "^(%x%x)" );
				if ( m == null ) return false;
				var num = (string)m[0];
				return Lua.Char( Convert.ToInt32( num, 16 ) ) + Lua.Sub( arg, num.Length + 1 );
			}
			else if ( string.CompareOrdinal( i, "0" ) >= 0 && string.CompareOrdinal( i, "9" ) <= 0 )
			{
				var m = LuaPattern.Match( arg, "^(%d?%d?)" );
				if ( m == null ) return false;
				var num = (string)m[0];
				var tonum = double.Parse( i + num, System.Globalization.CultureInfo.InvariantCulture );
				if ( tonum < 256 ) return Lua.Char( tonum ) + Lua.Sub( arg, num.Length + 1 );
				return false;
			}
			else if ( i == "u" )
			{
				var m = LuaPattern.Match( arg, "^{(%x%x?%x?%x?%x?%x?)}" );
				if ( m == null ) return false;
				var num = (string)m[0];
				var tonum = Convert.ToInt32( num, 16 );
				if ( tonum <= 0x10ffff ) return utf8.@char( tonum ) + Lua.Sub( arg, num.Length + 3 );
				return false;
			}
			else
			{
				return false;
			}
		} ).Result;
		return str;
	}

	// Used by any applyForce function available to the user
	// Ensures that the force is within the range of a float, to prevent
	// physics engine crashes
	// 2*maxmass*maxvelocity should be enough impulse to do whatever you want.
	// Timer resolves issue with table not existing until next tick on Linux
	// (max_force, min_force and the InitPostEntity hook "WireForceLimit" are in WireSharedState / LoadShared)

	// Nan never equals itself, so if the value doesn't equal itself replace it with 0.
	public static Vec3 clampForce( Vec3 v )
	{
		double x = v.X, y = v.Y, z = v.Z;
		var st = Sh;
		// math.Clamp(x, nil, nil) raises an error until the timer of WireForceLimit ran
		if ( st.min_force == null || st.max_force == null ) error( "bad argument #2 to 'Clamp' (number expected, got nil)" );
		double min_force = st.min_force!.Value, max_force = st.max_force!.Value;

		return new Vec3(
			math.Clamp( x, min_force, max_force ),
			math.Clamp( y, min_force, max_force ),
			math.Clamp( z, min_force, max_force )
		);
	}

	/*----------------------------------------------
		GetClosestRealVehicle
		This function checks if the provided entity is a "real" vehicle
		If it is, it does nothing and returns the same entity back.
		If it isn't, it scans the contraption of said vehicle, and
		finds the closest one to the specified location
		and returns it
	------------------------------------------------*/

	// this helper function attempts to determine if the vehicle is actually a real vehicle
	// and not a "fake" vehicle created by an 'scars'-like addon
	static readonly HashSet<string> valid_vehicles = new()
	{
		"prop_vehicle",
		"prop_vehicle_airboat",
		"prop_vehicle_apc",
		"prop_vehicle_cannon",
		"prop_vehicle_choreo_generic",
		"prop_vehicle_crane",
		"prop_vehicle_driveable",
		"prop_vehicle_jeep",
		"prop_vehicle_prisoner_pod",
	};
	static bool IsRealVehicle( Entity pod )
	{
		return valid_vehicles.Contains( pod.GetClass() );
	}

	// Helper function for GetClosestRealVehicle
	// we don't use constraint.GetAllConstrainedEntities here because it's far worse for performance
	static void getContraption( Entity ent, HashSet<Entity> already_checked, Action<Entity> callback )
	{
		var constraints = ent["Constraints"];
		foreach ( var con_ in constraints is IDictionary d ? d.Values.Cast<object?>().ToArray() : constraints is IList l ? l.Cast<object?>().ToArray() : Array.Empty<object?>() )
		{
			if ( con_ is Entity con && IsValid( con ) )
			{
				for ( var i = 1; i <= 6; i++ )
				{
					var e = con["Ent" + i] as Entity;
					if ( e != null && !already_checked.Contains( e ) )
					{
						already_checked.Add( e );
						callback( e );
						getContraption( e, already_checked, callback );
					}
				}
			}
		}
	}

	// GetClosestRealVehicle
	// Args:
	//  vehicle; the vehicle that the user would like to link a controller to
	//  position; the position to find the closest vehicle to. If unspecified, uses the vehicle's position
	//  notify_this_player; notifies this player if a different vehicle was selected. If unspecified, notifies no one.
	public static Entity? GetClosestRealVehicle( Entity? vehicle, Vec3? position = null, Entity? notify_this_player = null )
	{
		if ( !IsValid( vehicle ) ) return vehicle;
		position ??= vehicle!.GetPos();

		// If this is a valid entity, but not a real vehicle, then let's get started
		if ( IsValid( vehicle ) && !IsRealVehicle( vehicle! ) )
		{
			var distance = math.huge;

			getContraption( vehicle!, new HashSet<Entity> { vehicle! },
				ent =>
				{
					if ( IsRealVehicle( ent ) )
					{
						var dist = SourceMath.DistToSqr( position.Value, ent.GetPos() );
						if ( dist < distance )
						{
							distance = dist;
							vehicle = ent;
						}
					}
				}
			);

			// if vehicle is now a real vehicle, and we wanted to notify a player, do so now
			if ( IsRealVehicle( vehicle! ) && IsValid( notify_this_player ) && notify_this_player!.IsPlayer() )
			{
				AddNotify( notify_this_player,
					"That wasn't a vehicle!\n" +
					"The contraption has been scanned and this entity has instead been linked to the closest vehicle in this contraption.\n" +
					"Hover your cursor over the controller to view the yellow line, which indicates the selected vehicle.",
					NOTIFY_GENERIC, 14, NOTIFYSOUND_DRIP1 );
			}
		}

		// If the selected vehicle is still not a real vehicle even after all of the above, notify the user of this
		if ( !IsRealVehicle( vehicle! ) && IsValid( notify_this_player ) && notify_this_player!.IsPlayer() )
		{
			AddNotify( notify_this_player,
				"The entity you linked to is not a 'real' vehicle, " +
				"and we were unable to find any 'real' vehicles attached to it. This controller might not work.",
				NOTIFY_GENERIC, 14, NOTIFYSOUND_DRIP1 );
		}

		return vehicle;
	}

	// Garry's Mod lets serverside Lua check whether the key associated with a particular bind is
	// pressed or not via the KeyPress and KeyRelease hooks, and the KeyDown function. However, this
	// is only available for a small number of binds (mostly ones related to movement), which are
	// exposed via the IN_ enums. It's possible to check any key manually serverside (with the
	// player.keystate table), but that doesn't handle rebinding so isn't very friendly to users with
	// non-QWERTY keyboard layouts. This system lets us extend arbitrarily the set of binds that the
	// serverside knows about.
	const string SyncBindsMessage = "WireLib.SyncBinds";

	static readonly string[] interestingBinds =
	{
		"invprev",
		"invnext",
		"impulse 100",
		"attack",
		"jump",
		"noclip",
		"duck",
		"forward",
		"back",
		"use",
		"left",
		"right",
		"moveleft",
		"moveright",
		"attack2",
		"reload",
		"alt1",
		"alt2",
		"showscores",
		"speed",
		"walk",
		"zoom",
		"grenade1",
		"grenade2",
	};
	static readonly Dictionary<string, int> interestingBindsLookup = InterestingBindsLookup();
	static Dictionary<string, int> InterestingBindsLookup()
	{
		var l = new Dictionary<string, int>();
		for ( var k = 1; k <= interestingBinds.Length; k++ ) l[interestingBinds[k - 1]] = k;
		return l;
	}

	// WireLib.RegisterPlayerTable / GetComputeIfEntityTransformDirty are below, as in the Lua file.

	public static T RegisterPlayerTable<T>( T? tbl = null ) where T : class, IDictionary, new()
	{
		tbl ??= new T();
		GmodWorld.Current.WireLibPlayerTables.Add( tbl );
		return tbl;
	}

	public static ComputeIfEntityTransformDirty<T> GetComputeIfEntityTransformDirty<T>( Func<Entity, T> compute ) => new( compute );

	// Notify --

	// ---@alias WireLib.NotifySeverity
	// ---| 0 # None
	// ---| 1 # Info
	// ---| 2 # Warning
	// ---| 3 # Error

	static readonly WireColor[] severity2color =
	{
		color_white,
		color_white,
		new WireColor( 255, 88, 1 ),
		new WireColor( 255, 32, 0 ),
	};

	static readonly WireColor WIREMOD_COLOR = new( 1, 168, 255 );

	static readonly object[][] severity2title =
	{
		new object[] { "" },
		new object[] { WIREMOD_COLOR, "[Wiremod]: " },
		new object[] { WIREMOD_COLOR, "[Wiremod ", severity2color[2], "WARNING", WIREMOD_COLOR, "]: " },
		new object[] { WIREMOD_COLOR, "[Wiremod ", severity2color[3], "ERROR", WIREMOD_COLOR, "]: " },
	};

	/// <summary>Internal. Creates a table for MsgC/chat.AddText.</summary>
	public static object?[] NotifyBuilder( string msg, int severity, WireColor? color = null )
	{
		var ret = new List<object?>();
		foreach ( var v in severity2title[severity] )
		{
			ret.Add( v );
		}
		ret.Add( color ?? severity2color[severity] );
		ret.Add( msg );
		return ret.ToArray();
	}

	/// <summary>
	/// WireLib.Notify(ply, msg, severity, chatprint, color): the client file (cl_wirelib.lua) and the server file (wirelib.lua) each assign it
	/// (Sends a colored message to the player's chat).
	/// </summary>

	/// <summary>WireLib.__old_renderhalos (cl_wirelib.lua).</summary>
	public static Func<object?[], object?>? __old_renderhalos;

	// Worst case is about 200ms
	// regex_limits = {[0] = 50000000, 15000, 500, 150, 70, 40}: the element n of the array is limits[n]; #limits is Length - 1
	static readonly double[] regex_limits = { 50000000, 15000, 500, 150, 70, 40 };

	public static void CheckRegex( string data, string pattern, double[]? custom_limits = null )
	{
		var limits = custom_limits ?? regex_limits;
		string stripped;
		int nrepl, nrepl2;
		// strip escaped things
		(stripped, nrepl) = LuaPattern.Gsub( pattern, "%%.", "" );
		// strip bracketed things
		(stripped, nrepl2) = LuaPattern.Gsub( stripped, "%[.-%]", "" );
		// strip captures
		stripped = LuaPattern.Gsub( stripped, "[()]", "" ).Result;
		// Find extenders
		var n = 0; foreach ( var i in LuaPattern.Gmatch( stripped, "[%+%-%*]" ) ) n = n + 1;
		string msg;
		if ( n <= limits.Length - 1 )
		{
			if ( data.Length * (stripped.Length + nrepl - n + nrepl2) > limits[n] ) msg = n + " ext search length too long (" + Lua.Num( limits[n] ) + " max)"; else return;
		}
		else
		{
			msg = "too many extenders";
		}
		error( "Regex is too complex! " + msg );
	}

	static readonly Dictionary<int, string> typeIDToStringTable = TypeIDToStringTable();
	static Dictionary<int, string> TypeIDToStringTable()
	{
		// a table constructor assigns the keys in order: the later [TYPE_MATERIAL] ("matrix") replaces the first ("material")
		var t = new Dictionary<int, string>();
		t[TYPE_NONE] = "none";
		t[TYPE_NIL] = "nil";
		t[TYPE_BOOL] = "boolean";
		t[TYPE_LIGHTUSERDATA] = "lightuserdata";
		t[TYPE_NUMBER] = "number";
		t[TYPE_STRING] = "string";
		t[TYPE_TABLE] = "table";
		t[TYPE_FUNCTION] = "function";
		t[TYPE_USERDATA] = "userdata";
		t[TYPE_THREAD] = "thread";
		t[TYPE_ENTITY] = "entity";
		t[TYPE_VECTOR] = "vector";
		t[TYPE_ANGLE] = "angle";
		t[TYPE_PHYSOBJ] = "physobj";
		t[TYPE_SAVE] = "save";
		t[TYPE_RESTORE] = "restore";
		t[TYPE_DAMAGEINFO] = "damageinfo";
		t[TYPE_EFFECTDATA] = "effectdata";
		t[TYPE_MOVEDATA] = "movedata";
		t[TYPE_RECIPIENTFILTER] = "recipientfilter";
		t[TYPE_USERCMD] = "usercmd";
		t[TYPE_SCRIPTEDVEHICLE] = "scriptedvehicle";
		t[TYPE_MATERIAL] = "material";
		t[TYPE_PANEL] = "panel";
		t[TYPE_PARTICLE] = "particle";
		t[TYPE_PARTICLEEMITTER] = "particleemitter";
		t[TYPE_TEXTURE] = "texture";
		t[TYPE_USERMSG] = "usermsg";
		t[TYPE_CONVAR] = "convar";
		t[TYPE_IMESH] = "imesh";
		t[TYPE_MATERIAL] = "matrix";
		t[TYPE_SOUND] = "sound";
		t[TYPE_PIXELVISHANDLE] = "pixelvishandle";
		t[TYPE_DLIGHT] = "dlight";
		t[TYPE_VIDEO] = "video";
		t[TYPE_FILE] = "file";
		t[TYPE_LOCOMOTION] = "locomotion";
		t[TYPE_PATH] = "path";
		t[TYPE_NAVAREA] = "navarea";
		t[TYPE_SOUNDHANDLE] = "soundhandle";
		t[TYPE_NAVLADDER] = "navladder";
		t[TYPE_PARTICLESYSTEM] = "particlesystem";
		t[TYPE_PROJECTEDTEXTURE] = "projectedtexture";
		t[TYPE_PHYSCOLLIDE] = "physcollide";
		t[TYPE_SURFACEINFO] = "surfaceinfo";
		t[TYPE_COUNT] = "count";
		t[TYPE_COLOR] = "color";
		return t;
	}

	// Silly function to make printouts more userfriendly.
	public static string typeIDToString( int typeID )
	{
		return typeIDToStringTable.GetValueOrDefault( typeID ) ?? "unregistered type";
	}

	/// <summary>
	/// A wrapper for Lua tables for use in E2.
	/// When called as a function, will create a new `E2Table` instance. If `data` is specified, then automatically initializes the E2Table with that data.
	/// Otherwise, returns an empty E2Table.
	/// The `typeids` argument is optional. It will be used for typeids instead of type inferral. Useful for table-based types.
	/// n: A table containing only numeric keys; ntypes: typeids corresponding to numeric keys; s: only string keys; stypes: typeids of string keys;
	/// size: The size of the table. This is equivalent to `table.Count(self.n) + table.Count(self.s)`
	/// </summary>
	public sealed class E2Table
	{
		/// <summary>The numeric keys are the keys of the Lua table (doubles).</summary>
		public Dictionary<double, object?> n = new(), ntypes = new();
		public Dictionary<string, object?> s = new(), stypes = new();
		public double size;

		static readonly Dictionary<int, string> e2t_tp_lut = new()
		{
			[TYPE_NUMBER] = "n",
			[TYPE_STRING] = "s",
			[TYPE_ENTITY] = "e",
			[TYPE_VECTOR] = "v",
			[TYPE_ANGLE] = "a",
			[TYPE_PHYSOBJ] = "b",
		};

		/// <summary>Does a simple attempt at inferring the type of an object.</summary>
		static string? e2t_infer_tp( object? v )
		{
			var tp = TypeID( v );
			e2t_tp_lut.TryGetValue( tp, out var easy_tp );
			if ( easy_tp != null ) return easy_tp;
			if ( istable( v ) )
			{
				// local mt = getmetatable(v); if mt == E2Table then return "t" elseif E2Lib and mt == E2Lib.Function then return "f"
				if ( v is E2Table )
				{
					return "t";
				}
				// elseif E2Lib and mt == E2Lib.Function: e2lib.lua exports its closure metatable as E2Lib.Lambda and nothing in sources/ ever sets E2Lib.Function (grep), so in the original this compares mt with nil and is never true. Closures are not recognised here either; that is the original's behaviour, not a gap.
			}
			return null;
		}

		static (Dictionary<double, object?>? n, Dictionary<string, object?>? s) Dest( E2Table self, object key, bool types )
			=> isnumber( key ) ? (types ? self.ntypes : self.n, null) : (null, types ? self.stypes : self.s);

		static string KeyStr( object? key ) => key is double d ? Lua.Num( d ) : key is int i ? Lua.Num( i ) : key?.ToString() ?? "nil";

		/// <summary>Sets the key to the value and assigns it the typeid. Special types will require `typeid` to be set.</summary>
		/// <param name="key">The key. Must be a string or number.</param>
		/// <param name="value">The value to be stored.</param>
		/// <param name="typeid">The typeid of the value. Will be inferred if nil.</param>
		public void Set( object? key, object? value, string? typeid = null )
		{
			if ( typeid == null )
			{
				typeid = e2t_infer_tp( value );
				if ( typeid == null ) error( string.Format( "Unknown type for value [{0}] at key [{1}]", Lua.ToStr( value ), Lua.ToStr( key ) ) );
			}

			if ( Lua.Truthy( key ) )
			{
				if ( isnumber( key ) )
				{
					var k = Convert.ToDouble( key );
					if ( !ntypes.ContainsKey( k ) ) size = size + 1;
					n[k] = value;
					ntypes[k] = typeid;
				}
				else
				{
					var k = (string)key!;
					if ( !stypes.ContainsKey( k ) ) size = size + 1;
					s[k] = value;
					stypes[k] = typeid;
				}
			}
		}

		/// <summary>Returns the typeid and value of the key, if it exists.</summary>
		public (string? typeid, object? value) Get( object key )
		{
			if ( isnumber( key ) )
			{
				var k = Convert.ToDouble( key );
				ntypes.TryGetValue( k, out var t ); n.TryGetValue( k, out var v );
				return ((string?)t, v);
			}
			else
			{
				var k = (string)key;
				stypes.TryGetValue( k, out var t ); s.TryGetValue( k, out var v );
				return ((string?)t, v);
			}
		}

		/// <summary>Returns the typeid and value of the key and removes it from the table. This will not shift elements down the sequential part of the array.</summary>
		public (string? typeid, object? value) Unset( object key )
		{
			var (typeid, value) = Get( key );

			if ( typeid != null )
			{
				if ( isnumber( key ) ) { var k = Convert.ToDouble( key ); n.Remove( k ); ntypes.Remove( k ); }
				else { var k = (string)key; s.Remove( k ); stypes.Remove( k ); }
				size = size - 1;
			}
			return (typeid, value);
		}

		/// <summary>table.remove(t, pos) of a table whose numeric keys are the doubles: nil (null) when pos is outside 1..#t.</summary>
		static object? TableRemove( Dictionary<double, object?> t, int pos )
		{
			var e = 0; // #t
			while ( t.ContainsKey( e + 1 ) ) e++;
			if ( !(1 <= pos && pos <= e) ) return null; // position is outside bounds: nothing to remove
			var o = t[pos];
			for ( ; pos < e; pos++ ) t[pos] = t[pos + 1];
			t.Remove( pos );
			return o;
		}

		/// <summary>Returns the typeid and value of the key and removes it from the table. This *will* shift elements down the sequential part of the array.</summary>
		public (string? typeid, object? value) Remove( object key )
		{
			var (typeid, value) = Get( key );

			if ( typeid != null )
			{
				if ( isnumber( key ) && TableRemove( ntypes, (int)Convert.ToDouble( key ) ) != null )
				{
					// table.remove will return nil if it fails, meaning we need to unset
					TableRemove( n, (int)Convert.ToDouble( key ) );
				}
				else if ( isnumber( key ) )
				{
					var k = Convert.ToDouble( key ); n.Remove( k ); ntypes.Remove( k );
				}
				else
				{
					var k = (string)key; s.Remove( k ); stypes.Remove( k );
				}
				size = size - 1;
			}
			return (typeid, value);
		}

		static IEnumerable<(object key, object? value)> Pairs( object? t )
		{
			if ( t is IDictionary d ) { foreach ( DictionaryEntry e in d ) yield return (e.Key is int i ? (double)i : e.Key, e.Value); }
			else if ( t is IList l ) { for ( var i = 0; i < l.Count; i++ ) if ( l[i] != null ) yield return ((double)(i + 1), l[i]); }
		}

		/// <summary>
		/// Returns an `E2Table` instance. If `data` is specified, then automatically initializes the E2Table with that data.
		/// Otherwise, returns an empty E2Table.
		/// </summary>
		/// <param name="data">The data to store in the E2Table: a Lua table, { [number|string]:any }.</param>
		/// <param name="typeids">Optional typeids. Does not need to include every typeid. Useful for table-based types.</param>
		public static E2Table New( object? data = null, object? typeids = null )
		{
			if ( data != null )
			{
				var t = new E2Table();
				var tids = typeids == null ? null : Pairs( typeids ).ToDictionary( p => p.key, p => p.value );
				foreach ( var (key, value) in Pairs( data ) )
				{
					bool num;
					if ( isnumber( key ) ) num = true;
					else if ( isstring( key ) ) num = false;
					else
					{
						error( string.Format( "Tried to create E2 table with invalid key type: {0}, type: {1}", Lua.ToStr( key ), type( key ) ) );
						return null!;
					}
					string? tp = null;
					if ( tids != null && tids.TryGetValue( key, out var tt ) && Lua.Truthy( tt ) ) tp = (string?)tt;
					tp ??= e2t_infer_tp( value );
					if ( tp == null ) error( string.Format( "Unknown type for value [{0}] at key [{1}]", Lua.ToStr( value ), Lua.ToStr( key ) ) );
					if ( num ) { var k = Convert.ToDouble( key ); t.n[k] = value; t.ntypes[k] = tp; }
					else { var k = (string)key; t.s[k] = value; t.stypes[k] = tp; }
					t.size = t.size + 1;
				}
				return t;
			}
			else
			{
				return new E2Table();
			}
		}

		/// <summary>function E2Table:__call(data, typeids)</summary>
		public E2Table __call( object? data = null, object? typeids = null )
		{
			return New( data, typeids );
		}
	}
}

} // namespace Wire

namespace Wire.Gmod
{
	// The globals of wireshared.lua (pairs_sortkeys ... pairs_map, pairs_ac, the NOTIFYSOUND_* constants).
	public static partial class Gmod
	{
		// works like pairs() except that it iterates sorted by keys.
		// criterion is optional and should be a function(a,b) returning whether a is less than b. (same as table.sort's criterions)

		/// <summary>The default of table.sort: the `&lt;` of Lua (numbers or strings).</summary>
		static bool LuaLess( object? a, object? b )
		{
			if ( isnumber( a ) && isnumber( b ) ) return Convert.ToDouble( a ) < Convert.ToDouble( b );
			if ( a is string sa && b is string sb ) return string.CompareOrdinal( sa, sb ) < 0;
			throw new LuaError( "attempt to compare " + type( a ) + " with " + type( b ) );
		}

		static void SortLess<K>( List<K> tmp, Func<K, K, bool> lt )
		{
			// table.sort( tmp, lt ): a stable merge sort on the comparison
			var arr = tmp.ToArray();
			var sorted = arr.Select( ( v, i ) => (v, i) ).OrderBy( x => x, Comparer<(K v, int i)>.Create( ( x, y ) => lt( x.v, y.v ) ? -1 : lt( y.v, x.v ) ? 1 : x.i.CompareTo( y.i ) ) ).Select( x => x.v );
			tmp.Clear();
			tmp.AddRange( sorted );
		}

		public static IEnumerable<(K Key, V Value)> pairs_sortkeys<K, V>( IDictionary<K, V> tbl, Func<K, K, bool>? criterion = null ) where K : notnull
		{
			var tmp = new List<K>();
			foreach ( var k in tbl.Keys ) tmp.Add( k );
			SortLess( tmp, criterion ?? ( ( a, b ) => LuaLess( a, b ) ) );

			foreach ( var k in tmp )
			{
				yield return (k, tbl[k]);
			}
		}

		// sorts by values
		public static IEnumerable<(K Key, V Value)> pairs_sortvalues<K, V>( IDictionary<K, V> tbl, Func<V, V, bool>? criterion = null ) where K : notnull
		{
			Func<K, K, bool> crit = criterion != null
				? ( a, b ) => criterion( tbl[a], tbl[b] )
				: ( a, b ) => LuaLess( tbl[a], tbl[b] );

			var tmp = new List<K>();
			foreach ( var k in tbl.Keys ) tmp.Add( k );
			SortLess( tmp, crit );

			foreach ( var k in tmp )
			{
				yield return (k, tbl[k]);
			}
		}

		/// <summary>
		/// Iterates over a table like `pairs`, but also removes each field from the
		/// table as it does so. Adding to the table while iterating is allowed, and
		/// each added entry will be consumed in some future iteration.
		/// </summary>
		public static IEnumerable<(K Key, V Value)> pairs_consume<K, V>( IDictionary<K, V> table ) where K : notnull
		{
			while ( table.Count > 0 )
			{
				var kv = table.First(); // next(table)
				table.Remove( kv.Key );
				yield return (kv.Key, kv.Value);
			}
		}

		/// <summary>pairs_consume on an array: the key of next(table) is the lowest index; the entries are removed from the front.</summary>
		public static IEnumerable<(int Key, T Value)> pairs_consume<T>( List<T> table )
		{
			var k = 0;
			while ( table.Count > 0 )
			{
				var v = table[0];
				table.RemoveAt( 0 );
				k++;
				yield return (k, v);
			}
		}

		// like ipairs, except it maps the value with mapfunction before returning.
		public static IEnumerable<(int Key, R Value)> ipairs_map<T, R>( IList<T> tbl, Func<T, R> mapfunction )
		{
			for ( var k = 1; k <= tbl.Count; k++ )
			{
				if ( tbl[k - 1] == null ) yield break; // ipairs stops at the first nil
				yield return (k, mapfunction( tbl[k - 1] ));
			}
		}

		// like pairs, except it maps the value with mapfunction before returning.
		public static IEnumerable<(K Key, R Value)> pairs_map<K, T, R>( IDictionary<K, T> tbl, Func<T, R> mapfunction ) where K : notnull
		{
			foreach ( var kv in tbl.ToArray() )
			{
				yield return (kv.Key, mapfunction( kv.Value ));
			}
		}

		/// <summary>pairs_ac = autocleanup.__pairs</summary>
		public static IEnumerable<KeyValuePair<object, object?>> pairs_ac( WireLib.autocleanup t ) => t.__pairs();
	}
}
