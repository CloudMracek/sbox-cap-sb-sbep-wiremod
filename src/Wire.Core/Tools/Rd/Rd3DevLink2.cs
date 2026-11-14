using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Ent;
using System.Linq;
using static Wire.Gmod.Gmod;

namespace Wire.Tools;

/// <summary>lua/weapons/gmod_tool/stools/rd3_dev_link2.lua</summary>
public sealed class RdDevLink2Tool : RdLinkTool
{
	public override string ToolName => "rd3_dev_link2";

	public RdDevLink2Tool()
	{
		//load our other stools first
		//include( "RD2/tool_manifest.lua" )

		//dev link stool
		//TOOL			= ToolObj:Create()
		// TOOL.Mode = "rd3_dev_link2" (ToolName)
		Category_ = "Resource Distribution";
		Name = "#Smart Link Tool";
		Command = null;
		ConfigName = "";
		SetTab(); // if (CLIENT and GetConVarNumber("CAF_UseTab") == 1) then TOOL.Tab = "Custom Addon Framework" end

		if ( CLIENT )
		{
			LanguageAdd( "tool.rd3_dev_link2.name", "Smart Link Tool" );
			LanguageAdd( "tool.rd3_dev_link2.desc", "Links Resource-Carrying Devices to a Resource Node, including Vehicle Pods." );
			LanguageAdd( "tool.rd3_dev_link2.0", "Left Click: Select Devices.  Right Click: Link All devices to the selected Node.  Reload: Reset selected devices." );
			LanguageAdd( "tool.rd3_dev_link2.1", "Click on another Resource-Carrying Device(or Vehicle Pod)" );
			LanguageAdd( "rd3_dev_link2_addlength", "Add Length:" );
			LanguageAdd( "rd3_dev_link2_width", "Width:" );
			LanguageAdd( "rd3_dev_link2_material", "Material:" );
			LanguageAdd( "rd3_dev_link2_colour", "Color:" );
		}

		ClientConVarTable["width"] = "2";
		ClientConVarTable["material"] = "cable/cable2";
		ClientConVarTable["color_r"] = "255";
		ClientConVarTable["color_g"] = "255";
		ClientConVarTable["color_b"] = "255";
		ClientConVarTable["color_a"] = "255";
	}

	public override bool LeftClick( TraceResult trace )
	{
		if ( trace.Entity == null || !trace.Entity.IsValid || trace.Entity.IsPlayer() ) return false;
		if ( CLIENT ) return true; // GAP: CLIENT is false in the shim, the tool object runs on the server
		var te = E( trace.Entity );
		var enttable = RDAddon.GetEntityTable( te );
		if ( enttable.ent != null || T( te["IsNode"] ) || T( te["IsValve"] ) || T( te["IsPump"] ) )
		{
			var iNum = NumObjects;
			// var Phys = trace.Entity:GetPhysicsObjectNum( trace.PhysicsBone )
			SetObject( iNum + 1, trace );
			te.SetColor( new WireColor( 0, 0, 255, 200 ) );
		}
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( trace.Entity == null || !trace.Entity.IsValid || trace.Entity.IsPlayer() ) return false;
		var iNum = NumObjects;
		//local Phys = trace.Entity:GetPhysicsObjectNum( trace.PhysicsBone )
		//self:SetObject( iNum + 1, trace.Entity, trace.HitPos, Phys, trace.PhysicsBone, trace.HitNormal )
		if ( iNum > 0 && T( E( trace.Entity )["IsNode"] ) )
		{
			// Get information we're about to use
			foreach ( var k in Enumerable.Range( 1, Objects.Count ) )
			{
				Entity Ent1 = GetEnt( k ), Ent2 = E( trace.Entity );
				Vec3 WPos1 = GetPos( k ), WPos2 = E( trace.Entity ).GetPos();
				var length = (WPos1 - WPos2).Length;
				Ent1.SetColor( new WireColor( 255, 255, 255, 255 ) );
				// Get client's CVars
				var material = GetClientInfo( "material" );
				var width = GetClientNumber( "width" );
				var color = new WireColor( GetClientNumber( "color_r" ), GetClientNumber( "color_g" ), GetClientNumber( "color_b" ) );
				//Possible
				///- Ent - Node V
				///- Node - Ent V
				///- Node - Node V
				///- Ent - Cutoff valve V
				///- Node - Cutoff valve V
				///- Cutoff valve - node V
				///- Cutoff valve - ent V
				///- pump - node
				///- node - pump
				if ( T( Ent1["IsNode"] ) )
				{
					if ( length <= Range( Ent1 ) || length <= Range( Ent2 ) )
					{
						RDAddon.linkNodes( (int)Netid( Ent1 ), (int)Netid( Ent2 ) );
					}
					else
					{
						AddNotify( "The two Nodes are too far apart!" );
					}
				}
				else if ( HasTable( Ent1 ) )
				{
					if ( length <= Range( Ent2 ) )
					{
						RDAddon.Link( Ent1, (int)Netid( Ent2 ) );
					}
					else
					{
						AddNotify( "The Entity and the Node are too far apart!" );
					}
				}
				else if ( T( Ent1["IsPump"] ) )
				{
					if ( length <= Range( Ent2 ) )
					{
						Ent1.Call( "SetNetwork", Ent2["netid"] );
						((RdPump)Ent1).node = Ent2;
					}
					else
					{
						AddNotify( "The Pump and the Node are too far apart!" );
					}
				}
				else
				{
					AddNotify( "Invalid Combination!" );
				}
			}
			ClearObjects();
		}
		else
		{
			AddNotify( "You didn't click on a Resource node to link to!" );
		}
		return true;
	}

	public override bool Reload( TraceResult trace )
	{
		var iNum = NumObjects;
		if ( iNum > 0 )
		{
			foreach ( var k in Enumerable.Range( 1, Objects.Count ) )
			{
				var Ent1 = GetEnt( k );
				Ent1.SetColor( new WireColor( 255, 255, 255, 255 ) );
			}
		}
		ClearObjects();
		return true;
	}

	public override void BuildCPanel( ToolPanel panel )
	{
		panel.AddControl( "Header", new() { ["Text"] = "#tool.rd3_dev_link.name", ["Description"] = "#tool.rd3_dev_link.desc" } );

		panel.AddControl( "Slider", new()
		{
			["Label"] = "#rd3_dev_link2_width",
			["Type"] = "Float",
			["Min"] = ".1",
			["Max"] = "20",
			["Command"] = "rd3_dev_link2_width",
		} );

		panel.AddControl( "MatSelect", new()
		{
			["Height"] = "1",
			["Label"] = "#rd3_dev_link2_material",
			["ItemWidth"] = 24d,
			["ItemHeight"] = 64d,
			["ConVar"] = "rd3_dev_link2_material",
			["Options"] = list.GetAdded( "BeamMaterials" ), // list.Get("BeamMaterials"): list.Add fills the plain list (the shim keeps it apart from list.Set)
		} );

		panel.AddControl( "Color", new()
		{
			["Label"] = "#rd3_dev_link2_colour",
			["Red"] = "rd3_dev_link2_color_r",
			["Green"] = "rd3_dev_link2_color_g",
			["Blue"] = "rd3_dev_link2_color_b",
			["ShowAlpha"] = "1",
			["ShowHSV"] = "1",
			["ShowRGB"] = "1",
			["Multiplier"] = "255",
		} );
	}
}
