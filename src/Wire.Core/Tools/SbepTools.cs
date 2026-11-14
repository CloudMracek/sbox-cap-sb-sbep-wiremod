using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;
using static Wire.Gmod.GmodConst;
using Wire.Space;
using Wire.Space.Sbep;

namespace Wire.Tools;

/// <summary>What undo.AddFunction( MoveUndo, B, oldPos, oldAng ) restores.</summary>
public sealed record PartMoveUndo( IGameEntity Entity, Vec3 Pos, Ang Angle );

/// <summary>What the lift designer menu is told after a part changes (the SBEPDisableButtons_cl and SBEP_ReCalcViewAngles_LiftDesignMenu_cl messages).</summary>
public sealed record LiftCamInfo( int Active, int Count, double HeightOffset, double ViewRadius, bool CanDown, string? First, string? Second, string? SecondLast );

/// <summary>
/// sources/spacebuild_sbep lua/weapons/gmod_tool/stools/sbep_lift_designer.lua, the server side: the left click starts a lift system; the menu then
/// drives it through the SBEP_Lift*_ser console commands, which are the public methods here (LiftSystem_SER[ply] is the system this tool made).
/// The client side of the file (CreateSBEPLiftDesignerMenu, the camera and BuildCPanel) is not translated yet.
/// </summary>
public sealed class SbepLiftDesignerTool : SbepTool
{
	public override string ToolName => "sbep_lift_designer";
	public override string DisplayName => "Lift System Designer";
	public override string? LeftHelp => "Left click somewhere to begin.";
	// local ConVars = { editing = 0, skin = 0, enableuse = 0, doors = 0, size = 1, type = "M" }
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["editing"] = "0", ["skin"] = "0", ["enableuse"] = "0", ["doors"] = "0", ["size"] = "1", ["type"] = "M",
	};

	// local BMT = { { type = "M" } , { type = "ME" } , { type = "MEdh" } , { type = "MEdw" } , { type = "MR" } , { type = "MT" } , { type = "MX" } , { type = "S" } }
	// local SMT = { { type = "MV" } , { type = "H" } }
	// local LHMT = list.Get( "SBEP_LiftHousingModels" )

	// local BEM = { S = true , S2 = true , H = true }
	static readonly HashSet<string> BEM = new() { "S", "S2", "H" };

	// local LiftSystem_SER = {}
	static readonly Dictionary<IGamePlayer, SbepElevSystem> LiftSystem_SER = new();

	/// <summary>LiftSystem_SER[ply].</summary>
	public SbepElevSystem? System => LiftSystem_SER.GetValueOrDefault( Owner );
	/// <summary>The system's "ActivePart" (1-based).</summary>
	public int ActivePart => System?.GetNWInt( "ActivePart" ) ?? 0;

	Wire.Gmod.Entity Ply => GmodWorld.For( Env.World ).Wrap( Owner );

	public override bool LeftClick( TraceResult trace )
	{
		// if CLIENT then return end
		var ply = Owner;
		var Editing = Num( "editing" ); // ply:GetInfoNum( "sbep_lift_designer_editing", 0 )

		if ( Editing == 0 )
		{
			var startpos = trace.HitPos;
			// LiftSystem_SER[ply] = ents.Create( "sbep_elev_system" ) ... SetPos, SetAngles, SetModel: the engine entity of the scripted entity.
			// GAP: the host spawns the scripted entity itself once the engine entity exists, so the fields the Lua sets before :Spawn() go in as a hook it runs first.
			var host = SpaceHost.For( Env.World );
			host.PreSpawn["sbep_elev_system"] = e =>
			{
				var s = (SbepElevSystem)e;
				s.Skin = Num( "skin" ); // .Skin = ply:GetInfoNum( "sbep_lift_designer_skin", 0 ): the convar of this tool is "skin"
				s.SetNWBool( "Sendable", true );
				s["PLY"] = Ply;
				s.SetOwner( Ply );
				// if CPPI and LiftSystem_SER[ply].CPPISetOwner then LiftSystem_SER[ply]:CPPISetOwner(ply) end   (CPPI is false)
				s.Usable = Num( "enableuse" ) == 1; // .Usable = ply:GetInfoNum( "sbep_lift_designer_enableuse", 0 ) == 1
			};
			var ent = Env.MakeWireEnt( "sbep_elev_system", startpos + new Vec3( 0, 0, 4.65 ), new Ang( 0, -90, 0 ), "models/smallbridge/elevators_small/sbselevp3.mdl", NoSettings2 );
			var sys = ent != null && Dev( ent ) is SpaceDevice sd ? sd.Scripted as SbepElevSystem : null; // Scripted makes the scripted entity (the host runs the hook just before its Spawn)
			host.PreSpawn.Remove( "sbep_elev_system" );
			if ( sys == null ) return false;
			LiftSystem_SER[ply] = sys;

			sys.SetSystemSize( Num( "size" ) );

			var hatchconvar = Num( "doors" );
			sys.SystemTable["UseHatches"] = hatchconvar == 2;
			sys.SystemTable["UseDoors"] = hatchconvar == 3;
			sys.SetNWInt( "ActivePart", 1 );

			var NP = sys.CreatePart();
			sys.AddPartToTable( NP, 1 );
			NP.SetPartType( "M" );
			sys.RefreshParts( 1 );

			sys.PartTable[0].SetRenderMode( RENDERMODE_TRANSCOLOR );
			sys.PartTable[0].SetColor( new WireColor( 255, 255, 255, 180 ) );

			Env.SetConVar( "sbep_lift_designer_editing", "1" ); // ply:ConCommand( "sbep_lift_designer_editing 1" )

			return true;
		}
		return false;
	}

	public override bool RightClick( TraceResult trace ) => false;
	public override bool Reload( TraceResult trace ) => false;

	/// <summary>SBEP_LiftSys_SetLiftPartType_ser.</summary>
	public LiftCamInfo? SetPartType( string type )
	{
		var sys = System!;
		var n = sys.GetNWInt( "ActivePart" );
		// local type = tostring( args[1] )
		if ( n < 1 || n > sys.PartTable.Count ) return null;

		Env.SetConVar( "sbep_lift_designer_type", type ); // ply:ConCommand( "sbep_lift_designer_type "..type )
		sys.PartTable[n - 1].SetPartType( type );
		sys.RefreshParts( n );

		return LiftGetCamHeight( null ); // ply:ConCommand( "SBEP_LiftGetCamHeight_ser" )
	}

	/// <summary>SBEP_LiftSys_InvertLiftPart_ser.</summary>
	public LiftCamInfo? InvertPart()
	{
		var sys = System!;
		var n = sys.GetNWInt( "ActivePart" );
		if ( n < 1 || n > sys.PartTable.Count ) return null;
		sys.PartTable[n - 1].Invert();
		return LiftGetCamHeight( null );
	}

	/// <summary>SBEP_LiftSys_SetLiftPartYaw_ser.</summary>
	public void RotatePartYaw( double yaw )
	{
		var sys = System!;
		var n = sys.GetNWInt( "ActivePart" );
		if ( n < 1 || n > sys.PartTable.Count ) return;
		sys.PartTable[n - 1].RotatePartYaw( yaw );
	}

	/// <summary>SBEP_LiftCancelMenu_ser.</summary>
	public void Cancel()
	{
		System!.Remove();
		Env.SetConVar( "sbep_lift_designer_editing", "0" ); // ply:ConCommand( "sbep_lift_designer_editing 0" )
	}

	/// <summary>SBEP_LiftGetCamHeight_ser: selects part n (when given) and reports what the menu shows.</summary>
	public LiftCamInfo? GetCamHeight( int? n = null ) => LiftGetCamHeight( n );

	LiftCamInfo? LiftGetCamHeight( int? arg )
	{
		var sys = System;
		if ( sys == null ) return null;
		var n = arg ?? sys.GetNWInt( "ActivePart" ); // local n = tonumber(args[1]) / if not n then n = ...GetNWInt("ActivePart")
		sys.SetNWInt( "ActivePart", n );

		var C = sys.GetNWInt( "SBEP_LiftPartCount" );
		if ( n < 1 || n > sys.PartTable.Count ) return null; // PartTable[ n ].PartData.HO is an error of the Lua for a missing part
		var ply = Ply;
		net.Start( "SBEP_SetPHOffsetLiftDesignMenu_cl" );
		net.WriteFloat( (double)sys.PartTable[n - 1].PartData["HO"]! );
		net.Send( ply );
		foreach ( var v in sys.PartTable )
		{
			v.SetRenderMode( RENDERMODE_TRANSCOLOR );
			v.SetColor( new WireColor( 255, 255, 255, 255 ) );
		}
		if ( n == C )
		{
			sys.PartTable[n - 1].SetRenderMode( RENDERMODE_TRANSCOLOR );
			sys.PartTable[n - 1].SetColor( new WireColor( 255, 255, 255, 180 ) );
		}
		else
		{
			sys.PartTable[n - 1].SetRenderMode( RENDERMODE_TRANSCOLOR );
			sys.PartTable[n - 1].SetColor( new WireColor( 200, 255, 200, 255 ) );
			sys.PartTable[C - 1].SetRenderMode( RENDERMODE_TRANSCOLOR );
			sys.PartTable[C - 1].SetColor( new WireColor( 255, 255, 255, 180 ) );
		}

		var radius = sys.PartTable[n - 1].OBBMaxs().Length;
		net.Start( "SBEP_ReCalcViewAngles_LiftDesignMenu_cl" );
		net.WriteFloat( radius );
		net.Send( ply );

		sys["CanDown"] = false;
		if ( n == 1 && Lua.Truthy( sys["MDB"] ) )
		{
			var tracedata = new Trace();
			tracedata.start = sys.PartTable[0].GetPos();
			if ( Lua.Truthy( sys.PartTable[0].PartData.GetValueOrDefault( "Inv" ) ) )
			{
				tracedata.endpos = tracedata.start + 200 * sys.PartTable[0].GetUp();
			}
			else
			{
				tracedata.endpos = tracedata.start - 200 * sys.PartTable[0].GetUp();
			}
			tracedata.filter = new List<Wire.Gmod.Entity> { sys, sys.PartTable[0] };
			var trace = util.TraceHull( tracedata );
			if ( !trace.Hit ) sys["CanDown"] = true;
		}
		net.Start( "SBEPDisableButtons_cl" );
		net.WriteInt( n, 16 );
		net.WriteInt( C, 16 );
		var canDown = Lua.Truthy( sys["CanDown"] );
		net.WriteBit( canDown );
		net.WriteString( sys.PartTable[0].GetPartType()! );
		if ( C > 1 ) net.WriteString( sys.PartTable[1].GetPartType()! );
		if ( C > 2 ) net.WriteString( sys.PartTable[C - 2].GetPartType()! );
		net.Send( ply );

		return new LiftCamInfo( n, C, (double)sys.PartTable[n - 1].PartData["HO"]!, radius, canDown, sys.PartTable[0].GetPartType(), C > 1 ? sys.PartTable[1].GetPartType() : null, C > 2 ? sys.PartTable[C - 2].GetPartType() : null );
	}

	/// <summary>SBEP_LiftConstructPart_ser: adds a part of the convar type at position n.</summary>
	public LiftCamInfo? ConstructPart( int n )
	{
		var sys = System!;
		var type = Info( "type" ); // ply:GetInfo( "sbep_lift_designer_type" )
		//local D = args[2]

		sys.SetNWInt( "ActivePart", n );

		var NP = sys.CreatePart();
		sys.AddPartToTable( NP, n );
		NP.SetPartType( type );

		sys.RefreshParts( n );

		return LiftGetCamHeight( null ); // ply:ConCommand( "SBEP_LiftGetCamHeight_ser" )
	}

	/// <summary>SBEP_LiftFinishSystem_ser.</summary>
	public void Finish()
	{
		var sys = System!;
		net.Start( "SBEP_CloseLiftDesignMenu_cl" );
		net.Send( Ply );
		if ( sys.GetPartCount() > 1 )
		{
			sys.FinishSystem();
		}
		else
		{
			sys.Remove();
		}
		Env.SetConVar( "sbep_lift_designer_editing", "0" );
	}

	/// <summary>SBEP_LiftDeletePart_ser.</summary>
	public LiftCamInfo? DeletePart()
	{
		var sys = System!;
		var n = sys.GetNWInt( "ActivePart" );
		if ( n == 1 && BEM.Contains( sys.PartTable[1].GetPartType() ?? "" ) ) return null;

		sys.RemovePartFromTable( n );
		sys.RefreshParts( 1 );

		var C = sys.GetPartCount();
		if ( n > C )
		{
			sys.SetNWInt( "ActivePart", C );
		}
		return LiftGetCamHeight( null );
	}
}
