using System;
using System.Collections.Generic;

namespace Wire.Tools;

public static class ToolsGroupA
{
	public static IEnumerable<Func<WireTool>> All => new Func<WireTool>[]
	{
		() => new SevenSegTool(), () => new AddressBusTool(),
		() => new BalloonDeployerTool(), () => new CdDiskTool(),
		() => new CdRayTool(), 
		() => new DataPlugTool(), 
		() => new DetonatorTool(),
	};
}

