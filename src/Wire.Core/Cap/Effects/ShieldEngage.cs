using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/shield_engage.lua (Stargate Shield for GarrysMod10, Copyright (C) 2007 aVoN): the bubble of a shield that engages, flashes on a hit and collapses.</summary>
public sealed class ShieldEngage : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "shield_engage", () => new ShieldEngage() );

	public static MaterialRef Materiala = Material( "effects/shielda" );
	public static MaterialRef Materialb = Material( "effects/shieldb" );

	double Radius, Alpha;
	WireColor Color;
	bool TurnOff;
	bool Draw;
	public double Created, LifeTime;
	public bool StartWithFullAlpha;
	Entity? Parent;
	double SizeMultiplier;

	//################# Init @aVoN
	public override void Init( EffectData data )
	{
		if ( !StarGate.VisualsMisc( "cl_shield_bubble" ) ) return;
		Radius = data.GetScale();
		Alpha = 0;
		var e = data.GetEntity();
		if ( !e!.IsValid() ) return;
		// Color (also needed for the other shield bubble
		var color = e.GetNetworkedVector( "shield_color", Vector( 1, 1, 1 ) );
		Color = GmodLib.Color( color.X, color.Y, color.Z );
		var magnitude = math.ceil( data.GetMagnitude() );
		var hit = false;
		if ( magnitude == 2 ) hit = true;
		if ( magnitude == 1 ) TurnOff = true;
		// We already have one bubble. Do not this effect, rather extend the other older...
		var shield = e["ShieldBubble"] as Entity;
		if ( IsValid( shield ) )
		{
			if ( TurnOff )
			{
				shield!.Remove();
			}
			else if ( hit )
			{
				var sh = (ShieldEngage)shield!; // shield.Created / .LifeTime / .StartWithFullAlpha: the fields of its EFFECT table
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
		//self.Entity:SetParent(e); -- Parent to the shield so it moves along with it
		// This above was the old method. Sadly, it looks ugly when the hit effect does the same barrel roll like your ship
		if ( e.GetClass() == "wraith_bomb" )
		{
			Entity.SetPos( e.GetPos() + e.GetUp() * 15 );
		}
		else
		{
			Entity.SetPos( e.GetPos() );
		}
		Entity.SetModel( "models/Madman07/shields/sphere.mdl" ); // Model(...)
		Entity.SetColor( GmodLib.Color( color.X * 255, color.Y * 255, color.Z * 255, 1 ) );
		Entity.SetRenderMode( RENDERMODE_TRANSALPHA );
		Draw = true;
		Created = CurTime();
		LifeTime = 1;
		Parent = e;
		var OldSize = Entity.OBBMaxs().Z;
		// This was the old method to do a resize withing a cam.3DStart();
		//self.Offset = 1-OldSize/self.Radius;
		SizeMultiplier = Radius / OldSize;
		// FIXME: Adding renderbounds to think?
		var offset = Radius * Vector( 1, 1, 1 );
		Entity.SetRenderBounds( -1 * offset, offset );
	}

	//################# Think @aVoN
	public override bool Think()
	{
		return Draw && Created + LifeTime > CurTime();
	}

	//################# Render @aVoN
	public override void Render()
	{
		if ( !( Parent != null && Parent.IsValid() ) ) Draw = false;
		if ( !Draw ) return;
		if ( Parent!.GetClass() == "wraith_bomb" )
		{
			Entity.SetPos( Parent.GetPos() + Parent.GetUp() * 15 );
		}
		else
		{
			Entity.SetPos( Parent.GetPos() ); // Instead of parenting (look in Init why I'm doing it)
		}
		//################# This is actually the part which makes the effect in different sizes.
		// It is created a new render target which's size is simply changed
		var multiply = ( CurTime() - Created ) / LifeTime;
		if ( multiply >= 0 )
		{
			if ( StartWithFullAlpha && multiply < 0.5 )
			{
				multiply = 0.5;
			}
			var alpha = math.Clamp( math.Clamp( math.sin( multiply * math.pi ) * 1.3, 0, 1 ) * 70, 1, 70 );
			var size = SizeMultiplier;
			if ( TurnOff )
			{
				// When the shield collapes, we will add a shrinking effect
				size = size * Math.Pow( 1 - multiply, 5 );
				alpha = math.Clamp( 140 * Math.Pow( 1 - multiply, 10 ), 1, 140 );
			}
			Entity.SetColor( GmodLib.Color( Color.R * 255, Color.G * 255, Color.B * 255, alpha ) );
			render.MaterialOverride( Materiala );
			// Thanks to catdaemon telling me the existance about this function. Makes everything easier compared with difficult cam3D and normal resize
			var mat = Matrix();
			mat.Scale( Vector( 1, 1, 1 ) * size );
			Entity.EnableMatrix( "RenderMultiply", mat );
			Entity.DrawModel();
			// Turn off or fail effect
			render.MaterialOverride( Materialb );
			mat = Matrix();
			mat.Scale( Vector( 1, 1, 1 ) * size );
			Entity.EnableMatrix( "RenderMultiply", mat );
			Entity.DrawModel();
			render.MaterialOverride( null );
		}
	}
}
