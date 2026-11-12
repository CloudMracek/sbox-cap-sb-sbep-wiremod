using System;
using System.Collections.Generic;
using Wire.Gates;

namespace Wire.E2.Lib;

/// <summary>
/// core/signal.lua. The file-local scopes / signal_queue containers are server-global, kept per world in
/// <see cref="WireWorld.Globals"/>; Entity(id) is the world's node with that EntIndex (the chip registry), and the
/// entity's uid its owner's UniqueID (or "World"). Lua's pairs over the containers runs in insertion order here.
/// </summary>
public static class SignalLib
{
	/// <summary>{ group, name, scope, sender, senderid }</summary>
	sealed record Signal( string Group, string Name, double Scope, E2Chip? Sender, int SenderId );

	/// <summary>A table with pairs() in insertion order.</summary>
	sealed class Ordered<TK, TV> where TK : notnull
	{
		public readonly Dictionary<TK, TV> Map = new();
		public readonly List<TK> Keys = new();
		public void Set( TK k, TV v ) { if ( !Map.ContainsKey( k ) ) Keys.Add( k ); Map[k] = v; }
		public void Remove( TK k ) { if ( Map.Remove( k ) ) Keys.Remove( k ); }
		public TV GetOrAdd( TK k, Func<TV> make ) { if ( !Map.TryGetValue( k, out var v ) ) Set( k, v = make() ); return v; }
	}

	sealed class Store
	{
		/// <summary>scopes[uniqueID|1|2][group][name][receiverid] = true; empty containers are cleaned up.</summary>
		public readonly Dictionary<(object Scope, string Group, string Name), Ordered<int, bool>> Scopes = new();
		/// <summary>signal_queue[group][name][receiverid] = signal</summary>
		public Ordered<string, Ordered<string, Ordered<int, Signal>>> Queue = new();
		public bool TimerRunning;
	}

	/// <summary>self.data.signalgroup / currentSignal / removeSignal</summary>
	sealed class ChipData
	{
		public string? Group;
		public Signal? Current;
		public (string? Group, string Name, double Scope, E2Chip? Sender)? RemoveSignal;
	}

	static readonly WireWorld FallbackWorld = new();

	static WireWorld World( E2Context s ) => s.Entity?.World ?? FallbackWorld;

	static Store StoreOf( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( "signal", out var st ) ) w.Globals["signal"] = st = new Store();
		return (Store)st;
	}

	static ChipData Data( E2Context s ) => (ChipData)s.Data["signal"]!;
	static string S( object? v ) => (string)v!;
	static double N( object? v ) => (double)v!;

	/// <summary>ENT.uid: the owner's UniqueID, or "World".</summary>
	static string Uid( E2Chip? chip ) =>
		chip?.Owner is IGamePlayer p && p.IsValid ? Hashes.Crc( "gm_" + p.SteamID() + "_gm" ) : "World";

	/// <summary>Entity(id) among the world's nodes.</summary>
	static WireNode? Entity( WireWorld w, int id )
	{
		foreach ( var n in w.Nodes ) if ( n.EntIndex == id && n.IsValid ) return n;
		return null;
	}

	static void TriggerSignal( WireWorld w, int receiverId, Signal signal )
	{
		if ( Entity( w, receiverId ) is not E2Chip receiver || receiver.Context == null ) return;
		var data = (ChipData)receiver.Context.Data["signal"]!;
		data.Current = signal;
		receiver.Execute();
		data.Current = null;
		if ( signal.Sender != null && signal.Sender.IsValid && signal.Sender.Context != null ) signal.Sender.Context.Prf += 80;
	}

	static void CheckSignals( WireWorld w )
	{
		var store = StoreOf( w );
		store.TimerRunning = false;
		var queue = store.Queue;
		store.Queue = new();
		foreach ( var group in queue.Keys )
		{
			var signals = queue.Map[group];
			foreach ( var name in signals.Keys )
			{
				var receivers = signals.Map[name];
				foreach ( var receiverId in receivers.Keys ) TriggerSignal( w, receiverId, receivers.Map[receiverId] );
			}
		}
	}

	static void PostSignal( WireWorld w, int receiverId, string group, string name, double scope, E2Chip? sender, int senderId )
	{
		if ( senderId == receiverId ) return;
		var store = StoreOf( w );
		store.Queue.GetOrAdd( group, () => new() ).GetOrAdd( name, () => new() ).Set( receiverId, new Signal( group, name, scope, sender, senderId ) );
		if ( !store.TimerRunning )
		{
			store.TimerRunning = true;
			// timer.Simple(0.01, checkSignals)
			w.Timers.Create( "signal.lua:checkSignals", 0.01, 1, () => CheckSignals( w ) );
		}
	}

	static void BroadcastSignal( WireWorld w, string? group, string name, double scope, E2Chip? sender, string? filterPlayer = null )
	{
		var senderPlayer = Uid( sender );
		object key = scope == 0 ? senderPlayer : scope;
		// a nil group reads an empty container
		if ( group == null || !StoreOf( w ).Scopes.TryGetValue( (key, group, name), out var contexts ) ) return;
		int senderId = sender?.EntIndex ?? 0;
		foreach ( var receiverId in contexts.Keys.ToArray() )
		{
			var receiverPlayer = Uid( Entity( w, receiverId ) as E2Chip );
			if ( (filterPlayer == null || receiverPlayer == filterPlayer) && (scope != 2 || receiverPlayer != senderPlayer) )
				PostSignal( w, receiverId, group, name, scope, sender, senderId );
		}
	}

	static void SetRegistered( WireWorld w, object scope, string? group, string name, int id, bool activate )
	{
		// scopes[scope][nil] = ...: "table index is nil" (autocleanup's data[index] = value)
		if ( group == null )
		{
			if ( !activate ) return;
			throw new E2InternalException( "wire/wireshared.lua:273: table index is nil" );
		}
		var scopes = StoreOf( w ).Scopes;
		var k = (scope, group, name);
		if ( activate ) { if ( !scopes.TryGetValue( k, out var c ) ) scopes[k] = c = new(); c.Set( id, true ); }
		else if ( scopes.TryGetValue( k, out var c ) ) { c.Remove( id ); if ( c.Map.Count == 0 ) scopes.Remove( k ); }
	}

	/// <summary>math.Clamp(math.floor(x), 0, 2) with LuaJIT's math.max / math.min (maxsd / minsd: NaN gives the bound).</summary>
	static double ClampScope( double x )
	{
		x = Math.Floor( x );
		x = x > 0 ? x : 0;
		return x < 2 ? x : 2;
	}

	public static void Register( E2Registry r )
	{
		r.SetCost( 5 );
		r.Def( "void signalSetGroup(string group)", ( s, a, t ) => { Data( s ).Group = S( a[0] ); return null; } );
		r.Def( "string signalGetGroup()", ( s, a, t ) => Data( s ).Group );

		r.SetCost( 5 );
		r.Def( "void runOnSignal(string name, scope, activate)", ( s, a, t ) =>
		{
			double scope = ClampScope( N( a[1] ) );
			bool activate = N( a[2] ) != 0;
			object key = scope == 0 ? GlobalVarsLib.Uid( s ) : scope;
			SetRegistered( World( s ), key, Data( s ).Group, S( a[0] ), s.Entity?.EntIndex ?? 0, activate );
			return null;
		} );

		r.SetCost( 1 );
		r.Def( "number signalClk()", ( s, a, t ) => Data( s ).Current != null ? 1.0 : 0.0 );
		r.Def( "number signalClk(string name)", ( s, a, t ) =>
		{
			var c = Data( s ).Current;
			return c != null && c.Name == S( a[0] ) ? 1.0 : 0.0;
		} );
		r.Def( "number signalClk(string name, scope)", ( s, a, t ) =>
		{
			var c = Data( s ).Current;
			return c != null && c.Name == S( a[0] ) && c.Scope == N( a[1] ) ? 1.0 : 0.0;
		} );
		r.Def( "number signalClk(string group, string name)", ( s, a, t ) =>
		{
			var c = Data( s ).Current;
			return c != null && c.Group == S( a[0] ) && c.Name == S( a[1] ) ? 1.0 : 0.0;
		} );
		r.Def( "number signalClk(string group, string name, scope)", ( s, a, t ) =>
		{
			var c = Data( s ).Current;
			return c != null && c.Group == S( a[0] ) && c.Name == S( a[1] ) && c.Scope == N( a[2] ) ? 1.0 : 0.0;
		} );

		r.SetCost( 4 );
		r.Def( "string signalName()", ( s, a, t ) => Data( s ).Current?.Name ?? "" );
		r.Def( "string signalGroup()", ( s, a, t ) => Data( s ).Current?.Group ?? "" );
		r.Def( "entity signalSender()", ( s, a, t ) => Data( s ).Current is { } c ? WireEntityRef.Of( c.Sender ) : WireEntityRef.Null );
		r.Def( "number signalSenderId()", ( s, a, t ) => Data( s ).Current is { } c ? (double)c.SenderId : 0.0 );

		r.SetCost( 10 );
		r.Def( "void signalSetOnRemove(string name, scope)", ( s, a, t ) =>
		{
			Data( s ).RemoveSignal = (Data( s ).Group, S( a[0] ), N( a[1] ), s.Entity);
			return null;
		} );
		r.Def( "void signalClearOnRemove()", ( s, a, t ) => { Data( s ).RemoveSignal = null; return null; } );

		r.SetCost( 20 );
		r.Def( "void signalSend(string name, scope)", ( s, a, t ) =>
		{
			BroadcastSignal( World( s ), Data( s ).Group, S( a[0] ), N( a[1] ), s.Entity );
			return null;
		} );

		r.SetCost( 10 );
		r.Def( "void signalSendDirect(string name, entity receiver)", ( s, a, t ) =>
		{
			var e = (WireEntityRef)a[1]!;
			if ( !e.IsValid ) return null;
			int receiverId = e.Target!.EntIndex;
			if ( e.Target is not E2Chip chip || chip.Context == null ) return null;
			if ( chip.Context == s ) return null;
			var group = Data( s ).Group;
			if ( group == null || !StoreOf( World( s ) ).Scopes.TryGetValue( (1.0, group, S( a[0] )), out var c ) || !c.Map.ContainsKey( receiverId ) ) return null;
			PostSignal( World( s ), receiverId, group, S( a[0] ), 1, s.Entity, s.Entity?.EntIndex ?? 0 );
			return null;
		} );

		r.SetCost( 20 );
		r.Def( "void signalSendToPlayer(string name, entity player)", ( s, a, t ) =>
		{
			var e = (WireEntityRef)a[1]!;
			if ( !e.IsValid || e.Target is not IGamePlayer p || !p.IsPlayer() ) return null;
			BroadcastSignal( World( s ), Data( s ).Group, S( a[0] ), 1, s.Entity, Hashes.Crc( "gm_" + p.SteamID() + "_gm" ) );
			return null;
		} );

		r.RegisterCallback( "construct", s =>
		{
			s.Data["signal"] = new ChipData { Group = "default" };
			return null;
		} );

		r.RegisterCallback( "destruct", s =>
		{
			var w = World( s );
			int receiverId = s.Entity?.EntIndex ?? 0;
			var scopes = StoreOf( w ).Scopes;
			foreach ( var k in new List<(object, string, string)>( scopes.Keys ) )
			{
				var c = scopes[k];
				c.Remove( receiverId );
				if ( c.Map.Count == 0 ) scopes.Remove( k );
			}
			var d = Data( s );
			if ( d.RemoveSignal is { } rs ) BroadcastSignal( w, rs.Group, rs.Name, rs.Scope, rs.Sender );
			d.Group = null;
			d.RemoveSignal = null;
			return null;
		} );
	}
}
