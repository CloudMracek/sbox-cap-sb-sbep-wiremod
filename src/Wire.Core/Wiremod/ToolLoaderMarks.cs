using System.Collections.Generic;
using Wire.Gmod;

namespace Wire;

// wire/tool_loader.lua, the part "For transmitting the yellow lines showing links between controllers and ents": WireLib.SendMarks.
// The net receivers (WireLinkedEntsRequest) are WireLib.LoadToolLoader / LoadToolLoaderClient in ToolLoader.cs.

public static partial class WireLib
{
	/// <summary>function WireLib.SendMarks(controller, marks): controller.WireLinkedEnts = marks or controller.Marks</summary>
	public static void SendMarks( Entity controller, List<Entity>? marks = null )
	{
		if ( !Entity.IsValid( controller ) ) return;
		controller["WireLinkedEnts"] = (object?)marks ?? controller["Marks"];
	}
}
