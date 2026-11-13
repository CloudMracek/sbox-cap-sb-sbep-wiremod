using System;
using System.Collections.Generic;

namespace Wire.Tools;

public static class ToolsGroupE
{
	public static IEnumerable<Func<WireTool>> All => new Func<WireTool>[]
	{
		() => new ClutchTool(),
		() => new HudIndicatorTool(),
		() => new GatesTool(),
		() => new VThrusterTool(),
		() => new HydraulicTool(),
		() => new MotorTool(),
		() => new GpuTool(),
		() => new SpuTool(),
		() => new CpuTool(),
		() => new FpgaTool(),
		() => new EgpTool(),
		() => new Expression2Tool(),
		() => new NamerTool(),
		() => new DebuggerTool(),
		() => new AdvTool(),
	};
}
