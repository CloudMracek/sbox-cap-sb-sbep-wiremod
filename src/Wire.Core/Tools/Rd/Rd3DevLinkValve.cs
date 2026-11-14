using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Ent;
using static Wire.Gmod.Gmod;

namespace Wire.Tools;

/// <summary>lua/weapons/gmod_tool/stools/rd3_dev_link_valve.lua</summary>
public sealed class RdDevLinkValveTool : RdLinkTool
{
	public override string ToolName => "rd3_dev_link_valve";

	public RdDevLinkValveTool()
	{
		//load our other stools first
		//include( "RD2/tool_manifest.lua" )

		//dev link stool
		//TOOL			= ToolObj:Create()
		// TOOL.Mode = "rd3_dev_link_valve" (ToolName)
		Category_ = "Resource Distribution";
		Name = "#Valve Link Tool";
		Command = null;
		ConfigName = "";
		SetTab(); // if (CLIENT and GetConVarNumber("CAF_UseTab") == 1) then TOOL.Tab = "Custom Addon Framework" end

		if ( CLIENT )
		{
			LanguageAdd( "tool.rd3_dev_link_valve.name", "Valve Link Tool" );
			LanguageAdd( "tool.rd3_dev_link_valve.desc", "Links a resource node to a 1 or 2 way Valve." );
			LanguageAdd( "tool.rd3_dev_link_valve.0", "Left Click: Link Resource Node 1 to the valve.  Right Click: Link Resource Node2 to the Valve.  Reload: Unlink Device from All." );
			LanguageAdd( "tool.rd3_dev_link_valve.1", "Click on the next device (Valve/Resource node)" );
			LanguageAdd( "tool.rd3_dev_link_valve.2", "Right-Click on the next device (Valve/Resource node)" );
			LanguageAdd( "rd3_dev_link_valve_addlength", "Add Length:" );
			LanguageAdd( "rd3_dev_link_valve_width", "Width:" );
			LanguageAdd( "rd3_dev_link_valve_material", "Material:" );
			LanguageAdd( "rd3_dev_link_valve_colour", "Color:" );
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

			if ( T( Ent1["IsNode"] ) && T( Ent2["IsValve"] ) && !T( Ent2["IsEntityValve"] ) )
			{
				if ( Distance( Ent1.GetPos(), Ent2.GetPos() ) <= Range( Ent1 ) )
				{
					Ent2.Call( "SetNode1", Ent1 );
				}
				else
				{
					AddNotify( "The Resource Node and Valve are too far apart!" );
				}
			}
			else if ( T( Ent2["IsNode"] ) && T( Ent1["IsValve"] ) && !T( Ent1["IsEntityValve"] ) )
			{
				if ( Distance( Ent2.GetPos(), Ent1.GetPos() ) <= Range( Ent2 ) )
				{
					Ent1.Call( "SetNode1", Ent2 );
				}
				else
				{
					AddNotify( "The Resource Node and Valve are too far apart!" );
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

			if ( T( Ent1["IsNode"] ) && T( Ent2["IsValve"] ) && !T( Ent2["IsEntityValve"] ) )
			{
				if ( Distance( Ent1.GetPos(), Ent2.GetPos() ) <= Range( Ent1 ) )
				{
					Ent2.Call( "SetNode2", Ent1 );
				}
				else
				{
					AddNotify( "The Resource Node and Valve are too far apart!" );
				}
			}
			else if ( T( Ent2["IsNode"] ) && T( Ent1["IsValve"] ) && !T( Ent1["IsEntityValve"] ) )
			{
				if ( Distance( Ent2.GetPos(), Ent1.GetPos() ) <= Range( Ent2 ) )
				{
					Ent1.Call( "SetNode2", Ent2 );
				}
				else
				{
					AddNotify( "The Resource Node and Valve are too far apart!" );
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
		panel.AddControl( "Header", new() { ["Text"] = "#tool.rd3_dev_link_valve.name", ["Description"] = "#tool.rd3_dev_link_valve.desc" } );

		panel.AddControl( "Slider", new()
		{
			["Label"] = "#rd3_dev_link_valve_width",
			["Type"] = "Float",
			["Min"] = ".1",
			["Max"] = "20",
			["Command"] = "rd3_dev_link_valve_width",
		} );

		panel.AddControl( "MatSelect", new()
		{
			["Height"] = "1",
			["Label"] = "#rd3_dev_link_valve_material",
			["ItemWidth"] = 24d,
			["ItemHeight"] = 64d,
			["ConVar"] = "rd3_dev_link_valve_material",
			["Options"] = list.GetAdded( "BeamMaterials" ), // list.Get("BeamMaterials"): list.Add fills the plain list (the shim keeps it apart from list.Set)
		} );

		panel.AddControl( "Color", new()
		{
			["Label"] = "#rd3_dev_link_valve_colour",
			["Red"] = "rd3_dev_link_valve_color_r",
			["Green"] = "rd3_dev_link_valve_color_g",
			["Blue"] = "rd3_dev_link_valve_color_b",
			["ShowAlpha"] = "1",
			["ShowHSV"] = "1",
			["ShowRGB"] = "1",
			["Multiplier"] = "255",
		} );
	}
}
