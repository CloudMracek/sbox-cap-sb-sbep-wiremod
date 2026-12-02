using System.Linq;
using Wire.Menu;
using Xunit;

namespace Wire.Tests.Ui;

public class SpaceMenuTests
{
	[Fact]
	public void SbepStoolsAreOnTheSpacebuildTab()
	{
		var modes = SpaceMenu.Entries( SpaceMenu.SpacebuildTab ).Select( e => e.Short ).ToHashSet();
		foreach ( var n in new[] { "sbep_door", "sbep_docking_clamp", "sbep_part_spawner", "sbep_part_assembler", "sbep_lift_designer", "sbep_smb_skin_selector", "gyropod_advanced", "wireless_gyropod" } )
			Assert.Contains( n, modes );
		Assert.All( SpaceMenu.Entries( SpaceMenu.SpacebuildTab ), e => Assert.Equal( "SBEP", e.Category ) );
	}

	[Fact]
	public void CafRdAndLsStoolsAreOnTheCafTab()
	{
		var entries = SpaceMenu.Entries( SpaceMenu.CafTab );
		var modes = entries.Select( e => e.Short ).ToHashSet();
		foreach ( var n in new[] { "rd3_dev_link", "rd3_dev_link2", "rd3_dev_link3", "rd3_dev_link_adv", "rd3_dev_link_valve", "rd3_dev_link_en_valve", "rd3_resdebug", "startup_tool", "grav_plate",
			"ls3_energysystems", "ls3_environmental_control", "ls3_other", "ls3_other_lights", "ls3_receptacles", "pumps", "resourcenodes", "sb_dev_plants", "sb_terraformer", "valves" } )
			Assert.Contains( n, modes );
		Assert.DoesNotContain( entries, e => e.Short.StartsWith( "wire_" ) || e.Short == "stargate_dhd" );
	}
}
