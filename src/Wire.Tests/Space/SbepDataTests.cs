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

	[Fact]
	public void VehiclesListAndGroundHook()
	{
		var w = Sp.W();
		GmodWorld.For( w ).Enter();
		ShSbepVehicles.Load();
		var veh = list.Get( "Vehicles" );
		var chair = (Dictionary<string, object?>)veh["sbep_chair"]!;
		Assert.Equal( "prop_vehicle_prisoner_pod", chair["Class"] );
		Assert.Equal( "SpaceBuild Enhancement Project", chair["Category"] );
		Assert.Equal( "scripts/vehicles/prisoner_pod.txt", ((Dictionary<string, object?>)chair["KeyValues"]!)["vehiclescript"] );
		Assert.True( ((Dictionary<string, object?>)chair["Members"]!).ContainsKey( "HandleAnimation" ) );
		Assert.Equal( 36, veh.Count );
		var e = ents.Create( "prop_physics" )!;
		e.SetModel( "models/spacebuild/chair.mdl" );
		e.ObbMins = new Vec3( -10, -10, -20 );
		e.ObbMaxs = new Vec3( 10, 10, 20 );
		e.SetPos( new Vec3( 1, 2, 3 ) );
		ShSbepVehicles.NotInTheGroundPlz( null, e );
		Assert.Equal( new Vec3( 1, 2, 23 ), e.GetPos() );
	}

	[Fact]
	public void FilenameChangesFileIsVerbatimAndAnswersTheLuaPath()
	{
		var w = Sp.W();
		GmodWorld.For( w ).Enter();
		SbepSmallbridgeFilenameChanges.Load();
		Assert.NotNull( gmfile.Read( SbepSmallbridgeFilenameChanges.Path, "LUA" ) );
		var dir = new System.IO.DirectoryInfo( System.AppContext.BaseDirectory );
		while ( dir != null && !System.IO.Directory.Exists( System.IO.Path.Combine( dir.FullName, "sources" ) ) ) dir = dir.Parent;
		if ( dir == null ) return; // the Lua sources are not part of every checkout
		var src = System.IO.File.ReadAllText( System.IO.Path.Combine( dir.FullName, "sources", "spacebuild_sbep", "lua", "data", "sbep", "smallbridge_filename_changes.lua" ) );
		Assert.Equal( src.TrimEnd( '\n' ), SbepSmallbridgeFilenameChanges.Text );
	}

	[Fact]
	public void SpawnlistGenFillsTheContentTreeAndShowsTheModels()
	{
		var w = Sp.W();
		GmodWorld.For( w ).Enter();
		ClSpawnlistGen.Load();
		Assert.Equal( 20, ClSpawnlistGen.med_bridges.Count );
		Assert.Equal( 5, ClSpawnlistGen.sbep_modellist.Count );
		Assert.Equal( 8, ClSpawnlistGen.sbep_modellist["ModBridge Parts"].Count ); // two of its names are nil in the Lua, leaving holes
		var content = vgui.Create( "SpawnmenuContentPanel" );
		var node = new Panel { Class = "DTree" };
		hook.Call( "PopulateContent", content, null, node );
		var master = node.Children[0];
		Assert.Equal( 5, master.Children.Count );
		var med = master.Children.First( c => c.Text == "MedBridge Parts" );
		med.DoClick!( med );
		var view = content.CurrentPanel!;
		Assert.True( view.Visible );
		Assert.Equal( "models/spacebuild/medbridge.mdl", view.Children[0].IconModel );
	}
}
