// Copied verbatim from Facepunch sbox-public game/mount/source1/Assets/shaders/source1 (MIT, Copyright (c) 2025 Facepunch Studios Ltd): the
// engine's own port of the Source 1 shader. Only the include folder is renamed (gmod_source1), so it cannot clash with the mount's shaders/source1.
HEADER
{
	Description = "refract";
}

FEATURES
{
	#include "gmod_source1/refraction_features.hlsl"
}

MODES
{
	Forward();
}

COMMON
{
	#define S_SOURCE_CORE 0
	#define S_SOURCE_AFTERSHOCK 0
	#include "gmod_source1/refraction_common.hlsl"
}

VS
{
	#include "gmod_source1/refraction_vs.hlsl"
}

PS
{
	#include "gmod_source1/refraction_ps.hlsl"
}
