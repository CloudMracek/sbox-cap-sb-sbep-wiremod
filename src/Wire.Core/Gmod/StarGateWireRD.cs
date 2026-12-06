using System;
using System.Collections.Generic;

namespace Wire.Gmod;

// ======================================================================================================================================
// lua/stargate/server/wire_rd.lua: the parts that select and drive the Resource Distribution addons (RD2, RD3 / CAF, Environments).
// None of them exists in S&box (StarGate.HasResourceDistribution is false), so each function answers as the Lua does without the addon.
// The wire half (CreateWireOutputs ... GetWire), the RD getters and the keyboard keys are in the files that have the entity they work on
// (Entity.cs, ShimShield.cs, ShimStargateBase.cs).
// ======================================================================================================================================

public static partial class StarGate
{
	public static partial class WireRD
	{
		// local RD; local IsThree; function StarGate.RDThree(): `CAF and CAF.GetAddon("Resource Distribution")`: there is no CAF RD addon
		/// <summary>StarGate.RDThree(): CAF.GetAddon("Resource Distribution") is nil, so IsThree = false.</summary>
		public static bool RDThree() => false;

		/// <summary>StarGate.RDEnv(): the global Environments is nil, so IsEnv = false.</summary>
		public static bool RDEnv() => false;

		/// <summary>
		/// StarGate.RDTwo() (added by AlexALX for fix an error when installed broken rd2 or other energy addon): RD_AddResource is nil, so the Lua
		/// sets StarGate.HasResourceDistribution = false, clears HasRD / HasResourceDistribution of every scripted entity that has it and IsTwo = false.
		/// </summary>
		public static bool RDTwo()
		{
			// if(RD_AddResource!=nil) then IsTwo = true; return true; end: there is no RD2
			// update sents for prevent errors
			HasResourceDistribution = false;
			// for k,v in pairs(scripted_ents.GetList()) do if (v.HasRD) then v.HasRD = false; v.HasResourceDistribution = false; end end
			// GAP: the translated classes read StarGate.HasResourceDistribution (false) themselves, there is no per-class copy to clear
			return false;
		}

		/// <summary>
		/// Environments_ApplyDupeInfo( ent, CreatedEntities, Player ): `if(Environments) then Environments_ApplyDupeInfo(...)` of PostEntityPaste. The
		/// body (ent:Link(node), Environments.Create_Beam ...) needs the Environments addon: GAP, never called without it.
		/// </summary>
		static void Environments_ApplyDupeInfo( Entity ent, object? CreatedEntities, Entity? Player ) { }

		/// <summary>StarGate.WireRD.OnRestore(self): `if(WireAddon) then Wire_Restored(self.Entity)`; GAP: no save games in S&amp;box (see saverestore in ShimCaf.cs).</summary>
		public static void OnRestore( Entity self ) { }
	}

	// ENT.Link / ENT.GetResourceAmount / ENT.Unlink are defined by LifeSupportAndWire only `if (Environments)`: no Environments, no members.
}
