using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Ent;
using static Wire.Gmod.Gmod;

namespace Wire.Tools;

/// <summary>lua/weapons/gmod_tool/stools/rd3_dev_link3.lua</summary>
public sealed class RdDevLink3Tool : RdLinkTool
{
	public override string ToolName => "rd3_dev_link3";

	public RdDevLink3Tool()
	{
		//load our other stools first
		//include( "RD2/tool_manifest.lua" )

		//dev link stool
		//TOOL			= ToolObj:Create()
		// TOOL.Mode = "rd3_dev_link3" (ToolName)
		Category_ = "Resource Distribution";
		Name = "#Auto Link Tool";
		Command = null;
		ConfigName = "";
		SetTab(); // if (CLIENT and GetConVarNumber("CAF_UseTab") == 1) then TOOL.Tab = "Custom Addon Framework" end

		if ( CLIENT )
		{
			LanguageAdd( "tool.rd3_dev_link3.name", "Auto Link Tool" );
			LanguageAdd( "tool.rd3_dev_link3.desc", "Links Resource-Carrying Devices together to a Resource Node, including Vehicle Pods." );
			LanguageAdd( "tool.rd3_dev_link3.0", "Left Click: Auto link all devices in the range of the select node that aren't connected and are owned by you.  Right Click: Unlink Two Devices.  Reload: Unlink Device from All." );
			LanguageAdd( "tool.rd3_dev_link3.1", "Right Click on another Resource-Carrying Device (or the same one to unlink ALL)" );
			LanguageAdd( "rd3_dev_link3_addlength", "Add Length:" );
			LanguageAdd( "rd3_dev_link3_width", "Width:" );
			LanguageAdd( "rd3_dev_link3_material", "Material:" );
			LanguageAdd( "rd3_dev_link3_colour", "Color:" );
		}

		ClientConVarTable["width"] = "2";
		ClientConVarTable["material"] = "cable/cable2";
		ClientConVarTable["color_r"] = "255";
		ClientConVarTable["color_g"] = "255";
		ClientConVarTable["color_b"] = "255";
		ClientConVarTable["color_a"] = "255";
	}

	void link_in_range( Entity ent, double range )
	{
		foreach ( var v in ents.FindInSphere( ent.GetPos(), range ) )
		{
			var enttable = RDAddon.GetEntityTable( v );
			if ( enttable.ent != null && enttable.network == 0 && ent.GetPlayerName() == v.GetPlayerName() )
			{
				RDAddon.Link( v, (int)Netid( ent ) );
			}
		}
	}


	public override bool LeftClick( TraceResult trace )
	{
		if ( trace.Entity == null || !trace.Entity.IsValid || trace.Entity.IsPlayer() ) return false;
		if ( CLIENT ) return true; // GAP: CLIENT is false in the shim, the tool object runs on the server
		if ( T( E( trace.Entity )["IsNode"] ) )
		{
			var ent = E( trace.Entity );
			var range = Range( ent );
			link_in_range( ent, range * 2 );
		}
		else
		{
			AddNotify( "You need to select a Resource Node to auto-link!" );
		}
		// --local iNum = self:NumObjects()
		//
		// --local Phys = trace.Entity:GetPhysicsObjectNum( trace.PhysicsBone )
		// --self:SetObject( iNum + 1, trace.Entity, trace.HitPos, Phys, trace.PhysicsBone, trace.HitNormal )
		//
		// / *if ( iNum > 0 ) then
		// -- Get client's CVars
		// --local addlength	 = self:GetClientNumber( "addlength" )
		// local material	= self:GetClientInfo( "material" )
		// local width		= self:GetClientNumber( "width" )
		// local color		= Color(self:GetClientNumber("color_r"), self:GetClientNumber("color_g"), self:GetClientNumber("color_b"))
		//
		// -- Get information we're about to use
		// local Ent1,  Ent2  = self:GetEnt(1),		self:GetEnt(2)
		// local Bone1, Bone2 = self:GetBone(1),		self:GetBone(2)
		// local WPos1, WPos2 = self:GetPos(1),		self:GetPos(2)
		// local LPos1, LPos2 = self:GetLocalPos(1),	self:GetLocalPos(2)
		// local length = ( WPos1 - WPos2):Length()
		//
		// --Possible
		// ---- Ent - Node V
		// ---- Node - Ent V
		// ---- Node - Node V
		// ---- Ent - Cutoff valve V
		// ---- Node - Cutoff valve V
		// ---- Cutoff valve - node V
		// ---- Cutoff valve - ent V
		// ---- pump - node
		// ---- node - pump
		//
		// if Ent1.IsNode and Ent2.IsNode then
		// if length <= Ent1.range or length <= Ent2.range then
		// CAF.GetAddon("Resource Distribution").linkNodes(Ent1.netid, Ent2.netid)
		// else
		//  self:GetOwner():SendLua( "GAMEMODE:AddNotify('These 2 Nodes are too far apart!', NOTIFY_GENERIC, 7);" )
		// end
		// elseif Ent1.IsNode and table.Count(CAF.GetAddon("Resource Distribution").GetEntityTable(Ent2)) > 0 then
		// if length <= Ent1.range then
		// CAF.GetAddon("Resource Distribution").Link(Ent2, Ent1.netid)
		// else
		//  self:GetOwner():SendLua( "GAMEMODE:AddNotify('The Entity and the Node are too far apart!', NOTIFY_GENERIC, 7);" )
		// end
		// elseif Ent2.IsNode and table.Count(CAF.GetAddon("Resource Distribution").GetEntityTable(Ent1)) > 0 then
		// if length <= Ent2.range then
		// CAF.GetAddon("Resource Distribution").Link(Ent1, Ent2.netid)
		// else
		//  self:GetOwner():SendLua( "GAMEMODE:AddNotify('The Entity and the Node are too far apart!', NOTIFY_GENERIC, 7);" )
		// end
		// elseif Ent1.IsNode and Ent2.IsPump then
		// if length <= Ent1.range then
		// Ent2:SetNetwork(Ent1.netid)
		// Ent2.node = Ent1
		// else
		//  self:GetOwner():SendLua( "GAMEMODE:AddNotify('The Pump and the Node are too far apart!', NOTIFY_GENERIC, 7);" )
		// end
		// elseif Ent2.IsNode and Ent1.IsPump then
		// if length <= Ent2.range then
		// Ent1:SetNetwork(Ent2.netid)
		// Ent1.node = Ent2
		// else
		//  self:GetOwner():SendLua( "GAMEMODE:AddNotify('The Pump and the Node are too far apart!', NOTIFY_GENERIC, 7);" )
		// end
		// else
		//         self:GetOwner():SendLua( "GAMEMODE:AddNotify('Invalid Combination!', NOTIFY_GENERIC, 7);" )
		// end
		// -- Clear the objects so we're ready to go again
		// self:ClearObjects()
		// else
		// self:SetStage( iNum+1 )
		// end* /
		// (the Lua block above is a /* ... */ comment in the original)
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
			["Label"] = "#rd3_dev_link3_width",
			["Type"] = "Float",
			["Min"] = ".1",
			["Max"] = "20",
			["Command"] = "rd3_dev_link3_width",
		} );

		panel.AddControl( "MatSelect", new()
		{
			["Height"] = "1",
			["Label"] = "#rd3_dev_link3_material",
			["ItemWidth"] = 24d,
			["ItemHeight"] = 64d,
			["ConVar"] = "rd3_dev_link3_material",
			["Options"] = list.GetAdded( "BeamMaterials" ), // list.Get("BeamMaterials"): list.Add fills the plain list (the shim keeps it apart from list.Set)
		} );

		panel.AddControl( "Color", new()
		{
			["Label"] = "#rd3_dev_link3_colour",
			["Red"] = "rd3_dev_link3_color_r",
			["Green"] = "rd3_dev_link3_color_g",
			["Blue"] = "rd3_dev_link3_color_b",
			["ShowAlpha"] = "1",
			["ShowHSV"] = "1",
			["ShowRGB"] = "1",
			["Multiplier"] = "255",
		} );
	}
}
