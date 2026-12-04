#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/weapon_asura.lua (RononDex, aVoN): the Asuran hand weapon, shoots the energy_pulse.
/// GAPS: SWEP.WepSelectIcon / surface.GetTextureID is the engine layer's; Player:GiveAmmo has no ammo types in S&amp;box (see Entity.GiveAmmo).
/// </summary>
public class WeaponAsura : Swep
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapon")) then return end

	public WeaponAsura()
	{
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_asuran" );
		Category = SGLanguage.GetMessage( "weapon_cat" );
		// end
		Author = "RononDex";
		Purpose = "Kill People";
		Instructions = "Shoot First, ask questions later";
		Slot = 3;
		SlotPos = 3;
		DrawAmmo = false;
		DrawCrosshair = true;
		ViewModel = "models/micropro/Asuragun/v_asugun/v_asugun.mdl";
		WorldModel = "models/micropro/Asuragun/w_asugun/w_asugun.mdl";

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
		list.Add( "NPCUsableWeapons", new NpcWeapon( "weapon_asura", swep.PrintName ?? "" ) );
	}

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "weapon_asura", () => new WeaponAsura() );
		Load( w, () => new WeaponAsura() );
	}

	public override void Initialize()
	{
		SetWeaponHoldType( "pistol" );
	}

	// if CLIENT then
	// Inventory Icon: if(file.Exists("materials/VGUI/weapons/asuran_inventory.vmt","GAME")) then SWEP.WepSelectIcon = surface.GetTextureID("VGUI/weapons/asuran_inventory"); end   (GAP, see above)

	public void EquipAmmo()
	{
		if ( Owner != null )
		{
			Owner.GiveAmmo( 100, "HelicopterGun" );
		}
	}

	public override bool Deploy()
	{
		if ( !IsValid( this ) || !IsValid( Owner ) ) return false;
		Owner!.EmitSound( Sound( "pulse_weapon/asuran_hand_deploy.wav" ), 75, math.random( 75, 125 ) );
		return true;
	}

	public bool? Effects() //###### Energy Muzzle and Recoil Effect @RononDex,aVoN
	{
		if ( !IsValid( Owner ) || ( Owner!.IsPlayer() && Owner.GetAmmoCount( Primary.Ammo ) <= 0 ) ) return null;
		Weapon.SendWeaponAnim( ACT_VM_PRIMARYATTACK );
		// Muzzle
		var fx = new EffectData();
		fx.SetScale( 0 );
		fx.SetOrigin( Owner.GetShootPos() );
		fx.SetEntity( Owner );
		fx.SetAngles( new Ang( 255, 50, 50 ) );
		fx.SetRadius( 64 );
		util.Effect( "energy_muzzle_asuran", fx, true );
		// Shot
		Weapon.SetNextPrimaryFire( CurTime() + 0.2 );
		return true;
	}

	public override bool? PrimaryAttack() //###### Shoot @Ronondex, aVoN
	{
		if ( Weapon.GetNextPrimaryFire() > CurTime() ) return null;
		if ( !IsValid( Owner ) || ( Owner!.IsPlayer() && Owner.GetAmmoCount( Primary.Ammo ) <= 0 ) ) return null;
		Effects();

		if ( SERVER )
		{
			var p = Owner!;
			double multiply = 3; // Default inaccuracy multiplier
			var aimvector = p.GetAimVector();
			var shootpos = p.GetShootPos();
			var vel = p.GetVelocity();
			var filter = new List<Entity?> { Owner, Weapon };

			// Add inaccuracy for players!
			if ( p.IsPlayer() )
			{
				var right = aimvector.Angle().Right();
				var up = aimvector.Angle().Up();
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
				aimvector = ( trace.HitPos - shootpos ).GetNormalized();
			}
			var e = (EnergyPulse)ents.Create( "energy_pulse" );
			e.SetPos( shootpos );
			e.PrepareBullet( aimvector, multiply, 8000, 1 );
			e.SetOwner( p );
			e.Owner = p;
			e.Damage = 100;
			e.Spawn();
			e.Activate();
			e.SetColor( Color( 119, 176, 255, 215 ) );
			p.EmitSound( Sound( "pulse_weapon/asuran_hand_fire.wav" ), 90, math.random( 97, 103 ) );
			if ( Owner!.IsPlayer() ) TakePrimaryAmmo( 1 ); // Take one Ammo
		}
		return null;
	}
}
