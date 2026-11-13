using System;
using System.Collections.Generic;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>
/// core/ranger.lua: ray, hull and entity-shaped traces with per-chip flags and filter; the ranger value is a
/// <see cref="TraceResult"/>. <c>ranger:bone()</c> lives in BoneLib (it needs the bone type).
/// <para>
/// Flags, as upstream, reset after every ranger call and every execution unless rangerPersist is set. The lists of
/// <c>rangerFlags()</c> follow Lua's pairs() order, which is hash order upstream and unspecified: here i, w, e, z, v.
/// </para>
/// </summary>
public static class RangerLib
{
	// MASK_* / CONTENTS_* the ranger uses
	const int MaskWater = 16432, ContentsSolid = 1, MaskNpcWorldStatic = 131083;

	sealed class Data
	{
		public bool Persist, DefaultZero, IgnoreWorld, Water, Entities, Whitelist;
		public List<IGameEntity> Filter = new();
		public HashSet<IGameEntity> Lookup = new( RefEq.Instance );
	}

	sealed class RefEq : IEqualityComparer<IGameEntity>
	{
		public static readonly RefEq Instance = new();
		public bool Equals( IGameEntity? x, IGameEntity? y ) => ReferenceEquals( x, y );
		public int GetHashCode( IGameEntity o ) => o.EntIndex;
	}

	static Data D( E2Context s ) => (Data)s.Data["ranger"]!;

	static void Reset( E2Context s )
	{
		var d = D( s );
		d.DefaultZero = false; d.IgnoreWorld = false; d.Water = false; d.Entities = true; d.Whitelist = false;
		d.Filter = new(); d.Lookup = new( RefEq.Instance );
	}

	static bool IsError( Vec3 p ) => double.IsNaN( p.X ) || double.IsInfinity( p.X ) || double.IsNaN( p.Y ) || double.IsInfinity( p.Y )
		|| double.IsNaN( p.Z ) || double.IsInfinity( p.Z );

	static void AddDefault( E2Context s, IGameEntity? ent )
	{
		var d = D( s );
		if ( ent != null && d.Filter.Count < 1 && !d.Whitelist && !d.Lookup.Contains( ent ) ) { d.Filter.Add( ent ); d.Lookup.Add( ent ); }
	}

	static Vec3 Normalized( Vec3 v ) { double l = v.Length; return l == 0 ? Vec3.Zero : v / l; }

	static double Clamp( double x ) => x < -16384 ? -16384 : x > 16384 ? 16384 : x;
	static Vec3 ClampPos( Vec3 v ) => new( Clamp( v.X ), Clamp( v.Y ), Clamp( v.Z ) );

	static TraceResult Closer( TraceResult a, TraceResult b )
	{
		if ( !a.Hit ) return b;
		if ( !b.Hit ) return a;
		return a.Fraction < b.Fraction ? a : b;
	}

	/// <summary>The local ranger(): type 0 skew, 1 angles, 2 two points, 3 point + direction.</summary>
	static TraceResult? Ranger( E2Context s, int type, double range, object? p1, object? p2, int? hull = null, Vec3 mins = default, Vec3 maxs = default,
		IGameEntity? traceEntity = null )
	{
		var d = D( s );
		var chip = ChipEntity( s );
		var game = Game( s );

		bool defaultZero = d.DefaultZero, ignoreWorld = d.IgnoreWorld, water = d.Water, entities = d.Entities, whitelist = d.Whitelist;
		AddDefault( s, traceEntity ?? chip );
		var filter = d.Filter;
		if ( !d.Persist ) Reset( s );

		bool entitiesAndWater = false;
		bool traceIgnoreWorld = false;
		int? mask = null;
		if ( entities )
		{
			if ( ignoreWorld ) { if ( water ) entitiesAndWater = true; else traceIgnoreWorld = true; }
			else if ( water ) mask = -1;
		}
		else
		{
			if ( ignoreWorld ) mask = water ? MaskWater : 0;
			else mask = water ? (MaskWater | ContentsSolid) : MaskNpcWorldStatic;
		}

		Vec3 start, end;
		if ( type == 2 )
		{
			start = (Vec3)p1!; end = (Vec3)p2!;
		}
		else if ( type == 3 )
		{
			start = (Vec3)p1!;
			end = start + Normalized( (Vec3)p2! ) * range;
		}
		else
		{
			start = chip?.GetPos() ?? Vec3.Zero;
			double a = (double)p1!, b = (double)p2!;
			Vec3 Local( Vec3 v ) => chip != null ? chip.LocalToWorld( v ) : v;
			if ( type == 1 && (a != 0 || b != 0) )
			{
				double r1 = a * Math.PI / 180, r2 = (b + 270) * Math.PI / 180;
				double zoff = -Math.Cos( r1 ) * range;
				double yoff = Math.Sin( r1 ) * range;
				double xoff = Math.Cos( r2 ) * zoff;
				zoff = Math.Sin( r2 ) * zoff;
				end = Local( new Vec3( xoff, yoff, zoff ) );
			}
			else if ( type == 0 && (a != 0 || b != 0) )
			{
				end = Local( Normalized( new Vec3( b, -a, 1 ) ) * range );
			}
			else
			{
				end = start + (chip?.GetUp() ?? new Vec3( 0, 0, 1 )) * range;
			}
		}

		if ( IsError( start ) || IsError( end ) ) return null;

		Vec3 tmins = default, tmaxs = default;
		bool isHull = false;
		if ( !Valid( traceEntity ) && hull != null )
		{
			isHull = true;
			if ( hull == 1 ) { tmins = mins / 2 * -1; tmaxs = mins / 2; }
			else if ( hull == 2 ) { tmins = mins; tmaxs = maxs; }

			if ( !entities )
			{
				tmins = ClampPos( tmins ); tmaxs = ClampPos( tmaxs );
				s.Prf += (tmins - tmaxs).Length * 0.5;
			}
			if ( IsError( tmins ) || IsError( tmaxs ) ) return null;
			// OrderVectors: a max below the min would hang the engine
			var lo = new Vec3( Math.Min( tmins.X, tmaxs.X ), Math.Min( tmins.Y, tmaxs.Y ), Math.Min( tmins.Z, tmaxs.Z ) );
			var hi = new Vec3( Math.Max( tmins.X, tmaxs.X ), Math.Max( tmins.Y, tmaxs.Y ), Math.Max( tmins.Z, tmaxs.Z ) );
			tmins = lo; tmaxs = hi;
		}

		TraceData Make( bool ignore, int? m ) => new()
		{
			Start = start, EndPos = end, Mins = tmins, Maxs = tmaxs, Filter = filter, Whitelist = whitelist, IgnoreWorld = ignore, Mask = m,
		};

		TraceResult One( TraceData td ) => Valid( traceEntity ) ? game.TraceEntity( td, traceEntity! ) : isHull ? game.TraceHull( td ) : game.TraceLine( td );

		TraceResult trace;
		if ( entitiesAndWater )
		{
			var t1 = One( Make( true, null ) );
			var t2 = One( Make( false, MaskWater ) );
			trace = Closer( t1, t2 );
		}
		else
		{
			trace = One( Make( traceIgnoreWorld, mask ) );
		}

		if ( defaultZero && !trace.Hit ) { trace.Fraction = 0; trace.HitPos = start; }
		trace.RealStartPos = start;
		return trace;
	}

	static readonly Dictionary<double, string> MatNames = new()
	{
		[65] = "antlion", [66] = "bloodyflesh", [67] = "concrete", [68] = "dirt", [69] = "eggshell", [70] = "flesh", [71] = "grate",
		[72] = "alienflesh", [73] = "clip", [74] = "snow", [76] = "plastic", [77] = "metal", [78] = "sand", [79] = "foliage",
		[80] = "computer", [83] = "slosh", [84] = "tile", [85] = "grass", [86] = "vent", [87] = "wood", [88] = "default",
		[89] = "glass", [90] = "warpshield",
	};

	static readonly Dictionary<double, string> HitGroupNames = new()
	{
		[0] = "generic", [1] = "head", [2] = "chest", [3] = "stomach", [4] = "leftarm", [5] = "rightarm", [6] = "leftleg",
		[7] = "rightleg", [10] = "gear",
	};

	static Vec3 V( object? v ) => (Vec3)v!;
	static double N( object? v ) => (double)v!;
	static string S( object? v ) => (string)v!;
	static object Num( bool b ) => b ? 1.0 : 0.0;

	/// <summary>Reads a field of a ranger: throws "Invalid ranger!" (E2 error) for nil.</summary>
	static E2Fn MethodF<T>( T bad, Func<TraceResult, T> f )
		=> ( s, a, t ) => a[0] is TraceResult tr ? f( tr )! : s.Throw( "Invalid ranger!", bad );

	static Vec3 Real( TraceResult tr ) => tr.RealStartPos ?? throw new E2InternalException( "attempt to index field 'RealStartPos' (a nil value)" );

	public static void Register( E2Registry r )
	{
		r.SetCost( 1 );
		r.Def( "number operator_is(ranger this)", ( s, a, t ) => a[0] != null ? 1.0 : 0.0 );

		r.RegisterExtension( "ranger", true );

		r.RegisterCallback( "construct", s => { s.Data["ranger"] = new Data { Persist = false }; return null; } );
		r.RegisterCallback( "preexecute", s => { if ( !D( s ).Persist ) Reset( s ); return null; } );

		r.Def( "void rangerPersist(persist)", ( s, a, t ) => { D( s ).Persist = N( a[0] ) != 0; return null; } );
		r.Def( "void rangerReset()", ( s, a, t ) => { Reset( s ); return null; } );

		r.Def( "string rangerFlags()", ( s, a, t ) =>
		{
			var d = D( s );
			string ret = "";
			if ( d.IgnoreWorld ) ret += "i";
			if ( d.Water ) ret += "w";
			if ( d.Entities ) ret += "e";
			if ( d.DefaultZero ) ret += "z";
			if ( d.Whitelist ) ret += "v";
			return ret;
		} );

		r.Def( "void rangerFlags(string flags)", ( s, a, t ) =>
		{
			var f = Lua.Lower( S( a[0] ) );
			var d = D( s );
			d.IgnoreWorld = f.Contains( 'i' ); d.Water = f.Contains( 'w' ); d.Entities = f.Contains( 'e' );
			d.DefaultZero = f.Contains( 'z' ); d.Whitelist = f.Contains( 'v' );
			return null;
		} );

		r.Def( "void rangerHitWater(hitwater)", ( s, a, t ) => { D( s ).Water = N( a[0] ) != 0; return null; } );
		r.Def( "void rangerHitEntities(hitentities)", ( s, a, t ) => { D( s ).Entities = N( a[0] ) != 0; return null; } );
		r.Def( "void rangerIgnoreWorld(ignoreworld)", ( s, a, t ) => { D( s ).IgnoreWorld = N( a[0] ) != 0; return null; } );
		r.Def( "void rangerDefaultZero(defaultzero)", ( s, a, t ) => { D( s ).DefaultZero = N( a[0] ) != 0; return null; } );
		r.Def( "void rangerWhitelist(whitelistmode)", ( s, a, t ) => { D( s ).Whitelist = N( a[0] ) != 0; return null; } );

		r.SetCost( 10 );
		r.Def( "void rangerFilter(entity ent)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			var d = D( s );
			if ( Valid( e ) && !d.Lookup.Contains( e! ) ) { d.Filter.Add( e! ); d.Lookup.Add( e! ); }
			return null;
		} );

		r.SetCost( 1 );
		r.Def( "void rangerFilter(array filter)", ( s, a, t ) =>
		{
			var d = D( s );
			var list = (List<object?>)a[0]!;
			foreach ( var v in list )
			{
				if ( v == null ) break; // ipairs stops at nil
				var e = Resolve( v );
				if ( Valid( e ) && !d.Lookup.Contains( e! ) ) { d.Filter.Add( e! ); d.Lookup.Add( e! ); }
			}
			s.Prf += list.Count * 10;
			return null;
		} );

		r.Def( "ranger noranger()", ( s, a, t ) => null );

		r.SetCost( 20 );
		r.Def( "ranger entity:eyeTrace()", ( s, a, t ) =>
		{
			if ( Resolve( a[0] ) is not IGamePlayer p || !p.IsValid ) return null;
			var ret = p.GetEyeTraceNoCursor();
			ret.RealStartPos = p.GetShootPos();
			return ret;
		} );

		r.Def( "ranger entity:eyeTraceCursor()", ( s, a, t ) =>
		{
			if ( Resolve( a[0] ) is not IGamePlayer p || !p.IsValid ) return null;
			var ret = p.GetEyeTrace();
			ret.RealStartPos = p.GetShootPos();
			return ret;
		} );

		r.Def( "ranger ranger(distance)", ( s, a, t ) => Ranger( s, 0, N( a[0] ), 0.0, 0.0 ) );
		r.Def( "ranger ranger(distance, xskew, yskew)", ( s, a, t ) => Ranger( s, 0, N( a[0] ), N( a[1] ), N( a[2] ) ) );
		r.Def( "ranger ranger(entity ent, distance)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) || e!.IsWorld() ) return null;
			AddDefault( s, e );
			return Ranger( s, 3, N( a[1] ), e.GetPos(), e.GetUp() );
		} );
		r.Def( "ranger rangerAngle(distance, xangle, yangle)", ( s, a, t ) => Ranger( s, 1, N( a[0] ), N( a[1] ), N( a[2] ) ) );
		r.Def( "ranger rangerOffset(vector from, vector to)", ( s, a, t ) => Ranger( s, 2, 0, V( a[0] ), V( a[1] ) ) );
		r.Def( "ranger rangerOffset(distance, vector from, vector direction)", ( s, a, t ) => Ranger( s, 3, N( a[0] ), V( a[1] ), V( a[2] ) ) );

		r.SetCost( 2 );
		r.Def( "number ranger:distance()", MethodF( 0.0, tr => ((tr.StartSolid ? Real( tr ) : tr.StartPos) - tr.HitPos).Length ) );
		r.Def( "vector ranger:position()", MethodF( Vec3.Zero, tr => tr.StartSolid ? tr.StartPos : tr.HitPos ) );
		r.Def( "vector ranger:pos()", MethodF( Vec3.Zero, tr => tr.HitPos ) );
		r.Def( "entity ranger:entity()", ( s, a, t ) => a[0] is TraceResult tr ? Ref( s, tr.Entity ) : s.Throw( "Invalid ranger!", WireEntityRef.Null ) );
		r.Def( "number ranger:hit()", MethodF( 0.0, tr => tr.Hit ? 1.0 : 0.0 ) );
		r.Def( "vector ranger:hitNormal()", MethodF( Vec3.Zero, tr => tr.HitNormal ) );
		r.Def( "number ranger:fraction()", MethodF( 0.0, tr => tr.Fraction ) );
		r.Def( "number ranger:hitWorld()", MethodF( 0.0, tr => tr.HitWorld ? 1.0 : 0.0 ) );
		r.Def( "number ranger:hitSky()", MethodF( 0.0, tr => tr.HitSky ? 1.0 : 0.0 ) );
		r.Def( "vector ranger:positionLeftSolid()", MethodF( Vec3.Zero, tr => tr.StartPos ) );
		r.Def( "number ranger:distanceLeftSolid()", MethodF( 0.0, tr => (Real( tr ) - tr.StartPos).Length ) );
		r.Def( "number ranger:fractionLeftSolid()", MethodF( 0.0, tr => tr.FractionLeftSolid ) );
		r.Def( "number ranger:startSolid()", MethodF( 0.0, tr => tr.StartSolid ? 1.0 : 0.0 ) );
		r.Def( "string ranger:matType()", MethodF( "", tr => MatNames.TryGetValue( tr.MatType, out var n ) ? n : "" ) );
		r.Def( "string ranger:hitGroup()", MethodF( "", tr => HitGroupNames.TryGetValue( tr.HitGroup, out var n ) ? n : "" ) );
		r.Def( "string ranger:hitTexture()", MethodF( "", tr => tr.HitTexture ?? "" ) );

		r.Def( "table ranger:toTable()", ( s, a, t ) =>
		{
			var ret = new E2Table();
			if ( a[0] is not TraceResult tr ) return s.Throw( "Invalid ranger!", ret );
			int size = 0;
			void Put( string k, string type, object v ) { ret.S[k] = v; ret.STypes[k] = type; size++; }
			Put( "FractionLeftSolid", "n", tr.FractionLeftSolid );
			Put( "HitNonWorld", "n", tr.HitNonWorld ? 1.0 : 0.0 );
			Put( "Fraction", "n", tr.Fraction );
			Put( "Entity", "e", Ref( s, tr.Entity ) );
			Put( "HitNoDraw", "n", tr.HitNoDraw ? 1.0 : 0.0 );
			Put( "HitSky", "n", tr.HitSky ? 1.0 : 0.0 );
			Put( "HitPos", "v", tr.HitPos );
			Put( "StartSolid", "n", tr.StartSolid ? 1.0 : 0.0 );
			Put( "HitWorld", "n", tr.HitWorld ? 1.0 : 0.0 );
			Put( "HitGroup", "n", tr.HitGroup );
			Put( "HitNormal", "v", tr.HitNormal );
			Put( "HitBox", "n", tr.HitBox );
			Put( "Normal", "v", tr.Normal );
			Put( "Hit", "n", tr.Hit ? 1.0 : 0.0 );
			Put( "MatType", "n", tr.MatType );
			Put( "StartPos", "v", tr.StartPos );
			Put( "PhysicsBone", "n", tr.PhysicsBone );
			if ( tr.RealStartPos is { } rs ) Put( "RealStartPos", "v", rs );
			Put( "HitTexture", "s", tr.HitTexture ?? "" );
			ret.Size = size;
			return ret;
		} );

		// ---- hull traces ----
		r.SetCost( 20 );
		r.Def( "ranger rangerHull( number distance, vector size )", ( s, a, t ) => Ranger( s, 0, N( a[0] ), 0.0, 0.0, 1, V( a[1] ) ) );
		r.Def( "ranger rangerHull(distance, vector mins, vector maxs)", ( s, a, t ) => Ranger( s, 0, N( a[0] ), 0.0, 0.0, 2, V( a[1] ), V( a[2] ) ) );
		r.Def( "ranger rangerHull(distance, xskew, yskew, vector size)", ( s, a, t ) => Ranger( s, 0, N( a[0] ), N( a[1] ), N( a[2] ), 1, V( a[3] ) ) );
		r.Def( "ranger rangerHull(distance, xskew, yskew, vector mins, vector maxs)", ( s, a, t ) => Ranger( s, 0, N( a[0] ), N( a[1] ), N( a[2] ), 2, V( a[3] ), V( a[4] ) ) );
		r.Def( "ranger rangerAngleHull(distance, xangle, yangle, vector size)", ( s, a, t ) => Ranger( s, 1, N( a[0] ), N( a[1] ), N( a[2] ), 1, V( a[3] ) ) );
		r.Def( "ranger rangerAngleHull(distance, xangle, yangle, vector mins, vector maxs)", ( s, a, t ) => Ranger( s, 1, N( a[0] ), N( a[1] ), N( a[2] ), 2, V( a[3] ), V( a[4] ) ) );
		r.Def( "ranger rangerOffsetHull( vector startpos, vector endpos, vector size )", ( s, a, t ) => Ranger( s, 2, 0, V( a[0] ), V( a[1] ), 1, V( a[2] ) ) );
		r.Def( "ranger rangerOffsetHull( vector startpos, vector endpos, vector mins, vector maxs )", ( s, a, t ) => Ranger( s, 2, 0, V( a[0] ), V( a[1] ), 2, V( a[2] ), V( a[3] ) ) );
		r.Def( "ranger rangerOffsetHull( number distance, vector startpos, vector direction, vector size )", ( s, a, t ) => Ranger( s, 3, N( a[0] ), V( a[1] ), V( a[2] ), 1, V( a[3] ) ) );
		r.Def( "ranger rangerOffsetHull( number distance, vector startpos, vector direction, vector mins, vector maxs )", ( s, a, t ) => Ranger( s, 3, N( a[0] ), V( a[1] ), V( a[2] ), 2, V( a[3] ), V( a[4] ) ) );
		r.Def( "ranger rangerOffsetHull(entity ent, vector from, vector to)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) || e!.IsWorld() ) return s.Throw<object?>( "Invalid entity!", null );
			return Ranger( s, 2, 0, V( a[1] ), V( a[2] ), 0, default, default, e );
		} );
	}
}
