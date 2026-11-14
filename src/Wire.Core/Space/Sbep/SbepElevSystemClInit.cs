using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Space.Sbep;

/// <summary>sources/spacebuild_sbep lua/entities/sbep_elev_system/cl_init.lua.</summary>
public partial class SbepElevSystem
{
	// include( "shared.lua" )
	//ENT.RenderGroup = RENDERMODE_TRANSALPHA

	public override void Draw()
	{

		DrawModel();

	}

	/*
	function ENT:GhostEntity()

		if self.Editable then
				GhostEnt = ents.Create( "prop_physics" )
					GhostEnt:SetColor(255,255,255,180)

			return GhostEnt

		end

	end
	*/
}
