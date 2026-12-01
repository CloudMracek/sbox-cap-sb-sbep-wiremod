using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/weapon_malp_remote.lua (MALP remote, RononDex): the weapon that takes and gives back control of the MALP. SWEP.Base = "weapon_base".
/// GAP: file.Exists("materials/VGUI/weapons/malp.vmt","GAME") / SWEP.WepSelectIcon (client) is the engine layer's.
/// </summary>
public class WeaponMalpRemote : Swep
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public WeaponMalpRemote()
	{
		// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base")) then return end  (GAP: see Load)
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_misc_malp" );
		Category = SGLanguage.GetMessage( "weapon_misc_cat" );
		// end
		Author = "RononDex";
		Purpose = "Control the MALP";
		Instructions = "Primary: Control \n Secondary: Exit";
		// list.Set("CAP.Weapon", SWEP.PrintName or "", SWEP);  (Load)
		Base = "weapon_base";
		Slot = 3;
		SlotPos = 3;
		DrawAmmo = false;
		DrawCrosshair = true;
		ViewModel = "models/Iziraider/remote/v_remote.mdl";
		WorldModel = "models/Iziraider/remote/w_remote.mdl";
		HoldType = "slam";

		// -- Lol, without this we can't use this weapon in mp on gmod13...
		// if SERVER then AddCSLuaFile(); end

		// primary.
		Primary.ClipSize = -1;
		Primary.DefaultClip = -1;
		Primary.Automatic = true;
		Primary.Ammo = "none";

		// secondary
		Secondary.ClipSize = -1;
		Secondary.DefaultClip = -1;
		Secondary.Automatic = false;
		Secondary.Ammo = "none";
	}

	/// <summary>The file level part: list.Set("CAP.Weapon", ...), run once per world.</summary>
	public static void Load( GmodWorld w, System.Func<Swep> make )
	{
		w.Enter();
		var swep = make();
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );
	}

	public override void Initialize()
	{
		SetWeaponHoldType( HoldType );
	}

	/*
	function SWEP:Initialize()
		self.MalpNum = 0
		self:FindMALP()
	end
	... (the commented out FindMALP / Think / SecondaryAttack / PrimaryAttack of the Lua)
	*/

	//########## Take control of the MALP @RononDex
	public override bool? PrimaryAttack()
	{
		SendWeaponAnim( ACT_VM_PRIMARYATTACK );
		foreach ( var v in ents.FindByClass( "malp" ) )
		{
			if ( IsValid( v ) )
			{
				if ( v.Owner == Owner || game.SinglePlayer() )
				{
					var m = (Malp)v;
					if ( !m.Control )
					{
						m.StartControl( Owner! );
					}
				}
			}
		}
		return null;
	}

	//########### Loose control of the MALP @RononDex
	public override bool? SecondaryAttack()
	{
		SendWeaponAnim( ACT_VM_SECONDARYATTACK );
		foreach ( var v in ents.FindByClass( "malp" ) )
		{
			if ( IsValid( v ) )
			{
				if ( v.Owner == Owner || game.SinglePlayer() )
				{
					var m = (Malp)v;
					if ( m.Control )
					{
						m.UnControl( Owner! );
					}
				}
			}
		}
		return null;
	}
}
