using System.Collections.Generic;
using Wire.Gates;
using Xunit;

namespace Wire.Tests;

public class ArrayGateTests
{
	static string Lbl( string key, object o, params object[] a ) => GateActions.Get( key )!.Label!( o, a );

	sealed class Ent : IWireEntity, ILuaTypeName
	{
		public Ent( string type ) => LuaTypeName = type;
		public string LuaTypeName { get; }
		public bool IsValid => true;
		public int EntIndex => 7;
		public string ClassName => "player";
		public override string ToString() => "Player [7][Bob]";
	}

	static readonly Ent Ply = new( "Player" ), Npc = new( "NPC" ), Weapon = new( "Weapon" );

	static List<object> Arr() => new()
	{
		5.0, "five", new Vec3( 1, 2, 3 ), new Ang( 10, 20, 30 ), Ply, true, Weapon, Npc, null!, 5.0, new List<object>(),
	};

	static object Read( string key, List<object> r, double i )
		=> new GateHarness( key ).Set( "R", r ).Set( "Index", i ).Out();

	[Fact]
	public void Category() => Assert.Equal( "Array", GateActions.Get( "array_count" )!.Group );

	[Theory]
	[InlineData( 1, 5.0 )]
	[InlineData( 1.9, 5.0 )] // floor
	[InlineData( 2, 0.0 )] // string -> default
	[InlineData( 0, 0.0 )]
	[InlineData( 99, 0.0 )]
	[InlineData( double.NaN, 0.0 )]
	public void ReadNumber( double i, double expected ) => Assert.Equal( expected, Read( "array_read_NUMBER", Arr(), i ) );

	[Fact]
	public void ReadTyped()
	{
		Assert.Equal( "five", Read( "array_read_STRING", Arr(), 2 ) );
		Assert.Equal( "", Read( "array_read_STRING", Arr(), 1 ) ); // a number is not converted
		Assert.Equal( new Vec3( 1, 2, 3 ), Read( "array_read_VECTOR", Arr(), 3 ) );
		Assert.Equal( Vec3.Zero, Read( "array_read_VECTOR", Arr(), 4 ) );
		Assert.Equal( new Ang( 10, 20, 30 ), Read( "array_read_ANGLE", Arr(), 4 ) );
		Assert.Equal( Ang.Zero, Read( "array_read_ANGLE", Arr(), 3 ) );
		Assert.Same( Ply, ((WireEntityRef)Read( "array_read_ENTITY", Arr(), 5 )).Target ); // Player special case
		Assert.Same( Npc, ((WireEntityRef)Read( "array_read_ENTITY", Arr(), 8 )).Target ); // NPC special case
		Assert.Null( ((WireEntityRef)Read( "array_read_ENTITY", Arr(), 7 )).Target ); // "WEAPON" ~= "ENTITY"
		Assert.Null( ((WireEntityRef)Read( "array_read_ENTITY", Arr(), 6 )).Target ); // boolean
		Assert.Equal( 0.0, Read( "array_read_NUMBER", Arr(), 9 ) ); // hole
	}

	[Fact]
	public void ReadLabels()
	{
		Assert.Equal( "R[2] = 1.5", Lbl( "array_read_NUMBER", 1.5, "R", 2.0 ) );
		Assert.Equal( "R[1] = (1,3,2)", Lbl( "array_read_ANGLE", new Ang( 1.9, 2, 3 ), "R", 1.0 ) ); // p, r, y
		Assert.Equal( "R[1] = (1,-2,3)", Lbl( "array_read_VECTOR", new Vec3( 1.5, -2.5, 3 ), "R", 1.0 ) );
		Assert.Equal( "R[1] = hi", Lbl( "array_read_STRING", "hi", "R", 1.0 ) );
		Assert.Equal( "R[1] = [NULL Entity]", Lbl( "array_read_ENTITY", WireEntityRef.Null, "R", 1.0 ) );
		Assert.Equal( "R[5] = Player [7][Bob]", Lbl( "array_read_ENTITY", new WireEntityRef( Ply ), "R", 5.0 ) );
		var h = new GateHarness( "array_read_STRING" ).Set( "R", Arr() ).Set( "Index", 2.0 );
		Assert.Equal( "Array Read (STRING)\nConstant Value[Constant Value] = five", h.Gate.OverlayText );
	}

	[Fact]
	public void Find()
	{
		Assert.Equal( 1.0, new GateHarness( "array_find_NUMBER" ).Set( "R", Arr() ).Set( "Value", 5.0 ).Out() );
		Assert.Equal( 0.0, new GateHarness( "array_find_NUMBER" ).Set( "R", Arr() ).Set( "Value", 6.0 ).Out() );
		Assert.Equal( 2.0, new GateHarness( "array_find_STRING" ).Set( "R", Arr() ).Set( "Value", "five" ).Out() );
		Assert.Equal( 0.0, new GateHarness( "array_find_STRING" ).Set( "R", Arr() ).Set( "Value", "5" ).Out() );
		Assert.Equal( 5.0, new GateHarness( "array_find_ENTITY" ).Set( "R", Arr() ).Set( "Value", new WireEntityRef( Ply ) ).Out() );
		Assert.Equal( 8.0, new GateHarness( "array_find_ENTITY" ).Set( "R", Arr() ).Set( "Value", new WireEntityRef( Npc ) ).Out() );
	}

	[Fact]
	public void FindComponents()
	{
		// Strings and entities index to nil and never match; the vector/angle is found.
		var r = new List<object> { "s", Ply, new Ang( 1, 2, 3 ), new Vec3( 1, 2, 3 ) };
		Assert.Equal( 4.0, new GateHarness( "array_find_VECTOR" ).Set( "R", r ).Set( "Value", new Vec3( 1, 2, 3 ) ).Out() );
		Assert.Equal( 3.0, new GateHarness( "array_find_ANGLE" ).Set( "R", r ).Set( "Value", new Ang( 1, 2, 3 ) ).Out() );
		Assert.Equal( 0.0, new GateHarness( "array_find_ANGLE" ).Set( "R", r ).Set( "Value", new Ang( 1, 2, 4 ) ).Out() );

		// a number before the match: "attempt to index a number value" is a Lua error.
		var errors = new List<string>();
		var h = new GateHarness( "array_find_VECTOR" );
		h.World.OnError = ( _, m ) => errors.Add( m );
		h.Set( "R", new List<object> { 1.0, new Vec3( 0, 0, 0 ) } );
		Assert.Single( errors );
		Assert.Equal( 0.0, h.Out() );
	}

	[Fact]
	public void FindStopsAfter10000()
	{
		var r = new List<object>();
		for ( int i = 0; i < 10001; i++ ) r.Add( 0.0 );
		r[9999] = 1.0;
		Assert.Equal( 10000.0, new GateHarness( "array_find_NUMBER" ).Set( "R", r ).Set( "Value", 1.0 ).Out() );
		r[9999] = 0.0;
		r[10000] = 1.0; // i = 10001 is never compared
		Assert.Equal( 0.0, new GateHarness( "array_find_NUMBER" ).Set( "R", r ).Set( "Value", 1.0 ).Out() );
		Assert.Equal( "find(R,1) = 3", Lbl( "array_find_NUMBER", 3.0, "R", 1.0 ) );
	}

	[Theory]
	[InlineData( 1, "number" )]
	[InlineData( 2, "string" )]
	[InlineData( 3, "Vector" )]
	[InlineData( 4, "Angle" )]
	[InlineData( 5, "ENTITY" )] // Player
	[InlineData( 6, "TYPE NOT SUPPORTED" )] // boolean
	[InlineData( 7, "TYPE NOT SUPPORTED" )] // Weapon
	[InlineData( 8, "ENTITY" )] // NPC
	[InlineData( 9, "NIL" )]
	[InlineData( 11, "TYPE NOT SUPPORTED" )] // table
	[InlineData( 0, "NIL" )]
	public void GetType_( double i, string expected ) => Assert.Equal( expected, Read( "array_gettype", Arr(), i ) );

	[Fact]
	public void GetTypeEntity()
	{
		var r = new List<object> { new GateHarness.Source( new WireWorld(), "NORMAL" ) };
		Assert.Equal( "Entity", Read( "array_gettype", r, 1 ) );
		Assert.Equal( "type(R[1]) = number", Lbl( "array_gettype", "number", "R", 1.0 ) );
	}

	[Fact]
	public void Count()
	{
		Assert.Equal( 11.0, new GateHarness( "array_count" ).Set( "R", Arr() ).Out() );
		Assert.Equal( 1.0, new GateHarness( "array_count" ).Set( "R", new List<object> { 1.0, null!, null! } ).Out() );
		Assert.Equal( 0.0, new GateHarness( "array_count" ).Out() );
		Assert.Equal( "#R = 2", Lbl( "array_count", 2.0, "R" ) );
	}
}
