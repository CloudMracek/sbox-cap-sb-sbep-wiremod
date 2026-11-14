using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Sbep;

/// <summary>
/// sources/spacebuild_sbep lua/entities/sbep_base_door/shared.lua and init.lua: an animated door that a sbep_base_door_controller (or an elevator
/// or a docking clamp) opens and closes. cl_init.lua is the client side (SbepBaseDoorClInit.cs).
/// </summary>
public partial class SbepBaseDoor : Entity
{
	// shared.lua
	// ENT.Type			      = "anim"
	// ENT.Base                  = "base_gmodentity"
	// ENT.PrintName		      = "Door Base"
	// ENT.Author			      = "Hysteria"
	// ENT.Category			  = "SBEP"
	public string PrintName = "Door Base";
	public string Author = "Hysteria";
	public string Category = "SBEP";

	// ENT.AutomaticFrameAdvance = true
	// ENT.Spawnable			  = false
	// ENT.AdminSpawnable		  = false
	public bool AutomaticFrameAdvance = true;
	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// ENT.Purpose 		      = "To open and close."
	public string Purpose = "To open and close.";

	// init.lua
	// AddCSLuaFile( "cl_init.lua" )
	// AddCSLuaFile( "shared.lua" )
	// include( "shared.lua" )

	// ENT.WireDebugName = "SBEP Door"
	public string WireDebugName = "SBEP Door";

	static readonly Dictionary<string, object?> DTT = new();

	static string tostring( object? v ) => v switch { null => "nil", double d => Lua.Num( d ), int i => Lua.Num( i ), bool b => b ? "true" : "false", _ => v.ToString()! };
	static double N( object? v ) => v is double d ? d : v is int i ? i : throw new InvalidOperationException( "attempt to perform arithmetic on a " + (v == null ? "nil" : v.GetType().Name) + " value" );

	/// <summary>DTT[strType]: the Lua error of indexing nil for a type the table does not have.</summary>
	static List<object?> DTTOf( string strType ) => DTT.TryGetValue( strType, out var l ) ? (List<object?>)l! : throw new InvalidOperationException( "attempt to index a nil value" );
	/// <summary>DTT[strType][nClass]: nil for a number that is not a position of the list.</summary>
	static Dictionary<string, object?>? DTTClass( List<object?> l, double nClass ) => nClass >= 1 && nClass <= l.Count && nClass == Math.Floor( nClass ) ? (Dictionary<string, object?>)l[(int)nClass - 1]! : null;

	/// <summary>The file level of init.lua: the door types, the dupe modifier and the class of the duplicator.</summary>
	public static void Load()
	{
		/*
		DTT[ "Door Type Name (Class)"	]	= { { model = "models/examplemodelpath.mdl" 	,	UD = Length of sequence (s) , OD = time before door can be walked though   , CD = time before door becomes solid  ,
		Opening Sounds => { [time 1(s)] = "Sound 1 Name" , [time 2(s)] = "Sound 2 Name" , etc } ,
		Closing Soungs   => { [time 1(s)] = "Sound 1 Name" , [time 2(s)] = "Sound 2 Name" , etc } }
		*/

		DTT["Door_AnimS1"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/sbadoors1a.mdl",
				["UD"] = 3.0,
				["OD"] = 2.0,
				["CD"] = 1.0,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.45] = "Doors.FullOpen8", [2.75] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.45] = "Doors.FullOpen8", [2.75] = "Doors.FullOpen9" }
			},
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/sbadoors1.mdl",
				["UD"] = 3.0,
				["OD"] = 2.0,
				["CD"] = 1.0,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.45] = "Doors.FullOpen8", [2.75] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.45] = "Doors.FullOpen8", [2.75] = "Doors.FullOpen9" }
			},
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/forcedoor.mdl",
				["UD"] = 1.4,
				["OD"] = 0.52,
				["CD"] = 0.88,
				["OS"] = new Dictionary<double, object?> { [0.0] = "TriggerSuperArmor.DoneCharging", [0.40] = "Doors.FullOpen8", [0.95] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.40] = "Doors.FullOpen8", [0.95] = "TriggerSuperArmor.DoneCharging" }
			}
		};

		DTT["Door_AnimS2"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/sbadoors2a.mdl",
				["UD"] = 2.0,
				["OD"] = 1.0,
				["CD"] = 1.0,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.95] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.95] = "Doors.FullOpen9" }
			},
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/sbadoors2.mdl",
				["UD"] = 2.0,
				["OD"] = 1.0,
				["CD"] = 1.0,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.95] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.95] = "Doors.FullOpen9" }
			},
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/sbadoors3.mdl",
				["UD"] = 2.0,
				["OD"] = 1.5,
				["CD"] = 0.5,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.95] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.95] = "Doors.FullOpen9" }
			},
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/forcesquare.mdl",
				["UD"] = 1.4,
				["OD"] = 0.52,
				["CD"] = 0.88,
				["OS"] = new Dictionary<double, object?> { [0.0] = "TriggerSuperArmor.DoneCharging", [0.40] = "Doors.FullOpen8", [0.95] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.40] = "Doors.FullOpen8", [0.95] = "TriggerSuperArmor.DoneCharging" }
			}
		};

		DTT["Door_AnimT"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/sbadoort.mdl",
				["UD"] = 2.0,
				["OD"] = 1.0,
				["CD"] = 1.0,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.95] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.95] = "Doors.FullOpen9" }
			},
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/sbadoort2.mdl",
				["UD"] = 2.0,
				["OD"] = 1.5,
				["CD"] = 0.5,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.95] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.95] = "Doors.FullOpen9" }
			},
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/forcetall.mdl",
				["UD"] = 1.4,
				["OD"] = 0.52,
				["CD"] = 0.88,
				["OS"] = new Dictionary<double, object?> { [0.0] = "TriggerSuperArmor.DoneCharging", [0.40] = "Doors.FullOpen8", [0.95] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.40] = "Doors.FullOpen8", [0.95] = "TriggerSuperArmor.DoneCharging" }
			}
		};

		DTT["Door_SIris"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/sbadoorsirisa.mdl",
				["UD"] = 3.0,
				["OD"] = 2.0,
				["CD"] = 1.0,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.90] = "Doors.FullOpen8", [2.65] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.95] = "Doors.FullOpen8", [2.75] = "Doors.FullOpen9" }
			},
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/sbadoorsiris.mdl",
				["UD"] = 3.0,
				["OD"] = 2.0,
				["CD"] = 1.0,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.90] = "Doors.FullOpen8", [2.65] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.95] = "Doors.FullOpen8", [2.75] = "Doors.FullOpen9" }
			}
		};

		DTT["Door_AnimW"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/sbadoorwb.mdl",
				["UD"] = 3.0,
				["OD"] = 1.5,
				["CD"] = 1.5,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.95] = "Doors.FullOpen8", [1.95] = "Doors.FullOpen8", [2.95] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.95] = "Doors.FullOpen8", [1.95] = "Doors.FullOpen8", [2.95] = "Doors.FullOpen9" }
			},
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/sbadoorwa.mdl",
				["UD"] = 3.0,
				["OD"] = 1.5,
				["CD"] = 1.5,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.95] = "Doors.FullOpen8", [1.95] = "Doors.FullOpen8", [2.95] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.95] = "Doors.FullOpen8", [1.95] = "Doors.FullOpen8", [2.95] = "Doors.FullOpen9" }
			},
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/forcewide.mdl",
				["UD"] = 1.4,
				["OD"] = 0.52,
				["CD"] = 0.88,
				["OS"] = new Dictionary<double, object?> { [0.0] = "TriggerSuperArmor.DoneCharging", [0.40] = "Doors.FullOpen8", [0.95] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.40] = "Doors.FullOpen8", [0.95] = "TriggerSuperArmor.DoneCharging" }
			}
		};

		DTT["Door_AnimL"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/sbadoorla.mdl",
				["UD"] = 3.0,
				["OD"] = 1.5,
				["CD"] = 1.5,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.80] = "Doors.FullOpen8", [1.60] = "Doors.FullOpen8", [2.40] = "Doors.FullOpen8", [2.90] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.35] = "Doors.FullOpen8", [2.15] = "Doors.FullOpen8", [2.90] = "Doors.FullOpen9" }
			},
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/sbadoorl.mdl",
				["UD"] = 3.0,
				["OD"] = 1.5,
				["CD"] = 1.5,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.80] = "Doors.FullOpen8", [1.60] = "Doors.FullOpen8", [2.40] = "Doors.FullOpen8", [2.90] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.35] = "Doors.FullOpen8", [2.15] = "Doors.FullOpen8", [2.90] = "Doors.FullOpen9" }
			}
		};

		DTT["Door_Insert"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/insertdoor.mdl",
				["UD"] = 2.0,
				["OD"] = 1.0,
				["CD"] = 1.0,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.95] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.95] = "Doors.FullOpen9" }
			}
		};

		DTT["Door_Sly1"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/slyfo/slyadoor1.mdl",
				["UD"] = 2.0,
				["OD"] = 0.5,
				["CD"] = 1.5,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.80] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.80] = "Doors.FullOpen9" }
			}
		};

		DTT["Door_SlyDHatch"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/slyfo/doublehatchdoor.mdl",
				["UD"] = 2.0,
				["OD"] = 1.0,
				["CD"] = 1.0,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.95] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.95] = "Doors.FullOpen9" }
			},
			new Dictionary<string, object?>
			{
				["model"] = "models/slyfo/doublehatchdoor2.mdl",
				["UD"] = 2.0,
				["OD"] = 1.0,
				["CD"] = 1.0,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.95] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.95] = "Doors.FullOpen9" }
			},
			new Dictionary<string, object?>
			{
				["model"] = "models/slyfo/doublehatchdoor3.mdl",
				["UD"] = 2.0,
				["OD"] = 2.0,
				["CD"] = 1.0,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.95] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.95] = "Doors.FullOpen9" }
			}
		};

		DTT["Door_d12MBSFrame"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/slyfo/d12mbdoorn.mdl",
				["UD"] = 5.0,
				["OD"] = 2.0,
				["CD"] = 3.0,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.80] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.80] = "Doors.FullOpen9" }
			}
		};

		DTT["Door_DBS"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/sbadoordbs.mdl",
				["UD"] = 5.0,
				["OD"] = 4.0,
				["CD"] = 1.5,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.30] = "Doors.FullOpen8", [2.60] = "Doors.FullOpen8", [3.90] = "Doors.FullOpen9", [4.90] = "Doors.FullOpen8" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [2.60] = "Doors.FullOpen8", [3.95] = "Doors.FullOpen8", [4.90] = "Doors.FullOpen9" }
			}
		};

		DTT["Door_Hull"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/sbahulldse.mdl",
				["UD"] = 3.0,
				["OD"] = 1.5,
				["CD"] = 1.5,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.95] = "Doors.FullOpen8", [1.95] = "Doors.FullOpen8", [2.85] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.95] = "Doors.FullOpen8", [1.95] = "Doors.FullOpen8", [2.90] = "Doors.FullOpen9" }
			}
		};

		DTT["Door_ElevHatch_S"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/sbahatchelevs.mdl",
				["UD"] = 1.0,
				["OD"] = 0.6,
				["CD"] = 0.4,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.40] = "Doors.FullOpen8", [0.95] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.40] = "Doors.FullOpen8", [0.95] = "Doors.FullOpen9" }
			}
		};

		DTT["Door_ElevHatch_L"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/smallbridge/sents/sbahatchelevl.mdl",
				["UD"] = 2.0,
				["OD"] = 0.6,
				["CD"] = 1.0,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.00] = "Doors.FullOpen8", [1.90] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.00] = "Doors.FullOpen8", [1.90] = "Doors.FullOpen9" }
			}
		};

		DTT["Door_ModBridge_11a"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/cerus/modbridge/misc/doors/door11a_anim.mdl",
				["UD"] = 3.8,
				["OD"] = 1.5,
				["CD"] = 2.0,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.FullOpen8", [0.50] = "Doors.Move14", [1.50] = "Doors.FullOpen8", [3.40] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.50] = "Doors.FullOpen8", [2.30] = "Doors.FullOpen9", [3.00] = "Doors.Move14", [3.60] = "Doors.FullOpen8" }
			}
		};

		DTT["Door_ModBridge_11b"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/cerus/modbridge/misc/doors/door11b_anim.mdl",
				["UD"] = 1.4,
				["OD"] = 0.52,
				["CD"] = 0.88,
				["OS"] = new Dictionary<double, object?> { [0.0] = "TriggerSuperArmor.DoneCharging", [0.40] = "Doors.FullOpen8", [0.95] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.40] = "Doors.FullOpen8", [0.95] = "TriggerSuperArmor.DoneCharging" }
			}
		};

		DTT["Door_ModBridge_12b"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/cerus/modbridge/misc/doors/door12b_anim.mdl",
				["UD"] = 1.4,
				["OD"] = 0.52,
				["CD"] = 0.88,
				["OS"] = new Dictionary<double, object?> { [0.0] = "TriggerSuperArmor.DoneCharging", [0.40] = "Doors.FullOpen8", [0.95] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.40] = "Doors.FullOpen8", [0.95] = "TriggerSuperArmor.DoneCharging" }
			}
		};

		DTT["Door_ModBridge_12a"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/cerus/modbridge/misc/doors/door12a_anim.mdl",
				["UD"] = 3.0,
				["OD"] = 1.5,
				["CD"] = 1.5,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.90] = "Doors.FullOpen8", [1.90] = "Doors.FullOpen8", [2.70] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.90] = "Doors.FullOpen8", [1.90] = "Doors.FullOpen8", [2.70] = "Doors.FullOpen9" }
			}
		};

		DTT["Door_ModBridge_13a"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/cerus/modbridge/misc/doors/door13a_anim.mdl",
				["UD"] = 4.8,
				["OD"] = 2.0,
				["CD"] = 3.5,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.00] = "Doors.FullOpen8", [1.90] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.00] = "Doors.FullOpen8", [1.90] = "Doors.FullOpen9" }
			}
		};

		DTT["Door_ModBridge_23a"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/cerus/modbridge/misc/doors/door23a_anim.mdl",
				["UD"] = 5.2,
				["OD"] = 4.0,
				["CD"] = 1.5,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [0.90] = "Doors.Move14", [2.80] = "Doors.FullOpen8", [5.00] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Fullopen8", [2.40] = "Doors.FullOpen8", [3.40] = "Doors.Move14", [4.40] = "Doors.FullOpen8", [5.20] = "Doors.FullOpen9" }
			}
		};

		DTT["Door_ModBridge_33a"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/cerus/modbridge/misc/doors/door33a_anim.mdl",
				["UD"] = 2.8,
				["OD"] = 1.6,
				["CD"] = 1.2,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.00] = "Doors.FullOpen8", [1.90] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.00] = "Doors.FullOpen8", [1.90] = "Doors.FullOpen9" }
			}
		};

		DTT["ACC_Furnace1"] = new List<object?>
		{
			new Dictionary<string, object?>
			{
				["model"] = "models/cerus/modbridge/misc/accessories/acc_furnace1_anim.mdl",
				["UD"] = 1.0,
				["OD"] = 0.2,
				["CD"] = 0.8,
				["OS"] = new Dictionary<double, object?> { [0.0] = "Doors.Move14", [1.00] = "Doors.FullOpen9" },
				["CS"] = new Dictionary<double, object?> { [0.0] = "Doors.Fullopen8", [1.00] = "Doors.Move14" }
			}
		};

		duplicator.RegisterEntityModifier( "SBEPD", ( a, b, c ) => { } );
		duplicator.RegisterEntityClass( "sbep_base_door", (Func<Entity, Dictionary<string, object?>, Entity>)MakeDoor, "Data" );
	}

	public string? type;
	public double? DClass;
	public Dictionary<string, object?>? D;
	public bool? OpenStatus;
	public bool? OpenTrigger;
	public bool Locked;
	public bool DisableUse;
	public List<object?> Timers = new();
	public int Index;
	public int OSeq;
	public int CSeq;
	public SbepBaseDoorController? Cont;
	public double? SDN;
	public Entity? ATEnt;
	public Constraint? ATWeld;
	public Vec3? VecOff;
	public Ang? AngOff;
	public bool? Duped;

	public override void Initialize()
	{
		D = new();
		OpenStatus = false;
		OpenTrigger = false;
		Locked = false;
		DisableUse = false;
		Timers = new();
		Index = EntIndex();

		SetUseType( SIMPLE_USE );
		PhysicsInitialize();
	}

	public void PhysicsInitialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		var phys = GetPhysicsObject();
		if ( (phys!.IsValid()) )
		{
			phys.Wake();
			phys.EnableGravity( false );
			//phys:EnableDrag(false)
			phys.EnableMotion( true );
		}
	}

	public bool? SetDoorType( string? strType, double? nClass = null )
	{
		if ( strType == null || (strType == type && nClass == DClass) )
		{
			print( "Invalid Door Type: " + tostring( strType ) );
			return false;
		}
		SetDoorVars( strType, nClass );
		SetModel( (string?)D!.GetValueOrDefault( "model" ) ?? throw new InvalidOperationException( "bad argument #1 to 'SetModel' (string expected, got nil)" ) );
		GetSequenceData();
		PhysicsInitialize();
		Close();
		return null;
	}

	public void SetDoorVars( string? strType, double? nClass = null )
	{
		if ( strType == null || (nClass != null && DTTClass( DTTOf( strType ), nClass.Value ) == null) ) return;
		type = strType;
		DClass = nClass ?? 1;
		D = DTTClass( DTTOf( strType ), DClass.Value );
	}

	/// <summary>function GetDoorType() return self.type end: a global function (the ENT: is missing), `self` is nil in it.</summary>
	public static object? GetDoorType() => throw new InvalidOperationException( "attempt to index global 'self' (a nil value)" );

	public void SetDoorClass( double nClass )
	{
		nClass = (nClass - 1) % DTTOf( type! ).Count + 1; // math.fmod
		if ( DTTClass( DTTOf( type! ), nClass ) != null )
		{
			SetDoorType( type, nClass );
		}
	}

	public double? GetDoorClass()
	{
		return DClass;
	}

	public void Attach( Entity ent, Vec3? V = null, Ang? A = null )
	{
		D = D ?? new();

		var Voff = Vector( 0, 0, 0 );
		if ( V != null ) Voff = Vector( V.Value.X, V.Value.Y, V.Value.Z );
		SetPos( ent.LocalToWorld( Voff ) );

		var Aoff = Angle( 0, 0, 0 );
		if ( A != null ) Aoff = Angle( A.Value.P, A.Value.Y, A.Value.R );
		SetAngles( ent.GetAngles() + Aoff );

		ATWeld = constraint.Weld( ent, this, 0, 0, 0, true );

		SetSkin( ent.GetSkin() );
		//self.OpenTrigger = false

		ATEnt = ent;
		VecOff = Voff;
		AngOff = Aoff;

		GetPhysicsObject()!.EnableMotion( true );
		ent.DeleteOnRemove( this );
	}

	public void SetController( Entity? cont, double? sysnum = null )
	{
		if ( cont != null && IsValid( cont ) )
		{
			Cont = (SbepBaseDoorController)cont;
		}
		if ( sysnum != null )
		{
			SDN = sysnum;
		}
	}

	public void OpenDoorSounds()
	{
		var OS = (Dictionary<double, object?>)D!["OS"]!;
		EmitSound( (string)OS[0]! );
		foreach ( var (k, v) in OS.ToArray() )
		{
			var @var = "SBEP_" + tostring( Index ) + "_OpenSounds_" + tostring( k );
			table.insert( Timers, @var );

			timer.Create( @var, k, 1, () =>
			{
				if ( v == null ) return;
				EmitSound( (string)v );
			} );
		}
	}

	public void CloseDoorSounds()
	{
		var CS = (Dictionary<double, object?>)D!["CS"]!;
		EmitSound( (string)CS[0]! );
		foreach ( var (k, v) in CS.ToArray() )
		{
			var @var = "SBEP_" + tostring( Index ) + "_CloseSounds_" + tostring( k );
			table.insert( Timers, @var );

			timer.Create( @var, k, 1, () =>
			{
				if ( v == null ) return;
				EmitSound( (string)v );
			} );
		}
	}

	public void GetSequenceData()
	{
		OSeq = LookupSequence( "open" );
		CSeq = LookupSequence( "close" );
	}

	public void Open()
	{
		ResetSequence( OSeq );
		OpenDoorSounds();
		var @var = "SBEP_" + tostring( Index ) + "_OpenSolid";
		table.insert( Timers, @var );

		timer.Create( @var, N( D!["OD"] ), 1, () =>
		{
			SetNotSolid( true );
		} );
		@var = "SBEP_" + tostring( Index ) + "_OpenStatus"; // a second `local var`
		table.insert( Timers, @var );

		timer.Create( @var, N( D!["UD"] ), 1, () =>
		{
			OpenStatus = true;
			if ( Cont != null )
			{
				WireLib.TriggerOutput( Cont, "Open_" + tostring( SDN ), 1 );
			}
		} );

		if ( Cont != null )
		{
			WireLib.TriggerOutput( Cont, "Open_" + tostring( SDN ), 0.5 );
		}
	}

	public void Close()
	{
		ResetSequence( CSeq );
		CloseDoorSounds();
		var @var = "SBEP_" + tostring( Index ) + "_CloseSolid";
		table.insert( Timers, @var );
		timer.Create( @var, N( D!["CD"] ), 1, () =>
		{
			SetNotSolid( false );
		} );
		@var = "SBEP_" + tostring( Index ) + "_CloseStatus"; // a second `local var`
		table.insert( Timers, @var );
		timer.Create( @var, N( D!["UD"] ), 1, () =>
		{
			OpenStatus = false;
			if ( Cont != null )
			{
				WireLib.TriggerOutput( Cont, "Open_" + tostring( SDN ), 0 );
			}
		} );
		if ( Cont != null )
		{
			WireLib.TriggerOutput( Cont, "Open_" + tostring( SDN ), 0.5 );
		}
	}

	public override bool Think()
	{
		if ( !(OpenTrigger == null) )
		{
			if ( OpenTrigger == true && IsOpen() != true && OpenStatus != true )
			{
				Open();
			}
			else if ( OpenTrigger != true && IsOpen() == true && OpenStatus == true )
			{
				Close();
			}
		}
		if ( (ATEnt != null && ATEnt.IsValid()) && (ATWeld == null || !ATWeld.IsValid()) )
		{
			var wt = constraint.FindConstraints( this, "Weld" );
			foreach ( var C in wt )
			{
				if ( C.Ent2 == ATEnt || C.Ent1 == ATEnt )
				{
					ATWeld = C.Constraint;
				}
			}
			if ( Duped != true && (ATWeld == null || !ATWeld.IsValid()) )
			{
				Attach( ATEnt, VecOff, AngOff );
			}
			else
			{
				if ( ATWeld != null ) Duped = null;
			}
		}
		if ( Cont != null )
		{
			if ( GetSkin() != Cont.Skin && Cont.Skin != null )
			{
				SetSkin( (int)Cont.Skin.Value );
			}
		}
		NextThink( CurTime() + 0.05 );
		return true;
	}

	public bool? IsOpen()
	{

		if ( GetSequence() == OSeq ) // and  self.OpenStatus then
		{
			return true;
		}
		else if ( GetSequence() == CSeq ) // and  !self.OpenStatus then
		{
			return false;
		}
		return null;
	}

	public override void Use( Entity? activator )
	{
		if ( IsValid( Cont ) && Cont != null )
		{
			Cont.Trigger();
		}
	}

	public override void OnRemove()
	{
		foreach ( var v in Timers.Cast<string>().ToArray() )
		{
			if ( timer.Exists( v ) )
			{
				timer.Remove( v );
			}
		}
		if ( Cont != null && IsValid( Cont ) )
		{
			table.remove( Cont.DT!, SDN ?? Cont.DT!.Count );
			Cont.MakeWire( true );
		}
	}

	public override void PreEntityCopy()
	{
		var DI = new Dictionary<string, object?>();
		DI["type"] = type;
		DI["DClass"] = DClass;
		if ( Cont != null )
		{
			DI["Cont"] = (double)Cont.EntIndex();
		}
		DI["D"] = D;
		DI["ATEnt"] = (double)ATEnt!.EntIndex(); // ATEnt is nil for a door without one: the Lua errors here
		DI["VecOff"] = VecOff;
		DI["AngOff"] = AngOff;
		duplicator.StoreEntityModifier( this, "SBEPD", DI );
	}

	public override void PostEntityPaste( Entity? pl, Entity Ent, object? CreatedEntities )
	{
		var CE = (Dictionary<int, Entity>)CreatedEntities!;
		var DI = (Dictionary<string, object?>)Ent.EntityMods["SBEPD"]!;

		type = (string?)DI["type"];
		DClass = (double?)DI["DClass"] ?? 1;
		D = (Dictionary<string, object?>?)DI["D"];
		ATEnt = CE.GetValueOrDefault( (int)N( DI["ATEnt"] ) );
		VecOff = (Vec3?)DI["VecOff"];
		AngOff = (Ang?)DI["AngOff"];
		Duped = true;
		if ( ((Dictionary<string, object?>)Ent.EntityMods["SBEPD"]!).GetValueOrDefault( "Cont" ) != null )
		{
			SetController( CE.GetValueOrDefault( (int)N( DI["Cont"] ) ) );
		}
		PhysicsInitialize();
		GetSequenceData();
		Close();
	}

	public static Entity MakeDoor( Entity Player, Dictionary<string, object?> Data )
	{

		var ent = ents.Create( (string)Data["Class"]! );
		// duplicator.DoGeneric( ent, Data ): GAP, the generic position/model of the dupe is applied by the engine layer
		ent.Spawn();

		// duplicator.DoGenericPhysics( ent, Player, Data ): GAP, as above

		return ent;

	}
}
