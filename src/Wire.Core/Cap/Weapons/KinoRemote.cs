#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using System.Collections.Generic;
using Wire.Cap.Ents;
using Wire.Cap.Rings;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/kinoremote.lua (Sutich, Madman07, Iziraider): the KINO remote. Left click does the current mode (fly a kino, gate dial menu, ring dial menu),
/// right click changes the mode (or, while flying, switches to the next kino).
/// GAPS: SWEP.WepSelectIcon / surface.GetTextureID is the engine layer's; SWEP:GetViewModelPosition is the engine layer's (written below with the Lua beside it);
/// the post process draws (DrawColorModify, DrawMotionBlur, DrawMaterialOverlay, render.DrawScreenQuad) are only logged; DynamicLight does not know the index of the Lua.
/// The Lua stores the mode with SetNetworkedBool and reads it with GetNWInt, so the client always reads the default 1 (kept).
/// </summary>
public class KinoRemote : Swep
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end

	public KinoRemote()
	{
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_misc_kino" );
		Category = SGLanguage.GetMessage( "weapon_misc_cat" );
		// end
		Author = "Suitch, Rafael De Jongh, Iziraider";
		Contact = "";
		Purpose = "";
		Instructions = "Left Click = Open Current Mode \nRight Click = Change Mode";
		Base = "weapon_base";
		Slot = 3;
		SlotPos = 3;
		DrawAmmo = false;
		DrawCrosshair = true;
		ViewModel = "models/Iziraider/kinoremote/v_kinoremote.mdl";
		WorldModel = "models/Iziraider/kinoremote/w_kinoremote.mdl";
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

		// if SERVER then
		AttackMode = 1;
		Delay = 5;
		// end
	}

	/// <summary>The file level part: list.Set("CAP.Weapon", SWEP.PrintName or "", SWEP) and the client's kill icon, run once per world.</summary>
	public static void Load( GmodWorld w, Func<Swep> make )
	{
		w.Enter();
		var swep = make();
		// spawnables.
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );

		// if CLIENT then
		// Inventory Icon: SWEP.WepSelectIcon = surface.GetTextureID("VGUI/weapons/kino_inventory") (GAP, see above)
		// Kill Icon
		if ( !SERVER && gmfile.Exists( "materials/VGUI/weapons/kino_inventory.vmt", "GAME" ) )
		{
			killicon.Add( "KRD", "VGUI/weapons/kino_inventory", Color( 255, 255, 255 ) );
		}
		// end
	}

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "kinoremote", () => new KinoRemote() );
		Load( w, () => new KinoRemote() );
	}

	// if SERVER then
	public static class SoundsT
	{
		public static readonly string TurnOn = Sound( "kino/kino_turn_on.wav" );
		public static readonly string Zoom = Sound( "kino/kinozoom.wav" );
		public static readonly string SwitchMode1 = Sound( "kino/kino_mode1.wav" );
		public static readonly string SwitchMode2 = Sound( "kino/kino_mode2.wav" );
	}

	public double AttackMode, Delay;
	public double Range, FOV;
	public bool KinoActive, CanZoom;
	public Vec3 StartPos;
	public int KinoNumber;
	public List<Entity> KinoEnt = new();
	public KinoBallEntity? KinoEntActive;

	//################### Dummys for the client @ aVoN
	// function SWEP:PrimaryAttack() return false end / function SWEP:SecondaryAttack() return false end (the server redefines both below)

	// to cancel out default reload function
	public override void Reload() { }

	//################### Init the SWEP
	public override void Initialize()
	{
		SetWeaponHoldType( HoldType );
		if ( !SERVER ) return;
		Range = Convert.ToDouble( StarGateCfg.Get<object?>( "mobile_dhd", "range", 3000.0 ) );

		KinoActive = false;
		StartPos = GetPos();
		KinoNumber = 1;
		KinoEnt = new List<Entity>();
		CanZoom = true;
		FOV = 75;
	}

	//################### Initialize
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
					e.DoShoot();
					EmitSound( SoundsT.SwitchMode1, 150 );
				}
			}
		);
		return true;
	}

	//################### Secondary Attack @ aVoN
	public override bool? SecondaryAttack()
	{
		if ( !SERVER ) return false;
		if ( KinoActive == false ) //Change our Mode only if not flying with kino
		{
			EmitSound( SoundsT.SwitchMode2, 150 );
			var modes = 3;
			AttackMode = math.Clamp( Lua.Mod( AttackMode + 1, modes + 1 ), 1, modes );
			Weapon.SetNetworkedBool( "Mode", true ); // Tell client, what mode we are in (the Lua passes the number to SetNetworkedBool, a bool is stored)
			Owner!["_KinoRemoteMode"] = AttackMode; // So modes are saved accross "session" (if he died it's the last mode he used it before)
		}
		else // if we using kino, switch control to other kino
		{
			KinoNumber = KinoNumber + 1;

			var number = FindKino();
			if ( KinoNumber > number ) { KinoNumber = 1; }
			var e = KinoNumber - 1 < KinoEnt.Count ? KinoEnt[KinoNumber - 1] : null;
			if ( IsValid( e ) )
			{
				KinoEntActive!.IsControlled = false;
				KinoEntActive.Remote = null;
				KinoEntActive.Player = null;
				KinoEntActive = (KinoBallEntity)e!;
				KinoEntActive.Remote = this;
				KinoEntActive.Player = Owner;
				KinoEntActive.IsControlled = true;
				KinoEntActive.SwitchedKino( Owner! );
				Owner!.SetViewEntity( KinoEntActive );
				Owner.SetNWEntity( "Kino", KinoEntActive );
			}
		}
		return null;
	}

	//################### Reset Mode @ aVoN
	public override void OwnerChanged()
	{
		if ( !SERVER ) return;
		AttackMode = Owner!["_KinoRemoteMode"] is { } m ? Convert.ToDouble( m ) : 1;
		Weapon.SetNWBool( "Mode", true );
	}

	//################### Do the shot
	public void DoShoot()
	{
		var p = Owner;
		if ( !IsValid( p ) ) return;
		var pos = p!.GetShootPos();
		if ( AttackMode == 1 )
		{
			if ( KinoActive == false ) { EnterKinoMode(); }
			else
			{
				KinoActive = false;
				ExitKino();
			}
		}
		else if ( AttackMode == 2 )
		{
			OpenMenu( p );
		}
		else if ( AttackMode == 3 )
		{
			var ring = FindClosestRings();
			if ( IsValid( ring ) && !ring!.Busy )
			{
				Owner!["RingDialEnt"] = ring;
				umsg.Start( "RingTransporterShowWindowCap", Owner );
				umsg.End();
			}
		}
	}

	public override bool Think()
	{
		if ( !SERVER ) return ThinkClient();

		var nextthink = CurTime() + 0.2;

		if ( KinoActive == true )
		{
			if ( IsValid( KinoEntActive ) )
			{
				KinoEntActive!.MoveKino();
				KinoEntActive.Keys( null );

				if ( Owner!.GetMoveType() == MOVETYPE_NOCLIP )
				{
					KinoEntActive.PrepareRemove();
					ExitKino();
					KinoActive = false;
				}
			}
			else
			{
				KinoActive = false;
				ExitKino();
			}
		}

		NextThink( nextthink );
		return true;
	}

	public int UpdateTransmitState() { return TRANSMIT_ALWAYS; }

	public int FindKino()
	{
		var number = 0;
		KinoEnt = new List<Entity>();
		foreach ( var v in ents.FindByClass( "kino_ball*" ) )
		{
			if ( v.Owner == Owner )
			{
				KinoEnt.Add( v );
				number = number + 1;
			}
		}
		return number;
	}

	public void EnterKinoMode()
	{
		var number = FindKino();
		if ( number == 0 ) return;

		FOV = Owner!.GetFOV();

		if ( KinoNumber > number ) { KinoNumber = 1; }
		KinoEntActive = (KinoBallEntity)KinoEnt[KinoNumber - 1];

		KinoActive = true;
		EnterKino();
	}

	public void EnterKino()
	{
		FOV = Owner!.GetFOV();
		StartPos = Owner.GetPos();
		EmitSound( SoundsT.TurnOn, 150 );
		//self.Owner:Spectate( OBS_MODE_FIXED );
		Owner["CAP_KINO_FOV"] = FOV;
		Owner["CAP_KINO_StartPos"] = StartPos;
		Owner.SetObserverMode( OBS_MODE_FIXED );
		Owner.SetMoveType( MOVETYPE_NONE );
		//self.Owner:SetPos(self.Owner:GetPos()-Vector(0,0,65));
		Owner.SetEyeAngles( KinoEntActive!.GetAngles() );
		Owner.SetViewEntity( KinoEntActive );
		Owner.SetNWEntity( "Kino", KinoEntActive );
		KinoEntActive.SwitchedKino( Owner );
		KinoEntActive.IsControlled = true;
		KinoEntActive.Remote = this;
		KinoEntActive.Player = Owner;
		Owner.SetNWBool( "KActive", true );
	}

	public void ExitKino()
	{
		if ( IsValid( Owner ) )
		{
			//self.Owner:UnSpectate();
			if ( Owner!.Alive() )
			{
				Owner.SetMoveType( MOVETYPE_WALK );
				Owner.SetObserverMode( OBS_MODE_NONE );
				Owner.Spawn();
				Owner.SetFOV( FOV, 0.3 );
				Owner.SetPos( StartPos + Vector( 0, 0, 5 ) ); // whoa it repaired everythin
				Owner.Give( "KinoRemote" ); // We get back our wep
				Owner.SelectWeapon( "KinoRemote" ); // Finaly, we can hold our wep :)
			}
			Owner.SetViewEntity( Owner );
			Owner.SetNWBool( "KActive", false );
			Owner.SetNWEntity( "Kino", NULL );
		}
		if ( IsValid( KinoEntActive ) )
		{
			KinoEntActive!.MoveKino( Vector( 0, 0, 0 ) );
			KinoEntActive.IsControlled = false;
			KinoEntActive.Remote = null;
			KinoEntActive.Player = null;
		}
		KinoEntActive = null; // self.KinoEntActive = NULL
	}

	//################### Dialing Computer @Suitch
	public Entity? FindGate()
	{
		Entity? gate = null;
		var dist = Range;
		var pos = Owner!.GetPos();
		foreach ( var v in ents.FindByClass( "stargate_*" ) )
		{
			if ( !tobool( v["IsStargate"] ) || tobool( v["IsSupergate"] ) ) continue;
			var sg_dist = ( pos - v.GetPos() ).Length;
			if ( dist >= sg_dist )
			{
				dist = sg_dist;
				gate = v;
			}
		}
		return gate;
	}

	//################# Open the menu @aVoN&Suitch
	public void OpenMenu( Entity p )
	{
		if ( !IsValid( p ) ) return;
		var e = FindGate();
		if ( !IsValid( e ) ) return;
		if ( hook.Call( "StarGate.Player.CanDialGate", p, e ) is false ) return; // GAMEMODE dropped (the shim's hook.Call has no gamemode argument)
		net.Start( "StarGate.VGUI.Menu" );
		net.WriteEntity( e );
		net.WriteInt( 1, 8 );
		net.Send( p );
	}

	//################# Wire input - Relay to the gate @aVoN
	public override void TriggerInput( string k, object? v )
	{
		var gate = FindGate();
		if ( IsValid( gate ) )
		{
			gate!.TriggerInput( k, v );
		}
	}

	//################### Find Closest Rings @aVoN
	public RingBase? FindClosestRings()
	{
		RingBase? ring = null;
		var pos = Owner!.GetPos();
		var trace = util.TraceLine( util.GetPlayerTrace( Owner ) );
		var dist = 100.0;
		// First check if we are aiming at a ring to call
		foreach ( var v in ents.FindInSphere( trace.HitPos, 100 ) )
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
		}
		// Not found a ring? Well, call closest
		if ( ring == null )
		{
			var dist2 = 500.0; // local dist = 500 (shadows the first one in the Lua)
			foreach ( var v in ents.FindByClass( "ring_base_ancient" ) )
			{
				var len = ( pos - v.GetPos() ).Length;
				if ( len < dist2 )
				{
					dist2 = len;
					ring = (RingBase)v;
				}
			}
		}
		return ring;
	}
	// end

	// if CLIENT then

	// SWEP.DrawAmmo = false; SWEP.WepSelectIcon = surface.GetTextureID("VGUI/weapons/kino_inventory")  (GAP, see above)

	static bool NV_Status = false;

	const double Color_Brightness = 0.8;
	const double Color_Contrast = 1.1;
	const double Color_AddGreen = -0.35;
	const double Color_MultiplyGreen = 0.028;

	const double AlphaAdd_Alpha = 1;
	const int AlphaAdd_Passes = 1;

	static readonly MaterialRef matNightVision = InitNightVision();
	static MaterialRef InitNightVision()
	{
		var m = Material( "effects/nightvision" );
		m.SetFloat( "$alpha", AlphaAdd_Alpha );
		return m;
	}

	static readonly Dictionary<string, double> Color_Tab = new()
	{
		["$pp_colour_addr"] = -1,
		["$pp_colour_addg"] = Color_AddGreen,
		["$pp_colour_addb"] = -1,
		["$pp_colour_brightness"] = Color_Brightness,
		["$pp_colour_contrast"] = Color_Contrast,
		["$pp_colour_colour"] = 0,
		["$pp_colour_mulr"] = 0,
		["$pp_colour_mulg"] = Color_MultiplyGreen,
		["$pp_colour_mulb"] = 0,
	};
	static double CurScale = 0.2;

	static bool Pressed = false;

	//################### Positions the viewmodel correctly @aVoN
	// function SWEP:GetViewModelPosition(p,a)
	//	p = p - 10*a:Up() - 6*a:Forward() + 1*a:Right();
	//	a:RotateAroundAxis(a:Right(),32);
	//	a:RotateAroundAxis(a:Up(),4);
	//	return p,a;
	// end   (GAP: the engine layer positions the viewmodel)

	//################### Tell a player how to use this @aVoN
	public override void DrawHUD()
	{
		var ply = LocalPlayer();
		var active = ply.GetNetworkedBool( "KActive" );
		var kino = ply.GetNWEntity( "Kino" ) ?? ply;

		if ( active == false ) // Draw mode hud only, if we not flying with kino
		{
			var mode = "KINO Point Control";
			var @int = Weapon.GetNWInt( "Mode", 1 );

			if ( @int == 1 )
			{
				mode = "KINO Control";
			}
			else if ( @int == 2 )
			{
				mode = "Stargate Dial Control";
			}
			else if ( @int == 3 )
			{
				mode = "Ring Dial Control";
			}

			draw.WordBox( 8, ScrW() - 228, ScrH() - 120, "Primary: " + mode, "Default", Color( 0, 0, 0, 80 ), Color( 255, 220, 0, 220 ) );
		}
		else
		{
			surface.SetTexture( surface.GetTextureID( "VGUI/HUD/kino/kino_back" ) );
			surface.SetDrawColor( 255, 255, 255, 255 );
			surface.DrawTexturedRect( 0, 0, ScrW(), ScrH() );

			if ( NV_Status == true )
			{
				if ( CurScale < 0.995 )
				{
					CurScale = CurScale + math.Clamp( 0.09, 0.01, 1 ) * ( 1 - CurScale );
				}

				Color_Tab["$pp_colour_brightness"] = CurScale * Color_Brightness;
				Color_Tab["$pp_colour_contrast"] = CurScale * Color_Contrast;
				DrawColorModify( Color_Tab );
				DrawMotionBlur( 0.05, 0.2, 0.023 );
				DrawMaterialOverlay( "models/shadertest/shader3.vmt", 0.0001 );

				for ( var i = 1; i <= AlphaAdd_Passes; i++ )
				{
					render.UpdateScreenEffectTexture();
					render.SetMaterial( matNightVision );
					render.DrawScreenQuad();
				}
			}
		}
	}

	bool ThinkClient()
	{
		if ( input.IsKeyDown( KEY_N ) && Pressed == false )
		{
			Pressed = true;
			NV_Status = !NV_Status;
			if ( Pressed == true ) timer.Simple( 1, () => { Pressed = false; } );
		}

		if ( NV_Status == true )
		{
			var ply = LocalPlayer();
			var kino = ply.GetNWEntity( "Kino" ) ?? ply;

			var dlight = DynamicLight( LocalPlayer().EntIndex() );
			if ( dlight != null && IsValid( kino ) && kino != ply )
			{
				double r = 255, g = 255, b = 255, a = 255;
				dlight.Pos = kino.GetPos();
				dlight.r = r;
				dlight.g = g;
				dlight.b = b;
				dlight.Brightness = 1;
				dlight.Size = 512 * CurScale;
				dlight.Decay = 512 * CurScale;
				dlight.DieTime = CurTime() + 0.1;
			}
		}
		return false;
	}
	// end
}
