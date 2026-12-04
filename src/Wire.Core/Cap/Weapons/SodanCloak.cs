#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/sodan_cloak.lua (Catdaemon, aVoN): the Sodan cloaking device. Primary cloaks the owner, secondary uncloaks.
/// GAPS: SWEP.WepSelectIcon / surface.GetTextureID, the screen space effects and HUDDrawTargetID are client calls recorded by the shim (DrawColorModify, DrawMotionBlur,
/// render.DrawScreenQuad); the PlayerFootstep and HUDDrawTargetID hooks are registered as in the Lua, the engine layer fires them.
/// </summary>
public class SodanCloak : Swep
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end

	public SodanCloak()
	{
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_misc_sodan" );
		Category = SGLanguage.GetMessage( "weapon_misc_cat" );
		// end
		Author = "Catdaemon"; // And a slight modification by me (aVoN) - But it's still his code so I haven't added myself to it. Lua comment is sufficient :)
		Purpose = "Cloak yourself";
		Instructions = "Press primaryattack to cloak yourself and secondary to uncloak!";
		Base = "weapon_base";
		Slot = 3;
		SlotPos = 4;
		DrawAmmo = false;
		DrawCrosshair = true;
		ViewModel = "models/weapons/c_arms_animations.mdl";
		WorldModel = "models/roltzy/w_sodan.mdl";
		this["AnimPrefix"] = "melee";
		HoldType = "normal";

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

	// spawnables.
	// list.Set("CAP.Weapon", SWEP.PrintName or "", SWEP);

	// function SWEP:Initialize() self.Weapon:SetWeaponHoldType(self.HoldType) end   (replaced by the one of the SERVER block below, which does the same)

	// if SERVER then
	// AddCSLuaFile();

	public static class SoundsT
	{
		public static readonly string Engage = Sound( "tech/sodan_cloak_on.mp3" );
		public static readonly string Disengage = Sound( "tech/sodan_cloak_off.mp3" );
	}

	//################### Set Holdtype @aVoN
	public override void Initialize()
	{
		SetWeaponHoldType( HoldType );
	}

	//################### Primary Attack @Catdaemon
	public override bool? PrimaryAttack()
	{
		if ( !Owner!.GetNetworkedBool( "pCloaked", false ) )
		{
			Owner.SetNetworkedBool( "pCloaked", true );
			Owner.SetNoTarget( true );
			Owner.EmitSound( SoundsT.Engage, 90, math.random( 97, 103 ) );
			DoCloakEffect();
			Weapon.SetNextSecondaryFire( CurTime() + 0.8 );
		}
		return true;
	}

	//################### Secondary Attack @Catdaemon
	public override bool? SecondaryAttack()
	{
		if ( Owner!.GetNWBool( "pCloaked", false ) )
		{
			Owner.SetNWBool( "pCloaked", false );
			Owner.SetNoTarget( false );
			Owner.EmitSound( SoundsT.Disengage, 90, math.random( 97, 103 ) );
			DoCloakEffect();
			Weapon.SetNextPrimaryFire( CurTime() + 0.8 );
		}
		return true;
	}

	//################### Does the cloaking effect @aVoN
	public void DoCloakEffect()
	{
		var fx = new EffectData();
		fx.SetOrigin( Owner!.GetShootPos() + Owner.GetAimVector() * 10 );
		fx.SetEntity( Owner );
		util.Effect( "sodan_cloak", fx, true, true );
	}

	/// <summary>The file level part: the damage timer, the death hooks and the client hooks, run once per world; list.Set("CAP.Weapon", ...).</summary>
	public static void Load( GmodWorld w, Func<Swep> make )
	{
		w.Enter();
		var swep = make();
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );

		//################### Removes a bit health "due to the radiation" the cloak emits to get away phaseshifted insects,worms etc (which are the EVIL himself) @aVoN
		// No seriously, I added this so a person can't be cloaked infinite - http://mantis.39051.vs.webtropia.com/view.php?id=148
		timer.Create( "StarGate.SodanCloaking.DamagePlayerOverTime", 1, 0,
			() =>
			{
				foreach ( var v in player.GetAll() )
				{
					if ( IsValid( v ) && v.GetNWBool( "pCloaked", false ) )
					{
						if ( !( v["__Sodan"] is Dictionary<string, double> ) ) v["__Sodan"] = new Dictionary<string, double>();
						var t = (Dictionary<string, double>)v["__Sodan"]!; // Shorter code
						if ( !t.ContainsKey( "RandomHealthLossDelay" ) ) t["RandomHealthLossDelay"] = math.random( 7, 20 );
						if ( !t.ContainsKey( "Activated" ) ) t["Activated"] = CurTime();
						if ( t["Activated"] + t["RandomHealthLossDelay"] <= CurTime() )
						{
							v.TakeDamage( math.random( 1, 5 ), v, v );
							var hp = v.Health();
							if ( hp > 0 && hp < 20 )
							{
								v.SendLua( "surface.PlaySound('hl1/fvox/radiation_detected.wav')" );
							}
							// For the next turn
							t["Activated"] = CurTime();
							t["RandomHealthLossDelay"] = math.random( 7, 20 );
						}
					}
				}
			}
		);

		//################### PlayerDeath @aVoN
		hook.Add( "PlayerDeath", "StarGate.SodanCloaking.PlayerDeath", a => { PlayerDeath( (Entity?)a[0] ); return null; } );
		hook.Add( "PlayerSilentDeath", "StarGate.SodanCloaking.PlayerDeath", a => { PlayerDeath( (Entity?)a[0] ); return null; } );

		// if CLIENT then
		// Inventory Icon @aVoN
		// if(file.Exists("materials/VGUI/weapons/cloak_inventory.vmt","GAME")) then SWEP.WepSelectIcon = surface.GetTextureID("VGUI/weapons/cloak_inventory"); end   (GAP: the select icon is the engine layer's)

		//################### Think @Catdaemon
		// code moved to arthur_mantle (the hook.Add("Think","StarGate.SodanCloaking.Think", ...) is commented out in the Lua)

		//################### Color override @Catdaemon
		var BlurEdges = Material( "bluredges" );
		hook.Add( "RenderScreenspaceEffects", "StarGate.SodanCloaking.RenderScreenspaceEffects",
			_ =>
			{
				if ( LocalPlayer().GetNWBool( "pCloaked", false ) )
				{
					// Color Modify - The "Bluish" overlay
					DrawColorModify(
						new Dictionary<string, double>
						{
							["$pp_colour_addr"] = 0,
							["$pp_colour_addg"] = 0.56,
							["$pp_colour_addb"] = 0.96,
							["$pp_colour_brightness"] = -0.6,
							["$pp_colour_contrast"] = 0.93,
							["$pp_colour_colour"] = 0.19,
							["$pp_colour_mulr"] = 0,
							["$pp_colour_mulg"] = 0,
							["$pp_colour_mulb"] = 0,
						}
					);
					// Makes view blurry
					DrawMotionBlur( 0.2, 0.7, 0 );
					// Draw blurred edges @aVoN
					render.SetMaterial( BlurEdges );
					render.UpdateScreenEffectTexture();
					render.DrawScreenQuad();
				}
				return null;
			}
		);

		//################### Footsteps sound? (Hopefully comes along the next update) @aVoN
		hook.Add( "PlayerFootstep", "StarGate.SodanCloaking.PlayerFootStep",
			a =>
			{
				var p = (Entity?)a[0];
				if ( IsValid( p ) && p!.IsPlayer() )
				{
					if ( p.GetNWBool( "pCloaked", false ) && !LocalPlayer().GetNWBool( "pCloaked", false ) )
					{
						return true;
					}
				}
				return null;
			}
		);

		// the commented out util.TraceLine override ("HACKY HACKY HACKY") is not part of the file

		// Stops making players "recognizeable" if they are cloaked (E.g. by looking at them - Before you e.g. saw "Catdaemon - Health 100" if you lookaed at a cloaked player. Now, you dont see anything if he is cloaked
		hook.Add( "HUDDrawTargetID", "StarGate.SodanCloak",
			_ =>
			{
				var tr = util.GetPlayerTrace( LocalPlayer() );
				var trace = util.TraceLine( tr );
				if ( !trace.Hit ) return null;
				if ( !trace.HitNonWorld ) return null;

				if ( trace.Entity!.IsPlayer() )
				{
					if ( !LocalPlayer().GetNetworkedBool( "pCloaked", false ) && trace.Entity.GetNWBool( "pCloaked", false ) ) return false;
				}
				return null;
			}
		);
	}

	static void PlayerDeath( Entity? p )
	{
		if ( IsValid( p ) )
		{
			p!.SetNWBool( "pCloaked", false );
			timer.Simple( 0.1, () =>
			{
				if ( IsValid( p ) )
				{
					p!.SetNWBool( "pCloaked", (bool?)null );
				}
			} );
			p!.SetNoTarget( false );
		}
	}

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "sodan_cloak", () => new SodanCloak() );
		Load( w, () => new SodanCloak() );
	}
}
