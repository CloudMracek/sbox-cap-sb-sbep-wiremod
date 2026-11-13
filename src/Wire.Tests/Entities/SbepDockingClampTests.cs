using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class SbepDockingClampTests
{
	const string ModelA = "models/smallbridge/ship parts/sblandramp.mdl";
	const string ModelB = "models/smallbridge/ship parts/sblanduramp.mdl";

	static (WireWorld W, FakeWorld F, SbepDockingClamp A, SbepDockingClamp B, FakeEntity EA, FakeEntity EB) Mk( double dist = 100 )
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var a = new SbepDockingClamp( w );
		var b = new SbepDockingClamp( w );
		Assert.Equal( "sbep_base_docking_clamp", a.ClassName );
		var ea = (FakeEntity)f.EntityOf( a )!;
		var eb = (FakeEntity)f.EntityOf( b )!;
		ea.Model = ModelA; eb.Model = ModelB;
		eb.Pos = new Vec3( dist, 0, 0 );
		eb.Yaw = 180;
		ea.Phys = new FakePhysics { Mass = 100 };
		eb.Phys = new FakePhysics { Mass = 100 };
		Assert.True( a.SetDockType( "SWSHA" ) );
		Assert.True( b.SetDockType( "SWSHB" ) );
		return (w, f, a, b, ea, eb);
	}

	[Fact]
	public void DataCoversAllThirteenModels()
	{
		Assert.Equal( 13, SbepDockData.Models.Count );
		var m = SbepDockData.Models["models/smallbridge/elevators_small/sbselevb.mdl"];
		Assert.Equal( "ElevSU", m.ALType );
		Assert.Equal( 2, m.Compatible.Length );
		Assert.Equal( 65.1, m.Compatible[0].AU );
		Assert.Equal( 180, m.Compatible[0].ARoll );
		Assert.Equal( 700, m.Compatible[0].MF );
		Assert.Equal( 4, m.EfPoints.Length );
	}

	[Fact]
	public void PortsAndUnknownModels()
	{
		var w = new WireWorld { Game = new FakeWorld() };
		var c = new SbepDockingClamp( w );
		Assert.Equal( new[] { "Dock", "UndockDelay" }, c.Inputs!.Keys.ToArray() );
		Assert.Equal( new[] { "Status" }, c.Outputs!.Keys.ToArray() );
		Assert.False( c.SetDockType( "X" ) );
		Assert.False( c.SetDockType( null ) );
		Assert.Equal( 1, c.DMode );
	}

	[Fact]
	public void DockInputArmsAndReleases()
	{
		var (w, _, a, _, _, _) = Mk( 5000 );
		a.TriggerInput( "Dock", 1.0, null );
		Assert.Equal( 2, a.DMode );
		w.Tick();
		Assert.Equal( 2.0, a.Outputs!["Status"].Value );
		a.TriggerInput( "Dock", 0.0, null );
		Assert.Equal( 1, a.DMode );
		a.TriggerInput( "UndockDelay", 1.0, null );
		a.TriggerInput( "Dock", 1.0, null );
		a.TriggerInput( "Dock", 0.0, null );
		Assert.Equal( 0, a.DMode );
		Assert.Equal( w.CurTime + 2, a.DTime );
	}

	[Fact]
	public void TwoMatchingClampsLockOnAndWeld()
	{
		var (w, f, a, b, ea, eb) = Mk();
		a.TriggerInput( "Dock", 1.0, null );
		b.TriggerInput( "Dock", 1.0, null );
		a.Think();
		Assert.Equal(3, a.DMode );
		Assert.Equal( 3, b.DMode );
		Assert.Same( b, a.LinkLock );
		Assert.Same( a, b.LinkLock );
		Assert.Contains( ea.Log, l => l.Contains( "Building_Teleporter.Send" ) );
		Assert.Equal( 0, b.CPitch );
		a.Think();
		Assert.Equal( 3, a.DMode );
		eb.Pos = new Vec3( 20, 0, 0 );
		a.Think();
		Assert.Equal( 4, a.DMode );
		Assert.Equal( 4, b.DMode );
		Assert.Equal( 1, f.Made.Count( x => x.Kind == "Weld" ) );
		Assert.Contains( ea.Log, l => l.Contains( "Building_Teleporter.Ready" ) );
	}

	[Fact]
	public void ADockedClampOpensItsDoorsAndUndockingFreesBoth()
	{
		var (w, _, a, b, ea, eb) = Mk();
		a.Doors = new() { new SbepDoor( w ) };
		a.TriggerInput( "Dock", 1.0, null );
		b.TriggerInput( "Dock", 1.0, null );
		a.Think();
		eb.Pos = new Vec3( 20, 0, 0 );
		a.Think();
		a.Think();
		Assert.True( a.Doors[0].OpenTrigger );
		Assert.Equal( 4.0, a.Outputs!["Status"].Value );
		a.TriggerInput( "Dock", 0.0, null );
		Assert.Equal( 1, a.DMode );
		Assert.Equal( 1, b.DMode );
		Assert.Null( a.LinkLock );
		Assert.Null( b.LinkLock );
		a.Think();
		Assert.False( a.Doors[0].OpenTrigger );
	}

	[Fact]
	public void MisalignedOrDistantClampsDoNotLink()
	{
		var (_, _, a, b, ea, eb) = Mk();
		eb.Yaw = 90;
		a.DMode = 2; b.DMode = 2;
		a.Think();
		Assert.Equal( 2, a.DMode );
		eb.Yaw = 180;
		eb.Pos = new Vec3( 900, 0, 0 );
		a.Think();
		Assert.Equal( 2, a.DMode );
		Assert.Null( a.LinkLock );
	}

	[Fact]
	public void AttemptBreaksWhenThePartnerDriftsAway()
	{
		var (_, _, a, b, ea, eb) = Mk();
		a.DMode = 2; b.DMode = 2;
		a.Think();
		Assert.Equal( 3, a.DMode );
		eb.Pos = new Vec3( 800, 0, 0 );
		a.Think();
		Assert.Equal( 2, a.DMode );
		Assert.Equal( 2, b.DMode );
		Assert.Null( a.LinkLock );
		Assert.Contains( ea.Log, l => l.Contains( "Building_Teleporter.Receive" ) );
	}

	[Fact]
	public void AttemptPullsTowardsThePartner()
	{
		var (_, _, a, b, ea, eb) = Mk( 200 );
		a.DMode = 2; b.DMode = 2;
		a.Think();
		a.Think();
		Assert.Equal( 100, ea.Phys!.Velocity.X, 3 );
		Assert.Equal( 3, a.DMode );
	}

	[Fact]
	public void UseTogglesLikeTheDockInput()
	{
		var (_, _, a, _, ea, _) = Mk( 5000 );
		a.Use();
		Assert.Equal( 2, a.DMode );
		Assert.Contains( ea.Log, l => l.Contains( "Buttons.snd1" ) );
		a.Use();
		Assert.Equal( 1, a.DMode );
		a.Usable = false;
		a.Use();
		Assert.Equal( 1, a.DMode );
	}

	[Fact]
	public void AddDockDoorUsesTheDoorControllerList()
	{
		var w = new WireWorld { Game = new FakeWorld() };
		var c = new SbepDockingClamp( w ) { Model = "models/smallbridge/panels/sbpaneldockin.mdl" };
		c.AddDockDoor();
		Assert.Single( c.Doors! );
		Assert.Equal( "Door_AnimS2", c.Doors![0].GetDoorType() );
	}
}
