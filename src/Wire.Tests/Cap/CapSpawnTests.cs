using Wire.Entities;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The SpawnFunction placement table (lua/entities/*): position, yaw, pitch and freezing per class.</summary>
public class CapSpawnTests
{
	static readonly Vec3 Up = new( 0, 0, 1 );

	[Fact]
	public void GatesStandNinetyAboveTheHitFacingThePlayer()
	{
		var (pos, ang) = CapSpawn.Place( CapSpawn.RuleOf( "stargate_sg1" )!.Value, new Vec3( 10, 20, 30 ), Up, 90 );
		Assert.Equal( new Vec3( 10, 20, 120 ), pos );
		Assert.Equal( new Ang( 0, 270, 0 ), ang );
		Assert.Equal( 57, CapSpawn.RuleOf( "stargate_orlin" )!.Value.Lift );
	}

	[Fact]
	public void DhdsSinkBelowTheHitAndTiltFifteenDegrees()
	{
		var (pos, ang) = CapSpawn.Place( CapSpawn.RuleOf( "dhd_sg1" )!.Value, Vec3.Zero, Up, 0 );
		Assert.Equal( -14.8, pos.Z, 6 );
		Assert.Equal( new Ang( 15, 180, 0 ), ang );
		Assert.Equal( 0, CapSpawn.Place( CapSpawn.RuleOf( "dhd_city" )!.Value, Vec3.Zero, Up, 0 ).Ang.P );
	}

	[Fact]
	public void TurretsKeepTheAimYawAndRingPanelsStandOffTheSurface()
	{
		Assert.Equal( 45, CapSpawn.Place( CapSpawn.RuleOf( "sg_turret_destmed" )!.Value, Vec3.Zero, Up, 45 ).Ang.Y );
		var (pos, _) = CapSpawn.Place( CapSpawn.RuleOf( "ring_panel_goauld" )!.Value, Vec3.Zero, new Vec3( 1, 0, 0 ), 0 );
		Assert.Equal( new Vec3( 50, 0, 0 ), pos );
		Assert.True( CapSpawn.RuleOf( "ring_panel_goauld" )!.Value.Freeze );
	}

	[Fact]
	public void ClassesWithoutAnAngleStayAtZeroAndWrapNegativeYaw()
	{
		Assert.Equal( new Ang( 0, 0, 0 ), CapSpawn.Place( CapSpawn.RuleOf( "future_ramp" )!.Value, Vec3.Zero, Up, 123 ).Ang );
		Assert.Equal( 300, CapSpawn.Place( CapSpawn.RuleOf( "apple_core" )!.Value, Vec3.Zero, Up, 0 ).Ang.Y );
		Assert.Null( CapSpawn.RuleOf( "no_such_class" ) );
	}

	[Fact]
	public void EveryRuleNamesARegisteredClass()
	{
		foreach ( var e in CapCatalog.Entries ) _ = CapSpawn.RuleOf( e.Class );
		foreach ( var cls in new[] { "stargate_sg1", "dhd_sg1", "sg_turret_destmain", "stationary_railgun", "staff_stationary", "drone_launcher", "launcher_drones" } )
			Assert.True( EntityRegistry.Has( cls ), cls );
		Assert.Equal( "models/Madman07/ancient_rings/cover.mdl", CapCatalog.ModelOf( "ring_base_ancient" ) );
	}
}
