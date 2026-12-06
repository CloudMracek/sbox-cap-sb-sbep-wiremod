using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

/// <summary>Helpers shared by the group B tool tests.</summary>
static class GBT
{
	public static readonly Vec3 Up = new( 0, 0, 1 );
	public const int InSpeed = 131072;
	public static FakeToolEnv Mk( string name ) => new( ToolRegistry.Create( name )! );
	public static FakeEntity World() => new( 0, "worldspawn" ) { World = true };
	public static TraceResult Hit( IGameEntity? e, Vec3? pos = null ) => FakeToolEnv.Hit( e, pos ?? Vec3.Zero, Up );
	public static FakeEntity Prop( int id, bool vehicle = false ) => new( id, vehicle ? "prop_vehicle_prisoner_pod" : "prop_physics" ) { Phys = new FakePhysics(), Vehicle = vehicle };

	/// <summary>Left click on the world, and give the new entity its wire node in the fake game (NodeOf).</summary>
	public static FakeEntity Spawn( FakeToolEnv env )
	{
		Assert.True( env.Tool.LeftClick( Hit( World() ) ) );
		var e = env.Made[^1];
		env.Game.AttachWireNode( env.DeviceOf( e ), e );
		return e;
	}
}

public class GroupBTests1
{
	[Fact]
	public void EmarkerLinksOneEntityAndReloadUnlinks()
	{
		var env = GBT.Mk( "emarker" );
		Assert.Equal( "emarker", env.Tool.ToolName );
		Assert.Equal( "wire_emarker", env.Tool.Mode );
		Assert.Equal( 30, env.Tool.MaxDefault );
		var ctl = GBT.Spawn( env );
		var mark = (GmodWireEmarker)((WireEntDevice)env.DeviceOf( ctl )).Scripted!;
		var target = GBT.Prop( 50 );
		Assert.False( env.Tool.RightClick( GBT.Hit( target ) ) ); // stage 0 needs our own class
		Assert.True( env.Tool.RightClick( GBT.Hit( ctl ) ) );
		Assert.Equal( 1, env.Tool.Stage );
		Assert.True( env.Tool.RightClick( GBT.Hit( target ) ) );
		Assert.Equal( 0, env.Tool.Stage ); // SingleLink: back to stage 0 even though no shift
		Assert.Same( target, mark.Mark!.Backing );
		Assert.Equal( "Linked entity: Entity [50][prop_physics] to the Entity Marker", env.Notes.Last() );
		Assert.True( env.Tool.Reload( GBT.Hit( ctl ) ) );
		Assert.Null( mark.Mark );
		Assert.Equal( "Unlinked Entity Marker", env.Notes.Last() );
	}

	[Fact]
	public void ExitPointLinksSeveralVehiclesWithShiftAndClears()
	{
		var env = GBT.Mk( "exit_point" );
		Assert.Equal( "exit_point", env.Tool.ToolName );
		Assert.Equal( 6, env.Tool.MaxDefault );
		var ctl = GBT.Spawn( env );
		var ep = (WireExitPoint)env.DeviceOf( ctl );
		var v1 = GBT.Prop( 51, true );
		var v2 = GBT.Prop( 52, true );
		env.Tool.RightClick( GBT.Hit( ctl ) );
		env.Player.Keys.Add( GBT.InSpeed );
		Assert.True( env.Tool.RightClick( GBT.Hit( v1 ) ) );
		Assert.Equal( 1, env.Tool.Stage ); // shift keeps the controller selected
		Assert.False( env.Tool.RightClick( GBT.Hit( v1 ) ) ); // already linked: ENT:LinkEnt returns nothing, default message
		Assert.Equal( "That entity is already linked to the Vehicle Exit Point", env.Notes.Last() );
		Assert.True( env.Tool.RightClick( GBT.Hit( v2 ) ) );
		Assert.Equal( 2, ep.Entities.Count );
		env.Player.Keys.Clear();
		Assert.True( env.Tool.Reload( GBT.Hit( v1 ) ) ); // stage 1 reload on another entity unlinks it
		Assert.Equal( 1, ep.Entities.Count );
		Assert.Equal( 0, env.Tool.Stage );
		Assert.True( env.Tool.Reload( GBT.Hit( ctl ) ) );
		Assert.Empty( ep.Entities );
		Assert.Equal( "All entities unlinked from the Vehicle Exit Point", env.Notes.Last() );
	}

	[Fact]
	public void ExplosiveSettingsAndReloadCopiesModel()
	{
		var env = GBT.Mk( "explosive" );
		Assert.Equal( "explosive", env.Tool.ToolName );
		env.ConVars.Set( "trigger", "5" );
		env.ConVars.Set( "damage", "250" );
		env.ConVars.Set( "radius", "400" );
		env.ConVars.Set( "removeafter", "1" );
		env.ConVars.Set( "maxhealth", "50" );
		var s = env.Tool.GetConVars();
		Assert.Equal( 5.0, s["key"] );
		Assert.Equal( true, s["removeafter"] );
		Assert.Equal( false, s["fallproof"] ); // no such convar
		Assert.Equal( true, s["explodeatzero"] ); // default "1"
		Assert.Equal( false, s["invisibleatzero"] );
		var e = GBT.Spawn( env );
		var x = (WireExplosive)env.DeviceOf( e );
		Assert.Equal( 5, x.Key );
		Assert.Equal( 250, x.Damage );
		Assert.Equal( 400, x.Radius ); // below the wire_explosive_range cap of 512
		Assert.True( x.RemoveAfter );
		Assert.True( x.ExplodeAtZero );
		Assert.Equal( 10, env.Tool.MaxDefault );
		e.Model = "models/props_junk/gascan001a.mdl";
		Assert.True( env.Tool.Reload( GBT.Hit( e ) ) );
		Assert.Contains( "convar wire_explosive_model=models/props_junk/gascan001a.mdl", env.Log );
		Assert.Contains( (3, "Explosive model set to models/props_junk/gascan001a.mdl"), env.Player.Messages );
	}

	[Fact]
	public void ExtBusSpawnsOnItsModel()
	{
		var env = GBT.Mk( "extbus" );
		Assert.Equal( "extbus", env.Tool.ToolName );
		Assert.Equal( "Create/Update extended bus", env.Tool.LeftHelp );
		var e = GBT.Spawn( env );
		Assert.Equal( "gmod_wire_extbus", env.DeviceOf( e ).ClassName );
		Assert.Contains( "make gmod_wire_extbus models/jaanus/wiretool/wiretool_gate.mdl pos=0 0 0 ang=360 0 0", env.Log );
		Assert.Equal( "Advanced", env.Tool.Category );
	}

	static void Clamps( FakeToolEnv env, string xmin, string xmax, string ymin, string ymax )
	{
		env.ConVars.Set( "XMin", xmin );
		env.ConVars.Set( "XMax", xmax );
		env.ConVars.Set( "YMin", ymin );
		env.ConVars.Set( "YMax", ymax );
	}

	[Fact]
	public void EyePodClampLogic()
	{
		var env = GBT.Mk( "eyepod" );
		Assert.Equal( "eyepod", env.Tool.ToolName );
		var s = env.Tool.GetConVars();
		Assert.Equal( 1.0, s["DefaultToZero"] ); // rate of change forces it to 1
		Assert.Equal( 1.0, s["ShowRateOfChange"] );
		Assert.Equal( 0.0, s["ClampX"] );
		Assert.Equal( 0.0, s["ClampY"] );
		env.ConVars.Set( "CumulativeOutput", "1" );
		env.ConVars.Set( "DefaultToZero", "0" );
		s = env.Tool.GetConVars();
		Assert.Equal( 0.0, s["ShowRateOfChange"] );
		Assert.Equal( 0.0, s["DefaultToZero"] );
		Clamps( env, "-10", "10", "-5", "5" );
		s = env.Tool.GetConVars();
		Assert.Equal( (1.0, 1.0), ((double)s["ClampX"], (double)s["ClampY"]) );
		Assert.Equal( -10.0, s["ClampXMin"] );
		Assert.Equal( 5.0, s["ClampYMax"] );
		Clamps( env, "-10", "10", "0", "0" ); // only x
		s = env.Tool.GetConVars();
		Assert.Equal( (1.0, 0.0), ((double)s["ClampX"], (double)s["ClampY"]) );
		Clamps( env, "0", "0", "1", "2" ); // only y
		s = env.Tool.GetConVars();
		Assert.Equal( (0.0, 1.0), ((double)s["ClampX"], (double)s["ClampY"]) );
		Clamps( env, "-10", "10", "5", "-5" ); // y min above max
		s = env.Tool.GetConVars();
		Assert.Equal( "Invalid Clamping of Wire EyePod Values!", env.Notes.Last() );
		Assert.Equal( 1.0, s["DefaultToZero"] );
		Assert.Equal( 0.0, s["ClampXMin"] );
		Assert.Equal( 0.0, s["ClampX"] );
	}

	[Fact]
	public void EyePodLinksAVehicle()
	{
		var env = GBT.Mk( "eyepod" );
		var ctl = GBT.Spawn( env );
		var pod = (WireEyePod)env.DeviceOf( ctl );
		var veh = GBT.Prop( 60, true );
		env.Tool.RightClick( GBT.Hit( ctl ) );
		Assert.False( env.Tool.RightClick( GBT.Hit( GBT.Prop( 61 ) ) ) ); // not a vehicle
		Assert.Equal( "Must link to a vehicle", env.Notes.Last() );
		Assert.Equal( 1, env.Tool.Stage );
		Assert.True( env.Tool.RightClick( GBT.Hit( veh ) ) );
		Assert.Same( veh, pod.Pod );
		Assert.Equal( 0, env.Tool.Stage );
		Assert.True( env.Tool.Reload( GBT.Hit( ctl ) ) );
		Assert.Null( pod.Pod );
	}
}
