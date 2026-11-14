using System.Collections.Generic;
using Wire.Gmod;

namespace Wire.Space.Caf;

//=============================================================================--
// 			Addon: CAF
// 			Author: SnakeSVx
//			Version: 0.1
//
//
//=============================================================================--

/// <summary>lua/includes/modules/customarmor.lua (module "CustomArmor").</summary>
public static class CustomArmor
{
	/// <summary>The CustomArmor object (the `list` table of the module).</summary>
	public sealed class list
	{
		public double armor;
		public Dictionary<object, double> muls = new();
		/// <summary>self.canreceivedamage, set by setArmorMultiplier.</summary>
		public bool canreceivedamage;

		public void Create()
		{
			armor = 0;
			muls = new();
		}

		/*
			Add multiplier for a certain armor type
			@param type
			@param amount
		*/
		public void setArmorMultiplier( object damtype, double amount )
		{
			muls[damtype] = amount;
			canreceivedamage = true;
		}

		/*
			Return the multiplier done for the certain Armortype
		*/
		public double GetArmormultiplier( object damtype )
		{
			return muls.TryGetValue( damtype, out var m ) ? m : 0;
		}

		public void SetArmor( double amount )
		{
			armor = amount;
		}

		public double GetArmor()
		{
			return armor;
		}
	}

	/// <summary>The global `tmp` Create assigns (no `local` in the Lua).</summary>
	public static list? tmp;

	//---------------------------------------------------------

	/*
		Create,
	*/
	public static list Create()
	{
		tmp = new list();
		tmp.Create();
		return tmp;
	}
}
