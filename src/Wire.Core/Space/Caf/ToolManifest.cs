using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space.Caf.Stools;
using Wire.Tools;
using static Wire.Gmod.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf;

/// <summary>
/// lua/caf/core/shared/tool_manifest.lua: loads every stool of caf/stools (file.Find("CAF/Stools/*.lua")) through CAFToolSetup.
/// GAP: file.Find / include of the Lua files is the table below (the stool files are compiled in); AddCSLuaFile is the host's.
/// The Lua loop runs once at include time; here it runs per mode (Load1) when the tool registry loads the mode, a GAP of the registry.
/// </summary>
public static class ToolManifest
{
	/// <summary>local files = {...}: unused by the loop of the Lua (the typo "ls3_other_ligths" is the original's).</summary>
	static readonly string[] files =
	{
		"ls3_energysystems",
		"ls3_environmental_control",
		"ls3_other",
		"ls3_other_ligths",
		"ls3_receptacles",
		"pumps",
		"resourcenodes",
		"sb_dev_plants",
		"sb_terraformer",
		"valves",
	};

	/// <summary>file.Find("CAF/Stools/*.lua", "LUA"): the stool files by name (sorted as file.Find does).</summary>
	static readonly (string File, Action<CafToolObj> Include)[] stools =
	{
		("ls3_energysystems.lua", Ls3Energysystems.Include),
		("ls3_environmental_control.lua", Ls3EnvironmentalControl.Include),
		("ls3_other.lua", Ls3Other.Include),
		("ls3_other_lights.lua", Ls3OtherLights.Include),
		("ls3_receptacles.lua", Ls3Receptacles.Include),
		("pumps.lua", Pumps.Include),
		("resourcenodes.lua", Resourcenodes.Include),
		("sb_dev_plants.lua", SbDevPlants.Include),
		("sb_terraformer.lua", SbTerraformer.Include),
		("valves.lua", Valves.Include),
	};

	/// <summary>file.Find("CAF/Stools/"..mode.."/*.lua", "LUA") with the include of each file: null when the directory does not exist.</summary>
	static readonly Dictionary<string, (string File, Action<Tbl> Include)[]> deviceFiles = new()
	{
		["ls3_energysystems"] = new (string, Action<Tbl>)[]
		{
			("extra_co2_gens.lua", Ls3EnergysystemsExtraCo2Gens.Include),
			("extra_fusion_gens.lua", Ls3EnergysystemsExtraFusionGens.Include),
			("extra_h_gens.lua", Ls3EnergysystemsExtraHGens.Include),
			("extra_ln_gens.lua", Ls3EnergysystemsExtraLnGens.Include),
			("extra_n_gens.lua", Ls3EnergysystemsExtraNGens.Include),
			("extra_o2_gens.lua", Ls3EnergysystemsExtraO2Gens.Include),
			("extra_solar_panels.lua", Ls3EnergysystemsExtraSolarPanels.Include),
			("extra_water_air_extractors.lua", Ls3EnergysystemsExtraWaterAirExtractors.Include),
			("extra_water_heaters.lua", Ls3EnergysystemsExtraWaterHeaters.Include),
			("extra_water_pumps.lua", Ls3EnergysystemsExtraWaterPumps.Include),
		},
		["ls3_other"] = new (string, Action<Tbl>)[]
		{
			("extra_ls_screens.lua", Ls3OtherExtraLsScreens.Include),
		},
		["ls3_receptacles"] = new (string, Action<Tbl>)[]
		{
			("extra_co2_storage.lua", Ls3ReceptaclesExtraCo2Storage.Include),
			("extra_energy_storage.lua", Ls3ReceptaclesExtraEnergyStorage.Include),
			("extra_h_storage.lua", Ls3ReceptaclesExtraHStorage.Include),
			("extra_heavy_water_storage.lua", Ls3ReceptaclesExtraHeavyWaterStorage.Include),
			("extra_ln_storage.lua", Ls3ReceptaclesExtraLnStorage.Include),
			("extra_n_storage.lua", Ls3ReceptaclesExtraNStorage.Include),
			("extra_o2_storage.lua", Ls3ReceptaclesExtraO2Storage.Include),
			("extra_steam_storage.lua", Ls3ReceptaclesExtraSteamStorage.Include),
			("extra_water_storage.lua", Ls3ReceptaclesExtraWaterStorage.Include),
		},
	};

	/// <summary>file.Find answers an empty table (truthy) when the directory does not exist, so this is never nil.</summary>
	public static (string File, Action<Tbl> Include)[] FindDeviceFiles( string mode ) => deviceFiles.TryGetValue( mode, out var f ) ? f : Array.Empty<(string, Action<Tbl>)>();

	/// <summary>The modes of the stools, in the order of the manifest loop.</summary>
	public static IEnumerable<string> Modes { get { foreach ( var (file, _) in stools ) yield return file.Substring( 0, file.Length - 4 ); } }

	/// <summary>One iteration of the loop of tool_manifest.lua: the tool of the mode, set up and closed.</summary>
	public static CafToolObj Load( string s_toolmode )
	{
		// GAP: the stool files read the globals of CAF (CAF.GetLangVar) while they are loaded, and the tool registry loads them before any world exists:
		// a world made for the load stands in then (the language strings are the defaults of CAF, the same in every world).
		// GAP: tool_manifest.lua runs once in one Lua state, so the global TOOL (CAFToolSetup.TOOL, open .. close) is never shared. Here every
		// world (and every test thread) loads its own tools, so one load at a time keeps that global its own.
		lock ( loading )
		{
			var scratch = GmodWorld.CurrentOrNull == null;
			if ( scratch ) GmodWorld.For( new Wire.WireWorld() ).Enter();
			try { return Load1( s_toolmode ); }
			finally { if ( scratch ) GmodWorld.Leave(); }
		}
	}
	static readonly object loading = new();

	static CafToolObj Load1( string s_toolmode )
	{
		foreach ( var (val, include) in stools )
		{
			if ( val.Substring( 0, val.Length - 4 ) != s_toolmode ) continue;

			MsgN( "\tloading stool: ", val );

			CAFToolSetup.open( s_toolmode );

			// AddCSLuaFile( "caf/stools/"..val )
			include( CAFToolSetup.TOOL! ); // include( "caf/stools/"..val )

			CAFToolSetup.BaseCCVars();
			CAFToolSetup.BaseLang();
			CAFToolSetup.MaxLimit();
			CAFToolSetup.RegEnts();
			CAFToolSetup.MakeFunc();
			CAFToolSetup.MakeCP();
			var tool = CAFToolSetup.TOOL!;
			CAFToolSetup.close();
			return tool;
		}
		throw new ArgumentException( "no CAF stool " + s_toolmode );
	}
}
