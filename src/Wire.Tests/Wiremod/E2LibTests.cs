using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Wire.Tests.Space;
using Xunit;
using static Wire.Gmod.Gmod;

namespace Wire.Tests.Wiremod;

/// <summary>core/e2lib.lua (Wiremod/E2Lib.cs). The expected strings of the signature helpers were produced by the original e2lib.lua under LuaJIT 2.1 (tools/e2diff/env.lua).</summary>
[Collection( "WireGlobals" )]
public class E2LibTests
{
	static (GmodWorld g, Entity a, Entity b, Entity chip) World()
	{
		var w = Sp.W( game: true );
		var g = GmodWorld.For( w ).Enter();
		g.Register( "base_wire_entity", () => new BaseWireEntity() );
		return (g, ents.Create( "base_wire_entity" ), ents.Create( "base_wire_entity" ), ents.Create( "base_wire_entity" ));
	}

	[Theory]
	[InlineData( "", "void" )]
	[InlineData( "n", "number" )]
	[InlineData( "xwl", "wirelink" )]
	[InlineData( "q", "quaternion" )]
	[InlineData( "xv2", "vector2" )]
	public void TypeName( string id, string expected ) => Assert.Equal( expected, E2Lib.typeName( id ) );

	[Theory]
	[InlineData( "zz" )]
	[InlineData( "xyz" )]
	public void TypeNameUnknownThrows( string id ) => Assert.Equal( "Type ID '" + id + "' not found", Assert.Throws<InvalidOperationException>( () => E2Lib.typeName( id ) ).Message );

	[Theory]
	[InlineData( "", null, "" )]
	[InlineData( "sn", null, "string|number" )]
	[InlineData( "xwl:sn", "wirelink", "string|number" )]
	[InlineData( "e:", "entity", "" )]
	[InlineData( "nn...", null, "number|number|..." )]
	[InlineData( "n..r", null, "number|..r" )]
	[InlineData( "n..t", null, "number|..t" )]
	[InlineData( "n=s", null, "string" )]
	[InlineData( "xv2xv4", null, "vector2|vector4" )]
	[InlineData( "xv2:xv4n", "vector2", "vector4|number" )]
	[InlineData( "v:...", "vector", "..." )]
	public void SplitType( string args, string? thistype, string types )
	{
		var (t, r) = E2Lib.splitType( args );
		Assert.Equal( thistype, t );
		Assert.Equal( types, string.Join( "|", r ) );
	}

	[Theory]
	[InlineData( "n..x", "Misplaced '.' in args" )]
	[InlineData( ".", "Misplaced '.' in args" )]
	[InlineData( ":n", "Misplaced ':' in args" )]
	[InlineData( "ns:", "Misplaced ':' in args" )]
	[InlineData( "ns=s", "Misplaced '=' in args" )]
	[InlineData( "e:s..", "Misplaced '.' in args" )]
	[InlineData( "x", "Type ID 'x' not found" )]
	[InlineData( "xw", "Type ID 'xw' not found" )]
	public void SplitTypeErrors( string args, string message ) => Assert.Equal( message, Assert.Throws<InvalidOperationException>( () => E2Lib.splitType( args ) ).Message );

	[Fact]
	public void GenerateSignature()
	{
		Assert.Equal( "wirelink:setNumber(string,number)", E2Lib.generate_signature( "setNumber(xwl:sn)" ) );
		Assert.Equal( "number=wirelink:setNumber(string,number)", E2Lib.generate_signature( "setNumber(xwl:sn)", "n" ) );
		Assert.Equal( "wirelink:setNumber(string A,number B)", E2Lib.generate_signature( "setNumber(xwl:sn)", "", new[] { "A", "B" } ) );
		Assert.Equal( "vector=wirelink:setNumber(string A,number)", E2Lib.generate_signature( "setNumber(xwl:sn)", "v", new[] { "A", null } ) );
		Assert.Equal( "e:pos()", E2Lib.generate_signature( "e:pos()" ) );
		Assert.Equal( "number=a(number A,number B,...)", E2Lib.generate_signature( "a(nn...)", "n", new[] { "A", "B" } ) );
		Assert.Equal( "malformed signature", Assert.Throws<InvalidOperationException>( () => E2Lib.generate_signature( "bar" ) ).Message );
	}

	[Fact]
	public void FilterListMovesTheLastElementIntoTheGap()
	{
		var l = new List<int> { 1, 2, 3, 4, 5, 6, 7, 8 };
		E2Lib.filterList( l, x => x % 2 == 1 );
		Assert.Equal( "1,7,3,5", string.Join( ",", l ) );
		l = new List<int> { 1, 2, 3, 4, 5 };
		E2Lib.filterList( l, x => x != 1 && x != 5 );
		Assert.Equal( "4,2,3", string.Join( ",", l ) );
		l = new List<int> { 2, 4, 6 };
		Assert.Empty( E2Lib.filterList( l, _ => false ) );
	}

	[Theory]
	[InlineData( "a.txt", true )]
	[InlineData( "a.TXT", true )]
	[InlineData( "a", false )]
	[InlineData( "a.", false )]
	[InlineData( ".txt", true )]
	[InlineData( "dir/a.png", true )]
	[InlineData( "a.exe", false )]
	[InlineData( "x.y/z", false )]
	[InlineData( "a.b.mp3", true )]
	public void IsValidFileWritePath( string path, bool expected ) => Assert.Equal( expected, E2Lib.isValidFileWritePath( path ) );

	[Fact]
	public void GetHashAddsALenthTenthToPrfAndIsTheCrc()
	{
		World();
		var self = new E2Lib.Self { prf = 1 };
		Assert.Equal( 891568578, E2Lib.getHash( self, "abc" ) ); // CRC32("abc")
		Assert.Equal( 1.3, self.prf, 10 );
		Assert.Equal( 0, E2Lib.getHash( null, "" ) );
	}

	[Fact]
	public void GetOwnerFollowsTheOriginalOrder()
	{
		var (g, ply, other, chip) = World();
		var self = new E2Lib.Self { entity = chip, player = ply };
		E2Lib.Load();
		Assert.Null( E2Lib.getOwner( self, null ) );
		Assert.Same( ply, E2Lib.getOwner( self, chip ) );   // the chip itself
		Assert.Same( ply, E2Lib.getOwner( self, ply ) );    // the player itself
		Assert.Null( E2Lib.getOwner( self, other ) );       // nothing known
		other.Owner = ply;                                  // entity:GetOwner() while wire_expression2_getowner is 1
		Assert.Same( ply, E2Lib.getOwner( self, other ) );
		GetConVar( "wire_expression2_getowner" ).SetString( "0" );
		Assert.Null( E2Lib.getOwner( self, other ) );
		GetConVar( "wire_expression2_getowner" ).SetString( "1" );
		// OnDieFunctions.undo1.Args[2] wins over GetOwner, OnDieFunctions.GetCountUpdate.Args[1] over undo1
		var third = ents.Create( "base_wire_entity" );
		other.CallOnRemove( "undo1", _ => { }, 5.0, third );
		Assert.Same( third, E2Lib.getOwner( self, other ) );
		other.CallOnRemove( "GetCountUpdate", _ => { }, ply );
		Assert.Same( ply, E2Lib.getOwner( self, other ) );
	}

	[Fact]
	public void IsOwnerNeedsAValidFriendlyOwner()
	{
		var (g, ply, other, chip) = World();
		var self = new E2Lib.Self { entity = chip, player = ply };
		Assert.False( E2Lib.isOwner( self, other ) );
		other.Owner = ply;
		Assert.True( E2Lib.isOwner( self, other ) );
		Assert.True( E2Lib.isFriend( ply, ply ) );
		Assert.False( E2Lib.isFriend( ply, other ) );
	}

	[Fact]
	public void ReplaceFunctionSwapsIsFriendAndNotifies()
	{
		var (g, ply, other, chip) = World();
		var self = new E2Lib.Self { entity = chip, player = ply };
		other.Owner = other;
		Assert.False( E2Lib.isOwner( self, other ) );
		E2Lib.replace_function( "isFriend", (Func<Entity?, Entity?, bool>)( ( o, p ) => true ) );
		Assert.True( E2Lib.isOwner( self, other ) );
		Assert.Throws<InvalidOperationException>( () => E2Lib.replace_function( "nothing", (Func<int>)( () => 1 ) ) );
	}

	[Fact]
	public void WireLibGetOwnerIsE2LibGetOwner()
	{
		var (g, ply, other, chip) = World();
		other.Owner = ply;
		Assert.Same( ply, WireLib.GetOwner( other ) );
	}

	[Fact]
	public void ExtensionsRegisterWithStatusAndSql()
	{
		World();
		E2Lib.wire_expression2_PreLoadExtensions();
		E2Lib.RegisterExtension( "Core", true, "the core" );
		Assert.Equal( "EXTENSION_DISABLED", Assert.Throws<InvalidOperationException>( () => E2Lib.RegisterExtension( " Debug ", false ) ).Message );
		Assert.True( E2Lib.GetExtensionStatus( "core" ) );
		Assert.False( E2Lib.GetExtensionStatus( "DEBUG" ) );
		Assert.Equal( new[] { "core", "debug" }, E2Lib.GetExtensions() );
		Assert.Equal( "the core", E2Lib.GetExtensionDocumentation( "core" )!.Value.Description );
		E2Lib.SetExtensionStatus( "debug", true );
		var rows = sql.Query( "SELECT * FROM wire_expression2_extensions" );
		Assert.NotNull( rows );
		E2Lib.wire_expression2_PostLoadExtensions();
		// the original buildPrettyList run under LuaJIT with the same two extensions, both enabled
		Assert.Equal( new[] { " +---------------------+", " |    E2 EXTENSIONS    |", " +----------+----------+", " | ENABLED  | DISABLED |", " +----------+----------+",
			" | core     |          |", " | debug    |          |", " +----------+----------+" }, E2Lib.PrettyList );
	}
}
