using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/teleport_effect.lua (Teleport Effect for GarrysMod10, Copyright (C) 2007 aVoN): the glowing, stretching copy of the teleported model.</summary>
public sealed class TeleportEffect : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "teleport_effect", () => new TeleportEffect() );

	public static readonly MaterialRef Material1 = CreateMaterial( "MuzzleGlow", "UnlitGeneric", new Dictionary<string, object?>
	{
		["$basetexture"] = "models/alyx/emptool_glow",
		["$nodecal"] = 1.0,
		["$model"] = 1.0,
		["$additive"] = 1.0,
		["$nocull"] = 1.0,
		["Proxies"] = new Dictionary<string, object?>
		{
			["TextureScroll"] = new Dictionary<string, object?>
			{
				["texturescrollvar"] = "$basetexturetransform",
				["texturescrollrate"] = 33.3,
				["texturescrollangle"] = 60.0,
			},
		},
	} );
	public static readonly MaterialRef Material2 = Material( "models/shadertest/predator" );

	double LifeTime;
	double Created;
	bool SuckIn;
	Vec3 StartPos;
	Vec3 EndPos;
	WireColor Color;
	bool OnlyDrawModel;
	Entity? Parent;
	bool Draw;

	//################# Init @aVoN
	public override void Init( EffectData data )
	{
		var e = data.GetEntity();
		if ( !IsValid( e ) ) return;
		var mdl = e!.GetModel();
		if ( mdl == "" || mdl == "models/error.mdl" ) return;
		if ( mdl == "models/player/urban.mbl" ) mdl = "models/player/urban.mdl"; // Fixes a typo
		var scale = data.GetScale();
		var pos = data.GetOrigin();
		LifeTime = 0.8;
		Created = CurTime();
		SuckIn = util.tobool( scale );
		StartPos = pos;
		EndPos = StartPos + Vector( 0, 0, 150 );
		// Switch from "suck in" to "spit out"
		if ( !SuckIn )
		{
			var pos2 = EndPos;
			EndPos = StartPos;
			StartPos = pos2;
		}
		Entity.SetModel( mdl );
		var color = e.GetColor();
		var r = color.R; var g = color.G; var b = color.B; var a = color.A;
		Color = GmodLib.Color( r, g, b, a );
		Entity.SetColor( GmodLib.Color( r, g, b, 255 ) );
		Entity.SetPos( StartPos );
		Entity.SetParent( e );
		Entity.SetAngles( e.GetAngles() );
		if ( math.Round( data.GetRadius() ) == 0 )
		{
			var fx = new EffectData();
			OnlyDrawModel = true;
			fx.SetOrigin( pos );
			fx.SetScale( scale );
			fx.SetRadius( 1 );
			fx.SetEntity( e );
			util.Effect( "teleport_effect", fx, true, true );
		}
		Parent = e;
		Draw = true;
		//Renderbounds
		var (mins, maxs) = Entity.GetRenderBounds();
		var offset = Vector( 0, 0, Math.Abs( StartPos.Z - EndPos.Z ) / 2 );
		Entity.SetRenderBounds( mins - offset, maxs + offset );
		// Bloom off - FIXME: Reactivate it later if necessary
		RunConsoleCommand( "pp_bloom", "0" );
	}

	//################# Think @aVoN
	public override bool Think()
	{
		if ( Draw )
		{
			var dlight = DynamicLight( EntIndex() );
			if ( dlight != null )
			{
				dlight.Pos = EndPos;
				dlight.R = 255;
				dlight.G = 255;
				dlight.B = 255;
				dlight.Brightness = 5;
				dlight.Decay = 200;
				dlight.Size = 200;
				dlight.DieTime = CurTime() + 1;
			}
		}
		var valid = ( Draw && Created + LifeTime > CurTime() );
		if ( !valid && IsValid( Parent ) )
		{
			Parent!.SetColor( GmodLib.Color( Color.R, Color.G, Color.B, 255 ) );
		}
		return valid;
	}

	//################# Render @aVoN
	// Declared here to avoid GarbageCollection issues
	static readonly WireColor beam_color1 = GmodLib.Color( 255, 255, 255, 255 ); // Color(255,255,255): alpha defaults to 255
	static readonly WireColor beam_color2 = GmodLib.Color( 255, 255, 200, 255 );

	public override void Render()
	{
		if ( !IsValid( Parent ) ) Draw = false;
		if ( !Draw ) return;
		var time = CurTime();
		var multiply = ( time - Created ) / LifeTime;
		var scale = multiply;
		Parent!.SetColor( GmodLib.Color( Color.R, Color.G, Color.B, 0 ) ); // Player has to be invisible - Bug in GMOD since #40
		if ( SuckIn ) scale = 1 - scale;
		// Move the effect with this player - It will look better!
		if ( SuckIn )
		{
			StartPos = Parent.GetPos();
			EndPos = Parent.GetPos(); EndPos = EndPos with { Z = EndPos.Z + 150 }; // Offset
			if ( LocalPlayer() == Parent && OnlyDrawModel && ( time - Created ) > LifeTime * 0.3 )
			{
				var new_mul = ( time - Created - LifeTime * 0.3 ) / ( 0.7 * LifeTime ); // Updated multiply to the delayed start (so it starts at 0 again)
				var intense = Math.Sin( new_mul * Math.PI );
				DrawBloom( 0.3 * intense, 5.48 * intense, 0, 4.57 * intense, intense, 0, 1, 1, 1 );
			}
		}
		var mat = Matrix();
		mat.Scale( Vector( scale, scale, 4 - 3 * multiply ) );
		Entity.EnableMatrix( "RenderMultiply", mat );
		Entity.SetPos( StartPos + ( EndPos - StartPos ) * multiply );
		if ( OnlyDrawModel )
		{
			Entity.SetColor( GmodLib.Color( 255, 255, 255, math.Clamp( Math.Pow( scale, 3 ) * 255, 1, 255 ) ) );
			Entity.DrawModel();
		}
		else
		{
			var normal = Entity.GetPos() - EyePos();
			// Avoids this effect from not beeing drawn sometimes
			cam.Start3D( EyePos() + normal * 0.01, EyeAngles() );
			Entity.SetColor( GmodLib.Color( 255, 255, 255, math.Clamp( ( 1 - Math.Pow( multiply, 2 ) ) * 255, 1, 255 ) ) );
			render.MaterialOverride( Material1 );
			Entity.DrawModel();
			render.MaterialOverride( null );
			if ( render.GetDXLevel() >= 80 )
			{
				render.UpdateRefractTexture();
				Material2.SetFloat( "$refractamount", 1 - multiply );
				render.MaterialOverride( Material2 );
				Entity.DrawModel();
				render.MaterialOverride( null );
			}
			cam.End3D();
			// Catdaemon's old effect
			render.SetMaterial( Material1 );
			render.DrawBeam( StartPos, EndPos, 10, 1, 1, beam_color1 );
			for ( var i = 1; i <= 5; i++ )
			{
				render.DrawBeam( StartPos + VectorRand() * 20, StartPos + ( EndPos - StartPos + VectorRand() * 20 ) * multiply, 5, 1, 1, beam_color2 );
			}
		}
	}
}
