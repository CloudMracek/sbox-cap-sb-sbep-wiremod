using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;
using static Wire.Gmod.GmodConst;
using Wire.Space;
using Wire.Space.Sbep;

namespace Wire.Tools;

/// <summary>Optional engine queries of the SBEP stools.</summary>
public interface IToolEnvSbep
{
	/// <summary>util.TraceHull(start, endpos) with the filter did not hit anything.</summary>
	bool HullClear( Vec3 start, Vec3 end, IReadOnlyList<IGameEntity?> filter ) => false;
}

/// <summary>Base of the SBEP stools (spacebuild_sbep/lua/weapons/gmod_tool/stools): the stool name is the mode, no wire_ prefix.</summary>
public abstract class SbepTool : WireTool
{
	public override string Mode => ToolName;
	public override string Category => "SBEP";
	public override int MaxDefault => 0;
	public override string? LeftHelp => null;
	protected static readonly IReadOnlyDictionary<string, object> NoSettings2 = new Dictionary<string, object>();

	protected void Chat( string text ) => Env.Notify( text, 0, 7 );
	protected WireDevice? Dev( IGameEntity? e ) => e == null ? null : Env.LookupDevice( e );
	/// <summary>The scripted (shim) entity that stands on the engine entity: what the Lua of the stool holds as trace.Entity.</summary>
	protected T? Scripted<T>( IGameEntity? e ) where T : Wire.Gmod.Entity => Dev( e ) is SpaceDevice sd ? sd.Scripted as T : null;
	/// <summary>The shim entity of an engine entity.</summary>
	protected Wire.Gmod.Entity Wrap( IGameEntity e ) => GmodWorld.For( Env.World ).Wrap( e );
	protected static bool Valid( IGameEntity? e ) => e is { IsValid: true };
	protected static bool IsClass( IGameEntity? e, string cls ) => e is { IsValid: true } && e.ClassName == cls;
	protected IToolEnvSbep? HostSbep => Env as IToolEnvSbep;
	protected IGameEntity? EntityOfDevice( WireNode n ) => Env.World.GameOrEmpty.EntityOf( n );

	/// <summary>The placement angle the gyropod stools use: the surface angle with 90 added to the pitch.</summary>
	protected static Ang PodAngle( TraceResult trace )
	{
		var a = SourceMath.VectorAngles( trace.HitNormal );
		return new Ang( a.P + 90, a.Y, a.R );
	}

	/// <summary>hitpos - hitnormal * OBBMins.z for the gyropods.</summary>
	protected Vec3 PodPos( IGameEntity ent, TraceResult trace ) => trace.HitPos - trace.HitNormal * Env.ObbMins( ent ).Z;

	protected void UndoEntities( string name, IGameEntity main, IEnumerable<WireNode>? extra )
	{
		var list = new List<object> { main };
		if ( extra != null ) foreach ( var n in extra ) if ( EntityOfDevice( n ) is { } e ) list.Add( e );
		Env.Undo( name, list );
	}
}

/// <summary>gyropod_advanced: spawns DataSchmuck's Gyro-Pod and links a vehicle to it (right click the pod, then the vehicle).</summary>
public sealed class GyropodAdvancedTool : SbepTool
{
	public override string ToolName => "gyropod_advanced";
	public override string DisplayName => "Gyro-Pod";
	public override string WireClass => "gyropod_advanced";
	public override string MaxLimitName => "gyropod_advanceds";
	public override int MaxDefault => 20;
	public override string? LeftHelp => "Left-Click to spawn.  Right click the Gyro-Pod to start linking a vehicle.";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["model"] = "models/spacebuild/nova/drone2.mdl" };

	Wire.Space.Sbep.GyropodAdvanced? gyro; // self.AdvGyro
	/// <summary>self.AdvGyro: the pod picked by the first right click.</summary>
	public Wire.Space.Sbep.GyropodAdvanced? Pending => gyro;

	public override bool LeftClick( TraceResult trace )
	{
		if ( !trace.Hit ) return false;
		if ( trace.Entity is { IsValid: true } p && p.IsPlayer() ) return false;
		if ( Scripted<Wire.Space.Sbep.GyropodAdvanced>( trace.Entity ) is { } own1 && Equals( own1["pl"], Wrap( Owner ) ) ) return true;
		if ( !Env.CheckLimit( "gyropod_advanceds" ) ) return false;
		// MakeDataGPod( ply, Model, trace.HitPos, Ang ): ents.Create( "gyropod_advanced" ) ... :Spawn(), :SetPlayer( pl ), table.Merge( datagpod:GetTable(), { pl = pl } ), pl:AddCount
		var ent = Env.MakeWireEnt( "gyropod_advanced", trace.HitPos, PodAngle( trace ), Info( "model" ), NoSettings2 );
		if ( ent == null ) return false;
		if ( Scripted<Wire.Space.Sbep.GyropodAdvanced>( ent ) is { } datagpod ) { datagpod.SetPlayer( Wrap( Owner ) ); datagpod["pl"] = Wrap( Owner ); }
		Env.SetPos( ent, PodPos( ent, trace ) );
		Env.Undo( "Gyro Pod Advanced", new List<object> { ent } );
		Env.AddCleanup( "gyropod_advanceds", ent );
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( Stage == 0 && IsClass( trace.Entity, "gyropod_advanced" ) )
		{
			gyro = Scripted<Wire.Space.Sbep.GyropodAdvanced>( trace.Entity ); // self.AdvGyro = trace.Entity
			Stage = 1;
			return true;
		}
		if ( Stage == 1 && trace.Entity is { IsValid: true } v && v.IsVehicle() )
		{
			Chat( gyro != null && gyro.Link( Wrap( v ) ) ? "Vehicle linked to Gyro-Pod!" : "Link failed!" );
			Stage = 0;
			gyro = null;
			return true;
		}
		Chat( "Left click to spawn.  To link, right click the Gyro-Pod first, THEN the vehicle!" );
		return false;
	}

	public override bool Reload( TraceResult trace )
	{
		if ( Stage == 0 && IsClass( trace.Entity, "gyropod_advanced" ) ) gyro = null;
		if ( Stage == 0 )
		{
			if ( !Valid( trace.Entity ) ) return false;
			Env.SetConVar( "gyropod_advanced_model", trace.Entity!.GetModel() );
		}
		Stage = 0;
		return true;
	}
}

/// <summary>wireless_gyropod: LoRAWN's gyropod; same spawn and link flow, the pod is frozen where it is placed.</summary>
public sealed class WirelessGyropodTool : SbepTool
{
	public override string ToolName => "wireless_gyropod";
	public override string DisplayName => "Wireless Gyropod";
	public override string WireClass => "wireless_gyropod";
	public override string MaxLimitName => "wireless_gyropods";
	public override int MaxDefault => 20;
	public override string? LeftHelp => "To Spawn: Left-Click. To Link: Right-Click the gyropod, then the vehicle.";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["model"] = "models/spacebuild/nova/drone2.mdl" };

	Wire.Space.Sbep.WirelessGyropod? gyro; // self.gyro
	public Wire.Space.Sbep.WirelessGyropod? Pending => gyro;

	public override bool LeftClick( TraceResult trace )
	{
		if ( !trace.Hit ) return false;
		if ( trace.Entity is { IsValid: true } p && p.IsPlayer() ) return false;
		if ( !Env.CheckLimit( "wireless_gyropods" ) ) return false;
		if ( Scripted<Wire.Space.Sbep.WirelessGyropod>( trace.Entity ) is { } own2 && Equals( own2["owner"], Wrap( Owner ) ) ) return true;
		// ConstructGyropod( owner, model, pos, ang ): ents.Create( "wireless_gyropod" ) ... :Spawn(), :SetPlayer( owner ), table.Add( gyropod:GetTable(), { owner = owner } ), owner:AddCount
		var ent = Env.MakeWireEnt( "wireless_gyropod", trace.HitPos, PodAngle( trace ), Info( "model" ), NoSettings2 );
		if ( ent == null ) return false;
		if ( Scripted<Wire.Space.Sbep.WirelessGyropod>( ent ) is { } gyropod ) { gyropod.SetPlayer( Wrap( Owner ) ); gyropod["owner"] = Wrap( Owner ); }
		Env.SetPos( ent, PodPos( ent, trace ) );
		ent.GetPhysicsObject()?.EnableMotion( false );
		Env.Undo( "wirelessgyropod", new List<object> { ent } );
		Env.AddCleanup( "wireless_gyropods", ent );
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( Stage == 0 )
		{
			if ( IsClass( trace.Entity, "wireless_gyropod" ) )
			{
				gyro = Scripted<Wire.Space.Sbep.WirelessGyropod>( trace.Entity ); // self.gyro = trace.Entity
				Stage = 1;
				return true;
			}
			Chat( "Entity is not a gyropod!" );
			return false;
		}
		if ( trace.Entity is { IsValid: true } v && v.IsVehicle() )
		{
			Chat( gyro != null && gyro.Link( Wrap( v ) ) ? "Link successful!" : "Link failed!" );
			gyro = null;
			Stage = 0;
			return true;
		}
		Chat( "Entity is not a vehicle!" );
		return false;
	}

	public override bool Reload( TraceResult trace )
	{
		if ( Stage == 0 && IsClass( trace.Entity, "wireless_gyropod" ) ) gyro = null;
		if ( Stage == 0 )
		{
			if ( !Valid( trace.Entity ) ) return false;
			Env.SetConVar( "wireless_gyropod_model", trace.Entity!.GetModel() );
		}
		Stage = 0;
		return true;
	}
}

/// <summary>sbep_docking_clamp: spawns a clamp of the chosen model, or a compatible counterpart next to an existing one.</summary>
public sealed class SbepDockingClampTool : SbepTool
{
	public override string ToolName => "sbep_docking_clamp";
	public override string DisplayName => "Docking Clamp";
	public override string? LeftHelp => "Left-click to spawn a docking clamp, or right-click an existing clamp to spawn a counterpart.";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/smallbridge/panels/sbpaneldockin.mdl", ["allowuse"] = "1",
	};

	static readonly IReadOnlyDictionary<string, object?> DockingClampModels = Gmod.list.Get( "SBEP_DockingClampModels" );

	/// <summary>The common part of LeftClick and RightClick: ents.Create, SetModel, SetDockType, Spawn, Initialize, Activate and the effect points.</summary>
	IGameEntity? Spawn( string model, Dictionary<string, object?> Data, Vec3 pos, Ang ang, out SbepBaseDockingClamp? clamp )
	{
		clamp = null;
		// local DockEnt = ents.Create( "sbep_base_docking_clamp" ) ... DockEnt:SetModel( model ) DockEnt:Spawn(): the entity stands on the device MakeWireEnt makes
		var ent = Env.MakeWireEnt( "sbep_base_docking_clamp", pos, ang, model, NoSettings2 );
		if ( ent == null || Dev( ent ) is not SpaceDevice sd || sd.Scripted is not SbepBaseDockingClamp DockEnt ) return null;
		// DockEnt.SPL = ply
		DockEnt.SetDockType( (string?)Data.GetValueOrDefault( "ALType" ) );
		DockEnt.Initialize();
		// DockEnt:Activate()
		// if CPPI and DockEnt.CPPISetOwner and IsValid(ply) then DockEnt:CPPISetOwner(ply) end: CPPI is false in S&box
		var n = 0;
		foreach ( var P_ in (List<object?>)Data["EfPoints"]! )
		{
			n++;
			var P = (Dictionary<string, object?>)P_!;
			DockEnt.SetNetworkedVector( "EfVec" + Lua.Num( n ), (Vec3)P["vec"]! );
			DockEnt.SetNetworkedInt( "EfSp" + Lua.Num( n ), (int)Convert.ToDouble( P["sp"] ) );
		}
		clamp = DockEnt;
		return ent;
	}

	/// <summary>undo.AddEntity( DockEnt ) and one undo.AddEntity( door ) per door of DockEnt.Doors.</summary>
	void FinishUndo( IGameEntity ent )
	{
		// GAP: the doors are entities of the shim without an engine entity, the undo list holds the clamp.
		UndoEntities( "SBEP Docking Clamp", ent, null );
	}

	public override bool LeftClick( TraceResult trace )
	{
		var model = Info( "model" );
		var Data = DockingClampModels.GetValueOrDefault( model.ToLowerInvariant() ) as Dictionary<string, object?>;
		if ( Data == null ) throw new InvalidOperationException( "attempt to index local 'Data' (a nil value)" );

		var pos = trace.HitPos;

		var ent = Spawn( model, Data, pos, default, out var DockEnt );
		if ( ent == null || DockEnt == null ) return false;

		DockEnt.SetPos( pos - new Vec3( 0, 0, Env.ObbMins( ent ).Z ) );
		DockEnt.Usable = Num( "allowuse" ) == 1;

		DockEnt.AddDockDoor();

		FinishUndo( ent );

		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( !trace.Hit || !Valid( trace.Entity ) ) return false;
		if ( trace.Entity!.ClassName != "sbep_base_docking_clamp" ) return false;
		if ( Dev( trace.Entity ) is not SpaceDevice dd || dd.Scripted is not SbepBaseDockingClamp dock ) return false;
		var type = dock.ALType;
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
				var pos = dock.GetPos();
				var ang = dock.GetAngles();

				var AYaw = ((Dictionary<string, object?>)((List<object?>)data["Compatible"]!)[check - 1]!).GetValueOrDefault( "AYaw" );
				var nang = new Ang( ang.P, ang.Y + (AYaw == null ? 0 : Convert.ToDouble( AYaw )), ang.R );
				var ent = Spawn( model, data, pos, nang, out var DockEnt );
				if ( ent == null || DockEnt == null ) return false;
				DockEnt.Usable = dock.Usable;

				DockEnt.SetPos( new Vec3( 0, -50, 100 ) + pos - new Vec3( 0, 0, Env.ObbMins( ent ).Z ) );
				DockEnt.SetAngles( nang );

				DockEnt.AddDockDoor();

				dock.DMode = 2;
				DockEnt.DMode = 2;

				FinishUndo( ent );

				return true;
			}
		}
		return false;
	}
}

/// <summary>sbep_door: spawns a door controller with the doors of the chosen panel model; right click a door to cycle its class.</summary>
public sealed class SbepDoorTool : SbepTool
{
	public override string ToolName => "sbep_door";
	public override string DisplayName => "Door";
	public override string? LeftHelp => "Left click to spawn a door. Right-click a door to cycle through any alternative models.";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["skin"] = "0", ["model"] = "models/smallbridge/panels/sbpaneldoor.mdl", ["wire"] = "1", ["enableuse"] = "1",
	};

	public override bool LeftClick( TraceResult trace )
	{
		if ( Num( "wire" ) == 0 && Num( "enableuse" ) == 0 )
		{
			Env.Notify( "Cannot be both unusable and unwireable.", 1, 4 );
			return false;
		}
		var model = Info( "model" );
		// local ent = ents.Create( "sbep_base_door_controller" ) ... ent:Spawn() ent:Activate()
		// the controller is the scripted entity standing on the device that MakeWireEnt spawns
		var ent = Env.MakeWireEnt( "sbep_base_door_controller", trace.HitPos, default, model, NoSettings2 );
		if ( ent == null || Dev( ent ) is not SpaceDevice sd || sd.Scripted is not SbepBaseDoorController dc ) return false;
		dc.SetModel( model );
		dc.SetSkin( (int)Num( "skin" ) );
		dc.SetUsable( Num( "enableuse" ) == 1 );
		Env.SetPos( ent, trace.HitPos - new Vec3( 0, 0, Env.ObbMins( ent ).Z ) );
		dc.AddDoors();
		dc.MakeWire( Num( "wire" ) == 1 );
		// undo.AddEntity( ent ) and one undo.AddEntity( v ) per door of ent.DT
		// GAP: the doors are entities of the shim without an engine entity, the undo list holds the controller; its OnRemove removes the doors.
		UndoEntities( "SBEP Door", ent, null );
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( !trace.Hit || !Valid( trace.Entity ) || trace.Entity!.ClassName != "sbep_base_door" ) return false;
		if ( Dev( trace.Entity ) is not SpaceDevice dd || dd.Scripted is not SbepBaseDoor door ) return false;
		door.SetDoorClass( (door.GetDoorClass() ?? 0) + 1 );
		return true;
	}
}

/// <summary>sbep_smb_skin_selector: sets the skin of a SmallBridge prop (glass variants double the skin index).</summary>
public sealed class SbepSmbSkinSelectorTool : SbepTool
{
	public override string ToolName => "sbep_smb_skin_selector";
	public override string DisplayName => "SmallBridge Skin Selector";
	public override string? LeftHelp => "Left click a prop to switch to the selected skin.";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["skin"] = "0", ["glass"] = "0" };

	public override bool LeftClick( TraceResult trace )
	{
		if ( !Valid( trace.Entity ) ) return false;
		var ent = trace.Entity!;
		if ( !ent.GetModel().ToLowerInvariant().Contains( "smallbridge" ) ) return false;
		var skin = Num( "skin" );
		var glass = Num( "glass" );
		ent.SetSkin( (int)(ent.SkinCount() == 10 ? 2 * skin + glass : skin) );
		return true;
	}
}

/// <summary>sbep_part_spawner: spawns a SmallBridge prop (or a livable module) with the chosen skin, optionally welded to what was clicked.</summary>
public sealed class SbepPartSpawnerTool : SbepTool
{
	public override string ToolName => "sbep_part_spawner";
	public override string DisplayName => "Part Spawner";
	public override string? LeftHelp => "Left click to spawn a prop. Shift + Right click to toggle between Part Spawner and Part Assembler Tool.";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/smallbridge/hulls_sw/sbhulle1.mdl", ["skin"] = "0", ["glass"] = "0", ["hab_mod"] = "0", ["weld"] = "0",
	};

	public override bool LeftClick( TraceResult trace )
	{
		var model = Info( "model" );
		var pos = trace.HitPos;
		IGameEntity? ent = Num( "hab_mod" ) == 1
			? Env.MakeWireEnt( "livable_module", pos, default, model, NoSettings2 )
			: Env.World.GameOrEmpty.SpawnProp( Owner, pos, default, model, false );
		if ( ent == null ) return false;
		var skin = Num( "skin" );
		ent.SetSkin( (int)(ent.SkinCount() > 5 ? skin * 2 + Num( "glass" ) : skin) );
		Env.SetPos( ent, pos - new Vec3( 0, 0, Env.ObbMins( ent ).Z ) );
		if ( Num( "weld" ) == 1 && Valid( trace.Entity ) ) Env.Weld( ent, trace.Entity, (int)trace.PhysicsBone, false );
		Env.Undo( "SBEP Part", new List<object> { ent } );
		return true;
	}

	/// <summary>The right click only asks the client to switch to the assembler on Shift.</summary>
	public override bool RightClick( TraceResult trace ) => false;
}

/// <summary>What undo.AddFunction( MoveUndo, B, oldPos, oldAng ) restores.</summary>
public sealed record PartMoveUndo( IGameEntity Entity, Vec3 Pos, Ang Angle );

/// <summary>
/// sbep_part_assembler: the attachment points are picked on the client; the server tracks the stage and, on the client's merge message,
/// aligns the second part onto the first, freezes both and optionally nocollides/welds them.
/// </summary>
public sealed class SbepPartAssemblerTool : SbepTool
{
	public override string ToolName => "sbep_part_assembler";
	public override string DisplayName => "Part Assembler";
	public override string? LeftHelp => "Left-click an attachment point. Right-click to show/hide attachment points. Reload to hide all attachment points.";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["skin"] = "0", ["mode"] = "1", ["nocollide"] = "0", ["weld"] = "0",
	};

	/// <summary>The stage each click was reported to the client at (the net messages SBEP_PA_*).</summary>
	public readonly List<(string Message, int Stage)> Sent = new();

	public override bool LeftClick( TraceResult trace ) { Sent.Add( ("SBEP_PA_LeftClick", Stage) ); return false; }
	public override bool RightClick( TraceResult trace ) { Sent.Add( ("SBEP_PA_RightClick", Stage) ); return false; }
	public override bool Reload( TraceResult trace )
	{
		Sent.Add( ("SBEP_PA_Reload", Stage) );
		if ( Stage == 1 ) Stage = 0;
		return false;
	}
	public void Holster() { Stage = 0; Sent.Add( ("SBEP_PA_Holster", 0) ); }
	/// <summary>net SBEP_ClSelected.</summary>
	public void Selected() => Stage = 1;
	/// <summary>net SBEP_ClSelectionRemoved.</summary>
	public void SelectionRemoved() => Stage = 0;

	/// <summary>net SBEP_ClMerge: part B is moved so its attachment point meets part A's, facing it.</summary>
	public void Merge( IGameEntity a, Vec3 aLocalPos, Ang aLocalAng, IGameEntity b, Vec3 bLocalPos, Ang bLocalAng )
	{
		Stage = 0;
		var noCollide = Num( "nocollide" ) == 1;
		var weld = Num( "weld" ) == 1;
		var oldPos = b.GetPos();
		var oldAng = b.GetAngles();

		var from = b.LocalToWorldAngles( bLocalAng );
		var facing = SourceMath.VectorAngles( -SourceMath.AngleVectors( aLocalAng ).Forward );
		var to = a.LocalToWorldAngles( facing );
		b.SetAngles( b.GetPhysicsObject()?.AlignAngles( from, to ) ?? to );

		var aPos = SourceMath.Rotate( aLocalPos, a.GetAngles() ) + a.GetPos();
		var bPos = SourceMath.Rotate( bLocalPos, b.GetAngles() ) + b.GetPos();
		b.SetPos( b.GetPos() + (aPos - bPos) );

		a.GetPhysicsObject()?.EnableMotion( false );
		b.GetPhysicsObject()?.EnableMotion( false );

		var undo = new List<object> { new PartMoveUndo( b, oldPos, oldAng ) };
		if ( noCollide && Env.NoCollide( a, b, 0 ) is { } nc ) undo.Add( nc );
		if ( weld && Env.Weld( a, b, 0, false ) is { } w ) undo.Add( w );
		Env.Undo( "SBEP Part Assembly", undo );
	}
}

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
