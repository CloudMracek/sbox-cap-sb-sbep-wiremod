using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Universe;

/*
	Stargate Universe for GarrysMod10
	Copyright (C) 2010  Llapp
*/

/// <summary>lua/entities/stargate_universe/cl_init.lua: the client half of the Universe gate (steam, chevron lights). Registered as "stargate_universe#cl".</summary>
public sealed class StargateUniverseCl : StargateBaseCl
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// include("shared.lua"); the shared members are those of StargateUniverse; the client needs only these

	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then

	public StargateUniverseCl()
	{
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "stargate_category" );
		PrintName = SGLanguage.GetMessage( "stargate_universe" );
		RenderGroup = RENDERGROUP_BOTH; // needed in gmod13
		ChevronColor = Color( 255, 255, 255 );
		// shared.lua of the Universe gate (the derive system sets BaseClass)
		EventHorizonData = new EventHorizonData { OpeningDelay = 0.8, OpenTime = 2.2, Type = "universe", NNFix = 0, BaseClass = DefaultEventHorizonData() };
		DialSlowDelay = 1.0;
		// shared.lua: StargateRingRotate = true; (read by the properties filters)
		StargateRingRotate = true;
		DialFastTime = 7.4;

		LightPositions = new Vec3[]
		{
			Vector( 8, 88.2829, 104.5427 ),
			Vector( 8, 134.7614, 23.2695 ),
			Vector( 8, 118.6142, -68.3697 ),
			Vector( 8, -118.5464, -68.4004 ),
			Vector( 8, -134.9181, 22.6665 ),
			Vector( 8, -86.8867, 105.0110 ),
			Vector( 8, 0.0461, 136.2538 ),
			Vector( 8, 47.0651, -128.8588 ),
			Vector( 8, -46.6631, -128.9825 ),
			Vector( -8, 88.2829, 104.5427 ),
			Vector( -8, 134.7614, 23.2695 ),
			Vector( -8, 118.6142, -68.3697 ),
			Vector( -8, -118.5464, -68.4004 ),
			Vector( -8, -134.9181, 22.6665 ),
			Vector( -8, -86.8867, 105.0110 ),
			Vector( -8, 0.0461, 136.2538 ),
			Vector( -8, 47.0651, -128.8588 ),
			Vector( -8, -46.6631, -128.9825 ),
		};
		SpritePositions = new Vec3[]
		{
			Vector( 8, 84.7845, 100.6584 ),
			Vector( 8, 128.5390, 23.2034 ),
			Vector( 8, 114.1802, -65.6066 ),
			Vector( 8, -113.6151, -65.8050 ),
			Vector( 8, -130.3172, 22.9665 ),
			Vector( 8, -84.0521, 100.6424 ),
			Vector( 8, 0.1143, 131.3542 ),
			Vector( 8, 44.9670, -123.5822 ),
			Vector( 8, -45.0003, -123.5938 ),
			Vector( -8, 84.7845, 100.6584 ),
			Vector( -8, 128.5390, 23.2034 ),
			Vector( -8, 114.1802, -65.6066 ),
			Vector( -8, -113.6151, -65.8050 ),
			Vector( -8, -130.3172, 22.9665 ),
			Vector( -8, -84.0521, 100.6424 ),
			Vector( -8, 0.1143, 131.3542 ),
			Vector( -8, 44.9670, -123.5822 ),
			Vector( -8, -45.0003, -123.5938 ),
		};
	}

	// self.Gate is never set on the client (init.lua sets it on the server only): nil
	public Entity? Gate;
	public Wire.Gmod.ParticleEmitter? Emitter;
	public double DestinyConsoleRange;
	public string Steam = "";
	public CSoundPatch? SND;

	// The globals of ENT:Think (ran, ran2, die, start, alph): globals of the Lua state, shared by every gate.
	static double ran, ran2, die, start, alph;

	public override void Initialize()
	{
		Emitter = Wire.Gmod.Gmod.ParticleEmitter( GetPos() );
		DestinyConsoleRange = StarGateCfg.Get<double>( "destiny_console", "range", 1000 );
		SetNetworkedBool( "Smoke", false );
		var snd = "stargate/universe/steam.wav";
		var parsedsound = snd.Trim();
		util.PrecacheSound( parsedsound );
		Steam = parsedsound;
		SND = CreateSound( this, Sound( Steam ) );
	}

	//############# Steam sound module
	public void SteamSound( bool steam )
	{
		if ( GetNetworkedBool( "Smoke", false ) && steam )
			SND!.Play();
		else
			SND!.Stop();
	}

	public override void OnRemove()
	{
		if ( SND != null )
			SND.Stop();
	}

	public List<Entity> FindDestinyConsole()
	{
		if ( IsValid( GetNWEntity( "LockedDestC" ) ) ) return new List<Entity> { GetNWEntity( "LockedDestC" )! };
		var pos = GetPos();
		var destinyconsole = new List<Entity>();
		foreach ( var v in ents.FindByClass( "destiny_console" ) )
		{
			var e_pos = v.GetPos();
			var dist = ( e_pos - pos ).Length; //
			if ( dist <= DestinyConsoleRange )
			{
				var add = true;
				foreach ( var gate in GetAllGates() )
				{
					if ( gate != this && ( gate.GetPos() - e_pos ).Length < dist )
					{
						add = false;
						break;
					}
				}
				if ( add )
					destinyconsole.Add( v );
			}
		}
		return destinyconsole;
	}

	public override bool Think()
	{
		if ( !IsValid( this ) ) return false;
		ran = math.random( 230, 255 );
		ran2 = math.random( 0, 5 );
		die = math.random( -0.1, 0 );
		start = math.random( 0, 2 );
		alph = math.random( 0, 5 );
		var k = 0;
		foreach ( var v in FindDestinyConsole() )
		{
			k++;
			if ( v.IsValid() && !ReferenceEquals( v["Target"], this ) )
			{
				var vv = v;
				timer.Create( "destiny_console" + k + EntIndex(), 0, 1,
					() =>
					{
						if ( IsValid( vv ) && IsValid( this ) && GetNWBool( "Smoke", true ) )
						{
							SteamSound( true );
							SmokeRight();
							SmokeLeft();
							WaveRight();
							WaveLeft();
						}
						else if ( IsValid( this ) )
							SteamSound( false );
					}
				);
			}
		}
		//######### Dynamic Lights, toggleable by the client!
		if ( !StarGate.VisualsMisc( "cl_stargate_un_dynlights" ) ) return false;
		if ( NextLight < CurTime() )
		{
			NextLight = CurTime() + 0.001;
			for ( var i = 1; i <= 18; i++ )
			{
				if ( GetNWBool( "chevron" + i, false ) )
				{
					// Clientside lights, yeah! Can be toggled by clients this causes much less lag when deactivated. Method below is from Catdaemon's harvester
					var dlight = DynamicLight( int.Parse( EntIndex().ToString() + i ) ) /* self:EntIndex()..i */;
					var gate = GetNetworkedEntity( "GateLights", Gate );
					if ( dlight != null && IsValid( gate ) )
					{
						dlight.Pos = gate!.LocalToWorld( LightPositions[i - 1] );
						dlight.r = ChevronColor!.Value.R;
						dlight.g = ChevronColor!.Value.G;
						dlight.b = ChevronColor!.Value.B;
						dlight.Brightness = 0.5;
						dlight.Decay = 150;
						dlight.Size = 250;
						dlight.DieTime = CurTime() + 1;
					}
				}
			}
		}
		return false;
	}

	public override void Draw()
	{
		DrawModel();
		render.SetMaterial( ChevronSprite );
		var col = Color( ChevronColor!.Value.R, ChevronColor!.Value.G, ChevronColor!.Value.B, 50 ); // Decent please -> Less alpha
		var col2 = Color( ChevronColor!.Value.R, ChevronColor!.Value.G, ChevronColor!.Value.B, 40 ); // Decent please -> Less alpha
		if ( IsValid( Gate ) )
		{
			for ( var i = 1; i <= 18; i++ )
			{
				if ( GetNWBool( "chevron" + i, false ) )
				{
					var endpos = GetNetworkedEntity( "GateLights", Gate )!.LocalToWorld( SpritePositions[i - 1] );
					if ( StarGate.LOSVector( Gmod.Gmod.EyePos(), endpos, LocalPlayer(), 10 ) )
						render.DrawSprite( endpos, 24, 24, col );
				}
			}
		}
	}

	public void SmokeRight()
	{
		var UP = new Vec3( 0, 0, 50 );
		var roll = math.Rand( -90, 90 );
		var rand = math.random( -15, 15 );
		var angle = GetUp() * 170 + GetRight() * ( -100+rand ) + GetForward() * rand;
		var pos = GetPos() + GetRight() * (-160) - GetUp() * 80;
		var particle = Emitter!.Add( "Llapp/particles/Smoke01_Main", pos );
		particle.SetVelocity( UP + angle );
		particle.SetDieTime( 0.6 + die );
		particle.SetStartAlpha( 60 + alph );
		particle.SetEndAlpha( 0 );
		particle.SetStartSize( 13 + start );
		particle.SetEndSize( 35 + ran2 );
		particle.SetColor( ran, ran, ran );
		particle.SetRoll( roll );
		particle.SetRollDelta( 1 );
		particle.SetAirResistance( 20 );
		//self.Emitter:Finish()
	}

	public void SmokeLeft()
	{
		var UP = new Vec3( 0, 0, 50 );
		var roll = math.Rand( -90, 90 );
		var rand = math.random( -15, 15 );
		var angle = GetUp() * 170 + GetRight() * ( 100+rand ) + GetForward() * rand;
		var pos = GetPos() + GetRight() * (160) - GetUp() * 80;
		var particle = Emitter!.Add( "Llapp/particles/Smoke01_Main", pos );
		particle.SetVelocity( UP + angle );
		particle.SetDieTime( 0.6 + die );
		particle.SetStartAlpha( 60 + alph );
		particle.SetEndAlpha( 0 );
		particle.SetStartSize( 13 + start );
		particle.SetEndSize( 35 + ran2 );
		particle.SetColor( ran, ran, ran );
		particle.SetRoll( roll );
		particle.SetRollDelta( 1 );
		particle.SetAirResistance( 20 );
		//self.Emitter:Finish()
	}

	public void WaveRight()
	{
		var UP = new Vec3( 0, 0, 50 );
		var roll = math.Rand( -90, 90 );
		var rand = math.random( -15, 15 );
		var angle = GetUp() * 170 + GetRight() * ( -100+rand ) + GetForward() * rand;
		var pos = GetPos() + GetRight() * (-160) - GetUp() * 80;
		var particle = Emitter!.Add( "sprites/heatwave", pos );
		particle.SetVelocity( UP + angle );
		particle.SetDieTime( 0.6 + die );
		particle.SetStartAlpha( 60 + alph );
		particle.SetEndAlpha( 0 );
		particle.SetStartSize( 13 + start );
		particle.SetEndSize( 35 + ran2 );
		particle.SetColor( ran, ran, ran );
		particle.SetRoll( roll );
		particle.SetRollDelta( 1 );
		particle.SetAirResistance( 20 );
		//self.Emitter:Finish()
	}

	public void WaveLeft()
	{
		var UP = new Vec3( 0, 0, 50 );
		var roll = math.Rand( -90, 90 );
		var rand = math.random( -15, 15 );
		var angle = GetUp() * 170 + GetRight() * ( 100+rand ) + GetForward() * rand;
		var pos = GetPos() + GetRight() * (160) - GetUp() * 80;
		var particle = Emitter!.Add( "sprites/heatwave", pos );
		particle.SetVelocity( UP + angle );
		particle.SetDieTime( 0.6 + die );
		particle.SetStartAlpha( 60 + alph );
		particle.SetEndAlpha( 0 );
		particle.SetStartSize( 13 + start );
		particle.SetEndSize( 35 + ran2 );
		particle.SetColor( ran, ran, ran );
		particle.SetRoll( roll );
		particle.SetRollDelta( 1 );
		particle.SetAirResistance( 20 );
		//self.Emitter:Finish()
	}
}
