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
/// lua/weapons/v_virus.lua (Llapp, Rafael De Jongh, Assassin21): the Ancient Gate Virus. Left click plants the virus entity on the stargate in front of the player.
/// The "SWEP Construction Kit base code" of the Lua is in <see cref="SwepConstructionKit"/>.
/// GAPS: SWEP.WepSelectIcon / surface.GetTextureID and SWEP:GetViewModelPosition are the engine layer's (the Lua is written below).
/// </summary>
public class VVirus : SwepConstructionKit
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end

	public VVirus()
	{
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_misc_virus" );
		Category = SGLanguage.GetMessage( "weapon_misc_cat" );
		// end
		Author = "Llapp, Rafael De Jongh, Assassin21";
		Contact = "";
		Purpose = "";
		Instructions = "Left Click = Activate Virus.";
		Base = "weapon_base";
		Slot = 3;
		SlotPos = 3;
		DrawAmmo = false;
		DrawCrosshair = true;
		ViewModel = "models/Assassin21/AGV/v_agv.mdl";
		WorldModel = "models/assassin21/agv/agv.mdl";
		ViewModelFOV = 100;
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
				type = "Model", model = "models/assassin21/agv/agv.mdl", bone = "ValveBiped.Bip01_R_Hand", rel = "", pos = Vector( 3.2, 9.2, -0.4 ),
				angle = new Ang( -120, 180, 0 ), size = Vector( 0.75, 0.75, 0.75 ), color = GmodLib.Color( 255, 255, 255, 255 ), surpresslightning = false,
				material = "", skin = 0, bodygroup = new(),
			},
		};

		// if SERVER then
		Delay = 5;
		// end

		// if CLIENT then
		// SWEP.Primary.Sound = "stargate/universe/kinoturnon.wav"; SWEP.Secondary.Sound = "stargate/universe/kinoturnon.wav"; SWEP.DrawAmmo = false (the client block sets it again)
		// end
	}

	/// <summary>The file level part: list.Set("CAP.Weapon", SWEP.PrintName or "", SWEP), run once per world.</summary>
	public static void Load( GmodWorld w, Func<Swep> make )
	{
		w.Enter();
		var swep = make();
		// spawnables.
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );
		// if CLIENT then
		// Inventory Icon: SWEP.WepSelectIcon = surface.GetTextureID("VGUI/weapons/virus") (GAP, see above)
		// end
	}

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "v_virus", () => new VVirus() );
		Load( w, () => new VVirus() );
	}

	//################### Dummys for the client @ aVoN
	// function SWEP:PrimaryAttack() return false end / function SWEP:SecondaryAttack() return false end
	public override bool? SecondaryAttack() => false;

	// to cancel out default reload function
	public override void Reload() { }

	// if SERVER then
	public double Delay;

	public override void OnDrop()
	{
		SetNWBool( "WorldNoDraw", false );
	}

	public override void Equip( Entity newOwner )
	{
		SetNWBool( "WorldNoDraw", true );
	}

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
				}
			}
		);
		return true;
	}

	public void SpawnProp()
	{
		var p = Owner!;
		var tr = util.TraceLine( util.GetPlayerTrace( p ) );
		var pos = tr.HitPos;
		var ang = p.GetAimVector().Angle();
		ang = new Ang( 0, Lua.Mod( ang.Y + 90, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+90) % 360;
		if ( IsValid( tr.Entity ) )
		{
			ang = ang + tr.Entity!.GetAngles();
			ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), Lua.Mod( ang.R + 90, 360 ) ); // ang.p = 0; ang.r = (ang.r+90) % 360; ang.y = (ang.y+180) % 360;
		}
		if ( IsValid( tr.Entity ) && !tr.Entity!.GetClass().Contains( "stargate_" ) || tr.StartPos.Distance( pos ) > 75 )
		{
			return;
		}

		var PropLimit = GetConVar( "CAP_agv_max" ).GetInt();
		if ( IsValid( p ) && p.IsPlayer() && p.GetCount( "CAP_agv" ) + 1 > PropLimit )
		{
			p.SendLua( "GAMEMODE:AddNotify(\"AGV limit reached!\", NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return;
		}

		var ent = (VirusEntity)ents.Create( "virus" );
		ent.SetPos( pos );
		ent.SetAngles( ang );
		ent.SetModel( "models/Assassin21/AGV/agv.mdl" );
		ent.Spawn();
		ent.Activate();
		p.AddCount( "CAP_agv", ent );
		ent.Owner = p;
		var phys = ent.GetPhysicsObject();
		if ( IsValid( phys ) ) phys.EnableMotion( false );
		if ( IsValid( tr.Entity ) )
		{
			constraint.Weld( ent, tr.Entity!, 0, 0, 0, true );
		}
		p.SelectWeapon( "weapon_physgun" );
		Remove();
	}
	// end

	// if CLIENT then
	// SWEP:GetViewModelPosition(p,a)
	//	p = p - 8*a:Up() - 6*a:Forward() + 1*a:Right();
	//	a:RotateAroundAxis(a:Right(),30);
	//	a:RotateAroundAxis(a:Up(),5);
	//	return p,a;
	// end   (GAP: the engine layer positions the viewmodel)
	// end

	// SWEP Construction Kit base code: SwepConstructionKit (the kit of this file is the common one)
	public override void Initialize()
	{
		// other initialize code goes here

		SetWeaponHoldType( HoldType );

		if ( CLIENT ) InitializeClient();
	}
}
