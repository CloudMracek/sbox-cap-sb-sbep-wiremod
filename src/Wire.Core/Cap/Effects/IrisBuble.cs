using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/iris_buble.lua (Goauld Iris Buble, Copyright (C) 2010 Madman07): the shield bubble that grows and shrinks around a goauld iris.</summary>
public sealed class IrisBuble : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "iris_buble", () => new IrisBuble() );

	public static MaterialRef Materiala = Material( "effects/shielda" );
	public static MaterialRef Materialb = Material( "effects/shieldb" );

	Entity? Parent;
	bool Grow;
	double Multiply, Created;

	public override void Init( EffectData data )
	{
		var e = data.GetEntity();
		if ( !e!.IsValid() ) return;
		Parent = e;
		Grow = true;
		Multiply = 0;
		Created = CurTime();
		SetModel( "models/Madman07/shields/goauld_iris.mdl" ); // Model(...)
		SetPos( e.GetPos() );
		SetColor( GmodLib.Color( 200, 100, 0, 1 ) );
		SetRenderMode( RENDERMODE_GLOW );
		var offset = Vector( 1, 1, 1 ) * 100000000000;
		SetRenderBounds( -1 * offset, offset ); // FIX
	}

	public override bool Think()
	{
		if ( !IsValid( Parent ) )
		{
			Remove();
			return false;
		}
		if ( Parent!.GetNetworkedBool( "StopBuble" ) && Grow )
		{
			Grow = false;
			Multiply = 0.5;
			Created = CurTime() + 0.5;
		}
		if ( Grow ) return true;
		else
		{
			if ( Multiply <= 0 )
			{
				Remove();
				return false;
			}
			else return true;
		}
	}

	public override void Render()
	{
		if ( !IsValid( Parent ) || !IsValid( this ) ) return;
		SetPos( Parent!.GetPos() );
		SetAngles( Parent.GetAngles() );
		if ( Grow )
		{
			if ( Multiply < 0.5 ) Multiply = ( CurTime() - Created );
			else Multiply = 0.5;
		}
		else
		{
			Multiply = ( Created - CurTime() );
		}
		if ( Multiply >= 0 )
		{
			var alpha = math.Clamp( math.Clamp( math.sin( Multiply * math.pi ) * 1.3, 0, 1 ) * 70, 1, 70 );
			SetColor( GmodLib.Color( 200, 100, 0, alpha * 2 ) );
			render.MaterialOverride( Materiala );
			DrawModel();
			render.MaterialOverride( Materialb );
			DrawModel();
			render.MaterialOverride( null );
		}
	}
}
