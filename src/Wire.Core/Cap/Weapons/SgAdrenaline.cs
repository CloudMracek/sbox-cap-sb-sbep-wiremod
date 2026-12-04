#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/sg_adrenaline.lua (Gmod4phun, Progsys, AlexALX): the adrenaline shot. Left click injects it (health 120, 165, 200, then death) and the weapon is stripped.
/// The "SWEP Construction Kit base code" of the Lua is in <see cref="SwepConstructionKit"/>.
/// GAPS: SWEP.WepSelectIcon / surface.GetTextureID is the engine layer's; SWEP.DrawWorldModel = true is replaced by the kit's DrawWorldModel function in the Lua too;
/// the post process draws (DrawMotionBlur, DrawColorModify) are only logged.
/// </summary>
public class SgAdrenaline : SwepConstructionKit
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapon")) then return end

	public SgAdrenaline()
	{
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_misc_adrenaline" );
		Category = SGLanguage.GetMessage( "weapon_misc_cat" );
		// end

		// if (SERVER) then AddCSLuaFile() end

		// if CLIENT then SWEP.WepSelectIcon = surface.GetTextureID("VGUI/weapons/sg_adrenaline.vmt") (GAP, see above)

		Author = "Gmod4phun, Progsys, AlexALX";
		Purpose = "Heal yourself during a battle.";
		Instructions = "Left click to heal yourself.";

		AdminSpawnable = false;
		Spawnable = false;

		ViewModelFOV = 64;
		ViewModel = "models/pg_props/pg_weapons/pg_shot_v.mdl";
		WorldModel = "models/pg_props/pg_stargate/pg_shot.mdl";

		AutoSwitchTo = false;
		AutoSwitchFrom = true;

		Slot = 1;
		SlotPos = 1;

		HoldType = "normal";

		FiresUnderwater = true;

		Weight = 5;

		DrawCrosshair = false;

		DrawAmmo = true;

		ReloadSound = "";

		Base = "weapon_base"; // SWEP.base

		Primary.Damage = 0;
		Primary.ClipSize = -1;
		Primary.Ammo = "";
		Primary.DefaultClip = -1;
		Primary.NumberofShots = 1;
		Primary.Automatic = false;
		Primary.Delay = 3;
		Primary.Cone = 0;

		Secondary.NumberofShots = 0;
		Secondary.Force = 0;
		Secondary.Spread = 0;
		Secondary.Sound = "";
		Secondary.DefaultClip = -1;
		Secondary.Automatic = false;
		Secondary.Ammo = "";
		Secondary.Recoil = 0;
		Secondary.Delay = 2;
		Secondary.TakeAmmo = 0;
		Secondary.ClipSize = -1;
		Secondary.Damage = 0;
		// SWEP.DrawWorldModel = true (see GAPS)

		WElements = new()
		{
			["World_weapon_model"] = new SwepElement
			{
				type = "Model", model = "models/pg_props/pg_stargate/pg_shot.mdl", bone = "ValveBiped.Bip01_R_Hand", rel = "", pos = Vector( 3.2, 1.6, 0 ),
				angle = new Ang( 180, 0, 0 ), size = Vector( 0.8, 0.8, 0.8 ), color = GmodLib.Color( 255, 255, 255, 255 ), surpresslightning = false,
				material = "", skin = 0, bodygroup = new(),
			},
		};
	}

	/// <summary>The file level part: list.Set("CAP.Weapon", ...) and the hooks / net messages of the SERVER and CLIENT blocks, run once per world.</summary>
	public static void Load( GmodWorld w, Func<Swep> make )
	{
		w.Enter();
		var swep = make();
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );

		// if (SERVER) then
		util.AddNetworkString( "SGAdrenaline.Reset" );

		// don't know why, but if set this on clien it wont send to server, so this is workaround.
		net.Receive( "SGAdrenaline.Reset", ( len, ply ) =>
		{
			if ( IsValid( ply ) )
			{
				ply!.SetNetworkedBool( "SGAdrenaline_Heal", false );
			}
		} );

		hook.Add( "PlayerDeath", "StarGate.Adrenaline", playerDies );
		hook.Add( "PlayerSilentDeath", "StarGate.Adrenaline", playerDies );
		// end

		// if (CLIENT) then
		hook.Add( "RenderScreenspaceEffects", "SGAdrenaline.BlindPlayer", _ => { BlindPlayer(); return null; } );
		// end
	}

	static object? playerDies( object?[] a ) // function( victim, weapon, killer )
	{
		var victim = (Entity)a[0]!;
		if ( victim.GetNetworkedBool( "SGAdrenaline_Heal", false ) )
		{
			victim.SetNetworkedBool( "SGAdrenaline_Heal", false );
		}
		return null;
	}

	static void BlindPlayer()
	{
		if ( !IsValid( LocalPlayer() ) ) return;
		var health = LocalPlayer().Health();
		var used = LocalPlayer().GetNWBool( "SGAdrenaline_Heal", false );
		if ( health > 150 && used )
		{
			if ( health > 200 ) health = 200;
			DrawMotionBlur( 0.2, ( -150 + health ) / 50, 0.05 );

			var tab = new Dictionary<string, double>();
			tab["$pp_colour_addr"] = 0;
			tab["$pp_colour_addg"] = 0;
			tab["$pp_colour_addb"] = 0;
			tab["$pp_colour_brightness"] = ( -150 + health ) / 150;
			tab["$pp_colour_contrast"] = ( -150 + health ) / 150 + 1;
			tab["$pp_colour_colour"] = 1;
			tab["$pp_colour_mulr"] = 1;
			tab["$pp_colour_mulg"] = 1;
			tab["$pp_colour_mulb"] = 1;

			DrawColorModify( tab );
		}
		else if ( used )
		{
			net.Start( "SGAdrenaline.Reset" );
			net.WriteBit( true );
			net.SendToServer();
		}
	}

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "sg_adrenaline", () => new SgAdrenaline() );
		Load( w, () => new SgAdrenaline() );
	}

	// if SERVER then
	public override void OnDrop()
	{
		SetNWBool( "WorldNoDraw", false );
	}

	public override void Equip( Entity newOwner )
	{
		SetNWBool( "WorldNoDraw", true );
	}
	// end

	public override bool Deploy()
	{
		SendWeaponAnim( ACT_VM_DRAW );
		SetNextPrimaryFire( CurTime() + 0.4 );
		SetNextSecondaryFire( CurTime() + 0.4 );

		timer.Simple( 0.32, () =>
		{
			if ( IsValid( this ) )
			{
				SendWeaponAnim( ACT_VM_IDLE );
			}
		} );

		return true;
	}

	public override bool? PrimaryAttack()
	{
		SendWeaponAnim( ACT_VM_PRIMARYATTACK );
		SetNextPrimaryFire( CurTime() + 3.4 );

		if ( SERVER )
		{
			timer.Simple( 3, () =>
			{
				if ( IsValid( this ) && IsValid( Owner ) )
				{
					Owner!.StripWeapon( GetClass() );
				}
			} );
		}

		timer.Simple( 3.32, () =>
		{
			if ( IsValid( this ) )
			{
				SendWeaponAnim( ACT_VM_IDLE );
			}
		} );

		if ( SERVER )
		{
			timer.Simple( 1.6, () =>
			{
				if ( IsValid( this ) && IsValid( Owner ) )
				{
					if ( Owner!.Health() < 120 )
					{
						Owner.SetHealth( 120 );
					}
					else
					{
						if ( Owner.Health() < 165 )
						{
							Owner.SetHealth( 165 );
						}
						else
						{
							if ( Owner.Health() < 200 )
							{
								Owner.SetHealth( 200 );
								var ply = Owner;
								timer.Create( "SGAdrenaline.Kill" + ply.EntIndex(), 15.0, 1, () =>
								{
									if ( IsValid( ply ) && ply.Health() >= 180 )
									{
										ply.Kill();
									}
								} );
							}
							else
							{
								Owner.Kill();
							}
						}
						if ( Owner.Alive() )
						{
							Owner.SetNetworkedBool( "SGAdrenaline_Heal", true );
						}
					}
				}
			} );
		}

		timer.Simple( 0.6, () =>
		{
			if ( IsValid( this ) )
			{
				EmitSound( "weapons/p90/p90_clipout.wav", 40, 170 );
			}
		} );

		timer.Simple( 1.5, () =>
		{
			if ( IsValid( this ) )
			{
				EmitSound( "weapons/slam/mine_mode.wav", 100, 100 );
			}
		} );

		return null;
	}

	public override bool? SecondaryAttack() => null;

	public override void Reload() { }

	// SWEP Construction Kit base code: SwepConstructionKit (the kit of this file is the common one)
	public override void Initialize()
	{
		// other initialize code goes here

		SetWeaponHoldType( HoldType );

		if ( CLIENT ) InitializeClient();
	}
}
