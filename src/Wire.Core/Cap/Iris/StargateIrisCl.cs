using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Iris;

/// <summary>lua/entities/stargate_iris/cl_init.lua</summary>
public partial class StargateIris
{
	// include("shared.lua");
	/// <summary>ENT.RenderGroup = RENDERGROUP_OPAQUE -- This FUCKING THING avoids the clipping bug I have had for ages since stargate BETA 1.0. DAMN!</summary>
	public const int RenderGroup = GmodConst.RENDERGROUP_OPAQUE;

	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
	// language.Add("stargate_iris",SGLanguage.GetMessage("stool_iris"));
	// end
}
