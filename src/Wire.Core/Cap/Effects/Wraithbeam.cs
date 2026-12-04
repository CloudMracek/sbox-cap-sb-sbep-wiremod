using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/wraithbeam.lua (Wraith Harveser Beam for GarrysMod10, Copyright (C) 2007 aVoN): the beam that sucks a prop up into a wraith harvester (or drops it).</summary>
public sealed class Wraithbeam : EffectBase
{
	// if (StarGate==nil or StarGate.MaterialCopy==nil) then return end
	public static MaterialRef Material1 = Material( " " );
	public static MaterialRef Material2 = Material( " " );

	public static void Load( GmodWorld w )
	{
		Material1 = StarGate.MaterialCopy( "WraithBeam1", "models/alyx/emptool_glow" );
		Material2 = StarGate.MaterialCopy( "WraithBeam2", "models/shadertest/predator" );
		w.RegisterEffect( "wraithbeam", () => new Wraithbeam() );
	}

	double LifeTime, Created;
	bool SuckIn;
	Vec3 StartPos, EndPos;
	bool OnlyDrawModel;
	Entity? Parent;
	bool Draw;

	//################# Init @aVoN
	public override void Init( EffectData data )
	{
		LifeTime = 0.5;
		Created = CurTime();
		var e = data.GetEntity();
		if ( !( e != null && e.IsValid() ) ) return;
		SuckIn = util.tobool( data.GetScale() );
		e["Created"] = CurTime();
		StartPos = data.GetStart();
		EndPos = data.GetOrigin();
		Entity.SetModel( e.GetModel() );
		Entity.SetPos( StartPos );
		Entity.SetAngles( e.GetAngles() );
		if ( Lua.Truthy( e["GotFirstSpawnEffect"] ) )
		{
			OnlyDrawModel = true;
			e["GotFirstSpawnEffect"] = null;
			var fx = new EffectData();
			fx.SetStart( StartPos );
			fx.SetOrigin( EndPos );
			fx.SetScale( data.GetScale() );
			fx.SetEntity( e );
			util.Effect( "wraithbeam", fx, true, true );
		}
		else
		{
			e["GotFirstSpawnEffect"] = true;
		}
		Parent = e;
		Draw = true;
		var ( a, b ) = Entity.GetRenderBounds();
		var offset = Vector( 0, 0, Math.Abs( StartPos.Z - EndPos.Z ) / 2 );
		Entity.SetRenderBounds( a - offset, b + offset );
	}

	//################# Think @aVoN
	public override bool Think()
	{
		if ( Draw && StarGate.VisualsWeapons( "cl_harvester_dynlights" ) )
		{
			var dlight = DynamicLight( EntIndex() );
			if ( dlight != null )
			{
				dlight.Pos = EndPos;
				dlight.r = 255;
				dlight.g = 255;
				dlight.b = 255;
				dlight.Brightness = 5;
				dlight.Decay = 500;
				dlight.Size = 1000;
				dlight.DieTime = CurTime() + 2;
			}
		}
		return Draw && Created + LifeTime > CurTime();
	}

	//################# Render @aVoN
	public override void Render()
	{
		if ( !( Parent != null && Parent.IsValid() ) ) Draw = false;
		if ( !Draw ) return;
		var multiply = ( CurTime() - Created ) / LifeTime;
		var scale = multiply;
		if ( SuckIn ) scale = 1 - scale;
		var mat = Matrix();
		mat.Scale( Vector( scale, scale, 4 - 3 * multiply ) );
		Entity.EnableMatrix( "RenderMultiply", mat );
		Entity.SetPos( StartPos + ( EndPos - StartPos ) * multiply );
		if ( OnlyDrawModel )
		{
			Entity.SetColor( GmodLib.Color( 255, 255, 255, math.Clamp( Math.Pow( multiply, 3 ) * 255, 1, 255 ) ) );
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
			render.DrawBeam( StartPos, EndPos, 10, 1, 1, GmodLib.Color( 255, 255, 255 ) );
			for ( var i = 1; i <= 5; i++ )
			{
				render.DrawBeam( StartPos + VectorRand() * 20, StartPos + ( EndPos - StartPos + VectorRand() * 20 ) * multiply, 5, 1, 1, GmodLib.Color( 255, 255, 200 ) );
			}
		}
	}
}
