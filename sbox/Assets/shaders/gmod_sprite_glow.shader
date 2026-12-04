// render.DrawSprite of a Sprite material with $spriterendermode 5/9 (kRenderGlow / kRenderWorldGlow, public/const.h):
// "src*a+dest -- No Z buffer checks". A world-space quad parallel to the view plane ($spriteorientation vp_parallel)
// around the point, texture * color, added to the frame without a depth test. Used by GateClientSystem.SpriteGlow.
// Geometry from core shaders/gizmo/gizmo_sprite.shader (point -> quad in the GS).
HEADER
{
	Description = "GMod Sprite, kRenderWorldGlow: additive, no Z";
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
	// xy: width, height in world units
	float4 vTexCoord			: TEXCOORD0 < Semantic( LowPrecisionUv ); >;
};

struct GS_INPUT
{
	float4 vPositionWs			: POSITION;
	float4 vColor				: COLOR0;
	float2 flSize				: TEXCOORD0;
};

struct PS_INPUT
{
	float4 vColor				: COLOR0;
	float2 vTexCoord			: TEXCOORD0;

	#if ( ( PROGRAM == VFX_PROGRAM_VS ) || ( PROGRAM == VFX_PROGRAM_GS ) )
		float4 vPositionPs		: SV_Position;
	#endif

	#if ( ( PROGRAM == VFX_PROGRAM_PS ) )
		float4 vPositionSs		: SV_Position;
	#endif
};

VS
{
	GS_INPUT MainVs( const VS_INPUT i )
	{
		GS_INPUT o;
		o.vPositionWs = float4( i.vPositionWs.xyz, 1 );
		o.flSize = i.vTexCoord.xy;
		o.vColor.rgb = SrgbGammaToLinear( i.vColor.rgb );
		o.vColor.a = i.vColor.a;
		return o;
	}
}

GS
{
	void Corner( out PS_INPUT o, GS_INPUT i, float2 vDelta )
	{
		float3 vRight = cross( g_vCameraDirWs, g_vCameraUpDirWs );
		float3 vPos = i.vPositionWs.xyz + 0.5 * i.flSize.x * vDelta.x * vRight + 0.5 * i.flSize.y * vDelta.y * g_vCameraUpDirWs;
		o.vPositionPs = Position3WsToPs( vPos );
		o.vColor = i.vColor;
		o.vTexCoord = float2( vDelta.x * 0.5 + 0.5, 0.5 - vDelta.y * 0.5 );
	}

	[maxvertexcount(4)]
	void MainGs( point GS_INPUT i[1], inout TriangleStream< PS_INPUT > triStream )
	{
		PS_INPUT o = ( PS_INPUT )0;
		Corner( o, i[0], float2( -1.0, 1.0 ) ); GSAppendVertex( triStream, o );
		Corner( o, i[0], float2( -1.0, -1.0 ) ); GSAppendVertex( triStream, o );
		Corner( o, i[0], float2( 1.0, 1.0 ) ); GSAppendVertex( triStream, o );
		Corner( o, i[0], float2( 1.0, -1.0 ) ); GSAppendVertex( triStream, o );
		GSRestartStrip( triStream );
	}
}

PS
{
	CreateInputTexture2D( TextureColor, Srgb, 8, "", "_sprite", "TextureColor", Default4( 1.0, 1.0, 1.0, 1.0 ) );
	Texture2D g_color < Attribute( "TextureColor" ); Channel( RGBA, Box( TextureColor ), Srgb ); OutputFormat( DXT5 ); SrgbRead( true ); >;

	RenderState( FillMode, SOLID );
	RenderState( CullMode, NONE );
	// No Z buffer checks
	RenderState( DepthEnable, false );
	RenderState( DepthWriteEnable, false );
	// src*a+dest
	RenderState( BlendEnable, true );
	RenderState( SrcBlend, SRC_ALPHA );
	RenderState( DstBlend, ONE );
	RenderState( BlendOp, ADD );
	RenderState( SrcBlendAlpha, ZERO );
	RenderState( DstBlendAlpha, ONE );
	RenderState( BlendOpAlpha, ADD );

	struct PS_OUTPUT
	{
		float4 vColor : SV_Target0;
	};

	PS_OUTPUT MainPs( PS_INPUT i )
	{
		PS_OUTPUT o;
		o.vColor = i.vColor * g_color.Sample( g_sDefault, i.vTexCoord );
		return o;
	}
}
