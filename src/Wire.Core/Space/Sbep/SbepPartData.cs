using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Space.Sbep;

/// <summary>sources/spacebuild_sbep lua/autorun/sbep_part_data.lua: the attachment points of the SmallBridge, MedBridge and ModBridge parts, in the list SBEP_PartAssemblyData.</summary>
public static class SbepPartData
{
	/// <summary>The file level of sbep_part_data.lua.</summary>
	public static void Load()
	{
		// --[[ ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

		//         PART ASSEMBLER

		//     --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- */

		// --[[ I would recommend using an advanced text editor such as Notepad + +, with lua syntax highlighting, to aid in making sure brackets and
		//         general syntax are correct, and generally making the whole thing slightly less horrendous to read.
		// 		It has also just occurred to me that it would be beneficial to only do this when the tool is first equipped in any given game ,
		// 		at least clientside - preventing the vast amount of memory -hogging that is performed on load at the moment .]]--
		// --[[ TYPE CODES:Smallbridge:SWSH - Single width, single height
		// DWSH - Double width, single height
		// SWDH - Single width, double height
		// DWDH - Double width, double height
		// LRC1, LRC2, LRC3, LRC4, LRC5, LRC6 - Landing ramps 1 -6
		// ESML - Elevator, small
		// ELRG - Elevator, large
		// INSR - Insert Component

		// Medbridge :MBSH - Medium Bridge, Single Height

		// Modbridge:MOD1x1 - Modbridge, square peice
		// MOD2x1 -Modbridge, double width, single height
		// MOD3x1 - Modbridge, triple width, single height
		// MOD3x2 - Modbridge, triple width, double height
		// MOD1x1e - Modbridge, square peice elevator
		// MOD3x2e - Modbridge, triple width, single height elevator

		// ----------------------------------------------------------------------------------------------------------------------------------------
		// As you can see, there are currently no types assigned for Medbridge or Modbridge.To add a type, navigate to SBEP_Experimental / materials / sprites.Duplicate an existing VMT(essentially a text file ) and change its name to your new
		// type.Create an image for your type, and use VTFEdit to convert it to a VTF.( VTFs have to have dimensions that are powers of two -however, your
		// sprite can still be shown with the aspect ratio you want , so just convert it with the closest aspect ratio clamps you can see.Then, navigate to SBEP_Experimental / lua / entities / sbep_base_sprite.Open init.lua and add your new type to the SRT table at the top.Its value , true
		//         or false, is simply whether you want it to rotate or not -the elevator type has the ability to rotate in 90 degree increments , for example, whereas the rest
		// are all one -orientation - only.Then open cl_init .lua and make a new entry in the MatTab table at the top , for your new type .The Material() function gets yoursprite, so put the right
		//     filename in there, and then in the second entry , put the dimensions you want your sprite to be rendered with.Lastly, go to SBEP_Experimental / lua / weapons / gmod_tool / stools / sbep_part_assembler.lua and add the type to the table .I really need to redo huge chunks of this system.

		// -----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
		//     local EXB_PAD = {
		//         -- Example entries. The keys are the model paths - this is how the tool looks up the model - and the values are a table, which itself contains one table for each attachment point.
		//         Each point has a type, a position , and an orientation.( The latter two are both relative to the model origin .) MODEL PATHS MUST BE LOWER CASE.["MODEL PATH" ] = { { type = "TYPE CODE", pos = VECTOR POSITION, dir = ANGLE ORIENTATION } ,
		//     Second attachment point -{ type = "SWSH", pos = Vector(-334.8, 446.4, 0), dir = Angle(0, 90, 0) } } ,

		//     ["models/smallbridge/hulls_sw/sbhullcurvel.mdl"] = {
		//         { type = "SWSH", pos = Vector(446.4, -334.8, 0), dir = Angle(0, 0, 0) },
		//         { type = "SWSH", pos = Vector(-334.8, 446.4, 0), dir = Angle(0, 90, 0) }
		//     },

		//     ["models/smallbridge/hulls_sw/sbhullcurvel.mdl"] = {
		//         { type = "SWSH", pos = Vector(446.4, -334.8, 0), dir = Angle(0, 0, 0) },
		//         { type = "SWSH", pos = Vector(-334.8, 446.4, 0), dir = Angle(0, 90, 0) }
		//     }

		//     Note the structure - the nested tables , and the commas on all except the last entry, are all very important - if you miss a comma , or a bracket, it won 't parse, so test it after you modify it.

		//     }

		//     for k, v in pairs(EXDB_PAD) do -- Adds all the data in the Examblebridge table to the list
		//         if v ~= {} then
		//             list.Set("SBEP_PartAssemblyData", k, v)
		//         end
		//     end


		// ]]
		//---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
		// /																	SMALLBRIDGE															      --/
		//---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
		var SMB_PAD = new Dictionary<string, object?>
		{
			["models/smallbridge/hulls_sw/sbhullcurvel.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(446.4, -334.8, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-334.8, 446.4, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/hulls_sw/sbhullcurvem.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(334.8, -223.2, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-223.2, 334.8, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/hulls_sw/sbhullcurves.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(223.2, -111.6, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 223.2, 0), ["dir"] = Angle(0, 90, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/hulls_sw/sbhulle05.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(55.8, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-55.8, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hulls_sw/sbhulle1.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hulls_sw/sbhulle2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hulls_sw/sbhulle3.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(334.8, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-334.8, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hulls_sw/sbhulle4.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(446.4, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-446.4, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/hulls_sw/sbhulledh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hulls_sw/sbhulledh05.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(55.8, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(-55.8, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hulls_sw/sbhulledh2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(223.2, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(-223.2, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hulls_sw/sbhulledh3.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(334.8, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(-334.8, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hulls_sw/sbhulledh4.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(446.4, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(-446.4, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/hulls_sw/sbhulleflip.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 180) }
			},
			["models/smallbridge/hulls_sw/sbhullend.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) } },
			["models/smallbridge/hulls_sw/sbhullenddh.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) } },
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/hulls_sw/sbhullr.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/hulls_sw/sbhullrdh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(0, 111.6, 65.1), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/hulls_sw/sbhullrtri.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/hulls_sw/sbhullslanthalfl.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 55.8, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, -55.8, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hulls_sw/sbhullslanthalfr.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, -55.8, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 55.8, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hulls_sw/sbhullslantl.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 111.6, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, -111.6, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hulls_sw/sbhullslantr.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, -111.6, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 111.6, 0), ["dir"] = Angle(0, 180, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/hulls_sw/sbhullt.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, -111.6, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/hulls_sw/sbhulltdh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(0, 111.6, 65.1), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/hulls_sw/sbhulltdl.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, -223.2, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 223.2, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/hulls_sw/sbhulltdldw.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, -223.2, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 223.2, 0), ["dir"] = Angle(0, 90, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/hulls_sw/sbhulltri1.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-74.4, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/hulls_sw/sbhulltri2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-74.4, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(37.2, 64.432, 0), ["dir"] = Angle(0, 60, 0) }
			},
			["models/smallbridge/hulls_sw/sbhulltri3.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-74.4, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(37.2, 64.43, 0), ["dir"] = Angle(0, 60, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(37.2, -64.43, 0), ["dir"] = Angle(0, -60, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/hulls_sw/sbhullx.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, -111.6, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/hulls_sw/sbhullxdh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(0, -111.6, 65.1), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(0, 111.6, 65.1), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/hulls_sw/sbhullxdl.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, -223.2, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 223.2, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/hulls_sw/sbhullxdldw.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, -111.6, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "INSR", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 0, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/hulls_dw/sbhulldwe05.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(55.8, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-55.8, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hulls_dw/sbhulldwe1.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "INSR", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/hulls_dw/sbhulldwe2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hulls_dw/sbhulldwe3.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(334.8, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-334.8, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hulls_dw/sbhulldwe4.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(446.4, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-446.4, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/hulls_dw/sbhulldwedh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hulls_dw/sbhulldwedh05.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(55.8, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-55.8, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hulls_dw/sbhulldwedh2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(223.2, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-223.2, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hulls_dw/sbhulldwedh3.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(334.8, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-334.8, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hulls_dw/sbhulldwedh4.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(446.4, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-446.4, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/hulls_dw/sbhulldweflip.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 180) }
			},
			["models/smallbridge/hulls_dw/sbhulldwend.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) } },
			["models/smallbridge/hulls_dw/sbhulldwend2.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) } },
			["models/smallbridge/hulls_dw/sbhulldwenddh.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) } },
			["models/smallbridge/hulls_dw/sbhulldwenddh2.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(223.2, 0, 65.1), ["dir"] = Angle(0, 0, 0) } },
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/hulls_dw/sbhulldwr.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 223.2, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/hulls_dw/sbhulldwrdh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(223.2, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(0, 223.2, 65.1), ["dir"] = Angle(0, 90, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/hulls_dw/sbhulldwt.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, -223.2, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 223.2, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/hulls_dw/sbhulldwtdh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(223.2, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(0, -223.2, 65.1), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(0, 223.2, 65.1), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/hulls_dw/sbhulldwtdl.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, -223.2, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 223.2, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/hulls_dw/sbhulldwtsl.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, -111.6, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "INSR", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 0, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/hulls_dw/sbhulldwx.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, -223.2, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 223.2, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/hulls_dw/sbhulldwxdh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(223.2, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-223.2, 0, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(0, -223.2, 65.1), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(0, 223.2, 65.1), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/hulls_dw/sbhulldwxdl.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, -223.2, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 223.2, 0), ["dir"] = Angle(0, 90, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/ship parts/sbcockpit1.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/ship parts/sbcockpit2.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/ship parts/sbcockpit2o.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/ship parts/sbcockpit2or.mdl"] = new List<object?> {},
			["models/smallbridge/ship parts/sbcockpit3.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "INSR", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 0, 0) }
			},
			["models/smallbridge/ship parts/sbcockpit4.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-27.9, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/ship parts/sbcockpit5dw.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/ship parts/sbcockpith2.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) } },
			["models/smallbridge/ship parts/sbcockpitw2h2.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) } },
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/ship parts/sbengine1.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/ship parts/sbengine2.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/ship parts/sbengine2o.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/ship parts/sbengine2or.mdl"] = new List<object?> {},
			["models/smallbridge/ship parts/sbengine3.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/ship parts/sbengine4dw.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/ship parts/sbengine4l.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/ship parts/sbengine4m.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/ship parts/sbengine4r.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/ship parts/sbengine5.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/ship parts/sbengine5dwdh.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/ship parts/sbengine42h.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) } },
			["models/smallbridge/ship parts/sbenginebo.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/mandrac/smallbridgeaddon/sbenginemsw.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-55.8, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/mandrac/smallbridgeaddon/sbenginecdw.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, -111.6, 0), ["dir"] = Angle(0, -90, 0) } },
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/ship parts/sbhulldsdwe.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "INSR", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/ship parts/sbhulldsdwe2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/ship parts/sbhulldse.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/ship parts/sbhulldse2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/ship parts/sbhulldseb.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/ship parts/sbhulldsp.mdl"] = new List<object?> {},
			["models/smallbridge/ship parts/sbhulldsp2.mdl"] = new List<object?> {},
			["models/smallbridge/ship parts/sbhulldst.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, -111.6, 0), ["dir"] = Angle(0, 270, 0) }
			},
			["models/smallbridge/ship parts/sbhulldoorevad.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(-13.95, 0, 0), ["dir"] = Angle(180, 0, 0) } },
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/ship parts/sblandramp.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "LRC1", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/ship parts/sblandrampdw.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "LRC3", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/ship parts/sblandrampdwdh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "LRC5", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/ship parts/sblandrampp.mdl"] = new List<object?> {},
			["models/smallbridge/ship parts/sblandramppdw.mdl"] = new List<object?> {},
			["models/smallbridge/ship parts/sblandramppdwdh.mdl"] = new List<object?> {},
			["models/smallbridge/ship parts/sblanduramp.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "LRC2", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/ship parts/sblandurampdw.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "LRC4", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/ship parts/sblandurampdwdh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "LRC6", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/panels/1w2wpanel.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(4.65, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-4.65, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/panels/2w2hsplitter1.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(4.65, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-4.65, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/panels/2w2hsplitter2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(4.65, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(-4.65, 111.6, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(-4.65, -111.6, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/mandrac/smallbridgeaddon/2room.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "INSR", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(0, 180, 0) } },
			["models/mandrac/smallbridgeaddon/sbcockpit3addon.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "INSR", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(0, 180, 0) } },
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/splitters/sbconvmb.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(111.6, 0, 128.0), ["dir"] = Angle(0, 0, 0) }
			},
			["models/smallbridge/splitters/sbconvmbdh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(-111.6, 0, 130.2), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(111.6, 0, 128.0), ["dir"] = Angle(0, 0, 0) }
			},
			["models/smallbridge/splitters/sbconvmbdw.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(111.6, 0, 128.0), ["dir"] = Angle(0, 0, 0) }
			},
			["models/smallbridge/splitters/sbconvmbdwdh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-111.6, 0, 130.2), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(111.6, 0, 128.0), ["dir"] = Angle(0, 0, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/splitters/sbsplit2s-2sw.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 111.6, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 111.6, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, -111.6, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, -111.6, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/splitters/sbsplit2s-dw.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 111.6, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, -111.6, 0), ["dir"] = Angle(0, 180, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/splitters/sbsplitdws-dhd.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 130.2), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/splitters/sbsplitdws-dhm.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/splitters/sbsplitdws-dhu.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/splitters/sbsplits-dhd.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 130.2), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/splitters/sbsplits-dhm.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/splitters/sbsplits-dhu.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/splitters/sbsplits-dw.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/splitters/sbsplits-dwa.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/splitters/sbsplits-dwdh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/splitters/sbsplitv.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 111.6, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, -111.6, 0), ["dir"] = Angle(0, 0, 0) }
			},
			["models/smallbridge/splitters/sbsplitvdh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(-111.6, 111.6, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(-111.6, -111.6, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/splitters/sbsplitvw.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 167.4, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, -167.4, 0), ["dir"] = Angle(0, 0, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/height transfer/sbhtcramp.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 111.6, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 111.6, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, -111.6, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, -111.6, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/height transfer/sbhtcramp2d.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 334.8, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 334.8, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, -334.8, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, -334.8, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/height transfer/sbhtcramp2u.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 334.8, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 334.8, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, -334.8, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, -334.8, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/height transfer/sbhtcrampdl.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(223.2, 111.6, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-223.2, 111.6, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(223.2, -111.6, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-223.2, -111.6, 0), ["dir"] = Angle(0, 180, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/height transfer/sbhtramp.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, -65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/height transfer/sbhtramp05.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, -65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/height transfer/sbhtrampdw.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, -65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/height transfer/sbhtrampdw05.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/height transfer/sbhtsdwrampd.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, -65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/height transfer/sbhtsdwrampm.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, -65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/height transfer/sbhtsdwrampu.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, -65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, -65.1), ["dir"] = Angle(0, 180, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/height transfer/sbhtsrampd.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, -65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/height transfer/sbhtsrampm.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, -65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/height transfer/sbhtsrampu.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, -65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, -65.1), ["dir"] = Angle(0, 180, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/height transfer/sbhtsrampz.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 130.2), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 130.2), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/height transfer/sbhtsrampzdh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 130.2), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/height transfer/sbhtsrampzdw.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 130.2), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, 130.2), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/height transfer/sbhtsrampzdwdh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, 130.2), ["dir"] = Angle(0, 180, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/panels/sbdoor.mdl"] = new List<object?> {},
			["models/smallbridge/panels/sbdoorsquare.mdl"] = new List<object?> {},
			["models/smallbridge/panels/sbdoorwide.mdl"] = new List<object?> {},
			["models/smallbridge/panels/sbpaneldbsmall.mdl"] = new List<object?> {},
			["models/smallbridge/panels/sbpaneldh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/panels/sbpaneldhdw.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/panels/sbpaneldockin.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/panels/sbpaneldockout.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/panels/sbpaneldoor.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/panels/sbpaneldoordh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/panels/sbpaneldoordhdw.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/panels/sbpaneldoordw.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/panels/sbpaneldoordw2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/panels/sbpaneldooriris.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/panels/sbpaneldoorsquare.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/panels/sbpaneldoorsquaredw.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/panels/sbpaneldoorsquaredw2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/panels/sbpaneldoorwide.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/panels/sbpaneldoorwide2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/panels/sbpaneliris.mdl"] = new List<object?> {},
			["models/smallbridge/panels/sbpanelsolid.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/panels/sbpanelsoliddw.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/elevators_small/sbselevb.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/smallbridge/elevators_small/sbselevbe.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/smallbridge/elevators_small/sbselevbedh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, 195.3), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/smallbridge/elevators_small/sbselevbedw.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/smallbridge/elevators_small/sbselevbr.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/smallbridge/elevators_small/sbselevbt.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, -111.6, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/smallbridge/elevators_small/sbselevbx.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, -111.6, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/elevators_small/sbselevm.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_small/sbselevme.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_small/sbselevmedh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, 195.3), ["dir"] = Angle(-90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_small/sbselevmedw.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_small/sbselevmr.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_small/sbselevmt.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, -111.6, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_small/sbselevmx.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, -111.6, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/elevators_small/sbselevp0.mdl"] = new List<object?> {},
			["models/smallbridge/elevators_small/sbselevp1.mdl"] = new List<object?> {},
			["models/smallbridge/elevators_small/sbselevp2e.mdl"] = new List<object?> {},
			["models/smallbridge/elevators_small/sbselevp2esl.mdl"] = new List<object?> {},
			["models/smallbridge/elevators_small/sbselevp2r.mdl"] = new List<object?> {},
			["models/smallbridge/elevators_small/sbselevp3.mdl"] = new List<object?> {},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/elevators_small/sbselevs.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_small/sbselevs2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, 130.2), ["dir"] = Angle(-90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, -130.2), ["dir"] = Angle(90, 0, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/elevators_small/sbselevslant.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 0, 260.4), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-223.2, 0, 260.4), ["dir"] = Angle(0, 180, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/elevators_small/sbselevt.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_small/sbselevte.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_small/sbselevtedh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(111.6, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWDH", ["pos"] = Vector(-111.6, 0, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_small/sbselevtedw.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_small/sbselevtr.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_small/sbselevtt.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, -111.6, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_small/sbselevtx.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, -111.6, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/elevators_large/sblelevb.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/smallbridge/elevators_large/sblelevbe.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/smallbridge/elevators_large/sblelevbedh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(223.2, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-223.2, 0, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, 195.3), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/smallbridge/elevators_large/sblelevbr.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 223.2, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/smallbridge/elevators_large/sblelevbt.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, -223.2, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 223.2, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/smallbridge/elevators_large/sblelevbx.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, -223.2, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 223.2, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/elevators_large/sblelevm.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_large/sblelevme.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_large/sblelevmedh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(223.2, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-223.2, 0, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, 195.3), ["dir"] = Angle(-90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_large/sblelevmr.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 223.2, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_large/sblelevmt.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, -223.2, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 223.2, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_large/sblelevmx.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, -223.2, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 223.2, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/elevators_large/sblelevp0.mdl"] = new List<object?> {},
			["models/smallbridge/elevators_large/sblelevp1.mdl"] = new List<object?> {},
			["models/smallbridge/elevators_large/sblelevp2e.mdl"] = new List<object?> {},
			["models/smallbridge/elevators_large/sblelevp2r.mdl"] = new List<object?> {},
			["models/smallbridge/elevators_large/sblelevp3.mdl"] = new List<object?> {},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/elevators_large/sblelevs.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_large/sblelevs2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, 130.2), ["dir"] = Angle(-90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, -130.2), ["dir"] = Angle(90, 0, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/elevators_large/sblelevt.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_large/sblelevte.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_large/sblelevtedh.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(223.2, 0, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-223.2, 0, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_large/sblelevtr.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 223.2, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_large/sblelevtt.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, -223.2, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 223.2, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/elevators_large/sblelevtx.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, -223.2, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(0, 223.2, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "ELRG", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/hangars/sbdb1l.mdl"] = new List<object?> {},
			["models/smallbridge/hangars/sbdb1ls.mdl"] = new List<object?> {},
			["models/smallbridge/hangars/sbdb1m.mdl"] = new List<object?> {},
			["models/smallbridge/hangars/sbdb1m1.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/hangars/sbdb1m12.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 130.2), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hangars/sbdb1r.mdl"] = new List<object?> {},
			["models/smallbridge/hangars/sbdb1rs.mdl"] = new List<object?> {},
			["models/smallbridge/hangars/sbdb2l.mdl"] = new List<object?> {},
			["models/smallbridge/hangars/sbdb2m.mdl"] = new List<object?> {},
			["models/smallbridge/hangars/sbdb2mdw.mdl"] = new List<object?> {},
			["models/smallbridge/hangars/sbdb2r.mdl"] = new List<object?> {},
			["models/smallbridge/hangars/sbdb3m.mdl"] = new List<object?> {},
			["models/smallbridge/hangars/sbdb3mdw.mdl"] = new List<object?> {},
			["models/smallbridge/hangars/sbdb3mx.mdl"] = new List<object?> {},
			["models/smallbridge/hangars/sbdb3mxdw.mdl"] = new List<object?> {},
			["models/smallbridge/hangars/sbdb3side.mdl"] = new List<object?> {},
			["models/smallbridge/hangars/sbdb4l.mdl"] = new List<object?> {},
			["models/smallbridge/hangars/sbdb4m.mdl"] = new List<object?> {},
			["models/smallbridge/hangars/sbdb4mdw.mdl"] = new List<object?> {},
			["models/smallbridge/hangars/sbdb4r.mdl"] = new List<object?> {},
			["models/smallbridge/hangars/sbdbcomp1.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-446.4, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-446.4, 0, 130.2), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hangars/sbdbseg1s.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 130.2), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hangars/sbdbseg1ss.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 130.2), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/hangars/sbdbseg2s.mdl"] = new List<object?> {},
			["models/smallbridge/hangars/sbdbseg3s.mdl"] = new List<object?> {},
			["models/smallbridge/hangars/sbdbseg4s.mdl"] = new List<object?> {},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/life support/sbhullcache.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/experimental/hulls_sw/sbhullend.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) } },
			["models/smallbridge/cohesion/hulls_sw/sbhullendf1.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) } },
			["models/smallbridge/experimental/hulls_sw/sbhulle05.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(55.8, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-55.8, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/experimental/hulls_sw/sbhulle1.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/cohesion/hulls_sw/sbhulle1f1.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/cohesion/hulls_sw/sbhulle1f2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/experimental/hulls_sw/sbhullr.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/cohesion/hulls_sw/sbhullrf1.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/cohesion/hulls_sw/sbhullrf2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/cohesion/hulls_sw/sbhullrf2a.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/cohesion/hulls_sw/sbhullrf3.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/experimental/hulls_sw/sbhullt.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/cohesion/hulls_sw/sbhulltf1.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/cohesion/hulls_sw/sbhulltf2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/cohesion/hulls_sw/sbhulltf3.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/experimental/hulls_sw/sbhullx.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, -111.6, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/cohesion/hulls_sw/sbhullxf1.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, -111.6, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/cohesion/hulls_sw/sbhullxf2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(111.6, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-111.6, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, -111.6, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 111.6, 0), ["dir"] = Angle(0, 90, 0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/smallbridge/station parts/sbbayaps.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(55.8, 0, 0), ["dir"] = Angle(0, 0, 0) } },
			["models/smallbridge/station parts/sbbaydps.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(55.8, 0, 0), ["dir"] = Angle(0, 0, 0) } },
			["models/smallbridge/station parts/sbbridgecomm.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-18.6, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/station parts/sbbridgecommdw.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-18.6, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/station parts/sbbridgecommelev.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(46.5, 0, -65.1), ["dir"] = Angle(90, 0, 0) } },
			["models/smallbridge/station parts/sbbridgesphere.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/station parts/sbbridgevisor.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/smallbridge/station parts/sbbridgevisorb.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) } },
			["models/smallbridge/station parts/sbbridgevisorm.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, 65.1), ["dir"] = Angle(-90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/station parts/sbbridgevisort.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, -65.1), ["dir"] = Angle(90, 0, 0) } },
			["models/smallbridge/station parts/sbdockcs.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(223.2, 0, -9.3), ["dir"] = Angle(0, 0, 0) } },
			["models/smallbridge/station parts/sbhangarld.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(223.2, 334.8, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-223.2, 334.8, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(223.2, -334.8, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-223.2, -334.8, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/station parts/sbhangarlu.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(223.2, 0, 130.2), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-223.2, 0, 130.2), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(223.2, 334.8, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-223.2, 334.8, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(223.2, -334.8, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-223.2, -334.8, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/station parts/sbhangarlud.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(223.2, 0, 130.2), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-223.2, 0, 130.2), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(223.2, 334.8, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-223.2, 334.8, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(223.2, -334.8, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-223.2, -334.8, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/station parts/sbhangarlud2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(223.2, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-223.2, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(223.2, 0, 130.2), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWSH", ["pos"] = Vector(-223.2, 0, 130.2), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(223.2, 446.4, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-223.2, 446.4, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(223.2, -446.4, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(-223.2, -446.4, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/smallbridge/station parts/sbhubl.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(558, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-558, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, -558, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 558, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/station parts/sbhuble.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(558, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-558, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, -558, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 558, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, 195.3), ["dir"] = Angle(-90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "ESML", ["pos"] = Vector(0, 0, -195.3), ["dir"] = Angle(90, 0, 0) }
			},
			["models/smallbridge/station parts/sbhubls.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(558, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-558, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, -558, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 558, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/station parts/sbhubs.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(334.8, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-334.8, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, -334.8, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 334.8, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/smallbridge/station parts/sbrooml1.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "DWDH", ["pos"] = Vector(409.2, 0, 120.9), ["dir"] = Angle(0, 0, 0) } },
			["models/smallbridge/station parts/sbroomsgc.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-446.4, 0, 325.5), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(892.8, 446.4, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-446.4, 446.4, 65.1), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(892.8, -446.4, 65.1), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-446.4, -446.4, 65.1), ["dir"] = Angle(0, 180, 0) }
			},
			["models/mandrac/smallbridgeaddon/biodome.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(1004.4, 0, -139.963), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(-1004.4, 0, -139.963), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, -1004.4, -139.963), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(0, 1004.4, -139.963), ["dir"] = Angle(0, 90, 0) }
			}

			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
		};

		foreach ( var (m, D) in SMB_PAD ) // for m, D in pairs(SMB_PAD) do -- Adds all the data in the Smallbridge table to the list
		{
			if ( D != (object)new List<object?>() ) // if D ~= {} then
			{
				list.Set( "SBEP_PartAssemblyData", m, D ); // list.Set("SBEP_PartAssemblyData", m, D)
			}
		}


		//---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
		// /																	MEDBRIDGE															      --/
		//---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
		var MEDB_PAD = new Dictionary<string, object?>
		{
			["models/spacebuild/medbridge2_emptyhull.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, 128.0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256.0, 0, 128.0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/spacebuild/medbridge2_emptyhull_90.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256.0, 0, 128.0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, -256.0, 128.0), ["dir"] = Angle(0, 270, 0) }
			},
			["models/spacebuild/medbridge2_emptyhull_t.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, -256.0, 128.0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256.0, 0, 128.0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, 256.0, 128.0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/spacebuild/medbridge2_emptyhull_x.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, 128.0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256.0, 0, 128.0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, -256.0, 128.0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, 256.0, 128.0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/spacebuild/medbridge2_compflathull.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, 128.0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256.0, 0, 128.0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/spacebuild/medbridge2_fighterbay.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(384.0, 0, 128.0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-384.0, 0, 128.0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/spacebuild/medbridge2_fighterbay_noglass.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(384.0, 0, 128.0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-384.0, 0, 128.0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/spacebuild/medbridge2_fighterbay2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(384.0, 0, 128.0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-384.0, 0, 128.0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/spacebuild/medbridge2_fighterbay2_noglass.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(384.0, 0, 128.0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-384.0, 0, 128.0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/spacebuild/medbridge2_enginehull.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, 0, 128.0), ["dir"] = Angle(0, 0, 0) } },
			["models/spacebuild/medbridge2_enginehull4.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, 128.0), ["dir"] = Angle(0, 0, 0) } },
			["models/spacebuild/medbridge2_enginehull2.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256.0, 0, 128.0), ["dir"] = Angle(0, 180, 0) } },
			["models/spacebuild/medbridge2_angularbridge.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, 128.0), ["dir"] = Angle(0, 0, 0) } },
			["models/spacebuild/medbridge2_longbridge.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, 128.0), ["dir"] = Angle(0, 0, 0) } },
			["models/spacebuild/medbridge2.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256.0, 0, 128.0), ["dir"] = Angle(0, 180, 0) } },
			["models/spacebuild/medbridge2_midsectionbridge.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(384.0, 0, 128.0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-384.0, 0, 128.0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/spacebuild/medbridge2_fighterbay3transcap.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, -13.0), ["dir"] = Angle(0, 0, 0) } },
			["models/spacebuild/medbridge2_fighterbay3.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(796.0, 0, 123.0), ["dir"] = Angle(0, 0, 0) } },
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/slyfo/straighthull.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, -256.0, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, 256.0, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/slyfo/ljoint.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-226.0, -29.0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(29.0, 226.0, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/slyfo/tjoint.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(29.0, -256.0, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-226.0, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(29.0, 256.0, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/slyfo/xjoint.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256.0, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, -256.0, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, 256.0, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/slyfo/longlass.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, 256.0, 0), ["dir"] = Angle(0, 90, 0) } },
			["models/slyfo/longnoglass.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, 256.0, 0), ["dir"] = Angle(0, 90, 0) } },
			["models/slyfo/inversebay.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, 6.0), ["dir"] = Angle(0, 0, 180) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256.0, 0, 6.0), ["dir"] = Angle(0, 180, 180) }
			},
			["models/slyfo/mcpdropbay.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, 8.0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256.0, 0, 8.0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/slyfo/mcpdropglass.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, 8.0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256.0, 0, 8.0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/slyfo/doublehatch.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, -256.0, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, 256.0, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/spacebuild/nova/hull_lift1.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, -256.0, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, 256.0, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/slyfo/gallant_class_engine6.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, 128.0), ["dir"] = Angle(0, 0, 0) } },
			["models/slyfo/gallant_class_engine4.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, 0), ["dir"] = Angle(0, 0, 0) } },
			["models/slyfo/gallant_class_engine3.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, -34.0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256.0, 0, -34.0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/slyfo/matthewengineshort.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, -256.0, -8.0), ["dir"] = Angle(0, 270, 0) } },
			["models/slyfo/matthewenginelong.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, -301.0, -8.0), ["dir"] = Angle(0, 270, 0) } },
			["models/slyfo/combat_cockpit_small.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-205.0, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/slyfo/cockpit_smround.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-165.0, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/slyfo/cruisercockpit.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, -215.0, 0), ["dir"] = Angle(0, 270, 0) } },
			["models/slyfo/slypaneldoor1.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, 0, 128.0), ["dir"] = Angle(0, 180, 0) } },
			["models/slyfo/hangar1.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256.0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/slyfo/minelayer.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, -256.0, 128.0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, 256.0, 128.0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/slyfo/doublesideopen.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, -256.0, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, 256.0, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/slyfo/longhangar.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(575.0, 0, 0), ["dir"] = Angle(0, 0, 0) } },
			["models/slyfo/doublehull.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, -256.0, 128.0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, 256.0, 128.0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, -256.0, -128.0), ["dir"] = Angle(0, 270, 180) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, 256.0, -128.0), ["dir"] = Angle(0, 90, 180) }
			},
			["models/slyfo/doublehullramp.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, 128.0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256.0, 0, 128.0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, -128.0), ["dir"] = Angle(0, 0, 180) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256.0, 0, -128.0), ["dir"] = Angle(0, 180, 180) }
			},
			["models/slyfo/tjointdouble.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(29.0, -256.0, 128.0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-226.0, 0, 128.0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(29.0, 256.0, 128.0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(29.0, -256.0, -128.0), ["dir"] = Angle(0, 270, 180) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-226.0, 0, -128.0), ["dir"] = Angle(0, 180, 180) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(29.0, 256.0, -128.0), ["dir"] = Angle(0, 90, 180) }
			},
			["models/slyfo/xjointdouble.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, -256.0, 128.0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, 256.0, 128.0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, -256.0, -128.0), ["dir"] = Angle(0, 270, 180) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, 256.0, -128.0), ["dir"] = Angle(0, 90, 180) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, 128.0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256.0, 0, 128.0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, -128.0), ["dir"] = Angle(0, 0, 180) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256.0, 0, -128.0), ["dir"] = Angle(0, 180, 180) }
			},
			["models/slyfo/gallant_class_engine2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, 128.0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256.0, 0, 128.0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 0, -128.0), ["dir"] = Angle(0, 0, 180) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256.0, 0, -128.0), ["dir"] = Angle(0, 180, 180) }
			},
			["models/slyfo/gallant_class_engine5.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 3, 128.0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256.0, 3, -128.0), ["dir"] = Angle(0, 0, 180) }
			},
			["models/slyfo/fishfacemki.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(277.0, 0, 127.0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(277.0, 0, -127.0), ["dir"] = Angle(0, 0, 180) }
			},
			["models/slyfo/inverter.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, -256.0, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, 256.0, 0), ["dir"] = Angle(0, 90, 180) }
			},
			["models/slyfo/hangar2.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(128.0, 0, 128.0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-384.0, 0, 128.0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(128.0, 0, -128.0), ["dir"] = Angle(0, 0, 180) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-384.0, 0, -128.0), ["dir"] = Angle(0, 180, 180) }
			},
			["models/slyfo/hangar3.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(128.0, 0, 128.0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-384.0, 0, 128.0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(128.0, 0, -128.0), ["dir"] = Angle(0, 0, 180) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-384.0, 0, -128.0), ["dir"] = Angle(0, 180, 180) }
			},
			["models/spacebuild/nova/hull_lift_double.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, -384.0, 128.0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, 128.0, 128.0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, -384.0, -128.0), ["dir"] = Angle(0, 270, 180) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, 128.0, -128.0), ["dir"] = Angle(0, 90, 180) }
			},
			["models/slyfo/gallant_class_engine1.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(419.0, 0, 128.0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(419.0, 0, -128.0), ["dir"] = Angle(0, 0, 180) }
			},
			//-----------------------------------------------
			//	Copper's Additions (Medbridge)     --
			//-----------------------------------------------
			["models/punisher239/punisher239_bridge_zeppeline_end_noramp.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256,0,128), ["dir"] = Angle(0,0,0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256,0,128), ["dir"] = Angle(0,180,0) }
			},
			["models/punisher239/punisher239_bridge_zeppeline_end_ramp.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256,0,128), ["dir"] = Angle(0,0,0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256,0,128), ["dir"] = Angle(0,180,0) }
			},
			["models/punisher239/punisher239_bridge_zeppeline_mid_noramp.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256,0,128), ["dir"] = Angle(0,0,0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256,0,128), ["dir"] = Angle(0,180,0) }
			},
			["models/punisher239/punisher239_bridge_zeppeline_mid_ramp.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256,0,128), ["dir"] = Angle(0,0,0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256,0,128), ["dir"] = Angle(0,180,0) }
			},
			["models/punisher239/punisher239_engine_lms.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256,0,128), ["dir"] = Angle(0,180,0) }, },
			["models/punisher239/punisher239_mbshramp1.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256,0,0), ["dir"] = Angle(180,180,0) }, },
			["models/sbep_community/d12mbbridge.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0,0,128), ["dir"] = Angle(0,0,0) } },
			["models/sbep_community/d12mbcubconsingle.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256,0,128), ["dir"] = Angle(0,0,0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256,0,128), ["dir"] = Angle(0,180,0) }
			},
			["models/sbep_community/d12mbdome.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256,0,128), ["dir"] = Angle(0,0,0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256,0,128), ["dir"] = Angle(0,180,0) }
			},
			["models/sbep_community/d12mbsframe.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(256,0,128), ["dir"] = Angle(0,0,0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-256,0,128), ["dir"] = Angle(0,180,0) }
			},
			["models/sbep_community/d12singengine.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(120,0,128), ["dir"] = Angle(0,0,0) }, },
			["models/slyfo/airlock.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(129,0,0), ["dir"] = Angle(0,0,0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-129,0,0), ["dir"] = Angle(0,180,0) }
			},
			["models/slyfo/airlock_docksys.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(30,0,0), ["dir"] = Angle(0,0,0) }, },
			["models/slyfo/backhatch_engine.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(215,0,0), ["dir"] = Angle(0,0,0) }, },
			["models/slyfo/backhatch_ramp.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(215,0,0), ["dir"] = Angle(0,0,0) }, },
			["models/slyfo/biodome.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-550,0,121), ["dir"] = Angle(0,180,0) }, },

			["models/slyfo/bottomless.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, -256.0, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(0, 256.0, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/slyfo/capturehull1.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-595,0,-25), ["dir"] = Angle(0,180,0) }, },
			["models/slyfo/cockpit_lground.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-209,0,128), ["dir"] = Angle(0,180,0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-209,0,-128), ["dir"] = Angle(0,180,0) }
			},
			["models/slyfo/cockpit_sideround.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-209,128,0), ["dir"] = Angle(0,180,90) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-209,-128,0), ["dir"] = Angle(0,180,90) }
			},
			["models/slyfo/doubleclamp.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(235,0,35), ["dir"] = Angle(0,0,0) }, },
			["models/slyfo/doubleclamp_x.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(235,0,35), ["dir"] = Angle(0,0,0) },
				new Dictionary<string, object?> { ["type"] = "MBSH", ["pos"] = Vector(-235,0,35), ["dir"] = Angle(0,180,0) }
			},
			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
		};

		foreach ( var (m, D) in MEDB_PAD ) // for m, D in pairs(MEDB_PAD) do -- Adds all the data in the Medbridge table to the list
		{
			if ( D != (object)new List<object?>() ) // if D ~= {} then
			{
				list.Set( "SBEP_PartAssemblyData", m, D ); // list.Set("SBEP_PartAssemblyData", m, D)
			}
		}


		//---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
		// /																	MODBRIDGE															      --/
		//---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
		var MODB_PAD = new Dictionary<string, object?>
		{
			["models/cerus/modbridge/core/s-111.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(75, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-75, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/s-211.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-75, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/s-311.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/sc-111.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(75, 0, 0), ["dir"] = Angle(0, 0, 0) } },
			["models/cerus/modbridge/core/c-111.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(0, -75, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-75, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/t-111.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(75, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-75, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(0, -75, 0), ["dir"] = Angle(0, 270, 0) }
			},
			["models/cerus/modbridge/core/x-111.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(75, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-75, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(0, 75, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(0, -75, 0), ["dir"] = Angle(0, 270, 0) }
			},
			["models/cerus/modbridge/core/s-111g.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(75, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-75, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/misc/doors/door11b.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/misc/doors/door11a.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-15, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-15, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/sc-111g.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(75, 0, 0), ["dir"] = Angle(0, 0, 0) } },
			["models/cerus/modbridge/core/g-211s.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-75, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/cerus/modbridge/core/bridgeg-211.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-150, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/cerus/modbridge/core/g-111wd.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 90, 0) } },
			["models/cerus/modbridge/misc/elevator/eb111.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(0, 75, 75), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(0, -75, 75), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, 150), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/cerus/modbridge/misc/elevator/ecb111.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(0, 75, 75), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, 150), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/cerus/modbridge/misc/elevator/ecm111.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(0, 75, 75), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, 150), ["dir"] = Angle(-90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(90, 0, 0) }
			},
			["models/cerus/modbridge/misc/elevator/ect111.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(0, 75, 75), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(90, 0, 0) }
			},
			["models/cerus/modbridge/misc/elevator/em111.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(0, 75, 75), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(0, -75, 75), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, 150), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/cerus/modbridge/misc/elevator/et111.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(0, 75, 75), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(0, -75, 75), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(90, 0, 0) }
			},
			["models/cerus/modbridge/misc/elevator/etm111.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, 150), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/cerus/modbridge/misc/elevator/etm111g.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, 150), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/cerus/modbridge/misc/elevator/etm112.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, 300), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/cerus/modbridge/misc/elevator/etm113.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, -225), ["dir"] = Angle(90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, 225), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/cerus/modbridge/misc/elevator/etm113g.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, -225), ["dir"] = Angle(90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, 225), ["dir"] = Angle(-90, 0, 0) }
			},

			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/cerus/modbridge/core/s-121.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(75, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(-75, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/s-221.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(150, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(-150, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/s-321.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(300, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(-150, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/sc-121.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(75, 0, 0), ["dir"] = Angle(0, 0, 0) } },
			["models/cerus/modbridge/core/c-221.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(0, 150, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(-150, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/t-221.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(-150, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(0, 150, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(0, -150, 0), ["dir"] = Angle(0, 270, 0) }
			},
			["models/cerus/modbridge/core/x-221.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(150, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(-150, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(0, 150, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(0, -150, 0), ["dir"] = Angle(0, 270, 0) }
			},
			["models/cerus/modbridge/core/s-221g.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(150, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(-150, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/misc/doors/door12b.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/misc/doors/door12a.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 270, 0) }
			},
			["models/cerus/modbridge/core/g-221s.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(-75, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/cerus/modbridge/core/g-221.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(150, 0, 0), ["dir"] = Angle(0, 0, 0) } },

			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/cerus/modbridge/core/s-131.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(75, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-75, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/s-231.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(75, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/s-331.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/sc-131.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(75, 0, 0), ["dir"] = Angle(0, 0, 0) } },
			["models/cerus/modbridge/core/c-331.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(0, -225, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/t-331.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(0, -225, 0), ["dir"] = Angle(0, 270, 0) }
			},
			["models/cerus/modbridge/core/x-331.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(0, 225, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(0, -225, 0), ["dir"] = Angle(0, 270, 0) }
			},
			["models/cerus/modbridge/core/s-331g.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/misc/doors/door13a.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 270, 0) }
			},
			["models/cerus/modbridge/core/g-231s.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-75, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/cerus/modbridge/core/g-231w.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(150, 0, 0), ["dir"] = Angle(0, 0, 0) } },
			["models/cerus/modbridge/core/g-231r.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-150, 0, 0), ["dir"] = Angle(0, 180, 0) } },
			["models/cerus/modbridge/core/sc-131g2.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(75, 0, 0), ["dir"] = Angle(0, 0, 0) } },
			["models/cerus/modbridge/core/sc-131g3.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(75, 0, 0), ["dir"] = Angle(0, 0, 0) } },
			["models/cerus/modbridge/core/sc-131g.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(75, 0, 0), ["dir"] = Angle(0, 0, 0) } },
			["models/cerus/modbridge/core/s-331eb.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, 75), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/cerus/modbridge/core/s-331em.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, -75), ["dir"] = Angle(90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, 75), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/cerus/modbridge/core/s-331et.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1e", ["pos"] = Vector(0, 0, -75), ["dir"] = Angle(90, 0, 0) }
			},

			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/cerus/modbridge/core/s-332.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(225, 0, 75), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(-225, 0, 75), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/sc-332.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(-225, 0, 75), ["dir"] = Angle(0, 180, 0) } },
			["models/cerus/modbridge/core/c-332.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(0, -225, 75), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(-225, 0, 75), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/t-332.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(225, 0, 75), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(-225, 0, 75), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(0, 225, 75), ["dir"] = Angle(0, 90, 0) }
			},
			["models/cerus/modbridge/core/x-332.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(225, 0, 75), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(-225, 0, 75), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(0, 225, 75), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(0, -225, 75), ["dir"] = Angle(0, 270, 0) }
			},
			["models/cerus/modbridge/misc/doors/door23a.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/misc/elevator/eb332.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(0, 225, 150), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(0, -225, 150), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x2e", ["pos"] = Vector(0, 0, 300), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/cerus/modbridge/misc/elevator/em332.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(0, 225, 150), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(0, -225, 150), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x2e", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(90, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x2e", ["pos"] = Vector(0, 0, 300), ["dir"] = Angle(-90, 0, 0) }
			},
			["models/cerus/modbridge/misc/elevator/et332.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(0, 225, 150), ["dir"] = Angle(0, 90, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(0, -225, 150), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x2e", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(90, 0, 0) }
			},
			["models/cerus/modbridge/misc/doors/door33a.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD3x2e", ["pos"] = Vector(0, 0, 0), ["dir"] = Angle(-90, 0, 0) } },

			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
			["models/cerus/modbridge/core/tc-131.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(0, 75, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/cerus/modbridge/core/t-131.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(0, -75, 0), ["dir"] = Angle(0, 270, 0) }
			},
			["models/cerus/modbridge/core/c-131r.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(0, 75, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/cerus/modbridge/core/c-131l.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(0, 75, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/cerus/modbridge/core/cv-11-21.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-75, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(75, 0, 0), ["dir"] = Angle(0, 0, 0) }
			},
			["models/cerus/modbridge/core/cv-11-31.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(0, -75, 0), ["dir"] = Angle(0, 270, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(0, 75, 0), ["dir"] = Angle(0, 90, 0) }
			},
			["models/cerus/modbridge/core/cv-21-31.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(-75, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(75, 0, 0), ["dir"] = Angle(0, 0, 0) }
			},
			["models/cerus/modbridge/core/cvw-11-31.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) }
			},
			["models/cerus/modbridge/core/rso-312.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-225, 0, 150), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/rso-322.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(-225, 0, 150), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/rso-332.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 150), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(-225, 0, 75), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/cv-mb-smb.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "SWSH", ["pos"] = Vector(75, 0, -9.9), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-75, 0, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/r-312.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(225, 0, -75), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-225, 0, 75), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/rs-312.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-225, 0, 150), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/rst-312.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-225, 0, 150), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/rs-322.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(-225, 0, 150), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/rst-322l.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(-225, 0, 150), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-225, 75, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/rst-322r.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD2x1", ["pos"] = Vector(-225, 0, 150), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-225, -75, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/rs-332.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 150), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/rst-332.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 150), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/rst-332c.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 150), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-225, -150, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-225, 150, 0), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/rso-332f.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(225, 0, 150), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 150), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x2", ["pos"] = Vector(-225, 0, 75), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/rst-332f.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, -150), ["dir"] = Angle(0, 180, 0) }
			},
			["models/cerus/modbridge/core/rst-332cf.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(225, 0, 0), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, 0), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-225, 0, -150), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-225, -150, -150), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-225, 150, -150), ["dir"] = Angle(0, 180, 0) }
			},
			//------------------------------------------------
			//	Copper's Additions (Modbridge)		--
			//------------------------------------------------
			["models/cerus/modbridge/core/s-332ep.mdl"] = new List<object?> {
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-224, 0, 74.25), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(224, 0, 74.25), ["dir"] = Angle(0, 0, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(-224, 0, -74.25), ["dir"] = Angle(0, 180, 0) },
				new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(224, 0, -74.25), ["dir"] = Angle(0, 0, 0) }
			},
			["models/cerus/modbridge/misc/engines/eng_sq11b.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(0,0,0), ["dir"] = Angle(90, 0, 180) }, },
			["models/cerus/modbridge/misc/engines/eng_p31.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD3x1", ["pos"] = Vector(0,0,-48), ["dir"] = Angle(90,0,90) }, },
			["models/cerus/modbridge/misc/weapons/wep_ion1.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(-150,0,0), ["dir"] = Angle(180,0,0) }, },
			["models/cerus/modbridge/plate/bp111wd.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD1x1", ["pos"] = Vector(0,0,0), ["dir"] = Angle(0,90,0) }, },

			//--------------------------------------------------------------------------------------------------------------------------------------
			//--------------------------------------------------------------------------------------------------------------------------------------
		};

		foreach ( var (m, D) in MODB_PAD ) // for m, D in pairs(MODB_PAD) do -- Adds all the data in the Modbridge table to the list
		{
			if ( D != (object)new List<object?>() ) // if D ~= {} then
			{
				list.Set( "SBEP_PartAssemblyData", m, D ); // list.Set("SBEP_PartAssemblyData", m, D)
			}
		}

		// Start of more modbridge stuff from

		// Put into \SBEP_Experimental\lua\autorun
		MODB_PAD = new Dictionary<string, object?> // local MODB_PAD (shadows the first one)
		{
			["models/cerus/modbridge/core/spartan/c-111.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD1x1" , ["pos"] = Vector(    0,   -75,    0) , ["dir"] = Angle(  0,270,  0) } ,
				new Dictionary<string, object?> { ["type"] = "MOD1x1" , ["pos"] = Vector(  -75,    0 ,    0) , ["dir"] = Angle(  0,180,  0) } } ,
			["models/cerus/modbridge/core/spartan/c-221.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD2x1" , ["pos"] = Vector(    0,   150,    0) , ["dir"] = Angle(  0, 90,  0) } ,
				new Dictionary<string, object?> { ["type"] = "MOD2x1" , ["pos"] = Vector( -150,    0 ,    0) , ["dir"] = Angle(  0,180,  0) } } ,
			["models/cerus/modbridge/core/spartan/cv-11-31.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD3x1" , ["pos"] = Vector(    0,   -75,    0) , ["dir"] = Angle(  0,270,  0) } ,
				new Dictionary<string, object?> { ["type"] = "MOD1x1" , ["pos"] = Vector(    0,    75,    0) , ["dir"] = Angle(  0, 90,  0) } } ,
			["models/cerus/modbridge/core/spartan/s-111.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD1x1" , ["pos"] = Vector(   75,    0 ,    0) , ["dir"] = Angle(  0,  0,  0) } ,
				new Dictionary<string, object?> { ["type"] = "MOD1x1" , ["pos"] = Vector(  -75,    0 ,    0) , ["dir"] = Angle(  0,180,  0) } } ,
			["models/cerus/modbridge/core/spartan/s-211.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD1x1" , ["pos"] = Vector(  225,    0 ,    0) , ["dir"] = Angle(  0,  0,  0) } ,
				new Dictionary<string, object?> { ["type"] = "MOD1x1" , ["pos"] = Vector(  -75,    0 ,    0) , ["dir"] = Angle(  0,180,  0) } } ,
			["models/cerus/modbridge/core/spartan/s-311.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD1x1" , ["pos"] = Vector(  225,    0 ,    0) , ["dir"] = Angle(  0,  0,  0) } ,
				new Dictionary<string, object?> { ["type"] = "MOD1x1" , ["pos"] = Vector( -225,    0 ,    0) , ["dir"] = Angle(  0,180,  0) } } ,
			["models/cerus/modbridge/core/spartan/s-121.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD2x1" , ["pos"] = Vector(   75,    0 ,    0) , ["dir"] = Angle(  0,  0,  0) } ,
				new Dictionary<string, object?> { ["type"] = "MOD2x1" , ["pos"] = Vector(  -75,    0 ,    0) , ["dir"] = Angle(  0,180,  0) } } ,
			["models/cerus/modbridge/core/spartan/s-221.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD2x1" , ["pos"] = Vector(  150,    0 ,    0) , ["dir"] = Angle(  0,  0,  0) } ,
				new Dictionary<string, object?> { ["type"] = "MOD2x1" , ["pos"] = Vector( -150,    0 ,    0) , ["dir"] = Angle(  0,180,  0) } } ,
			["models/cerus/modbridge/core/spartan/s-321.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD2x1" , ["pos"] = Vector(  300,    0 ,    0) , ["dir"] = Angle(  0,  0,  0) } ,
				new Dictionary<string, object?> { ["type"] = "MOD2x1" , ["pos"] = Vector( -150,    0 ,    0) , ["dir"] = Angle(  0,180,  0) } } ,
			["models/cerus/modbridge/core/spartan/s-131.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD3x1" , ["pos"] = Vector(   75,    0 ,    0) , ["dir"] = Angle(  0,  0,  0) } ,
				new Dictionary<string, object?> { ["type"] = "MOD3x1" , ["pos"] = Vector(  -75,    0 ,    0) , ["dir"] = Angle(  0,180,  0) } } ,
			["models/cerus/modbridge/core/spartan/s-231.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD3x1" , ["pos"] = Vector(   75,    0 ,    0) , ["dir"] = Angle(  0,  0,  0) } ,
				new Dictionary<string, object?> { ["type"] = "MOD3x1" , ["pos"] = Vector( -225,    0 ,    0) , ["dir"] = Angle(  0,180,  0) } } ,
			["models/cerus/modbridge/core/spartan/s-331.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD3x1" , ["pos"] = Vector(  225,    0 ,    0) , ["dir"] = Angle(  0,  0,  0) } ,
				new Dictionary<string, object?> { ["type"] = "MOD3x1" , ["pos"] = Vector( -225,    0 ,    0) , ["dir"] = Angle(  0,180,  0) } } ,
			["models/cerus/modbridge/core/prefab/crew_331.mdl"] = new List<object?> { new Dictionary<string, object?> { ["type"] = "MOD1x1" , ["pos"] = Vector(  225,    0 ,    0) , ["dir"] = Angle(  0,  0,  0) } ,
				new Dictionary<string, object?> { ["type"] = "MOD1x1" , ["pos"] = Vector( -225,    0 ,    0) , ["dir"] = Angle(  0,180,  0) } }
		};

		foreach ( var (m, D) in MODB_PAD ) // for m,D in pairs( MODB_PAD ) do
		{
			if ( D != (object)new List<object?>() ) // if D ~= {} then
			{
				list.Set( "SBEP_PartAssemblyData", m, D ); // list.Set( "SBEP_PartAssemblyData", m , D )
			}
		}

	}
}
