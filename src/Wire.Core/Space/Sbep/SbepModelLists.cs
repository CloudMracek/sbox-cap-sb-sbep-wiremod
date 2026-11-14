using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Space.Sbep;

/// <summary>
/// sources/spacebuild_sbep lua/autorun/sbep_model_lists.lua: the model lists of the SBEP tools (doors, door controllers, weapon mounts and docking
/// clamps), filled into the lists SBEP_DoorToolModels, SBEP_DoorControllerModels, SBEP_WeaponMountToolModels, SBEP_WeaponMountModels,
/// SBEP_DockClampToolModels and SBEP_DockingClampModels.
/// Lua: `{ type = "Door_Hull", nil, A = Angle(0, 180, 0) }` has a positional nil, which does not create a key; it is not written here.
/// </summary>
public static class SbepModelLists
{
	/// <summary>The file level of sbep_model_lists.lua.</summary>
	public static void Load()
	{
		var DTT = new Dictionary<string, object?>(); // local DTT = {}
		DTT["SmallBridge"] = new Dictionary<string, object?>();
		((Dictionary<string, object?>)DTT["SmallBridge"]!)["Doors"] = new List<object?>
		{
			"models/smallbridge/panels/sbpaneldoor.mdl",
			"models/smallbridge/panels/sbpaneldoorsquare.mdl",
			"models/smallbridge/panels/sbpaneldooriris.mdl",
			"models/smallbridge/panels/sbpaneliris.mdl",
			"models/smallbridge/panels/sbpaneldoorwide.mdl",
			"models/smallbridge/panels/sbpaneldoordh.mdl",
			"models/smallbridge/panels/sbpaneldoordhdw.mdl",
			"models/smallbridge/panels/sbpaneldoordw.mdl",
			"models/smallbridge/panels/sbpaneldoordw2.mdl",
			"models/smallbridge/panels/sbpaneldoorsquaredw.mdl",
			"models/smallbridge/panels/sbpaneldoorsquaredw2.mdl",
			"models/smallbridge/panels/sbpaneldockin.mdl",
			"models/smallbridge/panels/sbpaneldockout.mdl",
			"models/smallbridge/ship parts/sbhulldse.mdl",
			"models/smallbridge/ship parts/sbhulldseb.mdl",
			"models/smallbridge/ship parts/sbhulldst.mdl",
			"models/smallbridge/ship parts/sbhulldsdwe.mdl",
			"models/slyfo/slypaneldoor1.mdl",
			"models/slyfo/doublehatch.mdl",
			"models/sbep_community/d12mbsframe.mdl"
		};
		((Dictionary<string, object?>)DTT["SmallBridge"]!)["Hatches (Base)"] = new List<object?>
		{
			"models/smallbridge/elevators_small/sbselevb.mdl",
			"models/smallbridge/elevators_small/sbselevbe.mdl",
			"models/smallbridge/elevators_small/sbselevbedh.mdl",
			"models/smallbridge/elevators_small/sbselevbedw.mdl",
			"models/smallbridge/elevators_small/sbselevbr.mdl",
			"models/smallbridge/elevators_small/sbselevbt.mdl",
			"models/smallbridge/elevators_small/sbselevbx.mdl",
			"models/smallbridge/elevators_large/sblelevb.mdl",
			"models/smallbridge/elevators_large/sblelevbe.mdl",
			"models/smallbridge/elevators_large/sblelevbedh.mdl",
			"models/smallbridge/elevators_large/sblelevbr.mdl",
			"models/smallbridge/elevators_large/sblelevbt.mdl",
			"models/smallbridge/elevators_large/sblelevbx.mdl"
		};
		((Dictionary<string, object?>)DTT["SmallBridge"]!)["Hatches (Mid)"] = new List<object?>
		{
			"models/smallbridge/elevators_small/sbselevm.mdl",
			"models/smallbridge/elevators_small/sbselevme.mdl",
			"models/smallbridge/elevators_small/sbselevmedh.mdl",
			"models/smallbridge/elevators_small/sbselevmedw.mdl",
			"models/smallbridge/elevators_small/sbselevmr.mdl",
			"models/smallbridge/elevators_small/sbselevmt.mdl",
			"models/smallbridge/elevators_small/sbselevmx.mdl",
			"models/smallbridge/elevators_large/sblelevm.mdl",
			"models/smallbridge/elevators_large/sblelevme.mdl",
			"models/smallbridge/elevators_large/sblelevmedh.mdl",
			"models/smallbridge/elevators_large/sblelevmr.mdl",
			"models/smallbridge/elevators_large/sblelevmt.mdl",
			"models/smallbridge/elevators_large/sblelevmx.mdl"
		};
		((Dictionary<string, object?>)DTT["SmallBridge"]!)["Hatches (Top)"] = new List<object?>
		{
			"models/smallbridge/elevators_small/sbselevt.mdl",
			"models/smallbridge/elevators_small/sbselevte.mdl",
			"models/smallbridge/elevators_small/sbselevtedh.mdl",
			"models/smallbridge/elevators_small/sbselevtedw.mdl",
			"models/smallbridge/elevators_small/sbselevtr.mdl",
			"models/smallbridge/elevators_small/sbselevtt.mdl",
			"models/smallbridge/elevators_small/sbselevtx.mdl",
			"models/smallbridge/elevators_large/sblelevt.mdl",
			"models/smallbridge/elevators_large/sblelevte.mdl",
			"models/smallbridge/elevators_large/sblelevtedh.mdl",
			"models/smallbridge/elevators_large/sblelevtr.mdl",
			"models/smallbridge/elevators_large/sblelevtt.mdl",
			"models/smallbridge/elevators_large/sblelevtx.mdl"
		};
		((Dictionary<string, object?>)DTT["SmallBridge"]!)["Other"] = new List<object?>
		{
			"models/smallbridge/panels/sbpaneldbsmall.mdl",
			"models/smallbridge/station parts/sbbaydps.mdl",
			"models/mandrac/smallbridgeaddon/2room.mdl"
		};
		DTT["ModBridge"] = new Dictionary<string, object?>();
		((Dictionary<string, object?>)DTT["ModBridge"]!)["ModBridge"] = new List<object?>
		{
			"models/cerus/modbridge/misc/doors/door11a.mdl",
			"models/cerus/modbridge/misc/doors/door11b.mdl",
			"models/cerus/modbridge/misc/doors/door12b.mdl",
			"models/cerus/modbridge/misc/doors/door12a.mdl",
			"models/cerus/modbridge/misc/doors/door13a.mdl",
			"models/cerus/modbridge/misc/doors/door23a.mdl",
			"models/cerus/modbridge/misc/doors/door33a.mdl",
			"models/cerus/modbridge/misc/accessories/acc_furnace1.mdl"
		};
		foreach ( var (k, v) in DTT ) list.Set( "SBEP_DoorToolModels", k, v );
		var DCT = new Dictionary<string, object?>(); // local DCT = {}
		DCT["models/smallbridge/panels/sbpaneldoor.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_AnimS1" } };
		DCT["models/smallbridge/panels/sbpaneldoorsquare.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_AnimS2" } };
		DCT["models/smallbridge/panels/sbpaneldooriris.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_SIris" } };
		DCT["models/smallbridge/panels/sbpaneliris.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_SIris" } };
		DCT["models/smallbridge/panels/sbpaneldoorwide.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_AnimW" } };
		DCT["models/smallbridge/panels/sbpaneldoordh.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_AnimT" } };
		DCT["models/smallbridge/panels/sbpaneldoordhdw.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_AnimL" } };
		DCT["models/smallbridge/panels/sbpaneldoordw.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_AnimS1" } };
		DCT["models/smallbridge/panels/sbpaneldoordw2.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_AnimS1", ["V"] = Vector(0, 111.6, 0), ["A"] = Angle(0, 180, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS1", ["V"] = Vector(0, -111.6, 0) }
		};
		DCT["models/smallbridge/panels/sbpaneldoorsquaredw.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_AnimS2" } };
		DCT["models/smallbridge/panels/sbpaneldoorsquaredw2.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(0, 111.6, 0), ["A"] = Angle(0, 180, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(0, -111.6, 0) }
		};
		DCT["models/smallbridge/panels/sbpaneldockin.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_AnimS2" } };
		DCT["models/smallbridge/panels/sbpaneldockout.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_AnimS2" } };
		DCT["models/smallbridge/ship parts/sbhulldse.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_Hull" },
			new Dictionary<string, object?> { ["type"] = "Door_Hull", ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/ship parts/sbhulldseb.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_Hull" } };
		DCT["models/smallbridge/ship parts/sbhulldst.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_Hull" } };
		DCT["models/smallbridge/ship parts/sbhulldsdwe.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_Hull", ["V"] = Vector(0, 111.6, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_Hull", ["V"] = Vector(0, -111.6, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/slyfo/slypaneldoor1.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_Sly1" } };
		DCT["models/slyfo/doublehatch.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_SlyDHatch" } };
		DCT["models/sbep_community/d12mbsframe.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_d12MBSFrame" } };
		// local p = {}
		// function p:Hello() print("") end: a method of a local table that nothing calls
		DCT["models/cerus/modbridge/misc/doors/door11a.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_ModBridge_11a" } };
		DCT["models/cerus/modbridge/misc/doors/door11b.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_ModBridge_11b" } };
		DCT["models/cerus/modbridge/misc/doors/door12b.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_ModBridge_12b" } };
		DCT["models/cerus/modbridge/misc/doors/door12a.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_ModBridge_12a" } };
		DCT["models/cerus/modbridge/misc/doors/door13a.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_ModBridge_13a" } };
		DCT["models/cerus/modbridge/misc/doors/door23a.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_ModBridge_23a" } };
		DCT["models/cerus/modbridge/misc/doors/door33a.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_ModBridge_33a" } };
		DCT["models/cerus/modbridge/misc/accessories/acc_furnace1.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "ACC_Furnace1" } };
		DCT["models/smallbridge/elevators_small/sbselevb.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(60.45, 0, 0) }
		};
		DCT["models/smallbridge/elevators_small/sbselevbe.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(60.45, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(-60.45, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_small/sbselevbedh.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, 190.65) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimT", ["V"] = Vector(60.45, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimT", ["V"] = Vector(-60.45, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_small/sbselevbedw.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(60.45, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(-60.45, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_small/sbselevbr.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(60.45, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(0, 60.45, 0), ["A"] = Angle(0, 270, 0) }
		};
		DCT["models/smallbridge/elevators_small/sbselevbt.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(60.45, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(0, 60.45, 0), ["A"] = Angle(0, 90, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(0, -60.45, 0), ["A"] = Angle(0, -90, 0) }
		};
		DCT["models/smallbridge/elevators_small/sbselevbx.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(60.45, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(-60.45, 0, 0), ["A"] = Angle(0, 180, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(0, 60.45, 0), ["A"] = Angle(0, 90, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(0, -60.45, 0), ["A"] = Angle(0, -90, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevb.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_L", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(-176.7, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevbe.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_L", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(176.7, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(-176.7, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevbedh.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_L", ["V"] = Vector(0, 0, 190.65) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimL", ["V"] = Vector(176.7, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimL", ["V"] = Vector(-176.7, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevbedw.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_L", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(176.7, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(-176.7, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevbr.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_L", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(176.7, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(0, 176.7, 0), ["A"] = Angle(0, 90, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevbt.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_L", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(176.7, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(0, 176.7, 0), ["A"] = Angle(0, 90, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(0, -176.7, 0), ["A"] = Angle(0, -90, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevbx.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_L", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(176.7, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(-176.7, 0, 0), ["A"] = Angle(0, 180, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(0, 176.7, 0), ["A"] = Angle(0, 90, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(0, -176.7, 0), ["A"] = Angle(0, -90, 0) }
		};
		DCT["models/smallbridge/elevators_small/sbselevm.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, -60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(60.45, 0, 0) }
		};
		DCT["models/smallbridge/elevators_small/sbselevme.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, -60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(60.45, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(-60.45, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_small/sbselevmedh.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, 190.65) },
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, -60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimT", ["V"] = Vector(60.45, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimT", ["V"] = Vector(-60.45, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_small/sbselevmedw.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, -60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(60.45, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(-60.45, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_small/sbselevmr.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, -60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(60.45, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(0, 60.45, 0), ["A"] = Angle(0, 270, 0) }
		};
		DCT["models/smallbridge/elevators_small/sbselevmt.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, -60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(60.45, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(0, 60.45, 0), ["A"] = Angle(0, 90, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(0, -60.45, 0), ["A"] = Angle(0, -90, 0) }
		};
		DCT["models/smallbridge/elevators_small/sbselevmx.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, -60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(60.45, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(-60.45, 0, 0), ["A"] = Angle(0, 180, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(0, 60.45, 0), ["A"] = Angle(0, 90, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(0, -60.45, 0), ["A"] = Angle(0, -90, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevm.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_L", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?>
			{
				["type"] = "Door_ElevHatch_L",
				["V"] = Vector(0, 0, -60.45),
				["A"] = Angle(0, 180, 0)
			},
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(-176.7, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevme.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_L", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?>
			{
				["type"] = "Door_ElevHatch_L",
				["V"] = Vector(0, 0, -60.45),
				["A"] = Angle(0, 180, 0)
			},
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(176.7, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(-176.7, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevmedh.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_L", ["V"] = Vector(0, 0, 190.65) },
			new Dictionary<string, object?>
			{
				["type"] = "Door_ElevHatch_L",
				["V"] = Vector(0, 0, -60.45),
				["A"] = Angle(0, 180, 0)
			},
			new Dictionary<string, object?> { ["type"] = "Door_AnimL", ["V"] = Vector(176.7, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimL", ["V"] = Vector(-176.7, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevmedw.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_L", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?>
			{
				["type"] = "Door_ElevHatch_L",
				["V"] = Vector(0, 0, -60.45),
				["A"] = Angle(0, 180, 0)
			},
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(176.7, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(-176.7, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevmr.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_L", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?>
			{
				["type"] = "Door_ElevHatch_L",
				["V"] = Vector(0, 0, -60.45),
				["A"] = Angle(0, 180, 0)
			},
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(176.7, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(0, 176.7, 0), ["A"] = Angle(0, 90, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevmt.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_L", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?>
			{
				["type"] = "Door_ElevHatch_L",
				["V"] = Vector(0, 0, -60.45),
				["A"] = Angle(0, 180, 0)
			},
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(176.7, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(0, 176.7, 0), ["A"] = Angle(0, 90, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(0, -176.7, 0), ["A"] = Angle(0, -90, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevmx.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_L", ["V"] = Vector(0, 0, 60.45) },
			new Dictionary<string, object?>
			{
				["type"] = "Door_ElevHatch_L",
				["V"] = Vector(0, 0, -60.45),
				["A"] = Angle(0, 180, 0)
			},
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(176.7, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(-176.7, 0, 0), ["A"] = Angle(0, 180, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(0, 176.7, 0), ["A"] = Angle(0, 90, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(0, -176.7, 0), ["A"] = Angle(0, -90, 0) }
		};
		DCT["models/smallbridge/elevators_small/sbselevt.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, -60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(60.45, 0, 0) }
		};
		DCT["models/smallbridge/elevators_small/sbselevte.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, -60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(60.45, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(-60.45, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_small/sbselevtedh.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, -60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimT", ["V"] = Vector(60.45, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimT", ["V"] = Vector(-60.45, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_small/sbselevtedw.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, -60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(60.45, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(-60.45, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_small/sbselevtr.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, -60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(60.45, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(0, 60.45, 0), ["A"] = Angle(0, 270, 0) }
		};
		DCT["models/smallbridge/elevators_small/sbselevtt.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, -60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(60.45, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(0, 60.45, 0), ["A"] = Angle(0, 90, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(0, -60.45, 0), ["A"] = Angle(0, -90, 0) }
		};
		DCT["models/smallbridge/elevators_small/sbselevtx.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_ElevHatch_S", ["V"] = Vector(0, 0, -60.45) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(60.45, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(-60.45, 0, 0), ["A"] = Angle(0, 180, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(0, 60.45, 0), ["A"] = Angle(0, 90, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(0, -60.45, 0), ["A"] = Angle(0, -90, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevt.mdl"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["type"] = "Door_ElevHatch_L",
				["V"] = Vector(0, 0, -60.45),
				["A"] = Angle(0, 180, 0)
			},
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(-176.7, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevte.mdl"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["type"] = "Door_ElevHatch_L",
				["V"] = Vector(0, 0, -60.45),
				["A"] = Angle(0, 180, 0)
			},
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(176.7, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(-176.7, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevtedh.mdl"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["type"] = "Door_ElevHatch_L",
				["V"] = Vector(0, 0, -60.45),
				["A"] = Angle(0, 180, 0)
			},
			new Dictionary<string, object?> { ["type"] = "Door_AnimL", ["V"] = Vector(176.7, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimL", ["V"] = Vector(-176.7, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevtedw.mdl"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["type"] = "Door_ElevHatch_L",
				["V"] = Vector(0, 0, -60.45),
				["A"] = Angle(0, 180, 0)
			},
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(176.7, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(-176.7, 0, 0), ["A"] = Angle(0, 180, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevtr.mdl"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["type"] = "Door_ElevHatch_L",
				["V"] = Vector(0, 0, -60.45),
				["A"] = Angle(0, 180, 0)
			},
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(176.7, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(0, 176.7, 0), ["A"] = Angle(0, 90, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevtt.mdl"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["type"] = "Door_ElevHatch_L",
				["V"] = Vector(0, 0, -60.45),
				["A"] = Angle(0, 180, 0)
			},
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(176.7, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(0, 176.7, 0), ["A"] = Angle(0, 90, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(0, -176.7, 0), ["A"] = Angle(0, -90, 0) }
		};
		DCT["models/smallbridge/elevators_large/sblelevtx.mdl"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["type"] = "Door_ElevHatch_L",
				["V"] = Vector(0, 0, -60.45),
				["A"] = Angle(0, 180, 0)
			},
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(176.7, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(-176.7, 0, 0), ["A"] = Angle(0, 180, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(0, 176.7, 0), ["A"] = Angle(0, 90, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_AnimW", ["V"] = Vector(0, -176.7, 0), ["A"] = Angle(0, -90, 0) }
		};
		DCT["models/smallbridge/panels/sbpaneldbsmall.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "Door_DBS" } };
		DCT["models/smallbridge/station parts/sbbaydps.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_AnimS2", ["V"] = Vector(51.15, 0, 0) },
			new Dictionary<string, object?> { ["type"] = "Door_SIris", ["V"] = Vector(-37.2, 0, -60.45), ["A"] = Angle(90, 0, 0) }
		};
		DCT["models/mandrac/smallbridgeaddon/2room.mdl"] = new List<object?>
		{
			new Dictionary<string, object?> { ["type"] = "Door_Insert", ["V"] = Vector(34.5, 7.62, 65.1) },
			new Dictionary<string, object?> { ["type"] = "Door_Insert", ["V"] = Vector(-34.5, 7.62, 65.1) }
		};
		foreach ( var (m, D) in DCT ) list.Set( "SBEP_DoorControllerModels", m, D );
		// WEAPON MOUNTS                      ///
		var WTT = new Dictionary<string, object?>(); // local WTT = {}
		WTT["Wings"] = new List<object?>
		{
			"models/spacebuild/milcock4_wing1.mdl",
			"models/spacebuild/milcock4_wing2.mdl",
			"models/spacebuild/milcock4_wing3.mdl",
			"models/spacebuild/milcock4_wing4.mdl",
			"models/spacebuild/milcock4_wing5l.mdl",
			"models/spacebuild/milcock4_wing5r.mdl",
			"models/spacebuild/milcock4_wing6.mdl",
			"models/spacebuild/milcock4_wing7.mdl"
		};
		WTT["Rover"] = new List<object?>
		{
			"models/slyfo/rover1_backpanel.mdl",
			"models/slyfo/rover1_leftpanel.mdl",
			"models/slyfo/rover1_leftpanelmount.mdl",
			"models/slyfo/rover1_rightpanel.mdl",
			"models/slyfo/rover1_rightpanelmount.mdl"
		};
		foreach ( var (k, v) in WTT ) list.Set( "SBEP_WeaponMountToolModels", k, v );
		var WMMT = new Dictionary<string, object?>(); // local WMMT = {}
		WMMT["models/spacebuild/milcock4_wing1.mdl"] = new Dictionary<string, object?>
		{
			["type"] = "Wing",
			["V"] = Vector(0, 0, 0),
			["A"] = Angle(0, 0, 90),
			["HP"] = new List<object?>
			{
				new Dictionary<string, object?>
				{
					["Type"] = new List<object?> { "Small", "Tiny" },
					["Pos"] = Vector(0, 24, 0),
					["Angle"] = Angle(0, 0, 180)
				}
			}
		};
		WMMT["models/spacebuild/milcock4_wing2.mdl"] = new Dictionary<string, object?>
		{
			["type"] = "Wing",
			["V"] = Vector(0, 0, 0),
			["A"] = Angle(0, 0, 90),
			["HP"] = new List<object?>
			{
				new Dictionary<string, object?>
				{
					["Type"] = new List<object?> { "Small", "Tiny" },
					["Pos"] = Vector(0, 16, 0),
					["Angle"] = Angle(0, 0, 180)
				}
			}
		};
		WMMT["models/spacebuild/milcock4_wing3.mdl"] = new Dictionary<string, object?>
		{
			["type"] = "Wing",
			["V"] = Vector(0, 0, 0),
			["A"] = Angle(0, 0, 90),
			["HP"] = new List<object?>
			{
				new Dictionary<string, object?>
				{
					["Type"] = new List<object?> { "Small", "Tiny" },
					["Pos"] = Vector(0, 21, 5),
					["Angle"] = Angle(0, 0, 0)
				},
				new Dictionary<string, object?>
				{
					["Type"] = new List<object?> { "Small", "Tiny" },
					["Pos"] = Vector(0, 21, -5),
					["Angle"] = Angle(0, 0, 180)
				},
				new Dictionary<string, object?>
				{
					["Type"] = new List<object?> { "Small", "Tiny" },
					["Pos"] = Vector(0, 192, 2),
					["Angle"] = Angle(0, 0, 0)
				},
				new Dictionary<string, object?>
				{
					["Type"] = new List<object?> { "Small", "Tiny" },
					["Pos"] = Vector(0, 192, -2),
					["Angle"] = Angle(0, 0, 180)
				}
			}
		};
		WMMT["models/spacebuild/milcock4_wing4.mdl"] = new Dictionary<string, object?>
		{
			["type"] = "Wing",
			["V"] = Vector(0, 0, 0),
			["A"] = Angle(0, 0, 90),
			["HP"] = new List<object?>
			{
				new Dictionary<string, object?>
				{
					["Type"] = new List<object?> { "Small", "Tiny" },
					["Pos"] = Vector(0, 64, 5),
					["Angle"] = Angle(0, 0, 0)
				},
				new Dictionary<string, object?>
				{
					["Type"] = new List<object?> { "Small", "Tiny" },
					["Pos"] = Vector(0, 64, -5),
					["Angle"] = Angle(0, 0, 180)
				}
			}
		};
		WMMT["models/spacebuild/milcock4_wing5l.mdl"] = new Dictionary<string, object?>
		{
			["type"] = "Wing",
			["V"] = Vector(0, 0, 0),
			["A"] = Angle(0, 0, 90),
			["HP"] = new List<object?>
			{
				new Dictionary<string, object?>
				{
					["Type"] = new List<object?> { "Small", "Tiny" },
					["Pos"] = Vector(-11, 28, 5),
					["Angle"] = Angle(0, 0, 180)
				}
			}
		};
		WMMT["models/spacebuild/milcock4_wing5r.mdl"] = new Dictionary<string, object?>
		{
			["type"] = "Wing",
			["V"] = Vector(0, 0, 0),
			["A"] = Angle(0, 0, -90),
			["HP"] = new List<object?>
			{
				new Dictionary<string, object?>
				{
					["Type"] = new List<object?> { "Small", "Tiny" },
					["Pos"] = Vector(-11, -28, 5),
					["Angle"] = Angle(0, 0, 180)
				}
			}
		};
		WMMT["models/spacebuild/milcock4_wing6.mdl"] = new Dictionary<string, object?>
		{
			["type"] = "Wing",
			["V"] = Vector(0, 0, 0),
			["A"] = Angle(0, 0, 90),
			["HP"] = new List<object?>
			{
				new Dictionary<string, object?>
				{
					["Type"] = new List<object?> { "Small", "Tiny" },
					["Pos"] = Vector(0, 96, 0),
					["Angle"] = Angle(0, 0, -90)
				}
			}
		};
		WMMT["models/spacebuild/milcock4_wing7.mdl"] = new Dictionary<string, object?>
		{
			["type"] = "Wing",
			["V"] = Vector(-5, 27, -4),
			["A"] = Angle(0, 0, 90),
			["HP"] = new List<object?>
			{
				new Dictionary<string, object?>
				{
					["Type"] = new List<object?> { "Small", "Tiny" },
					["Pos"] = Vector(-5, -4, 14),
					["Angle"] = Angle(0, 0, 0)
				},
				new Dictionary<string, object?>
				{
					["Type"] = new List<object?> { "Small", "Tiny" },
					["Pos"] = Vector(-5, -4, -6),
					["Angle"] = Angle(0, 0, 180)
				}
			}
		};
		WMMT["models/slyfo/rover1_backpanel.mdl"] = new Dictionary<string, object?>
		{
			["type"] = "RBackPanel",
			["V"] = Vector(0, 0, -6),
			["A"] = Angle(0, 0, 0),
			["HP"] = new List<object?> { new Dictionary<string, object?> { ["Type"] = "Small", ["Pos"] = Vector(0, 14, -12) } }
		};
		WMMT["models/slyfo/rover1_leftpanel.mdl"] = new Dictionary<string, object?> { ["type"] = "RLeftPanel", ["V"] = Vector(0, 0, 0), ["A"] = Angle(0, 0, 0) };
		WMMT["models/slyfo/rover1_leftpanelmount.mdl"] = new Dictionary<string, object?>
		{
			["type"] = "RLeftPanel",
			["V"] = Vector(0, 0, 0),
			["A"] = Angle(0, 0, 0),
			["HP"] = new List<object?>
			{
				new Dictionary<string, object?>
				{
					["Type"] = new List<object?> { "Tiny", "Small" },
					["Pos"] = Vector(-6, 6, -2),
					["Angle"] = Angle(0, 0, 270)
				}
			}
		};
		WMMT["models/slyfo/rover1_rightpanel.mdl"] = new Dictionary<string, object?> { ["type"] = "RRightPanel", ["V"] = Vector(0, 0, 0), ["A"] = Angle(0, 0, 0) };
		WMMT["models/slyfo/rover1_rightpanelmount.mdl"] = new Dictionary<string, object?>
		{
			["type"] = "RRightPanel",
			["V"] = Vector(0, 0, 0),
			["A"] = Angle(0, 0, 0),
			["HP"] = new List<object?>
			{
				new Dictionary<string, object?>
				{
					["Type"] = new List<object?> { "Tiny", "Small" },
					["Pos"] = Vector(-6, -6, -2),
					["Angle"] = Angle(0, 0, 90)
				}
			}
		};
		foreach ( var (k, v) in WMMT ) list.Set( "SBEP_WeaponMountModels", k, v );
		// DOCKING CLAMPS                      ///
		DTT = new Dictionary<string, object?>(); // local DTT = {} (a new table, the first one is shadowed)
		DTT["SmallBridge"] = new Dictionary<string, object?>();
		((Dictionary<string, object?>)DTT["SmallBridge"]!)["Doors"] = new List<object?>
		{
			"models/smallbridge/panels/sbpaneldockin.mdl",
			"models/smallbridge/panels/sbpaneldockout.mdl"
		};
		((Dictionary<string, object?>)DTT["SmallBridge"]!)["Ramps"] = new List<object?>
		{
			"models/smallbridge/ship parts/sblandramp.mdl",
			"models/smallbridge/ship parts/sblanduramp.mdl",
			"models/smallbridge/ship parts/sblandrampdw.mdl",
			"models/smallbridge/ship parts/sblandurampdw.mdl",
			"models/smallbridge/ship parts/sblandrampdwdh.mdl",
			"models/smallbridge/ship parts/sblandurampdwdh.mdl"
		};
		DTT["MedBridge"] = new Dictionary<string, object?>();
		((Dictionary<string, object?>)DTT["MedBridge"]!)["MedBridge"] = new List<object?> { "models/slyfo/airlock_docksys.mdl" };
		((Dictionary<string, object?>)DTT["SmallBridge"]!)["Elevator Small"] = new List<object?>
		{
			"models/smallbridge/elevators_small/sbselevb.mdl",
			"models/smallbridge/elevators_small/sbselevt.mdl"
		};
		DTT["PHX"] = new Dictionary<string, object?>();
		((Dictionary<string, object?>)DTT["PHX"]!)["PHX"] = new List<object?>
		{
			"models/props_phx/construct/metal_wire1x1.mdl",
			"models/props_phx/construct/metal_wire2x2b.mdl"
		};
		foreach ( var (k, v) in DTT ) list.Set( "SBEP_DockClampToolModels", k, v );
		var DCMT = new Dictionary<string, object?>(); // local DCMT = {}
		DCMT["models/smallbridge/ship parts/sblandramp.mdl"] = new Dictionary<string, object?>
		{
			["ALType"] = "SWSHA",
			["Compatible"] = new List<object?> { new Dictionary<string, object?> { ["Type"] = "SWSHB", ["AF"] = 0, ["AYaw"] = 180 } },
			["EfPoints"] = new List<object?>
			{
				new Dictionary<string, object?> { ["vec"] = Vector(-65, -110, 50), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(-90, 95, -60), ["sp"] = 3 },
				new Dictionary<string, object?> { ["vec"] = Vector(90, 95, -60), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(65, -110, 50), ["sp"] = 1 }
			}
		};
		DCMT["models/smallbridge/ship parts/sblanduramp.mdl"] = new Dictionary<string, object?>
		{
			["ALType"] = "SWSHB",
			["Compatible"] = new List<object?> { new Dictionary<string, object?> { ["Type"] = "SWSHA", ["AF"] = 0, ["AYaw"] = 180 } },
			["EfPoints"] = new List<object?>
			{
				new Dictionary<string, object?> { ["vec"] = Vector(-65, 100, 60), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(-90, -110, -50), ["sp"] = 3 },
				new Dictionary<string, object?> { ["vec"] = Vector(90, -110, -50), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(65, 100, 60), ["sp"] = 1 }
			}
		};
		DCMT["models/smallbridge/panels/sbpaneldockin.mdl"] = new Dictionary<string, object?>
		{
			["ALType"] = "PLockA",
			["Compatible"] = new List<object?> { new Dictionary<string, object?> { ["Type"] = "PLockB", ["AF"] = -4.65 } },
			["EfPoints"] = new List<object?>
			{
				new Dictionary<string, object?> { ["vec"] = Vector(-60, -10, 60), ["sp"] = 1 },
				new Dictionary<string, object?> { ["vec"] = Vector(-95, -10, 0), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(-87, -10, -60), ["sp"] = 3 },
				new Dictionary<string, object?> { ["vec"] = Vector(87, -10, -60), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(95, -10, 0), ["sp"] = 5 },
				new Dictionary<string, object?> { ["vec"] = Vector(60, -10, 60), ["sp"] = 0 }
			}
		};
		DCMT["models/smallbridge/panels/sbpaneldockout.mdl"] = new Dictionary<string, object?>
		{
			["ALType"] = "PLockB",
			["Compatible"] = new List<object?> { new Dictionary<string, object?> { ["Type"] = "PLockA", ["AF"] = 4.65 } },
			["EfPoints"] = new List<object?>
			{
				new Dictionary<string, object?> { ["vec"] = Vector(-60, 10, 60), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(-95, 10, 0), ["sp"] = 2 },
				new Dictionary<string, object?> { ["vec"] = Vector(-87, 10, -60), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(87, 10, -60), ["sp"] = 4 },
				new Dictionary<string, object?> { ["vec"] = Vector(95, 10, 0), ["sp"] = 5 },
				new Dictionary<string, object?> { ["vec"] = Vector(60, 10, 60), ["sp"] = 6 }
			}
		};
		DCMT["models/slyfo/airlock_docksys.mdl"] = new Dictionary<string, object?>
		{
			["ALType"] = "MedGLB",
			["Compatible"] = new List<object?> { new Dictionary<string, object?> { ["Type"] = "MedGLB", ["AYaw"] = 180 } },
			["EfPoints"] = new List<object?>
			{
				new Dictionary<string, object?> { ["vec"] = Vector(-70, -30, 125), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(-190, -30, 60), ["sp"] = 5 },
				new Dictionary<string, object?> { ["vec"] = Vector(-195, -30, -115), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(195, -30, -125), ["sp"] = 3 },
				new Dictionary<string, object?> { ["vec"] = Vector(195, -30, 60), ["sp"] = 2 },
				new Dictionary<string, object?> { ["vec"] = Vector(70, -30, 125), ["sp"] = 1 }
			}
		};
		DCMT["models/smallbridge/ship parts/sblandrampdw.mdl"] = new Dictionary<string, object?>
		{
			["ALType"] = "DWSHA",
			["Compatible"] = new List<object?> { new Dictionary<string, object?> { ["Type"] = "DWSHB", ["AF"] = 0, ["AYaw"] = 180 } },
			["EfPoints"] = new List<object?>
			{
				new Dictionary<string, object?> { ["vec"] = Vector(-175, -110, 50), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(-200, 95, -60), ["sp"] = 3 },
				new Dictionary<string, object?> { ["vec"] = Vector(200, 95, -60), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(175, -110, 50), ["sp"] = 1 }
			}
		};
		DCMT["models/smallbridge/ship parts/sblandurampdw.mdl"] = new Dictionary<string, object?>
		{
			["ALType"] = "DWSHB",
			["Compatible"] = new List<object?> { new Dictionary<string, object?> { ["Type"] = "DWSHA", ["AF"] = 0, ["AYaw"] = 180 } },
			["EfPoints"] = new List<object?>
			{
				new Dictionary<string, object?> { ["vec"] = Vector(-175, 100, 60), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(-200, -110, -50), ["sp"] = 3 },
				new Dictionary<string, object?> { ["vec"] = Vector(200, -110, -50), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(175, 100, 60), ["sp"] = 1 }
			}
		};
		DCMT["models/smallbridge/ship parts/sblandrampdwdh.mdl"] = new Dictionary<string, object?>
		{
			["ALType"] = "DWDHA",
			["Compatible"] = new List<object?> { new Dictionary<string, object?> { ["Type"] = "DWDHB", ["AF"] = 0, ["AYaw"] = 180 } },
			["EfPoints"] = new List<object?>
			{
				new Dictionary<string, object?> { ["vec"] = Vector(-175, -110, 180), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(-200, 90, -60), ["sp"] = 3 },
				new Dictionary<string, object?> { ["vec"] = Vector(200, 90, -60), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(175, -110, 180), ["sp"] = 1 }
			}
		};
		DCMT["models/smallbridge/ship parts/sblandurampdwdh.mdl"] = new Dictionary<string, object?>
		{
			["ALType"] = "DWDHB",
			["Compatible"] = new List<object?> { new Dictionary<string, object?> { ["Type"] = "DWDHA", ["AF"] = 0, ["AYaw"] = 180 } },
			["EfPoints"] = new List<object?>
			{
				new Dictionary<string, object?> { ["vec"] = Vector(-175, 100, 190), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(-200, -120, -60), ["sp"] = 3 },
				new Dictionary<string, object?> { ["vec"] = Vector(200, -120, -60), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(175, 100, 190), ["sp"] = 1 }
			}
		};
		DCMT["models/smallbridge/elevators_small/sbselevb.mdl"] = new Dictionary<string, object?>
		{
			["ALType"] = "ElevSU",
			["Compatible"] = new List<object?>
			{
				new Dictionary<string, object?> { ["Type"] = "ElevSU", ["AU"] = 65.1, ["RYaw"] = 90, ["ARoll"] = 180 },
				new Dictionary<string, object?> { ["Type"] = "ElevSD", ["AU"] = 65.1, ["RYaw"] = 90 }
			},
			["EfPoints"] = new List<object?>
			{
				new Dictionary<string, object?> { ["vec"] = Vector(-60.45, 60.45, 69.75), ["sp"] = 1 },
				new Dictionary<string, object?> { ["vec"] = Vector(-60.45, -60.45, 69.75), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(60.45, -60.45, 69.75), ["sp"] = 3 },
				new Dictionary<string, object?> { ["vec"] = Vector(60.45, 60.45, 69.75), ["sp"] = 0 }
			}
		};
		DCMT["models/smallbridge/elevators_small/sbselevt.mdl"] = new Dictionary<string, object?>
		{
			["ALType"] = "ElevSD",
			["Compatible"] = new List<object?>
			{
				new Dictionary<string, object?> { ["Type"] = "ElevSD", ["AU"] = -65.1, ["RYaw"] = 90, ["ARoll"] = 180 },
				new Dictionary<string, object?> { ["Type"] = "ElevSU", ["AU"] = -65.1, ["RYaw"] = 90 }
			},
			["EfPoints"] = new List<object?>
			{
				new Dictionary<string, object?> { ["vec"] = Vector(-60.45, 60.45, -69.75), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(-60.45, -60.45, -69.75), ["sp"] = 2 },
				new Dictionary<string, object?> { ["vec"] = Vector(60.45, -60.45, -69.75), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(60.45, 60.45, -69.75), ["sp"] = 4 }
			}
		};
		DCMT["models/props_phx/construct/metal_wire1x1.mdl"] = new Dictionary<string, object?>
		{
			["ALType"] = "PHX1x1",
			["Compatible"] = new List<object?>
			{
				new Dictionary<string, object?> { ["Type"] = "PHX1x1", ["AU"] = 6, ["RYaw"] = 90, ["ARoll"] = 180 }
			},
			["EfPoints"] = new List<object?>
			{
				new Dictionary<string, object?> { ["vec"] = Vector(-20, 20, 8), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(-20, -20, 8), ["sp"] = 2 },
				new Dictionary<string, object?> { ["vec"] = Vector(20, -20, 8), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(20, 20, 8), ["sp"] = 4 }
			}
		};
		DCMT["models/props_phx/construct/metal_wire2x2b.mdl"] = new Dictionary<string, object?>
		{
			["ALType"] = "PHX2x2",
			["Compatible"] = new List<object?>
			{
				new Dictionary<string, object?> { ["Type"] = "PHX2x2", ["AU"] = 6, ["RYaw"] = 90, ["ARoll"] = 180 }
			},
			["EfPoints"] = new List<object?>
			{
				new Dictionary<string, object?> { ["vec"] = Vector(-44.5, 44.5, 8), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(-44.5, -44.5, 8), ["sp"] = 2 },
				new Dictionary<string, object?> { ["vec"] = Vector(44.5, -44.5, 8), ["sp"] = 0 },
				new Dictionary<string, object?> { ["vec"] = Vector(44.5, 44.5, 8), ["sp"] = 4 }
			}
		};
		foreach ( var (k, v) in DCMT ) list.Set( "SBEP_DockingClampModels", k, v );
	}
}
