using System;
using System.Collections.Generic;

namespace Wire.E2.Lib;

/// <summary>
/// core/datasignal.lua. The file-local groups / queue are server-global, kept per world in
/// <see cref="WireWorld.Globals"/>; pairs over a group runs in insertion order. E2Lib.isFriend(a, b) is a == b, so
/// "PP friends" are only the player themself.
/// </summary>
public static class DataSignalLib
{
	const string File = "entities/gmod_wire_expression2/core/datasignal.lua:";

	sealed class Item
	{
		public E2Chip? From, To;
		public double FromScope;
		public string Name = "", GroupName = "";
		public object? Var;
		public string VarType = "";
		public object Hash = 0.0;
	}

	sealed class Store
	{
		/// <summary>groups[groupname][e2] = true</summary>
		public readonly Dictionary<string, List<E2Chip>> Groups = new();
		public List<Item> Queue = new();
	}

	/// <summary>self.data.datasignal and self.data.currentsignal</summary>
	sealed class ChipData
	{
		public List<object?> Groups = new();
		public double Scope;
		public Item? Current;
	}

	static readonly WireWorld FallbackWorld = new();

	static WireWorld World( E2Context s ) => s.Entity?.World ?? FallbackWorld;

	static Store StoreOf( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( "datasignal", out var st ) ) w.Globals["datasignal"] = st = new Store();
		return (Store)st;
	}

	static ChipData Data( E2Context s ) => (ChipData)s.Data["datasignal"]!;
	static ChipData Data( E2Chip chip ) => (ChipData)chip.Context!.Data["datasignal"]!;
	static string S( object? v ) => (string)v!;
	static double N( object? v ) => (double)v!;

	/// <summary>A stricter isOwner: froment.player == toent.player.</summary>
	static bool IsOwner( E2Chip from, E2Chip to ) => Equals( from.Owner, to.Owner );

	/// <summary>E2Lib.isFriend(owner, player): owner == player.</summary>
	static bool IsFriend( object? owner, object? player ) => Equals( owner, player );

	static bool IsE2( E2Chip? e ) => e != null && e.IsValid && e.ClassName == "gmod_wire_expression2";

	static bool IsAllowed( E2Chip? from, E2Chip? to, double fromScope, string signalType )
	{
		if ( !IsE2( from ) ) return false;
		if ( !IsE2( to ) ) return false;
		if ( signalType != "direct" && from == to ) return false;

		if ( to!.Context == null ) throw new E2InternalException( File + "57: attempt to index field 'context' (a nil value)" );
		double toScope = Data( to ).Scope;
		if ( (fromScope == 2 && toScope == 2) || IsOwner( from!, to! ) ) return true;
		if ( fromScope == 2 && toScope == 1 && IsFriend( to!.Owner, from!.Owner ) ) return true;
		if ( fromScope == 1 )
		{
			if ( toScope == 2 ) return IsFriend( from!.Owner, to!.Owner );
			if ( toScope == 1 ) return IsFriend( from!.Owner, to!.Owner ) && IsFriend( to!.Owner, from!.Owner );
		}
		return false;
	}

	static void ProcessQueue( WireWorld w )
	{
		var store = StoreOf( w );
		if ( store.Queue.Count == 0 ) return;
		var temp = store.Queue;
		store.Queue = new();
		foreach ( var signal in temp )
		{
			if ( signal.From == null || !signal.From.IsValid ) continue;
			if ( signal.To == null || !signal.To.IsValid ) continue;
			var data = Data( signal.To );
			data.Current = signal;
			signal.To.Execute();
			data.Current = null;
		}
		if ( store.Queue.Count != 0 ) w.Timers.Simple( 0, () => ProcessQueue( w ) );
	}

	/// <summary>E2Lib.getHash(self, data): prf += #data / 10; tonumber(util.CRC(data)).</summary>
	internal static double GetHash( E2Context? ctx, string? data )
	{
		data ??= "";
		if ( ctx != null ) ctx.Prf += data.Length / 10.0;
		return Hashes.Crc32( data );
	}

	/// <summary>The entity an E2 value stands for; Lua errors for values that are no entity.</summary>
	static E2Chip? Target( object? v, int line )
	{
		switch ( v )
		{
			case null: return null;
			// a valid entity that is no E2 fails IsAllowed's class check just like NULL
			case WireEntityRef e: return e.Target as E2Chip;
			case double: throw new E2InternalException( File + line + ": attempt to index local 'toent' (a number value)" );
			default: throw new E2InternalException( File + line + ": attempt to call method 'IsValid' (a nil value)" );
		}
	}

	static bool SendSignalToE2( WireWorld w, E2Chip? from, double fromScope, object? to, string signalName, string groupName, object? var, string varType, string signalType = "direct" )
	{
		var toChip = Target( to, 53 );
		if ( !IsAllowed( from, toChip, fromScope, signalType ) ) return false;
		from!.Context!.Prf += 80;
		StoreOf( w ).Queue.Add( new Item
		{
			From = from, FromScope = fromScope, To = toChip, Name = signalName, GroupName = groupName, Var = var, VarType = varType,
			Hash = GetHash( from.Context, from.Buffer ),
		} );
		return true;
	}

	/// <summary>sendSignalToGroup: 0 (truthy in Lua) without such a group, else whether every send succeeded.</summary>
	static bool SendSignalToGroup( WireWorld w, E2Chip? from, double fromScope, string signalName, string groupName, object? var, string varType )
	{
		if ( !StoreOf( w ).Groups.TryGetValue( groupName, out var group ) ) return true;
		bool ret = true;
		foreach ( var e2 in group.ToArray() )
			if ( !SendSignalToE2( w, from, fromScope, WireEntityRef.Of( e2 ), signalName, groupName, var, varType, "group" ) ) ret = false;
		return ret;
	}

	static List<object?> ProbeGroup( WireWorld w, E2Chip? from, double fromScope, string groupName )
	{
		var ret = new List<object?>();
		if ( StoreOf( w ).Groups.TryGetValue( groupName, out var group ) )
			foreach ( var e2 in group )
				if ( IsAllowed( from, e2, fromScope, "group" ) ) ret.Add( WireEntityRef.Of( e2 ) );
		return ret;
	}

	static void RemoveFromGroup( Store store, object? name, E2Chip? chip )
	{
		if ( name is not string g || !store.Groups.TryGetValue( g, out var members ) ) return;
		if ( chip != null ) members.Remove( chip );
		if ( members.Count == 0 ) store.Groups.Remove( g );
	}

	static void JoinGroup( E2Context s, string groupName )
	{
		var grps = Data( s ).Groups;
		foreach ( var g in grps ) if ( g is string gs && gs == groupName ) return;
		grps.Add( groupName );
		var groups = StoreOf( World( s ) ).Groups;
		if ( !groups.TryGetValue( groupName, out var members ) ) groups[groupName] = members = new();
		if ( s.Entity != null && !members.Contains( s.Entity ) ) members.Add( s.Entity );
	}

	static void LeaveGroup( E2Context s, string groupName )
	{
		var grps = Data( s ).Groups;
		int found = grps.FindIndex( g => g is string gs && gs == groupName );
		if ( found < 0 ) return;
		grps.RemoveAt( found );
		var groups = StoreOf( World( s ) ).Groups;
		// groups[groupname][self.entity] = nil errors when another chip's leaving removed the group meanwhile
		if ( !groups.TryGetValue( groupName, out var members ) )
			throw new E2InternalException( File + "223: attempt to index field '?' (a nil value)" );
		if ( s.Entity != null ) members.Remove( s.Entity );
		if ( members.Count == 0 ) groups.Remove( groupName );
	}

	/// <summary>math.Clamp(math.floor(x), 0, 2) with LuaJIT's math.max / math.min (NaN gives the bound).</summary>
	static double ClampScope( double x )
	{
		x = Math.Floor( x );
		x = x > 0 ? x : 0;
		return x < 2 ? x : 2;
	}

	static string Upperfirst( string word ) => Lua.Upper( Lua.Sub( word, 1, 1 ) ) + Lua.Lower( Lua.Sub( word, 2 ) );

	public static void Register( E2Registry r )
	{
		r.RegisterExtension( "datasignal", true );
		r.RegisterCallback( "postexecute", s =>
		{
			var w = World( s );
			if ( s.Entity?.Removing == true ) ProcessQueue( w );
			else w.Timers.Simple( 0, () => ProcessQueue( w ) );
			return null;
		} );

		r.SetCost( 10 );
		r.Def( "void dsClearGroups()", ( s, a, t ) =>
		{
			var d = Data( s );
			var store = StoreOf( World( s ) );
			foreach ( var name in d.Groups ) RemoveFromGroup( store, name, s.Entity );
			d.Groups = new();
			return null;
		} );
		r.Def( "void dsJoinGroup( string groupname )", ( s, a, t ) => { JoinGroup( s, S( a[0] ) ); return null; } );
		r.Def( "void dsLeaveGroup( string groupname )", ( s, a, t ) => { LeaveGroup( s, S( a[0] ) ); return null; } );

		r.SetCost( 5 );
		// the chip's own list, not a copy
		r.Def( "array dsGetGroups()", ( s, a, t ) => Data( s ).Groups );
		r.Def( "void dsSetScope( number scope )", ( s, a, t ) => { Data( s ).Scope = ClampScope( N( a[0] ) ); return null; } );
		r.Def( "number dsGetScope()", ( s, a, t ) => Data( s ).Scope );

		r.SetCost( 1 );
		r.Def( "number dsClk()", ( s, a, t ) => Data( s ).Current != null ? 1.0 : 0.0 );
		r.Def( "number dsClk( string name )", ( s, a, t ) => Data( s ).Current is { } c && c.Name == S( a[0] ) ? 1.0 : 0.0 );
		r.Def( "string dsClkName()", ( s, a, t ) => Data( s ).Current?.Name ?? "" );
		r.Def( "string dsGetType()", ( s, a, t ) => Data( s ).Current?.VarType ?? "" );
		// nil without a signal
		r.Def( "entity dsGetSender()", ( s, a, t ) => Data( s ).Current is { } c ? WireEntityRef.Of( c.From ) : null );
		r.Def( "string dsGetGroup()", ( s, a, t ) => Data( s ).Current?.GroupName ?? "" );
		// "" without a signal
		r.Def( "number dsGetHash()", ( s, a, t ) => Data( s ).Current is { } c ? c.Hash : "" );

		r.SetCost( 20 );
		r.Def( "array dsProbe( string groupname )", ( s, a, t ) => ProbeGroup( World( s ), s.Entity, Data( s ).Scope, S( a[0] ) ) );
		r.Def( "array dsProbe( string groupname, number scope )", ( s, a, t ) => ProbeGroup( World( s ), s.Entity, ClampScope( N( a[1] ) ), S( a[0] ) ) );

		r.RegisterCallback( "destruct", s =>
		{
			var d = Data( s );
			var store = StoreOf( World( s ) );
			foreach ( var v in d.Groups ) RemoveFromGroup( store, v, s.Entity );
			return null;
		} );

		r.RegisterCallback( "construct", s =>
		{
			s.Data["datasignal"] = new ChipData();
			return null;
		} );
	}

	/// <summary>The "postinit" loop: dsSendDirect / dsSend / dsGet&lt;Type&gt; for every type but gtable.</summary>
	public static void PostInit( E2Registry r )
	{
		foreach ( var type in new List<E2Type>( r.Types ) )
		{
			var id = type.Id;
			if ( id == "xgt" ) continue;
			var k = Lua.Lower( type.Name );
			if ( k == "normal" ) k = "number";
			var def = type.Default;

			r.SetCost( 10 );
			r.RegisterFunction( "dsSendDirect", "se" + id, "n", ( s, a, t ) =>
				SendSignalToE2( World( s ), s.Entity, 2, a[1], S( a[0] ), "", a[2], k ) ? 1.0 : 0.0 );

			r.SetCost( 15 );
			r.RegisterFunction( "dsSendDirect", "sr" + id, "n", ( s, a, t ) =>
			{
				var array = (List<object?>)a[1]!;
				double ret = 1;
				int n = ArrayLen( array );
				for ( int i = 0; i < n; i++ )
					if ( !SendSignalToE2( World( s ), s.Entity, 2, array[i], S( a[0] ), "", a[2], k ) ) ret = 0;
				return ret;
			} );

			r.SetCost( 20 );
			r.RegisterFunction( "dsSend", "ss" + id, "n", ( s, a, t ) =>
				SendSignalToGroup( World( s ), s.Entity, Data( s ).Scope, S( a[0] ), S( a[1] ), a[2], k ) ? 1.0 : 0.0 );
			r.RegisterFunction( "dsSend", "ssn" + id, "n", ( s, a, t ) =>
				SendSignalToGroup( World( s ), s.Entity, N( a[2] ), S( a[0] ), S( a[1] ), a[3], k ) ? 1.0 : 0.0 );

			r.SetCost( 5 );
			r.RegisterFunction( "dsGet" + Upperfirst( k ), "", id, ( s, a, t ) =>
			{
				var c = Data( s ).Current;
				if ( c == null || c.VarType != k ) return def();
				return c.Var;
			} );
		}
	}

	/// <summary>#array: the border of a list whose holes are null.</summary>
	static int ArrayLen( List<object?> l )
	{
		int n = l.Count;
		while ( n > 0 && l[n - 1] == null ) n--;
		return n;
	}
}
