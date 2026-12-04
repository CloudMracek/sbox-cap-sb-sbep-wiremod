using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/shield_core_flash.lua (Shield Core flash effect, Copyright (C) 2011 Madman07): the coloured bubble of a shield core fading in, flashing on a hit and collapsing.</summary>
public sealed class ShieldCoreFlash : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "shield_core_flash", () => new ShieldCoreFlash() );

	public static MaterialRef Materiala = Material( "effects/shielda" );
	public static MaterialRef Materialb = Material( "effects/shieldb" );

	Vec3 Siz, Col, Pos;
	string Mod = "";
	Ang Ang;
	bool TurnOff;
	public double Created, LifeTime;
	public bool StartWithFullAlpha;
	Entity? Parent;
	double Alpha;
	bool Draw;

	public override void Init( EffectData data )
	{
		if ( !StarGate.VisualsMisc( "cl_shield_bubble" ) ) return;
		var e = data.GetEntity();
		if ( !IsValid( e ) ) return;
		Siz = e!.GetNetworkedVector( "Size", Vector( 100, 100, 100 ) ) / 512;
		Col = e.GetNWVector( "Col", Vector( 170, 185, 255 ) );
		Mod = e.GetNWString( "Mod" );
		Ang = e.GetNWAngle( "Ang", Angle( 0, 0, 0 ) );
		Pos = e.GetNWVector( "Pos", Vector( 0, 0, 0 ) );
		Entity.SetModel( Mod ); // Model(self.Mod)
		Entity.SetPos( e.LocalToWorld( Pos ) );
		Entity.SetAngles( e.GetAngles() + Ang );
		Entity.SetColor( GmodLib.Color( Col.X, Col.Y, Col.Z, 1 ) );
		Entity.SetRenderBounds( -Vector( 1, 1, 1 ) * 100000000, Vector( 1, 1, 1 ) * 100000000 );
		Entity.SetRenderMode( RENDERMODE_TRANSALPHA );
		var magnitude = math.ceil( data.GetMagnitude() );
		var hit = false;
		if ( magnitude == 2 ) hit = true;
		if ( magnitude == 1 ) TurnOff = true;
		var shield = e["ShieldBubble"] as Entity;
		if ( IsValid( shield ) )
		{
			if ( TurnOff )
			{
				shield!.Remove();
			}
			else if ( hit )
			{
				var sh = (ShieldCoreFlash)shield!; // shield.Created / .LifeTime / .StartWithFullAlpha: the fields of its EFFECT table
				if ( ( CurTime() - sh.Created ) / sh.LifeTime > 0.04 )
				{
					sh.StartWithFullAlpha = true; // Start at full alpha instead to avoid ugly side effects
				}
				sh.Created = CurTime();
				Remove();
				return;
			}
		}
		e["ShieldBubble"] = Entity;
		Created = CurTime();
		LifeTime = 1;
		Parent = e;
		Alpha = 0;
		Draw = true;
	}

	public override bool Think()
	{
		return Draw && Created + LifeTime > CurTime();
	}

	public override void Render()
	{
		if ( !IsValid( Parent ) ) Draw = false;
		if ( !Draw ) return;
		Entity.SetPos( Parent!.LocalToWorld( Pos ) );
		Entity.SetAngles( Parent.GetAngles() + Ang );
		var multiply = ( CurTime() - Created ) / LifeTime;
		if ( multiply >= 0 )
		{
			if ( StartWithFullAlpha && multiply < 0.5 )
			{
				multiply = 0.5;
			}
			var alpha = math.Clamp( math.Clamp( math.sin( multiply * math.pi ) * 1.3, 0, 1 ) * 70, 1, 70 );
			double factor = 1;
			if ( TurnOff )
			{
				// When the shield collapes, we will add a shrinking effect
				factor = factor * Math.Pow( 1 - multiply, 5 );
				alpha = math.Clamp( 140 * Math.Pow( 1 - multiply, 10 ), 1, 120 );
			}
			Entity.SetColor( GmodLib.Color( Col.X, Col.Y, Col.Z, alpha * 2 ) );
			var mat = Matrix();
			mat.Scale( Siz * factor );
			Entity.EnableMatrix( "RenderMultiply", mat );
			render.MaterialOverride( Materiala );
			Entity.DrawModel();
			render.MaterialOverride( Materialb );
			Entity.DrawModel();
			render.MaterialOverride( null );
		}
	}
}
