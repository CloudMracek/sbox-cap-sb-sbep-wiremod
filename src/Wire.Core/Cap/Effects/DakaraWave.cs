using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/dakara_wave.lua: the expanding sphere of the Dakara superweapon wave.</summary>
public sealed class DakaraWave : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "dakara_wave", () => new DakaraWave() );

	public static MaterialRef Dakara = Material( "effects/dakara" );

	Entity? Ent;
	double End, InitTime, Time, Rad, Rel, cycleInterval, ExpansionRate, Fraction;

	public override void Init( EffectData data )
	{
		Ent = data.GetEntity();
		End = data.GetMagnitude();
		InitTime = CurTime(); // self.Init = CurTime()
		Time = InitTime;
		Rad = 0;
		Rel = 0;
		cycleInterval = 0.1;
		ExpansionRate = 100;
		Fraction = ( ExpansionRate / cycleInterval ) / 512;

		Entity.SetModel( "models/Madman07/shields/sphere.mdl" ); // Model(...)
		if ( IsValid( Ent ) ) Entity.SetPos( Ent!.GetPos() );

		Entity.SetRenderBounds( -Vector( 1, 1, 1 ) * 100000000, Vector( 1, 1, 1 ) * 100000000 );
	}

	public override bool Think()
	{
		Time = CurTime();
		Rel = Time - InitTime;
		Rad = Rel + math.Clamp( 0.2 * Math.Pow( Rel, 2 ) - 1, -1, 2.2 ); // This should account for the lag, but it will make it look better rather than just adding 1.5 to it.
		if ( Rel > End ) return false;
		return true;
	}

	public override void Render()
	{
		var rad = Rad * Fraction;
		render.MaterialOverride( Dakara );
		var mat = Matrix();
		mat.Scale( Vector( 1, 1, 1 ) * ( rad - 0.1 ) );
		Entity.EnableMatrix( "RenderMultiply", mat );
		Entity.DrawModel();
		render.MaterialOverride( null );
	}
}
