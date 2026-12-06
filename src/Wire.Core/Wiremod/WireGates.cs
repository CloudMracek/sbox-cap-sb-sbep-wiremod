using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gates;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// wire/wiregates.lua
// The gate files (wire/gates/*.lua, alphabetical) register through Gates/GateAction.cs (GateGroup = the gamt table: curcat, the group default,
// a later definition of the same key replaces the earlier one); this file is the rest: WireGatesSorted, the wire_banned_gate_categories
// convar, UpdateBannedGates and its change callback.
// GAP: RunConsoleCommand("spawnmenu_reload") of UpdateBannedGates(true) is the client spawnmenu (no S&box counterpart); AddCSLuaFile is a no-op.

public static partial class WireLib
{
	/// <summary>WireGatesSorted: group name -> gate name -> gate (LoadWireGates).</summary>
	public static Dictionary<string, Dictionary<string, GateAction>> WireGatesSorted = new();

	/// <summary>function LoadWireGates(): the gate files are included by GateActions, then the gates are grouped.</summary>
	public static void LoadWireGates()
	{
		WireGatesSorted = new();
		foreach ( var (name, gate) in GateActions.All )
		{
			if ( !WireGatesSorted.TryGetValue( gate.Group, out var grp ) ) WireGatesSorted[gate.Group] = grp = new();
			grp[name] = gate;
		}
	}

	/// <summary>include("wire/wiregates.lua"): LoadWireGates(), the banned categories convar and its callback.</summary>
	public static void LoadWiregates()
	{
		LoadWireGates();

		var banned_categories_convar = CreateConVar( "wire_banned_gate_categories", "" ); // {FCVAR_ARCHIVE, FCVAR_REPLICATED, FCVAR_NOTIFY}, "For multiple categories, separate them with commas. If you change this, existing gates won't be affected."
		void UpdateBannedGates( bool reload_spawnmenu )
		{
			var as_list = banned_categories_convar.GetString().Split( ',' ); // string.Explode(",", ...)
			foreach ( var v in GateActions.All.Values )
				v.IsBanned = as_list.Contains( v.Group );
			// if CLIENT and reload_spawnmenu then RunConsoleCommand("spawnmenu_reload") end
		}
		cvars.AddChangeCallback( "wire_banned_gate_categories", ( _, _, _ ) => UpdateBannedGates( true ), "UpdateBannedGates" );
		UpdateBannedGates( false );
	}
}
