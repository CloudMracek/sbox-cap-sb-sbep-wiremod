using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Ships;

/// <summary>lua/entities/sg_vehicle_shuttle.lua: the CLIENT block (keybinder "Shuttle", engine and boost effects, HUD). ENT.Base = "sg_vehicle_base".</summary>
public class SgVehicleShuttleCl : SgVehicleBaseCl
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public static string Category = "Stargate Carter Addon Pack: Ships";
	public static string PrintName = "Destiny Shuttle";

	public double EntHealth = 2000; // ENT.EntHealth = 2000 (shared)

	// local KBD: a file local of the client's Lua state, so one per world (a static was shared by every world)
	static StarGateKeyBoard KBD { get => (StarGateKeyBoard)GmodWorld.Current.Wire.Globals["sg_vehicle_shuttle#cl.KBD"]; set => GmodWorld.Current.Wire.Globals["sg_vehicle_shuttle#cl.KBD"] = value; }

	/// <summary>self.KBD of the entity.</summary>
	public StarGateKeyBoard? KBDI;

	/// <summary>The file level part of the client block, run once per world.</summary>
	public static void Load( GmodWorld w )
	{
		w.Enter();
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "entity_ships_cat" ) ?? Category;
		PrintName = SGLanguage.GetMessage( "entity_dest_shuttle" ) ?? PrintName;
		// end
		// ENT.RenderGroup = RENDERGROUP_BOTH   (GAP: RenderGroup is not modelled)

		// if (StarGate==nil or StarGate.KeyBoard==nil or StarGate.KeyBoard.New==nil) then return end

		//########## Keybinder stuff
		KBD = new StarGateKeyBoard().New( "Shuttle" );
		//Navigation
		KBD.SetDefaultKey( "FWD", StarGateKeyBoard.BINDS.GetValueOrDefault( "+forward" ) ?? "W" ); // Forward
		KBD.SetDefaultKey( "SPD", StarGateKeyBoard.BINDS.GetValueOrDefault( "+speed" ) ?? "SHIFT" ); //  Boost
		KBD.SetDefaultKey( "UP", StarGateKeyBoard.BINDS.GetValueOrDefault( "+jump" ) ?? "SPACE" );
		KBD.SetDefaultKey( "DOWN", StarGateKeyBoard.BINDS.GetValueOrDefault( "+duck" ) ?? "CTRL" );
		KBD.SetDefaultKey( "LEFT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+moveleft" ) ?? "A" );
		KBD.SetDefaultKey( "RIGHT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+moveright" ) ?? "D" );
		//Attack
		KBD.SetDefaultKey( "FIRE", StarGateKeyBoard.BINDS.GetValueOrDefault( "+attack" ) ?? "MOUSE1" );
		//View
		KBD.SetDefaultKey( "Z+", "UPARROW" );
		KBD.SetDefaultKey( "Z-", "DOWNARROW" );
		KBD.SetDefaultKey( "A+", "LEFTARROW" );
		KBD.SetDefaultKey( "A-", "RIGHTARROW" );
		//Special Actions
		KBD.SetDefaultKey( "SHIELD", "ALT" );

		KBD.SetDefaultKey( "BOOM", "BACKSPACE" );
		KBD.SetDefaultKey( "EXIT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+use" ) ?? "E" );

		w.Register( "sg_vehicle_shuttle#cl", () => new SgVehicleShuttleCl() );

		usermessage.Hook( "ShuttleData", SetData );
		hook.Add( "HUDPaint", "ShuttleHUD", a => { PrintHUD(); return null; } );
	}

	public SgVehicleShuttleCl()
	{
		// ENT.Sounds = { Engine = Sound("f302/f302_Engine.wav") }
		EngineSoundPath = Sound( "f302/f302_Engine.wav" );
	}

	public override void Initialize()
	{
		base.Initialize();
		Dist = -1150;
		UDist = 400;
		KBDI = KBDI ?? KBD.CreateInstance( this );
		Vehicle = "Shuttle";
	}

	public void Effects()
	{
		var pos = new Vec3[5];
		pos[1] = GetPos() + GetForward() * -390 + GetUp() * 40 + GetRight() * 270;
		pos[2] = GetPos() + GetForward() * -390 + GetUp() * 67.5 + GetRight() * 190;
		pos[3] = GetPos() + GetForward() * -390 + GetUp() * 40 + GetRight() * -270;
		pos[4] = GetPos() + GetForward() * -390 + GetUp() * 67.5 + GetRight() * -190;

		var p = LocalPlayer();
		var Shuttle = p.GetNetworkedEntity( "ScriptedVehicle", null );
		var roll = math.Rand( -90, 90 );
		var normal = (GetForward() * -1).GetNormalized();

		if ( Shuttle != null && IsValid( Shuttle ) && Shuttle == this )
		{
			for ( var i = 1; i <= 4; i++ )
			{
				if ( p.KeyDown( "Shuttle", "FWD" ) )
				{
					if ( StarGate.VisualsShips( "cl_shuttle_heatwave" ) )
					{
						var fx = FXEmitter.Add( "sprites/heatwave", pos[i] );
						fx.SetVelocity( normal * 2 );
						fx.SetDieTime( 0.2 );
						fx.SetStartAlpha( 255 );
						fx.SetEndAlpha( 255 );
						fx.SetStartSize( 90 );
						fx.SetEndSize( 50 );
						fx.SetColor( 255, 255, 255 );
						fx.SetRoll( roll );
					}

					if ( StarGate.VisualsShips( "cl_shuttle_sprites" ) )
					{
						var fx2 = FXEmitter.Add( "sprites/orangecore1", pos[i] );
						fx2.SetVelocity( normal * 2 );
						fx2.SetDieTime( 0.02 );
						fx2.SetStartAlpha( 255 );
						fx2.SetEndAlpha( 255 );
						fx2.SetStartSize( 60 );
						fx2.SetEndSize( 35 );
						fx2.SetColor( math.Rand( 200, 255 ), math.Rand( 200, 255 ), 165 );
						fx2.SetRoll( roll );
					}
				}
			}
		}
		//self.FXEmitter:Finish()
	}

	public void BoostFX()
	{
		var pos = new Vec3[5];
		pos[1] = GetPos() + GetRight() * 365 + GetForward() * -390 + GetUp() * 20;
		pos[2] = GetPos() + GetRight() * -365 + GetForward() * -390 + GetUp() * 20;
		pos[3] = GetPos() + GetRight() * 430 + GetForward() * -390;
		pos[4] = GetPos() + GetRight() * -430 + GetForward() * -390;

		var normal = (GetForward() * -1).GetNormalized();
		var roll = math.Rand( -90, 90 );
		var p = LocalPlayer();
		var Shuttle = p.GetNetworkedEntity( "ScriptedVehicle", null );

		if ( p.KeyDown( "Shuttle", "SPD" ) && p.KeyDown( "Shuttle", "FWD" ) && (Shuttle != null && IsValid( Shuttle ) && Shuttle == this) )
		{
			var vel = Shuttle.GetVelocity();
			for ( var i = 1; i <= 4; i++ )
			{
				if ( StarGate.VisualsShips( "cl_shuttle_sprites" ) )
				{
					var aftbrn = FXEmitter.Add( "sprites/orangecore1", pos[i] );
					aftbrn.SetVelocity( normal * 2 );
					aftbrn.SetDieTime( 0.05 );
					aftbrn.SetStartAlpha( 255 );
					aftbrn.SetEndAlpha( 100 );
					aftbrn.SetStartSize( 40 );
					aftbrn.SetEndSize( 13.5 );
					aftbrn.SetColor( math.Rand( 220, 255 ), math.Rand( 220, 255 ), 155 );
					aftbrn.SetRoll( roll );
				}

				if ( StarGate.VisualsShips( "cl_shuttle_heatwave" ) )
				{
					var heatwv = FXEmitter.Add( "sprites/heatwave", pos[i] );
					heatwv.SetVelocity( normal * 2 );
					heatwv.SetDieTime( 0.2 );
					heatwv.SetStartAlpha( 255 );
					heatwv.SetEndAlpha( 255 );
					heatwv.SetStartSize( 50 );
					heatwv.SetEndSize( 18 );
					heatwv.SetColor( 255, 255, 255 );
					heatwv.SetRoll( roll );
				}
			}
		}
	}

	public override void Draw()
	{
		var p = LocalPlayer();

		base.Draw();

		if ( p.KeyDown( "Shuttle", "FWD" ) )
		{
			Effects();
		}

		if ( p.KeyDown( "Shuttle", "SPD" ) )
		{
			BoostFX();
		}
	}

	//######## Mainly Keyboard stuff @RononDex
	public override bool Think()
	{
		base.Think();

		var p = LocalPlayer();
		var Shuttle = p.GetNetworkedEntity( "ScriptedVehicle", null );

		if ( Shuttle != null && Shuttle == this && IsValid( Shuttle ) )
		{
			KBDI!.SetActive( true );
		}
		else
		{
			KBDI!.SetActive( false );
		}

		if ( Shuttle != null && Shuttle == this && IsValid( Shuttle ) )
		{
			if ( p.KeyDown( "Shuttle", "Z+" ) )
			{
				Dist = Dist - 5;
			}
			else if ( p.KeyDown( "Shuttle", "Z-" ) )
			{
				Dist = Dist + 5;
			}

			if ( p.KeyDown( "Shuttle", "A+" ) )
			{
				UDist = UDist + 5;
			}
			else if ( p.KeyDown( "Shuttle", "A-" ) )
			{
				UDist = UDist - 5;
			}
		}
		return false;
	}

	static void SetData( UserMessage um ) //############# Recieve data from init@RononDex
	{
		LocalPlayer()["Shield"] = um.ReadShort();
	}

	//########### All HUD Related stuff is below @ RononDex
	// local hudpos = { healthw = ScrW()/10*1.5, healthh = ScrH()/10*2, shieldw = ScrW()/10*1.5, shieldh = ScrH()/10*3 }
	public static void PrintHUD()
	{
		var hudpos = new { healthw = (ScrW() / 10 * 1.5), healthh = (ScrH() / 10 * 2), shieldw = (ScrW() / 10 * 1.5), shieldh = (ScrH() / 10 * 3) };

		var p = LocalPlayer();
		var self = p.GetNetworkedEntity( "ScriptedVehicle", null );
		var shuttle = p.GetNetworkedEntity( "Shuttle" );
		if ( IsValid( self ) )
		{
			if ( IsValid( shuttle ) && shuttle == self )
			{
				var health = math.Round( shuttle!.GetNWInt( "health" ) / ((SgVehicleShuttleCl)shuttle).EntHealth * 100 ); // test fix

				draw.WordBox( 8, hudpos.healthw, hudpos.healthh, "Hull: " + health + "%", "ScoreboardText", Color( 50, 50, 75, 100 ), Color( 255, 255, 255, 255 ) );
				draw.WordBox( 8, hudpos.shieldw, hudpos.shieldh, "Shield: " + self!.GetNWInt( "shield", 100 ) + "%", "ScoreboardText", Color( 50, 50, 75, 100 ), Color( 255, 255, 255, 255 ) );
			}
		}
	}
}
