using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class DetectorTests
{
	static (WireWorld W, FakeWorld F) Mk()
	{
		var f = new FakeWorld();
		return (new WireWorld { Game = f }, f);
	}

	// ---- user ----

	[Fact]
	public void UserUsesWhatItsBeamHitsOnFire()
	{
		var (w, f) = Mk();
		var owner = new FakePlayer( 5, "Owner" );
		f.GateOwner = owner;
		var u = new WireUser( w );
		Assert.Equal( "gmod_wire_user", u.ClassName );
		u.ApplySettings( new Dictionary<string, object> { ["Range"] = 50.0 } );
		var self = (FakeEntity)f.EntityOf( u )!;
		self.Pos = new Vec3( 1, 2, 3 );
		var target = new FakeEntity( 60, "prop_physics" );
		f.NextTrace = new TraceResult { Entity = target, Hit = true };
		var fire = Dev.Drive( u, "Fire" );
		Assert.Empty( target.Log ); // the link-time trigger carried 0
		Dev.Set( fire, 1.0 );
		var tr = f.Traces.Last().Data;
		Assert.Equal( new Vec3( 1, 2, 3 ), tr.Start );
		Assert.Equal( new Vec3( 1, 2, 53 ), tr.EndPos ); // start + up * range
		Assert.Same( self, tr.Filter!.Single() );
		Assert.Equal( new[] { "use 5 " + self.EntIndex }, target.Log );
	}

	[Fact]
	public void UserDoesNothingWithoutATargetOwnerOrPermission()
	{
		var (w, f) = Mk();
		var u = new WireUser( w );
		u.Setup( 100 );
		var target = new FakeEntity( 60, "prop_physics" );
		var fire = Dev.Drive( u, "Fire" );
		f.NextTrace = new TraceResult { Entity = target };
		Dev.Set( fire, 1.0 ); // no owner
		Assert.Empty( target.Log );
		f.GateOwner = new FakePlayer( 5, "Owner" );
		f.NextTrace = new TraceResult { Entity = null };
		Dev.Set( fire, 0.0 );
		Dev.Set( fire, 1.0 ); // nothing hit
		Assert.Empty( target.Log );
		f.NextTrace = new TraceResult { Entity = target };
		f.AllowUse = false;
		Dev.Set( fire, 0.0 );
		Dev.Set( fire, 1.0 ); // PlayerUse hook vetoes
		Assert.Empty( target.Log );
		f.AllowUse = true;
		f.AllowWireUse = false;
		Dev.Set( fire, 0.0 );
		Dev.Set( fire, 1.0 ); // WireUse hook vetoes
		Assert.Empty( target.Log );
		f.AllowWireUse = true;
		Dev.Tick( w ); // an output may fire only 8 times per tick
		Dev.Set( fire, 0.0 );
		Assert.Empty( target.Log ); // Fire 0 never uses
		Dev.Set( fire, 2.0 );
		Assert.Single( target.Log );
	}

	[Fact]
	public void UserKeepsItsRangeUnlessGivenOne()
	{
		var (w, _) = Mk();
		var u = new WireUser( w );
		u.Setup( 70 );
		u.Setup( null );
		Assert.Equal( 70.0, u.BeamLength );
		Assert.Equal( 70.0, u.Settings["Range"] );
	}

	// ---- trigger ----

	static WireTrigger MkTrigger( WireWorld w, FakeWorld f, Dictionary<string, object>? s = null )
	{
		var t = new WireTrigger( w );
		t.ApplySettings( s ?? new Dictionary<string, object>() );
		return t;
	}

	[Fact]
	public void TriggerBuildsAClampedVolumeAndModel()
	{
		var (w, f) = Mk();
		var t = MkTrigger( w, f, new Dictionary<string, object> { ["model"] = "models/a.mdl", ["filter"] = 7.0, ["sizex"] = 5000.0, ["sizey"] = -2000.0, ["sizez"] = 10.0, ["offsetx"] = 3.0, ["offsetz"] = -1500.0 } );
		Assert.Equal( "gmod_wire_trigger", t.ClassName );
		Assert.Equal( "gmod_wire_trigger_entity", new WireTriggerEntity().ClassName );
		Assert.Equal( 2.0, t.Filter );
		var v = Assert.Single( f.Triggers );
		Assert.Equal( new Vec3( -500, 500, -5 ), v.Mins );
		Assert.Equal( new Vec3( 500, -500, 5 ), v.Maxs );
		Assert.Equal( new Vec3( 3, 0, -1000 ), v.Offset );
		Assert.Same( f.EntityOf( t ), v.Parent );
		Assert.Contains( "model models/a.mdl", ((FakeEntity)f.EntityOf( t )!).Log );
		Assert.Equal( "Size: (1000.00,-1000.00,10.00)\nOffset: (3.00,0.00,-1000.00)\nTriggered by: Only Props", t.GetTriggerOverlay() );
		// a second Setup reuses the volume
		t.Setup( "models/a.mdl", 0, false, 64, 64, 64, 0, 0, 0 );
		Assert.Single( f.Triggers );
		Assert.Equal( new Vec3( -32, -32, -32 ), v.Mins );
		Assert.Equal( "Triggered by: All Entities", t.GetTriggerOverlay().Split( '\n' ).Last() );
	}

	[Fact]
	public void TriggerCountsAndListsTheEntitiesInside()
	{
		var (w, f) = Mk();
		var t = MkTrigger( w, f );
		var v = f.Triggers.Single();
		var a = new FakeEntity( 61, "prop_physics" );
		var b = new FakeEntity( 62, "prop_physics" );
		v.StartTouch!( a );
		v.StartTouch!( b );
		Assert.Equal( 2.0, Dev.N( t, "EntCount" ) );
		var list = (List<object>)Dev.Out( t, "Entities" );
		Assert.Equal( new object[] { WireEntityRef.Of( a ), WireEntityRef.Of( b ) }, list.ToArray() );
		Assert.Same( WireEntityRef.Of( b ), Dev.Out( t, "Entered" ) );
		v.EndTouch!( a );
		Assert.Equal( 1.0, Dev.N( t, "EntCount" ) );
		Assert.Equal( new object[] { WireEntityRef.Of( b ) }, ((List<object>)Dev.Out( t, "Entities" )).ToArray() );
		Assert.Same( WireEntityRef.Of( a ), Dev.Out( t, "Exited" ) );
		t.Setup( t.Model, 0, false, 64, 64, 64, 0, 0, 0 ); // Reset
		Assert.Equal( 0.0, Dev.N( t, "EntCount" ) );
		Assert.Empty( (List<object>)Dev.Out( t, "Entities" ) );
		Assert.Same( WireEntityRef.Null, Dev.Out( t, "Entered" ) );
		Assert.Same( WireEntityRef.Null, Dev.Out( t, "Exited" ) );
	}

	[Fact]
	public void TriggerFiltersPlayersAndOwner()
	{
		var (w, f) = Mk();
		var me = new FakePlayer( 3, "Me" );
		var other = new FakePlayer( 4, "Other" );
		f.GateOwner = me;
		var onlyPlayers = MkTrigger( w, f, new Dictionary<string, object> { ["filter"] = 1.0 } );
		var prop = new FakeEntity( 70, "prop_physics" );
		var vp = f.Triggers[0];
		vp.StartTouch!( prop );
		Assert.Equal( 0.0, Dev.N( onlyPlayers, "EntCount" ) );
		vp.StartTouch!( other );
		Assert.Equal( 1.0, Dev.N( onlyPlayers, "EntCount" ) );

		var onlyProps = MkTrigger( w, f, new Dictionary<string, object> { ["filter"] = 2.0 } );
		var vq = f.Triggers[1];
		vq.StartTouch!( other );
		Assert.Equal( 0.0, Dev.N( onlyProps, "EntCount" ) );
		vq.StartTouch!( prop );
		Assert.Equal( 1.0, Dev.N( onlyProps, "EntCount" ) );

		var mine = MkTrigger( w, f, new Dictionary<string, object> { ["owneronly"] = 1.0 } );
		var vr = f.Triggers[2];
		var myProp = new FakeEntity( 71, "prop_physics" ) { Owner = me };
		var theirProp = new FakeEntity( 72, "prop_physics" ) { Owner = other };
		vr.StartTouch!( theirProp );
		vr.StartTouch!( prop ); // unowned
		vr.StartTouch!( other );
		Assert.Equal( 0.0, Dev.N( mine, "EntCount" ) );
		vr.StartTouch!( myProp );
		vr.StartTouch!( me ); // a player counts as its own owner
		Assert.Equal( 2.0, Dev.N( mine, "EntCount" ) );
	}

	[Fact]
	public void TriggerStopsReportingOnceRemoved()
	{
		var (w, f) = Mk();
		var t = MkTrigger( w, f );
		var v = f.Triggers.Single();
		v.StartTouch!( new FakeEntity( 60, "prop_physics" ) );
		var outs = t.Outputs!;
		t.Remove();
		Assert.False( v.IsValid );
		v.StartTouch!( new FakeEntity( 61, "prop_physics" ) );
		Assert.Equal( 1.0, (double)outs["EntCount"].Value );
	}
}
