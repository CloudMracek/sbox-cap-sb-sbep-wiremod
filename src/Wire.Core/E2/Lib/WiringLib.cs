using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>
/// custom/wiring.lua: createWire / deleteWire between entities' ports, port lists, wirelinks and the LinkEnt family. An entity's ports
/// are those of the wire node the game layer attaches to it.
/// </summary>
public static class WiringLib
{
	static readonly string[] ValidWireMat = { "cable/rope", "cable/cable2", "cable/xbeam", "cable/redlaser", "cable/blue_elec", "cable/physbeam", "cable/hydra", "arrowire/arrowire", "arrowire/arrowire2" };

	static WireNode? NodeOf( E2Context s, IGameEntity e ) => Game( s ).NodeOf( e );

	/// <summary>The shared body of both createWire forms after the validity checks; returns false when the Lua returns 0.</summary>
	static bool Connect( E2Context s, WireNode thisNode, WireNode other, string inputname, string outputname, string? mat, double width, Vec3 color )
	{
		if ( thisNode.Inputs == null || other.Outputs == null ) return false;
		if ( inputname == "" || outputname == "" ) return false;
		if ( !thisNode.Inputs.TryGetValue( inputname, out var input ) || !other.Outputs.ContainsKey( outputname ) ) return false;
		if ( input.Src != null && input.SrcId == outputname && ReferenceEquals( input.Src, other ) ) return false;

		if ( mat != null && !ValidWireMat.Contains( mat ) )
		{
			if ( ValidWireMat.Contains( "cable/" + mat ) ) mat = "cable/" + mat;
			else if ( ValidWireMat.Contains( "arrowire/" + mat ) ) mat = "arrowire/" + mat;
			else return false;
		}

		var chip = s.Entity as E2Chip;
		bool old = chip?.SuppressTrigger ?? false;
		if ( chip != null ) chip.SuppressTrigger = true;
		try
		{
			if ( WireLib.Link( thisNode, inputname, other, outputname ) == null && thisNode.Inputs.TryGetValue( inputname, out var linked ) )
			{
				linked.Material = mat ?? "cable/rope";
				linked.Color = new WireColor( (int)color.X, (int)color.Y, (int)color.Z, 255 );
				linked.Width = width;
			}
		}
		finally { if ( chip != null ) chip.SuppressTrigger = old; }
		return true;
	}

	static double B( bool v ) => v ? 1.0 : 0.0;

	public static void Register( E2Registry r )
	{
		r.RegisterExtension( "wiring", false );
		r.SetCost( 30 );

		r.Def( "number entity:createWire(entity ent2, string inputname, string outputname)", ( s, a, t ) =>
		{
			var e1 = Resolve( a[0] ); var e2 = Resolve( a[1] );
			if ( !Valid( e1 ) || !Valid( e2 ) ) return 0.0;
			if ( !IsOwner( s, e1 ) || !IsOwner( s, e2 ) ) return 0.0;
			var n1 = NodeOf( s, e1! ); var n2 = NodeOf( s, e2! );
			if ( n1 == null || n2 == null ) return 0.0;
			return B( Connect( s, n1, n2, (string)a[2]!, (string)a[3]!, null, 0, new Vec3( 255, 255, 255 ) ) );
		} );

		r.Def( "number entity:createWire(entity ent2, string inputname, string outputname, width, vector color, string mat)", ( s, a, t ) =>
		{
			var e1 = Resolve( a[0] ); var e2 = Resolve( a[1] );
			if ( !Valid( e1 ) || !Valid( e2 ) ) return s.Throw( "One or more invalid entities in createWire!", 0.0 );
			if ( !IsOwner( s, e1 ) || !IsOwner( s, e2 ) ) return s.Throw( "You do not own one or more of these entities!", 0.0 );
			var n1 = NodeOf( s, e1! ); var n2 = NodeOf( s, e2! );
			if ( n1 == null || n2 == null ) return 0.0;
			return B( Connect( s, n1, n2, (string)a[2]!, (string)a[3]!, (string)a[6]!, (double)a[4]!, (Vec3)a[5]! ) );
		} );

		r.Def( "number entity:deleteWire(string inputname)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", 0.0 );
			if ( !IsOwner( s, e ) ) return s.Throw( "You do not own this entity!", 0.0 );
			var n = NodeOf( s, e! );
			var name = (string)a[1]!;
			if ( name == "" || n?.Inputs == null || !n.Inputs.TryGetValue( name, out var input ) || input.Src == null ) return s.Throw( "Invalid inputname!", 0.0 );
			var chip = s.Entity as E2Chip;
			bool old = chip?.SuppressTrigger ?? false;
			if ( chip != null ) chip.SuppressTrigger = true;
			try { WireLib.LinkClear( n, name ); }
			finally { if ( chip != null ) chip.SuppressTrigger = old; }
			return 1.0;
		} );

		r.SetCost( 10 );

		r.Def( "array entity:getWireInputs()", ( s, a, t ) => Names( s, a[0], true ) );
		r.Def( "array entity:getWireOutputs()", ( s, a, t ) => Names( s, a[0], false ) );

		r.SetCost( 5 );

		r.Def( "wirelink entity:wirelink()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw<object?>( "Invalid entity!", null );
			if ( !IsOwner( s, e ) ) return s.Throw<object?>( "You do not own this entity!", null );
			return NodeOf( s, e! );
		} );

		r.Def( "wirelink entity:createWirelink()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw<object?>( "Invalid entity!", null );
			if ( !IsOwner( s, e ) ) return s.Throw<object?>( "You do not own this entity!", null );
			var n = NodeOf( s, e! );
			if ( n != null && n.Outputs?.ContainsKey( "wirelink" ) != true )
			{
				// WireLib.CreateWirelinkOutput(ply, ent, {true}): adds a "wirelink" output that carries the entity itself
				var names = (n.Outputs ?? new()).Values.OrderBy( p => p.Num ).Select( p => p.Name + " (" + p.Type + ")" ).ToList();
				var types = (n.Outputs ?? new()).Values.OrderBy( p => p.Num ).Select( p => p.Type ).ToList();
				names.Add( "wirelink" ); types.Add( WireTypes.Wirelink );
				WireLib.AdjustOutputs( n, names.Select( x => x.Split( ' ' )[0] ).ToList(), types );
				WireLib.TriggerOutput( n, "wirelink", n );
			}
			return n;
		} );

		r.SetCost( 10 );

		r.Def( "number entity:linkTo(entity ent2)", ( s, a, t ) =>
		{
			var e1 = Resolve( a[0] ); var e2 = Resolve( a[1] );
			if ( !Valid( e1 ) || !Valid( e2 ) ) return s.Throw( "Invalid Entity!", 0.0 );
			if ( !IsOwner( s, e1 ) || !IsOwner( s, e2 ) ) return s.Throw( "You do not own this entity", 0.0 );
			if ( NodeOf( s, e1! ) is not IE2Linkable l || l.E2Link( e2! ) is not { } ok ) return s.Throw( "Entity can't be linked", 0.0 );
			return B( ok );
		} );

		r.Def( "number entity:unlinkFrom(entity ent2)", ( s, a, t ) =>
		{
			var e1 = Resolve( a[0] ); var e2 = Resolve( a[1] );
			if ( !Valid( e1 ) || !Valid( e2 ) ) return s.Throw( "Invalid Entity!", 0.0 );
			if ( !IsOwner( s, e1 ) || !IsOwner( s, e2 ) ) return s.Throw( "You do not own this entity", 0.0 );
			if ( NodeOf( s, e1! ) is not IE2Linkable l || l.E2Unlink( e2! ) is not { } ok ) return s.Throw( "Entity can't be unlinked", 0.0 );
			return B( ok );
		} );

		r.Def( "void entity:clearLinks()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw<object?>( "Invalid Entity!", null );
			if ( !IsOwner( s, e ) ) return s.Throw<object?>( "You do not own this entity!", null );
			if ( NodeOf( s, e! ) is IE2Linkable l && l.E2Clear() ) return null;
			s.Throw<object?>( "Entity links cannot be cleared!", null );
			return null;
		} );
	}

	static object? Names( E2Context s, object? ent, bool inputs )
	{
		var e = Resolve( ent );
		if ( !Valid( e ) ) return s.Throw<object?>( "Invalid entity!", new List<object?>() );
		if ( !IsOwner( s, e ) ) return s.Throw<object?>( "You do not own this entity!", new List<object?>() );
		var ret = new List<object?>();
		var n = NodeOf( s, e! );
		IEnumerable<string>? keys = inputs ? n?.Inputs?.Keys : n?.Outputs?.Keys;
		if ( keys != null ) foreach ( var k in keys ) if ( k != "" ) ret.Add( k );
		return ret;
	}
}
