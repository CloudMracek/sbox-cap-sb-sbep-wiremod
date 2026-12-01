using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/weapons/weapon_jumper_remote.lua (Jumper remote, RononDex, Rafael De Jongh): cloak or shield, door and selfdestruct of the puddle jumper of the owner.
/// SWEP.Base = "weapon_base". GAP: file.Exists("materials/VGUI/weapons/remote_inventory.vmt","GAME") / SWEP.WepSelectIcon (client) is the engine layer's.
/// </summary>
public class WeaponJumperRemote : Swep
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public double Delay = 0.5;

	public WeaponJumperRemote()
	{
		// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end  (GAP: see Load)
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_misc_jumper" );
		Category = SGLanguage.GetMessage( "weapon_misc_cat" );
		// end
		Author = "RononDex, Rafael De Jongh";
		Purpose = "Use features of Jumper";
		Instructions = "Primary: Cloak \n Secondary: Door \n Reload: Selfdestruct";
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

	//########## Toggle Cloak @RononDex
	public override bool? PrimaryAttack()
	{
		SendWeaponAnim( ACT_VM_PRIMARYATTACK );
		timer.Simple( Delay, () =>
		{
			foreach ( var v in ents.FindByClass( "puddle_jumper" ) )
			{
				if ( IsValid( v ) && IsValid( Owner ) )
				{
					if ( v.Owner == Owner )
					{
						if ( !Owner!.KeyDown( IN_USE ) )
						{
							var j = (PuddleJumper)v;
							if ( IsValid( j.Shields ) && ((Wire.Cap.Shield.ShipShieldGenerator)j.Shields!).Enabled() )
							{
								j.ToggleShield();
							}
							else
							{
								j.ToggleCloak();
							}
						}
					}
				}
			}
		} );
		return null;
	}

	//########## Toggle Door @RononDex
	public override bool? SecondaryAttack()
	{
		SendWeaponAnim( ACT_VM_SECONDARYATTACK );
		timer.Simple( Delay, () =>
		{
			foreach ( var v in ents.FindByClass( "puddle_jumper" ) )
			{
				if ( IsValid( v ) && IsValid( this ) && IsValid( v.Owner ) && IsValid( Owner ) )
				{
					if ( v.Owner == Owner )
					{
						if ( !Owner!.KeyDown( IN_USE ) )
						{
							((PuddleJumper)v).ToggleDoor();
						}
					}
				}
			}
		} );
		return null;
	}

	//########## Go BOOM!!! @RononDex
	public override void Reload()
	{
		SendWeaponAnim( ACT_VM_RELOAD );
		timer.Simple( Delay, () =>
		{
			foreach ( var v in ents.FindByClass( "puddle_jumper" ) )
			{
				if ( IsValid( v ) && IsValid( v.Owner ) && IsValid( Owner ) )
				{
					if ( v.Owner == Owner )
					{
						if ( !Owner!.KeyDown( IN_USE ) )
						{
							((PuddleJumper)v).DoKill();
							Owner.SelectWeapon( "weapon_crowbar" );
						}
					}
				}
			}
		} );
	}

	//######### Repair Function & Shield Activation@RononDex
	public override bool Think()
	{
		if ( Owner!.KeyDown( IN_USE ) )
		{
			/* No Longer Included in The Jumper
			if(self.Owner:KeyDown(IN_ATTACK2)) then ... v:Repair() ... end
			*/
			if ( Owner.KeyDown( IN_ATTACK ) )
			{
				timer.Simple( Delay, () =>
				{
					foreach ( var v in ents.FindByClass( "puddle_jumper" ) )
					{
						if ( v.Owner == Owner )
						{
							((PuddleJumper)v).ToggleShield();
						}
					}
				} );
			}
		}
		return true;
	}
}
