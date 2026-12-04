#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using Wire.Cap.Rings;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/weapon_ringcaller.lua (aVoN): calls the nearest rings, opens the ring dial menu.
/// GAPS: SWEP.WepSelectIcon / surface.GetTextureID is the engine layer's; language.Add of the kill icons is commented out in the Lua.
/// </summary>
public class WeaponRingcaller : Swep
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end
	//################### Head
	// if SERVER then AddCSLuaFile(); -- GNAAA

	public WeaponRingcaller()
	{
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_misc_ring" );
		Category = SGLanguage.GetMessage( "weapon_misc_cat" );
		// end
		Author = "aVoN";
		Contact = "http://forums.facepunchstudios.com/aVoN";
		Purpose = "Ring ring ring ring ring ring ring, banaphone";
		Instructions = "Aim and bring a ringga-ding-dong";
		Base = "weapon_base";
		Slot = 1;
		SlotPos = 5;
		DrawAmmo = false;
		DrawCrosshair = true;
		ViewModel = "models/Iziraider/remote/v_remote.mdl";
		WorldModel = "models/Iziraider/remote/w_remote.mdl";
		HoldType = "slam";

		// primary.
		Primary.ClipSize = -1;
		Primary.DefaultClip = -1;
		Primary.Automatic = false;
		Primary.Ammo = "none";

		// secondary
		Secondary.ClipSize = -1;
		Secondary.DefaultClip = -1;
		Secondary.Automatic = false;
		Secondary.Ammo = "none";
	}

	/// <summary>The file level part: the icons of the CLIENT block and list.Set("CAP.Weapon", ...), run once per world.</summary>
	public static void Load( GmodWorld w, Func<Swep> make )
	{
		w.Enter();
		var swep = make();
		if ( !SERVER )
		{
			// Inventory Icon: SWEP.WepSelectIcon = surface.GetTextureID("VGUI/weapons/ring_inventory") (GAP, see above)
			// Kill Icon
			if ( gmfile.Exists( "materials/VGUI/weapons/ring_killicon.vmt", "GAME" ) )
			{
				killicon.Add( "ring_ring", "VGUI/weapons/ring_killicon", Color( 255, 255, 255 ) );
				killicon.Add( "ring_base", "VGUI/weapons/ring_killicon", Color( 255, 255, 255 ) );
				killicon.Add( "ring_panel", "VGUI/weapons/ring_killicon", Color( 255, 255, 255 ) );
			}
		}
		// spawnables.
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );
	}

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "weapon_ringcaller", () => new WeaponRingcaller() );
		Load( w, () => new WeaponRingcaller() );
	}

	public override void Initialize()
	{
		SetWeaponHoldType( HoldType );
	}

	//################### Find near rings @aVoN
	public RingBase? FindRing()
	{
		RingBase? ring = null;
		var pos = Owner!.GetPos();
		var trace = util.TraceLine( util.GetPlayerTrace( Owner ) );
		double dist = 500;
		// First check if we are aiming at a ring to call
		foreach ( var v in ents.FindInSphere( trace.HitPos, 500 ) )
		{
			if ( v.GetClass() == "ring_base_ancient" && !( (RingBase)v ).Busy )
			{
				var len = ( trace.HitPos - v.GetPos() ).Length;
				if ( len < dist )
				{
					dist = len;
					ring = (RingBase)v;
				}
			}
			if ( v.GetClass() == "ring_base_goauld" && !( (RingBase)v ).Busy )
			{
				var len = ( trace.HitPos - v.GetPos() ).Length;
				if ( len < dist )
				{
					dist = len;
					ring = (RingBase)v;
				}
			}
			if ( v.GetClass() == "ring_base_ori" && !( (RingBase)v ).Busy )
			{
				var len = ( trace.HitPos - v.GetPos() ).Length;
				if ( len < dist )
				{
					dist = len;
					ring = (RingBase)v;
				}
			}
		}
		// Not found a ring? Well, call closest
		if ( ring == null )
		{
			dist = 500; // local dist = 500 (shadows the first one in the Lua)
			foreach ( var v in ents.FindByClass( "ring_base_*" ) )
			{
				var len = ( pos - v.GetPos() ).Length;
				if ( len < dist )
				{
					dist = len;
					ring = (RingBase)v;
				}
			}
		}
		return ring;
	}

	//################### Call closest rings @aVoN
	public override bool? PrimaryAttack()
	{
		SendWeaponAnim( ACT_VM_PRIMARYATTACK );
		if ( CLIENT ) return null;
		var ring = FindRing();
		if ( IsValid( ring ) && !ring!.Busy )
		{
			ring.SetRange = 0.0;
			ring.Dial( "" );
			Weapon.SetNextPrimaryFire( CurTime() + 5 );
		}
		Weapon.SetNextPrimaryFire( CurTime() + 0.5 );
		return null;
	}

	//################### Open ring dial menue @aVoN
	public override bool? SecondaryAttack()
	{
		SendWeaponAnim( ACT_VM_SECONDARYATTACK );
		if ( CLIENT ) return null;
		var ring = FindRing();
		if ( IsValid( ring ) && !ring!.Busy )
		{
			Weapon.SetNextSecondaryFire( CurTime() + 3 );
			Owner!["RingDialEnt"] = ring;
			// Open the menue. For some gay reason, "SWEP:Primary/SecondaryAttack" is not getting called CLIENTSIDE. Atleast not in singleplayer. I don't know why. AND NO, i fucking tested it WITHOUT the if(CLIENT) then return end;, I'm not stupid!
			umsg.Start( "RingTransporterShowWindowCap", Owner );
			umsg.End();
			return true;
		}
		Weapon.SetNextSecondaryFire( CurTime() + 0.5 );
		return null;
	}

	//################### Tell a player how to use this @aVoN
	public override void DrawHUD()
	{
		draw.WordBox( 8, ScrW() - 315, ScrH() - 50, "Primary: Call nearest Rings    Secondary: Open Dialmenu", "Default", Color( 0, 0, 0, 80 ), Color( 255, 220, 0, 220 ) );
	}
}
