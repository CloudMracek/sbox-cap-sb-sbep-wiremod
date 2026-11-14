using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Sbep;

/// <summary>sources/spacebuild_sbep lua/entities/sbep_base_sprite/cl_init.lua.</summary>
public partial class SbepBaseSprite
{
	// include('shared.lua')
	// ENT.RenderGroup = RENDERGROUP_TRANSLUCENT
	public int RenderGroup = RENDERGROUP_TRANSLUCENT;

	static readonly Dictionary<string, (MaterialRef, int[])> MatTab = new()
	{
		["SWSH"] = (Material( "sprites/swshblue" ), new[] { 42, 30 }),
		["SWDH"] = (Material( "sprites/swdhgreen" ), new[] { 21, 30 }),
		["DWSH"] = (Material( "sprites/dwshred" ), new[] { 42, 15 }),
		["DWDH"] = (Material( "sprites/dwdhyellow" ), new[] { 42, 30 }),
		["INSR"] = (Material( "sprites/insert" ), new[] { 42, 15 }),

		["ESML"] = (Material( "sprites/esml" ), new[] { 35, 35 }),
		["ELRG"] = (Material( "sprites/elrg" ), new[] { 35, 35 }),

		["LRC1"] = (Material( "sprites/lrc1" ), new[] { 42, 30 }),
		["LRC2"] = (Material( "sprites/lrc1" ), new[] { 42, 30 }),
		["LRC3"] = (Material( "sprites/lrc3" ), new[] { 42, 30 }),
		["LRC4"] = (Material( "sprites/lrc3" ), new[] { 42, 30 }),
		["LRC5"] = (Material( "sprites/lrc5" ), new[] { 21, 30 }),
		["LRC6"] = (Material( "sprites/lrc5" ), new[] { 21, 30 }),

		["MBSH"] = (Material( "sprites/mbsh" ), new[] { 35, 35 }),

		["MOD1x1"] = (Material( "sprites/mod1x1" ), new[] { 35, 35 }),
		["MOD2x1"] = (Material( "sprites/mod2x1" ), new[] { 35, 35 }),
		["MOD3x1"] = (Material( "sprites/mod3x1" ), new[] { 35, 35 }),
		["MOD3x2"] = (Material( "sprites/mod3x2" ), new[] { 35, 35 }),
		["MOD1x1e"] = (Material( "sprites/esml" ), new[] { 35, 35 }),
		["MOD3x2e"] = (Material( "sprites/elrg" ), new[] { 35, 35 }),
	};

	// ENT.Mat = MatTab.SWSH[1]
	public MaterialRef Mat = MatTab["SWSH"].Item1;

	//ENT.Mat2 = Material( "cable/blue_elec" )

	public override void Draw()
	{
		var type = GetNWString( "SBEPSpriteType" ); // or "SWSH": a string is never false, so the default does not apply
		if ( !MatTab.ContainsKey( type ) ) return;
		Mat = MatTab[type].Item1;
		var dim1 = MatTab[type].Item2[0];
		var dim2 = MatTab[type].Item2[1];

		render.SetMaterial( Mat );
		render.DrawSprite( GetPos(), dim1, dim2, Color( 255, 255, 255, 255 ) );

		//render.SetMaterial( self.Mat2 )
		//render.DrawBeam( self:GetPos() , self:GetPos() + 50 * self:GetForward() , 10 , 0 , 0 , Color(255,255,255,255) )

		//render.DrawBeam( self:GetPos() , self:GetPos() + 30 * self:GetUp() , 10 , 0 , 0 , Color(255,255,255,255) )

	}

	public void DrawTranslucent()
	{

		Draw();

	}
}
