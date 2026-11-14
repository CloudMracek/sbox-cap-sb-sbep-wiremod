using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Wire.Space.Sbep;
using Xunit;

namespace Wire.Tests.Space;

/// <summary>The data files of the SBEP autorun folder, as the lists they fill.</summary>
[Collection( "space" )]
public class SbepDataTests
{
	[Fact]
	public void PartDataFillsTheAssemblyList()
	{
		var w = Sp.W();
		GmodWorld.For( w ).Enter();
		SbepPartData.Load();
		var pad = list.Get( "SBEP_PartAssemblyData" );
		Assert.Equal( 468, pad.Count ); // the model keys of sbep_part_data.lua
		var pts = (List<object?>)pad["models/smallbridge/hulls_sw/sbhullcurvel.mdl"]!;
		Assert.Equal( 2, pts.Count );
		var p0 = (Dictionary<string, object?>)pts[0]!;
		Assert.Equal( "SWSH", p0["type"] );
		Assert.Equal( new Vec3( 446.4, -334.8, 0 ), p0["pos"] );
		Assert.Equal( new Ang( 0, 0, 0 ), p0["dir"] );
		Assert.Equal( 999, pad.Values.Sum( v => ((List<object?>)v!).Count ) );
		Assert.Equal( 2, ((List<object?>)pad["models/cerus/modbridge/core/prefab/crew_331.mdl"]!).Count ); // the ModBridge block at the end of the file
	}

	[Fact]
	public void SmallbridgeListsFillTheModelList()
	{
		var w = Sp.W();
		GmodWorld.For( w ).Enter();
		SbepSmallbridgeLists.Load();
		var smb = list.Get( "SBEP_SmallBridgeModels" );
		Assert.Contains( "SmallBridge", smb.Keys );
		Assert.Contains( "ModBridge", smb.Keys );
		Assert.Contains( "MedBridge", smb.Keys );
		var sw = (List<object?>)((Dictionary<string, object?>)smb["SmallBridge"]!)["Hulls (SW)"]!;
		Assert.Equal( "models/smallbridge/hulls_sw/sbhullcurvel.mdl", sw[0] );
		Assert.Equal( 34, sw.Count );
		var all = smb.Values.Sum( t => ((Dictionary<string, object?>)t!).Values.Sum( c => ((List<object?>)c!).Count ) );
		Assert.Equal( 823, all );
	}
}
