using Wire.Gmod;
using static Wire.Gmod.Gmod;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Rings;

/// <summary>
/// lua/effects/transportcore.lua: the light of a ring teleport, which ring_base's ReadyChecks starts with util.Effect("transportcore") at the
/// EndPos of both bases (Magnitude 1, 0 for the Atlantis transporter). A yellow-white sprite 600 wide fades in fast and out slower, with a
/// dynamic light under it. GAP: sprites/light_ignorez is a GMod base material that is not in the content (the engine layer draws its glow
/// texture for it, as for gmod_light).
/// </summary>
public sealed class TransportCore : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "transportcore", () => new TransportCore() );

	static readonly MaterialRef matLight = Material( "sprites/light_ignorez" );

	Vec3 Pos;
	double Alpha;
	bool Up;
	double Number;
	bool Atlantis;

	public override void Init( EffectData data )
	{
		var size = 600;
		Entity.SetCollisionBounds( new Vec3( -size, -size, -size ), new Vec3( size, size, size ) );

		Pos = data.GetOrigin();

		Alpha = 1;

		Up = true;

		Number = CurTime() + math.random( 100, 200 );
		if ( math.ceil( data.GetMagnitude() ) == 0 )
		{
			Atlantis = true;
		}
	}

	public override bool Think()
	{
		var dlight = DynamicLight( (int)Number ); // DynamicLight(self.Number): the index is truncated by the engine
		if ( dlight != null )
		{
			dlight.Pos = GetPos();
			dlight.r = 250;
			dlight.g = 211;
			dlight.b = 169;
			dlight.Brightness = 10;
			dlight.Decay = 5;
			if ( Atlantis ) { dlight.Size = 70; } else { dlight.Size = 150; }
			dlight.DieTime = CurTime() + 1;
		}

		if ( Up )
		{
			Alpha = Alpha + 15;
			if ( Alpha > 350 ) { Up = false; }
		}
		else
		{
			Alpha = Alpha - 10;
		}

		if ( Alpha < 0 ) { return false; }
		return true;
	}

	public override void Render()
	{
		render.SetMaterial( matLight );
		render.DrawSprite( Pos, 600, 600, GmodLib.Color( 244, 247, 172, math.Clamp( Alpha, 0, 255 ) ) );
	}
}
