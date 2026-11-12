using System;
using System.Collections.Generic;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>
/// core/find.lua: entity searches with per-chip black- and whitelists, and the find quota. A chip may run
/// <see cref="MaxFinds"/> queries; the quota refills by one every <see cref="FindRate"/> seconds (the "Think" hook
/// Wire_Expression2_Find_AddCount, one global timer per world).
/// <para>
/// The combined filter is cached like Lua's <c>self.data.findfilter</c>: it is rebuilt after the lists change through
/// the e2functions, but removing a dead entity from the lists (EntityRemoved) does not rebuild it, as upstream.
/// </para>
/// </summary>
public static class FindLib
{
	// the convars (FCVAR_ARCHIVE)

	/// <summary>wire_expression2_find_rate: seconds between two quota refills.</summary>
	public static double FindRate = 0.05;
	/// <summary>wire_expression2_find_max: the quota ceiling.</summary>
	public static int MaxFinds = 10;

	static readonly HashSet<string> ForbiddenClasses = new()
	{
		"info_player_allies", "info_player_axis", "info_player_combine", "info_player_counterterrorist", "info_player_deathmatch",
		"info_player_logo", "info_player_rebel", "info_player_start", "info_player_terrorist", "info_player_blu", "info_player_red",
		"prop_dynamic", "physgun_beam", "player_manager", "predicted_viewmodel", "gmod_ghost",
	};

	sealed class RefEq : IEqualityComparer<object>
	{
		public static readonly RefEq Instance = new();
		bool IEqualityComparer<object>.Equals( object? x, object? y ) => ReferenceEquals( x, y );
		int IEqualityComparer<object>.GetHashCode( object o ) => o.GetHashCode();
	}

	static HashSet<object> NewSet() => new( RefEq.Instance );

	/// <summary>self.data.find (+ findfilter, findnext, findlist, findcount).</summary>
	sealed class FindData
	{
		public Func<IGameEntity, bool> FilterDefault = null!;
		public HashSet<object> BlEntity = NewSet(), BlOwner = NewSet(), WlEntity = NewSet(), WlOwner = NewSet();
		public HashSet<string> BlModel = new(), BlClass = new(), WlModel = new(), WlClass = new();
		public Func<IGameEntity, bool>? Filter;
		public List<IGameEntity> List = new();
		public int Count;
	}

	sealed class Store
	{
		/// <summary>chiplist: the find data of every chip (self.data) that is running.</summary>
		public readonly List<FindData> Chips = new();
		/// <summary>The addcount "delay" upvalue.</summary>
		public double Delay;
	}

	static Store StoreOf( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( "find", out var st ) ) w.Globals["find"] = st = new Store();
		return (Store)st;
	}

	static FindData Data( E2Context s ) => (FindData)s.Data["find"]!;

	// ---- filters ----

	static readonly Func<IGameEntity, bool> FilterAll = _ => true;
	static readonly Func<IGameEntity, bool> FilterNone = _ => false;

	static Func<IGameEntity, bool> FilterDefault( E2Context s ) => ent =>
	{
		if ( ForbiddenClasses.Contains( ent.ClassName ) ) return false;
		return !ReferenceEquals( ent, ChipEntity( s ) );
	};

	static Func<IGameEntity, bool> FilterDefaultWithoutClassBlocklist( E2Context s ) => ent => !ReferenceEquals( ent, ChipEntity( s ) );

	static Func<IGameEntity, bool> FilterInLookup( HashSet<object> lookup )
		=> lookup.Count == 0 ? FilterNone : ent => lookup.Contains( ent );

	static Func<IGameEntity, bool> FilterNotInLookup( HashSet<object> lookup )
		=> lookup.Count == 0 ? FilterAll : ent => !lookup.Contains( ent );

	// lookup[func(ent)] with a nil key reads nil
	static Func<IGameEntity, bool> FilterOwnerInLookup( E2Context s, HashSet<object> lookup )
		=> lookup.Count == 0 ? FilterNone : ent => GetOwner( s, ent ) is { } o && lookup.Contains( o );

	static Func<IGameEntity, bool> FilterOwnerNotInLookup( E2Context s, HashSet<object> lookup )
		=> lookup.Count == 0 ? FilterAll : ent => !(GetOwner( s, ent ) is { } o && lookup.Contains( o ));

	/// <summary>replace_match(a, b): string.match with "-" replaced by "__" in both.</summary>
	static bool ReplaceMatch( string a, string b ) => LuaPattern.Match( a.Replace( "-", "__" ), b.Replace( "-", "__" ) ) != null;

	static Func<IGameEntity, bool> MatchNone( HashSet<string> lookup, Func<IGameEntity, string> func )
	{
		if ( lookup.Count == 0 ) return FilterAll;
		return ent =>
		{
			var a = func( ent );
			foreach ( var b in lookup ) if ( ReplaceMatch( a, b ) ) return false;
			return true;
		};
	}

	static Func<IGameEntity, bool> MatchOne( HashSet<string> lookup, Func<IGameEntity, string> func )
	{
		if ( lookup.Count == 0 ) return FilterNone;
		return ent =>
		{
			var a = func( ent );
			foreach ( var b in lookup ) if ( ReplaceMatch( a, b ) ) return true;
			return false;
		};
	}

	static Func<IGameEntity, bool> FilterAnd( params Func<IGameEntity, bool>[] fs )
	{
		var args = new List<Func<IGameEntity, bool>>();
		foreach ( var f in fs )
		{
			if ( f == FilterNone ) { args = new() { FilterNone }; break; }
			if ( f != FilterAll ) args.Add( f );
		}
		if ( args.Count == 0 ) return FilterAll;
		if ( args.Count == 1 ) return args[0];
		return v => { foreach ( var f in args ) if ( !f( v ) ) return false; return true; };
	}

	static Func<IGameEntity, bool> FilterOr( params Func<IGameEntity, bool>[] fs )
	{
		var args = new List<Func<IGameEntity, bool>>();
		foreach ( var f in fs )
		{
			if ( f == FilterAll ) { args = new() { FilterAll }; break; }
			if ( f != FilterNone ) args.Add( f );
		}
		if ( args.Count == 0 ) return FilterNone;
		if ( args.Count == 1 ) return args[0];
		return v => { foreach ( var f in args ) if ( f( v ) ) return true; return false; };
	}

	static string ModelOf( IGameEntity e ) => Lua.Lower( e.GetModel() ?? "" );
	static string ClassOf( IGameEntity e ) => Lua.Lower( e.ClassName );

	static void UpdateFilters( E2Context s )
	{
		var d = Data( s );
		var blEntity = FilterNotInLookup( d.BlEntity );
		var blOwner = FilterOwnerNotInLookup( s, d.BlOwner );
		var blModel = MatchNone( d.BlModel, ModelOf );
		var blClass = MatchNone( d.BlClass, ClassOf );

		var whitelist = FilterAll;
		bool inUse = !(d.WlEntity.Count == 0 && d.WlOwner.Count == 0 && d.WlModel.Count == 0 && d.WlClass.Count == 0);
		if ( inUse )
		{
			whitelist = FilterOr( FilterInLookup( d.WlEntity ), FilterOwnerInLookup( s, d.WlOwner ),
				MatchOne( d.WlModel, ModelOf ), MatchOne( d.WlClass, ClassOf ) );
		}
		d.Filter = FilterAnd( d.FilterDefault, blEntity, blOwner, blModel, blClass, whitelist );
	}

	static void Invalidate( E2Context s ) => Data( s ).Filter = null;

	/// <summary>E2Lib.filterList(list, fn): keeps the entries fn accepts, in order.</summary>
	static void FilterList( List<IGameEntity> list, Func<IGameEntity, bool> f ) => list.RemoveAll( e => !f( e ) );

	static double ApplyFindList( E2Context s, IReadOnlyList<IGameEntity> found )
	{
		var d = Data( s );
		if ( d.Filter == null ) UpdateFilters( s );
		var list = new List<IGameEntity>( found );
		FilterList( list, d.Filter! );
		d.List = list;
		return list.Count;
	}

	// ---- quota ----

	/// <summary>query_blocked(self, update): true (after throwing) when the quota is used up.</summary>
	static bool QueryBlocked( E2Context s, bool update )
	{
		var d = Data( s );
		if ( update )
		{
			if ( d.Count > 0 ) { d.Count--; return false; }
			return s.Throw( "You cannot send a new find request yet!", true );
		}
		return d.Count < 1;
	}

	/// <summary>The Think hook addcount.</summary>
	static void AddCount( WireWorld w )
	{
		var st = StoreOf( w );
		if ( st.Delay > w.CurTime ) return;
		st.Delay = w.CurTime + FindRate;
		foreach ( var d in st.Chips ) if ( d.Count < MaxFinds ) d.Count++;
	}

	/// <summary>hook "EntityRemoved" (wire_expression2_find_EntityRemoved): the entity leaves every chip's lists.</summary>
	public static void EntityRemoved( WireWorld w, IGameEntity ent )
	{
		foreach ( var d in StoreOf( w ).Chips )
		{
			d.BlEntity.Remove( ent ); d.BlOwner.Remove( ent ); d.WlEntity.Remove( ent ); d.WlOwner.Remove( ent );
			FilterList( d.List, v => !ReferenceEquals( ent, v ) );
		}
	}

	// ---- helpers ----

	static double N( object? v ) => (double)v!;
	static string S( object? v ) => (string)v!;
	static Vec3 V( object? v ) => (Vec3)v!;

	/// <summary>pcall(WireLib.CheckRegex, sample_string, pattern): false when the pattern is too complex.</summary>
	static bool RegexOk( string pattern )
	{
		try { StringLib.CheckRegex( new string( ' ', 40 ), pattern ); return true; }
		catch ( WireException ) { return false; }
	}

	/// <summary>findPlayer(name): the first player whose name contains it (plain, lower-cased).</summary>
	static IGamePlayer? FindPlayer( E2Context s, string name )
	{
		name = Lua.Lower( name );
		foreach ( var p in Game( s ).GetAllPlayers() )
			if ( Lua.Lower( p.Nick() ).Contains( name, StringComparison.Ordinal ) ) return p;
		return null;
	}

	static Vec3 Norm( Vec3 v )
	{
		double l = v.Length;
		return l == 0 ? Vec3.Zero : v / l;
	}

	static double Dot( Vec3 a, Vec3 b ) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

	// ---- blacklist / whitelist operations ----

	enum ListKind { BlEntity, BlOwner, WlEntity, WlOwner }

	static HashSet<object> Pick( FindData d, ListKind k ) => k switch
	{
		ListKind.BlEntity => d.BlEntity, ListKind.BlOwner => d.BlOwner, ListKind.WlEntity => d.WlEntity, _ => d.WlOwner,
	};

	static object? EntitiesOp( E2Context s, object? arr, ListKind k, bool add )
	{
		var set = Pick( Data( s ), k );
		foreach ( var v in (List<object?>)arr! )
		{
			var e = Resolve( v );
			if ( !Valid( e ) ) return null;
			if ( add ) set.Add( e! ); else set.Remove( e! );
		}
		Invalidate( s );
		return null;
	}

	static object? EntityOp( E2Context s, object? v, ListKind k, bool add )
	{
		var e = Resolve( v );
		if ( !Valid( e ) ) return null;
		var set = Pick( Data( s ), k );
		if ( add ) set.Add( e! ); else set.Remove( e! );
		Invalidate( s );
		return null;
	}

	static object? PlayerNameOp( E2Context s, object? v, ListKind k, bool add )
	{
		var ply = FindPlayer( s, S( v ) );
		if ( ply == null ) return null;
		var set = Pick( Data( s ), k );
		if ( add ) set.Add( ply ); else set.Remove( ply );
		Invalidate( s );
		return null;
	}

	enum TextKind { BlModel, BlClass, WlModel, WlClass }

	static object? TextOp( E2Context s, object? v, TextKind k, bool add )
	{
		var text = S( v );
		if ( !RegexOk( text ) ) return s.Throw<object?>( "Search string too complex!", null );
		var d = Data( s );
		var set = k switch { TextKind.BlModel => d.BlModel, TextKind.BlClass => d.BlClass, TextKind.WlModel => d.WlModel, _ => d.WlClass };
		text = Lua.Lower( text );
		if ( add ) set.Add( text ); else set.Remove( text );
		Invalidate( s );
		return null;
	}

	/// <summary>applyClip(self, filter): prf for the list, then the filter.</summary>
	static double ApplyClip( E2Context s, Func<IGameEntity, bool> filter )
	{
		var d = Data( s );
		s.Prf += d.List.Count * 5;
		FilterList( d.List, filter );
		return d.List.Count;
	}

	static double ClipText( E2Context s, object? v, Func<string, string> prep, Func<IGameEntity, string> subject, bool keepMatches )
	{
		var text = S( v );
		if ( !RegexOk( text ) ) return s.Throw( "Search string too complex!", 0.0 );
		text = prep( text );
		return ApplyClip( s, ent =>
		{
			if ( !Valid( ent ) ) return false;
			bool m = ReplaceMatch( subject( ent ), text );
			return keepMatches ? m : !m;
		} );
	}

	static bool InRange( Vec3 v, Vec3 mn, Vec3 mx )
		=> !(v.X < mn.X || v.Y < mn.Y || v.Z < mn.Z || v.X > mx.X || v.Y > mx.Y || v.Z > mx.Z);

	/// <summary>sanitize(vecmin, vecmax): swaps components so min &lt;= max.</summary>
	static (Vec3, Vec3) Sanitize( Vec3 a, Vec3 b )
		=> (new Vec3( Math.Min( a.X, b.X ), Math.Min( a.Y, b.Y ), Math.Min( a.Z, b.Z ) ),
			new Vec3( Math.Max( a.X, b.X ), Math.Max( a.Y, b.Y ), Math.Max( a.Z, b.Z ) ));

	static HashSet<object> Lookup( E2Context s, object? entities )
	{
		var lookup = NewSet();
		var list = (List<object?>)entities!;
		s.Prf += list.Count / 3.0;
		foreach ( var v in list ) if ( Resolve( v ) is { } e ) lookup.Add( e );
		return lookup;
	}

	public static void Register( E2Registry r )
	{
		r.RegisterExtension( "find", true );

		r.RegisterCallback( "construct", s =>
		{
			var d = new FindData { Count = MaxFinds };
			d.FilterDefault = FilterDefault( s );
			s.Data["find"] = d;
			if ( s.Entity?.World is { } w )
			{
				StoreOf( w ).Chips.Add( d );
				w.AddThinkHook( "Wire_Expression2_Find_AddCount", () => AddCount( w ) );
			}
			return null;
		} );

		r.RegisterCallback( "destruct", s =>
		{
			if ( s.Entity?.World is { } w && s.Data.TryGetValue( "find", out var d ) ) StoreOf( w ).Chips.Remove( (FindData)d! );
			return null;
		} );

		r.SetCost( 2 );

		r.Def( "number findUpdateRate()", ( s, a, t ) => FindRate, "[nodiscard]" );
		r.Def( "number findMax()", ( s, a, t ) => (double)MaxFinds, "[nodiscard]" );
		r.Def( "number findCount()", ( s, a, t ) => (double)Data( s ).Count, "[nodiscard]" );
		r.Def( "number findCanQuery()", ( s, a, t ) => QueryBlocked( s, false ) ? 0.0 : 1.0 );

		// ---- searches ----
		r.SetCost( 30 );

		r.Def( "number findInSphere(vector center, radius)", ( s, a, t ) =>
		{
			if ( QueryBlocked( s, true ) ) return 0.0;
			return ApplyFindList( s, Game( s ).FindInSphere( V( a[0] ), N( a[1] ) ) );
		} );

		r.Def( "number findInCone(vector position, vector direction, length, degrees)", ( s, a, t ) =>
		{
			if ( QueryBlocked( s, true ) ) return 0.0;
			var position = V( a[0] );
			var direction = Norm( V( a[1] ) );
			var found = new List<IGameEntity>( Game( s ).FindInSphere( position, N( a[2] ) ) );
			double cosDegrees = Math.Cos( N( a[3] ) * Math.PI / 180 );
			var d = Data( s );
			if ( d.Filter == null ) UpdateFilters( s );
			var f = FilterAnd( d.Filter!, ent => Dot( direction, Norm( ent.GetPos() - position ) ) > cosDegrees );
			FilterList( found, f );
			d.List = found;
			return (double)found.Count;
		} );

		r.Def( "number findInBox(vector min, vector max)", ( s, a, t ) =>
		{
			if ( QueryBlocked( s, true ) ) return 0.0;
			return ApplyFindList( s, Game( s ).FindInBox( V( a[0] ), V( a[1] ) ) );
		} );

		r.Def( "number findByName(string name)", ( s, a, t ) => QueryBlocked( s, true ) ? 0.0 : ApplyFindList( s, Game( s ).FindByName( S( a[0] ) ) ) );
		r.Def( "number findByModel(string model)", ( s, a, t ) => QueryBlocked( s, true ) ? 0.0 : ApplyFindList( s, Game( s ).FindByModel( S( a[0] ) ) ) );
		r.Def( "number findByClass(string class)", ( s, a, t ) => QueryBlocked( s, true ) ? 0.0 : ApplyFindList( s, Game( s ).FindByClass( S( a[0] ) ) ) );

		r.Def( "entity findPlayerByName(string name)", ( s, a, t ) =>
		{
			if ( QueryBlocked( s, true ) ) return WireEntityRef.Null;
			return Ref( s, FindPlayer( s, S( a[0] ) ) );
		}, "[nodiscard]" );

		r.Def( "entity findPlayerBySteamID(string id)", ( s, a, t ) =>
		{
			if ( QueryBlocked( s, true ) ) return WireEntityRef.Null;
			return Ref( s, Game( s ).GetPlayerBySteamID( S( a[0] ) ) );
		}, "[nodiscard]" );

		r.Def( "entity findPlayerBySteamID64(string id)", ( s, a, t ) =>
		{
			if ( QueryBlocked( s, true ) ) return WireEntityRef.Null;
			return Ref( s, Game( s ).GetPlayerBySteamID64( S( a[0] ) ) );
		}, "[nodiscard]" );

		// ---- blacklist ----
		r.SetCost( 10 );

		r.Def( "void findExcludeEntities(array arr)", ( s, a, t ) => EntitiesOp( s, a[0], ListKind.BlEntity, true ) );
		r.Def( "void findExcludeEntity(entity ent)", ( s, a, t ) => EntityOp( s, a[0], ListKind.BlEntity, true ) );
		r.Def( "void findExcludePlayer(entity ply) = e2function void findExcludeEntity(entity ent)", ( s, a, t ) => EntityOp( s, a[0], ListKind.BlEntity, true ) );
		r.Def( "void findExcludePlayer(string name)", ( s, a, t ) => PlayerNameOp( s, a[0], ListKind.BlEntity, true ) );
		r.Def( "void findExcludePlayerProps(entity ply)", ( s, a, t ) => EntityOp( s, a[0], ListKind.BlOwner, true ) );
		r.Def( "void findExcludePlayerProps(string name)", ( s, a, t ) => PlayerNameOp( s, a[0], ListKind.BlOwner, true ) );
		r.Def( "void findExcludeModel(string model)", ( s, a, t ) => TextOp( s, a[0], TextKind.BlModel, true ) );
		r.Def( "void findExcludeClass(string class)", ( s, a, t ) => TextOp( s, a[0], TextKind.BlClass, true ) );

		r.Def( "void findAllowEntities(array arr)", ( s, a, t ) => EntitiesOp( s, a[0], ListKind.BlEntity, false ) );
		r.Def( "void findAllowEntity(entity ent)", ( s, a, t ) => EntityOp( s, a[0], ListKind.BlEntity, false ) );
		r.Def( "void findAllowPlayer(entity ply) = e2function void findAllowEntity(entity ent)", ( s, a, t ) => EntityOp( s, a[0], ListKind.BlEntity, false ) );
		r.Def( "void findAllowPlayer(string name)", ( s, a, t ) => PlayerNameOp( s, a[0], ListKind.BlEntity, false ) );
		r.Def( "void findAllowPlayerProps(entity ply)", ( s, a, t ) => EntityOp( s, a[0], ListKind.BlOwner, false ) );
		r.Def( "void findAllowPlayerProps(string name)", ( s, a, t ) => PlayerNameOp( s, a[0], ListKind.BlOwner, false ) );
		r.Def( "void findAllowModel(string model)", ( s, a, t ) => TextOp( s, a[0], TextKind.BlModel, false ) );
		r.Def( "void findAllowClass(string class)", ( s, a, t ) => TextOp( s, a[0], TextKind.BlClass, false ) );

		// ---- whitelist ----
		r.Def( "void findIncludeEntities(array arr)", ( s, a, t ) => EntitiesOp( s, a[0], ListKind.WlEntity, true ) );
		r.Def( "void findIncludeEntity(entity ent)", ( s, a, t ) => EntityOp( s, a[0], ListKind.WlEntity, true ) );
		r.Def( "void findIncludePlayer(entity ply) = e2function void findIncludeEntity(entity ent)", ( s, a, t ) => EntityOp( s, a[0], ListKind.WlEntity, true ) );
		r.Def( "void findIncludePlayer(string name)", ( s, a, t ) => PlayerNameOp( s, a[0], ListKind.WlEntity, true ) );
		r.Def( "void findIncludePlayerProps(entity ply)", ( s, a, t ) => EntityOp( s, a[0], ListKind.WlOwner, true ) );
		r.Def( "void findIncludePlayerProps(string name)", ( s, a, t ) => PlayerNameOp( s, a[0], ListKind.WlOwner, true ) );
		r.Def( "void findIncludeModel(string model)", ( s, a, t ) => TextOp( s, a[0], TextKind.WlModel, true ) );
		r.Def( "void findIncludeClass(string class)", ( s, a, t ) => TextOp( s, a[0], TextKind.WlClass, true ) );

		r.Def( "void findDisallowEntities(array arr)", ( s, a, t ) => EntitiesOp( s, a[0], ListKind.WlEntity, false ) );
		r.Def( "void findDisallowEntity(entity ent)", ( s, a, t ) => EntityOp( s, a[0], ListKind.WlEntity, false ) );
		r.Def( "void findDisallowPlayer(entity ply) = e2function void findDisallowEntity(entity ent)", ( s, a, t ) => EntityOp( s, a[0], ListKind.WlEntity, false ) );
		r.Def( "void findDisallowPlayer(string name)", ( s, a, t ) => PlayerNameOp( s, a[0], ListKind.WlEntity, false ) );
		r.Def( "void findDisallowPlayerProps(entity ply)", ( s, a, t ) => EntityOp( s, a[0], ListKind.WlOwner, false ) );
		r.Def( "void findDisallowPlayerProps(string name)", ( s, a, t ) => PlayerNameOp( s, a[0], ListKind.WlOwner, false ) );
		r.Def( "void findDisallowModel(string model)", ( s, a, t ) => TextOp( s, a[0], TextKind.WlModel, false ) );
		r.Def( "void findDisallowClass(string class)", ( s, a, t ) => TextOp( s, a[0], TextKind.WlClass, false ) );

		// ---- clearing ----
		r.Def( "void findClearBlackList()", ( s, a, t ) =>
		{
			var d = Data( s );
			d.BlEntity = NewSet(); d.BlOwner = NewSet(); d.BlModel = new(); d.BlClass = new();
			Invalidate( s );
			return null;
		} );
		r.Def( "void findClearBlackEntityList()", ( s, a, t ) => { Data( s ).BlEntity = NewSet(); Invalidate( s ); return null; } );
		r.Def( "void findClearBlackPlayerPropList()", ( s, a, t ) => { Data( s ).BlOwner = NewSet(); Invalidate( s ); return null; } );
		r.Def( "void findClearBlackModelList()", ( s, a, t ) => { Data( s ).BlModel = new(); Invalidate( s ); return null; } );
		r.Def( "void findClearBlackClassList()", ( s, a, t ) => { Data( s ).BlClass = new(); Invalidate( s ); return null; } );
		r.Def( "void findClearWhiteList()", ( s, a, t ) =>
		{
			var d = Data( s );
			d.WlEntity = NewSet(); d.WlOwner = NewSet(); d.WlModel = new(); d.WlClass = new();
			Invalidate( s );
			return null;
		} );
		r.Def( "void findClearWhiteEntityList()", ( s, a, t ) => { Data( s ).WlEntity = NewSet(); Invalidate( s ); return null; } );
		r.Def( "void findClearWhitePlayerPropList()", ( s, a, t ) => { Data( s ).WlOwner = NewSet(); Invalidate( s ); return null; } );
		r.Def( "void findClearWhiteModelList()", ( s, a, t ) => { Data( s ).WlModel = new(); Invalidate( s ); return null; } );
		r.Def( "void findClearWhiteClassList()", ( s, a, t ) => { Data( s ).WlClass = new(); Invalidate( s ); return null; } );

		// ---- results ----
		r.SetCost( 2 );

		r.Def( "void findAllowBlockedClasses(useHardcodedFilter)", ( s, a, t ) =>
		{
			Data( s ).FilterDefault = N( a[0] ) != 0 ? FilterDefaultWithoutClassBlocklist( s ) : FilterDefault( s );
			return null;
		} );

		r.Def( "entity findResult(index)", ( s, a, t ) =>
		{
			var list = Data( s ).List;
			double i = N( a[0] );
			return i >= 1 && i <= list.Count && i == Math.Floor( i ) ? Ref( s, list[(int)i - 1] ) : WireEntityRef.Null;
		}, "[nodiscard]" );

		r.Def( "entity findClosest(vector position)", ( s, a, t ) =>
		{
			var d = Data( s );
			IGameEntity? closest = null;
			double dist = double.PositiveInfinity;
			s.Prf += d.List.Count * 10;
			foreach ( var ent in d.List )
			{
				if ( !Valid( ent ) ) continue;
				double cur = (ent.GetPos() - V( a[0] )).Length;
				if ( cur < dist ) { closest = ent; dist = cur; }
			}
			return Ref( s, closest );
		}, "[nodiscard]" );

		r.Def( "array findToArray()", ( s, a, t ) =>
		{
			var tmp = new List<object?>();
			foreach ( var e in Data( s ).List ) tmp.Add( Ref( s, e ) );
			s.Prf += tmp.Count / 3.0;
			return tmp;
		}, "[nodiscard]" );

		r.Def( "entity find()", ( s, a, t ) => Data( s ).List.Count > 0 ? Ref( s, Data( s ).List[0] ) : WireEntityRef.Null, "[nodiscard]" );

		r.SetCost( 10 );

		r.Def( "number findSortByDistance(vector position)", ( s, a, t ) =>
		{
			var position = V( a[0] );
			var list = Data( s ).List;
			s.Prf += list.Count * 12;
			var dist = new Dictionary<IGameEntity, double>( list.Count );
			foreach ( var v in list ) dist[v] = v.IsValid ? Dot( position - v.GetPos(), position - v.GetPos() ) : double.PositiveInfinity;
			// table.sort is not stable; entities at equal distances may come out in any order
			var sorted = new List<IGameEntity>( list );
			var keys = new List<IGameEntity>( sorted );
			for ( int i = 1; i < keys.Count; i++ )
			{
				var x = keys[i];
				int j = i - 1;
				while ( j >= 0 && dist[x] < dist[keys[j]] ) { keys[j + 1] = keys[j]; j--; }
				keys[j + 1] = x;
			}
			list.Clear();
			list.AddRange( keys );
			return (double)list.Count;
		} );

		// ---- clipping ----
		r.SetCost( 5 );

		r.Def( "number findClipToClass(string class)", ( s, a, t ) => ClipText( s, a[0], Lua.Lower, ClassOf, true ) );
		r.Def( "number findClipFromClass(string class)", ( s, a, t ) => ClipText( s, a[0], x => x, ClassOf, false ) );
		r.Def( "number findClipToModel(string model)", ( s, a, t ) => ClipText( s, a[0], x => x, ModelOf, true ) );
		r.Def( "number findClipFromModel(string model)", ( s, a, t ) => ClipText( s, a[0], x => x, ModelOf, false ) );
		r.Def( "number findClipToName(string name)", ( s, a, t ) => ClipText( s, a[0], x => x, e => Lua.Lower( e.GetName() ), true ) );
		r.Def( "number findClipFromName(string name)", ( s, a, t ) => ClipText( s, a[0], x => x, e => Lua.Lower( e.GetName() ), false ) );

		r.Def( "number findClipToSphere(vector center, radius)", ( s, a, t ) =>
		{
			var center = V( a[0] ); double radius = N( a[1] );
			return ApplyClip( s, ent => Valid( ent ) && (center - ent.GetPos()).Length <= radius );
		} );

		r.Def( "number findClipFromSphere(vector center, radius)", ( s, a, t ) =>
		{
			var center = V( a[0] ); double radius = N( a[1] );
			return ApplyClip( s, ent => Valid( ent ) && (center - ent.GetPos()).Length > radius );
		} );

		r.Def( "number findClipToRegion(vector origin, vector perpendicular)", ( s, a, t ) =>
		{
			var origin = V( a[0] ); var perp = V( a[1] );
			double perpdot = Dot( perp, origin );
			return ApplyClip( s, ent => Valid( ent ) && perpdot < Dot( perp, ent.GetPos() ) );
		} );

		r.Def( "number findClipFromBox( vector min, vector max )", ( s, a, t ) =>
		{
			var (mn, mx) = Sanitize( V( a[0] ), V( a[1] ) );
			return ApplyClip( s, ent => !InRange( ent.GetPos(), mn, mx ) );
		} );

		r.Def( "number findClipToBox( vector min, vector max )", ( s, a, t ) =>
		{
			var (mn, mx) = Sanitize( V( a[0] ), V( a[1] ) );
			return ApplyClip( s, ent => InRange( ent.GetPos(), mn, mx ) );
		} );

		r.Def( "number findClipFromEntity( entity ent )", ( s, a, t ) =>
		{
			var ent = Resolve( a[0] );
			if ( !Valid( ent ) ) return -1.0;
			return ApplyClip( s, e2 => Valid( e2 ) && !ReferenceEquals( ent, e2 ) );
		} );

		r.Def( "number findClipFromEntities( array entities )", ( s, a, t ) =>
		{
			var lookup = Lookup( s, a[0] );
			return ApplyClip( s, e => Valid( e ) && !lookup.Contains( e ) );
		} );

		r.Def( "number findClipToEntity( entity ent )", ( s, a, t ) =>
		{
			var ent = Resolve( a[0] );
			if ( !Valid( ent ) ) return -1.0;
			return ApplyClip( s, e2 => Valid( e2 ) && ReferenceEquals( ent, e2 ) );
		} );

		r.Def( "number findClipToEntities( array entities )", ( s, a, t ) =>
		{
			var lookup = Lookup( s, a[0] );
			return ApplyClip( s, e => Valid( e ) && lookup.Contains( e ) );
		} );

		r.Def( "number findClipToPlayerProps( entity ply )", ( s, a, t ) =>
		{
			var ply = Resolve( a[0] );
			if ( !Valid( ply ) ) return -1.0;
			return ApplyClip( s, e => Valid( e ) && ReferenceEquals( GetOwner( s, e ), ply ) );
		} );

		r.Def( "number findClipFromPlayerProps( entity ply )", ( s, a, t ) =>
		{
			var ply = Resolve( a[0] );
			if ( !Valid( ply ) ) return -1.0;
			return ApplyClip( s, e => Valid( e ) && !ReferenceEquals( GetOwner( s, e ), ply ) );
		} );
	}
}
