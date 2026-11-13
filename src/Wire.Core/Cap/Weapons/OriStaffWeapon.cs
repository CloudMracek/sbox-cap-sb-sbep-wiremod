using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Weapons;

/// <summary>lua/weapons/ori_staff_weapon.lua (RononDex, Rafael De Jongh): the Ori staff weapon, shooting the energy_pulse of the staff.</summary>
public class OriStaffWeapon : Swep
{
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapon")) then return end
	public OriStaffWeapon()
	{
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_ori_staff" );
		Category = SGLanguage.GetMessage( "weapon_cat" );
		// end
		Author = "RononDex, Rafael De Jongh";
		Purpose = "Kill the non believers";
		Instructions = "Shoot the Non Believers";
		Slot = 3;
		SlotPos = 3;
		DrawAmmo = false;
		DrawCrosshair = true;
		ViewModel = "models/Boba_Fett/ori_staff/v_ori_staff.mdl";
		WorldModel = "models/Boba_Fett/ori_staff/w_ori_staff.mdl";

		// Lol, without this we can't use this weapon in mp on gmod13...
		// if SERVER then AddCSLuaFile(); end

		// primary.
		Primary.ClipSize = -1;
		Primary.DefaultClip = 100;
		Primary.Automatic = false;
		Primary.Ammo = "HelicopterGun";

		// secondary
		Secondary.ClipSize = -1;
		Secondary.DefaultClip = -1;
		Secondary.Automatic = false;
		Secondary.Ammo = "none";
	}

	/// <summary>The file level part: list.Set("CAP.Weapon", ...), list.Add("NPCUsableWeapons", ...), run once per world.</summary>
	public static void Load( GmodWorld w, Func<Swep> make )
	{
		w.Enter();
		var swep = make();
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );
		// Add weapon for NPCs
		list.Add( "NPCUsableWeapons", new NpcWeapon( "ori_staff_weapon", swep.PrintName ?? "" ) );
	}

	public override void Initialize()
	{

		SetWeaponHoldType( "shotgun" );

	}

	public void Effects() //###### Energy Muzzle and Recoil Effect @RononDex,aVoN
	{

		if ( !IsValid( Owner ) || ( Owner!.IsPlayer() && Owner.GetAmmoCount( Primary.Ammo ) <= 0 ) ) return;
		Weapon.SendWeaponAnim( ACT_VM_PRIMARYATTACK );
		// Shot
		Weapon.SetNextPrimaryFire( CurTime() + 0.5 );
		//	return true;
	}

	// if CLIENT then
	// Inventory Icon
	// if(file.Exists("materials/VGUI/weapons/ori_staff_weapon_inventory.vmt","GAME")) then
	//   SWEP.WepSelectIcon = surface.GetTextureID("VGUI/weapons/ori_staff_weapon_inventory");
	public static int WepSelectIcon;
	public static void LoadClient()
	{
		if ( FileExists( "materials/VGUI/weapons/ori_staff_weapon_inventory.vmt" ) ) WepSelectIcon = surface.GetTextureID( "VGUI/weapons/ori_staff_weapon_inventory" );
	}

	public override bool? PrimaryAttack() //###### Shoot @Ronondex, aVoN
	{

		if ( Weapon.GetNextPrimaryFire() > CurTime() ) return null;
		if ( !IsValid( Owner ) || ( Owner!.IsPlayer() && Owner.GetAmmoCount( Primary.Ammo ) <= 0 ) ) return null;

		Effects();


		if ( SERVER )
		{

			var p = Owner;
			double multiply = 3; // Default inaccuracy multiplier
			var aimvector = p.GetAimVector();
			var shootpos = p.GetShootPos();
			var vel = p.GetVelocity();
			var filter = new List<Entity?> { Owner, Weapon };

			// Add inaccuracy for players!
			if ( p.IsPlayer() )
			{
				var aim = SourceMath.AngleVectors( SourceMath.VectorAngles( aimvector ) );
				var right = aim.Right;
				var up = aim.Up;
				// Check, how far we can go to right (avoids exploding shots on the wall right next to you)
				var max = util.QuickTrace( shootpos, right * 100, filter ).Fraction * 100 - 10;
				var trans = right.Dot( vel ) * right / 25;
				if ( p.Crouching() )
				{
					multiply = 0.3; // We are in crouch - Make it really accurate!
					// We need to adjust shootpos or it will look strange
					shootpos = shootpos + math.Clamp( 15, -10, max ) * right - 4 * up + trans;
				}
				else
				{
					// He stands
					shootpos = shootpos + math.Clamp( 23, -10, max ) * right - 15 * up + trans;
				}
				multiply = multiply * math.Clamp( vel.Length / 500, 0.3, 3 ); // We are moving - Make it inaccurate depending on the velocity
			}
			else // It's an NPC
			{
				multiply = 0;
			}
			// Now, we need to correct the velocity depending on the changed shootpos above.
			var trace = util.QuickTrace( p.GetShootPos(), 16 * 1024 * aimvector, filter );
			if ( trace.Hit )
			{
				aimvector = SourceMath.Normalized( trace.HitPos - shootpos );
			}
			var e = (EnergyPulse)ents.Create( "energy_pulse" );
			e.SetPos( shootpos + p.GetForward() * 94 + p.GetRight() * -15 + p.GetUp() * 5 );
			e.PrepareBullet( aimvector, multiply, 8000, 2 );
			e.SetOwner( p );
			e.Owner = p;
			e.Damage = 100;
			e.Spawn();
			e.Activate();
			e.SetColor( GmodLib.Color( 119, 176, 255, 215 ) );
			p.EmitSound( "pulse_weapon/ori_staff.wav", 90, math.random( 90, 110 ) );
			if ( Owner.IsPlayer() ) TakePrimaryAmmo( 1 ); // Take one Ammo
		}
		return null;
	}
}
