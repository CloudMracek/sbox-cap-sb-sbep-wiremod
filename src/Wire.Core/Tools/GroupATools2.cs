using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Tools;

/// <summary>wire_dataplug (lua/wire/stools/dataplug.lua): the left click makes the socket, the right click the plug.</summary>
public sealed class DataPlugTool : WireTool
{
	public override string ToolName => "dataplug";
	public override string DisplayName => "Data - Plug/Socket";
	public override string WireClass => "gmod_wire_datasocket";
	public override string PluralName => "Plugs and Sockets";
	public override string Category => "Advanced";
	// no SetupMax: MaxLimitName is the tool's default (Mode .. "s"), the convars are created by the file
	public override string MaxLimitName => Mode + "s";
	public override string? RightHelp => "Create/Update Plug";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/hammy/pci_slot.mdl", ["weldforce"] = "5000", ["attachrange"] = "5",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["WeldForce"] = Num( "weldforce" ), ["AttachRange"] = GroupAHelp.Clamp( Num( "attachrange" ), 1, 100 ),
	};

	/// <summary>list.Get("Wire_Socket_Models"): socket model, plug model and the angle added to the ghost.</summary>
	static readonly Dictionary<string, (string Plug, Ang Ang)> SocketData = new()
	{
		["models/bull/various/usb_socket.mdl"] = ("models/bull/various/usb_stick.mdl", new Ang( 0, 0, 0 )),
		["models/hammy/pci_slot.mdl"] = ("models/hammy/pci_card.mdl", new Ang( 90, 0, 0 )),
		["models/props_lab/tpplugholder_single.mdl"] = ("models/props_lab/tpplug.mdl", new Ang( 0, 0, 0 )),
		["models/wingf0x/altisasocket.mdl"] = ("models/wingf0x/isaplug.mdl", new Ang( 90, 0, 0 )),
		["models/wingf0x/ethernetsocket.mdl"] = ("models/wingf0x/ethernetplug.mdl", new Ang( 90, 0, 0 )),
		["models/wingf0x/hdmisocket.mdl"] = ("models/wingf0x/hdmiplug.mdl", new Ang( 90, 0, 0 )),
		["models/wingf0x/isasocket.mdl"] = ("models/wingf0x/isaplug.mdl", new Ang( 90, 0, 0 )),
		["models/fasteroid/plugs/usb_c_socket.mdl"] = ("models/fasteroid/plugs/usb_c_plug.mdl", new Ang( 90, 0, 0 )),
		["models/fasteroid/plugs/sd_card_socket.mdl"] = ("models/fasteroid/plugs/sd_card.mdl", new Ang( 90, 0, 0 )),
		["models/fasteroid/plugs/microusb_socket.mdl"] = ("models/fasteroid/plugs/microusb_plug.mdl", new Ang( 90, 0, 0 )),
	};
	const string DefaultSocket = "models/props_lab/tpplugholder_single.mdl";

	/// <summary>TOOL:GetModel(): the socket model (the plug model is <see cref="PlugModel"/>).</summary>
	public override string GetModel()
	{
		var model = Info( "model" );
		if ( !CheckValidModel( model ) || !SocketData.ContainsKey( model ) ) return DefaultSocket;
		return model;
	}
	string PlugModel => SocketData[GetModel()].Plug;

	protected override Ang? GetGhostAngle( TraceResult trace )
		=> SourceMath.VectorAngles( trace.HitNormal ) + SocketData[GetModel()].Ang - new Ang( 90, 0, 0 );

	public override bool RightClick( TraceResult trace )
	{
		if ( trace.Entity is { } te )
		{
			if ( te.IsPlayer() ) return false;
			if ( te.ClassName == "gmod_wire_dataplug" ) { Env.Setup( te, NoSettings ); return true; }
		}
		if ( !Env.IsValidPhysicsObject( trace.Entity, (int)trace.PhysicsBone ) ) return false;
		var plug = Env.MakeWireEnt( "gmod_wire_dataplug", trace.HitPos, GetAngle( trace ), PlugModel, NoSettings );
		if ( plug is not { IsValid: true } ) return false;
		Env.SetPos( plug, trace.HitPos - trace.HitNormal * Env.ObbMins( plug ).X );
		Env.Undo( "wiredataplug", new List<object> { plug } );
		Env.AddCleanup( "wire_dataplugs", plug );
		return true;
	}
}

/// <summary>wire_dataport (lua/wire/stools/dataport.lua)</summary>
public sealed class DataPortTool : WireTool
{
	public override string ToolName => "dataport";
	public override string DisplayName => "Data - Port";
	public override string WireClass => "gmod_wire_dataport";
	public override string PluralName => "Data Ports";
	public override string Category => "Advanced";
	public override string? LeftHelp => "Create/Update data port";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["model"] = "models/jaanus/wiretool/wiretool_gate.mdl" };
}

/// <summary>wire_datarate (lua/wire/stools/datarate.lua)</summary>
public sealed class DataRateTool : WireTool
{
	public override string ToolName => "datarate";
	public override string DisplayName => "Data - Transfer Bus";
	public override string WireClass => "gmod_wire_datarate";
	public override string PluralName => "Transfer Buses";
	public override string Category => "Advanced";
	public override string? LeftHelp => "Create/Update data transferrer";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["model"] = "models/jaanus/wiretool/wiretool_gate.mdl" };
}

/// <summary>wire_data_satellitedish (lua/wire/stools/data_satellitedish.lua): links a dish to a data transferer.</summary>
public sealed class DataSatelliteDishTool : WireTool
{
	public override string ToolName => "data_satellitedish";
	public override string DisplayName => "Satellite Dish";
	public override string WireClass => "gmod_wire_data_satellitedish";
	public override string PluralName => "Satellite Dishs";
	public override string Category => "Memory";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["model"] = "models/props_wasteland/prison_lamp001c.mdl" };
	public override bool ReloadSetsModel => true;
	public override bool? SingleLink => true;
	public override string LinkedName => "Wire Transferer";
	public override string? RightHelp => "Select a " + DisplayName + " to link";
	public override string? ReloadHelp => "Unlink everything from a " + DisplayName;

	protected override (bool Ok, string? Error) Link( IGameEntity c, IGameEntity t )
		=> Env.LookupDevice( c ) is WireDataSatelliteDish d ? d.LinkEnt( Env.LookupDevice( t ) ) : (false, null);
	protected override (bool Ok, string? Error) Unlink( IGameEntity c, IGameEntity t )
		=> Env.LookupDevice( c ) is WireDataSatelliteDish d ? (d.UnlinkEnt(), null) : (false, null);
	// the dish has no ClearEntities: Reload on it calls ENT:UnlinkEnt()
	protected override bool ClearEntities( IGameEntity c ) => false;
	protected override void UnlinkAll( IGameEntity c ) { if ( Env.LookupDevice( c ) is WireDataSatelliteDish d ) d.UnlinkEnt(); }
}

/// <summary>wire_data_store (lua/wire/stools/data_store.lua)</summary>
public sealed class DataStoreTool : WireTool
{
	public override string ToolName => "data_store";
	public override string DisplayName => "Store";
	public override string WireClass => "gmod_wire_data_store";
	public override string PluralName => "Data Stores";
	public override string Category => "Memory";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["model"] = "models/jaanus/wiretool/wiretool_range.mdl" };
}

/// <summary>wire_data_transferer (lua/wire/stools/data_transferer.lua); its model convar is spelled "Model" (convar names are case-insensitive)</summary>
public sealed class DataTransfererTool : WireTool
{
	public override string ToolName => "data_transferer";
	public override string DisplayName => "Transferer";
	public override string WireClass => "gmod_wire_data_transferer";
	public override string PluralName => "Transferers";
	public override string Category => "Memory";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["Model"] = "models/jaanus/wiretool/wiretool_siren.mdl", ["Range"] = "25000", ["DefaultZero"] = "0", ["IgnoreZero"] = "0",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["Range"] = Num( "Range" ), ["DefaultZero"] = Num( "DefaultZero" ) != 0, ["IgnoreZero"] = Num( "IgnoreZero" ) != 0,
	};
}

/// <summary>wire_detonator (lua/wire/stools/detonator.lua): the new detonator targets the entity it was placed on.</summary>
public sealed class DetonatorTool : WireTool
{
	public override string ToolName => "detonator";
	public override string DisplayName => "Detonator";
	public override string WireClass => "gmod_wire_detonator";
	public override string PluralName => "Detonators";
	public override string Category => "Physics";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["damage"] = "1", ["model"] = "models/props_combine/breenclock.mdl",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object> { ["damage"] = Num( "damage" ) };

	protected override IGameEntity? MakeEnt( string model, Ang ang, TraceResult trace )
	{
		var ent = base.MakeEnt( model, ang, trace );
		if ( ent != null && Env.LookupDevice( ent ) is WireDetonator d ) d.Target = trace.Entity;
		return ent;
	}
}

/// <summary>wire_dhdd (lua/wire/stools/dhdd.lua): the model convar exists on the client only, so the server falls back to the oil drum.</summary>
public sealed class DhddTool : WireTool
{
	public override string ToolName => "dhdd";
	public override string DisplayName => "DHDD";
	public override string WireClass => "gmod_wire_dhdd";
	public override string PluralName => "DHDDs";
	public override string Category => "Memory";
	public override string? FallbackModel => "models/props_c17/oildrum001.mdl";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["model"] = "models/jaanus/wiretool/wiretool_gate.mdl" };
}

/// <summary>wire_digitalscreen (lua/wire/stools/digitalscreen.lua)</summary>
public sealed class DigitalScreenTool : WireTool
{
	public override string ToolName => "digitalscreen";
	public override string DisplayName => "Digital Screen";
	public override string WireClass => "gmod_wire_digitalscreen";
	public override string PluralName => "Digital Screens";
	public override string Category => "Visuals/Screens";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/props_lab/monitor01b.mdl", ["width"] = "32", ["height"] = "32", ["createflat"] = "0", ["interactive"] = "1",
	};

	// width and height are GetClientInfo strings; the screen reads them as numbers (not a number: the default 32)
	public override IReadOnlyDictionary<string, object> GetConVars()
	{
		var d = new Dictionary<string, object>();
		if ( Lua.ToNumber( Info( "width" ) ) is { } w ) d["ScreenWidth"] = w;
		if ( Lua.ToNumber( Info( "height" ) ) is { } h ) d["ScreenHeight"] = h;
		d["IsInteractive"] = Num( "interactive" );
		return d;
	}
}

/// <summary>wire_dual_input (lua/wire/stools/dual_input.lua)</summary>
public sealed class DualInputTool : WireTool
{
	public override string ToolName => "dual_input";
	public override string DisplayName => "Dual Input";
	public override string WireClass => "gmod_wire_dual_input";
	public override string PluralName => "Dual Inputs";
	public override string Category => "Input, Output/Keyboard Interaction";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/beer/wiremod/numpad.mdl", ["modelsize"] = "", ["keygroup"] = "7", ["keygroup2"] = "4", ["toggle"] = "0",
		["value_off"] = "0", ["value_on"] = "1", ["value_on2"] = "-1",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["keygroup"] = Num( "keygroup" ), ["keygroup2"] = Num( "keygroup2" ), ["toggle"] = Num( "toggle" ),
		["value_off"] = Num( "value_off" ), ["value_on"] = Num( "value_on" ), ["value_on2"] = Num( "value_on2" ),
	};
}

/// <summary>wire_dynamic_button (lua/wire/stools/dynamic_button.lua)</summary>
public sealed class DynamicButtonTool : WireTool
{
	public override string ToolName => "dynamic_button";
	public override string DisplayName => "Dynamic Button";
	public override string WireClass => "gmod_wire_dynamic_button";
	public override string PluralName => "Dynamic Buttons";
	public override string Category => "Input, Output";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/bull/ranger.mdl", ["model_category"] = "dynamic_button", ["toggle"] = "0", ["value_off"] = "0", ["value_on"] = "1",
		["description"] = "", ["entityout"] = "0", ["material_on"] = "bull/dynamic_button_1", ["material_off"] = "bull/dynamic_button_0",
		["on_r"] = "0", ["on_g"] = "255", ["on_b"] = "0", ["off_r"] = "255", ["off_g"] = "0", ["off_b"] = "0",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["toggle"] = Num( "toggle" ) != 0, ["value_on"] = Num( "value_on" ), ["value_off"] = Num( "value_off" ),
		["description"] = Info( "description" ), ["entityout"] = Num( "entityout" ) != 0,
		["material_on"] = Info( "material_on" ), ["material_off"] = Info( "material_off" ),
		["on_r"] = Num( "on_r" ), ["on_g"] = Num( "on_g" ), ["on_b"] = Num( "on_b" ),
		["off_r"] = Num( "off_r" ), ["off_g"] = Num( "off_g" ), ["off_b"] = Num( "off_b" ),
	};
}
