#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/nox_hands.lua (Madman07): opens the dial menu of the gate in front of the player, heals a friend.
/// GAPS: SWEP.WepSelectIcon / surface.GetTextureID is the engine layer's; the file.Exists of the kill icons is answered by gmfile.Exists.
/// </summary>
public class NoxHands : Swep
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base")) then return end

	public NoxHands()
	{
		if ( SERVER )
		{
			// AddCSLuaFile();
		}
		else
		{
			// Inventory Icon: SWEP.WepSelectIcon = surface.GetTextureID("VGUI/weapons/nox_hands.vmt") (GAP, see above)
		}
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_misc_nox" );
		Category = SGLanguage.GetMessage( "weapon_misc_cat" );
		Instructions = SGLanguage.GetMessage( "weapon_misc_nox_desc" );
		// end
		Author = "Madman07";
		Contact = "madman097@gmail.com";
		Purpose = "Nox Hands";
		Base = "weapon_base";
		Slot = 1;
		SlotPos = 5;
		DrawAmmo = false;
		DrawCrosshair = true;
		ViewModel = "models/weapons/c_arms_animations.mdl";
		WorldModel = "models/weapons/w_bugbait.mdl";
		HoldType = "normal";

		// primary.
		Primary.ClipSize = -1;
		Primary.DefaultClip = -1;
		Primary.Automatic = false;
		Primary.Ammo = "none";

		// secondary
		Secondary.ClipSize = -1;
		Secondary.DefaultClip = -1;
		Secondary.Automatic = true;
		Secondary.Ammo = "none";
	}

	// spawnables.
	// list.Set("CAP.Weapon", SWEP.PrintName or "", SWEP);

	public override void Initialize()
	{
		SetWeaponHoldType( HoldType );
	}

	//################### Open Gate dialogue and overwrite default method @Madman07
	public override bool? PrimaryAttack()
	{
		if ( CLIENT ) return null;

		var p = Owner!;
		var gate = StarGate.FindGate( p, 1000 );
		if ( !IsValid( gate ) ) return null;

		if ( hook.Call( "StarGate.Player.CanDialGate", p, gate ) is false ) return null; // GAMEMODE dropped (the shim's hook.Call has no gamemode argument)

		net.Start( "StarGate.VGUI.Menu" );
		net.WriteEntity( gate );
		net.WriteInt( 3, 8 );
		net.Send( p );

		Weapon.SetNextPrimaryFire( CurTime() + 1 );
		return null;
	}

	//################### Heal @Mad
	public override bool? SecondaryAttack()
	{
		if ( CLIENT ) return null;

		var tr = Owner!.GetEyeTrace();
		if ( IsValid( tr.Entity ) && tr.Entity!.IsPlayer() && tr.HitPos.Distance( Owner.GetShootPos() ) <= 500 && tr.Entity.Health() < 150 )
		{
			tr.Entity.SetHealth( math.Clamp( tr.Entity.Health() + 1, 0, 150 ) );
		}
		SetNextSecondaryFire( CurTime() + 0.1 );
		return null;
	}

	//################### Tell a player how to use this @aVoN
	public override void DrawHUD()
	{
		draw.WordBox( 8, ScrW() - 315, ScrH() - 50, "Primary: Open Stargate dial menu    Secondary: Heal friend", "Default", Color( 0, 0, 0, 80 ), Color( 255, 220, 0, 220 ) );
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

	// if CLIENT then
	public void DrawWorldModel()
	{
		if ( !GetNWBool( "WorldNoDraw" ) )
		{
			DrawModel();
		}
	}

	/// <summary>The file level part: list.Set("CAP.Weapon", ...) and the kill icons of the CLIENT block, run once per world.</summary>
	public static void Load( GmodWorld w, Func<Swep> make )
	{
		w.Enter();
		var swep = make();
		// Kill Icon
		if ( !SERVER && gmfile.Exists( "materials/weapons/ring_killicon.vmt", "GAME" ) )
		{
			killicon.Add( "ring_ring", "weapons/ring_killicon", Color( 255, 255, 255 ) );
			killicon.Add( "ring_base", "weapons/ring_killicon", Color( 255, 255, 255 ) );
			killicon.Add( "ring_panel", "weapons/ring_killicon", Color( 255, 255, 255 ) );
		}
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );
	}

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "nox_hands", () => new NoxHands() );
		Load( w, () => new NoxHands() );
	}
}
