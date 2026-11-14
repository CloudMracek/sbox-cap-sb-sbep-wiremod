using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/base_rd3_entity/cl_init.lua, the part that needs no client Resource Distribution cache.
/// NOT translated yet (needs caf/addons/client/resourcedistribution.lua, surface, cam.Start3D2D, AddWorldTip, EyeTrace on the client):
/// ENT:Draw (Beam_Render, Wire_Render), ENT:DoNormalDraw (the overlay text and the 3D2D panel), ENT:Think (Wire_UpdateRenderBounds),
/// the CreateClientConVar("number_to_send") / ("number_to_hold") calls.
/// </summary>
public partial class BaseRd3Entity
{
	// ENT.RenderGroup = RENDERGROUP_BOTH
	public int RenderGroup = RENDERGROUP_BOTH;

	/// <summary>function ENT:DrawTranslucent(bDontDrawModel) if (bDontDrawModel) then return end self:Draw() end</summary>
	public void DrawTranslucent( bool bDontDrawModel = false )
	{
		if ( bDontDrawModel ) return;
		Draw();
	}

	/// <summary>function ENT:GetOOO() return self:GetNetworkedInt("OOO") or 0 end</summary>
	public int GetOOO() => GetNetworkedInt( "OOO" );
}
