using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Ent;
using static Wire.Gmod.Gmod;

namespace Wire.Tools;

/// <summary>lua/weapons/gmod_tool/stools/rd3_dev_link_adv.lua</summary>
public sealed class RdDevLinkAdvTool : RdLinkTool
{
	public override string ToolName => "rd3_dev_link_adv";

	public RdDevLinkAdvTool()
	{
		//load our other stools first
		//include( "RD2/tool_manifest.lua" )

		//dev link stool
		//TOOL			= ToolObj:Create()
		// TOOL.Mode = "rd3_dev_link_adv" (ToolName)
		Category_ = "Resource Distribution";
		Name = "#Advanced Link Tool";
		Command = null;
		ConfigName = "";
		SetTab(); // if (CLIENT and GetConVarNumber("CAF_UseTab") == 1) then TOOL.Tab = "Custom Addon Framework" end

		if ( CLIENT )
		{
			LanguageAdd( "tool.rd3_dev_link_adv.name", "Advanced Link Tool" );
			LanguageAdd( "tool.rd3_dev_link_adv.desc", "Links Resource-Carrying Devices together to a Resource Node, including Vehicle Pods. Waypoints can be set using this stool!!" );
			LanguageAdd( "tool.rd3_dev_link_adv.0", "Left Click: Link Devices.  Right Click: Place link point.  Reload: Unlink Device from All." );
			LanguageAdd( "tool.rd3_dev_link_adv.1", "Click on another Resource-Carrying Device(or Vehicle Pod)" );
			LanguageAdd( "tool.rd3_dev_link_adv.2", "Right-Click on another Resource-Carrying Device(or the same one to unlink ALL)" );
			LanguageAdd( "rd3_dev_link_adv_addlength", "Add Length:" );
			LanguageAdd( "rd3_dev_link_adv_width", "Width:" );
			LanguageAdd( "rd3_dev_link_adv_material", "Material:" );
			LanguageAdd( "rd3_dev_link_adv_colour", "Color:" );
		}

		ClientConVarTable["material"] = "cable/cable";
		ClientConVarTable["width"] = "2";
		ClientConVarTable["color_r"] = "255";
		ClientConVarTable["color_g"] = "255";
		ClientConVarTable["color_b"] = "255";
		ClientConVarTable["color_a"] = "255";
	}

	public override bool LeftClick( TraceResult trace )
	{
		//if not valid or player, exit
		if ( IsPlayerHit( trace ) ) return false;
		//if client exit
		if ( CLIENT ) return true; // GAP: CLIENT is false in the shim, the tool object runs on the server
		// If there's no physics object then we can't constraint it!
		if ( !IsValidPhysicsObject( trace.Entity, trace.PhysicsBone ) ) return false;
		//how many objects stored
		var iNum = NumObjects + 1;
		//save clicked postion
		SetObject( iNum, trace );

		//first clicked object
		if ( iNum == 1 )
		{
			//remove from any LS system since we are changing its link
			RDAddon.Unlink( GetEnt( 1 ) );
			if ( T( GetEnt( 1 )["IsNode"] ) )
			{
				RDAddon.Beam_clear( GetEnt( 1 ) );
			}
			//save beam settings
			RDAddon.Beam_settings( GetEnt( 1 ), GetClientInfo( "material" ), tonumber( GetClientInfo( "width" ) ), new WireColor( tonumber( GetClientInfo( "color_r" ) ) ?? 0, tonumber( GetClientInfo( "color_g" ) ) ?? 0, tonumber( GetClientInfo( "color_b" ) ) ?? 0, tonumber( GetClientInfo( "color_a" ) ) ?? 0 ) );
		}
		if ( iNum == 2 )
		{
			if ( T( GetEnt( 2 )["IsNode"] ) )
			{
				RDAddon.Beam_clear( GetEnt( 2 ) );
			}
		}
		//add beam point
		RDAddon.Beam_add( GetEnt( 1 ), E( trace.Entity ), E( trace.Entity ).WorldToLocal( trace.HitPos + trace.HitNormal ) );

		//if finishing, run StartTouch on Resource Node to do link
		if ( iNum > 1 )
		{
			var Ent1 = GetEnt( 1 ); //get first ent
			var Ent2 = GetEnt( iNum ); //get last ent
			var length = (GetPos( 1 ) - GetPos( iNum )).Length;

			if ( T( Ent1["IsNode"] ) && T( Ent2["IsNode"] ) )
			{
				if ( length <= Range( Ent1 ) || length <= Range( Ent2 ) )
				{
					RDAddon.linkNodes( (int)Netid( Ent1 ), (int)Netid( Ent2 ) );
				}
				else
				{
					AddNotify( "These 2 Nodes are too far apart!" );

					//clear beam points
					RDAddon.Beam_clear( GetEnt( 1 ) );

					ClearObjects(); //clear objects
					return false; //failure
				}
			}
			else if ( T( Ent1["IsNode"] ) && HasTable( Ent2 ) )
			{
				if ( length <= Range( Ent1 ) )
				{
					RDAddon.Link( Ent2, (int)Netid( Ent1 ) );
				}
				else
				{
					AddNotify( "The Entity and the Node are too far apart!" );

					//clear beam points
					RDAddon.Beam_clear( GetEnt( 1 ) );

					ClearObjects(); //clear objects
					return false; //failure
				}
			}
			else if ( T( Ent2["IsNode"] ) && HasTable( Ent1 ) )
			{
				if ( length <= Range( Ent2 ) )
				{
					RDAddon.Link( Ent1, (int)Netid( Ent2 ) );
				}
				else
				{
					AddNotify( "The Entity and the Node are too far apart!" );

					//clear beam points
					RDAddon.Beam_clear( GetEnt( 1 ) );

					ClearObjects(); //clear objects
					return false; //failure
				}
			}
			else if ( T( Ent1["IsNode"] ) && T( Ent2["IsPump"] ) )
			{
				if ( length <= Range( Ent1 ) )
				{
					Ent2.Call( "SetNetwork", Ent1["netid"] );
					((RdPump)Ent2).node = Ent1;
				}
				else
				{
					AddNotify( "The Pump and the Node are too far apart!" );

					//clear beam points
					RDAddon.Beam_clear( GetEnt( 1 ) );

					ClearObjects(); //clear objects
					return false; //failure
				}
			}
			else if ( T( Ent2["IsNode"] ) && T( Ent1["IsPump"] ) )
			{
				if ( length <= Range( Ent2 ) )
				{
					Ent1.Call( "SetNetwork", Ent2["netid"] );
					((RdPump)Ent1).node = Ent2;
				}
				else
				{
					AddNotify( "The Pump and the Node are too far apart!" );

					//clear beam points
					RDAddon.Beam_clear( GetEnt( 1 ) );

					ClearObjects(); //clear objects
					return false; //failure
				}
			}
			else
			{
				AddNotify( "Invalid Combination!" );

				//clear beam points
				RDAddon.Beam_clear( GetEnt( 1 ) );

				ClearObjects(); //clear objects
				return false; //failure
			}

			//if first ent is the node, transfer beam info to last ent
			if ( T( Ent1["IsNode"] ) ) RDAddon.Beam_switch( GetEnt( 1 ), GetEnt( iNum ) );

		}
		else
		{
			SetStage( iNum );
		}

		//clear objects on 2nd click
		if ( iNum > 1 )
		{
			ClearObjects();
		}

		//success!
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		//if not valid, exit
		if ( trace.Entity == null || !trace.Entity.IsValid || trace.Entity.IsPlayer() || trace.Entity.IsWorld() ) return false;
		//if client exit
		if ( CLIENT ) return true; // GAP: CLIENT is false in the shim, the tool object runs on the server
		// If there's no physics object then we can't constraint it!
		if ( !IsValidPhysicsObject( trace.Entity, trace.PhysicsBone ) ) return false;
		//how many objects stored
		var iNum = NumObjects + 1;
		//save clicked postion
		SetObject( iNum, trace );
		//add beam point
		RDAddon.Beam_add( GetEnt( 1 ), E( trace.Entity ), E( trace.Entity ).WorldToLocal( trace.HitPos + trace.HitNormal ) );
		//success!
		return true;
	}

	public override bool Reload( TraceResult trace )
	{
		//if not valid or player, exit
		if ( IsPlayerHit( trace ) ) return false;
		//if client exit
		if ( CLIENT ) return true; // GAP: CLIENT is false in the shim, the tool object runs on the server
		var te = E( trace.Entity );
		if ( T( te["IsNode"] ) )
		{
			RDAddon.UnlinkAllFromNode( (int)Netid( te ) );
		}
		else if ( T( te["IsValve"] ) )
		{
			if ( T( te["IsEntityValve"] ) )
			{
				te.Call( "SetRDEntity", (object?)null );
				te.Call( "SetNode", (object?)null );
			}
			else
			{
				te.Call( "SetNode1", (object?)null );
				te.Call( "SetNode2", (object?)null );
			}
			RDAddon.Beam_clear( te );
		}
		else if ( T( te["IsPump"] ) )
		{
			((RdPump)te).node = null;
			te.Call( "SetNetwork", 0.0 );
			RDAddon.Beam_clear( te );
		}
		else
		{
			RDAddon.Unlink( te );
		}
		ClearObjects(); //clear objects
		return true;
	}

	public override void BuildCPanel( ToolPanel CPanel )
	{
		CPanel.AddControl( "Header", new() { ["Text"] = "#tool.rd3_dev_link_adv.name", ["Description"] = "#tool.rd3_dev_link_adv.desc" } );

		CPanel.AddControl( "Slider", new()
		{
			["Label"] = "#rd3_dev_link_adv_width",
			["Type"] = "Float",
			["Min"] = ".1",
			["Max"] = "20",
			["Command"] = "rd3_dev_link_adv_width",
		} );

		CPanel.AddControl( "MatSelect", new()
		{
			["Height"] = "1",
			["Label"] = "#rd3_dev_link_adv_material",
			["ItemWidth"] = 24d,
			["ItemHeight"] = 64d,
			["ConVar"] = "rd3_dev_link_adv_material",
			["Options"] = list.GetAdded( "BeamMaterials" ), // list.Get("BeamMaterials"): list.Add fills the plain list (the shim keeps it apart from list.Set)
		} );

		CPanel.AddControl( "Color", new()
		{
			["Label"] = "#rd3_dev_link_adv_colour",
			["Red"] = "rd3_dev_link_adv_color_r",
			["Green"] = "rd3_dev_link_adv_color_g",
			["Blue"] = "rd3_dev_link_adv_color_b",
			["ShowAlpha"] = "1",
			["ShowHSV"] = "1",
			["ShowRGB"] = "1",
			["Multiplier"] = "255",
		} );
	}
}
