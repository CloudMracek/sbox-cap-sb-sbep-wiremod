using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Stargate;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>lua/stargate/shared/misc.lua: the lists the file fills.</summary>
public class MiscTests
{
	[Fact]
	public void TheListsOfMiscLuaAreFilled()
	{
		var W = new WireWorld(); W.Game = new FakeWorld();
		GateHost.For( W );
		StarGate.Misc();
		Assert.True( StarGate.MiscLoaded );
		Assert.Equal( 37, StarGate.SpawnList["Ramps"].Length );
		Assert.Equal( 19, StarGate.SpawnList["CapBuild"].Length );
		Assert.Equal( 22, StarGate.SpawnList["CatWalkBuild"].Length );
		Assert.Contains( "models/Madman07/ring_panel/goauld_panel.mdl", list.Get( "ButtonModels" ).Keys );
		var panel = (Dictionary<string, object?>)list.Get( "Wire_button_Models" )["models/Zsdaniel/ori-ringpanel/panel.mdl"]!;
		Assert.Equal( new Vec3( 0, 0, -5 ), (Vec3)panel["Position"]! );
		var npc = (Dictionary<string, object?>)list.Get( "CAP.NPC" )["npc_sg_soldier"]!;
		Assert.Equal( "npc_citizen", npc["Class"] );
		Assert.Equal( "models/ViktorK/player/scout_tau.mdl", player_manager.ValidModels["#pm_sg_soldier"] );
	}
}
