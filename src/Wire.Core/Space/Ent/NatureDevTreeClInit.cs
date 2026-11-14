using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>lua/entities/nature_dev_tree/cl_init.lua (the client part of NatureDevTree).</summary>
public partial class NatureDevTree
{
	// include('shared.lua')

	// ENT.RenderGroup = RENDERGROUP_BOTH
	public int RenderGroup = RENDERGROUP_BOTH;

	/// <summary>function ENT:Draw(bDontDrawModel) self:DoNormalDraw() end</summary>
	public void Draw( bool bDontDrawModel ) { DoNormalDraw(); }
	public override void Draw() => Draw( false );

	/// <summary>function ENT:DrawTranslucent(bDontDrawModel) if (bDontDrawModel) then return end self:Draw() end</summary>
	public void DrawTranslucent( bool bDontDrawModel = false )
	{
		if ( bDontDrawModel ) return;
		Draw();
	}

	/// <summary>function ENT:DoNormalDraw(bDontDrawModel) if (not bDontDrawModel) then self:DrawModel() end end</summary>
	public void DoNormalDraw( bool bDontDrawModel = false )
	{
		if ( !bDontDrawModel ) DrawModel();
	}
}
