// Particles of particle_util / c_tracer view-space quads, placed in the world by ClientEffectsSystem: texture * vertex colour, alpha blended.
// Tested against depth, no depth write (ParticleMgr draws with the translucent pass, depth test on).
HEADER
{
	Description = "GMod particle, alpha blended";
}

MODES
{
	Forward();
}

FEATURES
{
}

COMMON
{
	#include "system.fxc"
	#include "common.fxc"
	#include "math_general.fxc"
}

struct VS_INPUT
{
	float3 vPositionWs			: POSITION < Semantic( PosXyz ); >;
	float4 vColor				: COLOR0 < Semantic( Color ); >;
	float4 vTexCoord			: TEXCOORD0 < Semantic( LowPrecisionUv ); >;
};

struct PS_INPUT
{
	float4 vColor				: COLOR0;
	float2 vTexCoord			: TEXCOORD0;

	#if ( PROGRAM == VFX_PROGRAM_VS )
		float4 vPositionPs		: SV_Position;
	#endif

	#if ( PROGRAM == VFX_PROGRAM_PS )
		float4 vPositionSs		: SV_Position;
	#endif
};

VS
{
	PS_INPUT MainVs( const VS_INPUT i )
	{
		PS_INPUT o;
		o.vPositionPs = Position3WsToPs( i.vPositionWs.xyz );
		o.vColor = i.vColor;
		o.vTexCoord = i.vTexCoord.xy;
		return o;
	}
}

PS
{
	CreateInputTexture2D( TextureColor, Srgb, 8, "", "_particle", "TextureColor", Default4( 1.0, 1.0, 1.0, 1.0 ) );
	Texture2D g_color < Attribute( "TextureColor" ); Channel( RGBA, Box( TextureColor ), Srgb ); OutputFormat( DXT5 ); SrgbRead( true ); >;

	RenderState( FillMode, SOLID );
	RenderState( CullMode, NONE );
	RenderState( DepthEnable, true );
	RenderState( DepthWriteEnable, false );
	RenderState( BlendEnable, true );
	RenderState( SrcBlend, SRC_ALPHA );
	RenderState( DstBlend, INV_SRC_ALPHA );
	RenderState( BlendOp, ADD );
	RenderState( SrcBlendAlpha, ZERO );
	RenderState( DstBlendAlpha, ONE );
	RenderState( BlendOpAlpha, ADD );

	float4 MainPs( PS_INPUT i ) : SV_Target0
	{
		return i.vColor * g_color.Sample( g_sDefault, i.vTexCoord );
	}
}
