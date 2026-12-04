#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/weapon_dexgun.lua (aVoN): Ronon Dex's gun, shoots the energy_pulse (or the energy_pulse_stun in stun mode).
/// GAPS: SWEP.WepSelectIcon / surface.GetTextureID is the engine layer's; language.Add is not modelled (HelicopterGun_ammo, weapon_dexgun).
/// </summary>
public class WeaponDexgun : Swep
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapon")) then return end

	public WeaponDexgun()
	{
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_ronongun" );
		Category = SGLanguage.GetMessage( "weapon_cat" );
		// end
		Author = "aVoN";
		Contact = "http://forums.facepunchstudios.com/aVoN";
		Purpose = "Kill";
		Instructions = "Aim,fire,then ask questions";
		Base = "weapon_base";
		Slot = 1;
		SlotPos = 3;
		DrawAmmo = true;
		DrawCrosshair = true;
		ViewModel = "models/weapons/v_dexgun.mdl";
		WorldModel = "models/w_dexgun.mdl";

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

	/// <summary>The file level part: list.Set("CAP.Weapon", ...), list.Add("NPCUsableWeapons", ...) and the kill icon of the CLIENT block, run once per world.</summary>
	public static void Load( GmodWorld w, Func<Swep> make )
	{
		w.Enter();
		var swep = make();
		// spawnables.
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );
		// Add weapon for NPCs
		list.Add( "NPCUsableWeapons", new NpcWeapon( "weapon_dexgun", swep.PrintName ?? "" ) );

		// if CLIENT then
		// Inventory Icon: SWEP.WepSelectIcon = surface.GetTextureID("VGUI/weapons/dexgun_inventory") (GAP, see above)
		// Kill Icon
		if ( !SERVER && gmfile.Exists( "materials/VGUI/weapons/dexgun_killicon.vmt", "GAME" ) )
		{
			killicon.Add( "weapon_dexgun", "VGUI/weapons/dexgun_killicon", Color( 255, 255, 255 ) );
		}
		// language.Add("HelicopterGun_ammo", SGLanguage.GetMessage("energy_cell")); language.Add("weapon_dexgun", SGLanguage.GetMessage("weapon_ronongun")) (GAP: language.Add)
	}

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "weapon_dexgun", () => new WeaponDexgun() );
		Load( w, () => new WeaponDexgun() );
	}

	// if SERVER then
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapon")) then return end
	// AddCSLuaFile();

	public static class SoundsT
	{
		public static readonly string[] Shot = { Sound( "pulse_weapon/dexgun1.mp3" ), Sound( "pulse_weapon/dexgun2.mp3" ) };
		public static readonly string Deploy = Sound( "pulse_weapon/dexgun_engage.mp3" );
	}

	public double NextUse;
	public bool Stun;

	//################### Init the SWEP @aVoN
	public override void Initialize()
	{
		if ( CLIENT )
		{
			NextUse = CurTime();
			return;
		}
		// Sets how fast and how much shots an NPC shall do
		SetNPCFireRate( 0.6 );
		SetNPCMinBurst( 0 );
		SetNPCMaxBurst( 0 );
		SetWeaponHoldType( "pistol" );
		NextUse = CurTime();
	}

	//################### Deploy @aVoN
	public override bool Deploy()
	{
		if ( IsValid( Weapon ) )
		{
			Weapon.SendWeaponAnim( ACT_VM_DRAW ); // Animation
		}
		if ( SERVER && IsValid( this ) && IsValid( Owner ) ) Owner!.EmitSound( SoundsT.Deploy, 90 );
		return false; // the Lua function returns nothing
	}

	//################### Shoot @aVoN
	public override bool? PrimaryAttack()
	{
		if ( Weapon.GetNextPrimaryFire() > CurTime() ) return null;
		if ( !IsValid( Owner ) || ( Owner!.IsPlayer() && Owner.GetAmmoCount( Primary.Ammo ) <= 0 ) ) return null;
		Weapon.SendWeaponAnim( ACT_VM_PRIMARYATTACK );
		// Muzzle
		var fx = new EffectData();
		fx.SetScale( 0 );
		fx.SetOrigin( Owner.GetShootPos() );
		fx.SetEntity( Owner );
		fx.SetAngles( new Ang( 255, 50, 50 ) );
		fx.SetRadius( 64 );
		util.Effect( "energy_muzzle", fx, true );
		// Shot
		if ( SERVER ) SVPrimaryAttack();
		Weapon.SetNextPrimaryFire( CurTime() + 0.2 );
		return true;
	}

	//################### Initialize the shot @aVoN
	public void SVPrimaryAttack()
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
		// Add some randomness to the velocity
		if ( !Stun )
		{
			var e = (EnergyPulse)ents.Create( "energy_pulse" );
			e.PrepareBullet( aimvector, multiply, 8000, 1 );
			e.SetPos( shootpos );
			e.SetOwner( p );
			e.Owner = p;
			e.Spawn();
			e.Activate();
			e.SetColor( Color( 255, 50, 50, 255 ) );
			p.EmitSound( SoundsT.Shot[(int)math.random( 1, SoundsT.Shot.Length ) - 1], 90, math.random( 97, 103 ) );
			if ( Owner!.IsPlayer() ) TakePrimaryAmmo( 1 ); // Take one Ammo
		}
		else
		{
			var e = (EnergyPulseStun)ents.Create( "energy_pulse_stun" );
			e.PrepareBullet( aimvector, multiply, 8000, 1 );
			e.SetPos( shootpos );
			e.SetOwner( p );
			e.Owner = p;
			e.Spawn();
			e.Activate();
			e.SetColor( Color( 255, 50, 50, 255 ) );
			p.EmitSound( SoundsT.Shot[(int)math.random( 1, SoundsT.Shot.Length ) - 1], 90, math.random( 97, 103 ) );
			if ( Owner!.IsPlayer() ) TakePrimaryAmmo( 1 ); // Take one Ammo
		}
	}

	public override bool? SecondaryAttack()
	{
		if ( CLIENT ) return null; // function SWEP:SecondaryAttack() end
		var p = Owner;
		if ( !IsValid( p ) ) return null;
		if ( NextUse < CurTime() )
		{
			if ( !Stun )
			{
				Stun = true;
				p!.EmitSound( SoundsT.Deploy, 100, 115 );
				SetNetworkedInt( "Mode", 1 );
			}
			else
			{
				Stun = false;
				p!.EmitSound( SoundsT.Deploy, 100, 105 );
				SetNWInt( "Mode", 2 );
			}
			NextUse = CurTime() + 1;
		}
		return null;
	}

	// if CLIENT then
	public override void DrawHUD()
	{
		var mode = "Kill";
		var @int = GetNetworkedInt( "Mode" );
		if ( @int == 1 )
		{
			mode = "Stun";
		}
		else if ( @int == 2 )
		{
			mode = "Kill";
		}
		draw.WordBox( 8, ScrW() - 188, ScrH() - 120, "Mode: " + mode, "Default", Color( 0, 0, 0, 80 ), Color( 255, 220, 0, 220 ) );
	}
}
