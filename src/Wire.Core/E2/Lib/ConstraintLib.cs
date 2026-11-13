using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gates;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>
/// core/constraint.lua: constraints, parenting and the connected-entities walk with its filter keywords.
/// Order of pairs() over ent.Constraints / Inputs is unspecified in Lua; here constraints keep list order and wire
/// inputs are visited by declaration order.
/// </summary>
public static class ConstraintLib
{
	static string Caps( string text )
	{
		string c = text.Length == 0 ? "" : Lua.Upper( text.Substring( 0, 1 ) ) + Lua.Lower( text.Substring( 1 ) );
		if ( c == "Nocollide" ) return "NoCollide";
		if ( c == "Advballsocket" ) return "AdvBallsocket";
		return c;
	}

	static Dictionary<string, bool> BuildFilter( IReadOnlyList<object?> filters )
	{
		var lookup = new Dictionary<string, bool>();
		if ( filters.Count == 0 || (filters.Count == 1 && filters[0] is string f0 && f0 == "") )
		{
			lookup["Constraints"] = true; lookup["Parented"] = true; lookup["Wires"] = true;
			return lookup;
		}
		foreach ( var o in filters )
		{
			if ( o is not string filter ) continue;
			bool b = true;
			if ( filter.StartsWith( "-" ) || filter.StartsWith( "!" ) ) { b = false; filter = filter.Substring( 1 ); }
			filter = Caps( filter );
			if ( filter == "Constraint" ) filter = "Constraints";
			else if ( filter == "Parent" || filter == "Parents" ) filter = "Parented";
			else if ( filter == "Wire" ) filter = "Wires";
			if ( filter == "All" )
			{
				if ( b ) { lookup["Constraints"] = true; lookup["Parented"] = true; lookup["Wires"] = true; }
			}
			else lookup[filter] = b;
		}
		return lookup;
	}

	static bool CheckFilter( string type, Dictionary<string, bool> f )
	{
		if ( f.TryGetValue( "Constraints", out var all ) && all && !(f.TryGetValue( type, out var v ) && !v) ) return true;
		return f.TryGetValue( type, out var t ) && t;
	}

	static List<GameConstraint> GetTable( IGameEntity e, Dictionary<string, bool>? f )
	{
		var r = new List<GameConstraint>();
		foreach ( var c in e.GetConstraints() )
		{
			if ( !c.IsValid ) continue;
			if ( f != null && !CheckFilter( c.Type, f ) ) continue;
			r.Add( c );
		}
		return r;
	}

	static bool HasConstraints( IGameEntity e ) => GetTable( e, null ).Count > 0;

	static void Connected( E2Context s, IGameEntity? e, Dictionary<string, bool>? f, List<IGameEntity> result, HashSet<IGameEntity> added )
	{
		if ( Valid( e ) && !added.Contains( e! ) ) Walk( s, e!, f, result, added );
	}

	static void Walk( E2Context s, IGameEntity ent, Dictionary<string, bool>? f, List<IGameEntity> result, HashSet<IGameEntity> added )
	{
		result.Add( ent );
		added.Add( ent );
		if ( f != null )
		{
			if ( f.TryGetValue( "Parented", out var pa ) && pa )
			{
				Connected( s, ent.GetParent(), f, result, added );
				foreach ( var c in ent.GetChildren().ToList() ) Connected( s, c, f, result, added );
			}
			if ( f.TryGetValue( "Wires", out var wi ) && wi )
			{
				var game = Game( s );
				var node = game.NodeOf( ent );
				if ( node?.Inputs != null )
					foreach ( var i in node.Inputs.Values.OrderBy( x => x.Num ) )
						if ( i.Src != null ) Connected( s, game.EntityOf( i.Src ), f, result, added );
			}
		}
		foreach ( var con in ent.GetConstraints() )
		{
			if ( !con.IsValid ) continue;
			if ( f != null && !CheckFilter( con.Type, f ) ) continue;
			for ( int i = 0; i < 6; i++ ) Connected( s, con.Ents[i], f, result, added );
		}
	}

	static List<object?> Walked( E2Context s, IGameEntity e, Dictionary<string, bool>? f, bool dropFirst )
	{
		var result = new List<IGameEntity>();
		Walk( s, e, f, result, new HashSet<IGameEntity>() );
		if ( dropFirst ) result.RemoveAt( 0 );
		s.Prf += result.Count * 30;
		return result.Select( x => (object?)Ref( s, x ) ).ToList();
	}

	static object? Ent1or2( E2Context s, IGameEntity ent, GameConstraint? con )
	{
		if ( con == null ) return Ref( s, null );
		var e1 = con.Ents[0];
		if ( e1 == ent ) return Ref( s, con.Ents[1] );
		return Ref( s, e1 );
	}

	static object? Nth( E2Context s, IGameEntity ent, List<GameConstraint> list, double index )
	{
		long n = (long)Math.Floor( index );
		if ( n < 1 || n > list.Count ) return Ref( s, null );
		return Ent1or2( s, ent, list[(int)n - 1] );
	}

	static readonly Dictionary<string, bool> WeldFilter = new() { ["Weld"] = true };

	static IGameEntity? E( object? v ) => Resolve( v );

	public static void Register( E2Registry r )
	{
		r.SetCost( 20 );

		r.Def( "array entity:getConstraints()", ( s, a, t ) =>
		{
			var e = E( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", new List<object?>() );
			if ( !HasConstraints( e! ) ) return new List<object?>();
			return Walked( s, e!, null, true );
		}, "[deprecated, nodiscard]" );

		r.Def( "array entity:getConnectedEntities(...filters)", ( s, a, t ) =>
		{
			var e = E( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", new List<object?>() );
			return Walked( s, e!, BuildFilter( a.Skip( 1 ).ToList() ), false );
		}, "[nodiscard]" );

		r.Def( "array entity:getConnectedEntities(array filters)", ( s, a, t ) =>
		{
			var e = E( a[0] );
			if ( !Valid( e ) ) return new List<object?>();
			return Walked( s, e!, BuildFilter( (List<object?>)a[1]! ), false );
		} );

		r.SetCost( 5 );

		r.Def( "number entity:hasConstraints()", ( s, a, t ) =>
		{
			var e = E( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", 0.0 );
			return (double)GetTable( e!, null ).Count;
		} );

		r.Def( "number entity:hasConstraints(string constraintType)", ( s, a, t ) =>
		{
			var e = E( a[0] );
			if ( !Valid( e ) ) return 0.0;
			return (double)GetTable( e!, BuildFilter( new object?[] { a[1] } ) ).Count;
		} );

		r.Def( "number entity:isConstrained()", ( s, a, t ) =>
		{
			var e = E( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", 0.0 );
			return HasConstraints( e! ) ? 1.0 : 0.0;
		} );

		E2Fn Con( Func<E2Context, IGameEntity, object?[], object?> body )
			=> ( s, a, t ) =>
			{
				var e = E( a[0] );
				if ( !Valid( e ) ) return s.Throw<object?>( "Invalid entity!", Ref( s, null ) );
				if ( !HasConstraints( e! ) ) return Ref( s, null );
				return body( s, e!, a );
			};

		r.Def( "entity entity:isWeldedTo()", Con( ( s, e, a ) => Ent1or2( s, e, GetTable( e, WeldFilter ).FirstOrDefault() ) ) );
		r.Def( "entity entity:isWeldedTo(index)", Con( ( s, e, a ) => Nth( s, e, GetTable( e, WeldFilter ), (double)a[1]! ) ) );
		r.Def( "entity entity:isConstrainedTo()", Con( ( s, e, a ) => Nth( s, e, GetTable( e, null ), 1 ) ) );
		r.Def( "entity entity:isConstrainedTo(index)", Con( ( s, e, a ) => Nth( s, e, GetTable( e, null ), (double)a[1]! ) ) );
		r.Def( "entity entity:isConstrainedTo(string constraintType)", Con( ( s, e, a )
			=> Ent1or2( s, e, GetTable( e, BuildFilter( new object?[] { a[1] } ) ).FirstOrDefault() ) ) );
		r.Def( "entity entity:isConstrainedTo(string constraintType, index)", Con( ( s, e, a )
			=> Nth( s, e, GetTable( e, BuildFilter( new object?[] { a[1] } ) ), (double)a[2]! ) ) );

		r.Def( "entity entity:parent()", ( s, a, t ) =>
		{
			var e = E( a[0] );
			if ( !Valid( e ) ) return s.Throw<object?>( "Invalid entity!", Ref( s, null ) );
			return Ref( s, e!.GetParent() );
		} );

		r.Def( "bone entity:parentBone()", ( s, a, t ) =>
		{
			var e = E( a[0] );
			if ( !Valid( e ) ) return null;
			var p = e!.GetParent();
			if ( !Valid( p ) ) return null;
			return BoneLib.GetBone( s, p!, e.GetParentPhysNum() );
		} );

		r.SetCost( 20 );

		r.Def( "array entity:children()", ( s, a, t ) =>
		{
			var e = E( a[0] );
			if ( !Valid( e ) ) return new List<object?>();
			return e!.GetChildren().Select( x => (object?)Ref( s, x ) ).ToList();
		} );
	}
}
