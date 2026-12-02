using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;
using Wire.Space.Sbep;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

/// <summary>The SBEP stools: gyropod_advanced, wireless_gyropod, sbep_docking_clamp, sbep_door, sbep_smb_skin_selector, sbep_part_spawner, sbep_part_assembler, sbep_lift_designer.</summary>
public class SbepToolTests
{
	static FakeToolEnv Mk( string name ) => new( ToolRegistry.Create( name )! );
	static readonly Vec3 Up = new( 0, 0, 1 );
	static int idx = 900;

	static FakeEntity Prop( FakeToolEnv env, string cls, string model = "models/props_c17/oildrum001.mdl", WireDevice? dev = null )
	{
		var p = new FakePhysics();
		var e = new FakeEntity( idx++, cls ) { Phys = p, PhysObjects = new List<FakePhysics?> { p }, Owner = env.Player, Model = model };
		if ( dev != null ) env.Devices[e] = dev;
		return e;
	}

	[Fact]
	public void ToolNamesAreRegistered()
	{
		foreach ( var n in new[] { "gyropod_advanced", "wireless_gyropod", "sbep_docking_clamp", "sbep_door", "sbep_smb_skin_selector", "sbep_part_spawner", "sbep_part_assembler", "sbep_lift_designer" } )
		{
			var t = ToolRegistry.Create( n );
			Assert.NotNull( t );
			Assert.Equal( n, t!.Mode );
			Assert.Equal( "SBEP", t.Category );
		}
	}

	// ---- gyropods ----

	[Theory]
	[InlineData( "gyropod_advanced", "gyropod_advanceds", "Gyro Pod Advanced" )]
	[InlineData( "wireless_gyropod", "wireless_gyropods", "wirelessgyropod" )]
	public void GyropodLeftClickSpawnsAndPlacesOnTheSurface( string tool, string limit, string undo )
	{
		var env = Mk( tool );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, new Vec3( 10, 20, 30 ), Up ) ) );
		var e = Assert.Single( env.Made );
		Assert.Equal( tool, e.ClassName );
		Assert.Equal( "models/spacebuild/nova/drone2.mdl", e.Model );
		Assert.Equal( new Vec3( 10, 20, 33 ), e.Pos ); // hitpos - normal * OBBMins.z (-3)
		Assert.Contains( "limit " + limit, env.Log );
		Assert.Equal( (undo, 1), env.Undos.Single() );
		Assert.Contains( "cleanup", string.Join( ",", env.Log ) );
	}

	[Theory]
	[InlineData( "gyropod_advanced" )]
	[InlineData( "wireless_gyropod" )]
	public void GyropodLeftClickRefusesPlayersLimitAndOwnPods( string tool )
	{
		var env = Mk( tool );
		Assert.False( env.Tool.LeftClick( new TraceResult() ) );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( new FakePlayer( 9, "x" ), Up, Up ) ) );
		env.LimitReached = true;
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		env.LimitReached = false;
		Assert.Empty( env.Made );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		var pod = env.Made[0];
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( pod, pod.Pos, Up ) ) );
		// gyropod_advanced: clicking your own pod does nothing. wireless_gyropod.lua compares GetTable().pl but ConstructGyropod stores owner, so the original spawns another pod
		Assert.Equal( tool == "gyropod_advanced" ? 1 : 2, env.Made.Count );
	}

	[Fact]
	public void WirelessGyropodIsFrozenWhenPlaced()
	{
		var env = Mk( "wireless_gyropod" );
		env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) );
		Assert.False( ((FakePhysics)env.Made[0].Phys!).MotionEnabled );
	}

	[Fact]
	public void GyropodAdvancedLinksAVehicleInTwoRightClicks()
	{
		var env = Mk( "gyropod_advanced" );
		env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) );
		var pod = env.Made[0];
		var seat = Prop( env, "prop_vehicle_prisoner_pod" ); seat.Vehicle = true;
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( seat, Vec3.Zero, Up ) ) ); // not a pod first
		Assert.Contains( env.Notes, n => n.StartsWith( "Left click to spawn" ) );
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( pod, Vec3.Zero, Up ) ) );
		Assert.Equal( 1, env.Tool.Stage );
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( Prop( env, "prop_physics" ), Vec3.Zero, Up ) ) );
		Assert.Equal( 1, env.Tool.Stage );
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( seat, Vec3.Zero, Up ) ) );
		Assert.Equal( 0, env.Tool.Stage );
		Assert.Contains( "Vehicle linked to Gyro-Pod!", env.Notes );
		Assert.Same( Wire.Gmod.GmodWorld.For( env.World ).Wrap( seat ), ((Wire.Space.Sbep.GyropodAdvanced)((Wire.Space.SpaceDevice)env.Devices[pod]).Scripted!).Pod );
	}

	[Fact]
	public void WirelessGyropodLinksAndReportsWrongTargets()
	{
		var env = Mk( "wireless_gyropod" );
		env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) );
		var pod = env.Made[0];
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( Prop( env, "prop_physics" ), Vec3.Zero, Up ) ) );
		Assert.Contains( "Entity is not a gyropod!", env.Notes );
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( pod, Vec3.Zero, Up ) ) );
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( Prop( env, "prop_physics" ), Vec3.Zero, Up ) ) );
		Assert.Contains( "Entity is not a vehicle!", env.Notes );
		var seat = Prop( env, "prop_vehicle_jeep" ); seat.Vehicle = true;
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( seat, Vec3.Zero, Up ) ) );
		Assert.Contains( "Link successful!", env.Notes );
		Assert.Same( Wire.Gmod.GmodWorld.For( env.World ).Wrap( seat ), ((Wire.Space.Sbep.WirelessGyropod)((Wire.Space.SpaceDevice)env.Devices[pod]).Scripted!).Pod );
		Assert.Equal( 0, env.Tool.Stage );
	}

	[Theory]
	[InlineData( "gyropod_advanced" )]
	[InlineData( "wireless_gyropod" )]
	public void GyropodReloadCopiesTheModelAndCancelsTheLink( string tool )
	{
		var env = Mk( tool );
		var prop = Prop( env, "prop_physics", "models/props_junk/gascan001a.mdl" );
		Assert.False( env.Tool.Reload( new TraceResult() ) );
		Assert.True( env.Tool.Reload( FakeToolEnv.Hit( prop, Vec3.Zero, Up ) ) );
		Assert.Contains( $"convar {tool}_model=models/props_junk/gascan001a.mdl", env.Log );
		env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) );
		env.Tool.RightClick( FakeToolEnv.Hit( env.Made[0], Vec3.Zero, Up ) );
		Assert.Equal( 1, env.Tool.Stage );
		Assert.True( env.Tool.Reload( FakeToolEnv.Hit( prop, Vec3.Zero, Up ) ) );
		Assert.Equal( 0, env.Tool.Stage );
	}

	// ---- docking clamp ----

	const string ClampModel = "models/smallbridge/ship parts/sblandramp.mdl";

	[Fact]
	public void DockingClampSpawnsWithItsTypeAndDoors()
	{
		var env = Mk( "sbep_docking_clamp" );
		env.ConVars.Set( "model", ClampModel );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, new Vec3( 1, 2, 3 ), Up ) ) );
		var e = Assert.Single( env.Made );
		var c = ((Wire.Space.Sbep.SbepBaseDockingClamp)((Wire.Space.SpaceDevice)env.Devices[e]).Scripted!);
		Assert.Equal( (string)((System.Collections.Generic.Dictionary<string, object?>)Wire.Gmod.list.Get( "SBEP_DockingClampModels" )[ClampModel.ToLowerInvariant()]!)["ALType"], c.ALType );
		Assert.True( c.Usable );
		Assert.Equal( new Vec3( 1, 2, 6 ), e.Pos );
		Assert.Equal( 1 + ( c.Doors?.Count ?? 0 ), env.Undos.Single().Count ); // undo.AddEntity( DockEnt ) and one per door, as the Lua
	}

	[Fact]
	public void DockingClampAllowUseAndUnknownModels()
	{
		var env = Mk( "sbep_docking_clamp" );
		env.ConVars.Set( "model", ClampModel );
		env.ConVars.Set( "allowuse", "0" );
		env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) );
		Assert.False( ((Wire.Space.Sbep.SbepBaseDockingClamp)((Wire.Space.SpaceDevice)env.Devices[env.Made[0]]).Scripted!).Usable );
		env.ConVars.Set( "model", "models/nothing.mdl" );
		Assert.Throws<System.InvalidOperationException>( () => env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) ); // Data is nil: the Lua errors
	}

	[Fact]
	public void DockingClampRightClickClickSpawnsACompatibleCounterpart()
	{
		var env = Mk( "sbep_docking_clamp" );
		env.ConVars.Set( "model", ClampModel );
		env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) );
		var first = env.Made[0];
		var dock = ((Wire.Space.Sbep.SbepBaseDockingClamp)((Wire.Space.SpaceDevice)env.Devices[first]).Scripted!);
		first.Pos = new Vec3( 10, 20, 30 );
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( Prop( env, "prop_physics" ), Vec3.Zero, Up ) ) );
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( first, first.Pos, Up ) ) );
		Assert.Equal( 2, env.Made.Count );
		var second = env.Made[1];
		var other = ((Wire.Space.Sbep.SbepBaseDockingClamp)((Wire.Space.SpaceDevice)env.Devices[second]).Scripted!);
		Assert.Equal( 2, dock.DMode );
		Assert.Equal( 2, other.DMode );
		Assert.Contains( other.CompatibleLocks!, t => (string?)((System.Collections.Generic.Dictionary<string, object?>)t!)["Type"] == dock.ALType );
		Assert.Equal( 10, second.Pos.X );
		Assert.Equal( 20 - 50, second.Pos.Y );
		Assert.Equal( 30 + 100 + 3, second.Pos.Z );
		Assert.Equal( 2, env.Undos.Count );
	}

	// ---- door ----

	[Fact]
	public void DoorToolSpawnsAControllerWithDoorsAndWire()
	{
		var env = Mk( "sbep_door" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, new Vec3( 5, 6, 7 ), Up ) ) );
		var e = env.Made.Single();
		var dc = (Wire.Space.Sbep.SbepBaseDoorController)((Wire.Space.SpaceDevice)env.Devices[e]).Scripted!;
		Assert.Equal( "models/smallbridge/panels/sbpaneldoor.mdl", e.Model );
		Assert.Equal( new Vec3( 5, 6, 10 ), e.Pos );
		Assert.True( dc.EnableUse );
		Assert.True( dc.EnableWire );
		Assert.NotEmpty( dc.DT );
		Assert.Equal( 1 + dc.DT!.Count, env.Undos.Single().Count ); // undo.AddEntity( DoorController ) and one per door, as the Lua
	}

	[Fact]
	public void DoorToolOptionsAndRefusal()
	{
		var env = Mk( "sbep_door" );
		env.ConVars.Set( "wire", "0" ); env.ConVars.Set( "enableuse", "0" );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		Assert.Contains( "Cannot be both unusable and unwireable.", env.Notes );
		Assert.Empty( env.Made );
		env.ConVars.Set( "enableuse", "1" ); env.ConVars.Set( "skin", "3" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		var e = env.Made[0];
		Assert.Equal( 3, e.Skin );
		Assert.False( ((Wire.Space.Sbep.SbepBaseDoorController)((Wire.Space.SpaceDevice)env.Devices[e]).Scripted!).EnableWire );
	}

	[Fact]
	public void DoorToolRightClickCyclesTheDoorClass()
	{
		var env = Mk( "sbep_door" );
		var e = Prop( env, "sbep_base_door" );
		var sd = new Wire.Space.SpaceDevice( env.World, "sbep_base_door" );
		env.Devices[e] = sd;
		var door = (Wire.Space.Sbep.SbepBaseDoor)sd.Scripted!;
		door.SetDoorType( "Door_AnimS1" );
		var before = door.GetDoorClass();
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( e, Vec3.Zero, Up ) ) );
		Assert.NotEqual( before, door.GetDoorClass() );
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( Prop( env, "prop_physics" ), Vec3.Zero, Up ) ) );
	}

	// ---- skin selector ----

	[Fact]
	public void SkinSelectorSetsSmallBridgeSkins()
	{
		var env = Mk( "sbep_smb_skin_selector" );
		var plain = Prop( env, "prop_physics", "models/SmallBridge/panels/x.mdl" );
		plain.SkinCountValue = 5;
		env.ConVars.Set( "skin", "3" ); env.ConVars.Set( "glass", "1" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( plain, Vec3.Zero, Up ) ) );
		Assert.Equal( 3, plain.Skin );
		var glassy = Prop( env, "prop_physics", "models/smallbridge/panels/y.mdl" );
		glassy.SkinCountValue = 10;
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( glassy, Vec3.Zero, Up ) ) );
		Assert.Equal( 7, glassy.Skin ); // 2 * 3 + 1
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( Prop( env, "prop_physics" ), Vec3.Zero, Up ) ) );
		Assert.False( env.Tool.LeftClick( new TraceResult() ) );
	}

	// ---- part spawner ----

	[Fact]
	public void PartSpawnerSpawnsASkinnedProp()
	{
		var env = Mk( "sbep_part_spawner" );
		env.ConVars.Set( "skin", "2" ); env.ConVars.Set( "glass", "1" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, new Vec3( 1, 1, 1 ), Up ) ) );
		var e = env.Game.Spawned.Single();
		Assert.Equal( "models/smallbridge/hulls_sw/sbhulle1.mdl", e.Model );
		Assert.Equal( new Vec3( 1, 1, 4 ), e.Pos );
		Assert.Equal( 2, e.Skin ); // SkinCount is not above 5
		Assert.Equal( ("SBEP Part", 1), env.Undos.Single() );
	}

	[Fact]
	public void PartSpawnerHabitableModuleAndWeld()
	{
		var env = Mk( "sbep_part_spawner" );
		env.ConVars.Set( "hab_mod", "1" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		Assert.Equal( "livable_module", env.Made.Single().ClassName );
		env.ConVars.Set( "hab_mod", "0" ); env.ConVars.Set( "weld", "1" );
		var target = Prop( env, "prop_physics" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( target, Vec3.Zero, Up ) ) );
		Assert.Contains( "weld", string.Join( ",", env.Log ).ToLowerInvariant() );
		Assert.False( env.Tool.RightClick( new TraceResult() ) );
	}

	[Fact]
	public void PartSpawnerFailsWhenTheSpawnIsRefused()
	{
		var env = Mk( "sbep_part_spawner" );
		env.Game.RefuseSpawn = true;
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		Assert.Empty( env.Undos );
	}

	// ---- part assembler ----

	/// <summary>The messages the server sends to the client (net.Send) and the shim world, as the host would route them.</summary>
	static (GmodWorld Gw, List<(string Name, int Stage)> Sent) Net( FakeToolEnv env )
	{
		var gw = GmodWorld.For( env.World ).Enter();
		var sent = new List<(string, int)>();
		gw.OnNet += ( name, ply, args ) => sent.Add( (name, args.Count > 0 && args[0] is int i ? i : 0) );
		return (gw, sent);
	}

	[Fact]
	public void PartAssemblerTracksTheStageAndReportsClicks()
	{
		var env = Mk( "sbep_part_assembler" );
		var t = (SbepPartAssemblerTool)env.Tool;
		var (gw, sent) = Net( env );
		Assert.False( t.LeftClick( new TraceResult() ) );
		Assert.False( t.RightClick( new TraceResult() ) );
		gw.ReceiveNet( "SBEP_ClSelected", null );
		Assert.Equal( 1, t.Stage );
		t.Reload( new TraceResult() );
		Assert.Equal( 0, t.Stage );
		gw.ReceiveNet( "SBEP_ClSelected", null ); gw.ReceiveNet( "SBEP_ClSelectionRemoved", null );
		Assert.Equal( 0, t.Stage );
		gw.ReceiveNet( "SBEP_ClSelected", null ); t.Holster();
		Assert.Equal( 0, t.Stage );
		Assert.Equal( new[] { "SBEP_PA_LeftClick", "SBEP_PA_RightClick", "SBEP_PA_Reload", "SBEP_PA_Holster" }, sent.Select( s => s.Name ) );
		Assert.Equal( 1, sent[2].Stage );
	}

	static void SendMerge( GmodWorld gw, FakeToolEnv env, IGameEntity a, Vec3 ap, Ang aa, IGameEntity b, Vec3 bp, Ang ba )
		=> gw.ReceiveNet( "SBEP_ClMerge", null, gw.Wrap( a ), ap, aa, gw.Wrap( b ), bp, ba );

	[Fact]
	public void PartAssemblerMergeMovesPartBOntoPartA()
	{
		var env = Mk( "sbep_part_assembler" );
		env.ConVars.Set( "weld", "1" ); env.ConVars.Set( "nocollide", "1" );
		var t = (SbepPartAssemblerTool)env.Tool;
		var (gw, _) = Net( env );
		t.LeftClick( new TraceResult() ); // the first use of the tool sets the net receivers up
		var a = Prop( env, "prop_physics" ); a.Pos = Vec3.Zero;
		var b = Prop( env, "prop_physics" ); b.Pos = new Vec3( 100, 0, 0 );
		gw.ReceiveNet( "SBEP_ClSelected", null );
		SendMerge( gw, env, a, new Vec3( 10, 0, 0 ), new Ang( 0, 0, 0 ), b, new Vec3( 10, 0, 0 ), new Ang( 0, 0, 0 ) );
		Assert.Equal( 0, t.Stage );
		Assert.Equal( 20, b.Pos.X, 3 );
		Assert.Equal( 0, b.Pos.Y, 3 );
		Assert.Equal( 180, System.Math.Abs( b.Yaw ), 3 );
		Assert.False( ((FakePhysics)a.Phys!).MotionEnabled );
		Assert.False( ((FakePhysics)b.Phys!).MotionEnabled );
		Assert.Contains( "nocollide", env.Log );
		Assert.Contains( "weld bone=0 world=False", env.Log );
		Assert.Equal( ("SBEP Part Assembly", 3), env.Undos.Single() );
	}

	[Fact]
	public void PartAssemblerMergeWithoutOptionsOnlyMoves()
	{
		var env = Mk( "sbep_part_assembler" );
		var t = (SbepPartAssemblerTool)env.Tool;
		var (gw, _) = Net( env );
		t.LeftClick( new TraceResult() );
		var a = Prop( env, "prop_physics" ); var b = Prop( env, "prop_physics" );
		b.Pos = new Vec3( 0, 50, 0 );
		SendMerge( gw, env, a, Vec3.Zero, new Ang( 0, 90, 0 ), b, Vec3.Zero, default );
		Assert.Equal( ("SBEP Part Assembly", 1), env.Undos.Single() );
		Assert.Equal( Vec3.Zero, b.Pos );
	}

	[Fact]
	public void PartAssemblerPanelAndLanguage()
	{
		var t = (SbepTool)ToolRegistry.Create( "sbep_part_assembler" )!;
		Assert.Equal( "Part Assembly Tool", t.DisplayName );
		var p = new Panel();
		t.BuildCPanel( p );
		Assert.Equal( new[] { "No Collide Parts", "Weld Parts" }, p.Children.Select( c => c.GetText() ) );
	}

	// ---- lift designer ----

	static Entity Ply( FakeToolEnv env ) => GmodWorld.For( env.World ).Enter().Wrap( env.Player );
	static void Con( FakeToolEnv env, string cmd, params string[] args ) => GmodWorld.For( env.World ).Enter().RunConCommand( Ply( env ), cmd, args );
	static SbepLiftDesignerTool.LiftDesTable? Des( FakeToolEnv env ) => Ply( env )["LiftDes"] as SbepLiftDesignerTool.LiftDesTable;

	[Fact]
	public void LiftDesignerStartsASystemWithOnePart()
	{
		var env = Mk( "sbep_lift_designer" );
		var t = (SbepLiftDesignerTool)env.Tool;
		env.ConVars.Set( "doors", "2" ); env.ConVars.Set( "enableuse", "1" ); env.ConVars.Set( "skin", "1" );
		Assert.True( t.LeftClick( FakeToolEnv.Hit( null, new Vec3( 0, 0, 10 ), Up ) ) );
		var e = env.Made.Single();
		Assert.Equal( "sbep_elev_system", e.ClassName );
		Assert.Equal( new Vec3( 0, 0, 14.65 ), e.Pos );
		Assert.Equal( -90, e.Yaw );
		var sys = SbepLiftDesignerTool.LiftSystemOf( Ply( env ) )!;
		Assert.True( (bool)sys.SystemTable["UseHatches"]! );
		Assert.False( (bool)sys.SystemTable["UseDoors"]! );
		Assert.True( sys.Usable );
		Assert.Equal( 1, sys.Skin );
		Assert.Equal( "S", sys.GetSystemSize() );
		Assert.Single( sys.PartTable );
		Assert.Equal( "M", sys.PartTable[0].GetPartType() );
		Assert.Equal( 1, sys.GetNWInt( "ActivePart" ) );
		Assert.Contains( "convar sbep_lift_designer_editing=1", env.Log );
	}

	[Fact]
	public void LiftDesignerIgnoresLeftClickWhileEditing()
	{
		var env = Mk( "sbep_lift_designer" );
		env.ConVars.Set( "editing", "1" );
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		Assert.Empty( env.Made );
		Assert.False( env.Tool.RightClick( new TraceResult() ) );
		Assert.False( env.Tool.Reload( new TraceResult() ) );
	}

	static (FakeToolEnv Env, SbepElevSystem Sys, List<string> Sent) Started( string size = "1" )
	{
		var env = Mk( "sbep_lift_designer" );
		env.ConVars.Set( "size", size );
		var t = (SbepLiftDesignerTool)env.Tool;
		t.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) );
		var gw = GmodWorld.For( env.World ).Enter();
		var sent = new List<string>();
		gw.OnNet += ( name, to, args ) => sent.Add( name );
		return (env, SbepLiftDesignerTool.LiftSystemOf( Ply( env ) )!, sent);
	}

	[Fact]
	public void LiftDesignerBuildsAndFinishesASystem()
	{
		var (env, sys, sent) = Started();
		env.ConVars.Set( "type", "S" );
		Con( env, "SBEP_LiftConstructPart_ser", "2" );
		Assert.Equal( 2, sys.GetNWInt( "ActivePart" ) );
		Assert.Equal( 2, sys.GetPartCount() );
		Assert.Equal( "M", sys.PartTable[0].GetPartType() );
		Assert.Equal( "S", sys.PartTable[1].GetPartType() );
		Assert.Contains( "SBEPDisableButtons_cl", sent );
		Con( env, "SBEP_LiftConstructPart_ser", "3" );
		Assert.Equal( 3, sys.GetPartCount() );
		Con( env, "SBEP_LiftFinishSystem_ser" );
		Assert.Contains( "SBEP_CloseLiftDesignMenu_cl", sent );
		Assert.Contains( "convar sbep_lift_designer_editing=0", env.Log );
		Assert.Equal( 2, sys.GetPartCount() ); // the cap part is dropped
	}

	[Fact]
	public void LiftDesignerFinishWithOnePartRemovesTheSystem()
	{
		var (env, sys, _) = Started();
		Con( env, "SBEP_LiftFinishSystem_ser" );
		Assert.False( sys.IsValid() );
		Assert.Contains( "convar sbep_lift_designer_editing=0", env.Log );
	}

	[Fact]
	public void LiftDesignerCancelRemovesTheSystem()
	{
		var (env, sys, _) = Started();
		Con( env, "SBEP_LiftCancelMenu_ser" );
		Assert.False( sys.IsValid() );
		Assert.Contains( "convar sbep_lift_designer_editing=0", env.Log );
	}

	[Fact]
	public void LiftDesignerChangesTypeInvertsAndRotates()
	{
		var (env, sys, _) = Started();
		Con( env, "SBEP_LiftConstructPart_ser", "2" );
		Con( env, "SBEP_LiftSys_SetLiftPartType_ser", "ME" );
		Assert.Equal( "ME", sys.PartTable[1].GetPartType() );
		Assert.Contains( "convar sbep_lift_designer_type=ME", env.Log );
		var inv = sys.PartTable[1].PartData.GetValueOrDefault( "Inv" );
		Con( env, "SBEP_LiftSys_InvertLiftPart_ser" );
		Assert.NotEqual( inv, sys.PartTable[1].PartData.GetValueOrDefault( "Inv" ) );
		var yaw = sys.PartTable[1].PartData["Yaw"];
		Con( env, "SBEP_LiftSys_SetLiftPartYaw_ser", "90" );
		Assert.Equal( ((double)yaw! + 90) % 360, (double)sys.PartTable[1].PartData["Yaw"]!, 3 );
	}

	[Fact]
	public void LiftDesignerDeletesPartsAndKeepsEndsNextToShaftCaps()
	{
		var (env, sys, _) = Started();
		env.ConVars.Set( "type", "S" );
		Con( env, "SBEP_LiftConstructPart_ser", "2" );
		Con( env, "SBEP_LiftGetCamHeight_ser", "1" );
		Con( env, "SBEP_LiftDeletePart_ser" ); // part 2 is an S cap: part 1 stays
		Assert.Equal( 2, sys.GetPartCount() );
		env.ConVars.Set( "type", "MX" );
		Con( env, "SBEP_LiftConstructPart_ser", "2" );
		Con( env, "SBEP_LiftDeletePart_ser" );
		Assert.Equal( 2, sys.GetPartCount() );
		Assert.Equal( 2, sys.GetNWInt( "ActivePart" ) );
		Con( env, "SBEP_LiftGetCamHeight_ser", "2" );
		Con( env, "SBEP_LiftDeletePart_ser" );
		Assert.Equal( 1, sys.GetPartCount() );
		Assert.Equal( 1, sys.GetNWInt( "ActivePart" ) );
	}

	[Fact]
	public void LiftDesignerCamHeightSelectsAPartAndRejectsBadOnes()
	{
		var (env, sys, sent) = Started();
		Con( env, "SBEP_LiftConstructPart_ser", "2" );
		sent.Clear();
		Con( env, "SBEP_LiftGetCamHeight_ser", "1" );
		Assert.Equal( 1, sys.GetNWInt( "ActivePart" ) );
		Assert.Equal( new[] { "SBEP_SetPHOffsetLiftDesignMenu_cl", "SBEP_ReCalcViewAngles_LiftDesignMenu_cl", "SBEPDisableButtons_cl" }, sent );
		Assert.False( Lua.Truthy( sys["CanDown"] ) );
		// a part that does not exist is an error of the Lua (PartTable[n] is nil)
		Assert.Throws<System.InvalidOperationException>( () => Con( env, "SBEP_LiftGetCamHeight_ser", "9" ) );
	}

	// ---- lift designer, client ----

	[Fact]
	public void LiftDesignerMenuOpensForTheOwnerAndFollowsTheServer()
	{
		var env = Mk( "sbep_lift_designer" );
		var t = (SbepLiftDesignerTool)env.Tool;
		var gw = GmodWorld.For( env.World ).Enter();
		t.Ensure();
		gw.LocalPlayerProvider = () => gw.Wrap( env.Player );
		gw.OnNet += ( name, to, args ) => gw.ReceiveNetClient( name, args.ToArray() );
		gw.ConVars["sbep_lift_designer_size"] = new ConVar( "1" );
		env.World.SetTime( 0 );
		Assert.True( t.LeftClick( FakeToolEnv.Hit( null, Vec3.Zero, Up ) ) );
		env.World.SetTime( 1 );
		env.World.Timers.Run( ( n, ex ) => throw ex );
		var d = Des( env )!;
		Assert.NotNull( d.SBEPLDDM );
		Assert.True( Lua.Truthy( d.SBEPLDDM!.Frame["visible"] ) );
		Assert.Equal( 45, d.MVYaw );
		Assert.Equal( 20, d.MVPitch );
		Assert.Equal( 2.35, d.MVRange );
		Assert.Equal( 8, d.SBEPLDDM.PButtons.Part.Count );
		Assert.Equal( 9, d.SBEPLDDM.CButtons.Count );
		// SBEP_LiftGetCamHeight_ser answered: one part
		Assert.Equal( 1, d.PC );
		Assert.True( d.SBEPLDDM.BButtons["Delete"].Disabled );
		Assert.False( d.SBEPLDDM.BButtons["Construct"].Disabled );
		Assert.True( d.SBEPLDDM.SButtons["finish"].Disabled );
		// the construct button builds the next part and the menu follows
		d.SBEPLDDM.BButtons["Construct"].DoClick!( d.SBEPLDDM.BButtons["Construct"] );
		Assert.Equal( 2, SbepLiftDesignerTool.LiftSystemOf( Ply( env ) )!.GetPartCount() );
		Assert.Equal( 2, d.PC );
		// camera buttons hold: Think repeats DoClick while pressed
		var up = d.SBEPLDDM.CButtons["up"];
		up.CallOnMousePressed( 107 );
		t.Think();
		Assert.Equal( 20.1, d.MVPitch!.Value, 6 );
		up.CallOnMouseReleased( 107 );
		t.Think();
		Assert.Equal( 20.1, d.MVPitch!.Value, 6 );
		// CalcView approaches the wanted angles
		var view = (Wire.Cap.Weapons.CalcViewTable)hook.Call( "CalcView", Ply( env ), Vec3.Zero, new Ang( 0, 0, 0 ), 90d )!;
		Assert.NotNull( view );
		// close
		d.SBEPLDDM.SButtons["finish"].DoClick!( d.SBEPLDDM.SButtons["finish"] );
		Assert.Contains( "convar sbep_lift_designer_editing=0", env.Log );
	}

	[Fact]
	public void LiftDesignerNetMessageOfTheMenuNeverOpensIt()
	{
		// net.Receive passes the length of the message to LD.SBEP_OpenLiftDesignMenu, which is not an entity: it only resets CL.LiftDes
		var env = Mk( "sbep_lift_designer" );
		var t = (SbepLiftDesignerTool)env.Tool;
		var gw = GmodWorld.For( env.World ).Enter();
		t.Ensure();
		gw.LocalPlayerProvider = () => gw.Wrap( env.Player );
		gw.ReceiveNetClient( "SBEP_OpenLiftDesignMenu_cl" );
		Assert.Null( Des( env )!.SBEPLDDM );
	}
}
