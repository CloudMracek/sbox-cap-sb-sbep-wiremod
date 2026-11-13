using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class SwepTests
{
	static (WireWorld W, FakeWorld F, FakePlayer Ply) Mk( int max = 24 )
	{
		var f = new FakeWorld { MaxPlayersValue = max };
		var w = new WireWorld { Game = f };
		var ply = new FakePlayer( 7, "Bob" );
		return (w, f, ply);
	}

	static (WireLasReceiver R, FakeEntity E) Receiver( WireWorld w, FakeWorld f )
	{
		var r = new WireLasReceiver( w );
		var e = new FakeEntity( 400, "gmod_wire_las_receiver" );
		f.AttachWireNode( r, e );
		return (r, e);
	}

	[Fact]
	public void LaserPointerLinksTogglesAndPoints()
	{
		var (w, f, ply) = Mk();
		var (r, e) = Receiver( w, f );
		var pointer = new WireLaserPointer( w, ply );
		Assert.Equal( "laserpointer", WireLaserPointer.SwepClass );

		ply.EyeTrace = new TraceResult { Entity = new FakeEntity( 5, "prop_physics" ), Hit = true };
		Assert.False( pointer.SecondaryAttack() );
		Assert.Null( pointer.Receiver );

		ply.EyeTrace = new TraceResult { Entity = e, Hit = true };
		f.AllowTool = false;
		Assert.False( pointer.SecondaryAttack() );
		f.AllowTool = true;
		Assert.True( pointer.SecondaryAttack() );
		Assert.Same( r, pointer.Receiver );
		Assert.Contains( "wire_las_receiver", f.ToolChecks );
		Assert.Contains( (3, "Linked Successfully!"), ply.Messages );

		pointer.PrimaryAttack();
		Assert.True( pointer.Pointing );
		Assert.True( pointer.LaserEnabled );
		Assert.Equal( 1.0, Dev.N( r, "Active" ) );

		ply.EyeTrace = new TraceResult { Entity = e, Hit = true, HitPos = new Vec3( 1, 2, 3 ) };
		pointer.Think();
		Assert.Equal( 1.0, Dev.N( r, "X" ) );
		Assert.Equal( 2.0, Dev.N( r, "Y" ) );
		Assert.Equal( 3.0, Dev.N( r, "Z" ) );
		Assert.Equal( new Vec3( 1, 2, 3 ), r.VPos );
		Assert.Equal( new Vec3( 1, 2, 3 ), (Vec3)Dev.Out( r, "Pos" ) );
		Assert.Same( ply.EyeTrace, Dev.Out( r, "RangerData" ) );

		pointer.PrimaryAttack();
		Assert.False( pointer.LaserEnabled );
		Assert.Equal( 0.0, Dev.N( r, "Active" ) );
	}

	[Fact]
	public void LaserPointerRelinksAfterDeath()
	{
		var (w, f, ply) = Mk();
		var (r, e) = Receiver( w, f );
		var old = new WireLaserPointer( w, ply ) { Receiver = r };
		WireLaserPointer.PostPlayerDeath( w, ply, old );
		var fresh = new WireLaserPointer( w );
		fresh.Equip( ply );
		Assert.Same( r, fresh.Receiver );
		Assert.Contains( (3, "Relinked Successfully!"), ply.Messages );
		var again = new WireLaserPointer( w );
		again.Equip( ply );
		Assert.Null( again.Receiver );
	}

	static (WireWorld W, FakeWorld F, FakePlayer Ply, WirePod Pod, FakeEntity PodEnt, WireRemoteController Rc) MkRc()
	{
		var (w, f, ply) = Mk();
		var pod = new WirePod( w );
		var ent = new FakeEntity( 401, "gmod_wire_pod" );
		f.AttachWireNode( pod, ent );
		ply.EyeTrace = new TraceResult { Entity = ent, Hit = true };
		return (w, f, ply, pod, ent, new WireRemoteController( w, ply ));
	}

	[Fact]
	public void RemoteControllerLinksOnlyPods()
	{
		var (w, f, ply, pod, ent, rc) = MkRc();
		Assert.Equal( "remotecontroller", WireRemoteController.SwepClass );
		f.AllowUse = false;
		rc.PrimaryAttack();
		Assert.Null( rc.Linked );
		f.AllowUse = true;
		rc.PrimaryAttack();
		Assert.Same( pod, rc.Linked );
		Assert.Contains( "Remote Controller linked.", ply.Chat );
		ply.EyeTrace = new TraceResult { Entity = new FakeEntity( 9, "prop_physics" ), Hit = true };
		rc.PrimaryAttack();
		Assert.Same( pod, rc.Linked );
	}

	[Fact]
	public void RemoteControllerUseKeyTakesAndReleasesControl()
	{
		var (w, f, ply, pod, ent, rc) = MkRc();
		rc.PrimaryAttack();
		ply.MoveType = 2;

		ply.Keys.Add( 32 );
		rc.Think();
		Assert.True( rc.Active );
		Assert.Equal( 0, ply.MoveType );
		Assert.Equal( new[] { false }, ply.ViewModelDraws );
		Assert.Same( ply, pod.GetPly() );
		Assert.Same( rc, pod.RC );
		Assert.Equal( false, WireRemoteController.PlayerNoClip( w, ply ) );

		ply.KeysLast.Add( 32 );
		rc.Think();
		Assert.True( rc.Active );
		ply.Keys.Clear(); ply.KeysLast.Clear();
		ply.Keys.Add( 32 );
		rc.Think();
		Assert.False( rc.Active );
		Assert.Equal( 2, ply.MoveType );
		Assert.Equal( new[] { false, true }, ply.ViewModelDraws );
		Assert.Null( pod.GetPly() );
		Assert.Null( WireRemoteController.PlayerNoClip( w, ply ) );
	}

	[Fact]
	public void RemoteControllerRefusesAPodInUse()
	{
		var (w, f, ply, pod, ent, rc) = MkRc();
		rc.PrimaryAttack();
		pod.PlayerEntered( new FakePlayer( 8, "Eve" ) );
		f.AllowTool = false;
		rc.On( ply );
		Assert.Contains( "Pod is in use.", ply.Chat );
		Assert.False( rc.Active );
		rc.Holster();
		rc.OnDrop();
		Assert.Null( rc.Linked );
	}
}
