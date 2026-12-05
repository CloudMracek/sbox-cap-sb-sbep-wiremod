// Copied verbatim from Facepunch sbox-public game/mount/source1/Assets/shaders/source1 (MIT, Copyright (c) 2025 Facepunch Studios Ltd): the
// engine's own port of the Source 1 shader. Only the include folder is renamed (gmod_source1), so it cannot clash with the mount's shaders/source1.
HEADER
{
	Description = "UnlitGeneric";
}

FEATURES
{
	#include "gmod_source1/generic_features.hlsl"
}

MODES
{
	Forward();
	Depth( S_MODE_DEPTH );
	ToolsShadingComplexity( "tools_shading_complexity.shader" );
}

COMMON
{
	#define S_SOURCE_VORTWARP 0
	#define S_SOURCE_TRANSITION 0
	#define S_SOURCE_UNLIT 1
	#include "gmod_source1/generic_common.hlsl"
}

VS
{
	#include "gmod_source1/generic_vs.hlsl"
}

PS
{
	#include "gmod_source1/generic_ps.hlsl"
}
