using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class SbepDoorTests
{
	static void Run( WireWorld w, double sec ) { var t = w.CurTime + sec; while ( w.CurTime < t ) w.Tick(); }

	static (WireWorld W, FakeWorld F, SbepDoorController C, FakeEntity Me) Mk( string model )
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var c = new SbepDoorController( w );
		Assert.Equal( "sbep_base_door_controller", c.ClassName );
		var me = (FakeEntity)f.EntityOf( c )!;
		me.Model = model;
		return (w, f, c, me);
	}

	[Fact]
	public void DoorTypesAndControllersAreLoaded()
	{
		Assert.Equal( 22, SbepDoorData.Types.Count );
		Assert.Equal( 3, SbepDoorData.Types["Door_AnimS1"][0].UD );
		Assert.Equal( 2, SbepDoorData.Controllers["models/smallbridge/panels/sbpaneldoordw2.mdl"].Length );
	}

	[Fact]
	public void ControllerBuildsOneOpenLockPairPerDoor()
	{
		var (_, _, c, _) = Mk( "models/smallbridge/panels/sbpaneldoordw2.mdl" );
		Assert.True( c.AddDoors() );
		c.SetUsable( true );
		c.MakeWire( true );
		Assert.Equal( new[] { "Open_1", "Lock_1", "Open_2", "Lock_2", "Disable Use" }, c.Inputs!.Keys.ToArray() );
		Assert.Equal( new[] { "Open_1", "Locked_1", "Open_2", "Locked_2" }, c.Outputs!.Keys.ToArray() );
		Assert.All( c.DT, d => Assert.Equal( c, d.Cont ) );
	}

	[Fact]
	public void UnknownModelAddsNoDoors()
	{
		var (_, _, c, _) = Mk( "models/nothing.mdl" );
		Assert.False( c.AddDoors() );
	}

	[Fact]
	public void OpeningRunsTheSequenceAndReportsHalfThenOne()
	{
		var (w, _, c, _) = Mk( "models/smallbridge/panels/sbpaneldoor.mdl" );
		c.AddDoors();
		c.MakeWire( true );
		var d = c.DT[0];
		w.Tick();
		Assert.Equal( "close", d.Sequence );
		c.TriggerInput( "Open_1", 1.0, null );
		Run( w, 0.2 );
		Assert.Equal( "open", d.Sequence );
		Assert.Equal( 0.5, c.Outputs!["Open_1"].Value );
		Run( w, 1.9 );
		Assert.True( d.NotSolid );
		Assert.False( d.OpenStatus );
		Run( w, 1.2 );
		Assert.True( d.OpenStatus );
		Assert.Equal( 1.0, c.Outputs["Open_1"].Value );
		c.TriggerInput( "Open_1", 0.0, null );
		Run( w, 4.5 );
		Assert.Equal( "close", d.Sequence );
		Assert.False( d.OpenStatus );
		Assert.False( d.NotSolid );
		Assert.Equal( 0.0, c.Outputs["Open_1"].Value );
	}

	[Fact]
	public void OpeningPlaysTheTimedSounds()
	{
		var (w, _, c, _) = Mk( "models/smallbridge/panels/sbpaneldoor.mdl" );
		c.AddDoors();
		var d = c.DT[0];
		d.Sounds.Clear();
		d.Open();
		Run( w, 3.1 );
		Assert.Equal( "Doors.Move14", d.Sounds[0] );
		Assert.Contains( "Doors.FullOpen8", d.Sounds );
		Assert.Contains( "Doors.FullOpen9", d.Sounds );
	}

	[Fact]
	public void LockingStopsTheDoorAndReportsIt()
	{
		var (_, _, c, _) = Mk( "models/smallbridge/panels/sbpaneldoor.mdl" );
		c.AddDoors();
		c.MakeWire( true );
		c.TriggerInput( "Open_1", 1.0, null );
		Assert.True( c.DT[0].OpenTrigger );
		c.TriggerInput( "Lock_1", 1.0, null );
		Assert.False( c.DT[0].OpenTrigger );
		Assert.Equal( 1.0, c.Outputs!["Locked_1"].Value );
		c.TriggerInput( "Open_1", 1.0, null );
		Assert.False( c.DT[0].OpenTrigger );
		c.TriggerInput( "Lock_1", 0.0, null );
		Assert.False( c.DT[0].Locked );
	}

	[Fact]
	public void UseTogglesUnlockedDoorsOnlyWhenUsable()
	{
		var (_, _, c, _) = Mk( "models/smallbridge/panels/sbpaneldoordw2.mdl" );
		c.AddDoors();
		c.Use();
		Assert.False( c.DT[0].OpenTrigger );
		c.SetUsable( true );
		c.DT[1].Locked = true;
		c.DT[0].Use();
		Assert.True( c.DT[0].OpenTrigger );
		Assert.False( c.DT[1].OpenTrigger );
		c.MakeWire( true );
		c.TriggerInput( "Disable Use", 1.0, null );
		c.Use();
		Assert.True( c.DT[0].OpenTrigger );
	}

	[Fact]
	public void AttachFollowsTheOwnerAndSkin()
	{
		var (w, f, c, me) = Mk( "models/smallbridge/panels/sbpaneldoordw2.mdl" );
		me.Pos = new Vec3( 10, 0, 0 );
		me.Skin = 4;
		c.AddDoors();
		var door = (FakeEntity)f.EntityOf( c.DT[0] )!;
		Assert.Equal( new Vec3( 10, 111.6, 0 ), door.Pos );
		Assert.Equal( 4, door.Skin );
		Assert.Equal( 2, f.Made.Count( x => x.Kind == "Weld" ) );
		me.Skin = 3;
		w.Tick();
		w.Tick();
		Assert.Equal( 3, c.DT[0].Skin );
	}

	[Fact]
	public void ControllerSkinHalvesWhenTheModelHasManySkins()
	{
		var (w, _, c, me) = Mk( "models/smallbridge/panels/sbpaneldoor.mdl" );
		me.Skin = 4;
		me.SkinCountValue = 8;
		c.Think();
		Assert.Equal( 2, c.Skin );
		me.SkinCountValue = 2;
		c.Think();
		Assert.Equal( 4, c.Skin );
	}

	[Fact]
	public void RemovingADoorShrinksTheController()
	{
		var (_, _, c, _) = Mk( "models/smallbridge/panels/sbpaneldoordw2.mdl" );
		c.AddDoors();
		c.MakeWire( true );
		c.DT[0].Remove();
		Assert.Single( c.DT );
		Assert.Equal( 2, c.Outputs!.Count );
	}

	[Fact]
	public void DoorClassesWrapAndRefuseUnknownTypes()
	{
		var w = new WireWorld { Game = new FakeWorld() };
		var d = new SbepDoor( w );
		Assert.Equal( "sbep_base_door", d.ClassName );
		Assert.False( d.SetDoorType( null ) );
		Assert.False( d.SetDoorType( "Nope" ) );
		Assert.True( d.SetDoorType( "Door_AnimS1" ) );
		Assert.False( d.SetDoorType( "Door_AnimS1", 1 ) );
		d.SetDoorClass( 5 );
		Assert.Equal( 2, d.GetDoorClass() );
		d.SetDoorClass( 4 );
		Assert.Equal( 1, d.GetDoorClass() );
		Assert.Equal( "Door_AnimS1", d.GetDoorType() );
	}
}
