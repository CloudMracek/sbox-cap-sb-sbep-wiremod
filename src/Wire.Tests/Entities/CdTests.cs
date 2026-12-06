using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Entities;

public class CdTests
{
	static (WireWorld W, FakeWorld F, WireEntDevice D, GmodWireCdDisk Disk, FakeEntity DE) Disk( double precision = 1, double iradius = 12 )
	{
		var f = new FakeWorld();
		f.MakeNodeEntity = n => n is WireEntDevice { ClassName: "gmod_wire_cd_disk" } ? new FakeEntity( 100, "gmod_wire_cd_disk" ) { Phys = new FakePhysics() } : null;
		var w = new WireWorld { Game = f };
		var d = (WireEntDevice)EntityRegistry.Create( w, "gmod_wire_cd_disk", new Dictionary<string, object>() )!;
		GmodWorld.For( w ).Enter();
		var disk = Assert.IsType<GmodWireCdDisk>( d.Scripted );
		var e = (FakeEntity)f.EntityOf( d )!;
		e.ObbMin = new Vec3( -20, -20, -1 );
		e.ObbMax = new Vec3( 20, 20, 1 );
		disk.Setup( precision, iradius, null );
		return (w, f, d, disk, e);
	}

	static (WireEntDevice D, GmodWireCdRay Ray, FakeEntity E) Ray( WireWorld w, FakeWorld f )
	{
		var d = (WireEntDevice)EntityRegistry.Create( w, "gmod_wire_cd_ray", new Dictionary<string, object>() )!;
		return (d, Assert.IsType<GmodWireCdRay>( d.Scripted ), (FakeEntity)f.EntityOf( d )!);
	}

	[Fact]
	public void DiskGeometryComesFromItsBox()
	{
		var (w, f, dev, d, e) = Disk();
		Assert.Equal( "gmod_wire_cd_disk", dev.ClassName );
		Assert.Equal( 1.0, d.StackStartHeight );
		Assert.Equal( 3.0, d.DiskStacks ); // floor(2/1)+1
		Assert.Equal( 20.0, d.DiskTracks );
		Assert.Equal( 12.0, d.FirstTrack );
		Assert.Equal( 783.0, d.DiskSectors ); // 76+82+88+95+101+107+114+120
		Assert.Equal( 783.0 * 512, d.DiskSize );
		Dev.Tick( w, 20 );
		Assert.Equal( "Effective size (per stack): 400896 bytes (391 kb)\nTracks: 20\nSectors: 783\nStacks: 3", dev.OverlayText );
		d.Setup( 100.0, null, null ); // precision is clamped to 64
		Assert.Equal( 64.0, d.Precision );
	}

	[Fact]
	public void DiskDupeInfoKeepsTheBlocks()
	{
		var (w, f, dev, d, e) = Disk();
		d.DiskMemory["1.2.0"] = new Dictionary<double, object?> { [0] = 7.0, [1] = "x" };
		var info = d.BuildDupeInfo();
		Assert.Equal( 1.0, info["Precision"] );
		Assert.Equal( 12.0, info["IRadius"] );
		Assert.Equal( 0.0, ((Dictionary<string, object?>)info["DiskMemory"]!)["1.2.0"] );
		var data = (Dictionary<double, object?>)info["DiskData0"]!;
		Assert.Equal( 7.0, data[0] );
		Assert.Equal( 0.0, data[1] ); // isnumber(v2) and v2 or 0
		d.DiskMemory.Clear();
		d.ApplyDupeInfo( null, d, info, _ => null );
		Assert.Equal( 7.0, d.DiskMemory["1.2.0"][0] );
	}

	[Fact]
	public void RayReadsWritesAndReportsAddresses()
	{
		var (w, f, dd, d, de) = Disk();
		((FakePhysics)de.Phys!).AngleVelocity = new Vec3( 0, 0, 5 ); // the body the entity took at PhysicsInit
		var (rd, ray, re) = Ray( w, f );
		Assert.Equal( "gmod_wire_cd_ray", rd.ClassName );
		// the beam hits 15 units out along +x at the disk's mid height (local z = 1 above the box floor: h = lpos.z - 1 = 0)
		f.NextTrace = new TraceResult { Hit = true, Fraction = 0.5, Entity = de, HitPos = new Vec3( 15, 0, 1 ) };
		Dev.Set( Dev.Drive( rd, "Write" ), 1.0 );
		Dev.Set( Dev.Drive( rd, "Value" ), 42.0 );
		Dev.Tick( w, 3 );
		Assert.Equal( new WireColor( 0, 0, 255, 255 ), re.Color );
		double a = (3.1415926 + System.Math.Atan2( 15, 0 )) % (2 * 3.1415926); // 3*pi/2
		double sector = System.Math.Floor( a * 15 );
		Assert.Equal( 70.0, sector );
		Assert.Equal( sector, Dev.N( rd, "LocalSector" ) );
		Assert.Equal( 15.0, Dev.N( rd, "Track" ) );
		Assert.Equal( 0.0, Dev.N( rd, "Stack" ) );
		double trackStart = 0; // track 12 starts at 0
		for ( int i = 12; i < 15; i++ ) trackStart += (int)(2 * 3.1415926 * i) + 1;
		Assert.Equal( trackStart + sector, Dev.N( rd, "Sector" ) );
		Assert.Equal( 42.0, Dev.N( rd, "Data" ) );
		Assert.Equal( 512.0, ray.ReadCell( 29 ) ); // bytes per block
		Assert.Equal( 5.0, ray.ReadCell( 21 ) );
		Assert.Single( d.DiskMemory );
		// switch to reading: the stored block comes back after the buffer is wiped
		ray.WriteCell( 512, 0.0 );
		ray.WriteCell( 0, 0.0 );
		Dev.Set( Dev.Drive( rd, "Read" ), 1.0 );
		Dev.Tick( w, 3 );
		Assert.Equal( new WireColor( 255, 0, 0, 255 ), re.Color );
		Assert.Equal( 42.0, ray.ReadCell( 512 ) );
		// leaving the disk zeroes the status
		f.NextTrace = null;
		Dev.Tick( w, 3 );
		Assert.Equal( 0.0, ray.ReadCell( 27 ) );
		Assert.Equal( 0.0, Dev.N( rd, "Track" ) );
		Assert.Null( ray.ReadCell( 2000 ) );
		Assert.False( ray.WriteCell( 2000, 1.0 ) );
	}

	[Fact]
	public void LockWeldsNearbyDiskAndReleasesOnDisable()
	{
		var (w, f, dd, d, de) = Disk();
		var lk = (WireEntDevice)EntityRegistry.Create( w, "gmod_wire_cd_lock", new Dictionary<string, object>() )!;
		var lock_ = Assert.IsType<GmodWireCdLock>( lk.Scripted );
		Assert.Equal( "gmod_wire_cd_lock", lk.ClassName );
		var le = (FakeEntity)f.EntityOf( lk )!;
		le.Pos = new Vec3( 100, 0, 0 );
		f.Found = new List<IGameEntity> { de, new FakeEntity( 5, "prop_physics" ) };
		Dev.Tick( w, 10 ); // first think after 0.25 s
		Assert.Equal( 0.0, Dev.N( lk, "Locked" ) );
		Dev.Tick( w, 20 );
		Assert.Equal( 1.0, Dev.N( lk, "Locked" ) );
		Assert.Equal( de.EntIndex, ((WireEntityRef)Dev.Out( lk, "DiskEntity" )).Target!.EntIndex );
		Assert.Same( lock_, d.Lock );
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
		var (w, f, dd, d, de) = Disk();
		var lk = (WireEntDevice)EntityRegistry.Create( w, "gmod_wire_cd_lock", new Dictionary<string, object>() )!;
		var lock_ = Assert.IsType<GmodWireCdLock>( lk.Scripted );
		f.Found = new List<IGameEntity> { de };
		Dev.Tick( w, 40 );
		Assert.Equal( 1.0, Dev.N( lk, "Locked" ) );
		d.Remove(); // ent:Remove(): the CallOnRemove of the weld runs
		Dev.Tick( w, 100 ); // the lock re-checks about once a second
		Assert.Equal( 0.0, Dev.N( lk, "Locked" ) );
		Assert.Null( lock_.Disk );
	}
}
