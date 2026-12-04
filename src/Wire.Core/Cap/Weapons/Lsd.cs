#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/lsd.lua (Madman07, MarkJaw): the Life Sign Detector. It has no attack; its screen (the render target LSD_Screen) shows every NPC and player around the holder.
/// The "SWEP Construction Kit base code" of the Lua is in <see cref="SwepConstructionKit"/>; the kit of this file adds the scanner sound (Initialize, Deploy, Holster, OnRemove).
/// GAPS: SWEP.WepSelectIcon / surface.GetTextureID and SWEP:GetViewModelPosition are the engine layer's (the Lua is written below);
/// the render target draws (render.SetRenderTarget, SetViewPort, Clear, cam.Start2D, surface.*) are only logged.
/// </summary>
public class Lsd : SwepConstructionKit
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end

	public Lsd()
	{
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_misc_lsd" );
		Category = SGLanguage.GetMessage( "weapon_misc_cat" );
		// end
		Author = "Madman07, MarkJaw";
		Contact = "";
		Purpose = "";
		Instructions = "Use to detect life signs";
		Base = "weapon_base";
		Slot = 3;
		SlotPos = 3;
		DrawAmmo = false;
		DrawCrosshair = false;
		ViewModel = "models/MarkJaw/LSD/LSD_v.mdl";
		WorldModel = "models/markjaw/lsd/lsd_w.mdl";
		ViewModelFOV = 90;
		HoldType = "slam";

		// Lol, without this we can't use this weapon in mp on gmod13...
		// if SERVER then AddCSLuaFile() end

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
				type = "Model", model = "models/markjaw/lsd/lsd_w.mdl", bone = "ValveBiped.Bip01_R_Hand", rel = "", pos = Vector( 3.4, 3.6, -0.6 ),
				angle = new Ang( -120, 180, 0 ), size = Vector( 1, 1, 1 ), color = GmodLib.Color( 255, 255, 255, 255 ), surpresslightning = false,
				material = "", skin = 0, bodygroup = new(),
			},
		};
	}

	/// <summary>The file level part: list.Set("CAP.Weapon", SWEP.PrintName or "", SWEP), run once per world.</summary>
	public static void Load( GmodWorld w, Func<Swep> make )
	{
		w.Enter();
		var swep = make();
		// spawnables.
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );
		// if CLIENT then
		// Inventory Icon: SWEP.WepSelectIcon = surface.GetTextureID("VGUI/weapons/LSD_inventory") (GAP, see above)
		// end
	}

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "lsd", () => new Lsd() );
		Load( w, () => new Lsd() );
	}

	//################### Dummys for the client @ aVoN
	// function SWEP:PrimaryAttack() return false end / function SWEP:SecondaryAttack() return false end
	public override bool? PrimaryAttack() => false;
	public override bool? SecondaryAttack() => false;

	// to cancel out default reload function
	public override void Reload() { }

	/* if (SERVER) then (commented out in the Lua)

		function SWEP:Initialize()
			self.Sound = CreateSound(self,Sound("weapons/atlantis_scanner.wav"));
		end

		function SWEP:Deploy()
			self.Sound:PlayEx(0.9,100);
		end

		function SWEP:OnRemove()
			self.Sound:Stop();
		end

		function SWEP:Holster()
			self.Sound:Stop();
			return true
		end

	end */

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

	// if CLIENT then
	// SWEP:GetViewModelPosition(p,a)
	//	p = p - 10*a:Up() - 6*a:Forward() + 1*a:Right();
	//	a:RotateAroundAxis(a:Right(),30);
	//	a:RotateAroundAxis(a:Up(),5);
	//	return p,a;
	// end   (GAP: the engine layer positions the viewmodel)

	static readonly MaterialRef matScreen = Material( "Markjaw/LSD/screen" );
	static readonly Wire.Gmod.RenderTarget RTTexture = GetRenderTarget( "LSD_Screen", 512, 1024 );

	static readonly int dot = surface.GetTextureID( "Markjaw/LSD/dot" );
	static readonly int dot_white = surface.GetTextureID( "gmod4phun/lsd_dot_white" );
	static readonly int bg = surface.GetTextureID( "Markjaw/LSD/screen_bg" );

	// should be like this for perfomance reasons, table.hasvalue is bad solution @ AlexALX
	static readonly Dictionary<string, bool> LSD_Bad_NPC_List = new()
	{
		["npc_metropolice"] = true,
		["npc_combine_s"] = true,
		["npc_stalker"] = true,
		["npc_cscanner"] = true,
		["npc_clawscanner"] = true,
		["npc_rollermine"] = true,
		["npc_turret_floor"] = true,
		["npc_manhack"] = true,
		["npc_strider"] = true,
		["npc_helicopter"] = true,
		["npc_combinegunship"] = true,
		["npc_combine_camera"] = true,
		["npc_turret_ceiling"] = true,
		["npc_antlion"] = true,
		["npc_antlion_worker"] = true,
		["npc_antlion_guard"] = true,
		["npc_antlion_guardian"] = true,
		["npc_headcrab"] = true,
		["npc_headcrab_fast"] = true,
		["npc_headcrab_black"] = true,
		["npc_zombie"] = true,
		["npc_fastzombie"] = true,
		["npc_poisonzombie"] = true,
		["npc_barnacle"] = true,
		["npc_fastzombie_torso"] = true,
		["npc_zombie_torso"] = true,
	};

	public void RenderScreen()
	{
		var NewRT = RTTexture;
		var oldW = ScrW();
		var oldH = ScrH();
		var ply = LocalPlayer();

		matScreen.SetTexture( "$basetexture", NewRT );

		var OldRT = render.GetRenderTarget();
		render.SetRenderTarget( NewRT );
		render.SetViewPort( 0, 0, 512, 0 );

		cam.Start2D();

		render.Clear( 50, 50, 100, 0 );

		surface.SetDrawColor( 255, 255, 255, 255 );
		surface.SetTexture( bg );
		surface.DrawTexturedRect( 0, 0, 512, 1024 );

		//surface.SetTexture(dot);

		foreach ( var v in EntsGetAll() )
		{
			if ( v.IsNPC() || v.IsPlayer() )
			{
				if ( v.IsNPC() && LSD_Bad_NPC_List.ContainsKey( v.GetClass() ) )
				{
					surface.SetDrawColor( 255, 100, 0, 255 );
					surface.SetTexture( dot_white );
				}
				else
				{
					surface.SetDrawColor( 255, 255, 255, 255 );
					surface.SetTexture( dot );
				}
				var ang = ply.GetAngles();
				var pos = ply.GetPos() - v.GetPos();
				pos = pos.Rotate( new Ang( 0, -1 * ang.Y, 0 ) );
				var x1 = 256 + pos.Y / 5;
				var y1 = 512 + 0.3 * pos.X;
				if ( math.abs( pos.Z ) < 350 ) // more z for flying npcs
				{
					surface.DrawTexturedRect( x1 - 16, y1 - 24, 32, 48 );
				}
			}
		}

		cam.End2D();

		render.SetRenderTarget( OldRT );
		render.SetViewPort( 0, 0, oldW, oldH );
	}
	// end

	// SWEP Construction Kit base code: SwepConstructionKit; the kit of this file differs by the scanner sound
	public CSoundPatch? Sound_;

	public override void Initialize()
	{
		// other initialize code goes here

		SetWeaponHoldType( "slam" );
		Sound_ = CreateSound( this, Sound( "weapons/atlantis_scanner.wav" ) );

		if ( CLIENT ) InitializeClient();
	}

	public override bool Deploy()
	{
		Sound_!.PlayEx( 0.5, 100 );
		return true;
	}

	public override bool Holster()
	{
		if ( CLIENT && IsValid( Owner ) )
		{
			var vm = Owner!.GetViewModel();
			if ( IsValid( vm ) )
			{
				ResetBonePositions( vm! );
			}
		}

		Sound_!.Stop();

		return true;
	}
}
