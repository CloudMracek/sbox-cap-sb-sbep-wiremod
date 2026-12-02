using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Tools;

/// <summary>sources/spacebuild_sbep lua/weapons/gmod_tool/stools/sbep_part_spawner.lua: spawns a SmallBridge prop (or a livable module) with the chosen skin.</summary>
public sealed class SbepPartSpawnerTool : SbepTool, IToolGhost
{
	public override string ToolName => "sbep_part_spawner";

	IReadOnlyDictionary<string, object?> SmallBridgeModels = null!;

	/// <summary>self.GhostEntity</summary>
	public Wire.Gmod.Entity? GhostEntity { get; set; }
	/// <summary>self:MakeGhostEntity( model, pos, ang ): the toolgun's (IToolGhost).</summary>
	void MakeGhostEntity( string model, Vec3 pos, Ang ang ) => ( (IToolGhost)this ).MakeGhostEntity( model, pos, ang );

	public SbepPartSpawnerTool()
	{
		Category_ = "SBEP"; // TOOL.Category		= "SBEP"
		Tab = "Spacebuild"; // TOOL.Tab 			= "Spacebuild"
		Name = "#Part Spawner"; // TOOL.Name = "#Part Spawner"
		Command = null; // TOOL.Command = nil
		ConfigName = ""; // TOOL.ConfigName = ""

		SmallBridgeModels = list.Get( "SBEP_SmallBridgeModels" ); // local SmallBridgeModels = list.Get("SBEP_SmallBridgeModels")

		// if CLIENT then (the tool object is server and client here)
		LanguageAdd( "Tool.sbep_part_spawner.name", "SBEP Part Spawner" );
		LanguageAdd( "Tool.sbep_part_spawner.desc", "Spawn SBEP props." );
		LanguageAdd( "Tool.sbep_part_spawner.0", "Left click to spawn a prop. Shift + Right click to toggle between Part Spawner and Part Assembler Tool." );
		LanguageAdd( "undone_SBEP Part", "Undone SBEP Part" );
		// end

		ClientConVarTable["model"] = "models/smallbridge/hulls_sw/sbhulle1.mdl";
		ClientConVarTable["skin"] = "0";
		ClientConVarTable["glass"] = "0";
		ClientConVarTable["hab_mod"] = "0";
		ClientConVarTable["weld"] = "0";
	}

	public override bool LeftClick( TraceResult trace )
	{
		// if CLIENT then return end

		var model = GetClientInfo( "model" );
		var hab = Num( "hab_mod" );
		var skin = Num( "skin" );
		var glass = Num( "glass" );
		var weld = Num( "weld" );
		var pos = trace.HitPos;

		// local SMBProp = nil
		// if hab == 1 then SMBProp = ents.Create("livable_module") else SMBProp = ents.Create("prop_physics") end
		// SMBProp:SetModel(model)
		// GAP: ents.Create + SetModel + Spawn is one engine spawn with the model (MakeWireEnt / SpawnProp); the lines up to Spawn run on the result.
		IGameEntity? SMBProp = hab == 1
			? Env.MakeWireEnt( "livable_module", pos, default, model, NoSettings2 )
			: Env.World.GameOrEmpty.SpawnProp( Env.Owner, pos, default, model, false );
		if ( SMBProp == null ) return false;
		var SMBPropE = Wrap( SMBProp );

		var skincount = SMBProp.SkinCount();
		SMBPropE.SetNWInt( "Skin", 0 ); // SMBProp:SetNWInt("Skin",skinnum): skinnum is still the unset global here (nil)
		double skinnum;
		if ( skincount > 5 ) skinnum = skin * 2 + glass;
		else skinnum = skin;

		SMBPropE.SetNWInt( "Skin", (int)skinnum );

		SMBProp.SetSkin( (int)skinnum );
		Env.SetPos( SMBProp, pos - new Vec3( 0, 0, Env.ObbMins( SMBProp ).Z ) ); // SMBProp:SetPos(pos - Vector(0, 0, SMBProp:OBBMins().z))

		// SMBProp:Spawn() SMBProp:Activate(): done by the spawn above
		// if CPPI and SMBProp.CPPISetOwner then SMBProp:CPPISetOwner( self:GetOwner() ) end: CPPI is false in S&box
		if ( weld == 1 && Valid( trace.Entity ) )
		{
			// constraint.Weld( SMBProp, trace.Entity, 0, trace.PhysicsBone, 0, collision == 1, false ): GAP, IToolEnv.Weld (collision is a nil global, so false)
			Env.Weld( SMBProp, trace.Entity, (int)trace.PhysicsBone, false );
		}
		UndoCreate( "SBEP Part" );
		UndoAddEntity( SMBProp );
		UndoSetPlayer( GetOwner() );
		UndoFinish();

		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		// if CLIENT then return end
		GetOwner().SendLua( "if input.IsShiftDown() then RunConsoleCommand(\"gmod_tool\", \"sbep_part_assembler\") end" );
		return false;
	}

	public override bool Reload( TraceResult trace )
	{
		return false;
	}

	public override void BuildCPanel( Panel panel )
	{
		panel.SetSpacing( 10 );
		panel.SetName( "SBEP Part Spawner" );

		var SkinTable = new[]
		{
			"Advanced",
			"SlyBridge",
			"MedBridge2",
			"Jaanus",
			"Scrappers",
		};

		var SkinSelector = (DComboBox)vgui.Create( "DComboBox", panel );
		SkinSelector.Dock( TOP );
		SkinSelector.DockMargin( 2, 2, 2, 2 );
		// SkinTable[GetConVar("sbep_part_spawner_skin"):GetInt()] or SkinTable[1]
		var skinIndex = (int)GetConVar( "sbep_part_spawner_skin" ).GetInt();
		SkinSelector.SetValue( skinIndex >= 1 && skinIndex <= SkinTable.Length ? SkinTable[skinIndex - 1] : SkinTable[0] );
		// OnSelect = function( index, value, data ): the first argument is the panel itself, so value is the choice index
		SkinSelector.OnSelect = ( index, value, data ) =>
		{
			RunConsoleCommand( "sbep_part_spawner_skin", value.ToString() );
		};
		foreach ( var v in SkinTable )
		{
			SkinSelector.AddChoice( v );
		}

		var GlassButton = vgui.Create( "DCheckBoxLabel", panel );
		GlassButton.Dock( TOP );
		GlassButton.DockMargin( 2, 2, 2, 2 );
		GlassButton.SetValue( GetConVar( "sbep_part_spawner_glass" ).GetBool() );
		GlassButton.SetText( "Glass:" );
		GlassButton.SetTextColor( Color( 0, 0, 0, 255 ) );
		GlassButton.SetConVar( "sbep_part_spawner_glass" );

		var HabitableModuleButton = vgui.Create( "DCheckBoxLabel", panel );
		HabitableModuleButton.Dock( TOP );
		HabitableModuleButton.DockMargin( 2, 2, 2, 2 );
		HabitableModuleButton.SetValue( GetConVar( "sbep_part_spawner_hab_mod" ).GetBool() );
		HabitableModuleButton.SetText( "Habitable Module:" );
		HabitableModuleButton.SetTextColor( Color( 0, 0, 0, 255 ) );
		HabitableModuleButton.SetConVar( "sbep_part_spawner_hab_mod" );

		var WeldButton = vgui.Create( "DCheckBoxLabel", panel );
		WeldButton.Dock( TOP );
		WeldButton.DockMargin( 2, 2, 2, 2 );
		WeldButton.SetValue( GetConVar( "sbep_part_spawner_weld" ).GetBool() );
		WeldButton.SetText( "Weld:" );
		WeldButton.SetTextColor( Color( 0, 0, 0, 255 ) );
		WeldButton.SetConVar( "sbep_part_spawner_weld" );

		foreach ( var (Tab, v) in SmallBridgeModels )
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
				//grid:SetCols( 3 )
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
						RunConsoleCommand( "sbep_part_spawner_model", modelpath );
					};
					//icon:SetIconSize( width )
					grid.AddItem( icon );

				}
				catPanel.SetExpanded( 0 );
			}
		}
	}

	public void Think()
	{
		if ( GhostEntity == null || !GhostEntity.IsValid() || GhostEntity.GetModel() != GetClientInfo( "model" ) )
		{
			MakeGhostEntity( GetClientInfo( "model" ), new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ) ); // self:MakeGhostEntity( self:GetClientInfo( "model"), Vector( 0, 0, 0 ), Angle( 0, 0, 0 ) )
		}

		UpdateGhostPart( GhostEntity, GetOwner() );
	}

	public void UpdateGhostPart( Wire.Gmod.Entity? ent, Wire.Gmod.Entity pl )
	{
		// if CLIENT then return end
		if ( ent == null || !ent.IsValid() ) return;

		var tr = util.GetPlayerTrace( pl );
		var trace = util.TraceLine( tr );
		if ( !trace.Hit ) return;

		if ( trace.Entity != null && trace.Entity.IsPlayer() )
		{
			ent.SetNoDraw( true );
			return;
		}

		var CurPos = ent.GetPos();
		var NearestPoint = ent.NearestPoint( CurPos - ( trace.HitNormal * 512 ) );
		var Offset = CurPos - NearestPoint;

		ent.SetPos( trace.HitPos + Offset );

		ent.SetNoDraw( false );
	}
}
