using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/wirenet.lua
/*
	Consolidated networking library for Wiremod.
	Trivial Networking - A wrapper for sending very small net messages that don't need a whole networkstring.
*/

/// <summary>The file locals of wirenet.lua of one world.</summary>
public sealed class WireNetState
{
	/// <summary>registered_handlers: name to index (or, on the client, to the callback until the index is known) and index to callback.</summary>
	public readonly Dictionary<object, object?> registered_handlers = new();
	public Action<string, object> update_handlers = null!;
	public Action<string, bool?> Start = null!;
}

public static partial class WireLib
{
	/// <summary>WireLib.Net (shared by the server file and the client file of one world).</summary>
	public static class Net
	{
		internal static WireNetState S => GmodWorld.Current.WireNetState ??= new WireNetState();

		/// <summary>Net.Trivial</summary>
		public static class Trivial
		{
			/// <summary>Starts a trivial net message within a normal Gmod net context. Use net functions normally after this.</summary>
			public static void Start( string name, bool? unreliable = null ) => S.Start( name, unreliable );

			/// <summary>Receives a trivial net message. Use net functions normally in the callback.</summary>
			public static void Receive( string name, Action<int, Entity?> callback ) => S.update_handlers( name.ToLower(), callback );
		}

		/// <summary>Net.Receivers = registered_handlers</summary>
		public static Dictionary<object, object?> Receivers => S.registered_handlers;
	}

	/// <summary>
	/// WireLib.Net of the client: the server and the client are two Lua states in GMod, each with its own registered_handlers; one process holds
	/// both here, so the client's table has its own class (the callbacks of the client take (len) only, there is no sender).
	/// </summary>
	public static class NetClient
	{
		internal static WireNetState S => GmodWorld.Current.WireNetClientState ??= new WireNetState();

		public static class Trivial
		{
			public static void Start( string name, bool? unreliable = null ) => S.Start( name, unreliable );
			public static void Receive( string name, Action<int> callback ) => S.update_handlers( name.ToLower(), callback );
		}

		public static Dictionary<object, object?> Receivers => S.registered_handlers;
	}

	const int WireNetSIZE = 10; // 1023 names

	static void WireNet_msg_handler( WireNetState st, int len, Entity? ply )
	{
		st.registered_handlers.TryGetValue( net.ReadUInt( WireNetSIZE ), out var h );
		if ( h is Action<int, Entity?> handler )
		{
			handler( len, ply );
		}
		else if ( h is Action<int> clhandler )
		{
			clhandler( len );
		}
		else
		{
			error( "WireLib.Net.Trivial tried to receive message that is not registered." );
		}
	}

	/// <summary>#registered_handlers: the length of the array part.</summary>
	static int WireNetCount( WireNetState st )
	{
		var n = 0;
		while ( st.registered_handlers.ContainsKey( n + 1 ) ) n++;
		return n;
	}

	/// <summary>The file level of wirenet.lua on the server.</summary>
	public static void LoadNet()
	{
		var st = Net.S;
		var registered_handlers = st.registered_handlers;

		net.Receive( "wirelib_net_message", ( int len, Entity? ply ) => WireNet_msg_handler( st, len, ply ) );

		util.AddNetworkString( "wirelib_net_message" );

		var handler_names = new List<string>(); // 1 based in Lua, index i is handler_names[i - 1]
		var handler_queue = new List<string>();
		int? queue_handler_firstidx = null, queue_handler_lastidx = null;
		void queue_handler_flush( Entity? ply = null, List<string>? tbl = null, int? first = null, int? last = null )
		{
			tbl ??= handler_queue;
			first ??= queue_handler_firstidx;
			last ??= queue_handler_lastidx;

			if ( first != null && first <= last )
			{
				net.Start( "wirelib_net_message" );
				net.WriteUInt( 0, WireNetSIZE );
				net.WriteUInt( first.Value, WireNetSIZE );
				net.WriteUInt( last!.Value, WireNetSIZE );

				foreach ( var v in tbl )
				{
					net.WriteUInt( v.Length, 8 );
				}

				var data = string.Concat( tbl );

				if ( data.Length < 4096 )
				{
					var compressed = util.Compress( data );
					net.WriteBool( false );

					if ( compressed != null )
					{
						net.WriteUInt( compressed.Length, 12 );
						net.WriteData( compressed );
					}
					else
					{
						net.WriteUInt( 0, 12 );
					}
				}
				else
				{
					net.WriteBool( true );
					net.WriteStream( data, null, false, ply != null ? new[] { ply } : null );
				}
				if ( ply != null ) net.Send( ply ); else net.Broadcast();

				if ( ReferenceEquals( tbl, handler_queue ) ) { queue_handler_firstidx = null; queue_handler_lastidx = null; handler_queue = new List<string>(); }
			}
		}
		void queue_handler_update( int idx, string name )
		{
			if ( queue_handler_firstidx != null )
			{
				if ( queue_handler_lastidx + 1 == idx )
				{
					handler_queue.Add( name );
					queue_handler_lastidx = idx;
				}
				else
				{
					queue_handler_flush();

					queue_handler_firstidx = idx; queue_handler_lastidx = idx;
					handler_queue.Clear(); handler_queue.Add( name ); // handler_queue[1] = name

					timer.Create( "wirelib_net_flush", 0, 1, () => queue_handler_flush() );
				}

			}
			else
			{
				queue_handler_firstidx = idx; queue_handler_lastidx = idx;
				handler_queue.Clear(); handler_queue.Add( name );

				timer.Create( "wirelib_net_flush", 0, 1, () => queue_handler_flush() );
			}
		}

		Action<int, Entity?> nohandler = ( _, _ ) =>
		{
			error( "WireLib.Net.Trivial trying to call unimplemented handler on server" );
		};

		st.update_handlers = ( name, callback ) =>
		{
			int handler_idx;
			if ( !registered_handlers.TryGetValue( name, out var hi ) )
			{
				var num_handlers = WireNetCount( st );
				if ( num_handlers > Math.Pow( 2, WireNetSIZE ) - 1 )
				{
					ErrorNoHalt( "WireLib.Net is at maximum number of handlers" );
				}
				else
				{
					num_handlers = num_handlers + 1;
				}
				registered_handlers[name] = num_handlers;
				registered_handlers[num_handlers] = callback;
				handler_idx = num_handlers;

				queue_handler_update( handler_idx, name );
			}
			else
			{
				handler_idx = (int)hi!;
				registered_handlers[handler_idx] = callback;
			}
			while ( handler_names.Count < handler_idx ) handler_names.Add( "" );
			handler_names[handler_idx - 1] = name;
		};
		registered_handlers[0] = (Action<int, Entity?>)( ( _, ply ) =>
		{
			error( $"WireLib.Net.Trivial received invalid message from {ply!.SteamID()} (Player {ply.UserID()}, Entity {ply.EntIndex()})" );
		} );

		st.Start = ( name, unreliable ) =>
		{
			name = name.ToLower();
			if ( !registered_handlers.TryGetValue( name, out var idx ) )
			{
				st.update_handlers( name, nohandler );
				queue_handler_flush(); // Force flush in case the client doesn't have this particular name
				idx = registered_handlers[name];
			}
			net.Start( "wirelib_net_message", unreliable );
			net.WriteUInt( (int)idx!, WireNetSIZE );
		};

		gameevent.Listen( "player_activate" );

		hook.Add( "player_activate", "wirenet_ff_player", args =>
		{
			var d = (Dictionary<string, object?>)args[0]!;
			queue_handler_flush( Player( Convert.ToInt32( d["userid"] ) ), handler_names, 1, handler_names.Count );
			return null;
		} );
	}

	/// <summary>The file level of wirenet.lua on the client.</summary>
	public static void LoadNetClient()
	{
		var st = NetClient.S;
		var registered_handlers = st.registered_handlers;

		net.Receive( "wirelib_net_message", ( int len ) => WireNet_msg_handler( st, len, null ) );

		st.update_handlers = ( name, callback ) =>
		{
			if ( !registered_handlers.ContainsKey( name ) )
			{
				registered_handlers[name] = callback;
			}
			else
			{
				registered_handlers[registered_handlers[name]!] = callback; // the key is whatever the name holds (the index, or a callback not indexed yet)
			}
		};

		void stripstrings( int begin, int last, List<int> lens, string str )
		{
			int lenIndex = 1, lastIndex = 1;
			for ( var i = begin; i <= last; i++ )
			{
				var len = lens[lenIndex - 1];
				var name = str.Substring( lastIndex - 1, len );
				registered_handlers.TryGetValue( name, out var h );
				registered_handlers[i] = h; // This is hacky but it works
				registered_handlers[name] = i;
				lenIndex = lenIndex + 1;
				lastIndex = lastIndex + len;
			}
		}

		void internal_update()
		{
			var begin = net.ReadUInt( WireNetSIZE );
			var last = net.ReadUInt( WireNetSIZE );

			var lens = new List<int>();

			for ( var i = 1; i <= last - begin + 1; i++ )
			{
				lens.Add( net.ReadUInt( 8 ) );
			}

			if ( net.ReadBool() )
			{
				net.ReadStream( null, data =>
				{
					stripstrings( begin, last, lens, data );
				} );
			}
			else
			{
				stripstrings( begin, last, lens, util.Decompress( net.ReadData( net.ReadUInt( 12 ) ) )! );
			}
		}

		registered_handlers[0] = (Action<int>)( _ => internal_update() );

		st.Start = ( name, unreliable ) =>
		{
			name = name.ToLower();
			if ( !registered_handlers.TryGetValue( name, out var idx ) || idx is not int )
			{
				error( "WireLib.Net.Trivial trying to send message on client that isn't registered." );
			}
			net.Start( "wirelib_net_message", unreliable );
			net.WriteUInt( (int)idx!, WireNetSIZE );
		};
	}
}
