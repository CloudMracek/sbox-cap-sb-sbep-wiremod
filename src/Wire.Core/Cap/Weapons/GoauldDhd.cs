#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using System.Collections.Generic;
using Wire.Cap.Ents;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/goauld_dhd.lua (Madman07, Rafael De Jongh): the portable Goa'uld DHD. Left click plants the DHD on the stargate in front of the player and opens its dial menu.
/// The "SWEP Construction Kit base code" of the Lua (Initialize, Holster, OnRemove, ViewModelDrawn, DrawWorldModel, ...) is in <see cref="SwepConstructionKit"/>.
/// GAPS: SWEP.WepSelectIcon / surface.GetTextureID and SWEP:GetViewModelPosition are the engine layer's (the Lua is written below).
/// </summary>
public class GoauldDhd : SwepConstructionKit
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end

	public GoauldDhd()
	{
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_misc_gdhd" );
		Category = SGLanguage.GetMessage( "weapon_misc_cat" );
		// end
		Author = "Madman07, Rafael De Jongh";
		Contact = "";
		Purpose = "";
		Instructions = "Left Click = Open dial menu and plant the DHD.";
		Base = "weapon_base";
		Slot = 3;
		SlotPos = 3;
		DrawAmmo = false;
		DrawCrosshair = true;
		ViewModel = "models/Boba_Fett/portable_dhd/v_portable_dhd.mdl";
		WorldModel = "models/boba_fett/portable_dhd/portable_dhd.mdl";
		ViewModelFOV = 90;
		HoldType = "slam";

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

		WElements = new()
		{
			["World_weapon_model"] = new SwepElement
			{
				type = "Model", model = "models/boba_fett/portable_dhd/portable_dhd.mdl", bone = "ValveBiped.Bip01_R_Hand", rel = "", pos = Vector( 3.2, 5.8, 0.2 ),
				angle = new Ang( 120, 0, 0 ), size = Vector( 0.699, 0.699, 0.699 ), color = GmodLib.Color( 255, 255, 255, 255 ), surpresslightning = false,
				material = "", skin = 0, bodygroup = new(),
			},
		};

		// if SERVER then
		AttackMode = 1;
		Delay = 5;
		// end

		// if CLIENT then
		// SWEP.Primary.Sound = "stargate/universe/kinoturnon.wav"; SWEP.Secondary.Sound = "stargate/universe/kinoturnon.wav"; SWEP.DrawAmmo = false (the client block sets it again)
		// end
	}

	/// <summary>The file level part: list.Set("CAP.Weapon", SWEP.PrintName or "", SWEP) and the client's icon, run once per world.</summary>
	public static void Load( GmodWorld w, Func<Swep> make )
	{
		w.Enter();
		var swep = make();
		// spawnables.
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );
		// if CLIENT then
		// Inventory Icon: SWEP.WepSelectIcon = surface.GetTextureID("VGUI/weapons/pdd_inventory") (GAP, see above)
		// end
	}

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "goauld_dhd", () => new GoauldDhd() );
		Load( w, () => new GoauldDhd() );
	}

	//################### Dummys for the client @ aVoN
	// function SWEP:PrimaryAttack() return false end / function SWEP:SecondaryAttack() return false end (the server redefines the first below)

	// to cancel out default reload function
	public override void Reload() { }

	// if SERVER then
	// SWEP.Sounds = { } (empty)

	public double AttackMode, Delay;

	public override bool? PrimaryAttack()
	{
		if ( !SERVER ) return false;
		var delay = 0.0;
		Weapon.SetNextPrimaryFire( CurTime() + 0.5 );
		var e = this;
		timer.Simple( delay,
			() =>
			{
				if ( IsValid( e ) && IsValid( e.Owner ) )
				{
					e.SpawnProp();
					//self:OpenMenu(e.Owner);
					//self:EmitSound(self.Sounds.SwitchMode1, 150);
				}
			}
		);
		return true;
	}

	public void SpawnProp()
	{
		var p = Owner!;

		Vec3 pos;
		Ang ang;

		var tr = util.TraceLine( util.GetPlayerTrace( p ) );

		if ( !IsValid( tr.Entity ) ) return;
		if ( !tr.Entity!.GetClass().Contains( "stargate" ) || !tobool( tr.Entity["IsStargate"] ) || tobool( tr.Entity["IsSupergate"] ) ) return;

		if ( p.GetPos().Distance( tr.HitPos ) > 150 ) return;

		pos = tr.HitPos;
		ang = tr.HitNormal.Angle();
		ang = ang with { P = ang.P + 90 };

		var ent = (GoauldDhdProp)ents.Create( "goauld_dhd_prop" );
		ent.SetPos( pos );
		ent.SetAngles( ang );
		ent.SetModel( "models/Boba_Fett/portable_dhd/portable_dhd.mdl" );
		ent.Spawn();
		ent.Activate();
		ent.Owner = p;
		ent.Gates = tr.Entity;
		ent.DialMenu();

		var phys = ent.GetPhysicsObject();
		if ( IsValid( phys ) ) phys.EnableMotion( false );
		constraint.Weld( ent, tr.Entity, 0, 0, 0, true );

		p.SelectWeapon( "weapon_physgun" );
		Remove();
	}

	public override void OnDrop()
	{
		SetNWBool( "WorldNoDraw", false );
	}

	public override void Equip( Entity newOwner )
	{
		SetNWBool( "WorldNoDraw", true );
	}
	// end

	// if CLIENT then
	// SWEP:GetViewModelPosition(p,a)
	//	p = p - 10*a:Up() - 6*a:Forward() + 1*a:Right();
	//	a:RotateAroundAxis(a:Right(),30);
	//	a:RotateAroundAxis(a:Up(),5);
	//	return p,a;
	// end   (GAP: the engine layer positions the viewmodel)
	// end

	// SWEP Construction Kit base code: SwepConstructionKit (Initialize below is the kit's, SWEP:SetWeaponHoldType(self.HoldType) first)
	public override void Initialize()
	{
		// other initialize code goes here

		SetWeaponHoldType( HoldType );

		if ( CLIENT ) InitializeClient();
	}
}
