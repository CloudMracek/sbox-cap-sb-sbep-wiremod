using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/shield_core_preview.lua (Shield Core preview effect, Copyright (C) 2011 Madman07): the translucent preview of the shield core's bubble.</summary>
public sealed class ShieldCorePreview : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "shield_core_preview", () => new ShieldCorePreview() );

	public static MaterialRef Materiala = Material( "effects/shielda" );
	public static MaterialRef Materialb = Material( "effects/shieldb" );

	Entity? Parent;
	bool Draw;

	public override void Init( EffectData data )
	{
		var e = data.GetEntity();
		if ( !IsValid( e ) ) return;
		Entity.SetModel( "models/Madman07/shields/sphere.mdl" ); // Model(...)
		Entity.SetPos( e!.GetPos() );
		Entity.SetColor( GmodLib.Color( 170, 185, 255, 140 ) );
		Entity.SetRenderBounds( -Vector( 1, 1, 1 ) * 100000000, Vector( 1, 1, 1 ) * 100000000 );
		Parent = e;
		Draw = false;
	}

	public override bool Think()
	{
		if ( !IsValid( Parent ) || Parent!.GetNetworkedBool( "Kill", false ) ) return false;
		var Siz = Parent.GetNWVector( "Size", Vector( 100, 100, 100 ) );
		var Ang = Parent.GetNWAngle( "Ang", Angle( 0, 0, 0 ) );
		var Pos = Parent.GetNWVector( "Pos", Vector( 0, 0, 0 ) );
		var Col = Parent.GetNWVector( "Col", Vector( 170, 185, 255 ) );
		var Mod = Parent.GetNWString( "Mod" );
		Entity.SetModel( Mod ); // Model(Mod)
		Entity.SetAngles( Parent.GetAngles() + Ang );
		Entity.SetPos( Parent.LocalToWorld( Pos ) );
		Entity.SetColor( GmodLib.Color( Col.X, Col.Y, Col.Z, 140 ) );
		var mat = Matrix();
		mat.Scale( Siz / 512 );
		Entity.EnableMatrix( "RenderMultiply", mat );
		Draw = true;
		return true;
	}

	public override void Render()
	{
		if ( Draw )
		{
			render.MaterialOverride( Materiala );
			Entity.DrawModel();
			render.MaterialOverride( Materialb );
			Entity.DrawModel();
			render.MaterialOverride( null );
		}
	}
}
