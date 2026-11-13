// Generated from lua/entities/sbep_elev_housing/init.lua (LMT) and sbep_elev_system/init.lua (PMT).
using System.Collections.Generic;

namespace Wire.Entities;

/// <summary>One LMT entry: housing model, the up / down height of the part, the access table (4 sides) and its special flags.</summary>
public sealed record SbepLiftPart( string Model, double ZUD, double ZDD, int[] AT )
{
	public bool IsDH { get; init; }
	public bool IsShaft { get; init; }
	public bool IsVisor { get; init; }
	public bool IsHub { get; init; }
	public bool IsSpecial { get; init; }
	public double[]? MultiFloorTable { get; init; }
}

public static class SbepLiftData
{
	/// <summary>LMT: size ("S" / "L") -> part type -> data.</summary>
	public static readonly Dictionary<string, Dictionary<string, SbepLiftPart>> Parts = new()
	{
		["S"] = new()
		{
			["B"] = new( "models/smallbridge/elevators_small/sbselevb.mdl", 65.1, 65.1, new[] { 0,1,0,0 } ),
			["BE"] = new( "models/smallbridge/elevators_small/sbselevbe.mdl", 65.1, 65.1, new[] { 0,1,0,1 } ),
			["BEdh"] = new( "models/smallbridge/elevators_small/sbselevbedh.mdl", 195.3, 65.1, new[] { 0,1,0,1 }) { IsDH = true },
			["BEdw"] = new( "models/smallbridge/elevators_small/sbselevbedw.mdl", 65.1, 65.1, new[] { 0,1,0,1 } ),
			["BR"] = new( "models/smallbridge/elevators_small/sbselevbr.mdl", 65.1, 65.1, new[] { 1,1,0,0 } ),
			["BT"] = new( "models/smallbridge/elevators_small/sbselevbt.mdl", 65.1, 65.1, new[] { 1,1,1,0 } ),
			["BX"] = new( "models/smallbridge/elevators_small/sbselevbx.mdl", 65.1, 65.1, new[] { 1,1,1,1 } ),
			["M"] = new( "models/smallbridge/elevators_small/sbselevm.mdl", 65.1, 65.1, new[] { 0,1,0,0 } ),
			["ME"] = new( "models/smallbridge/elevators_small/sbselevme.mdl", 65.1, 65.1, new[] { 0,1,0,1 } ),
			["MEdh"] = new( "models/smallbridge/elevators_small/sbselevmedh.mdl", 195.3, 65.1, new[] { 0,1,0,1 }) { IsDH = true },
			["MEdw"] = new( "models/smallbridge/elevators_small/sbselevmedw.mdl", 65.1, 65.1, new[] { 0,1,0,1 } ),
			["MR"] = new( "models/smallbridge/elevators_small/sbselevmr.mdl", 65.1, 65.1, new[] { 1,1,0,0 } ),
			["MT"] = new( "models/smallbridge/elevators_small/sbselevmt.mdl", 65.1, 65.1, new[] { 1,1,1,0 } ),
			["MX"] = new( "models/smallbridge/elevators_small/sbselevmx.mdl", 65.1, 65.1, new[] { 1,1,1,1 } ),
			["T"] = new( "models/smallbridge/elevators_small/sbselevt.mdl", 65.1, 65.1, new[] { 0,1,0,0 } ),
			["TE"] = new( "models/smallbridge/elevators_small/sbselevte.mdl", 65.1, 65.1, new[] { 0,1,0,1 } ),
			["TEdh"] = new( "models/smallbridge/elevators_small/sbselevtedh.mdl", 195.3, 65.1, new[] { 0,1,0,1 }) { IsDH = true },
			["TEdw"] = new( "models/smallbridge/elevators_small/sbselevtedw.mdl", 65.1, 65.1, new[] { 0,1,0,1 } ),
			["TR"] = new( "models/smallbridge/elevators_small/sbselevtr.mdl", 65.1, 65.1, new[] { 1,1,0,0 } ),
			["TT"] = new( "models/smallbridge/elevators_small/sbselevtt.mdl", 65.1, 65.1, new[] { 1,1,1,0 } ),
			["TX"] = new( "models/smallbridge/elevators_small/sbselevtx.mdl", 65.1, 65.1, new[] { 1,1,1,1 } ),
			["S"] = new( "models/smallbridge/elevators_small/sbselevs.mdl", 65.1, 65.1, new[] { 0,0,0,0 }) { IsShaft = true },
			["S2"] = new( "models/smallbridge/elevators_small/sbselevs2.mdl", 65.1, 65.1, new[] { 0,0,0,0 }) { IsShaft = true },
			["BV"] = new( "models/smallbridge/station parts/sbbridgevisorb.mdl", 65.1, 65.1, new[] { 0,0,0,0 }) { IsVisor = true, IsSpecial = true },
			["MV"] = new( "models/smallbridge/station parts/sbbridgevisorm.mdl", 65.1, 65.1, new[] { 0,0,0,0 }) { IsVisor = true, IsSpecial = true },
			["TV"] = new( "models/smallbridge/station parts/sbbridgevisort.mdl", 65.1, 65.1, new[] { 0,0,0,0 }) { IsVisor = true, IsSpecial = true },
			["H"] = new( "models/smallbridge/station parts/sbhuble.mdl", 195.3, 195.3, new[] { 0,0,0,0 }) { IsHub = true, IsSpecial = true, MultiFloorTable = new double[] { 0, 130.2, 260.4 } },
		},
		["L"] = new()
		{
			["B"] = new( "models/smallbridge/elevators_large/sblelevb.mdl", 65.1, 65.1, new[] { 0,0,0,1 } ),
			["BE"] = new( "models/smallbridge/elevators_large/sblelevbe.mdl", 65.1, 65.1, new[] { 0,1,0,1 } ),
			["BEdh"] = new( "models/smallbridge/elevators_large/sblelevbedh.mdl", 195.3, 65.1, new[] { 0,1,0,1 }) { IsDH = true },
			["BR"] = new( "models/smallbridge/elevators_large/sblelevbr.mdl", 65.1, 65.1, new[] { 1,1,0,0 } ),
			["BT"] = new( "models/smallbridge/elevators_large/sblelevbt.mdl", 65.1, 65.1, new[] { 1,1,1,0 } ),
			["BX"] = new( "models/smallbridge/elevators_large/sblelevbx.mdl", 65.1, 65.1, new[] { 1,1,1,1 } ),
			["M"] = new( "models/smallbridge/elevators_large/sblelevm.mdl", 65.1, 65.1, new[] { 0,0,0,1 } ),
			["ME"] = new( "models/smallbridge/elevators_large/sblelevme.mdl", 65.1, 65.1, new[] { 0,1,0,1 } ),
			["MEdh"] = new( "models/smallbridge/elevators_large/sblelevmedh.mdl", 195.3, 65.1, new[] { 0,1,0,1 }) { IsDH = true },
			["MR"] = new( "models/smallbridge/elevators_large/sblelevmr.mdl", 65.1, 65.1, new[] { 1,1,0,0 } ),
			["MT"] = new( "models/smallbridge/elevators_large/sblelevmt.mdl", 65.1, 65.1, new[] { 1,1,1,0 } ),
			["MX"] = new( "models/smallbridge/elevators_large/sblelevmx.mdl", 65.1, 65.1, new[] { 1,1,1,1 } ),
			["T"] = new( "models/smallbridge/elevators_large/sblelevt.mdl", 65.1, 65.1, new[] { 0,0,0,1 } ),
			["TE"] = new( "models/smallbridge/elevators_large/sblelevte.mdl", 65.1, 65.1, new[] { 0,1,0,1 } ),
			["TEdh"] = new( "models/smallbridge/elevators_large/sblelevtedh.mdl", 195.3, 65.1, new[] { 0,1,0,1 }) { IsDH = true },
			["TR"] = new( "models/smallbridge/elevators_large/sblelevtr.mdl", 65.1, 65.1, new[] { 1,1,0,0 } ),
			["TT"] = new( "models/smallbridge/elevators_large/sblelevtt.mdl", 65.1, 65.1, new[] { 1,1,1,0 } ),
			["TX"] = new( "models/smallbridge/elevators_large/sblelevtx.mdl", 65.1, 65.1, new[] { 1,1,1,1 } ),
			["S"] = new( "models/smallbridge/elevators_large/sblelevs.mdl", 65.1, 65.1, new[] { 0,0,0,0 }) { IsShaft = true },
			["S2"] = new( "models/smallbridge/elevators_large/sblelevs2.mdl", 65.1, 65.1, new[] { 0,0,0,0 }) { IsShaft = true },
		},
	};

	/// <summary>PMT: the elevator panel models by access-point count (1 = four, 2 = three, 3 = two opposite, 4 = two adjacent, 5 = one).</summary>
	public static readonly Dictionary<string, string[]> Panels = new()
	{
		["S"] = new[] { "models/smallbridge/elevators_small/sbselevp0.mdl", "models/smallbridge/elevators_small/sbselevp1.mdl", "models/smallbridge/elevators_small/sbselevp2e.mdl", "models/smallbridge/elevators_small/sbselevp2r.mdl", "models/smallbridge/elevators_small/sbselevp3.mdl" },
		["L"] = new[] { "models/smallbridge/elevators_Large/sblelevp0.mdl", "models/smallbridge/elevators_Large/sblelevp1.mdl", "models/smallbridge/elevators_Large/sblelevp2e.mdl", "models/smallbridge/elevators_Large/sblelevp2r.mdl", "models/smallbridge/elevators_Large/sblelevp3.mdl" },
	};
}
