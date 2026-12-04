using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/shield_hit.lua (Stargate Shield for GarrysMod10, Copyright (C) 2007 aVoN): the refracting ring and the glow where a shield was hit.</summary>
public sealed class ShieldHit : EffectBase
{
	// if (StarGate==nil or StarGate.MaterialCopy==nil) then return end
	public static MaterialRef Material1 = Material( " " );
	public static MaterialRef Material2 = Material( " " );

	public static void Load( GmodWorld w )
	{
		Material1 = StarGate.MaterialCopy( "ShieldRefract", "refract_ring" );
		Material2 = StarGate.MaterialCopy( "ShieldGlow", "models/roller/rollermine_glow" );
		w.RegisterEffect( "shield_hit", () => new ShieldHit() );
	}

	/// <summary>e:GetShieldColor(): the Shield and ShipShield entities both answer it (cl_init.lua of each).</summary>
	static WireColor GetShieldColor( Entity e ) => e is Wire.Cap.Shield.ShipShield ss ? ss.GetShieldColor() : ( (Wire.Cap.Shield.Shield)e ).GetShieldColor();

	double StartSize, Size, AdditionalSize, Alpha, Refract;
	Vec3 Offset;
	bool DrawRadius, DrawEffect;
	bool Draw;
	Entity? Parent;

	//################# Init @aVoN
	public override void Init( EffectData data )
	{
		if ( Material1.GetName() == "___error" ) { EffectAlive = false; return; }
		if ( Material2.GetName() == "___error" ) { EffectAlive = false; return; }
		StartSize = math.random( 20, 40 );
		Size = StartSize;
		AdditionalSize = math.Clamp( data.GetScale() * 6, 0, 100 );
		Alpha = math.Clamp( AdditionalSize / 40, 0.7, 1 );
		Refract = 0;
		var e = data.GetEntity();
		if ( !e!.IsValid() ) return;
		int? radius = e.HasNW( "size" ) ? e.GetNetworkedInt( "size" ) : null; // Needed from the shield, to make this hit effect exactly there, where the "rounded" shield ended, even when the shield actually is cubic
		//self.Entity:SetParent(e); -- Parent to the shield so it moves along with it
		// This above was the old method. Sadly, it looks ugly when the hit effect does the same barrel roll like your ship
		var pos = Entity.GetPos();
		Offset = pos - e.GetPos();
		if ( radius != null )
		{
			// Update the position with correct radius
			Offset = Offset.GetNormalized() * radius.Value;
		}
		DrawRadius = StarGate.VisualsMisc( "cl_shield_hitradius" );
		DrawEffect = StarGate.VisualsMisc( "cl_shield_hiteffect" );
		if ( StarGate.VisualsMisc( "cl_shield_dynlights" ) )
		{
			var color = GetShieldColor( e );
			var dynlight = DynamicLight( 0 );
			dynlight.Pos = pos;
			dynlight.Size = 300;
			dynlight.Decay = 300;
			dynlight.R = color.R * 255;
			dynlight.G = color.G * 255;
			dynlight.B = color.B * 255;
			dynlight.DieTime = CurTime() + 1;
		}
		if ( !( DrawRadius || DrawEffect ) ) return;
		Draw = true;
		Parent = e;
		var offset = Size * Vector( 1, 1, 1 ) * 10;
		Entity.SetRenderBounds( -1 * offset, offset );
	}

	//################# Think @aVoN
	public override bool Think()
	{
		// Actually the calculations how Catdaemon does it.
		Refract = Refract + 2 * FrameTime();
		if ( Refract > 1 )
		{
			Alpha = Alpha - FrameTime();
		}
		Size = 2 * StartSize * Math.Pow( Refract, 0.2 ) + AdditionalSize;
		return Draw && Alpha > 0;
	}

	//################# Render @aVoN
	public override void Render()
	{
		// Catdaemon, when you read this: You are free to use this method on your shields too. This really looks better
		// The "refract" effect like on catdaemons cool shield
		if ( !( Parent != null && Parent.IsValid() ) ) Draw = false;
		if ( !Draw ) return;
		Entity.SetPos( Offset + Parent!.GetPos() ); // Instead of parenting (look in Init why I'm doing it)
		var normal = ( Entity.GetPos() - Parent.GetPos() ).GetNormalized();
		if ( Refract < 1 )
		{
			if ( DrawRadius )
			{
				Material1.SetFloat( "$alpha", Alpha );
				Material1.SetFloat( "$refractamount", math.sin( Refract * math.pi ) * 0.1 );
				render.SetMaterial( Material1 );
				render.UpdateRefractTexture();
				render.DrawQuadEasy( Entity.GetPos(), normal, Size, Size ); // Draw from the front
				render.DrawQuadEasy( Entity.GetPos(), -1 * normal, Size, Size ); // And from the back
			}
		}
		// The glow effect
		if ( DrawEffect && IsValid( Parent ) )
		{
			var color = GetShieldColor( Parent );
			Material2.SetVector( "$color", Vector( color.R, color.G, color.B ) );
			Material2.SetFloat( "$alpha", math.Clamp( Alpha, 0, 1 ) );
			render.SetMaterial( Material2 );
			var hitsize = Size * 2;
			render.DrawQuadEasy( Entity.GetPos(), normal, hitsize, hitsize ); // Draw from the front
			render.DrawQuadEasy( Entity.GetPos(), -1 * normal, hitsize, hitsize ); // And from the back
		}
	}
}
