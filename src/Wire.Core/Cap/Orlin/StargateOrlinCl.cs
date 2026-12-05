using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Orlin;

/*
	Stargate Orlin for GarrysMod10
	Copyright (C) 2010  Llapp
*/

/// <summary>lua/entities/stargate_orlin/cl_init.lua. Registered as "stargate_orlin#cl".</summary>
public sealed class StargateOrlinCl : StargateBaseCl
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// include("shared.lua");
	public StargateOrlinCl()
	{
		ChevronColor = Color( 255, 255, 205 );

		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "stargate_category" );
		PrintName = SGLanguage.GetMessage( "stargate_orlin" );

		// shared.lua of the gate (the derive system sets BaseClass)
		EventHorizonData = new EventHorizonData { OpeningDelay = 0.8, OpenTime = 2.2, NNFix = 0, Model = "models/sgorlin/stargate_horizon_orlin.mdl", Kawoosh = "orlin", Type = "sg1", BaseClass = DefaultEventHorizonData() };
		IsStargateOrlin = true; // ENT.IsStargateOrlin = true (shared.lua), read by the properties filters

		LightPositions = new Vec3[]
		{
			Vector( 3.7, 0, 45 ),
			Vector( 3.7, 36.5, 26.5 ),
			Vector( 3.7, 43, -14 ),
			Vector( 3.7, 20.6, -40.5 ),
			Vector( 3.7, -20, -40.5 ),
			Vector( 3.7, -43, -14.5 ),
			Vector( 3.7, -36.5, 26.1 ),
		};
		SpritePositions = new Vec3[]
		{
			Vector( 3.7, 0, 45 ),
			Vector( 3.7, 36.5, 26.5 ),
			Vector( 3.7, 43, -14 ),
			Vector( 3.7, 20.6, -40.5 ),
			Vector( 3.7, -20, -40.5 ),
			Vector( 3.7, -43, -14.5 ),
			Vector( 3.7, -36.5, 26.1 ),
		};
	}

	public Wire.Gmod.ParticleEmitter? Emitter;

	// The globals of ENT:Think (ran, ran2, die, start, alph, rantime): globals of the Lua state, shared by every gate.
	static double ran, ran2, die, start, alph, rantime;

	public override void Initialize()
	{
		Emitter = Wire.Gmod.Gmod.ParticleEmitter( GetPos() );
	}

	public override void Draw()
	{
		DrawModel();
		if ( ChevronColor == null ) return;
		render.SetMaterial( ChevronSprite );
		var col = Color( ChevronColor.Value.R, ChevronColor.Value.G, ChevronColor.Value.B, 120 ); // Decent please -> Less alpha
		for ( var i = 1; i <= 9; i++ )
		{
			if ( GetNetworkedBool( "chevron" + i, false ) )
			{
				var endpos = LocalToWorld( SpritePositions[i - 1] );
				if ( StarGate.LOSVector( Gmod.Gmod.EyePos(), endpos, LocalPlayer(), 5 ) )
				{
					render.DrawSprite( endpos, 6, 6, col );
				}
			}
		}
	}

	public override bool Think()
	{
		ran = math.random( 180, 235 );
		ran2 = math.random( 0, 5 );
		die = math.random( -0.3, 0 );
		start = math.random( 0, 2 );
		alph = math.random( 0, 5 );
		rantime = math.random( 0, 2 ); //
		if ( GetNWBool( "smoke", true ) && IsValid( this ) )
		{
			timer.Simple( rantime, () =>
			{
				if ( IsValid( this ) )
				{
					SmokeRight();
					WaveRight();
					SmokeLeft();
					WaveLeft();
				}
			} );
		}
		return false;
	}

	public void SmokeRight()
	{
		var UP = new Vec3( 0, 0, 50 );
		var roll = math.Rand( -90, 90 );
		var rand = math.random( -15, 15 );
		var angle = GetUp() * ( -130 ) + GetRight() * ( -20 + rand ) + GetForward() * rand;
		var pos = GetPos() + GetRight() * ( -40 ) - GetUp() * ( -25 ) + GetForward() * ( 2 );
		var particle = Emitter!.Add( "Llapp/particles/Smoke01_Main", pos );
		particle.SetVelocity( UP + angle );
		particle.SetDieTime( 0.7 + die );
		particle.SetStartAlpha( 140 + alph );
		particle.SetEndAlpha( 0 );
		particle.SetStartSize( 7 + start );
		particle.SetEndSize( 7 + start );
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
		var angle = GetUp() * ( -130 ) + GetRight() * ( -20 + rand ) + GetForward() * rand;
		var pos = GetPos() + GetRight() * ( -40 ) - GetUp() * ( -25 ) + GetForward() * ( 2 );
		var particle = Emitter!.Add( "sprites/heatwave", pos );
		particle.SetVelocity( UP + angle );
		particle.SetDieTime( 0.6 + die );
		particle.SetStartAlpha( 255 );
		particle.SetEndAlpha( 0 );
		particle.SetStartSize( 7 + start );
		particle.SetEndSize( 7 + ran2 );
		particle.SetColor( 0, 95, 155 );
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
		var angle = GetUp() * ( -130 ) + GetRight() * ( 10 + rand ) + GetForward() * rand;
		var pos = GetPos() + GetRight() * ( 45 ) - GetUp() * ( 15 );
		var particle = Emitter!.Add( "Llapp/particles/Smoke01_Main", pos );
		particle.SetVelocity( UP + angle );
		particle.SetDieTime( 0.6 + die );
		particle.SetStartAlpha( 140 + alph );
		particle.SetEndAlpha( 0 );
		particle.SetStartSize( 7 + start );
		particle.SetEndSize( 7 + start );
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
		var angle = GetUp() * ( -130 ) + GetRight() * ( 10 + rand ) + GetForward() * rand;
		var pos = GetPos() + GetRight() * ( 45 ) - GetUp() * ( 15 );
		var particle = Emitter!.Add( "sprites/heatwave", pos );
		particle.SetVelocity( UP + angle );
		particle.SetDieTime( 0.5 + die );
		particle.SetStartAlpha( 255 );
		particle.SetEndAlpha( 0 );
		particle.SetStartSize( 7 + start );
		particle.SetEndSize( 7 + ran2 );
		particle.SetColor( 0, 95, 155 );
		particle.SetRoll( roll );
		particle.SetRollDelta( 1 );
		particle.SetAirResistance( 20 );
		//self.Emitter:Finish()
	}
}
