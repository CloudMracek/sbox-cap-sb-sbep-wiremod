using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/indicator.lua, whole, in the order of the Lua file.

public static class WireStoolIndicator
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Visuals/Indicators" );
		var TOOL = WireToolSetup.open( "indicator", "Indicator", "gmod_wire_indicator", null, "Indicators" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_indicator.name", "Indicator Tool (Wire)" );
			language.Add( "tool.wire_indicator.desc", "Spawns a indicator for use with the wire system." );
			language.Add( "ToolWireIndicator_a_value", "A Value:" );
			language.Add( "ToolWireIndicator_a_colour", "A Colour:" );
			language.Add( "ToolWireIndicator_b_value", "B Value:" );
			language.Add( "ToolWireIndicator_b_colour", "B Colour:" );
			language.Add( "ToolWireIndicator_Material", "Material:" );
			language.Add( "ToolWireIndicator_90", "Rotate segment 90" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			WireToolSetup.setToolMenuIcon( "icon16/lightbulb_add.png" );
		}
		WireToolSetup.BaseLang();

		WireToolSetup.SetupMax( 21 );

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_indicator"] = new[] { "a#n", "ar#n", "ag#n", "ab#n", "aa#n", "b#n", "br#n", "bg#n", "bb#n", "ba#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientNumber( "a" ),
				math.Clamp(self.GetClientNumber( "ar" ),0,255),
				math.Clamp(self.GetClientNumber( "ag" ),0,255),
				math.Clamp(self.GetClientNumber( "ab" ),0,255),
				math.Clamp(self.GetClientNumber( "aa" ),0,255),
				self.GetClientNumber( "b" ),
				math.Clamp(self.GetClientNumber( "br" ),0,255),
				math.Clamp(self.GetClientNumber( "bg" ),0,255),
				math.Clamp(self.GetClientNumber( "bb" ),0,255),
				math.Clamp(self.GetClientNumber( "ba" ),0,255),
			};

			// function TOOL:PostMake(ent)
			TOOL.PostMakeFn = ( self, ent, trace ) =>
			{
				self.Env.StoreEntityModifier( ent, "material", new Dictionary<string, object> { ["MaterialOverride"] = self.GetClientInfo( "material" ) } ); // duplicator.StoreEntityModifier( ent, "material", { MaterialOverride = ... } )
			};
		}

		TOOL.ClientConVarTbl = new()
		{
			["model"] = "models/jaanus/wiretool/wiretool_siren.mdl",
			["a"] = "0",
			["ar"] = "255",
			["ag"] = "0",
			["ab"] = "0",
			["aa"] = "255",
			["b"] = "1",
			["br"] = "0",
			["bg"] = "255",
			["bb"] = "0",
			["ba"] = "255",
			["material"] = "models/debug/debugwhite",
			["rotate90"] = "0",
		};

		// function TOOL:GetGhostAngle( Ang )
		// function TOOL:GetAngle( trace )
		TOOL.GetAngleFn = ( self, trace ) =>
		{
			var Ang = SourceMath.VectorAngles( trace.HitNormal ); // trace.HitNormal:Angle()
			var Model = self.GetModel();
			//these models get mounted differently
			if ( Model == "models/props_borealis/bluebarrel001.mdl" || Model == "models/props_junk/PopCan01a.mdl" )
			{
				return Ang + new Ang( -90, 0, 0 );
			}
			else if ( Model == "models/props_trainstation/trainstation_clock001.mdl" || Model == "models/segment.mdl" || Model == "models/segment2.mdl" )
			{
				return Ang + new Ang( 0, 0, (self.GetClientNumber( "rotate90" ) * 90) );
			}
			Ang = Ang with { P = Ang.P + 90 };
			return Ang;
		};

		// function TOOL:GetGhostMin( min )
		TOOL.GetGhostMinFn = ( self, min, trace ) =>
		{
			var Model = self.GetModel();
			//these models are different
			if ( Model == "models/props_trainstation/trainstation_clock001.mdl" || Model == "models/segment.mdl" || Model == "models/segment2.mdl" )
			{
				return min.X;
			}
			return min.Z;
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}
