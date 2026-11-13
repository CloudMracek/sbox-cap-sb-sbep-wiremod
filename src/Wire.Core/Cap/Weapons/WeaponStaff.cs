using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/weapon_staff.lua (Staff Weapon for GarrysMod10, Copyright (C) 2007 aVoN): the Jaffa staff weapon. One class for the shared part and
/// the SERVER block; the CLIENT block (icons, language, GetViewModelPosition) is the static members at the end.
/// </summary>
public class WeaponStaff : Swep
{
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapon")) then return end
	public WeaponStaff()
	{
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_staff" );
		Category = SGLanguage.GetMessage( "weapon_cat" );
		// end
		Author = "aVoN";
		Contact = "http://forums.facepunchstudios.com/aVoN";
		Purpose = "Kill Tau'ri";
		Instructions = "Ask your local Goa'uld master for instructions";
		Base = "weapon_base";
		Slot = 2;
		SlotPos = 3;
		DrawAmmo = true;
		DrawCrosshair = true;
		ViewModel = "models/zup/staff/v_staff.mdl";
		WorldModel = "models/zup/staff/w_staff.mdl";
		HoldType = "shotgun";

		// primary.
		Primary.ClipSize = -1;
		Primary.DefaultClip = 100;
		Primary.Automatic = true;
		Primary.Ammo = "CombineCannon";

		// secondary
		Secondary.ClipSize = -1;
		Secondary.DefaultClip = -1;
		Secondary.Automatic = false;
		Secondary.Ammo = "none";
	}

	/// <summary>SWEP.Sounds (SERVER).</summary>
	public sealed class SoundTable { public string Shot = "pulse_weapon/staff_weapon.mp3", Deploy = "pulse_weapon/staff_engage.mp3", Disengage = "pulse_weapon/staff_disengage.mp3", Holster = "pulse_weapon/staff_holster.mp3"; }
	public SoundTable Sounds = new();

	public bool IsEngaged;

	/// <summary>The file level part: list.Set("CAP.Weapon", ...), list.Add("NPCUsableWeapons", ...), run once per world.</summary>
	public static void Load( GmodWorld w, Func<Swep> make )
	{
		w.Enter();
		var swep = make();
		// spawnables.
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );
		// Add weapon for NPCs
		list.Add( "NPCUsableWeapons", new NpcWeapon( "weapon_staff", swep.PrintName ?? "" ) );
	}

	//################### Deploy @aVoN || #tweaked by #CryptAlchemy (what's with the ##s???)
	public override bool Deploy()
	{
		// Animation
		Weapon.SendWeaponAnim( ACT_VM_DRAW );
		// Muzzle
		Muzzle();
		if ( SERVER && IsValid( this ) && IsValid( Owner ) ) Owner!.EmitSound( Sounds.Deploy, math.random( 90, 110 ), math.random( 90, 110 ) );
		IsEngaged = true;
		return true;
	}

	//################### Muzzleflash @aVoN
	public void Muzzle()
	{
		if ( !IsValid( Owner ) ) return;
		if ( !IsEngaged ) return;
		// Muzzle
		var fx = new EffectData();
		fx.SetScale( 0 );
		fx.SetOrigin( Owner!.GetShootPos() );
		fx.SetEntity( Owner );
		fx.SetAngles( new Ang( 255, 200, 120 ) );
		fx.SetRadius( 64 );
		util.Effect( "energy_muzzle", fx, true );
	}

	//################### Shoot @aVoN
	public override bool? PrimaryAttack()
	{
		if ( Weapon.GetNextPrimaryFire() > CurTime() ) return null;
		if ( !IsValid( Owner ) || ( Owner!.IsPlayer() && Owner.GetAmmoCount( Primary.Ammo ) <= 0 ) ) return null;
		if ( !IsEngaged && !Owner.IsNPC() ) return null;
		Weapon.SendWeaponAnim( ACT_VM_PRIMARYATTACK );
		// Muzzle
		Muzzle();
		// Shot
		if ( SERVER ) SVPrimaryAttack();
		Weapon.SetNextPrimaryFire( CurTime() + 0.4 );
		return true;
	}

	//################### Disengage @CryptAlchemy

	public override bool? SecondaryAttack()
	{
		if ( !IsValid( Owner ) ) return null;
		if ( IsEngaged )
		{
			// Animation
			Weapon.SendWeaponAnim( ACT_VM_SECONDARYATTACK );
			// Sound
			if ( SERVER && IsValid( this ) && IsValid( Owner ) )
				timer.Simple( 0.3, () =>
				{
					if ( !IsValid( this ) || !IsValid( Owner ) ) return;
					Owner!.EmitSound( Sounds.Holster, math.random( 90, 110 ), math.random( 90, 110 ) );
				} );
			IsEngaged = false;
			return true;
		}
		else
		{
			// Animation
			Weapon.SendWeaponAnim( ACT_VM_DRAW );
			// Muzzle
			Muzzle();
			if ( SERVER && IsValid( this ) && IsValid( Owner ) ) Owner!.EmitSound( Sounds.Deploy, math.random( 90, 110 ), math.random( 90, 110 ) );
			IsEngaged = true;
			return true;
		}
	}

	//################### We don't this stuffz @CryptAlchemy
	public override bool ShootEffects() => false;
	public override bool ShootBullet() => false;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapon")) then return end
	// AddCSLuaFile();

	//################### Init the SWEP @aVoN
	public override void Initialize()
	{
		// Sets how fast and how much shots an NPC shall do
		SetNPCFireRate( 0.6 );
		SetNPCMinBurst( 0 );
		SetNPCMaxBurst( 0 );
		// Set holdtype, depending on NPCs, so it doesn't look too strange
		timer.Simple( 0.2,
			() =>
			{
				if ( !IsValid( this ) ) return; // (IsValid(self) and self.SetWeaponHoldType)
				if ( Owner != null && Owner.IsValid() && Owner.IsNPC() )
				{
					var cls = Owner.GetClass();
					if ( cls != "npc_metropolice" )
						SetWeaponHoldType( "ar2" );
				}
			}
		);
		SetWeaponHoldType( HoldType );
	}

	//################### Holster @aVoN
	public override bool Holster()
	{
		if ( IsEngaged )
			Owner!.EmitSound( Sounds.Holster, 90, math.random( 90, 110 ) );
		return true;
	}

	//################### Shoot @aVoN
	public void SVPrimaryAttack()
	{

		Weapon.SetNextPrimaryFire( CurTime() + 0.4 );

		var p = Owner!;
		double multiply = 10; // Default inaccuracy multiplier
		var aimvector = p.GetAimVector();
		var shootpos = p.GetShootPos();
		var vel = p.GetVelocity();
		var filter = new List<Entity?> { Owner, Weapon };
		if ( p.IsPlayer() ) // Player is holding the weapon
		{
			// Some translation to make the shot look like it always comes out from the weapon's front depending how fast the player moves
			var aim = SourceMath.AngleVectors( SourceMath.VectorAngles( aimvector ) );
			var right = aim.Right;
			var up = aim.Up;
			// Check, how far we can go to right (avoids exploding shots on the wall right next to you)
			var max = util.QuickTrace( shootpos, right * 100, filter ).Fraction * 100 - 10;
			var trans = right.Dot( vel ) * right / 25;
			if ( p.Crouching() )
			{
				multiply = 1; // We are in crouch - Make it really accurate!
				// We need to adjust shootpos or it will look strange
				shootpos = shootpos + math.Clamp( 15, -10, max ) * right - 4 * up + trans;
			}
			else
			{
				// He stands
				shootpos = shootpos + math.Clamp( 23, -10, max ) * right - 15 * up + trans;
			}
			multiply = multiply * math.Clamp( vel.Length / 80, 1, 10 ); // We are moving - Make it inaccurate depending on the velocity
		}
		else // It's an NPC
		{
			multiply = 0;
		}
		// Now, we need to correct the velocity depending on the changed shootpos above.
		var t = util.QuickTrace( p.GetShootPos(), 16 * 1024 * aimvector, filter );
		if ( t.Hit )
		{
			aimvector = SourceMath.Normalized( t.HitPos - shootpos );
		}
		// Add some randomness to the velocity
		var e = (EnergyPulse)ents.Create( "energy_pulse" );
		e.PrepareBullet( aimvector, multiply, 8000, 2 );
		e.SetPos( shootpos );
		e.SetOwner( p );
		e.Owner = p;
		e.Spawn();
		e.Activate();
		p.EmitSound( Sounds.Shot, 90, math.random( 90, 110 ) );
		if ( Owner.IsPlayer() ) TakePrimaryAmmo( 1 ); // Take one Ammo
	}

	// end

	// if CLIENT then
	// GAP: icons, killicons and language are the engine layer's. The calls the Lua makes, with their arguments:

	/// <summary>The CLIENT block of the file: the calls it makes at load.</summary>
	public static void LoadClient()
	{
		// Inventory Icon
		// if(file.Exists("materials/VGUI/weapons/staff_inventory.vmt","GAME")) then
		//   SWEP.WepSelectIcon = surface.GetTextureID("VGUI/weapons/staff_inventory");
		if ( FileExists( "materials/VGUI/weapons/staff_inventory.vmt" ) ) WepSelectIcon = surface.GetTextureID( "VGUI/weapons/staff_inventory" );
		// Kill Icon
		if ( FileExists( "materials/VGUI/weapons/staff_killicon.vmt" ) )
		{
			killicon.Add( "weapon_staff", "VGUI/weapons/staff_killicon", GmodLib.Color( 255, 255, 255 ) );
			killicon.Add( "staff_pulse", "VGUI/weapons/staff_killicon", GmodLib.Color( 255, 255, 255 ) );
		}
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		language.Add( "CombineCannon_ammo", SGLanguage.GetMessage( "liquid_naquadah" ) );
		language.Add( "weapon_staff", SGLanguage.GetMessage( "weapon_staff" ) );
	}
	public static int WepSelectIcon;

	//################### Positions the viewmodel correctly @aVoN
	public static (Vec3, Ang) GetViewModelPosition( Vec3 p, Ang a )
	{
		var v = SourceMath.AngleVectors( a );
		p = p - 70 * v.Up - 13 * v.Forward + 2 * v.Right;
		a = SourceMath.RotateAroundAxis( a, v.Right, 5 );
		a = SourceMath.RotateAroundAxis( a, SourceMath.AngleVectors( a ).Up, 5 );
		return (p, a);
	}

	// end
}
