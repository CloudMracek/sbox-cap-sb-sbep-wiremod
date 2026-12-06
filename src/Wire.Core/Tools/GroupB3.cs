using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Tools;





/// <summary>wire_keyboard (lua/wire/stools/keyboard.lua); the Lua also lists the "Vehicle Control" category (Wire_MultiCategories).</summary>
public sealed class KeyboardTool : LinkToolB
{
	public override string ToolName => "keyboard";
	public override string DisplayName => "Keyboard";
	public override string WireClass => "gmod_wire_keyboard";
	public override string PluralName => "Keyboards";
	public override string Category => "Input, Output/Keyboard Interaction";
	public override IReadOnlyList<string>? MultiCategories => new[] { "Vehicle Control" };
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_input.mdl", ["sync"] = "1", ["layout"] = "American", ["autobuffer"] = "1",
		["leavekey"] = "81", // KEY_LALT
		["enterkeyascii"] = "1",
	};
	public override bool? SingleLink => true;
	public override string LinkedName => "vehicle";

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["AutoBuffer"] = Num( "autobuffer" ) != 0, ["Synchronous"] = Num( "sync" ) != 0, ["EnterKeyAscii"] = Num( "enterkeyascii" ) != 0,
	};

	protected override (bool Ok, string? Error) Link( IGameEntity controller, IGameEntity target ) => Dev<WireKeyboard>( controller )?.LinkEnt( target ) ?? (false, null);
	protected override (bool Ok, string? Error) Unlink( IGameEntity controller, IGameEntity target ) => (Dev<WireKeyboard>( controller )?.UnlinkEnt() ?? false, null);
	protected override void UnlinkAll( IGameEntity controller ) => Dev<WireKeyboard>( controller )?.UnlinkEnt();
}

