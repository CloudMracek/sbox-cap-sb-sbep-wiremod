using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Sbep;

/// <summary>sources/spacebuild_sbep lua/entities/wireless_gyropod/cl_init.lua.</summary>
public partial class WirelessGyropod
{
	// include('shared.lua')
	// ENT.RenderGroup = RENDERGROUP_OPAQUE

	public override void Draw()
	{
		DrawModel();
	}
}
