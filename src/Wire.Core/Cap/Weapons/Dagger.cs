#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/dagger.lua (Rafael De Jongh, Madman07): the Goa'uld dagger, a knife that stabs with FireBullets.
/// GAPS: SWEP.WepSelectIcon / surface.GetTextureID is the engine layer's.
/// </summary>
public class Dagger : Swep
{
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapon")) then return end

	public Dagger()
	{
		if ( SGLanguage.GetMessage != null )
		{
			PrintName = SGLanguage.GetMessage( "weapon_dagger" );
			Category = SGLanguage.GetMessage( "weapon_cat" );
		}
		else
		{
			PrintName = "Dagger";
		}
		Author = "Rafael De Jongh, Madman07";
		Contact = "";
		Instructions = "Left click to stab!";
		Purpose = "Kill Jaffa's symbionts.";

		Slot = 3;
		SlotPos = 3;
		DrawAmmo = false;
		DrawCrosshair = true;
		ViewModelFOV = 70;
		ViewModelFlip = false;

		ViewModel = "models/weapons/v_knife_d.mdl";
		WorldModel = "models/weapons/w_knife_d.mdl";

		Primary.Delay = 0.9;
		this["PrimaryRecoil"] = 0.0;
		this["PrimaryDamage"] = 35.0;
		this["PrimaryNumShots"] = 1.0;
		this["PrimaryCone"] = 0.0;
		Primary.ClipSize = -1;
		Primary.DefaultClip = -1;
		Primary.Automatic = true;
		Primary.Ammo = "none";

		Secondary.Delay = 0.9;
		this["SecondaryRecoil"] = 0.0;
		this["SecondaryDamage"] = 70.0;
		this["SecondaryNumShots"] = 1.0;
		this["SecondaryCone"] = 0.0;
		Secondary.ClipSize = -1;
		Secondary.DefaultClip = -1;
		Secondary.Automatic = true;
		Secondary.Ammo = "none";
	}

	/// <summary>The file level part: list.Set("CAP.Weapon", ...), the util.PrecacheSound calls and the kill icon, run once per world.</summary>
	public static void Load( GmodWorld w, Func<Swep> make )
	{
		w.Enter();
		var swep = make();
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );

		util.PrecacheSound( "dagger/knife_deploy1.wav" );
		util.PrecacheSound( "dagger/knife_hitwall1.wav" );
		util.PrecacheSound( "dagger/knife_hit1.wav" );
		util.PrecacheSound( "dagger/knife_hit2.wav" );
		util.PrecacheSound( "dagger/knife_hit3.wav" );
		util.PrecacheSound( "dagger/knife_hit4.wav" );
		util.PrecacheSound( "dagger/knife_slash1.wav" );

		// Lol, without this we can't use this weapon in mp on gmod13...
		// if SERVER then AddCSLuaFile(); end

		// if CLIENT then
		// Inventory Icon: SWEP.WepSelectIcon = surface.GetTextureID("VGUI/weapons/dagger_inventory") (GAP, see above)
		// Kill Icon
		if ( !SERVER && gmfile.Exists( "materials/weapons/knife_kill.vmt", "GAME" ) )
		{
			killicon.Add( "KRD", "/weapons/knife_kill", Color( 255, 255, 255 ) );
		}
	}

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "dagger", () => new Dagger() );
		Load( w, () => new Dagger() );
	}

	// SWEP.Hit (Entity.Hit is the shield's), SWEP.Slash, SWEP.FleshHit, SWEP.NextHit
	string Hit_ = "", Slash = "";
	string[] FleshHit = Array.Empty<string>();
	double NextHit;

	public override void Initialize()
	{
		SetWeaponHoldType( "knife" );

		Hit_ = Sound( "dagger/knife_hitwall1.wav" );
		Slash = Sound( "dagger/knife_slash1.wav" );
		FleshHit = new[]
		{
			Sound( "dagger/knife_hit1.wav" ),
			Sound( "dagger/knife_hit2.wav" ),
			Sound( "dagger/knife_hit3.wav" ),
			Sound( "dagger/knife_hit4.wav" ),
		};

		NextHit = 0;
	}

	public override bool? PrimaryAttack()
	{
		if ( CurTime() < NextHit ) return null;
		NextHit = CurTime() + 0.5;

		Owner!.SetAnimation( PLAYER_ATTACK1 );
		Weapon.SendWeaponAnim( ACT_VM_HITCENTER );

		var tr = Owner.GetEyeTrace();
		if ( tr.HitPos.Distance( Owner.GetShootPos() ) <= 75 )
		{
			if ( SERVER )
			{
				var ent = tr.Entity!;
				if ( ent.IsPlayer() || ent.IsNPC() || ent.GetClass() == "prop_ragdoll" )
				{
					Owner.EmitSound( FleshHit[(int)math.random( 1, 4 ) - 1] );
				}
				else
				{
					Owner.EmitSound( Hit_ );
				}
			}
			Hurt( 5 );
		}
		else if ( SERVER ) Weapon.EmitSound( Slash );
		return null;
	}

	public override bool? SecondaryAttack()
	{
		if ( CurTime() < NextHit ) return null;
		NextHit = CurTime() + 1;

		Owner!.SetAnimation( PLAYER_ATTACK1 );
		Weapon.SendWeaponAnim( ACT_VM_HITCENTER );

		var tr = Owner.GetEyeTrace();
		if ( tr.HitPos.Distance( Owner.GetShootPos() ) <= 75 )
		{
			if ( SERVER )
			{
				var ent = tr.Entity!;
				if ( ent.IsPlayer() || ent.IsNPC() || ent.GetClass() == "prop_ragdoll" )
				{
					Owner.EmitSound( FleshHit[(int)math.random( 1, 4 ) - 1] );
				}
				else
				{
					Owner.EmitSound( Hit_ );
				}
			}
			Hurt( 10 );
		}
		else if ( SERVER ) Weapon.EmitSound( Slash );
		return null;
	}

	public void Hurt( double damage )
	{
		// bullet = {} (a global in the Lua)
		var bullet = new GameBullet();
		bullet.Num = 1;
		bullet.Src = Owner!.GetShootPos();
		bullet.Dir = Owner.GetAimVector();
		bullet.Spread = Vector( 0.1, 0.1, 0 );
		bullet.Tracer = 0;
		bullet.Force = 10;
		bullet.Damage = damage;
		Owner.FireBullets( bullet );
	}

	public override bool Deploy()
	{
		Owner!.EmitSound( "dagger/knife_deploy1.wav" );
		return true;
	}

	public void Precache() { }
}
