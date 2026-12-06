using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/autorun/wire_load.lua
// The includes translated so far, in the order of the Lua file (shared includes, server includes, client includes). The files not translated yet
// are listed in docs/wiremod-parity.md; they stay out of this list until they are.
public static class WireLoad
{
	/// <summary>The file level of wire_load.lua of one world: SERVER then CLIENT blocks (one process holds both realms here).</summary>
	public static void Load()
	{
		// shared includes
		ModelPlug.Load(); // include("wire/sh_modelplug.lua")
		WireLib.LoadShared(); // include("wire/wireshared.lua"), the SERVER half and the shared part
		WireLib.LoadWirelib(); // include("wire/server/wirelib.lua"), the file level code
		WireLib.LoadDebuggerlib(); // include("wire/server/debuggerlib.lua")
		WireLib.LoadSentsRegistry(); // include("wire/server/sents_registry.lua")
		WireLib.LoadWireMapInterface(); // include("wire/server/wire_map_interface.lua")
		WireLib.LoadSharedClient(); // include("wire/wireshared.lua"), the CLIENT half
		// include("wire/wirenet.lua"), the SERVER half and the CLIENT half
		WireLib.LoadNet();
		WireLib.LoadNetClient();
		// include("wire/wire_paths.lua")
		WireLib.LoadPaths();
		WireLib.LoadPathsClient();
		// include("wire/timedpairs.lua"), the SERVER and the CLIENT hook
		WireLib.LoadTimedpairs();
		WireLib.LoadTimedpairsClient();

		WireLib.LoadWiregates(); // include("wire/wiregates.lua")
		WireLib.LoadWireAdvServer(); // the SERVER block of weapons/gmod_tool/stools/wire_adv.lua
		WireLib.LoadToolLoader(); // include("wire/tool_loader.lua"), the net messages (SERVER)
		WireLib.LoadToolLoaderClient(); // the CLIENT receiver

		// client includes
		ClWirelib.LoadClient(); // include("wire/client/cl_wirelib.lua")
		ModelPlug.LoadClient(); // include("wire/client/cl_modelplug.lua")

		// lua/entities/base_wire_entity.lua: GMod registers the scripted entities after the autorun files; its file level runs in both realms
		BaseWireEntity.Load();
		BaseWireEntity.LoadClient();
		WireEntities.Load(); // the lua/entities/gmod_wire_*.lua files translated so far
	}
}
