using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Sbep;

/// <summary>sources/spacebuild_sbep lua/entities/gyropod_advanced/cl_init.lua.</summary>
public partial class GyropodAdvanced
{
	// include('shared.lua')
	// ENT.RenderGroup = RENDERGROUP_OPAQUE

	public override void Draw()
	{
		DrawModel();
	}
}
