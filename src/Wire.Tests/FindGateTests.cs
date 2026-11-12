using System.Collections.Generic;
using Wire.Gates;
using Xunit;

namespace Wire.Tests;

public class FindGateTests
{
	static string Lbl( string key, Dictionary<string, object> o, params object?[] a ) => GateActions.Get( key )!.Label!( o, a! );

	static FakeEntity At( int id, string cls, double x, double y, double z ) => new( id, cls ) { Pos = new Vec3( x, y, z ) };

	static List<object> Found( GateHarness h ) => (List<object>)h.Out( "Entities" );

	static void Run( GateHarness h, double t )
	{
		h.World.SetTime( t );
		h.Gate.CalcOutput();
	}

	[Fact]
	public void Category() => Assert.Equal( "Find", GateActions.Get( "find_incone" )!.Group );

	[Fact]
	public void Cone()
	{
		var w = new FakeWorld();
		var ahead = At( 1, "prop_physics", 100, 10, 0 );     // ~5.7 degrees off axis
		var side = At( 2, "prop_physics", 100, 150, 0 );     // ~56 degrees: outside 45
		var spawn = At( 3, "info_player_start", 100, 0, 0 ); // forbidden class
		var npc = At( 4, "npc_combine_s", 50, -20, 0 );
		var ignored = At( 5, "prop_physics", 80, 0, 0 );
		var gone = At( 6, "prop_physics", 90, 0, 0 );
		gone.IsValid = false;
		w.Found.AddRange( new IGameEntity[] { ahead, side, spawn, npc, ignored, gone } );

		var h = new GateHarness( "find_incone", w )
			.Set( "Position", new Vec3( 0, 0, 0 ) ).Set( "Direction", new Vec3( 5, 0, 0 ) )
			.Set( "Ignore", new List<object> { WireEntityRef.Of( ignored ) } );
		// Clk 0: nothing happens.
		Run( h, 1 );
		Assert.Empty( Found( h ) );
		Assert.Null( w.LastFind );

		h.Set( "Clk", 1.0 );
		Run( h, 1 );
		// Length 0 -> 1024, degrees 0 -> 45.
		Assert.Equal( 1024, w.LastFind!.Value.R );
		Assert.Equal( new object[] { WireEntityRef.Of( ahead ), WireEntityRef.Of( npc ) }, Found( h ) );
		Assert.Equal( 2.0, h.N( "Count" ) );

		// Filter is a lowercased Lua pattern on the class.
		w.Found.Add( At( 7, "PROP_Physics_multiplayer", 100, 0, 0 ) );
		h.Set( "Filter", "^prop_" ).Set( "Degrees", 80.0 ).Set( "Length", 300.0 );
		Run( h, 1.5 ); // within FIND_RATE of the last search: held
		Assert.Equal( 2.0, h.N( "Count" ) );
		Run( h, 2 );
		Assert.Equal( 300, w.LastFind!.Value.R );
		Assert.Equal( new object[] { WireEntityRef.Of( ahead ), WireEntityRef.Of( side ), WireEntityRef.Of( w.Found[6] ) }, Found( h ) );

		// A malformed pattern matches nothing instead of erroring.
		h.Set( "Filter", "prop_[" );
		Run( h, 3 );
		Assert.Equal( 0.0, h.N( "Count" ) );
	}

	[Fact]
	public void Box()
	{
		var w = new FakeWorld();
		var a = At( 1, "prop_physics", 0, 0, 0 );
		var b = At( 2, "gmod_ghost", 0, 0, 0 );
		var c = At( 3, "gmod_wire_gate", 0, 0, 0 );
		w.Found.AddRange( new IGameEntity[] { a, b, c } );
		var h = new GateHarness( "find_inbox", w )
			.Set( "Clk", 1.0 ).Set( "Min", new Vec3( 10, -5, 3 ) ).Set( "Max", new Vec3( -10, 5, -3 ) ).Set( "Filter", "wire" );
		Run( h, 1 );
		// Min/Max are sorted per component.
		Assert.Equal( new Vec3( -10, -5, -3 ), w.LastFind!.Value.A );
		Assert.Equal( new Vec3( 10, 5, 3 ), w.LastFind.Value.B );
		Assert.Equal( new object[] { WireEntityRef.Of( c ) }, Found( h ) );
		Assert.Equal( 1.0, h.N( "Count" ) );
	}

	[Fact]
	public void IgnoreWithNumberErrors()
	{
		// IsValid(5) indexes a number: a Lua error in the gate.
		var w = new FakeWorld();
		var h = new GateHarness( "find_inbox", w ).Set( "Clk", 1.0 ).Set( "Ignore", new List<object> { 5.0 } );
		Assert.Throws<WireException>( () => Run( h, 1 ) );
	}

	[Fact]
	public void Labels()
	{
		var o = new Dictionary<string, object> { ["Entities"] = new List<object>(), ["Count"] = 3.0 };
		Assert.Equal( "findInCone(1 2 3, len=100, deg=30, filter=\"prop\") = 3", Lbl( "find_incone", o, 1.0, "1 2 3", null, 100.0, 30.0, "prop", null ) );
		Assert.Equal( "findInBox(a -> b, filter=\"\") = 3", Lbl( "find_inbox", o, 1.0, "a", "b", "", null ) );
	}
}
