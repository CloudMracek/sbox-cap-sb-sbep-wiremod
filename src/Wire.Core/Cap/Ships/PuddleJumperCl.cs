#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Cap.Weapons;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/puddle_jumper/cl_init.lua (Puddle Jumper V4, RononDex, aVoN, LightDemon): the keyboard scheme, the view, the "jumperData" and "JumperCloakData"
/// usermessages, the think with the HUD / LSD, the client side engine sounds, the smoke and the engine pod effects. GAP: the client's entity is this mirror
/// class ("puddle_jumper#cl"), the server's is <see cref="PuddleJumper"/>. The fx of the cloak (cloaking, not ported) is a plain entity whose
/// ToggleJumperWeps / ToggleJumperDoor / ToggleJumperPods the Lua calls: they are called through the table of the entity.
/// </summary>
public class PuddleJumperCl : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public static string Category = "Stargate Carter Addon Pack: Ships";
	public static string PrintName = "Puddle Jumper";

	// local KBD: a file local of the client's Lua state, so one per world (a static was shared by every world)
	static StarGateKeyBoard KBD { get => (StarGateKeyBoard)GmodWorld.Current.Wire.Globals["puddle_jumper#cl.KBD"]; set => GmodWorld.Current.Wire.Globals["puddle_jumper#cl.KBD"] = value; }

	public class SoundTable { public string Engine = "", Hover = ""; }
	public SoundTable Sounds = new();

	// local View = {...}
	sealed class ViewState
	{
		public double Distance = 700, Angle = 200;
		public bool HideHud, HideLSD, FirstPerson;
	}
	static readonly ViewState View = new();

	// local JData = {} / local CloakData = {}
	public sealed class JDataTable
	{
		public Entity? Entity;
		public double Drones;
		public bool Pods, CantCloak, Cloaked, CanShield, CanShoot, Engine, Inflight;
		public double Health;
	}
	public sealed class CloakDataTable
	{
		public Entity? Entity;
		public bool Pods, Door, BulkHead, WepPods, Cloaked;
	}
	static readonly JDataTable JData = new();
	static readonly CloakDataTable CloakData = new();

	public JDataTable JDataSelf = new();
	public CloakDataTable CloakDataSelf = new();

	public Wire.Gmod.ParticleEmitter Emitter = null!;
	public string Vehicle = "";
	public JumperHUD? HUD;
	public JumperLSD? LSD;
	public StarGateKeyBoard? KBDI;
	public CSoundPatch? EngineSound, HoverSound;
	public Dictionary<string, bool> SoundsOn = new();
	public double NextUse;
	public bool Cloaked;
	public Entity? CurrentCloak;

	/// <summary>The file level part of cl_init.lua, run once per world.</summary>
	public static void Load( GmodWorld w )
	{
		w.Enter();
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "entity_ships_cat" ) ?? Category;
		PrintName = SGLanguage.GetMessage( "entity_jumper" ) ?? "Puddle Jumper";
		// end

		// if (StarGate==nil or StarGate.KeyBoard==nil or StarGate.KeyBoard.New==nil) then return end

		//########## Keybinder stuff
		KBD = new StarGateKeyBoard().New( "PuddleJumper" );

		//Navigation
		KBD.SetDefaultKey( "FWD", StarGateKeyBoard.BINDS.GetValueOrDefault( "+forward" ) ?? "W" ); // Forward
		KBD.SetDefaultKey( "LEFT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+moveleft" ) ?? "A" ); // Strafe Left
		KBD.SetDefaultKey( "RIGHT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+moveright" ) ?? "D" ); // Strafe Right
		KBD.SetDefaultKey( "BACK", StarGateKeyBoard.BINDS.GetValueOrDefault( "+back" ) ?? "S" ); // Go backwards
		KBD.SetDefaultKey( "UP", StarGateKeyBoard.BINDS.GetValueOrDefault( "+jump" ) ?? "SPACE" ); // Strafe Up
		KBD.SetDefaultKey( "DOWN", StarGateKeyBoard.BINDS.GetValueOrDefault( "+duck" ) ?? "CTRL" ); // Strafe Down
		KBD.SetDefaultKey( "SPD", StarGateKeyBoard.BINDS.GetValueOrDefault( "+speed" ) ?? "SHIFT" ); //  Drive Pods

		//Roll
		KBD.SetDefaultKey( "RL", "MWHEELDOWN" ); // Roll left
		KBD.SetDefaultKey( "RR", "MWHEELUP" ); // Roll right
		KBD.SetDefaultKey( "RROLL", "MOUSE3" ); // Reset Roll

		//Attack
		KBD.SetDefaultKey( "FIRE", StarGateKeyBoard.BINDS.GetValueOrDefault( "+attack" ) ?? "MOUSE1" ); // Fire Drones
		KBD.SetDefaultKey( "TRACK", StarGateKeyBoard.BINDS.GetValueOrDefault( "+attack2" ) ?? "MOUSE2" ); // Lock target on drones

		//Special Actions
		KBD.SetDefaultKey( "RROLL", "MOUSE3" ); // Reset roll
		KBD.SetDefaultKey( "CLOAK", "ALT" ); // Toggle Cloaking
		KBD.SetDefaultKey( "DHD", "R" ); // DHD
		KBD.SetDefaultKey( "HIDEHUD", "H" ); // Hide the pilot's HUD
		KBD.SetDefaultKey( "HIDELSD", "L" ); // Hide the pilot's HUD
		KBD.SetDefaultKey( "BOOM", "BACKSPACE" ); // Selfdestruct
		KBD.SetDefaultKey( "DOOR", "2" ); // Rear Door
		KBD.SetDefaultKey( "WEPPODS", "Q" ); // Weapon Pods
		KBD.SetDefaultKey( "LIGHT", "F" ); // Flashlight
		KBD.SetDefaultKey( "SHIELD", "G" ); // Shields
		KBD.SetDefaultKey( "HOVER", "T" ); // Hover
		KBD.SetDefaultKey( "AUTOPILOT", "3" ); // AutoPilot

		//View
		KBD.SetDefaultKey( "VIEW", "1" ); // Toggle FirstPerson View
		KBD.SetDefaultKey( "Z+", "UPARROW" ); // Change the zoom in
		KBD.SetDefaultKey( "Z-", "DOWNARROW" ); // Change the zoom out
		KBD.SetDefaultKey( "A+", "LEFTARROW" ); // View Go up
		KBD.SetDefaultKey( "A-", "RIGHTARROW" ); // View go down

		KBD.SetDefaultKey( "EXIT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+use" ) ?? "E" );

		w.Register( "puddle_jumper#cl", () => new PuddleJumperCl() );

		JumperVgui.Register(); // lua/stargate/vgui/jumper.lua

		hook.Add( "CalcView", "JumperCalcView", a => JumperCalcView( (Entity)a[0]!, (Vec3)a[1]!, (Ang)a[2]!, Convert.ToDouble( a[3] ) ) );
		usermessage.Hook( "JumperCloakData", GetCloakData );
		usermessage.Hook( "jumperData", SetData );
	}

	//############# Sent Code ################--

	public override void Initialize()
	{
		// ENT.Sounds (the table is on the class in the Lua)
		Sounds = new SoundTable { Engine = Sound( "jumper/JumperEngineLoop.wav" ), Hover = Sound( "jumper/JumperHoverLoop.wav" ) };

		Emitter = Wire.Gmod.Gmod.ParticleEmitter( GetPos() );
		//self:SetShouldDrawInViewMode(true);
		Vehicle = "PuddleJumper";
		CreateHUD();
		UpdateHUD();

		KBDI = KBDI ?? KBD.CreateInstance( this );
		EngineSound = EngineSound ?? CreateSound( this, Sounds.Engine );
		HoverSound = HoverSound ?? CreateSound( this, Sounds.Hover );
		SoundsOn = new(); // Stores whether the Hover or Engine sound is on or off

		NextUse = CurTime();
		JDataSelf = new();
		CloakDataSelf = new();
	}

	public void UpdateJData()
	{
		if ( JData.Entity != this ) return;
		JDataSelf.Drones = JData.Drones;
		JDataSelf.Pods = JData.Pods;
		JDataSelf.CantCloak = JData.CantCloak;
		JDataSelf.Cloaked = JData.Cloaked;
		JDataSelf.CanShield = JData.CanShield;
		JDataSelf.CanShoot = JData.CanShoot;
		JDataSelf.Health = JData.Health;
		JDataSelf.Engine = JData.Engine;
		JDataSelf.Inflight = JData.Inflight;
	}

	public void CreateHUD()
	{
		if ( !(HUD != null && HUD.IsValid()) )
		{
			if ( HUD != null ) HUD.Remove(); // Delete invalid but existant previous HUD
			HUD = (JumperHUD)vgui.Create( "JumperHUD" ); // Player/Passenger indicator
			//self.HUD:SetParent(self);
		}
		if ( !(LSD != null && LSD.IsValid()) )
		{
			if ( LSD != null ) LSD.Remove();
			LSD = (JumperLSD)vgui.Create( "JumperLSD" );
		}
	}

	public void UpdateHUD()
	{
		//if not self.HUD:GetParent() == self then return end;
		if ( HUD != null && HUD.Active )
		{
			HUD.Data.CantCloak = JDataSelf.CantCloak;
			HUD.Data.CanShoot = JDataSelf.CanShoot;
			HUD.Data.CanShield = JDataSelf.CanShield;
			HUD.Data.Cloaked = JDataSelf.Cloaked;
			HUD.Data.Engine = JDataSelf.Engine;
			HUD.Data.Drones = JDataSelf.Drones;
			HUD.Data.Health = JDataSelf.Health;
		}
	}

	//################# Calculate the players view @RononDex
	static CalcViewTable? JumperCalcView( Entity Player, Vec3 Origin, Ang Angles, double FieldOfView )
	{
		var view = new CalcViewTable();
		var p = LocalPlayer();
		var jumper = p.GetNetworkedEntity( "jumper", null );
		var passJumper = p.GetNetworkedEntity( "JumperSeat", null );
		var Passenger = p.GetNetworkedBool( "JumperPassenger", false );
		if ( IsValid( jumper ) && p.GetNetworkedBool( "isFlyingjumper", false ) )
		{
			var self = jumper!;
			if ( !View.FirstPerson )
			{
				var pos = self.GetPos() + self.GetUp() * View.Angle - p.GetAimVector() * View.Distance;
				var face = ((self.GetPos() + Vector( 0, 0, 100 )) - pos).Angle();
				view.origin = pos;
				view.angles = face;
				view.fov = null;
			}
			else
			{
				var pos = self.GetPos() + self.GetForward() * 75 + self.GetUp() * 25;
				var angle = self.GetAngles();
				view.origin = pos;
				view.angles = angle;
				view.fov = FieldOfView + 20;
			}
			return view;
		}
		else if ( Passenger )
		{
			if ( IsValid( passJumper ) )
			{
				if ( passJumper!.GetThirdPersonMode() )
				{
					var pos = passJumper.GetPos() + passJumper.GetUp() * View.Angle - p.GetAimVector() * View.Distance;
					var face = ((passJumper.GetPos() + Vector( 0, 0, 100 )) - pos).Angle();
					view.origin = pos;
					view.angles = face;
					view.fov = null;
					return view;
				}
			}
		}
		return null;
	}

	public override void OnRemove()
	{
		EngineSound!.Stop();
		HoverSound!.Stop();
		HUD!.Remove();
		LSD!.Remove();
	}

	static void GetCloakData( UserMessage um )
	{
		CloakData.Entity = um.ReadEntity();
		CloakData.Pods = um.ReadBool();
		CloakData.Door = um.ReadBool();
		CloakData.BulkHead = um.ReadBool();
		CloakData.WepPods = um.ReadBool();
		CloakData.Cloaked = um.ReadBool();
	}

	public void UpdateCloakData()
	{
		if ( CloakData.Entity != this ) return;
		CloakDataSelf.Pods = CloakData.Pods;
		CloakDataSelf.Door = CloakData.Door;
		CloakDataSelf.BulkHead = CloakData.BulkHead;
		CloakDataSelf.WepPods = CloakData.WepPods;
		CloakDataSelf.Cloaked = CloakData.Cloaked;
	}

	static void SetData( UserMessage um ) //############# Recieve Data from the Server @RononDex
	{
		JData.Entity = um.ReadEntity();
		JData.Drones = um.ReadShort();
		JData.Pods = um.ReadBool();
		JData.CantCloak = um.ReadBool();
		JData.Cloaked = um.ReadBool();
		JData.CanShield = um.ReadBool();
		JData.CanShoot = um.ReadBool();
		JData.Health = um.ReadShort();
		JData.Engine = um.ReadBool();
		JData.Inflight = um.ReadBool();
	}

	static double num = 3.3;
	static double y = ScrH() / 4 * num;

	// fx:ToggleJumperWeps(b) / ToggleJumperDoor(b) / ToggleJumperPods(b) of the cloak entity (cloaking.lua, not ported: a function the entity table carries)
	internal static void FxCall( Entity fx, string fn, bool b )
	{
		if ( fx[fn] is Action<Entity, bool> a ) a( fx, b );
	}

	public override bool Think() //#########################  Overly complex think function @ RononDex,LightDemon,aVoN
	{
		var p = LocalPlayer();
		var Jumper = p.GetNWEntity( "jumper" );
		var IsInJumper = (Jumper == this); // Is this "LocalPlayer" in/out jumper?
		var IsDriver = p.GetNWBool( "isFlyingjumper", false ) && IsInJumper;
		var Inflight = GetNetworkedBool( "JumperInflight", false );
		var HasDriver = IsDriver;
		var Passenger = p.GetNetworkedBool( "JumperPassenger", false );
		var passJumper = p.GetNetworkedEntity( "JumperPassenger", null );
		var jumperSeat = p.GetNetworkedEntity( "JumperSeat", null );
		Cloaked = GetNetworkedBool( "Cloaked", false );

		if ( CloakData.Cloaked && IsValid( CurrentCloak ) )
		{
			UpdateCloakData();
			var fx = CurrentCloak!;
			if ( Inflight )
			{
				if ( IsDriver )
				{
					if ( p.KeyDown( Vehicle, "SPD" ) )
					{
						if ( CloakData.WepPods && CloakData.Pods )
						{
							FxCall( fx, "ToggleJumperWeps", false );
						}
						if ( CloakData.Door )
						{
							FxCall( fx, "ToggleJumperDoor", false );
						}
						FxCall( fx, "ToggleJumperPods", false );
					}

					if ( !CloakData.Pods )
					{
						if ( p.KeyDown( Vehicle, "DOOR" ) )
						{
							FxCall( fx, "ToggleJumperDoor", false );
						}
					}
					else
					{
						if ( p.KeyDown( Vehicle, "WEPPODS" ) )
						{
							FxCall( fx, "ToggleJumperWeps", false );
						}
					}
				}
			}
		}

		if ( IsDriver && IsInJumper )
		{
			if ( HUD != null && HUD.IsValid() )
			{
				if ( HUD.Active )
				{
					UpdateHUD();
				}
			}
			else if ( HUD == null || LSD == null )
			{
				CreateHUD();
			}
			if ( !LSD!.Active )
			{
				if ( View.FirstPerson )
				{
					LSD.Activate();
				}
			}
		}

		UpdateJData();

		//###################### View Changers @ RononDex
		if ( HasDriver )
		{
			if ( p.KeyDown( Vehicle, "Z+" ) ) //In
			{
				View.Distance = Math.Clamp( View.Distance - 5, 200, 2000 ); //Can only go between 200 and 2000
			}
			else if ( p.KeyDown( Vehicle, "Z-" ) ) //Out
			{
				View.Distance = Math.Clamp( View.Distance + 5, 200, 2000 );
			}

			if ( p.KeyDown( Vehicle, "A-" ) ) //Down
			{
				View.Angle = Math.Clamp( View.Angle - 5, -1000, 1000 );
			}
			else if ( p.KeyDown( Vehicle, "A+" ) ) //Up
			{
				View.Angle = Math.Clamp( View.Angle + 5, -1000, 1000 );
			}

			if ( p.KeyDown( Vehicle, "VIEW" ) )
			{
				if ( NextUse < CurTime() )
				{
					if ( View.FirstPerson )
					{
						View.FirstPerson = false;
						LSD!.Deactivate();
					}
					else
					{
						View.FirstPerson = true;
						if ( LSD != null && LSD.IsValid() )
						{
							LSD.Activate();
						}
					}
					NextUse = CurTime() + 1;
				}
			}

			if ( p.KeyDown( Vehicle, "HIDEHUD" ) )
			{
				if ( NextUse < CurTime() )
				{
					if ( View.HideHud )
					{
						View.HideHud = false;
					}
					else
					{
						View.HideHud = true;
					}
					NextUse = CurTime() + 1;
				}
			}

			if ( p.KeyDown( Vehicle, "HIDELSD" ) )
			{
				if ( NextUse < CurTime() )
				{
					if ( View.HideLSD )
					{
						View.HideLSD = false;
					}
					else
					{
						View.HideLSD = true;
					}
					NextUse = CurTime() + 1;
				}
			}
		}

		//######## Draw the effects and activate keyboard
		if ( HasDriver )
		{
			KBDI!.SetActive( true );
			if ( JDataSelf.Pods )
			{
				if ( !JDataSelf.Cloaked )
				{
					JumperEffects( true );
				}
				else
				{
					JumperEffects( false );
				}
				if ( JDataSelf.CantCloak )
				{
					Smoke( true );
				}
				else
				{
					Smoke( false );
				}
			}
		}
		else
		{
			KBDI!.SetActive( false );
		}

		//######### Handle engine sound. If we are cloaked, there won't be ANY sound. Also the ability to run this clientside makes it easy to add DopplerEffects
		if ( HasDriver )
		{
			// Normal behaviour for Pilot or people who stand outside while the jumper is not cloaked
			if ( IsInJumper )
			{
				StartClientsideSound( "Hover" );
				if ( JDataSelf.Pods )
				{
					StartClientsideSound( "Engine" );
				}
				else
				{
					StopClientsideSound( "Engine" );
				}
			}
			else if ( JDataSelf.Cloaked )
			{
				// Cloak = don't play any sounds to players not in the jumper!
				StopClientsideSound( "Hover" );
				StopClientsideSound( "Engine" );
			}

			//#########  Now add Pitch etc
			var velo = GetVelocity();
			var pitch = GetVelocity().Length;
			double doppler = 0;
			// For the Doppler-Effect!
			if ( !IsInJumper )
			{
				// Does the jumper fly to the player or away from him?
				var dir = (p.GetPos() - GetPos());
				doppler = velo.Dot( dir ) / (150 * dir.Length);
			}
			if ( SoundsOn.GetValueOrDefault( "Hover" ) )
			{
				HoverSound!.ChangePitch( Math.Clamp( 80 + pitch / 20, 100, 120 ) + doppler, 0 );
			}
			if ( SoundsOn.GetValueOrDefault( "Engine" ) )
			{
				EngineSound!.ChangePitch( Math.Clamp( 60 + pitch / 25, 75, 100 ) + doppler, 0 );
			}
		}
		else
		{
			StopClientsideSound( "Hover" );
			StopClientsideSound( "Engine" );
		}

		//####### HUD movement and activation
		if ( HUD != null && HUD.IsValid() )
		{
			if ( Jumper == this )
			{
				if ( HasDriver )
				{
					if ( View.HideHud )
					{
						HUD.Deactivate();
					}
					else
					{
						HUD.Activate();
					}
					if ( View.FirstPerson )
					{
						num = math.Approach( num, 2.65, 0.025 );
					}
					else
					{
						num = math.Approach( num, 3.3, 0.025 );
					}
					if ( View.FirstPerson )
					{
						if ( View.HideLSD )
						{
							LSD!.Deactivate();
						}
						else
						{
							LSD!.Activate();
						}
					}
					y = ScrH() / 4 * num;
					// self.HUD:SetPos(x,y): x is no local of this file and the global x is nil, so GMod raises "number expected, got nil" here (last statement of the branch): the HUD never moves. Kept: no call.
				}
				else
				{
					HUD.Deactivate();
					LSD!.Deactivate();
				}
			}
		}
		return true;
	}

	//################# Starts a sound clientside @aVoN
	public void StartClientsideSound( string mode )
	{
		if ( !SoundsOn.GetValueOrDefault( mode ) )
		{
			if ( mode == "Hover" )
			{
				HoverSound!.Stop();
				HoverSound.SetSoundLevel( 70 );
				HoverSound.PlayEx( 0.2, 100 );
			}
			else if ( mode == "Engine" )
			{
				EngineSound!.SetSoundLevel( 40 );
				EngineSound.PlayEx( 0.8, 100 );
				EngineSound.ChangePitch( 0, 0 );
			}
			SoundsOn[mode] = true;
		}
	}

	//################# Stops a sound clientside @aVoN
	public void StopClientsideSound( string mode )
	{
		if ( SoundsOn.GetValueOrDefault( mode ) )
		{
			if ( mode == "Hover" )
			{
				HoverSound!.FadeOut( 2 );
			}
			else if ( mode == "Engine" )
			{
				EngineSound!.FadeOut( 2 );
			}
			SoundsOn.Remove( mode );
		}
	}

	static readonly string[] ATTACHMENTS = { "epodleft", "epodright" };
	static readonly Vec3 UP = Vector( 0, 0, 50 ); // Smoke always moves up

	//################ Add smoke effect @ RononDex
	public void Smoke( bool b )
	{
		var p = LocalPlayer();
		var jumper = p.GetNetworkedEntity( "jumper", null );

		if ( b && (jumper != null && jumper.IsValid() && jumper == this) )
		{
			var fwd = GetForward();
			var vel = GetVelocity();
			var roll = math.Rand( -90, 90 );

			var data = GetAttachment( LookupAttachment( "epodright" ) );
			if ( data == null ) return; // Old or no valid model - Don't draw!
			var pos = data.Pos;

			var particle = Emitter.Add( "effects/blood2", pos );
			particle.SetVelocity( vel - fwd * 500 + UP );
			particle.SetDieTime( 0.6 );
			particle.SetStartAlpha( 200 );
			particle.SetEndAlpha( 0 );
			particle.SetStartSize( 15 );
			particle.SetEndSize( 20 );
			particle.SetColor( 40, 40, 40 );
			particle.SetRoll( roll );

			//self.Emitter:Finish()
		}
	}

	//############## Add engine pod effects(Lights, sprites etc) @ RononDex
	public void JumperEffects( bool b )
	{
		var p = LocalPlayer();
		var jumper = p.GetNWEntity( "jumper" );

		if ( b && (jumper != null && jumper.IsValid() && jumper == this) )
		{
			var FWD = GetForward();
			var vel = GetVelocity();
			//	local roll = math.Rand(-90,90);
			var roll = math.Rand( -45, 45 );
			var id = EntIndex();
			var normal = (GetForward() * -1).GetNormalized();

			// for k,v in pairs(ATTACHMENTS): k is the 1 based index
			for ( var k = 1; k <= ATTACHMENTS.Length; k++ )
			{
				var v = ATTACHMENTS[k - 1];
				var data = GetAttachment( LookupAttachment( v ) );
				if ( data == null ) return; // Old or no valid model - Don't draw!
				var pos = data.Pos;

				// Blue core
				if ( StarGate.VisualsShips( "cl_jumper_sprites" ) )
				{
					var particle = Emitter.Add( "sprites/bluecore", pos + FWD * -21 );
					particle.SetVelocity( vel - FWD * 500 );
					particle.SetDieTime( 0.025 );
					particle.SetStartAlpha( 150 );
					particle.SetEndAlpha( 150 );
					particle.SetStartSize( 22.5 );
					particle.SetEndSize( 22.5 );
					particle.SetColor( 255, 255, 255 );
					particle.SetRoll( roll );
				}

				// Heatwave
				if ( StarGate.VisualsShips( "cl_jumper_heatwave" ) )
				{
					var heatwv = Emitter.Add( "sprites/heatwave", pos + FWD * -15 );
					heatwv.SetVelocity( normal * 2 );
					heatwv.SetDieTime( 0.1 );
					heatwv.SetStartAlpha( 255 );
					heatwv.SetEndAlpha( 255 );
					heatwv.SetStartSize( 35 );
					heatwv.SetEndSize( 20 );
					heatwv.SetColor( 255, 255, 255 );
					heatwv.SetRoll( roll );
				}

				// Light from the engine
				if ( StarGate.VisualsShips( "cl_jumper_dynlights" ) )
				{
					var dynlight = DynamicLight( id + 4096 * k );
					dynlight.Pos = pos + FWD * -25;
					dynlight.Brightness = 5;
					dynlight.Size = 334;
					dynlight.Decay = 1024;
					dynlight.R = 124;
					dynlight.G = 205;
					dynlight.B = 235;
					dynlight.DieTime = CurTime() + 1;
				}
			}
			//self.Emitter:Finish();
		}
	}
}
