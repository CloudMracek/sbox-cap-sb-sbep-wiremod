// By Tingle
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Tools;

/// <summary>
/// sources/spacebuild_sbep lua/weapons/gmod_tool/stools/sbep_part_assembler.lua: the attachment points are picked on the client (sprites on the
/// parts the player right-clicked); the server tracks the stage and, on the client's SBEP_ClMerge message, aligns the second part onto the first.
/// One tool object is both realms here: the SERVER block and the CLIENT block of the file keep their own state (the client's locals are fields).
/// </summary>
public sealed class SbepPartAssemblerTool : SbepTool
{
	public override string ToolName => "sbep_part_assembler";

	// TOOL.SPR = {}
	public Dictionary<object, object?> SPR = new();
	// TOOL.SPE = {}
	public Dictionary<object, object?> SPE = new();

	/// <summary>A sprite of the client: xSprite.xEntity / sType / vLocalPos / vLocalAng / bSelected.</summary>
	public sealed class Sprite
	{
		public Wire.Gmod.Entity xEntity = null!;
		public string sType = "";
		public Vec3 vLocalPos;
		public Ang vLocalAng;
		public bool bSelected;
	}

	// ---- the CLIENT block's file locals ----
	Dictionary<string, (MaterialRef, double[])> xMaterialsInfo = null!;
	IReadOnlyDictionary<string, object?> PAD = null!;
	int nToolStage = 0;
	public List<Sprite> aSelectedEntities = new();
	public Sprite? xFirstSelection = null;

	public SbepPartAssemblerTool()
	{
		Category_ = "SBEP"; // TOOL.Category		= "SBEP"
		Tab = "Spacebuild"; // TOOL.Tab 			= "Spacebuild"
		Name = "#Part Assembler"; // TOOL.Name			= "#Part Assembler"
		Command = null; // TOOL.Command 		= nil
		ConfigName = ""; // TOOL.ConfigName 	= ""

		ClientConVarTable["skin"] = "0";
		ClientConVarTable["mode"] = "1";
		ClientConVarTable["nocollide"] = "0";

		// if CLIENT then
		LanguageAdd( "tool.sbep_part_assembler.name", "Part Assembly Tool" );
		LanguageAdd( "tool.sbep_part_assembler.desc", "Easily assemble SBEP parts. Tingle's Remake" );
		LanguageAdd( "tool.sbep_part_assembler.0", "(1) Left-click an attachment point. Right-click to show/hide attachment points. Reload to hide all attachment points. Shift + Right click to toggle between Part Spawner and Part Assembler Tool." );
		LanguageAdd( "tool.sbep_part_assembler.1", "(2) Left-click another attachement point to connect to. Right-click to show/hide attachment points. Reload to cancel." );
		LanguageAdd( "undone_SBEP Part Assembly", "Undone SBEP Part Assembly" );
		// end
	}

	readonly static ConditionalWeakTable<GmodWorld, object> ready = new();
	/// <summary>
	/// The statements the file runs when it loads, which need the shim world: the SERVER block (AddMaterials, util.AddNetworkString, net.Receive)
	/// and the CLIENT block (CreateClientConVar, the materials, net.Receive, hook.Add). Run once per world, on the first use of the tool.
	/// </summary>
	void Ensure()
	{
		var gw = GmodWorld.For( Env.World ).Enter();
		if ( ready.TryGetValue( gw, out _ ) ) return;
		ready.Add( gw, new object() );

		// if SERVER then
		AddMaterials();

		util.AddNetworkString( "SBEP_PA_LeftClick" );
		util.AddNetworkString( "SBEP_PA_RightClick" );
		util.AddNetworkString( "SBEP_PA_Reload" );
		util.AddNetworkString( "SBEP_PA_Holster" );

		util.AddNetworkString( "SBEP_ClSelectionRemoved" );
		util.AddNetworkString( "SBEP_ClSelected" );
		util.AddNetworkString( "SBEP_ClMerge" );

		net.Receive( "SBEP_ClSelectionRemoved", (Action<int, Wire.Gmod.Entity?>)SelectionRemoved );
		net.Receive( "SBEP_ClSelected", (Action<int, Wire.Gmod.Entity?>)Selected );
		net.Receive( "SBEP_ClMerge", (Action<int, Wire.Gmod.Entity?>)Merge );
		// end

		// if CLIENT then
		CreateClientConVar( "sbep_part_assembler_nocollide", "0", true, true );
		CreateClientConVar( "sbep_part_assembler_weld", "0", true, true );

		PAD = list.Get( "SBEP_PartAssemblyData" );
		xMaterialsInfo = MaterialsInfo();

		net.Receive( "SBEP_PA_LeftClick", (Action<int>)ClLeftClick );
		net.Receive( "SBEP_PA_RightClick", (Action<int>)ClRightClick );
		net.Receive( "SBEP_PA_Reload", (Action<int>)ClReload );
		net.Receive( "SBEP_PA_Holster", (Action<int>)ClHolster );
		hook.Add( "HUDPaint", "DrawAssemblerSprites", _ => { DrawSprites(); return null; } );
		hook.Add( "EntityRemoved", "OnEntityRemoved", a => { OnEntityRemoved( (Wire.Gmod.Entity)a[0]! ); return null; } );
		// end
	}

	// ---- SERVER ----

	// local function AddMaterials()
	void AddMaterials()
	{
		var (files, directories) = gmfile.Find( "materials/sprites/sbep_assembler_tool/*", "GAME" );
		foreach ( var v in files )
		{
			var sFile = "materials/sprites/sbep_assembler_tool/" + v;
			resource.AddFile( sFile );
		}
	}

	public override bool LeftClick( TraceResult trace )
	{
		Ensure();
		var xPlayer = GetOwner();

		net.Start( "SBEP_PA_LeftClick" );
		net.WriteInt( GetStage(), 2 );
		net.Send( xPlayer );
		return false;
	}

	public override bool RightClick( TraceResult trace )
	{
		Ensure();
		var xPlayer = GetOwner();

		net.Start( "SBEP_PA_RightClick" );
		net.WriteInt( GetStage(), 2 );
		net.Send( xPlayer );
		return false;
	}

	public override bool Reload( TraceResult trace )
	{
		Ensure();
		var xPlayer = GetOwner();

		net.Start( "SBEP_PA_Reload" );
		net.WriteInt( GetStage(), 2 );
		net.Send( xPlayer );

		if ( GetStage() == 1 )
		{
			SetStage( 0 );
		}
		return false;
	}

	/// <summary>TOOL:Holster( wep )</summary>
	public void Holster()
	{
		Ensure();
		var xPlayer = GetOwner();

		SetStage( 0 );

		net.Start( "SBEP_PA_Holster" );
		net.Send( xPlayer );
	}

	/// <summary>self:GetStage()</summary>
	int GetStage() => Stage;
	/// <summary>self:SetStage( n ) (xPlayer:GetTool():SetStage( n ): the player's tool is this object, GAP of the toolgun host)</summary>
	void SetStage( int n ) => Stage = n;

	void SelectionRemoved( int len, Wire.Gmod.Entity? xPlayer )
	{
		SetStage( 0 );
	}

	void Selected( int len, Wire.Gmod.Entity? xPlayer )
	{
		SetStage( 1 );
	}

	void Merge( int len, Wire.Gmod.Entity? xPlayer )
	{
		SetStage( 0 );

		var bNoCollide = GetInfoNum( "sbep_part_assembler_nocollide", 0 );
		var bWeld = GetInfoNum( "sbep_part_assembler_weld", 0 );

		var xAEntity = net.ReadEntity()!;
		var vALocalPos = net.ReadVector();
		var vALocalAng = net.ReadAngle();

		var xBEntity = net.ReadEntity()!;
		var vBLocalPos = net.ReadVector();
		var vBLocalAng = net.ReadAngle();

		var vOldPos = xBEntity.GetPos();
		var vOldAng = xBEntity.GetAngles();

		xBEntity.SetAngles( xBEntity.AlignAngles( xBEntity.LocalToWorldAngles( vBLocalAng ), xAEntity.LocalToWorldAngles( ( -vALocalAng.Forward() ).Angle() ) ) );

		var vAPos = new Vec3( vALocalPos.X, vALocalPos.Y, vALocalPos.Z );
		vAPos = vAPos.Rotate( xAEntity.GetAngles() );
		vAPos = vAPos + xAEntity.GetPos();

		var vBPos = new Vec3( vBLocalPos.X, vBLocalPos.Y, vBLocalPos.Z );
		vBPos = vBPos.Rotate( xBEntity.GetAngles() );
		vBPos = vBPos + xBEntity.GetPos();

		var vDiff = vAPos - vBPos;
		xBEntity.SetPos( xBEntity.GetPos() + vDiff );

		xAEntity.GetPhysicsObject()!.EnableMotion( false );
		xBEntity.GetPhysicsObject()!.EnableMotion( false );

		// local function MoveUndo( Undo, xEntity, vPos , vAng )
		void MoveUndo( object? Undo, Wire.Gmod.Entity xEntity, Vec3 vPos, Ang vAng )
		{
			if ( xEntity.IsValid() )
			{
				xEntity.SetAngles( vAng );
				xEntity.SetPos( vPos );
			}
		}

		UndoCreate( "SBEP Part Assembly" );
		UndoSetPlayer( GetOwner() );
		// undo.AddFunction( MoveUndo, xBEntity, vOldPos, vOldAng ): GAP, the host's undo runs MoveUndo( Undo, xBEntity, vOldPos, vOldAng ) as this record
		UndoAddEntity( new PartMoveUndo( xBEntity.Backing!, vOldPos, vOldAng ) );
		if ( bNoCollide == 1 )
		{
			// local xNoCollide = constraint.NoCollide( xAEntity, xBEntity, 0, 0 ): GAP, IToolEnv.NoCollide
			var xNoCollide = Env.NoCollide( xAEntity.Backing!, xBEntity.Backing!, 0 );
			UndoAddEntity( xNoCollide );
		}
		if ( bWeld == 1 )
		{
			// local xWeld = constraint.Weld( xAEntity, xBEntity, 0, 0, 0, true ): GAP, IToolEnv.Weld
			var xWeld = Env.Weld( xAEntity.Backing!, xBEntity.Backing!, 0, false );
			UndoAddEntity( xWeld );
		}
		UndoFinish();
	}

	// ---- CLIENT ----

	static Dictionary<string, (MaterialRef, double[])> MaterialsInfo()
	{
		var m = new Dictionary<string, (MaterialRef, double[])>();
		void A( string key, string mat, double w, double h ) => m[key] = (Material( "sprites/sbep_assembler_tool/" + mat ), new[] { w, h });
		A( "SWSH", "swshblue", 42, 30 );
		A( "SWSH_MO", "swshblue_mo", 42, 30 );
		A( "SWSH_S", "swshblue_s", 42, 30 );
		A( "SWDH", "swdhgreen", 21, 30 );
		A( "SWDH_MO", "swdhgreen_mo", 21, 30 );
		A( "SWDH_S", "swdhgreen_s", 21, 30 );
		A( "DWSH", "dwshred", 42, 15 );
		A( "DWSH_MO", "dwshred_mo", 42, 15 );
		A( "DWSH_S", "dwshred_s", 42, 15 );
		A( "DWDH", "dwdhyellow", 42, 30 );
		A( "DWDH_MO", "dwdhyellow_mo", 42, 30 );
		A( "DWDH_S", "dwdhyellow_s", 42, 30 );

		A( "INSR", "insert", 42, 30 );
		A( "INSR_MO", "swshblue_mo", 42, 30 );
		A( "INSR_S", "swshblue_s", 42, 30 );

		A( "ESML", "esml", 35, 35 );
		A( "ESML_MO", "esml_mo", 35, 35 );
		A( "ESML_S", "esml_s", 35, 35 );
		A( "ELRG", "elrg", 35, 35 );
		A( "ELRG_MO", "elrg_mo", 35, 35 );
		A( "ELRG_S", "elrg_s", 35, 35 );

		A( "LRC1", "lrc1", 42, 30 );
		A( "LRC1_MO", "lrc1_mo", 42, 30 );
		A( "LRC1_S", "lrc1_s", 42, 30 );
		A( "LRC2", "lrc1", 42, 30 );
		A( "LRC2_MO", "lrc1_mo", 42, 30 );
		A( "LRC2_S", "lrc1_s", 42, 30 );
		A( "LRC3", "lrc3", 42, 30 );
		A( "LRC3_MO", "lrc3_mo", 42, 30 );
		A( "LRC3_S", "lrc3_s", 42, 30 );
		A( "LRC4", "lrc3", 42, 30 );
		A( "LRC4_MO", "lrc3_mo", 42, 30 );
		A( "LRC4_S", "lrc3_s", 42, 30 );
		A( "LRC5", "lrc5", 21, 30 );
		A( "LRC5_MO", "lrc5_mo", 21, 30 );
		A( "LRC5_S", "lrc5_s", 21, 30 );
		A( "LRC6", "lrc5", 21, 30 );
		A( "LRC6_MO", "lrc5_mo", 21, 30 );
		A( "LRC6_S", "lrc5_s", 21, 30 );

		A( "MBSH", "mbsh", 35, 35 );
		A( "MBSH_MO", "mbsh_mo", 35, 35 );
		A( "MBSH_S", "mbsh_s", 35, 35 );

		A( "MOD1x1", "mod1x1", 35, 35 );
		A( "MOD1x1_MO", "mod1x1_mo", 35, 35 );
		A( "MOD1x1_S", "mod1x1_s", 35, 35 );
		A( "MOD2x1", "mod2x1", 35, 35 );
		A( "MOD2x1_MO", "mod2x1_mo", 35, 35 );
		A( "MOD2x1_S", "mod2x1_s", 35, 35 );
		A( "MOD3x1", "mod3x1", 35, 35 );
		A( "MOD3x1_MO", "mod3x1_mo", 35, 35 );
		A( "MOD3x1_S", "mod3x1_s", 35, 35 );
		A( "MOD3x2", "mod3x2", 35, 35 );
		A( "MOD3x2_MO", "mod3x2_mo", 35, 35 );
		A( "MOD3x2_S", "mod3x2_s", 35, 35 );
		A( "MOD1x1e", "esml", 35, 35 );
		A( "MOD1x1e_MO", "esml_mo", 35, 35 );
		A( "MOD1x1e_S", "esml_s", 35, 35 );
		A( "MOD3x2e", "elrg", 35, 35 );
		A( "MOD3x2e_MO", "elrg_mo", 35, 35 );
		A( "MOD3x2e_S", "elrg_s", 35, 35 );
		return m;
	}

	static Vec3 GetSpriteWorldPos( Sprite xSprite )
	{
		var vPos = new Vec3( xSprite.vLocalPos.X, xSprite.vLocalPos.Y, xSprite.vLocalPos.Z );
		vPos = vPos.Rotate( xSprite.xEntity.GetAngles() );
		vPos = vPos + xSprite.xEntity.GetPos();

		return vPos;
	}

	bool IsLookingAtSprite( Sprite xSprite )
	{
		var vPos = GetSpriteWorldPos( xSprite );
		var vA = vPos - LocalPlayer().EyePos();
		var vB = LocalPlayer().EyeAngles().Forward() * vA.Length;
		var vC = vA - vB;
		var fDist = vC.Length;

		var fWidth = xMaterialsInfo[xSprite.sType].Item2[0];
		var fHeight = xMaterialsInfo[xSprite.sType].Item2[1];
		var fRad = Math.Sqrt( ( fWidth * fWidth ) + ( fHeight * fHeight ) ) / 2;

		if ( fDist < fRad ) return true;
		else return false;
	}

	Sprite? GetClosestLookingAtSprite()
	{
		Sprite? xClosest = null;
		double fDist = 0;

		foreach ( var xSprite in aSelectedEntities )
		{
			if ( IsLookingAtSprite( xSprite ) )
			{
				var vPos = GetSpriteWorldPos( xSprite );
				var fTempDist = LocalPlayer().GetPos().Distance( vPos );
				if ( fTempDist < fDist || fDist == 0 )
				{
					fDist = fTempDist;
					xClosest = xSprite;
				}
			}
		}

		return xClosest;
	}

	void ClLeftClick( int len )
	{
		nToolStage = net.ReadInt( 2 );

		var xSprite = GetClosestLookingAtSprite();
		if ( xSprite != null )
		{
			if ( xFirstSelection == null )
			{
				nToolStage = 1;
				xSprite.bSelected = true;
				xFirstSelection = xSprite;

				net.Start( "SBEP_ClSelected" );
				net.SendToServer();

				LocalPlayer().EmitSound( "buttons/button14.wav", 100, 100 );
			}
			else
			{
				if ( xSprite.sType == xFirstSelection.sType && xSprite.xEntity != xFirstSelection.xEntity )
				{
					net.Start( "SBEP_ClMerge" );
					net.WriteEntity( xSprite.xEntity );
					net.WriteVector( xSprite.vLocalPos );
					net.WriteAngle( xSprite.vLocalAng );

					net.WriteEntity( xFirstSelection.xEntity );
					net.WriteVector( xFirstSelection.vLocalPos );
					net.WriteAngle( xFirstSelection.vLocalAng );
					net.SendToServer();

					nToolStage = 0;
					aSelectedEntities = new();
					xFirstSelection = null;

					LocalPlayer().EmitSound( "buttons/button14.wav", 100, 100 );
				}
			}
		}
	}

	void ClRightClick( int len )
	{
		if ( input.IsShiftDown() )
		{
			RunConsoleCommand( "gmod_tool", "sbep_part_spawner" );
			return;
		}

		nToolStage = net.ReadInt( 2 );
		var xEntity = LocalPlayer().GetEyeTrace().Entity;
		if ( xEntity == null || !xEntity.IsValid() ) return;

		// local xPADData = PAD[ string.lower( xEntity:GetModel() ) ]
		if ( PAD.GetValueOrDefault( xEntity.GetModel().ToLowerInvariant() ) is not List<object?> xPADData ) return;

		var bSelected = false;
		var bUnSelect = false;
		for ( var i = 0; i < aSelectedEntities.Count; i++ )
		{
			if ( aSelectedEntities[i].xEntity == xEntity )
			{
				bUnSelect = true;
				if ( aSelectedEntities[i].bSelected )
				{
					bSelected = true;
				}
			}
		}

		if ( !bSelected )
		{
			if ( bUnSelect )
			{
				// aSelectedEntities[i] = nil for the sprites of the entity, then the array is rebuilt without the holes
				aSelectedEntities.RemoveAll( s => s.xEntity == xEntity );
				var aCleanArray = new List<Sprite>();
				foreach ( var xElement in aSelectedEntities )
				{
					aCleanArray.Add( xElement );
				}
				aSelectedEntities = aCleanArray;

				LocalPlayer().EmitSound( "buttons/lightswitch2.wav", 100, 100 );
			}
			else
			{
				foreach ( var xPointData_ in xPADData )
				{
					var xPointData = (Dictionary<string, object?>)xPointData_!;
					var xSprite = new Sprite();
					xSprite.xEntity = xEntity;
					xSprite.sType = (string)xPointData["type"]!;
					xSprite.vLocalPos = (Vec3)xPointData["pos"]!;
					xSprite.vLocalAng = (Ang)xPointData["dir"]!;
					xSprite.bSelected = false;

					aSelectedEntities.Add( xSprite );

					LocalPlayer().EmitSound( "buttons/lightswitch2.wav", 100, 100 );
				}
			}
		}
	}

	void ClReload( int len )
	{
		nToolStage = net.ReadInt( 2 );
		if ( nToolStage == 0 && aSelectedEntities.Count != 0 )
		{
			aSelectedEntities = new();
			LocalPlayer().EmitSound( "buttons/lightswitch2.wav", 100, 100 );
		}
		else if ( nToolStage == 1 && xFirstSelection != null )
		{
			xFirstSelection = null;
			foreach ( var xSprite in aSelectedEntities )
			{
				xSprite.bSelected = false;
			}
			LocalPlayer().EmitSound( "buttons/button15.wav", 100, 100 );
		}
	}

	void ClHolster( int len )
	{
		nToolStage = net.ReadInt( 2 );
		aSelectedEntities = new();
		xFirstSelection = null;
	}

	bool CompareSprites( Sprite a, Sprite b )
	{
		var vAPos = GetSpriteWorldPos( a );
		var vBPos = new Vec3( b.vLocalPos.X, b.vLocalPos.Y, b.vLocalPos.Z );
		vBPos = vBPos.Rotate( b.xEntity.GetAngles() );
		vBPos = vBPos + b.xEntity.GetPos();

		return LocalPlayer().EyePos().Distance( vAPos ) > LocalPlayer().EyePos().Distance( vBPos );
	}

	void DrawSprites()
	{
		// table.sort( aSelectedEntities, CompareSprites )
		var sorted = aSelectedEntities.Cast<object?>().ToList();
		table.sort( sorted, ( a, b ) => CompareSprites( (Sprite)a!, (Sprite)b! ) );
		aSelectedEntities = sorted.Cast<Sprite>().ToList();

		var xClosestLookingAtSprite = GetClosestLookingAtSprite();
		foreach ( var xSprite in aSelectedEntities )
		{
			(MaterialRef, double[]) xSpriteInfo;
			if ( !xSprite.bSelected )
			{
				if ( xClosestLookingAtSprite == xSprite ) xSpriteInfo = xMaterialsInfo[xSprite.sType + "_MO"];
				else xSpriteInfo = xMaterialsInfo[xSprite.sType];
			}
			else
			{
				xSpriteInfo = xMaterialsInfo[xSprite.sType + "_S"];
			}

			var vPos = GetSpriteWorldPos( xSprite );

			cam.Start3D( LocalPlayer().EyePos(), LocalPlayer().EyeAngles() );
			render.SetMaterial( xSpriteInfo.Item1 );
			render.DrawQuadEasy( vPos, LocalPlayer().GetAimVector() * -1, xSpriteInfo.Item2[0], xSpriteInfo.Item2[1], Color( 255, 255, 255, 255 ), 180 );
			cam.End3D();
		}
	}

	void OnEntityRemoved( Wire.Gmod.Entity xEntity )
	{
		var bUnSelect = false;
		for ( var i = 0; i < aSelectedEntities.Count; i++ )
		{
			if ( aSelectedEntities[i].xEntity == xEntity )
			{
				if ( aSelectedEntities[i].bSelected )
				{
					xFirstSelection = null;
					net.Start( "SBEP_ClSelectionRemoved" );
					net.SendToServer();
				}

				// aSelectedEntities[i] = nil
				bUnSelect = true;
			}
		}

		if ( bUnSelect )
		{
			var aCleanArray = new List<Sprite>();
			foreach ( var xElement in aSelectedEntities.Where( s => s.xEntity != xEntity ) )
			{
				aCleanArray.Add( xElement );
			}
			aSelectedEntities = aCleanArray;
		}
	}

	public override void BuildCPanel( Panel panel )
	{
		panel.SetName( "SBEP Part Assembler" );
		panel.DockPadding( 2, 2, 2, 2 );
		panel.DockMargin( 2, 2, 2, 2 );

		var UseCheckBoxA = vgui.Create( "DCheckBoxLabel", panel );
		UseCheckBoxA.DockMargin( 5, 5, 5, 5 );
		UseCheckBoxA.Dock( TOP );
		UseCheckBoxA.SetText( "No Collide Parts" );
		UseCheckBoxA.SetTextColor( Color( 0, 0, 0, 255 ) );
		UseCheckBoxA.SetConVar( "sbep_part_assembler_nocollide" );
		UseCheckBoxA.SetValue( 0 );

		var UseCheckBoxB = vgui.Create( "DCheckBoxLabel", panel );
		UseCheckBoxB.DockMargin( 5, 5, 5, 5 );
		UseCheckBoxB.Dock( TOP );
		UseCheckBoxB.SetText( "Weld Parts" );
		UseCheckBoxB.SetTextColor( Color( 0, 0, 0, 255 ) );
		UseCheckBoxB.SetConVar( "sbep_part_assembler_weld" );
		UseCheckBoxB.SetValue( 0 );
	}
}
