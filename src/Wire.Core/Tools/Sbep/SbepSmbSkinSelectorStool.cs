using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Tools;

/// <summary>sources/spacebuild_sbep lua/weapons/gmod_tool/stools/sbep_smb_skin_selector.lua: switches the skin of a SmallBridge prop.</summary>
public sealed class SbepSmbSkinSelectorTool : SbepTool
{
	public override string ToolName => "sbep_smb_skin_selector";

	public SbepSmbSkinSelectorTool()
	{
		Category_ = "SBEP"; // TOOL.Category		= "SBEP"
		Tab = "Spacebuild"; // TOOL.Tab 			= "Spacebuild"
		Name = "#SmallBridge Skin Selector"; // TOOL.Name = "#SmallBridge Skin Selector"
		Command = null; // TOOL.Command = nil
		ConfigName = ""; // TOOL.ConfigName = ""

		ClientConVarTable["skin"] = "0";
		ClientConVarTable["glass"] = "0";

		// if (CLIENT) then (the tool object is server and client here)
		LanguageAdd( "Tool.sbep_smb_skin_selector.name", "SBEP SmallBridge Skin Selector Tool" );
		LanguageAdd( "Tool.sbep_smb_skin_selector.desc", "Easily change skins of SmallBridge props." );
		LanguageAdd( "Tool.sbep_smb_skin_selector.0", "Left click a prop to switch to the selected skin." );
		// end
	}

	public override bool LeftClick( TraceResult trace )
	{
		// if CLIENT then return end
		if ( Valid( trace.Entity ) )
		{
			if ( trace.Entity!.GetModel().ToLowerInvariant().Contains( "smallbridge" ) )
			{
				var ply = GetOwner();

				var SkinInt = 0;
				if ( trace.Entity.SkinCount() == 10 ) SkinInt = 1;
				else SkinInt = 0;

				var SkinNumber = GetInfoNum( "sbep_smb_skin_selector_skin", 1 );
				var GlassNumber = GetInfoNum( "sbep_smb_skin_selector_glass", 0 );

				double Skin = 1;
				if ( SkinInt == 1 ) Skin = 2 * SkinNumber + GlassNumber;
				else if ( SkinInt == 0 ) Skin = SkinNumber;

				trace.Entity.SetSkin( (int)Skin );

				return true;
			}
		}
		return false;
	}

	public override bool RightClick( TraceResult trace )
	{
		return false;
	}

	public override void BuildCPanel( Panel panel )
	{
		panel.SetSpacing( 10 );
		panel.SetName( "SBEP SmallBridge Skin Selector" );

		var ModelDisp = vgui.Create( "DModelPanel" );
		ModelDisp.SetSize( 100, 200 );
		ModelDisp.SetModel( "models/smallbridge/hulls_sw/sbhulle1.mdl" );
		ModelDisp.SetCamPos( Vector( 246, 235, 143 ) );
		ModelDisp.SetLookAt( Vector( -246, -235, -143 ) );
		panel.AddItem( ModelDisp );

		void SBEP_SMBSkinTool_Skin( double skin, object glass )
		{
			var var = glass is double ? "number" : glass is bool ? "boolean" : "nil";
			if ( var == "number" ) glass = (double)glass == 1;

			skin = 2 * skin;
			if ( glass is true ) skin = skin + 1;
			ModelDisp.Entity!.SetSkin( (int)skin );
		}

		var SkinTable = new[] { "Scrappers", "Advanced", "SlyBridge", "MedBridge2", "Jaanus" };

		var SLV = (DListView)vgui.Create( "DListView" );
		SLV.SetSize( 100, 101 );
		SLV.SetMultiSelect( false );
		SLV.AddColumn( "Skin" );
		SLV.OnClickLine = ( parent, line, isselected ) =>
		{
			parent.ClearSelection();
			line.SetSelected( true );
			SBEP_SMBSkinTool_Skin( line.GetID() - 1, GetConVarNumber( "sbep_smb_skin_selector_glass" ) );
			RunConsoleCommand( "sbep_smb_skin_selector_skin", ( line.GetID() - 1 ).ToString() );
		};

		foreach ( var v in SkinTable ) SLV.AddLine( v );
		panel.AddItem( SLV );

		var GlassTable = new[] { "No Glass", "Glass" };

		var SiLV = (DListView)vgui.Create( "DListView" );
		SiLV.SetSize( 100, 50 );
		SiLV.SetMultiSelect( false );
		SiLV.AddColumn( "Size" );
		SiLV.OnClickLine = ( parent, line, isselected ) =>
		{
			parent.ClearSelection();
			line.SetSelected( true );
			SBEP_SMBSkinTool_Skin( GetConVarNumber( "sbep_smb_skin_selector_skin" ), line.GetID() - 1 );
			RunConsoleCommand( "sbep_smb_skin_selector_glass", ( line.GetID() - 1 ).ToString() );
		};

		foreach ( var v in GlassTable ) SiLV.AddLine( v );
		panel.AddItem( SiLV );
	}
}
