using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ramps;

/// <summary>lua/entities/sgc_ramp.lua, the <c>if CLIENT then</c> half: the smoke of the ramp. The server class is <see cref="SgcRamp"/>.</summary>
public sealed class SgcRampCl : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// The globals of ENT:Think (ran, ran2, die, start, alph, rantime): globals of the Lua state, shared by every ramp.
	internal static double ran, ran2, die, start, alph, rantime; // globals: icarus_ramp.lua writes the same ones

	public Wire.Gmod.ParticleEmitter? Emitter;

	public override void Initialize()
	{
		Emitter = Wire.Gmod.Gmod.ParticleEmitter( GetPos() );
	}

	public override bool Think()
	{
		ran = math.random( 230, 255 );
		ran2 = math.random( 0, 5 );
		die = math.random( -0.3, 0 );
		start = math.random( 0, 2 );
		alph = math.random( 0, 5 );
		rantime = math.random( 0, 2 ); //
		if ( GetNetworkedBool( "sgc_smoke", true ) && IsValid() )
		{
			timer.Simple( rantime, () =>
			{
				if ( IsValid( this ) )
				{
					SmokeTopRight();
					SmokeBottomRight();
					SmokeTopLeft();
					SmokeBottomLeft();
				}
			} );
		}
		return false;
	}

	public void SmokeTopRight()
	{
		var UP = new Vec3( 0, 0, 50 );
		var roll = math.Rand( -90, 90 );
		var rand = math.random( -15, 15 );
		var angle = GetUp() * ( -170 ) + GetRight() * ( -50 + rand ) + GetForward() * rand;
		var pos = GetPos() + GetRight() * ( -120 ) - GetUp() * ( -75 );
		var particle = Emitter!.Add( "Llapp/particles/Smoke01_Main", pos );
		particle.SetVelocity( UP + angle );
		particle.SetDieTime( 0.6 + die );
		particle.SetStartAlpha( 50 + alph );
		particle.SetEndAlpha( 0 );
		particle.SetStartSize( 7 + start );
		particle.SetEndSize( 11 + ran2 );
		particle.SetColor( ran, ran, ran );
		particle.SetRoll( roll );
		particle.SetRollDelta( 1 );
		particle.SetAirResistance( 20 );
		//self.Emitter:Finish()
	}

	public void SmokeTopLeft()
	{
		var UP = new Vec3( 0, 0, 50 );
		var roll = math.Rand( -90, 90 );
		var rand = math.random( -15, 15 );
		var angle = GetUp() * ( -170 ) + GetRight() * ( 50 + rand ) + GetForward() * rand;
		var pos = GetPos() + GetRight() * ( 120 ) - GetUp() * ( -75 );
		var particle = Emitter!.Add( "Llapp/particles/Smoke01_Main", pos );
		particle.SetVelocity( UP + angle );
		particle.SetDieTime( 0.6 + die );
		particle.SetStartAlpha( 50 + alph );
		particle.SetEndAlpha( 0 );
		particle.SetStartSize( 7 + start );
		particle.SetEndSize( 11 + ran2 );
		particle.SetColor( ran, ran, ran );
		particle.SetRoll( roll );
		particle.SetRollDelta( 1 );
		particle.SetAirResistance( 20 );
		//self.Emitter:Finish()
	}

	public void SmokeBottomRight()
	{
		var UP = new Vec3( 0, 0, 50 );
		var roll = math.Rand( -90, 90 );
		var rand = math.random( -15, 15 );
		var angle = GetUp() * ( -200 ) + GetRight() * ( -10 + rand ) + GetForward() * rand;
		var pos = GetPos() + GetRight() * ( -140 ) - GetUp() * 20;
		var particle = Emitter!.Add( "Llapp/particles/Smoke01_Main", pos );
		particle.SetVelocity( UP + angle );
		particle.SetDieTime( 0.6 + die );
		particle.SetStartAlpha( 50 + alph );
		particle.SetEndAlpha( 0 );
		particle.SetStartSize( 7 + start );
		particle.SetEndSize( 11 + ran2 );
		particle.SetColor( ran, ran, ran );
		particle.SetRoll( roll );
		particle.SetRollDelta( 1 );
		particle.SetAirResistance( 20 );
		//self.Emitter:Finish()
	}

	public void SmokeBottomLeft()
	{
		var UP = new Vec3( 0, 0, 50 );
		var roll = math.Rand( -90, 90 );
		var rand = math.random( -15, 15 );
		var angle = GetUp() * ( -200 ) + GetRight() * ( 10 + rand ) + GetForward() * rand;
		var pos = GetPos() + GetRight() * ( 140 ) - GetUp() * 20;
		var particle = Emitter!.Add( "Llapp/particles/Smoke01_Main", pos ); //trails/smoke
		particle.SetVelocity( UP + angle );
		particle.SetDieTime( 0.6 + die );
		particle.SetStartAlpha( 50 + alph );
		particle.SetEndAlpha( 0 );
		particle.SetStartSize( 7 + start );
		particle.SetEndSize( 11 + ran2 );
		particle.SetColor( ran, ran, ran );
		particle.SetRoll( roll );
		particle.SetRollDelta( 1 );
		particle.SetAirResistance( 20 );
		//self.Emitter:Finish()
	}
}
