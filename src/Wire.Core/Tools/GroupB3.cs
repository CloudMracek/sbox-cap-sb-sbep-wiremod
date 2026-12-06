using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Tools;

/// <summary>wire_igniter (lua/wire/stools/igniter.lua)</summary>
public sealed class IgniterTool : WireTool
{
	public override string ToolName => "igniter";
	public override string DisplayName => "Igniter";
	public override string WireClass => "gmod_wire_igniter";
	public override string PluralName => "Igniters";
	public override string Category => "Physics";
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string>
	{
		["trgply"] = "0", ["range"] = "2048", ["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["TargetPlayers"] = Num( "trgply" ) != 0, ["Range"] = Num( "range" ),
	};
}

/// <summary>wire_indicator (lua/wire/stools/indicator.lua)</summary>
public sealed class IndicatorTool : WireTool
{
	public override string ToolName => "indicator";
	public override string DisplayName => "Indicator";
	public override string WireClass => "gmod_wire_indicator";
	public override string PluralName => "Indicators";
	public override string Category => "Visuals/Indicators";
	public override int MaxDefault => 21;
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string>
	{
		["model"] = "models/jaanus/wiretool/wiretool_siren.mdl", ["a"] = "0", ["ar"] = "255", ["ag"] = "0", ["ab"] = "0", ["aa"] = "255",
		["b"] = "1", ["br"] = "0", ["bg"] = "255", ["bb"] = "0", ["ba"] = "255", ["material"] = "models/debug/debugwhite", ["rotate90"] = "0",
	};

	double C( string n ) => Math.Clamp( Num( n ), 0, 255 );

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["a"] = Num( "a" ), ["ar"] = C( "ar" ), ["ag"] = C( "ag" ), ["ab"] = C( "ab" ), ["aa"] = C( "aa" ),
		["b"] = Num( "b" ), ["br"] = C( "br" ), ["bg"] = C( "bg" ), ["bb"] = C( "bb" ), ["ba"] = C( "ba" ),
	};

	protected override void PostMake( IGameEntity ent, TraceResult trace )
		=> Env.StoreEntityModifier( ent, "material", new Dictionary<string, object> { ["MaterialOverride"] = Info( "material" ) } );

	static bool IsClock( string m ) => m == "models/props_trainstation/trainstation_clock001.mdl" || m == "models/segment.mdl" || m == "models/segment2.mdl";

	public override Ang GetAngle( TraceResult trace )
	{
		var ang = SourceMath.VectorAngles( trace.HitNormal );
		var model = GetModel();
		if ( model == "models/props_borealis/bluebarrel001.mdl" || model == "models/props_junk/PopCan01a.mdl" ) return ang + new Ang( -90, 0, 0 );
		if ( IsClock( model ) ) return ang + new Ang( 0, 0, Num( "rotate90" ) * 90 );
		return ang with { P = ang.P + 90 };
	}

	protected override double? GetGhostMin( Vec3 min, TraceResult trace ) => IsClock( GetModel() ) ? min.X : min.Z;
}

/// <summary>wire_input (lua/wire/stools/input.lua)</summary>
public sealed class InputTool : WireTool
{
	public override string ToolName => "input";
	public override string DisplayName => "Numpad Input";
	public override string WireClass => "gmod_wire_input";
	public override string PluralName => "Numpad Inputs";
	public override string Category => "Input, Output/Keyboard Interaction";
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string>
	{
		["model"] = "models/beer/wiremod/numpad.mdl", ["modelsize"] = "", ["keygroup"] = "7", ["toggle"] = "0", ["value_off"] = "0", ["value_on"] = "1",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["keygroup"] = Num( "keygroup" ), ["toggle"] = Num( "toggle" ), ["value_off"] = Num( "value_off" ), ["value_on"] = Num( "value_on" ),
	};
}

/// <summary>wire_interactiveprop (lua/wire/stools/interactiveprop.lua); its GetDataTables returns an empty table.</summary>
public sealed class InteractivePropTool : WireTool
{
	public override string ToolName => "interactiveprop";
	public override string DisplayName => "Interactive Prop";
	public override string WireClass => "gmod_wire_interactiveprop";
	public override string PluralName => "Interactive Props";
	public override string Category => "Input, Output";
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string> { ["model"] = "models/props_lab/receiver01a.mdl" };
}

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

/// <summary>wire_keypad (lua/wire/stools/keypad.lua)</summary>
public sealed class KeypadTool : WireTool
{
	public override string ToolName => "keypad";
	public override string DisplayName => "Keypad";
	public override string WireClass => "gmod_wire_keypad";
	public override string PluralName => "Keypads";
	public override string Category => "Input, Output";
	public override int MaxDefault => 10;
	public override IReadOnlyDictionary<string, string> ClientConVar { get; } = new Dictionary<string, string>
	{
		["model"] = "models/props_lab/keypad.mdl", ["password"] = "", ["secure"] = "0", ["createflat"] = "1",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["Password"] = E2.Lib.Hashes.Crc( Info( "password" ) ), ["Secure"] = Num( "secure" ) != 0,
	};

	/// <summary>TOOL:CheckPassword: the password convar is read as a number (so "" is 0), its text may not contain a 0 nor be longer than 4 characters.</summary>
	bool CheckPassword()
	{
		var password = Lua.Num( Num( "password" ) );
		if ( password.Contains( '0' ) )
		{
			Env.Notify( "Password can only contain numbers 1-9", 1, 5 );
			return false;
		}
		if ( password.Length > 4 )
		{
			Env.Notify( "Password cannot be over 4 characters", 1, 5 );
			return false;
		}
		return true;
	}

	protected override IGameEntity? MakeEnt( string model, Ang ang, TraceResult trace ) => CheckPassword() ? base.MakeEnt( model, ang, trace ) : null;

	protected override void LeftClickUpdate( TraceResult trace )
	{
		if ( CheckPassword() ) base.LeftClickUpdate( trace );
	}
}
