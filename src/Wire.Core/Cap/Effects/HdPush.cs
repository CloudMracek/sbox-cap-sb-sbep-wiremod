using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/hd_push.lua (Hand Device Refract Effect for GarrysMod10, Copyright (C) 2007 jdm): the refracting ring that flies in front of the owner.</summary>
public sealed class HdPush : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "hd_push", () => new HdPush() );

	public static MaterialRef MaterialRing = Material( "refract_ring" );

	Entity Owner = null!;
	Vec3 Normal;
	Vec3 Position;
	double Created;
	double LifeTime;

	//################### Init  @jdm
	public override void Init( EffectData data )
	{
		Owner = data.GetEntity()!;
		Normal = Owner.GetAimVector();
		Position = Owner.GetShootPos();
		Entity.SetPos( Position + Normal * 50 ); // Make it in the view of the Player
		Entity.SetParent( Owner ); // Parent to owner
		Created = CurTime();
		LifeTime = 0.7;
		// Makes it always rendered @aVoN
		var offset = 500 * Vector( 1, 1, 1 );
		Entity.SetRenderBounds( -1 * offset, offset );
	}

	//################### Think @jdm
	public override bool Think()
	{
		return CurTime() - Created < LifeTime;
	}

	//################### Draw @jdm
	public override void Render()
	{
		var multiply = ( CurTime() - Created ) / LifeTime;
		if ( multiply > 0 )
		{
			var pos = Position + 150 * multiply * Normal; // Make it move forward
			var size = math.Clamp( multiply * 300, 10, 200 );
			var refractamount = MaterialRing.GetFloat( "$refractamount" ); // We always need to reset changed Material properties
			MaterialRing.SetFloat( "$refractamount", math.sin( multiply * math.pi ) * 0.2 );
			MaterialRing.SetFloat( "$nocull", 1 ); // Drawing from both sides (maybe helps, I dont know) @aVoN
			render.SetMaterial( MaterialRing );
			render.UpdateRefractTexture();
			render.DrawQuadEasy( pos + Normal, Normal, size, size );
			render.DrawQuadEasy( pos - Normal, -1 * Normal, size, size ); // Draw it from the back @aVoN
			// Reset to be compatible with other scripts using this texture
			MaterialRing.SetFloat( "$refractamount", refractamount );
		}
	}
}
