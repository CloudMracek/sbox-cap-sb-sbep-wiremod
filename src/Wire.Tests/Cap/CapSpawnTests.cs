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

	[Fact]
	public void ModelOfFollowsTheLuaEntityEvenForClassesTheMenuDoesNotList()
	{
		// ENT.Model of the vehicles (the generated specs had the last model literal of the file, or none)
		Assert.Equal( "models/Iziraider/shuttle/shuttle.mdl", CapCatalog.ModelOf( "sg_vehicle_shuttle" ) );
		Assert.Equal( "models/James/teltac/teltac.mdl", CapCatalog.ModelOf( "sg_vehicle_teltac" ) );
		Assert.Equal( "models/Madman07/F302/body.mdl", CapCatalog.ModelOf( "sg_vehicle_f302" ) );
		Assert.Equal( "models/Madman07/wraith_dart/wraith_dart.mdl", CapCatalog.ModelOf( "sg_vehicle_dart" ) );
		// projectiles are not in the menu but their Initialize SetModel()s
		Assert.Equal( "models/Madman07/F302/missile.mdl", CapCatalog.ModelOf( "302missile" ) );
		Assert.Equal( "models/miriam/minidrone/minidrone.mdl", CapCatalog.ModelOf( "mini_drone" ) );
		// wire entities with a model of their own in Initialize
		Assert.Equal( "models/props_lab/tpplug.mdl", CapCatalog.ModelOf( "gmod_wire_fx_emitter" ) );
		Assert.Equal( "", CapCatalog.ModelOf( "no_such_class" ) );
	}

	[Fact]
	public void ModelOfDoesNotRunTheRemoveOfAClassItOnlyLooksAt()
	{
		// base_sb_star1 ENT:Remove: table.remove(TrueSun, self:GetPos()) is a Lua argument error; reading the model must not call it
		Assert.Equal( "", CapCatalog.ModelOf( "base_sb_star1" ) );
		Assert.Equal( "", CapCatalog.ModelOf( "base_sb_star2" ) );
	}
}
