using System.Collections.Generic;
using Wire.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/sh_modelplug.lua, whole, in the order of the Lua file.

/// <summary>ModelPlug = ModelPlug or {} (the client half, cl_modelplug.lua, is not translated yet).</summary>
public static partial class ModelPlug
{
	public static void ListAddModels( string listName, IList<string> models, object? value = null )
	{
		value ??= new Dictionary<string, object?>();
		foreach ( var v in models )
		{
			list.Set( listName, v, value );
		}
	}

	public static void ListAddGenerics( string listName, IDictionary<string, object?> tbl )
	{
		foreach ( var (k, v) in tbl )
		{
			list.Set( listName, k, v );
		}
	}

	static Dictionary<string, object?> Socket( Ang ang, string plug, Vec3 pos ) => new() { ["ang"] = ang, ["plug"] = plug, ["pos"] = pos };

	/// <summary>The file level of sh_modelplug.lua.</summary>
	public static void Load()
	{
		ListAddGenerics( "Wire_Socket_Models", new Dictionary<string, object?>
		{
			["models/bull/various/usb_socket.mdl"] = Socket( new Ang( 0, 0, 0 ), "models/bull/various/usb_stick.mdl", new Vec3( 8, 0, 0 ) ),
			["models/hammy/pci_slot.mdl"] = Socket( new Ang( 90, 0, 0 ), "models/hammy/pci_card.mdl", new Vec3( 0, 0, 0 ) ),
			["models/props_lab/tpplugholder_single.mdl"] = Socket( new Ang( 0, 0, 0 ), "models/props_lab/tpplug.mdl", new Vec3( 5, 13, 10 ) ),
			["models/wingf0x/altisasocket.mdl"] = Socket( new Ang( 90, 0, 0 ), "models/wingf0x/isaplug.mdl", new Vec3( 0, 0, 2.6 ) ),
			["models/wingf0x/ethernetsocket.mdl"] = Socket( new Ang( 90, 0, 0 ), "models/wingf0x/ethernetplug.mdl", new Vec3( 0, 0, 0 ) ),
			["models/wingf0x/hdmisocket.mdl"] = Socket( new Ang( 90, 0, 0 ), "models/wingf0x/hdmiplug.mdl", new Vec3( 0, 0, 0 ) ),
			["models/wingf0x/isasocket.mdl"] = Socket( new Ang( 90, 0, 0 ), "models/wingf0x/isaplug.mdl", new Vec3( 0, 0, 0 ) ),
			["models/fasteroid/plugs/usb_c_socket.mdl"] = Socket( new Ang( 90, 0, 0 ), "models/fasteroid/plugs/usb_c_plug.mdl", new Vec3( 0, 0, 0 ) ),
			["models/fasteroid/plugs/sd_card_socket.mdl"] = Socket( new Ang( 90, 0, 0 ), "models/fasteroid/plugs/sd_card.mdl", new Vec3( 0, 0, 0 ) ),
			["models/fasteroid/plugs/microusb_socket.mdl"] = Socket( new Ang( 90, 0, 0 ), "models/fasteroid/plugs/microusb_plug.mdl", new Vec3( 0, 0, 0 ) ),
		} );

		hook.Run( "ModelPlugLuaRefresh" );
	}
}
