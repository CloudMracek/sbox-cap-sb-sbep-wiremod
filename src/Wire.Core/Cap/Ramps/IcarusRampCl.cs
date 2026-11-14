using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ramps;

/// <summary>lua/entities/icarus_ramp.lua, the <c>if CLIENT then</c> half (smoke code from SGC Ramp by Llapp). The server class is <see cref="IcarusRamp"/>.</summary>
public sealed class IcarusRampCl : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// ran, ran2, die, start, alph, rantime are globals of the Lua state: the same ones sgc_ramp.lua writes (SgcRampCl)
	static double ran { get => SgcRampCl.ran; set => SgcRampCl.ran = value; }
	static double ran2 { get => SgcRampCl.ran2; set => SgcRampCl.ran2 = value; }
	static double die { get => SgcRampCl.die; set => SgcRampCl.die = value; }
	static double start { get => SgcRampCl.start; set => SgcRampCl.start = value; }
	static double alph { get => SgcRampCl.alph; set => SgcRampCl.alph = value; }
	static double rantime { get => SgcRampCl.rantime; set => SgcRampCl.rantime = value; }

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
		alph = math.random( 3, 5 );
		rantime = math.random( 0, 2 ); //
		if ( GetNetworkedBool( "icarus_smoke", false ) && IsValid() )
		{
			timer.Simple( rantime, () =>
			{
				if ( IsValid( this ) )
				{
					SmokeTopRight();
					SmokeTopLeft();
				}
			} );
		}
		return false;
	}

	public void SmokeTopRight()
	{
		var UP = new Vec3( 0, 0, 90 );
		var roll = math.Rand( -20, 20 );
		var rand = math.random( -15, 15 );
		var angle = GetUp() * ( -110 ) + GetRight() * ( -40 + rand ) + GetForward() * rand;
		var pos = GetPos() + GetForward() * ( -190 ) + GetRight() * ( -90 ) - GetUp() * ( -260 );
		var particle = Emitter!.Add( "Llapp/particles/Smoke01_Main", pos );
		particle.SetVelocity( UP + angle );
		particle.SetDieTime( 0.6 + die );
		particle.SetStartAlpha( 50 + alph );
		particle.SetEndAlpha( 0 );
		particle.SetStartSize( 20 + start );
		particle.SetEndSize( 22 + ran2 );
		particle.SetColor( ran, ran, ran );
		particle.SetRoll( roll );
		particle.SetRollDelta( 0.1 );
		particle.SetAirResistance( 10 );
		//self.Emitter:Finish()
	}

	public void SmokeTopLeft()
	{
		var UP = new Vec3( 0, 0, 90 );
		var roll = math.Rand( -90, 90 );
		var rand = math.random( -15, 15 );
		var angle = GetUp() * ( -110 ) + GetRight() * ( 40 + rand ) + GetForward() * rand;
		var pos = GetPos() + GetForward() * ( -190 ) + GetRight() * ( 90 ) - GetUp() * ( -260 );
		var particle = Emitter!.Add( "Llapp/particles/Smoke01_Main", pos );
		particle.SetVelocity( UP + angle );
		particle.SetDieTime( 0.6 + die );
		particle.SetStartAlpha( 50 + alph );
		particle.SetEndAlpha( 0 );
		particle.SetStartSize( 20 + start );
		particle.SetEndSize( 22 + ran2 );
		particle.SetColor( ran, ran, ran );
		particle.SetRoll( roll );
		particle.SetRollDelta( 0.1 );
		particle.SetAirResistance( 10 );
		//self.Emitter:Finish()
	}
}
