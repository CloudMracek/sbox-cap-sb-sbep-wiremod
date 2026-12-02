using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Sbep;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Tools;

/// <summary>sources/spacebuild_sbep lua/weapons/gmod_tool/stools/sbep_door.lua: spawns a door controller with the doors of the chosen panel model; right click a door to cycle its class.</summary>
public sealed class SbepDoorTool : SbepTool
{
	public override string ToolName => "sbep_door";

	IReadOnlyDictionary<string, object?> DoorToolModels = null!;

	public SbepDoorTool()
	{
		Category_ = "SBEP"; // TOOL.Category		= "SBEP"
		Tab = "Spacebuild"; // TOOL.Tab 			= "Spacebuild"
		Name = "#Door"; // TOOL.Name			= "#Door"
		Command = null; // TOOL.Command		= nil
		ConfigName = ""; // TOOL.ConfigName 	= ""

		DoorToolModels = list.Get( "SBEP_DoorToolModels" ); // local DoorToolModels = list.Get( "SBEP_DoorToolModels" )

		// if CLIENT then (the tool object is server and client here)
		LanguageAdd( "Tool.sbep_door.name", "SBEP Door Tool" );
		LanguageAdd( "Tool.sbep_door.desc", "Create an SBEP door." );
		LanguageAdd( "Tool.sbep_door.0", "Left click to spawn a door. Right-click a door to cycle through any alternative models." );
		LanguageAdd( "undone_SBEP Door", "Undone SBEP Door" );
		// usermessage.Hook( "SBEPDoorToolError_cl" , SBEPDoorToolError ) is registered by EnsureClient on the first click
		// end

		// local CategoryTable = {} (only read by nothing: kept as in the Lua)
		var CategoryTable = new Dictionary<int, List<Dictionary<string, string>>>();
		CategoryTable[1] = new()
		{
			new() { ["name"] = "Doors", ["cat"] = "Door" },
			new() { ["name"] = "Hatches (Base)", ["cat"] = "Hatch_B" },
			new() { ["name"] = "Hatches (Mid)", ["cat"] = "Hatch_M" },
			new() { ["name"] = "Hatches (Top)", ["cat"] = "Hatch_T" },
			new() { ["name"] = "Other", ["cat"] = "Other" },
		};
		CategoryTable[2] = new()
		{
			new() { ["name"] = "ModBridge Doors", ["cat"] = "Modbridge", ["model"] = "models/cerus/modbridge/misc/doors/door11a.mdl" },
		};

		ClientConVarTable["skin"] = "0"; // TOOL.ClientConVar[ "skin"  		] = 0
		ClientConVarTable["model"] = "models/smallbridge/panels/sbpaneldoor.mdl";
		ClientConVarTable["wire"] = "1";
		ClientConVarTable["enableuse"] = "1";

		// if ( SERVER ) then
		duplicator.RegisterEntityClass( "sbep_base_door_controller", (Func<Wire.Gmod.Entity, Dictionary<string, object?>, Wire.Gmod.Entity>)MakeDoorController, "Data" );
		// end
	}

	/// <summary>local function SBEPDoorToolError( um ): GAMEMODE:AddNotify( um:ReadString() , um:ReadFloat() , um:ReadFloat() ).</summary>
	void SBEPDoorToolError( UserMessage um )
	{
		var text = um.ReadString();
		var type = um.ReadFloat();
		var length = um.ReadFloat();
		AddNotify( text, type, length );
	}

	bool clientReady;
	/// <summary>The CLIENT block that needs the shim world: usermessage.Hook( "SBEPDoorToolError_cl" , SBEPDoorToolError ).</summary>
	void EnsureClient()
	{
		if ( clientReady ) return;
		clientReady = true;
		GmodWorld.For( Env.World ).Enter();
		Wire.Gmod.usermessage.Hook( "SBEPDoorToolError_cl", SBEPDoorToolError );
		BridgeUserMessages();
	}

	public static Wire.Gmod.Entity MakeDoorController( Wire.Gmod.Entity Player, Dictionary<string, object?> Data )
	{
		var DoorController = ents.Create( "sbep_base_door_controller" );
		// duplicator.DoGeneric( DoorController, Data ): GAP, the generic position/model of the dupe is applied by the engine layer
		DoorController.Spawn();

		// duplicator.DoGenericPhysics( DoorController, Player, Data ): GAP, as above

		return DoorController;
	}

	public override bool LeftClick( TraceResult tr )
	{
		// if CLIENT then return end
		EnsureClient();

		var ply = GetOwner();

		if ( GetInfoNum( "sbep_door_wire", 1 ) == 0 && GetInfoNum( "sbep_door_enableuse", 1 ) == 0 )
		{
			umsg.Start( "SBEPDoorToolError_cl", ply ); // RecipientFilter():AddPlayer( ply )
			umsg.String( "Cannot be both unusable and unwireable." );
			umsg.Float( 1 );
			umsg.Float( 4 );
			umsg.End();
			return false;
		}

		var model = GetClientInfo( "model" );
		var pos = tr.HitPos;

		// local DoorController = ents.Create( "sbep_base_door_controller" ) ... :Spawn() :Activate()
		// GAP: the controller is the scripted entity standing on the device that MakeWireEnt spawns, so the model is set by it and the SetModel / SetSkin / SetUsable below follow the spawn
		var ent = Env.MakeWireEnt( "sbep_base_door_controller", pos, default, model, NoSettings2 );
		if ( ent == null || Dev( ent ) is not SpaceDevice sd || sd.Scripted is not SbepBaseDoorController DoorController ) return false;
		DoorController.SetModel( model );
		DoorController.SetSkin( (int)GetInfoNum( "sbep_door_skin", 0 ) );

		DoorController.SetUsable( GetInfoNum( "sbep_door_enableuse", 1 ) == 1 );

		DoorController.Activate();

		Env.SetPos( ent, pos - new Vec3( 0, 0, Env.ObbMins( ent ).Z ) );

		// if CPPI then DoorController:CPPISetOwner(ply) end: CPPI is false in S&box
		DoorController.AddDoors();

		DoorController.MakeWire( GetInfoNum( "sbep_door_wire", 1 ) == 1 );

		UndoCreate( "SBEP Door" );
		UndoAddEntity( ent );
		if ( DoorController.DT != null )
		{
			foreach ( var door in DoorController.DT ) // ipairs
			{
				if ( door == null ) break;
				UndoAddEntity( door ); // a door is an entity of the shim (no engine entity): the undo library of the shim removes it
			}
		}
		UndoSetPlayer( ply );
		UndoFinish();

		return true;
	}

	public override bool RightClick( TraceResult tr )
	{
		// if CLIENT then return end
		if ( !tr.Hit || !Valid( tr.Entity ) ) return false;
		var door = tr.Entity!;
		var entclass = door.ClassName; // door:GetClass()

		if ( entclass == "sbep_base_door" )
		{
			if ( Scripted<SbepBaseDoor>( door ) is not { } d ) return false;
			var @class = d.GetDoorClass(); // class = door:GetDoorClass() (a global in the Lua)
			d.SetDoorClass( (@class ?? throw new InvalidOperationException( "attempt to perform arithmetic on local 'class' (a nil value)" )) + 1 );

			return true;
		}
		return false;
	}

	public override bool Reload( TraceResult tr )
	{
		return false;
	}

	public override void BuildCPanel( Panel panel )
	{
		panel.SetSpacing( 10 );
		panel.SetName( "SBEP Door" );

		var WireCheckBox = vgui.Create( "DCheckBoxLabel", panel );
		WireCheckBox.Dock( TOP );
		WireCheckBox.SetText( "Create Wire Inputs:" );
		WireCheckBox.SetTextColor( Color( 0, 0, 0, 255 ) );
		WireCheckBox.SetConVar( "sbep_door_wire" );
		WireCheckBox.SetValue( GetConVar( "sbep_door_wire" ).GetBool() );

		var UseCheckBox = vgui.Create( "DCheckBoxLabel", panel );
		UseCheckBox.Dock( TOP );
		UseCheckBox.SetText( "Enable Use Key:" );
		UseCheckBox.SetTextColor( Color( 0, 0, 0, 255 ) );
		UseCheckBox.SetConVar( "sbep_door_enableuse" );
		UseCheckBox.SetValue( GetConVar( "sbep_door_enableuse" ).GetBool() );

		foreach ( var (Tab, v) in DoorToolModels )
		{
			foreach ( var (Category, models) in (Dictionary<string, object?>)v! )
			{
				var catPanel = vgui.Create( "DCollapsibleCategory", panel );
				catPanel.Dock( TOP );
				catPanel.DockMargin( 2, 2, 2, 2 );
				catPanel.SetText( Category );
				catPanel.SetLabel( Category );

				var grid = vgui.Create( "DGrid", catPanel );
				grid.Dock( TOP );

				var (width, _) = catPanel.GetSize();
				grid.SetColWide( 64 );
				grid.SetRowHeight( 64 );

				foreach ( var modelpath_ in (List<object?>)models! )
				{
					var modelpath = (string)modelpath_!;
					var icon = vgui.Create( "SpawnIcon", panel );
					//icon:Dock( TOP )
					icon.SetModel( modelpath );
					icon.SetToolTip( modelpath );
					icon.DoClick = panel_ =>
					{
						RunConsoleCommand( "sbep_door_model", modelpath );
					};
					//icon:SetIconSize( width )
					grid.AddItem( icon );

				}
				catPanel.SetExpanded( 0 );
			}
		}

	}
}
