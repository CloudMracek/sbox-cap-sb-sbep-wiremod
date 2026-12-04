#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/atanik_armband.lua (Llapp): the Atanik armband, a melee weapon that makes the owner stronger and faster (the hook of the Atanik tool sets CAP_Atanik).
/// GAPS: SWEP.WepSelectIcon / surface.GetTextureID and SWEP:GetViewModelPosition are the engine layer's.
/// </summary>
public class AtanikArmband : Swep
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public AtanikArmband()
	{
		if ( SERVER )
		{
			// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapon")) then return end
			// AddCSLuaFile();
		}

		if ( SGLanguage.GetMessage != null )
		{
			PrintName = SGLanguage.GetMessage( "weapon_misc_atanik" );
			Category = SGLanguage.GetMessage( "weapon_misc_cat" );
		}
		else
		{
			PrintName = "Atanik Armband";
			Category = "Carter Addon Pack";
		}
		Author = "Llapp";
		Contact = "llapp612@googlemail.com";
		Purpose = "Atanik Armband";
		Instructions = "Makes you stronger and faster.";
		Base = "weapon_base";
		Slot = 1;
		SlotPos = 5;
		DrawAmmo = false;
		DrawCrosshair = true;
		ViewModel = "models/Weapons/V_hands.mdl";
		WorldModel = "models/weapons/w_bugbait.mdl";
		ViewModelFOV = 90;
		this["AnimPrefix"] = "melee";

		Primary.Delay = 0.9;
		this["PrimaryRecoil"] = 0.0;
		this["PrimaryDamage"] = 15.0;
		this["PrimaryNumShots"] = 1.0;
		this["PrimaryCone"] = 0.0;
		Primary.ClipSize = -1;
		Primary.DefaultClip = -1;
		Primary.Automatic = true;
		Primary.Ammo = "none";

		Secondary.Delay = 0.9;
		this["SecondaryRecoil"] = 0.0;
		this["SecondaryDamage"] = 0.0;
		this["SecondaryNumShots"] = 1.0;
		this["SecondaryCone"] = 0.0;
		Secondary.ClipSize = -1;
		Secondary.DefaultClip = -1;
		Secondary.Automatic = true;
		Secondary.Ammo = "none";
	}

	/// <summary>The file level part: list.Set("CAP.Weapon", ...), run once per world.</summary>
	public static void Load( GmodWorld w, Func<Swep> make )
	{
		w.Enter();
		var swep = make();
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );
	}

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "atanik_armband", () => new AtanikArmband() );
		Load( w, () => new AtanikArmband() );
	}

	/// <summary>SWEP.Hit: the sound of a hit (it replaces nothing of the Entity: the member is Hit_ here, Entity.Hit is the shield's).</summary>
	public string Hit_ = "";
	public double NextHit;
	public Entity? OldOwner;

	public override void Initialize()
	{
		SetWeaponHoldType( "fist" );
		Hit_ = Sound( "player/pl_fallpain1.wav" );
		NextHit = 0;
		if ( !IsValid( OldOwner ) ) OldOwner = Owner;
	}

	public override bool? PrimaryAttack()
	{
		if ( CurTime() < NextHit ) return null;
		NextHit = CurTime() + 0.4;
		Owner!.SetAnimation( PLAYER_ATTACK1 );
		Weapon.SendWeaponAnim( ACT_VM_HITCENTER );
		var tr = Owner.GetEyeTrace();
		if ( tr.HitPos.Distance( Owner.GetShootPos() ) <= 75 )
		{
			var ent = tr.Entity;
			// thats prevent double playing sound in mp
			if ( SERVER )
			{
				Owner.EmitSound( Hit_ );
			}
			Hurt( 55 ); // And why this not working on dedicated server?!
		}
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
			var ent = tr.Entity;
			// thats prevent double playing sound in mp
			if ( SERVER )
			{
				Owner.EmitSound( Hit_ );
			}
			Hurt( 200 ); // And why this not working on dedicated server?!
		}
		return null;
	}

	public void Hurt( double damage )
	{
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

	//################### Tell a player how to use this @aVoN
	public override void DrawHUD()
	{
		draw.WordBox( 8, ScrW() - 315, ScrH() - 50, "Melee mode: You are stronger and faster.", "Default", Color( 0, 0, 0, 80 ), Color( 255, 220, 0, 220 ) );
	}

	// if SERVER then
	public override void OnDrop()
	{
		SetNWBool( "WorldNoDraw", false );
		if ( IsValid( OldOwner ) && Lua.Truthy( OldOwner!["CAP_Atanik"] ) )
		{
			OldOwner.SetRunSpeed( 500 );
			OldOwner.SetJumpPower( 200 );
			OldOwner.SetArmor( 0 );
			OldOwner["CAP_Atanik"] = null;
			OldOwner = null;
		}
	}

	public override void Equip( Entity newOwner )
	{
		SetNWBool( "WorldNoDraw", true );
	}

	public override void OwnerChanged()
	{
		OldOwner = Owner;
	}

	// if CLIENT then
	public void DrawWorldModel()
	{
		if ( !GetNWBool( "WorldNoDraw" ) )
		{
			DrawModel();
		}
	}

	public (Vec3, Ang) GetViewModelPosition( Vec3 p, Ang a )
	{
		p = p - a.Up() - 10 * a.Forward() + 1 * a.Right();
		return (p, a);
	}
}
