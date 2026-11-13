using System.Linq;
using Wire.Menu;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

public class MenuToolCoverageTests
{
	[Fact]
	public void EveryMenuToolIsInTheRegistryOrHandledByTheEngineLayer()
	{
		var engineSide = new[] { WireAdvNames.Adv, WireAdvNames.Debugger };
		var missing = ToolMenuData.Tools.Where( e => !WireMenu.IsOptions( e ) && !ToolRegistry.Has( e.Short ) && !engineSide.Contains( e.Short ) ).Select( e => e.Short ).ToList();
		Assert.Empty( missing );
	}
}
