#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/wraith_blaster.lua (Ronon Dex): the wraith blaster, left click shoots the energy_pulse, right click the energy_pulse_stun.
/// On the server the whole file is skipped when StarGate.CFG "cap_disabled_swep" / "weapon_blaster" is set (Register).
/// GAPS: SWEP.WepSelectIcon / surface.GetTextureID is the engine layer's; EnableMatrix("RenderMultiply") only keeps the scale (Entity.RenderMultiply).
/// </summary>
public class WraithBlaster : Swep
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapon")) then return end

	public WraithBlaster()
	{
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "weapon_cat" );
		PrintName = SGLanguage.GetMessage( "weapon_wraith_blaster" );
		// end
		Author = "Ronon Dex";
		Contact = "";
		Purpose = "Stun";
		Instructions = "Aim, Fire and Stun";
		Base = "weapon_base";
		Slot = 2;
		SlotPos = 3;
		DrawAmmo = true;
		DrawCrosshair = true;
		ViewModel = "models/pg_props/pg_weapons/pg_wraithblaster_viewmodel.mdl";
		WorldModel = "models/pg_props/pg_weapons/pg_test_weapon_w.mdl";

		// if CLIENT then SWEP.WepSelectIcon = surface.GetTextureID("VGUI/weapons/wraith_blaster.vmt") (GAP, see above)

		Primary.ClipSize = -1;
		Primary.DefaultClip = 100;
		Primary.Automatic = false;
		Primary.Ammo = "HelicopterGun";

		Secondary.ClipSize = -1;
		Secondary.DefaultClip = -1;
		Secondary.Automatic = false;
		Secondary.Ammo = "none";
	}

	/// <summary>The file level part: list.Set("CAP.Weapon", ...) and list.Add("NPCUsableWeapons", ...), run once per world.</summary>
	public static void Load( GmodWorld w, Func<Swep> make )
	{
		w.Enter();
		var swep = make();
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );
		list.Add( "NPCUsableWeapons", new NpcWeapon( "wraith_blaster", swep.PrintName ?? "" ) );
	}

	public static void Register( GmodWorld w )
	{
		w.Enter();
		// if SERVER then if (StarGate and StarGate.CFG and StarGate.CFG:Get("cap_disabled_swep","weapon_blaster",false)) then return end end
		if ( SERVER && Lua.Truthy( StarGateCfg.Get<object?>( "cap_disabled_swep", "weapon_blaster", false ) ) ) return;
		w.Register( "wraith_blaster", () => new WraithBlaster() );
		Load( w, () => new WraithBlaster() );
	}

	public static readonly string Sounds = Sound( "weapons/wraith_stunner.wav" );

	public override void Initialize()
	{
		if ( CLIENT )
		{
			var mat = new Wire.Gmod.Matrix();
			mat.Scale( Vector( 0.2, 0.2, 0.2 ) );
			EnableMatrix( "RenderMultiply", mat );
		}
		SetWeaponHoldType( "shotgun" );
	}

	// if CLIENT then

	public void Effects() //###### Energy Muzzle and Recoil Effect @RononDex,aVoN
	{
		if ( !IsValid( Owner ) || ( Owner!.IsPlayer() && Owner.GetAmmoCount( Primary.Ammo ) <= 0 ) ) return;
		//self.Weapon:SendWeaponAnim(ACT_VM_PRIMARYATTACK);
		// Muzzle
		var fx = new EffectData();
		fx.SetScale( 0 );
		fx.SetOrigin( GetPos() );
		fx.SetEntity( Owner );
		fx.SetAngles( new Ang( 255, 50, 50 ) );
		fx.SetRadius( 64 );
		util.Effect( "energy_muzzle_asuran", fx, true );
		// Shot
	}

	// end

	public override bool? PrimaryAttack() //###### Shoot @Ronondex, aVoN
	{
		if ( Weapon.GetNextPrimaryFire() > CurTime() ) return null;
		if ( !IsValid( Owner ) || ( Owner!.IsPlayer() && Owner.GetAmmoCount( Primary.Ammo ) <= 0 ) ) return null;

		if ( CLIENT ) Effects();

		if ( SERVER )
		{
			Weapon.SetNextPrimaryFire( CurTime() + 0.4 );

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
			e.PrepareBullet( aimvector, multiply, 8000, 1 );
			e.SetPos( shootpos );
			e.SetOwner( p );
			e.Owner = p;
			e.Spawn();
			e.Activate();
			e.SetColor( Color( 119, 176, 255, 215 ) );
			e.EmitSound( Sounds, math.random( 90, 110 ), math.random( 90, 110 ) );
			if ( Owner!.IsPlayer() ) TakePrimaryAmmo( 1 ); // Take one Ammo
		}
		return null;
	}

	public override bool? SecondaryAttack() //###### Shoot @Ronondex, aVoN
	{
		if ( !IsValid( Owner ) || ( Owner!.IsPlayer() && Owner.GetAmmoCount( Primary.Ammo ) <= 0 ) ) return null;

		if ( CLIENT ) Effects();

		if ( SERVER )
		{
			Weapon.SetNextSecondaryFire( CurTime() + 0.5 );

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
			var e = (EnergyPulseStun)ents.Create( "energy_pulse_stun" );
			e.PrepareBullet( aimvector, multiply, 8000, 1 );
			e.SetPos( shootpos );
			e.SetOwner( p );
			e.Owner = p;
			e.Spawn();
			e.Activate();
			e.SetColor( Color( 119, 176, 255, 215 ) );
			e.EmitSound( Sounds, math.random( 90, 110 ), math.random( 90, 110 ) );
			if ( Owner!.IsPlayer() ) TakePrimaryAmmo( 1 ); // Take one Ammo
		}
		return null;
	}
}
