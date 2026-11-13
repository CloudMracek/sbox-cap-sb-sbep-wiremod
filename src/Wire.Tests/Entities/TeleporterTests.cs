using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class TeleporterTests
{
	static (WireWorld W, FakeWorld F, WireTeleporter T, FakeEntity Me, FakeEntity Prop) Mk()
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var t = new WireTeleporter( w );
		Assert.Equal( "gmod_wire_teleporter", t.ClassName );
		var me = (FakeEntity)f.EntityOf( t )!;
		me.Phys = new FakePhysics();
		var prop = new FakeEntity( 600, "prop_physics" ) { Pos = new Vec3( 10, 0, 0 ), Phys = new FakePhysics { Pos = new Vec3( 10, 0, 0 ) } };
		f.Constraints.Add( new System.Collections.Generic.List<IGameEntity> { me, prop } );
		return (w, f, t, me, prop);
	}

	[Fact]
	public void OverlayAndTargetInputs()
	{
		var (w, f, t, me, _) = Mk();
		Assert.Equal( "Target Position = 0 0 0\nTarget Angle = 0 0 0\nSounds = Yes\nEffects = Yes", t.OverlayText );
		Dev.Set( Dev.Drive( t, "TargetPos" ), new Vec3( 1, 2, 3 ) );
		Dev.Set( Dev.Drive( t, "Y" ), 7.0 );
		Dev.Set( Dev.Drive( t, "Sound" ), 0.0 );
		t.Setup( false, false );
		Assert.Equal( "Target Position = 1 7 3\nTarget Angle = 0 0 0\nSounds = No\nEffects = No", t.OverlayText );
	}

	[Fact]
	public void RefusesAnOutOfWorldTargetAndAnUnchangedPose()
	{
		var (w, f, t, me, prop) = Mk();
		Dev.Set( Dev.Drive( t, "TargetPos" ), new Vec3( 9999, 0, 0 ) );
		f.InWorld = p => p.X < 5000;
		var j = Dev.Drive( t, "Jump" );
		Dev.Set( j, 1.0 );
		Assert.Contains( "emit buttons/button8.wav 75 - -", me.Log );
		Assert.False( t.Jumping );
		Dev.Set( j, 0.0 );
		Dev.Set( Dev.Drive( t, "TargetPos" ), new Vec3( 0, 0, 0 ) ); // the spot it already stands on
		me.Log.Clear();
		Dev.Set( j, 1.0 );
		Assert.Equal( new[] { "emit buttons/button8.wav 75 - -" }, me.Log.Where( l => l.StartsWith( "emit" ) ).ToArray() );
		Dev.Tick( w, 10 );
		Assert.Equal( new Vec3( 10, 0, 0 ), prop.Pos );
	}

	[Fact]
	public void RefusesWhenAnotherEntityWouldLeaveTheWorld()
	{
		var (w, f, t, me, prop) = Mk();
		Dev.Set( Dev.Drive( t, "TargetPos" ), new Vec3( 100, 0, 0 ) );
		f.InWorld = p => p.X < 105; // the teleporter fits (100), the prop (110) does not
		Dev.Set( Dev.Drive( t, "Jump" ), 1.0 );
		Assert.False( t.Jumping );
		Dev.Tick( w, 10 );
		Assert.Equal( new Vec3( 0, 0, 0 ), me.Pos );
	}

	[Fact]
	public void JumpMovesTheContraptionAfterShortDelayAndCoolsDown()
	{
		var (w, f, t, me, prop) = Mk();
		prop.Velocity = new Vec3( 0, 0, 5 );
		Dev.Set( Dev.Drive( t, "TargetPos" ), new Vec3( 100, 200, 0 ) );
		var j = Dev.Drive( t, "Jump" );
		Dev.Set( j, 1.0 );
		Assert.True( t.Jumping );
		Assert.Equal( new Vec3( 0, 0, 0 ), me.Pos ); // 0.05 s later
		Assert.Contains( "emit ambient/levels/citadel/weapon_disintegrate2.wav 75 - -", me.Log );
		// the teleporter itself, then every constrained entity (the teleporter included again)
		Assert.Equal( new[] { ("jump_out", 100), ("jump_out", 100), ("jump_out", 600) }, f.EntityEffects.Select( e => (e.Name, e.Ent) ).ToArray() );
		Dev.Tick( w, 4 ); // 0.06 s
		Assert.Equal( new Vec3( 100, 200, 0 ), me.Pos );
		Assert.Equal( new Vec3( 110, 200, 0 ), prop.Pos );
		Assert.Contains( "emit npc/turret_floor/die.wav 450 70 -", me.Log );
		Assert.Equal( new Vec3( 0, 0, 5 ), prop.Phys!.Velocity ); // velocity carried over
		Assert.Contains( "entvel -0,-0,-5", prop.Log ); // the entity's own velocity is reversed first
		Assert.Equal( 1, prop.Phys.Wakes );
		Assert.Equal( new[] { 100, 600 }, f.PropSpawned.OrderBy( x => x ).ToArray() ); // the teleporter before the jump, the prop after
		Assert.Equal( new[] { "jump_out", "jump_out", "jump_out", "jump_in", "jump_in" }, f.EntityEffects.Select( e => e.Name ).ToArray() );
		// the cooldown (cvar default 1 s) blocks a second jump
		Dev.Set( Dev.Drive( t, "TargetPos" ), new Vec3( 0, 0, 0 ) );
		Dev.Set( j, 0.0 );
		Dev.Set( j, 1.0 );
		Assert.Equal( new Vec3( 100, 200, 0 ), me.Pos );
		Dev.Tick( w, 80 );
		Assert.False( t.Jumping );
		Dev.Set( j, 0.0 );
		Dev.Set( j, 1.0 );
		Dev.Tick( w, 5 );
		Assert.Equal( new Vec3( 0, 0, 0 ), me.Pos );
		Assert.Equal( new Vec3( 10, 0, 0 ), prop.Pos );
	}

	[Fact]
	public void TargetAngleRotatesTheContraption()
	{
		var (w, f, t, me, prop) = Mk();
		Dev.Set( Dev.Drive( t, "TargetPos" ), new Vec3( 100, 0, 0 ) );
		Dev.Set( Dev.Drive( t, "TargetAngle" ), new Ang( 0, 90, 0 ) );
		Dev.Set( Dev.Drive( t, "Jump" ), 1.0 );
		Dev.Tick( w, 5 );
		Assert.Equal( 90.0, me.Yaw );
		Assert.Equal( 100.0, prop.Pos.X, 3 );
		Assert.Equal( 10.0, prop.Pos.Y, 3 );
		Assert.Equal( 90.0, prop.Yaw, 3 );
	}

	[Fact]
	public void WithoutAnAngleTheOrientationIsKept()
	{
		var (w, f, t, me, prop) = Mk();
		Dev.Set( Dev.Drive( t, "TargetPos" ), new Vec3( 100, 0, 0 ) );
		Dev.Set( Dev.Drive( t, "Jump" ), 1.0 );
		Dev.Tick( w, 5 );
		Assert.Equal( 0.0, me.Yaw );
		Assert.Equal( new Vec3( 110, 0, 0 ), prop.Pos );
	}

	[Fact]
	public void ParentedEntitiesAreNotMovedAndHoverballsRetarget()
	{
		var (w, f, t, me, prop) = Mk();
		var attached = new FakeEntity( 601, "prop_physics" ) { Pos = new Vec3( 20, 0, 0 ), Phys = new FakePhysics(), Parent = prop };
		var hover = new FakeEntity( 602, "gmod_wire_hoverball" ) { Pos = new Vec3( 30, 0, 0 ), Phys = new FakePhysics() };
		f.Constraints[0].AddRange( new IGameEntity[] { attached, hover } );
		Dev.Set( Dev.Drive( t, "TargetPos" ), new Vec3( 100, 0, 50 ) );
		Dev.Set( Dev.Drive( t, "Jump" ), 1.0 );
		Dev.Tick( w, 5 );
		Assert.Equal( new Vec3( 20, 0, 0 ), attached.Pos );
		Assert.Contains( "hoverz 50", hover.Log );
		Assert.Equal( new Vec3( 130, 0, 50 ), hover.Pos );
		Assert.Equal( 4, f.EntityEffects.Count( e => e.Name == "jump_in" ) ); // the parented one gets the effect too
	}

	[Fact]
	public void SoundAndEffectSettingsSilenceTheJump()
	{
		var (w, f, t, me, prop) = Mk();
		t.Setup( false, false );
		Dev.Set( Dev.Drive( t, "TargetPos" ), new Vec3( 100, 0, 0 ) );
		Dev.Set( Dev.Drive( t, "Jump" ), 1.0 );
		Dev.Tick( w, 5 );
		Assert.Empty( f.EntityEffects );
		Assert.DoesNotContain( me.Log, l => l.StartsWith( "emit" ) );
		Assert.Equal( new Vec3( 110, 0, 0 ), prop.Pos );
	}
}
