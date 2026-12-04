using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/energy_laser_2p.lua (Energy Beam, Copyright (C) 2011 Madman07): the beam between two entities of the parent.</summary>
public sealed class EnergyLaser2p : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "energy_laser_2p", () => new EnergyLaser2p() );

	public static MaterialRef LineB = Material( "effects/beam_blue" );
	public static MaterialRef LineO = Material( "effects/beam_orange" );
	public static MaterialRef SpriteB = Material( "effects/sprite_blue" );
	public static MaterialRef SpriteO = Material( "effects/sprite_orange" );

	Entity? Parent;
	Entity Ent1 = null!, Ent2 = null!;
	Vec3 LocPos1, LocPos2;
	double? Eff; // never set anywhere, so the Lua always takes the blue branch
	double Size;
	MaterialRef Sprite = null!, Line = null!;

	public override void Init( EffectData data )
	{
		Parent = data.GetEntity();
		Ent1 = Parent!.GetNetworkedEntity( "Ent1", Entity )!;
		Ent2 = Parent.GetNWEntity( "Ent2", Entity )!;
		LocPos1 = Parent.GetNWVector( "Loc1", Vector( 0, 0, 0 ) );
		LocPos2 = Parent.GetNWVector( "Loc2", Vector( 0, 0, 0 ) );
		if ( Eff == 1 )
		{
			Size = 100;
			Sprite = SpriteO;
			Line = LineO;
		}
		else
		{
			Size = 40;
			Sprite = SpriteB;
			Line = LineB;
		}
		SetRenderBounds( -10000000 * Vector( 1, 1, 1 ), 10000000 * Vector( 1, 1, 1 ) );
	}

	public override bool Think()
	{
		if ( !IsValid( Parent ) ) return false;
		return true;
	}

	public override void Render()
	{
		var pos1 = Ent1.LocalToWorld( LocPos1 );
		var pos2 = Ent2.LocalToWorld( LocPos2 );
		render.SetMaterial( Line );
		render.DrawBeam( pos1, pos2, Size, 0, 1, GmodLib.Color( 255, 255, 255, 255 ) );
		render.SetMaterial( Sprite );
		render.DrawSprite( pos1, Size, Size, GmodLib.Color( 255, 255, 255, 255 ) );
		render.DrawSprite( pos2, Size, Size, GmodLib.Color( 255, 255, 255, 255 ) );
		render.DrawSprite( pos1, Size + 20, Size + 20, GmodLib.Color( 255, 255, 255, 255 ) );
		render.DrawSprite( pos2, Size + 20, Size + 20, GmodLib.Color( 255, 255, 255, 255 ) );
	}
}
