using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Sbep;

/// <summary>sources/spacebuild_sbep lua/entities/sbep_elev_housing/cl_init.lua.</summary>
public partial class SbepElevHousing
{
	// include( "shared.lua" )
	// ENT.RenderGroup = RENDERGROUP_BOTH
	public int RenderGroup = RENDERGROUP_BOTH;

	public override void Draw()
	{

		DrawModel();

	}

	public void DrawTranslucent()
	{
		DrawModel();
	}
}
