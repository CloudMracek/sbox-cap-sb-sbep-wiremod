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

/// <summary>lua/includes/modules/customattack.lua (module "CustomAttack").</summary>
public static class CustomAttack
{
	/// <summary>The CustomAttack object (the `list` table of the module).</summary>
	public sealed class list
	{
		public object? target, weapon, attacker;
		public Dictionary<object, double> attacks = new();
		public double piercing;

		public void Create( object? target, object? weapon, object? attacker )
		{
			this.target = target;
			this.weapon = weapon;
			this.attacker = attacker;
			attacks = new();
			piercing = 0;
		}

		public object? GetTarget()
		{
			return target;
		}

		public object? GetWeaponEntity()
		{
			return weapon;
		}

		public object? GetAttacker()
		{
			return attacker;
		}

		/*
			Add Damage for a certain attack type
			@param type
			@param amount
		*/
		public void AddAttack( object damtype, double amount )
		{
			attacks[damtype] = amount;
		}

		public void SetAttack( object damtype, double amount ) => AddAttack( damtype, amount ); // list.SetAttack = list.AddAttack

		public void setPiercing( double amount )
		{
			piercing = amount;
		}

		/*
			Return the damage done for the certain attack
		*/
		public double GetAttack( object damtype )
		{
			return attacks.TryGetValue( damtype, out var a ) ? a : 0;
		}

		public double GetPiercing()
		{
			return piercing;
		}
	}

	/// <summary>The global `tmp` Create assigns (no `local` in the Lua).</summary>
	public static list? tmp;

	//---------------------------------------------------------

	/*
		Create,

		Create the Damage OBject

		@param target
		@param weapon
		@param Attacker
	*/
	public static list Create( object? target, object? weapon, object? attacker )
	{
		tmp = new list();
		tmp.Create( target, weapon, attacker );
		return tmp;
	}
}
