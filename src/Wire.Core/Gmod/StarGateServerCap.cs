using System;

namespace Wire.Gmod;

// lua/stargate/server/cap.lua (the shield related functions, lines 110-180)
public static partial class StarGate
{
	public static Entity? FindShield( Entity ent )
	{
		Entity? gate = null;
		double dist = 10000;
		var pos = ent.GetPos();
		foreach ( var v in ents.FindByClass( "shield_core_button" ) )
		{
			var sg_dist = (pos - v.GetPos()).Length;
			if ( dist >= sg_dist )
			{
				dist = sg_dist;
				gate = v;
			}
		}
		return gate;
	}

	// StarGate.IsInsideShieldCore(ent, core): lives in ShimShieldCoreProvisional.cs until agent A's file is merged; see there.

	// added by AlexALX for nuke explosions
	// anywat it bit buggy with shield core somewhy, wrong angles or so
	public static bool IsInShield( Entity ent )
	{
		var pos = ent.GetPos();
		var shields = new[] { "shield", "ship_shield", "shield_core_buble" };

		foreach ( var s in shields )
		{
			foreach ( var v in ents.FindByClass( s ) )
			{
				var sh_dist = (pos - v.GetPos()).Length;
				if ( s == "shield" )
				{
					var sh = (IShieldEntity)v;
					if ( sh_dist <= sh.Size && !sh.IsContainment() )
					{
						return true;
					}
				}
				else if ( s == "ship_shield" )
				{
					double Size = 200;
					if ( sh_dist <= Size )
					{
						return true;
					}
				}
				else
				{
					var core = (IShieldCoreShape)v;
					if ( !core.CoreDepleted && core.HasEnabled && IsInsideShieldCore( ent, v ) )
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	public static Entity? GetMultipleOwner( Entity ent ) // Ugly, no validation, but works :p
	{
		var own = ent;
		if ( Gmod.IsValid( own ) )
		{
			if ( own.IsPlayer() ) return own;
			if ( own.Owner != null && own.Owner.IsPlayer() ) return own.Owner;

			own = ent.GetOwner()!;
			if ( Gmod.IsValid( own ) )
			{
				if ( own.IsPlayer() ) return own;
				if ( own.Owner != null && own.Owner.IsPlayer() ) return own.Owner;

				own = ent.GetOwner()!;
				if ( Gmod.IsValid( own ) )
				{
					if ( own.IsPlayer() ) return own;
					if ( own.Owner != null && own.Owner.IsPlayer() ) return own.Owner;
				}
			}
		}
		return null;
	}
}
