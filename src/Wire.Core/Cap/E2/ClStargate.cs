using System.Collections.Generic;
using Wire.Gmod;

namespace Wire.Cap.E2;

/// <summary>
/// lua/entities/gmod_wire_expression2/core/custom/cl_stargate.lua: the client side of the Stargate E2 extension, the E2 helper descriptions
/// and the stargate fonts in the EGP font list. The E2 helper and the EGP are not Lua tables here: <c>descriptions</c> stands for
/// E2Helper.Descriptions and <c>validFonts</c> for EGP.ValidFonts (nil when EGP is not installed).
/// </summary>
public static class ClStargate
{
	// if (E2Helper==nil) then return end   (descriptions == null)
	public static void Run( Dictionary<string, string>? descriptions, List<string>? validFonts )
	{
		if ( descriptions == null ) return;

		// if EGP and EGP.ValidFonts then
		if ( validFonts != null )
		{
			int? insertid = null;
			for ( var k = 0; k < validFonts.Count; k++ )
			{
				var v = validFonts[k];
				if ( v.StartsWith( "WireEGP_" ) )
				{
					insertid = k + 1; // Lua index
					break;
				}
			}
			// insert to table with correct order client-side
			if ( insertid is { } id )
			{
				validFonts.Insert( id - 1, "Stargate Address Glyphs SG1" );
				validFonts.Insert( id + 1 - 1, "Stargate Address Glyphs Concept" );
				validFonts.Insert( id + 2 - 1, "Stargate Address Glyphs U" );
				validFonts.Insert( id + 3 - 1, "Stargate Address Glyphs Atl" );
				validFonts.Insert( id + 4 - 1, "Anquietas" );
				validFonts.Insert( id + 5 - 1, "Quiver" );
			}
		}

		descriptions["stargateDial"] = "Dial gate.\nSyntax: address, mode.\nModes: 0 - slow, 1 - fast, 2 - nox.";
		descriptions["stargateClose"] = "Close stargate or abort dialling.";
		descriptions["stargateDHDPressButton"] = "Press button on DHD (not stargate!).";
		descriptions["stargateSystemType"] = "Return stargate system.\n1 - Group System, 0 - Galaxy System.";
		descriptions["stargateAsgardTeleport"] = "Teleport things using Asgard Teleport.\nSyntax: from, to, all (if all = 0 - only players).\nExample: stargateAsgardTeleport(vec(0,0,0),vec(10,10,10),0)";
		descriptions["stargateOverloadPerc"] = "Return stargate overload percent.\nGate will explode in 30 seconds after get 100 percent.";
		descriptions["stargateOverload"] = "Return 1 if stargate has overload by overloader\nReturn 2 if gate will explode in 30 seconds.";
		descriptions["stargateAsuranBeam"] = "Return 1 if stargate has asuran gate weapon active.";
		descriptions["stargateRandomAddress"] = "Generate new random address and/or name.\nModes:\n0 - Generate new address and name.\n1 - Generate only new address.\n2 - Generate only new name.";
		descriptions["stargateTransferEnergy"] = "Transfer energy between two connected stargates.\nUse negative value to retrieve energy.\nReturns transferred amount of energy if successful.";
		descriptions["stargateTransferResource"] = "Transfer resource between two connected stargates.\nUse negative value to retrieve resource.\nCan transfer only to dialled gate (not from).\nReturns transferred amount of resource if successful.";
	}
}
