using System.Linq;
using Wire.Menu;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>Spawnable=false classes with no model of their own are made by their stool, not stood as a box by the Q menu.</summary>
public class CapMenuModelTests
{
	[Fact]
	public void ModelessSpawnableFalseClassesAreNotInTheEntityList()
	{
		var classes = CapMenu.Entries.Select( CapMenu.ClassOf ).Where( c => c != null ).ToHashSet();
		foreach ( var c in new[] { "brazier", "ramp", "ramp_2", "sgu_ramp", "cap_console" } ) Assert.DoesNotContain( c, classes );
		Assert.Contains( "stargate_sg1", classes );
		Assert.Contains( CapMenu.Entries, e => e.Mode == "cap_tool_braziers" );
	}
}
