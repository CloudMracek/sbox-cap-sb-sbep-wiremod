using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Sbep;

/// <summary>sources/spacebuild_sbep lua/entities/sbep_base_door/cl_init.lua.</summary>
public partial class SbepBaseDoor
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
