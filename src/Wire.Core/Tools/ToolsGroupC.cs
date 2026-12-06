using System;
using System.Collections.Generic;

namespace Wire.Tools;

public static class ToolsGroupC
{
	public static IEnumerable<Func<WireTool>> All => new Func<WireTool>[]
	{
		() => new LampTool(),
		() => new LatchTool(),
		
		
		() => new PlugTool(),
		
		
		
	};
}

















