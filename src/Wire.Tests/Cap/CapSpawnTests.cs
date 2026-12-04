using Wire.Entities;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The class registry and the model of each CAP entity (the SpawnFunction placement table CapSpawn is gone: every class has its own translated ENT:SpawnFunction).</summary>
public class CapSpawnTests
{
	[Fact]
	public void TheTranslatedClassesAreRegistered()
	{
		foreach ( var cls in new[] { "stargate_sg1", "dhd_sg1", "sg_turret_destmain", "sg_turret_base", "sg_turret_part", "stationary_railgun", "staff_stationary", "drone_launcher", "launcher_drones" } )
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
