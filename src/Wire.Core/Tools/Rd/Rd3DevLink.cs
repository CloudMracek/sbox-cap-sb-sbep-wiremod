using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Ent;
using static Wire.Gmod.Gmod;

namespace Wire.Tools;

/// <summary>lua/weapons/gmod_tool/stools/rd3_dev_link.lua</summary>
public sealed class RdDevLinkTool : RdLinkTool
{
	public override string ToolName => "rd3_dev_link";

	public RdDevLinkTool()
	{
		//load our other stools first
		//include( "RD2/tool_manifest.lua" )

		//dev link stool
		//TOOL			= ToolObj:Create()
		// TOOL.Mode = "rd3_dev_link" (ToolName)
		Category_ = "Resource Distribution";
		Name = "#Link Tool";
		Command = null;
		ConfigName = "";
		SetTab(); // if (CLIENT and GetConVarNumber("CAF_UseTab") == 1) then TOOL.Tab = "Custom Addon Framework" end

		if ( CLIENT )
		{
			LanguageAdd( "tool.rd3_dev_link.name", "Link Tool" );
			LanguageAdd( "tool.rd3_dev_link.desc", "Links Resource-Carrying Devices together to a Resource Node, including Vehicle Pods." );
			LanguageAdd( "tool.rd3_dev_link.0", "Left Click: Link Devices.  Right Click: Unlink Two Devices.  Reload: Unlink Device from All." );
			LanguageAdd( "tool.rd3_dev_link.1", "Click on another Resource-Carrying Device(or Vehicle Pod)" );
			LanguageAdd( "tool.rd3_dev_link.2", "Right-Click on another Resource-Carrying Device(or the same one to unlink ALL)" );
			LanguageAdd( "rd3_dev_link_addlength", "Add Length:" );
			LanguageAdd( "rd3_dev_link_width", "Width:" );
			LanguageAdd( "rd3_dev_link_material", "Material:" );
			LanguageAdd( "rd3_dev_link_colour", "Color:" );
		}

		ClientConVarTable["material"] = "cable/cable2";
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
					Ent2.Call( "SetResourceNode", Ent1 );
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

			ClearObjects(); //clear objects
		}
		else
		{
			SetStage( iNum );
		}

		//success!
		return true;
	}

	public override bool RightClick( TraceResult trace )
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

		if ( iNum > 1 )
		{
			// Get information we're about to use
			Entity Ent1 = GetEnt( 1 ), Ent2 = GetEnt( 2 );

			if ( Ent1 == Ent2 )
			{
				if ( T( Ent1["IsNode"] ) )
				{
					RDAddon.UnlinkAllFromNode( (int)Netid( Ent1 ) );
				}
				else if ( T( Ent1["IsValve"] ) )
				{
					if ( T( Ent1["IsEntityValve"] ) )
					{
						Ent1.Call( "SetRDEntity", (object?)null );
						Ent1.Call( "SetNode", (object?)null );
					}
					else
					{
						Ent1.Call( "SetNode1", (object?)null );
						Ent1.Call( "SetNode2", (object?)null );
					}
				}
				else if ( T( Ent1["IsPump"] ) )
				{
					((RdPump)Ent1).node = null;
					Ent1.Call( "SetNetwork", 0.0 );
					RDAddon.Beam_clear( Ent1 );
				}
				else
				{
					RDAddon.Unlink( Ent1 );
				}
			}
			else
			{
				if ( T( Ent1["IsNode"] ) && T( Ent2["IsNode"] ) )
				{
					RDAddon.UnlinkNodes( (int)Netid( Ent1 ), (int)Netid( Ent2 ) );
				}
				else if ( T( Ent1["IsValve"] ) && T( Ent2["IsNode"] ) )
				{
					if ( T( Ent1["IsEntityValve"] ) )
					{
						if ( T( Ent1.Call( "GetNode" ) ) && Ent1.Call( "GetNode" ) == Ent2 )
						{
							Ent1.Call( "SetNode", (object?)null );
						}
						else
						{
							AddNotify( "This Entity Valve and Resource Node weren't connected!" );
						}
					}
					else
					{
						if ( T( Ent1.Call( "GetNode" ) ) && Ent1.Call( "GetNode1" ) == Ent2 )
						{
							Ent1.Call( "SetNode1", (object?)null );
						}
						else if ( T( Ent1.Call( "GetNode2" ) ) && Ent1.Call( "GetNode2" ) == Ent2 )
						{
							Ent1.Call( "SetNode2", (object?)null );
						}
						else
						{
							AddNotify( "This Resource Node Valve and Resource Node weren't connected!" );
						}
					}
				}
				else if ( T( Ent2["IsValve"] ) && T( Ent1["IsNode"] ) )
				{
					if ( T( Ent2["IsEntityValve"] ) )
					{
						if ( T( Ent2.Call( "GetNode" ) ) && Ent2.Call( "GetNode" ) == Ent1 )
						{
							Ent2.Call( "SetNode", (object?)null );
						}
						else
						{
							AddNotify( "This Entity Valve and Resource Node weren't connected!" );
						}
					}
					else
					{
						if ( T( Ent2.Call( "GetNode" ) ) && Ent2.Call( "GetNode1" ) == Ent1 )
						{
							Ent2.Call( "SetNode1", (object?)null );
						}
						else if ( T( Ent2.Call( "GetNode2" ) ) && Ent2.Call( "GetNode2" ) == Ent1 )
						{
							Ent2.Call( "SetNode2", (object?)null );
						}
						else
						{
							AddNotify( "This Resource Node Valve and Resource Node weren't connected!" );
						}
					}
				}
				else if ( T( Ent1["IsPump"] ) && T( Ent2["IsNode"] ) )
				{
					((RdPump)Ent1).node = null;
					Ent1.Call( "SetNetwork", 0.0 );
					RDAddon.Beam_clear( Ent1 );
				}
				else if ( T( Ent2["IsPump"] ) && T( Ent1["IsNode"] ) )
				{
					((RdPump)Ent2).node = null;
					Ent2.Call( "SetNetwork", 0.0 );
					RDAddon.Beam_clear( Ent2 );
				}
				else if ( T( Ent1["IsValve"] ) && T( Ent1["IsEntityValve"] ) && HasTable( Ent2 ) )
				{
					if ( T( Ent1.Call( "GetRDEntity" ) ) && Ent1.Call( "GetRDEntity" ) == Ent2 )
					{
						Ent1.Call( "SetRDEntity", (object?)null );
					}
					else
					{
						AddNotify( "This Entity Valve and Entity weren't connected!" );
					}
				}
				else if ( T( Ent2["IsValve"] ) && T( Ent2["IsEntityValve"] ) && HasTable( Ent1 ) )
				{
					if ( T( Ent2.Call( "GetRDEntity" ) ) && Ent2.Call( "GetRDEntity" ) == Ent1 )
					{
						Ent2.Call( "SetRDEntity", (object?)null );
					}
					else
					{
						AddNotify( "This Entity Valve and Entity weren't connected!" );
					}
				}
				else if ( T( Ent1["IsNode"] ) && HasTable( Ent2 ) && RDAddon.GetEntityTable( Ent2 ).network == Netid( Ent1 ) )
				{
					RDAddon.Unlink( Ent2 );
				}
				else if ( T( Ent2["IsNode"] ) && HasTable( Ent1 ) && RDAddon.GetEntityTable( Ent1 ).network == Netid( Ent2 ) )
				{
					RDAddon.Unlink( Ent1 );
				}
				else
				{
					AddNotify( "Invalid Combination!" );
				}
			}

			// Clear the objects so we're ready to go again
			ClearObjects();
		}
		else
		{
			SetStage( iNum );
		}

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

	public override void BuildCPanel( ToolPanel panel )
	{
		panel.AddControl( "Header", new() { ["Text"] = "#tool.rd3_dev_link.name", ["Description"] = "#tool.rd3_dev_link.desc" } );

		panel.AddControl( "Slider", new()
		{
			["Label"] = "#rd3_dev_link_width",
			["Type"] = "Float",
			["Min"] = ".1",
			["Max"] = "20",
			["Command"] = "rd3_dev_link_width",
		} );

		panel.AddControl( "MatSelect", new()
		{
			["Height"] = "1",
			["Label"] = "#rd3_dev_link_material",
			["ItemWidth"] = 24d,
			["ItemHeight"] = 64d,
			["ConVar"] = "rd3_dev_link_material",
			["Options"] = list.GetAdded( "BeamMaterials" ), // list.Get("BeamMaterials"): list.Add fills the plain list (the shim keeps it apart from list.Set)
		} );

		panel.AddControl( "Color", new()
		{
			["Label"] = "#rd3_dev_link_colour",
			["Red"] = "rd3_dev_link_color_r",
			["Green"] = "rd3_dev_link_color_g",
			["Blue"] = "rd3_dev_link_color_b",
			["ShowAlpha"] = "1",
			["ShowHSV"] = "1",
			["ShowRGB"] = "1",
			["Multiplier"] = "255",
		} );
	}
}
