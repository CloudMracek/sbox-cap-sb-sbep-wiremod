using System.Collections.Generic;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class MarkerTests
{
	static (WireWorld W, FakeWorld F) Mk()
	{
		var f = new FakeWorld();
		return (new WireWorld { Game = f }, f);
	}

	[Fact]
	public void AdvEmarkerAddsRemovesAndClears()
	{
		var (w, _) = Mk();
		var m = new WireAdvEmarker( w );
		Assert.Equal( "gmod_wire_adv_emarker", m.ClassName );
		Assert.Equal( "Number of entities linked: 0", m.OverlayText );
		var a = new FakeEntity( 700, "prop_physics" );
		var b = new FakeEntity( 701, "prop_physics" );
		var ent = Dev.Drive( m, "Entity" );
		var add = Dev.Drive( m, "Add Entity" );
		var rem = Dev.Drive( m, "Remove Entity" );
		var clr = Dev.Drive( m, "Clear Entities" );
		Dev.Set( add, 1.0 ); // no target yet
		Assert.Equal( 0.0, Dev.N( m, "Nr" ) );
		Dev.Set( add, 0.0 );
		Dev.Set( ent, WireEntityRef.Of( a ) ); Dev.Set( add, 1.0 );
		Dev.Set( add, 0.0 );
		Dev.Set( ent, WireEntityRef.Of( b ) ); Dev.Set( add, 1.0 );
		Assert.Equal( 2.0, Dev.N( m, "Nr" ) );
		Assert.Same( b, ((WireEntityRef)Dev.Out( m, "Entity2" )).Target );
		Assert.Equal( "Number of entities linked: 2", m.OverlayText );
		Assert.Equal( 2, ((List<object>)Dev.Out( m, "Entities" )).Count );
		Dev.Set( rem, 1.0 );
		Assert.Equal( 1.0, Dev.N( m, "Nr" ) );
		Assert.Same( a, ((WireEntityRef)Dev.Out( m, "Entity1" )).Target );
		Assert.Null( ((WireEntityRef)Dev.Out( m, "Entity2" )).Target );
		Dev.Set( clr, 1.0 );
		Assert.Equal( 0.0, Dev.N( m, "Nr" ) );
	}

	[Fact]
	public void AdvEmarkerDropsRemovedEntities()
	{
		var (w, _) = Mk();
		var m = new WireAdvEmarker( w );
		var a = new FakeEntity( 700, "prop_physics" );
		Assert.True( m.LinkEnt( a ) );
		Assert.False( m.LinkEnt( a ) );
		w.Hooks.EntityRemoved( a );
		Assert.Equal( 0.0, Dev.N( m, "Nr" ) );
		Assert.Equal( "Number of entities linked: 0", m.OverlayText );
	}

	[Fact]
	public void EmarkerLinksAndUnlinks()
	{
		var (w, _) = Mk();
		var m = new WireEmarker( w );
		Assert.Equal( "gmod_wire_emarker", m.ClassName );
		Assert.Equal( "No linked mark", m.OverlayText );
		var a = new FakeEntity( 700, "prop_physics" );
		Assert.True( m.LinkEnt( a ) );
		Assert.False( m.LinkEnt( a ) );
		Assert.Equal( "Linked to: prop_physics", m.OverlayText );
		Assert.Same( a, ((WireEntityRef)Dev.Out( m, "Entity" )).Target );
		w.Hooks.EntityRemoved( a );
		Assert.Equal( "No linked mark", m.OverlayText );
		Assert.Null( ((WireEntityRef)Dev.Out( m, "Entity" )).Target );
		Assert.False( m.UnlinkEnt() );
	}

	[Fact]
	public void HoloGridModes()
	{
		var (w, f) = Mk();
		var g = new WireHoloGrid( w );
		Assert.Equal( "gmod_wire_hologrid", g.ClassName );
		Assert.Equal( "(Local)", g.OverlayText );
		Assert.Same( f.EntityOf( g ), g.NetReference );
		Dev.Set( Dev.Drive( g, "UseGPS" ), 1.0 );
		Assert.Equal( "(GPS)", g.OverlayText );
		Assert.Null( g.NetReference );
		var p = new FakePlayer( 7, "Bob" );
		g.Use( p, p );
		Assert.Equal( "(Local)", g.OverlayText );
		var other = new FakeEntity( 800, "prop_physics" );
		var r = Dev.Drive( g, "Reference" );
		Dev.Set( r, WireEntityRef.Of( other ) );
		Assert.Same( other, g.NetReference );
		Dev.Set( r, WireEntityRef.Null );
		Assert.Same( f.EntityOf( g ), g.NetReference );
		g.ApplySettings( new Dictionary<string, object> { ["usegps"] = true } );
		Assert.Equal( true, g.Settings["usegps"] );
	}
}
