using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class SbepElevatorTests
{
	static void Run( WireWorld w, double sec ) { var t = w.CurTime + sec; while ( w.CurTime < t ) w.Tick(); }

	static (WireWorld W, FakeWorld F, SbepElevSystem S) Mk( int parts = 4, string type = "M", bool doors = false, bool hatches = false, string size = "S" )
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var s = new SbepElevSystem( w ) { UseDoors = doors, UseHatches = hatches };
		Assert.Equal( "sbep_elev_system", s.ClassName );
		s.SetSystemSize( size );
		for ( var i = 0; i < parts; i++ )
		{
			var p = s.CreatePart();
			Assert.Equal( "sbep_elev_housing", p.ClassName );
			p.SetPartType( type );
			s.AddPartToTable( p );
			s.RefreshParts( 1 );
		}
		return (w, f, s);
	}

	[Fact]
	public void DataHasUpstreamCounts()
	{
		Assert.Equal( 27, SbepLiftData.Parts["S"].Count );
		Assert.Equal( 20, SbepLiftData.Parts["L"].Count );
		Assert.Equal( 5, SbepLiftData.Panels["S"].Length );
		Assert.True( SbepLiftData.Parts["S"]["S"].IsShaft );
		Assert.Equal( new double[] { 0, 130.2, 260.4 }, SbepLiftData.Parts["S"]["H"].MultiFloorTable );
		Assert.Equal( ("BEdh", "S"), SbepElevHousing.HousingModels["models/smallbridge/elevators_small/sbselevbedh.mdl"] );
	}

	[Fact]
	public void SizeAndPartTypeParts()
	{
		var (_, _, s) = Mk( 1 );
		Assert.Equal( "S", s.GetSystemSize() );
		s.SetSystemSize( 2 );
		Assert.Equal( "L", s.GetSystemSize() );
		s.SetSystemSize( "S" );
		var p = s.PartTable[0];
		Assert.Equal( "M", p.GetPartType() );
		Assert.Equal( "M", p.GetPartClass() );
		Assert.Equal( "", p.GetPartForm() );
		p.SetPartForm( "E" );
		Assert.Equal( "ME", p.GetPartType() );
		p.SetPartClass( "T" );
		Assert.Equal( "TE", p.GetPartType() );
		p.SetPartForm( "Q" );
		Assert.Equal( "TE", p.GetPartType() );
		Assert.True( p.PartData.Usable );
	}

	[Fact]
	public void HeightOffsetsStackAndRotationsWrap()
	{
		var (_, _, s) = Mk( 3 );
		Assert.Equal( new[] { 0.0, 130.2, 260.4 }, s.PartTable.Select( p => System.Math.Round( p.PartData.HO, 3 ) ).ToArray() );
		var p = s.PartTable[0];
		p.RotatePartYaw( 400 );
		Assert.Equal( 130, p.PartData.Yaw );
		p.RotatePartRoll( -10 );
		Assert.Equal( 350, p.PartData.Roll );
		p.Invert();
		Assert.True( p.PartData.Inv );
		Assert.Equal( 170, p.PartData.Roll );
	}

	[Fact]
	public void FinishSystemBuildsFloorsAndWire()
	{
		var (_, _, s) = Mk( 4 );
		s.FinishSystem();
		Assert.Equal( 3, s.GetPartCount() );
		Assert.Equal( "B", s.PartTable[0].GetPartClass() );
		Assert.Equal( "T", s.PartTable[2].GetPartClass() );
		Assert.Equal( 3, s.GetFloorCount() );
		Assert.Equal( new[] { -60.45, 69.75, 199.95 }, s.FloorTable.Select( f => System.Math.Round( f, 3 ) ).ToArray() );
		Assert.Equal( new[] { "FloorNum", "Floor 1", "Floor 2", "Floor 3", "Hold" }, s.Inputs!.Keys.ToArray() );
		Assert.Equal( new[] { "Floor", "Holding" }, s.Outputs!.Keys.ToArray() );
		Assert.Equal( new[] { "Call" }, s.PartTable[1].Inputs!.Keys.ToArray() );
		Assert.True( s.LiftActive );
		Assert.Equal( new[] { 1 }, s.CallFloorTable.ToArray() );
	}

	[Fact]
	public void CallsAreClampedRoundedAndQueuedOnce()
	{
		var (_, _, s) = Mk( 4 );
		s.FinishSystem();
		s.AddCallFloorNum( 7.4 );
		s.AddCallFloorNum( 3 );
		s.AddCallFloorNum( 0 );
		Assert.Equal( new[] { 1, 3 }, s.CallFloorTable.ToArray() );
		s.TriggerInput( "Floor 2", 1.0, null );
		s.TriggerInput( "FloorNum", 2.0, null );
		Assert.Equal( new[] { 1, 3, 2 }, s.CallFloorTable.ToArray() );
	}

	[Fact]
	public void HousingCallButtonQueuesItsFloor()
	{
		var (_, _, s) = Mk( 4 );
		s.FinishSystem();
		s.PartTable[1].TriggerInput( "Call", 1.0, null );
		Assert.Contains( 2, s.CallFloorTable );
		s.CallFloorTable.Clear();
		s.PartTable[2].Use();
		Assert.Equal( new[] { 3 }, s.CallFloorTable.ToArray() );
		s.CallFloorTable.Clear();
		s.PartTable[2].PartData.Usable = false;
		s.PartTable[2].Use();
		Assert.Empty( s.CallFloorTable );
	}

	[Fact]
	public void TheCarRidesToTheCalledFloorAndReportsIt()
	{
		var (w, _, s) = Mk( 4 );
		s.FinishSystem();
		s.TriggerInput( "FloorNum", 3.0, null );
		Run( w, 4.3 );
		Assert.Equal( new[] { 3 }, s.CallFloorTable.ToArray() );
		Run( w, 0.5 );
		Assert.Equal( 1, s.Direction );
		Run( w, 12 );
		Assert.Equal( 3, s.CurrentFloor );
		Assert.Equal( 3.0, s.Outputs!["Floor"].Value );
		Assert.Equal( s.FloorTable[2], s.Increment, 0 );
	}

	[Fact]
	public void ArrivalDropsTheServedCallAfterFourSeconds()
	{
		var (w, _, s) = Mk( 4 );
		s.FinishSystem();
		s.AddCallFloorNum( 2 );
		Run( w, 0.05 );
		Assert.Equal( new[] { 1, 2 }, s.CallFloorTable.ToArray() );
		Run( w, 5 );
		Assert.Equal( new[] { 2 }, s.CallFloorTable.ToArray() );
	}

	[Fact]
	public void HoldInputFreezesTheCarAndShowsTheOutput()
	{
		var (w, _, s) = Mk( 4 );
		s.FinishSystem();
		s.TriggerInput( "Hold", 1.0, null );
		Assert.True( s.IsHolding );
		Run( w, 0.1 );
		Assert.Equal( 1.0, s.Outputs!["Holding"].Value );
		var before = s.Increment;
		Run( w, 1 );
		Assert.Equal( before, s.Increment );
		Run( w, 8 );
		Assert.False( s.IsHolding );
		Assert.Equal( 0.0, s.Outputs["Holding"].Value );
	}

	[Fact]
	public void DoorsOpenAtTheFloorAndShutWhenMoving()
	{
		var (w, _, s) = Mk( 4, doors: true );
		s.FinishSystem();
		Assert.All( s.PartTable, p => Assert.NotNull( p.PartData.FloorDoorTable ) );
		Run( w, 0.1 );
		Assert.All( s.PartTable[0].PartData.FloorDoorTable!, d => Assert.True( d.OpenTrigger ) );
		s.AddCallFloorNum( 3 );
		s.CallFloorTable.RemoveAt( 0 );
		Run( w, 0.1 );
		Assert.All( s.PartTable[0].PartData.FloorDoorTable!, d => Assert.False( d.OpenTrigger ) );
	}

	[Fact]
	public void HatchesAreCreatedBetweenParts()
	{
		var (_, _, s) = Mk( 4, hatches: true );
		s.FinishSystem();
		Assert.Equal( 2, s.HatchTable.Count );
		Assert.Equal( "Door_ElevHatch_S", s.HatchTable[0].GetDoorType() );
		Assert.Equal( 69.75, s.HatchTable[0].HatchHO, 3 );
	}

	[Fact]
	public void HatchesOpenAsTheCarApproaches()
	{
		var (_, _, s) = Mk( 4, hatches: true );
		s.FinishSystem();
		var h = s.HatchTable[0];
		s.LiftActive = true;
		s.ATL = false;
		s.Direction = 1;
		s.Increment = h.HatchHO - 100;
		s.CheckHatchStatus();
		Assert.True( h.OpenTrigger );
		s.Increment = h.HatchHO + 30;
		s.CheckHatchStatus();
		Assert.False( h.OpenTrigger );
		s.Direction = -1;
		s.Increment = h.HatchHO + 40;
		s.CheckHatchStatus();
		Assert.True( h.OpenTrigger );
	}

	[Fact]
	public void PanelModelFollowsTheAccessPoints()
	{
		var (_, _, s) = Mk( 4, "BX" );
		s.FinishSystem();
		Assert.Equal( 4, s.MATSum );
		Assert.Equal( SbepLiftData.Panels["S"][0], s.Model );
		Assert.Equal( 0, s.AngleYawOffset );
	}

	[Fact]
	public void SinglePartAccessPicksTheEndModel()
	{
		var (_, _, s) = Mk( 3, "M" );
		s.FinishSystem();
		Assert.Equal( 1, s.MATSum );
		Assert.Equal( SbepLiftData.Panels["S"][4], s.Model );
		Assert.Equal( 0, s.AngleYawOffset );
	}

	[Fact]
	public void ShaftOnlyPartsGetNoFloorsOrHatchBetweenTwoShafts()
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var s = new SbepElevSystem( w ) { UseHatches = true };
		foreach ( var t in new[] { "B", "S", "S", "T", "M" } )
		{
			var p = s.CreatePart();
			p.SetPartType( t );
			s.AddPartToTable( p );
			s.RefreshParts( 1 );
		}
		s.FinishSystem();
		Assert.Equal( 4, s.GetPartCount() );
		Assert.Equal( 2, s.GetFloorCount() );
		Assert.Equal( 2, s.HatchTable.Count );
	}

	[Fact]
	public void RemovingAPartRenumbersTheStack()
	{
		var (_, _, s) = Mk( 3 );
		s.RemovePartFromTable( 2 );
		s.RefreshParts( 1 );
		Assert.Equal( 2, s.GetPartCount() );
		Assert.Equal( 2, s.PartTable[1].PartData.PN );
	}

	[Fact]
	public void TargetFollowsTheShaft()
	{
		var (_, f, s) = Mk( 4 );
		s.FinishSystem();
		var e = (FakeEntity)f.EntityOf( s.PartTable[0] )!;
		var e2 = (FakeEntity)f.EntityOf( s.PartTable[2] )!;
		e.Pos = new Vec3( 0, 0, 0 );
		e2.Pos = new Vec3( 0, 0, 100 );
		s.Increment = 10;
		Assert.True( s.ComputeTarget( out var pos, out _ ) );
		Assert.Equal( new Vec3( 0, 0, 10 ), pos );
		s.LiftActive = false;
		Assert.False( s.ComputeTarget( out _, out _ ) );
	}

	[Fact]
	public void LargeSystemsUseLargeModels()
	{
		var (_, _, s) = Mk( 2, "T", size: "L" );
		Assert.Equal( "models/smallbridge/elevators_large/sblelevt.mdl", s.PartTable[0].Model );
	}
}
