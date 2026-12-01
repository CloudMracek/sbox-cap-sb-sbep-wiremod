#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/personal_shield.lua (Personal Shield, DrFattyJr): shield yourself with primary, drop it with secondary. One class for the SWEP and the
/// file level code (the CLIENT HUD hook, the SERVER damage hook, the strength timer and the pShield_Engage / pShield_Disengage console commands).
/// GAP: the pShield / pShield_Hit effects are the engine layer's (util.Effect raises them).
/// </summary>
public class PersonalShield : Swep
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public PersonalShield()
	{
		// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapon")) then return end  (GAP: see Load)
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_misc_shield" );
		Category = SGLanguage.GetMessage( "weapon_misc_cat" );
		// end
		Author = "DrFattyJr";
		Purpose = "Shield yourself";
		Instructions = "Press primary attack to shield yourself and secondary to unshield!";
		Base = "weapon_base";
		Slot = 3;
		SlotPos = 5;
		DrawAmmo = false;
		DrawCrosshair = true;
		ViewModel = "models/weapons/c_arms_animations.mdl";
		WorldModel = "models/roltzy/w_sodan.mdl";
		AnimPrefix = "melee";
		HoldType = "normal";

		Primary.ClipSize = -1;
		Primary.DefaultClip = -1;
		Primary.Automatic = false;
		Primary.Ammo = "none";

		Secondary.ClipSize = -1;
		Secondary.DefaultClip = -1;
		Secondary.Automatic = false;
		Secondary.Ammo = "none";
	}

	public string AnimPrefix = "";

	// list.Set("CAP.Weapon", SWEP.PrintName or "", SWEP);  (Load)

	// if CLIENT then
	// -- Inventory Icon: if(file.Exists("materials/VGUI/weapons/personal_shield.vmt","GAME")) then SWEP.WepSelectIcon = ... (GAP: the engine layer's)

	static void PersonalShieldDrawHUD()
	{
		var ply = LocalPlayer();
		if ( !(ply.IsValid() && ply.GetNetworkedBool( "Has.A.pShield", false )) ) return;

		var strength = Math.Clamp( ply.GetNWFloat( "pShieldStrength", 12 ), 12, 100 );
		double a = 150;

		if ( strength < 20 )
		{
			a = 112.5 + Math.Sin( CurTime() * 6 ) * 112.5;
		}

		draw.RoundedBox( 8, ScrW() / 8, ScrH() / 2 - 160, 20, 160, Color( 255, 0, 0, a ) );
		draw.RoundedBox( 8, ScrW() / 8, ScrH() / 2 - 1.6 * strength, 20, 1.6 * strength, Color( 255, 255, 255, a * 1.7 ) );
	}
	// end

	// if SERVER then

	// AddCSLuaFile()

	static readonly string SoundEngage = Sound( "shields/personal_activate.wav" );
	static readonly string SoundDisengage = Sound( "shields/personal_deactivate.wav" );
	static readonly string SoundHit = Sound( "shields/personal_impact.wav" );

	public override void Initialize()
	{
		SetWeaponHoldType( HoldType );
		//self.Owner:SetNetworkedFloat("pShieldStrength", 0)
	}

	static void EngageEffect( Entity ply )
	{
		ply.EmitSound( SoundEngage, 90, math.random( 97, 103 ) );

		var fx = new EffectData();
		fx.SetEntity( ply );
		fx.SetScale( 1 );
		util.Effect( "pShield", fx, true, true );
	}

	static void DisengageEffect( Entity ply )
	{
		ply.EmitSound( SoundDisengage, 90, math.random( 97, 103 ) );
		var fx = new EffectData();
		fx.SetEntity( ply );
		fx.SetScale( 0 );
		util.Effect( "pShield", fx, true, true );
	}

	static void HitEffect( Vec3 pos, Entity ply )
	{
		sound.Play( SoundHit, pos, math.random( 70, 100 ), math.random( 90, 110 ) );

		if ( CurTime() - (ply["_DidLastEffect"] is { } last ? Convert.ToDouble( last ) : 0) > 0.5 )
		{
			ply["_DidLastEffect"] = CurTime();
			var fx = new EffectData();
			fx.SetEntity( ply );
			fx.SetOrigin( pos );
			util.Effect( "pShield_Hit", fx, true, true );
		}
	}

	public override bool? PrimaryAttack()
	{
		if ( !(Owner!["pShielded"] is true) )
		{
			Owner["pShielded"] = true;
			EngageEffect( Owner );
			Weapon.SetNextSecondaryFire( CurTime() + 0.8 );
		}
		return true;
	}

	public override bool? SecondaryAttack()
	{
		if ( Owner!["pShielded"] is true )
		{
			Owner["pShielded"] = false;
			DisengageEffect( Owner );
			Weapon.SetNextPrimaryFire( CurTime() + 0.8 );
		}
		return true;
	}

	static void StopDamage( Entity? ent, Wire.Gmod.DamageInfo dmginfo )
	{
		if ( ent != null && ent.IsValid() && ent.IsPlayer() && ent["pShielded"] is true && ent.HasWeapon( "personal_shield" ) )
		{
			var infl = dmginfo.GetInflictor();
			var att = dmginfo.GetAttacker();
			var amount = dmginfo.GetDamage();
			var strength = ent.GetNetworkedFloat( "pShieldStrength", 0 );
			if ( strength > 0 )
			{
				var dmg = dmginfo.GetDamage();
				strength = strength - dmg / 10;

				if ( strength > 0 )
				{
					dmginfo.SetDamage( 0 );
				}
				else
				{
					dmginfo.SetDamage( strength );
				}

				HitEffect( dmginfo.GetDamagePosition(), ent );

				strength = Math.Clamp( strength, 0, 100 );

				if ( strength == 0 )
				{
					ent["pShielded"] = false;
					DisengageEffect( ent );
				}

				ent.SetNWFloat( "pShieldStrength", strength );
			}
		}
	}

	static void Think()
	{
		foreach ( var v in player.GetAll() )
		{
			var valid = v.IsValid();
			var hw = v.HasWeapon( "personal_shield" );
			var nhw = v.GetNWBool( "Has.A.pShield", false );

			if ( valid )
			{
				if ( hw )
				{
					if ( !nhw )
					{
						v.SetNWBool( "Has.A.pShield", true );
					}

					var strength = v.GetNWFloat( "pShieldStrength", 0 );

					if ( v["pShielded"] is true )
					{
						if ( strength < 100 )
						{
							strength = Math.Clamp( strength - 0.2, 0, 100 );
						}

						if ( strength == 0 )
						{
							v["pShielded"] = false;
							DisengageEffect( v );
						}
					}
					else
					{
						if ( strength < 100 )
						{
							strength = Math.Clamp( strength + 0.5, 0, 100 );
						}
					}

					v.SetNWFloat( "pShieldStrength", strength );
				}
				else if ( nhw )
				{
					v.SetNWFloat( "PShieldStrength", 0 );
					v.SetNWBool( "Has.A.pShield", false );
				}
			}
		}
	}

	static void ConCommandShieldEngage( Entity ply )
	{
		var weapon = ply.GetWeapon( "personal_shield" );
		if ( weapon != null ) ((Swep)weapon).PrimaryAttack();
	}

	static void ConCommandShieldDisengage( Entity ply )
	{
		var weapon = ply.GetWeapon( "personal_shield" );
		if ( weapon != null ) ((Swep)weapon).SecondaryAttack();
	}

	// end

	/// <summary>The file level part: list.Set, the HUD hook, the damage hook, the strength timer and the console commands, run once per world.</summary>
	public static void Load( GmodWorld w, Func<Swep> make )
	{
		w.Enter();
		var swep = make();
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );

		hook.Add( "HUDPaint", "PersonalShieldDrawHUD", a => { PersonalShieldDrawHUD(); return null; } );

		hook.Add( "EntityTakeDamage", "Staraget.PersonalShield.StopDamage", a =>
		{
			StopDamage( a[0] as Entity, (Wire.Gmod.DamageInfo)a[4]! );
			return null;
		} );

		timer.Create( "StarGate.PersonalShield.Think", 0.1, 0, Think );

		concommand.Add( "pShield_Engage", ( ply, cmd, args ) => ConCommandShieldEngage( ply ) );
		concommand.Add( "pShield_Disengage", ( ply, cmd, args ) => ConCommandShieldDisengage( ply ) );
	}
}
