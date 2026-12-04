using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>
/// lua/entities/naquadah_bomb.lua (PyroSpirit, Madman1991, Madman07): the Gate Buster / Goa'uld bomb with the code window. Detonate creates a gate_nuke,
/// which is not translated yet (docs/cap-line-ledger.md): the Lua call is written beside the guard.
/// </summary>
public class NaquadahBomb : Entity
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// Use the Stargate addon to add LS, RD and Wire support to this entity
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public bool HasWire = true;

	public override string? Type => "anim";
	public string Base = "base_anim";

	public string PrintName = "Naquadah Bomb";
	public string Author = "PyroSpirit and Madman1991 and Madman07";
	public string Contact = "forums.facepunchstudios.com";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// ENT.detonationCode = 1 (a number until Setup writes the code, so a code string never equals it)
	public object? detonationCode = 1;
	public object? abortCode;
	public double chargeTime = 4;
	public double yield = 100;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end
	// AddCSLuaFile()

	public Dictionary<string, string> SoundPaths = new()
	{
		["charge_start"] = "weapons/overloader_charge.wav",
		//["charge_ambient"] = "dakara/dakara_background.wav",
		["code_accepted"] = "buttons/button9.wav",
		["code_rejected"] = "buttons/button8.wav",
	};

	public Dictionary<string, object?> Sounds = new();

	public double charge;
	// self.charging is never written by the Lua, only read by Setup and TriggerInput
	public bool charging;
	public bool malfunctioned;
	public Entity? Cart;

	public override void Initialize()
	{
		// Bomb starts disarmed
		SetNetworkedInt( "State", 1 ); //  1 = Idle ,  2 = Armed,  3 = Charging
		charge = 0;

		// Set up physics for entity
		var thisPhysics = GetPhysicsObject();

		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		// Set up wire inputs and outputs
		if ( HasWire )
		{
			CreateWireInputs( "Detonate", "Abort", "Detonation Code [STRING]", "Abort Code [STRING]", "Time to Destruct" );
			CreateWireOutputs( "Charging", "Charge", "Countdown Timer" );
		}

		//self.Sounds["ambient"] = CreateSound(self.Entity, self.SoundPaths["charge_ambient"])
	}

	public bool Setup( object? detonationCode, object? abortCode, double yield, double chargeTime, bool hud, bool cart, Entity? p )
	{
		if ( charging ) return false;

		//DebugMsg("Setup detCode: "..tostring(detonationCode).." Abort: "..tostring(abortCode).."\n")
		this.detonationCode = detonationCode ?? "1";
		this.abortCode = abortCode ?? "2";
		this.yield = math.Clamp( yield, 10, 100 );
		this.chargeTime = math.max( chargeTime, 10 );

		if ( HasWire )
		{
			SetWire( "Charging", 0 );
			SetWire( "Charge", 0 );
			SetWire( "Countdown Timer", 0 );
		}

		SetNWBool( "Hud", hud );
		if ( cart && !IsValid( Cart ) )
		{
			if ( GetModel() == "models/markjaw/gate_buster.mdl" )
			{
				var ent = ents.Create( "prop_physics" );
				ent.SetModel( "models/MarkJaw/gate_buster_cart.mdl" );
				ent.SetAngles( GetAngles() );
				ent.SetPos( GetPos() - new Vec3( 0, 0, 25 ) );
				ent.Spawn();
				ent.Activate();
				constraint.Weld( this, ent, 0, 0, 0, true );
				Cart = ent;
				// if CPPI and IsValid(p) and ent.CPPISetOwner then ent:CPPISetOwner(p) end  (GAP: CPPI only records the owner)
				if ( IsValid( p ) ) ent.Owner = p;
			}
		}

		return true;
	}

	public override void TriggerInput( string inputName, object? inputValue )
	{
		//if(self.malfunctioning ~= true) then
		var v = Convert.ToDouble( inputValue ?? 0 );
		if ( inputName == "Detonate" && v >= 1 )
		{
			StartDetonation( GetWire( "Detonation Code", "" ) );
		}
		else if ( inputName == "Abort" && v >= 1 )
		{
			AbortDetonation( GetWire( "Abort Code", "" ) );
		}
		else if ( !charging && inputName == "Time to Destruct" && v >= 1 )
		{
			chargeTime = math.max( v, 10 );
		}
		// end
	}

	public bool StartDetonation( object? code = null )
	{
		if ( GetNetworkedInt( "State", 1 ) == 3 )
		{
			return true;
		}

		if ( !IsDetonationCode( code ) )
		{
			return false;
		}

		SetNWInt( "State", 3 );

		if ( HasWire )
		{
			SetWire( "Charging", 1 );
		}

		EmitSound( SoundPaths["charge_start"] );
		//self.Sounds["ambient"]:Play()

		return true;
	}

	public bool AbortDetonation( object? code = null )
	{
		if ( GetNWInt( "State", 1 ) != 3 )
		{
			return true;
		}

		if ( !IsAbortCode( code ) )
		{
			return false;
		}

		//if(not self.malfunctioning) then
		SetNWInt( "State", 2 );
		charge = 0;
		SetNetworkedInt( "BombOverlayTime", 0 );

		if ( HasWire )
		{
			SetWire( "Charging", 0 );
			SetWire( "Charge", charge );
			SetWire( "Countdown Timer", 0 );
		}

		StopSound( SoundPaths["charge_start"] );
		//self.Sounds["ambient"]:Stop()

		return true;
		//end
	}

	public bool IsDetonationCode( object? code )
	{
		if ( Equals( code, detonationCode ) )
		{
			EmitSound( SoundPaths["code_accepted"] );
			return true;
		}
		else
		{
			EmitSound( SoundPaths["code_rejected"] );
			return false;
		}
	}

	public bool IsAbortCode( object? code )
	{
		if ( Equals( code, abortCode ) )
		{
			EmitSound( SoundPaths["code_accepted"] );
			return true;
		}
		else
		{
			EmitSound( SoundPaths["code_rejected"] );
			return false;
		}
	}

	// Make local to avoid overriding any identically named functions in other scripts
	static void ReceiveDetonationCommand( Entity Player, string command, string[] args )
	{
		if ( args.Length < 1 ) return;
		var bomb = ents.GetByIndex( (int)tonumber( args[0] ) );

		//DebugMsg("naquadah_bomb: Received Detonation Code: "..args[2].."\n")
		if ( IsValid( bomb ) && bomb is NaquadahBomb b )
		{
			b.StartDetonation( args.Length > 1 ? args[1] : null );
		}
	}

	// Make local to avoid overriding any identically named functions in other scripts
	static void ReceiveAbortCommand( Entity Player, string command, string[] args )
	{
		if ( args.Length < 1 ) return;
		var bomb = ents.GetByIndex( (int)tonumber( args[0] ) );

		//DebugMsg("naquadah_bomb: Received Abort Code: "..args[2].."\n")
		if ( IsValid( bomb ) && bomb is NaquadahBomb b )
		{
			b.AbortDetonation( args.Length > 1 ? args[1] : null );
		}
	}

	public override void OnTakeDamage( Wire.Gmod.DamageInfo damageInfo )
	{
		if ( GetNWInt( "State", 1 ) == 4 ) return;
		SetHealth( Health() - damageInfo.GetDamage() );

		if ( Health() <= 0 )
		{
			Destruct();
		}
	}

	public void Damage()
	{
		var effectInfo = new EffectData();
		effectInfo.SetStart( GetPos() );

		util.Effect( "StunstickImpact", effectInfo );
	}

	public void Repair()
	{
		SetHealth( GetMaxHealth() );
	}

	// Destroy bomb (without detonating warhead)
	public void Destruct()
	{
		// Make bomb explode (without warhead detonation)
		SetNWInt( "State", 4 );

		Remove();
		if ( IsValid( Cart ) ) Cart!.Remove();
		var destructEffect = new EffectData();
		destructEffect.SetOrigin( GetPos() );
		destructEffect.SetScale( 1 + ( charge / 100 ) );
		destructEffect.SetMagnitude( 50 + charge );
		util.Effect( "Explosion", destructEffect, true, true );

		var bombOwner = GetVar( "Owner", this ) as Entity;
		var blastRadius = 100 + ( charge * 5 );
		var blastDamage = 50 + charge;
		util.BlastDamage( this, bombOwner, GetPos(), blastRadius, blastDamage );
	}

	// Detonate warhead
	public void Detonate()
	{
		// gate_nuke is not translated yet (docs/cap-line-ledger.md): ents.Create of an unknown class answers NULL in GMod, and the Lua guards with warhead ~= nil and warhead:IsValid()
		if ( GmodWorld.Current.IsRegistered( "gate_nuke" ) )
		{
			var warhead = ents.Create( "gate_nuke" );

			if ( warhead != null && warhead.IsValid() )
			{
				// warhead:Setup(self.Entity:GetPos(), self.yield)
				warhead.SetVar( "owner", Owner );
				warhead.Spawn();
				warhead.Activate();
			}
		}

		Remove();
		if ( IsValid( Cart ) ) Cart!.Remove();
	}

	public void ShakeCamera( double strength, double duration, double radius )
	{
		var shake = ents.Create( "env_shake" );

		shake.SetKeyValue( "amplitude", strength );
		shake.SetKeyValue( "duration", duration );
		shake.SetKeyValue( "radius", radius );
		shake.SetKeyValue( "frequency", "240" );
		shake.SetPos( GetPos() );

		shake.Spawn();
		shake.Fire( "StartShake", "", 0 );
		shake.Fire( "kill", "", duration + 2 );
	}

	public override void OnRemove()
	{
		//self.Sounds["ambient"]:Stop()
		if ( IsValid( Cart ) ) Cart!.Remove();
		StarGate.WireRD.OnRemove( this );
	}

	public override bool Think()
	{
		if ( GetNWInt( "State", 1 ) == 3 )
		{
			SetNetworkedString( "BombOverlay", "Charging!" );
			Charge();
			var explodetime = chargeTime * ( ( 100 - charge ) / 100 ) + 1;
			SetNetworkedInt( "BombOverlayTime", (int)explodetime ); // GAP: SetNetworkedInt is int-only, the Lua number is truncated
		}
		else if ( malfunctioned )
		{
			StartDetonation();
		}
		else
		{
			SetNetworkedString( "BombOverlay", "Armed" );
		}

		if ( Health() < GetMaxHealth() )
		{
			if ( Health() <= 0 )
			{
				Destruct();
			}
			else if ( math.random( 1, (int)Health() ) == 1 )
			{
				malfunctioned = true;
			}

			// Display damage effects
			Damage();
		}

		NextThink( CurTime() + 1 );
		return true;
	}

	public bool Charge()
	{
		if ( charge >= 100 )
		{
			Detonate();
			return false; // Lua: a bare return (nil)
		}

		charge = charge + ( 100 / chargeTime );

		if ( HasWire )
		{
			SetWire( "Charge", charge );
			SetWire( "Countdown Timer", chargeTime * ( ( 100 - charge ) / 100 ) + 1 );
		}

		ShakeCamera( 16 * ( charge / 100 ),
					 1,
					 ( yield * 50 ) * ( charge / 100 ) );

		return true;
	}

	// GAP: the shim's Entity.AcceptInput( input, param ) has no activator and caller; the engine layer calls the three-argument form below.
	public void AcceptInput( string inputType, Entity? activator, Entity? caller )
	{
		if ( inputType == "Use" &&
			caller != null && caller.IsPlayer() &&
			caller.KeyDownLast( IN_USE ) == false )
		{
			umsg.Start( "naquadah_bomb", caller );
			umsg.Entity( this );
			umsg.Bool( true );
			umsg.End();
		}
	}

	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "naquadah_bomb", () => new NaquadahBomb() );
		w.Register( "naquadah_bomb#cl", () => new NaquadahBombCl() );
		concommand.Add( "StartDetonation", ReceiveDetonationCommand );
		concommand.Add( "AbortDetonation", ReceiveAbortCommand );
		usermessage.Hook( "naquadah_bomb", NaquadahBombCl.OnUserMessage );
	}
}

/// <summary>lua/entities/naquadah_bomb.lua, the <c>if CLIENT then</c> block.</summary>
public class NaquadahBombCl : Entity
{
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("naquadah_bomb", SGLanguage.GetMessage("entity_naq_bomb")) end  (GAP: language.Add is not modelled)

	const double cycleInterval = 0.5;

	public double DAmt, RAmt;
	public bool showCodeWindow;

	// function OnUserMessage(userMessage) is a global of the Lua
	public static void OnUserMessage( UserMessage userMessage )
	{
		var self = userMessage.ReadEntity();
		if ( Wire.Gmod.Gmod.IsValid( self ) && self is NaquadahBombCl b )
		{
			b.showCodeWindow = userMessage.ReadBool();
		}
	}

	public override void Initialize()
	{
		DAmt = 0;
		RAmt = 255;

		showCodeWindow = false;
	}

	public override void Draw()
	{
		DrawModel();
		var pos = LocalToWorld( new Vec3( -7.5, 9.5, 25 ) );
		var ang = GetAngles();

		if ( GetNetworkedBool( "Hud", false ) )
		{
			if ( GetModel() == "models/markjaw/gate_buster.mdl" )
			{
				pos = LocalToWorld( new Vec3( -7.5, 9.5, 25 ) );
				ang = GetAngles();
			}
			else if ( GetModel() == "models/boba_fett/props/goauldbomb/goauldbomb.mdl" )
			{
				pos = LocalToWorld( new Vec3( 0, 0, 20 ) );
				ang = GetAngles() + new Ang( 0, -90, 0 );
			}
			else if ( GetModel() == "models/boba_fett/props/lucian_bomb/lucian_bomb.mdl" )
			{
				pos = LocalToWorld( new Vec3( -5, 0, 52 ) );
				ang = GetAngles() + new Ang( 0, -90, 0 );
			}

			ang = ang.RotateAroundAxis( ang.Up(), 180 );
			ang = ang.RotateAroundAxis( ang.Forward(), 65 );

			var str = GetNetworkedString( "BombOverlay", "" );
			var time = GetNetworkedInt( "BombOverlayTime", 0 );
			if ( time > 0 ) str = str + "\n" + time;
			surface.SetFont( "SandboxLabel" );
			var (w, h) = surface.GetTextSize( str );

			cam.Start3D2D( pos, ang, 0.05 );
			surface.SetDrawColor( 128, 128, 128, 200 );
			surface.DrawRect( 0 - w / 2, 0, w, h );
			draw.DrawText( str, "SandboxLabel", 0, 0, new WireColor( 255, 255, 255, 255 ), TEXT_ALIGN_CENTER );
			cam.End3D2D();
		}
	}

	public override bool Think()
	{
		NextThink( CurTime() + cycleInterval );

		if ( showCodeWindow == true )
		{
			showCodeWindow = false;
			ShowCodeWindow();
		}

		return true;
	}

	public void ShowCodeWindow()
	{
		var codeWindow = CreateCodeWindow();

		codeWindow.MakePopup();
	}

	public Panel CreateCodeWindow()
	{
		const int ALIGN_RIGHT = 6;
		const double padding = 20;

		Func<Panel, double> GetRight = panel => panel.GetPos().X + panel.GetWide();

		var CodeWindow = vgui.Create( "DFrame" );
		CodeWindow.SetDeleteOnClose( true );
		Panel CodeBoxLabel;
		if ( GetNWInt( "State", 0 ) == 3 )
		{
			CodeWindow.SetTitle( SGLanguage.GetMessage( "naq_bomb_menu_01a" ) );

			CodeBoxLabel = Label( SGLanguage.GetMessage( "naq_bomb_menu_02a" ) + " ", CodeWindow );
		}
		else
		{
			CodeWindow.SetTitle( SGLanguage.GetMessage( "naq_bomb_menu_01" ) );

			CodeBoxLabel = Label( SGLanguage.GetMessage( "naq_bomb_menu_02" ) + " ", CodeWindow );
		}
		CodeBoxLabel.SetPos( padding, padding + 50 );
		CodeBoxLabel.SetContentAlignment( ALIGN_RIGHT );
		CodeBoxLabel.SizeToContents();

		var CodeBox = (DTextEntry)vgui.Create( "DTextEntry", CodeWindow );
		CodeBox.SetPos( GetRight( CodeBoxLabel ) + padding, padding + 50 );
		CodeBox.SetSize( 100, CodeBox.GetTall() );
		CodeBox.SetEditable( true );
		CodeBox.SetEnterAllowed( true );
		CodeBox.OnEnterFn = _ =>
		{
			if ( !IsValid( this ) ) return;
			var playerDistance = ( GetPos() - LocalPlayer().GetPos() ).Length;

			if ( playerDistance < 100 )
			{
				if ( GetNWInt( "State", 1 ) != 3 )
				{
					RunConsoleCommand( "StartDetonation", EntIndex().ToString(), CodeBox.GetValue() );
				}
				else
				{
					RunConsoleCommand( "AbortDetonation", EntIndex().ToString(), CodeBox.GetValue() );
				}
			}
			else
			{
				LocalPlayer().PrintMessage( HUD_PRINTCENTER, "You are too far away to enter the code." );
			}

			CodeWindow.Close();
		};

		var frameWidth = GetRight( CodeBox ) + padding;
		var frameHeight = ( padding * 2 ) + CodeBox.GetTall() + 100;

		CodeWindow.SetSize( frameWidth, frameHeight );
		CodeWindow.AlignBottom( 200 );
		CodeWindow.CenterHorizontal();

		CodeBox.RequestFocus();

		return CodeWindow;
	}

	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );
}
