using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space.Sbep;
using Xunit;

namespace Wire.Tests.Space;

/// <summary>sbep_elev_system and sbep_elev_housing on the shim.</summary>
[Collection( "space" )]
public class SbepElevShimTests
{
	static SbepElevSystem Mk( out Wire.WireWorld w, string types = "MSM" )
	{
		w = Sp.W();
		var s = Sp.Make<SbepElevSystem>( w, "sbep_elev_system" );
		s.SetModel( "models/smallbridge/elevators_small/sbselevp3.mdl" );
		for ( var n = 1; n <= types.Length; n++ )
		{
			var p = s.CreatePart();
			s.AddPartToTable( p, n );
			p.SetPartType( types[n - 1].ToString() );
			s.RefreshParts( n );
		}
		return s;
	}

	[Fact]
	public void PartsKeepTheirTypeAndHeightOffsets()
	{
		var s = Mk( out _ );
		Assert.Equal( 3, s.GetPartCount() );
		Assert.Equal( "M", s.PartTable[0].GetPartType() );
		Assert.Equal( "S", s.PartTable[1].GetPartType() );
		Assert.True( (double)s.PartTable[2].PartData["HO"]! > (double)s.PartTable[1].PartData["HO"]! );
		Assert.Equal( 3, s.GetNWInt( "SBEP_LiftPartCount" ) );
	}

	[Fact]
	public void SystemSizeIsSmallOrLarge()
	{
		var s = Mk( out _, "M" );
		Assert.Equal( "S", s.GetSystemSize() );
		s.SetSystemSize( 2 );
		Assert.Equal( "L", s.GetSystemSize() );
		s.SetSystemSize( "S" );
		Assert.Equal( "S", s.GetSystemSize() );
	}

	[Fact]
	public void FinishSystemMakesTheFloorsAndTheCarMoves()
	{
		var s = Mk( out var w, "MSM" );
		s.FinishSystem();
		Assert.True( s.LiftActive );
		Assert.Equal( 2, s.GetPartCount() ); // the top ghost part is dropped
		Assert.True( s.GetFloorCount() >= 1 );
		s.CallFloorTable!.Clear(); // the queue serves the first call: floor 1 is where the car stands
		s.AddCallFloorNum( s.GetFloorCount() );
		for ( var i = 0; i < 400; i++ ) s.Think();
		Assert.True( s.Increment > -60.45, $"inc={s.Increment} target={s.TargetOffset} floors={string.Join( ",", s.FloorTable )} calls={string.Join( ",", s.CallFloorTable! )} atl={s.ATL} hold={s.TimerHoldDelay}" );
	}

	[Fact]
	public void CallFloorNumIsClampedAndQueuedOnce()
	{
		var s = Mk( out _, "MSM" );
		s.FinishSystem();
		var before = s.CallFloorTable!.Count;
		s.AddCallFloorNum( 99 );
		s.AddCallFloorNum( 99 );
		Assert.True( s.CallFloorTable!.Count <= before + 1 );
		Assert.All( s.CallFloorTable, f => Assert.InRange( f, 1, s.GetFloorCount() ) );
	}

	[Fact]
	public void PartTypeChangeFollowsTheLmtTables()
	{
		var s = Mk( out _, "M" );
		var p = s.PartTable[0];
		p.SetPartType( "ME" );
		Assert.Equal( "ME", p.GetPartType() );
		Assert.Equal( "M", p.GetPartClass() );
		Assert.Equal( "E", p.GetPartForm() );
		p.Invert();
		Assert.Equal( true, p.PartData["Inv"] );
	}
}
