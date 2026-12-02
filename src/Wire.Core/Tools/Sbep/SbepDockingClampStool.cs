using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Sbep;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Tools;

/// <summary>sources/spacebuild_sbep lua/weapons/gmod_tool/stools/sbep_docking_clamp.lua: spawns a clamp of the chosen model, or a compatible counterpart next to an existing one.</summary>
public sealed class SbepDockingClampTool : SbepTool
{
	public override string ToolName => "sbep_docking_clamp";

	IReadOnlyDictionary<string, object?> DockingClampModels = null!;
	IReadOnlyDictionary<string, object?> DockClampToolModels = null!;

	public SbepDockingClampTool()
	{
		Category_ = "SBEP"; // TOOL.Category		= "SBEP"
		Tab = "Spacebuild"; // TOOL.Tab 			= "Spacebuild"
		Name = "#Docking Clamp"; // TOOL.Name			= "#Docking Clamp"
		Command = null; // TOOL.Command		= nil
		ConfigName = ""; // TOOL.ConfigName 	= ""

		DockingClampModels = list.Get( "SBEP_DockingClampModels" ); // local DockingClampModels = list.Get( "SBEP_DockingClampModels" )
		DockClampToolModels = list.Get( "SBEP_DockClampToolModels" ); // local DockClampToolModels = list.Get( "SBEP_DockClampToolModels" )

		// if CLIENT then (the tool object is server and client here)
		LanguageAdd( "Tool.sbep_docking_clamp.name", "SBEP Docking Clamp Tool" );
		LanguageAdd( "Tool.sbep_docking_clamp.desc", "Create an SBEP docking clamp." );
		LanguageAdd( "Tool.sbep_docking_clamp.0", "Left-click to spawn a docking clamp, or right-click an existing clamp to spawn a counterpart." );
		LanguageAdd( "undone_SBEP Docking Clamp", "Undone SBEP Docking Clamp" );
		// end

		// local CategoryTable = {} (not read by the rest of the file: kept as in the Lua)
		var CategoryTable = new Dictionary<int, List<Dictionary<string, string>>>();
		CategoryTable[1] = new()
		{
			new() { ["name"] = "Doors", ["cat"] = "Door" },
			new() { ["name"] = "MedBridge", ["cat"] = "MedBridge" },
			new() { ["name"] = "ElevatorSmall", ["cat"] = "ElevatorSmall" },
			new() { ["name"] = "PHX", ["cat"] = "PHX" },
		};

		ClientConVarTable["model"] = "models/smallbridge/panels/sbpaneldockin.mdl";
		ClientConVarTable["allowuse"] = "1";

		// if ( SERVER ) then
		duplicator.RegisterEntityClass( "sbep_base_docking_clamp", (Func<Wire.Gmod.Entity, Dictionary<string, object?>, Wire.Gmod.Entity>)MakeDockingClamp, "Data" );
		// end
	}

	public static Wire.Gmod.Entity MakeDockingClamp( Wire.Gmod.Entity Player, Dictionary<string, object?> Data )
	{
		var DockEnt = ents.Create( "sbep_base_docking_clamp" );
		// duplicator.DoGeneric( DockEnt, Data ): GAP, the generic position/model of the dupe is applied by the engine layer
		DockEnt.Spawn();

		// duplicator.DoGenericPhysics( DockEnt, Player, Data ): GAP, as above

		return DockEnt;
	}

	/// <summary>
	/// ents.Create( "sbep_base_docking_clamp" ) ... DockEnt:SetModel( model ) ... DockEnt:Spawn(): GAP, the clamp is the scripted entity standing on the device
	/// that MakeWireEnt spawns with the model, so the lines the Lua runs before Spawn (SPL, SetDockType, Usable) run on it after.
	/// </summary>
	IGameEntity? CreateDockEnt( string model, Vec3 pos, Ang ang, out SbepBaseDockingClamp? DockEnt )
	{
		DockEnt = null;
		var ent = Env.MakeWireEnt( "sbep_base_docking_clamp", pos, ang, model, NoSettings2 );
		if ( ent == null || Dev( ent ) is not SpaceDevice sd || sd.Scripted is not SbepBaseDockingClamp clamp ) return null;
		DockEnt = clamp;
		return ent;
	}

	/// <summary>undo.Create("SBEP Docking Clamp") ... undo.Finish()</summary>
	void UndoClamp( IGameEntity ent, SbepBaseDockingClamp DockEnt, Wire.Gmod.Entity ply )
	{
		UndoCreate( "SBEP Docking Clamp" );
		UndoAddEntity( ent );
		if ( DockEnt.Doors != null )
		{
			foreach ( var door in DockEnt.Doors ) // ipairs
			{
				if ( door == null ) break;
				UndoAddEntity( door ); // a door is an entity of the shim (no engine entity): the undo library of the shim removes it
			}
		}
		UndoSetPlayer( ply );
		UndoFinish();
	}

	public override bool LeftClick( TraceResult tr )
	{
		// if CLIENT then return end
		var ply = GetOwner();
		var model = GetInfo( "sbep_docking_clamp_model" );
		var Data = DockingClampModels.GetValueOrDefault( model.ToLowerInvariant() ) as Dictionary<string, object?>;

		var pos = tr.HitPos;

		var ent = CreateDockEnt( model, pos, default, out var DockEnt );
		if ( ent == null || DockEnt == null ) return false;
		DockEnt["SPL"] = ply;
		if ( Data == null ) throw new InvalidOperationException( "attempt to index local 'Data' (a nil value)" );
		DockEnt.SetDockType( (string?)Data["ALType"] );
		DockEnt.Initialize();
		DockEnt.Activate();
		// if CPPI and DockEnt.CPPISetOwner and IsValid(ply) then DockEnt:CPPISetOwner(ply) end: CPPI is false in S&box

		var n = 0;
		foreach ( var P_ in (List<object?>)Data["EfPoints"]! )
		{
			n++;
			var P = (Dictionary<string, object?>)P_!;
			DockEnt.SetNetworkedVector( "EfVec" + Lua.Num( n ), (Vec3)P["vec"]! );
			DockEnt.SetNetworkedInt( "EfSp" + Lua.Num( n ), (int)Convert.ToDouble( P["sp"] ) );
		}

		Env.SetPos( ent, pos - new Vec3( 0, 0, Env.ObbMins( ent ).Z ) );
		DockEnt.Usable = GetInfoNum( "sbep_docking_clamp_allowuse", 1 ) == 1;

		DockEnt.AddDockDoor();

		UndoClamp( ent, DockEnt, ply );

		return true;
	}

	public override bool RightClick( TraceResult tr )
	{
		// if CLIENT then return end
		if ( !tr.Hit || !Valid( tr.Entity ) ) return false;
		var dock = tr.Entity!;
		var @class = dock.ClassName;
		var ply = GetOwner();

		if ( @class == "sbep_base_docking_clamp" )
		{
			if ( Scripted<SbepBaseDockingClamp>( dock ) is not { } dockClamp ) return false;
			var type = dockClamp.ALType;
			foreach ( var (model, data_) in DockingClampModels )
			{
				var data = (Dictionary<string, object?>)data_!;
				var check = 0;
				var i = 0;
				foreach ( var T_ in (List<object?>)data["Compatible"]! )
				{
					i++;
					var T = (Dictionary<string, object?>)T_!;
					if ( type == (string?)T.GetValueOrDefault( "Type" ) )
					{
						check = i;
						break;
					}
				}
				if ( check != 0 )
				{
					var pos = dockClamp.GetPos();
					var ang = dockClamp.GetAngles();

					var AYaw = ((Dictionary<string, object?>)((List<object?>)data["Compatible"]!)[check - 1]!).GetValueOrDefault( "AYaw" );
					var nang = new Ang( ang.P, ang.Y + (AYaw == null ? 0 : Convert.ToDouble( AYaw )), ang.R );
					var ent = CreateDockEnt( model, pos, nang, out var DockEnt );
					if ( ent == null || DockEnt == null ) return false;
					DockEnt["SPL"] = ply;
					DockEnt.SetDockType( (string?)data["ALType"] );
					DockEnt.Usable = dockClamp.Usable;
					DockEnt.Initialize();
					DockEnt.Activate();
					// if CPPI and DockEnt.CPPISetOwner and IsValid(ply) then DockEnt:CPPISetOwner(ply) end: CPPI is false in S&box

					var n = 0;
					foreach ( var P_ in (List<object?>)data["EfPoints"]! )
					{
						n++;
						var P = (Dictionary<string, object?>)P_!;
						DockEnt.SetNetworkedVector( "EfVec" + Lua.Num( n ), (Vec3)P["vec"]! );
						DockEnt.SetNetworkedInt( "EfSp" + Lua.Num( n ), (int)Convert.ToDouble( P["sp"] ) );
					}

					Env.SetPos( ent, new Vec3( 0, -50, 100 ) + pos - new Vec3( 0, 0, Env.ObbMins( ent ).Z ) );
					DockEnt.SetAngles( nang );

					DockEnt.AddDockDoor();

					dockClamp.DMode = 2;
					DockEnt.DMode = 2;

					UndoClamp( ent, DockEnt, ply );

					return true;
				}
			}
			return false;
		}
		else
		{
			return false;
		}
	}

	public override bool Reload( TraceResult trace )
	{
		return false;
	}

	public override void BuildCPanel( Panel panel )
	{
		panel.SetSpacing( 10 );
		panel.SetName( "SBEP Docking Clamp" );

		var UseCheckBox = vgui.Create( "DCheckBoxLabel", panel );
		UseCheckBox.Dock( TOP );
		UseCheckBox.SetText( "Enable Use Key:" );
		UseCheckBox.SetTextColor( Color( 0, 0, 0, 255 ) );
		UseCheckBox.SetConVar( "sbep_docking_clamp_allowuse" );
		UseCheckBox.SetValue( GetConVar( "sbep_docking_clamp_allowuse" ).GetBool() );

		foreach ( var (Tab, v) in DockClampToolModels )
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
						RunConsoleCommand( "sbep_docking_clamp_model", modelpath );
					};
					//icon:SetIconSize( width )
					grid.AddItem( icon );

				}
				catPanel.SetExpanded( 0 );
			}
		}

		//[[local MCPS = vgui.Create( "MCPropSelect" )
		//	MCPS:SetConVar( "sbep_docking_clamp_model" )
		//	for Cat,mt in pairs( MTT ) do
		//		MCPS:AddMCategory( Cat , mt )
		//	end
		//MCPS:SetCategory( 3 )
		//panel:AddItem( MCPS ) ]]

	}
}
