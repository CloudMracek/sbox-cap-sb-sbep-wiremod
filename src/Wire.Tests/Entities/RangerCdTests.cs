using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class RangerCdTests
{
	static (WireWorld W, FakeWorld F) Mk()
	{
		var f = new FakeWorld();
		return (new WireWorld { Game = f }, f);
	}

	static FakeEntity E( FakeWorld f, WireNode n ) => (FakeEntity)f.EntityOf( n )!;
	static Dictionary<string, object> S( params (string, object)[] kv ) => kv.ToDictionary( k => k.Item1, k => k.Item2 );

	static WireRanger Ranger( WireWorld w, params (string, object)[] kv )
	{
		var r = new WireRanger( w );
		r.ApplySettings( S( kv ) );
		return r;
	}

	[Fact]
	public void RangerOutputsFollowSettingsInOrder()
	{
		var (w, f) = Mk();
		var r = Ranger( w, ("range", 500.0), ("out_dist", true), ("out_pos", true), ("out_eid", true), ("out_val", true) );
		Assert.Equal( "gmod_wire_ranger", r.ClassName );
		Assert.Equal( new[] { "Dist", "Pos", "Pos X", "Pos Y", "Pos Z", "Val", "ValSize", "EntID", "Entity", "RangerData" }, r.Outputs!.Keys.ToArray() );
		Assert.Equal( "VECTOR", r.Outputs["Pos"].Type );
		Assert.Equal( "RANGER", r.Outputs["RangerData"].Type );
	}

	[Fact]
	public void RangerMissGivesFullRangeUnlessDefaultZero()
	{
		var (w, f) = Mk();
		var r = Ranger( w, ("range", 1000.0), ("out_dist", true), ("out_pos", true) );
		E( f, r ).Pos = new Vec3( 10, 0, 0 );
		Dev.Tick( w, 5 );
		Assert.Equal( 1000.0, Dev.N( r, "Dist" ) );
		Assert.Equal( 0.0, Dev.N( r, "Pos X" ) );
		var t = f.Traces.Last().Data;
		Assert.Equal( new Vec3( 10, 0, 1000 ), t.EndPos ); // straight up from the ranger
		Assert.Equal( "Max Range: 1000\nRange = 1000\nPosition = 0, 0, 0", r.OverlayText );
		var z = Ranger( w, ("range", 1000.0), ("default_zero", true), ("out_dist", true) );
		Dev.Tick( w, 5 );
		Assert.Equal( 0.0, Dev.N( z, "Dist" ) );
	}

	[Fact]
	public void RangerHitReportsEntityValuesAndSkewedBeam()
	{
		var (w, f) = Mk();
		var r = Ranger( w, ("range", 200.0), ("out_dist", true), ("out_pos", true), ("out_vel", true), ("out_col", true), ("out_eid", true), ("out_hnrm", true), ("out_val", true) );
		var target = new FakeEntity( 77, "prop_physics" ) { Velocity = new Vec3( 1, 2, 3 ), Color = new WireColor( 10, 20, 30, 40 ) };
		f.NextTrace = new TraceResult { Hit = true, Fraction = 0.25, HitPos = new Vec3( 5, 6, 7 ), HitNormal = new Vec3( 0, 0, 1 ), Entity = target };
		Dev.Set( Dev.Drive( r, "X" ), 1.0 );
		Dev.Tick( w, 5 );
		Assert.Equal( 50.0, Dev.N( r, "Dist" ) );
		Assert.Equal( new Vec3( 5, 6, 7 ), (Vec3)Dev.Out( r, "Pos" ) );
		Assert.Equal( 3.0, Dev.N( r, "Vel Z" ) );
		Assert.Equal( new Vec3( 10, 20, 30 ), (Vec3)Dev.Out( r, "Col RGB" ) );
		Assert.Equal( 40.0, Dev.N( r, "Col A" ) );
		Assert.Equal( 77.0, Dev.N( r, "EntID" ) );
		Assert.Equal( 1.0, Dev.N( r, "HitNormal Z" ) );
		Assert.Equal( 0.0, Dev.N( r, "ValSize" ) ); // the target has no wire outputs
		// X=1, Y=0: skew (1,0,1) scaled to length 200 along right/up; the fake entity's right is (0,-1,0) up (0,0,1)
		var end = f.Traces.Last().Data.EndPos;
		Assert.Equal( 0.0, end.X, 3 );
		Assert.Equal( -141.421, end.Y, 2 );
		Assert.Equal( 141.421, end.Z, 2 );
		Assert.Contains( "Color = 10, 20, 30, 40", r.OverlayText );
		Assert.Contains( "EntID = 77", r.OverlayText );
	}

	[Fact]
	public void RangerIgnoreWorldAndIgnoreList()
	{
		var (w, f) = Mk();
		var r = Ranger( w, ("range", 300.0), ("out_dist", true), ("ignore_world", true) );
		f.NextTrace = new TraceResult { Hit = true, Fraction = 0.5, HitWorld = true, HitPos = new Vec3( 1, 1, 1 ) };
		Dev.Tick( w, 5 );
		Assert.Equal( 300.0, Dev.N( r, "Dist" ) ); // a world hit counts as a miss
		var other = new FakeEntity( 90, "prop_physics" );
		Dev.Set( Dev.Drive( r, "Ignore" ), new List<object> { WireEntityRef.Of( other ), WireEntityRef.Null } );
		Dev.Tick( w, 5 );
		var filter = f.Traces.Last().Data.Filter!;
		Assert.Equal( 2, filter.Count );
		Assert.Same( other, filter[1] );
	}

	[Fact]
	public void RangerValueSelectsNumericOutputOfHitWire()
	{
		var (w, f) = Mk();
		var weight = new WireWeight( w );
		var r = Ranger( w, ("range", 100.0), ("out_val", true) );
		Dev.Set( Dev.Drive( weight, "Weight" ), 12.0 ); // no physics: Weight output stays 0
		E( f, weight ).Phys = new FakePhysics { Mass = 1 };
		Dev.Set( Dev.Drive( weight, "Weight" ), 12.0 );
		f.NextTrace = new TraceResult { Hit = true, Fraction = 0.5, Entity = E( f, weight ), HitPos = new Vec3( 1, 2, 3 ) };
		Dev.Set( Dev.Drive( r, "SelectValue" ), 1.0 );
		Dev.Tick( w, 5 );
		Assert.Equal( 1.0, Dev.N( r, "ValSize" ) );
		Assert.Equal( 12.0, Dev.N( r, "Val" ) );
		Assert.Contains( "Value = 12 ValSize = 1", r.OverlayText );
	}

	static (WireWorld W, FakeWorld F, WireCdDisk D, FakeEntity DE) Disk( double precision = 1, double iradius = 12 )
	{
		var (w, f) = Mk();
		var d = new WireCdDisk( w );
		var e = E( f, d );
		e.ObbMin = new Vec3( -20, -20, -1 );
		e.ObbMax = new Vec3( 20, 20, 1 );
		d.Setup( precision, iradius, null );
		return (w, f, d, e);
	}

	[Fact]
	public void DiskGeometryComesFromItsBox()
	{
		var (w, f, d, e) = Disk();
		Assert.Equal( "gmod_wire_cd_disk", d.ClassName );
		Assert.Equal( 1.0, d.StackStartHeight );
		Assert.Equal( 3.0, d.DiskStacks ); // floor(2/1)+1
		Assert.Equal( 20.0, d.DiskTracks );
		Assert.Equal( 12.0, d.FirstTrack );
				double expect = 0;
		for ( int i = 12; i <= 19; i++ ) expect += (int)(2 * 3.1415926 * i) + 1;
		Assert.Equal( expect, d.DiskSectors );
		Assert.Equal( 783.0, d.DiskSectors ); // 76+82+88+95+101+107+114+120
		Assert.Equal( 783.0 * 512, d.DiskSize );
		Assert.Equal( "Effective size (per stack): 400896 bytes (391 kb)\nTracks: 20\nSectors: 783\nStacks: 3", d.OverlayText );
		d.Setup( 100, null, null ); // precision is clamped to 64
		Assert.Equal( 64.0, d.Precision );
	}

	[Fact]
	public void RayReadsWritesAndReportsAddresses()
	{
		var (w, f, d, de) = Disk();
		de.Phys = new FakePhysics { AngleVelocity = new Vec3( 0, 0, 5 ) };
		var ray = new WireCdRay( w );
		Assert.Equal( "gmod_wire_cd_ray", ray.ClassName );
		var re = E( f, ray );
		// the beam hits 15 units out along +x at the disk's mid height (local z = 1 above the box floor: h = lpos.z - 1 = 0)
		f.NextTrace = new TraceResult { Hit = true, Fraction = 0.5, Entity = de, HitPos = new Vec3( 15, 0, 1 ) };
		Dev.Set( Dev.Drive( ray, "Write" ), 1.0 );
		Dev.Set( Dev.Drive( ray, "Value" ), 42.0 );
		Dev.Tick( w, 3 );
		Assert.Equal( new WireColor( 0, 0, 255, 255 ), re.Color );
		double a = (3.1415926 + System.Math.Atan2( 15, 0 )) % (2 * 3.1415926); // 3*pi/2
		double sector = System.Math.Floor( a * 15 );
		Assert.Equal( 70.0, sector );
		Assert.Equal( sector, Dev.N( ray, "LocalSector" ) );
		Assert.Equal( 15.0, Dev.N( ray, "Track" ) );
		Assert.Equal( 0.0, Dev.N( ray, "Stack" ) );
		double trackStart = 0; // track 12 starts at 0
		for ( int i = 12; i < 15; i++ ) trackStart += (int)(2 * 3.1415926 * i) + 1;
		Assert.Equal( trackStart + sector, Dev.N( ray, "Sector" ) );
		Assert.Equal( 42.0, Dev.N( ray, "Data" ) );
		Assert.Equal( 512.0, ray.ReadCell( 29 ) ); // bytes per block
		Assert.Equal( 5.0, ray.ReadCell( 21 ) );
		Assert.Single( d.DiskMemory );
		// switch to reading: the stored block comes back after the buffer is wiped
		ray.WriteCell( 512, 0 );
		ray.WriteCell( 0, 0 );
		Dev.Set( Dev.Drive( ray, "Read" ), 1.0 );
		Dev.Tick( w, 3 );
		Assert.Equal( new WireColor( 255, 0, 0, 255 ), re.Color );
		Assert.Equal( 42.0, ray.ReadCell( 512 ) );
		// leaving the disk zeroes the status
		f.NextTrace = null;
		Dev.Tick( w, 3 );
		Assert.Equal( 0.0, ray.ReadCell( 27 ) );
		Assert.Equal( 0.0, Dev.N( ray, "Track" ) );
		Assert.Null( ray.ReadCell( 2000 ) );
		Assert.False( ray.WriteCell( 2000, 1 ) );
	}

	[Fact]
	public void LockWeldsNearbyDiskAndReleasesOnDisable()
	{
		var (w, f, d, de) = Disk();
		var lk = new WireCdLock( w );
		Assert.Equal( "gmod_wire_cd_lock", lk.ClassName );
		var le = E( f, lk );
		le.Pos = new Vec3( 100, 0, 0 );
		f.Found = new List<IGameEntity> { de, new FakeEntity( 5, "prop_physics" ) };
		Dev.Tick( w, 10 ); // first think after 0.25 s
		Assert.Equal( 0.0, Dev.N( lk, "Locked" ) );
		Dev.Tick( w, 20 );
		Assert.Equal( 1.0, Dev.N( lk, "Locked" ) );
		Assert.Equal( de.EntIndex, ((WireEntityRef)Dev.Out( lk, "DiskEntity" )).Target!.EntIndex );
		Assert.Same( lk, d.Lock );
		Assert.Equal( new Vec3( 100, 0, 0 ), de.Pos );
		Assert.Equal( new[] { "NoCollide", "Weld" }, f.Made.Select( c => c.Kind ).ToArray() );
		Assert.Equal( 5000.0, f.Made[1].ForceLimit );
		var disable = Dev.Drive( lk, "Disable" );
		Dev.Set( disable, 1.0 );
		Assert.Equal( 0.0, Dev.N( lk, "Locked" ) );
		Assert.Null( d.Lock );
		Assert.All( f.Made, c => Assert.False( c.IsValid ) );
		// disabled: it does not grab the disk again, however long we wait
		Dev.Tick( w, 300 );
		Assert.Equal( 0.0, Dev.N( lk, "Locked" ) );
		Dev.Set( disable, 0.0 );
		Dev.Tick( w, 300 );
		Assert.Equal( 1.0, Dev.N( lk, "Locked" ) );
	}

	[Fact]
	public void LockLetsGoWhenTheDiskIsRemoved()
	{
		var (w, f, d, de) = Disk();
		var lk = new WireCdLock( w );
		f.Found = new List<IGameEntity> { de };
		Dev.Tick( w, 40 );
		Assert.Equal( 1.0, Dev.N( lk, "Locked" ) );
		de.Remove();
		Dev.Tick( w, 100 ); // the lock re-checks about once a second
		Assert.Equal( 0.0, Dev.N( lk, "Locked" ) );
		Assert.Null( lk.Disk );
	}

	[Fact]
	public void LasReceiverLinksLaserPointerAfterHolding()
	{
		var (w, f) = Mk();
		var rcv = new WireLasReceiver( w );
		Assert.Equal( "gmod_wire_las_receiver", rcv.ClassName );
		Assert.Equal( new[] { "X", "Y", "Z", "Active", "Pos", "RangerData" }, rcv.Outputs!.Keys.ToArray() );
		var ply = Dev.Player();
		ply.LaserLinks = true;
		var re = E( f, rcv );
		ply.EyeTrace = new TraceResult { Hit = true, Entity = re };
		ply.Keys.Add( 32 );
		rcv.Use( ply, ply );
		Assert.Equal( (3, "Hold down your use key for 2 seconds to get and link a Laser Pointer."), ply.Messages.Single() );
		Dev.Tick( w, 100 );
		Assert.Empty( ply.LaserLinked ); // 1.5 s: not yet
		Dev.Tick( w, 50 );
		Assert.Same( re, ply.LaserLinked.Single() );
		Assert.Equal( (3, "Linked Successfully!"), ply.Messages[1] );
		Assert.Contains( "emit buttons/bell1.wav 75 - -", ((FakeEntity)ply.Weapons.Single()).Log );
	}

	[Fact]
	public void LasReceiverFailsWhenKeyReleasedOrNoPointer()
	{
		var (w, f) = Mk();
		var rcv = new WireLasReceiver( w );
		var ply = Dev.Player();
		ply.EyeTrace = new TraceResult { Hit = true, Entity = E( f, rcv ) };
		ply.Keys.Add( 32 );
		rcv.Use( ply, ply );
		Dev.Tick( w, 150 );
		Assert.Equal( (3, "Failed to link!"), ply.Messages[1] );
		Assert.Contains( "emit buttons/button16.wav 100 50 0.5", ply.Log );
		ply.Keys.Clear();
		rcv.Use( ply, ply );
		Dev.Tick( w, 150 );
		Assert.Equal( 3, ply.Messages.Count ); // second use only printed the hint
	}
}
