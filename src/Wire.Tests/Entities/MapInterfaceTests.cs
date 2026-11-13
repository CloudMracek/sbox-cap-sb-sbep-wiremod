using System.Linq;
using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class MapInterfaceTests
{
	static (WireWorld W, FakeWorld F, WireMapInterface I, FakeEntity Box, FakeEntity Sink) Mk()
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var box = new FakeEntity( 10, "prop_physics" ) { Phys = new FakePhysics(), Name = "box", CreationId = 5 };
		var sink = new FakeEntity( 11, "logic_relay" ) { Name = "sink" };
		f.Entities[10] = box; f.Entities[11] = sink;
		f.All.Add( box ); f.All.Add( sink );
		var i = new WireMapInterface( w );
		Assert.Equal( "info_wiremapinterface", i.ClassName );
		i.KeyValue( "Input1_Name", "In" );
		i.KeyValue( "Input1_Type", "0" );
		i.KeyValue( "Output1_Name", "Res" );
		i.KeyValue( "OnWireInput1", "sink,Trigger,,0,-1" );
		i.AcceptInput( "Activate", null, null, "" );
		return (w, f, i, box, sink);
	}

	[Fact]
	public void PortsAreCreatedOnWiredEntity()
	{
		var (w, f, i, box, _) = Mk();
		i.AcceptInput( "AddEntities", null, null, "box" );
		Dev.Tick( w, 40 );
		Assert.Equal( 1, i.GetWiredEntityCount() );
		var sub = WireMapInterface.SubEntities( w )[10];
		Assert.True( sub.Inputs!.ContainsKey( "In" ) );
		Assert.True( sub.Outputs!.ContainsKey( "Res" ) );
	}

	[Fact]
	public void WireInputFiresHammerOutputAndHammerInputDrivesWireOutput()
	{
		var (w, f, i, box, sink) = Mk();
		Dev.Tick( w, 40 ); // ports are built on the interface's think
		i.AddSingleEntity( box );
		var sub = WireMapInterface.SubEntities( w )[10];
		var src = Dev.Drive( sub, "In" );
		Dev.Set( src, 5.0 );
		Dev.Tick( w, 30 ); // the debounced 5 is applied on a later think
		Assert.Contains( sink.Fired, x => x.Item1 == "Trigger" && x.Item2 == "5" );
		i.AcceptInput( "TriggerWireOutput1", null, null, "7" );
		Assert.Equal( 7.0, Dev.N( sub, "Res" ) );
	}

	[Fact]
	public void ReservedNamesAndLimits()
	{
		var (w, f, i, box, _) = Mk();
		i.KeyValue( "Input2_Name", "wirelink" );
		Assert.Contains( i.Warnings, s => s.Contains( "reserved" ) );
		Assert.False( i.CheckPortIdLimit( 300, false ) );
		Assert.Equal( "1.5", WireMapInterface.FormatG20( 1.5 ) );
		Assert.False( i.IsWireableEntity( new FakeEntity( 12, "lua_run" ) { Phys = new FakePhysics() } ) );
	}

	[Fact]
	public void SaveStateIsSingleton()
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var a = new WireMapInterfaceSaveState( w );
		Assert.Equal( "info_wiremapinterface_savestate", a.ClassName );
		var b = new WireMapInterfaceSaveState( w );
		Assert.False( a.IsValid );
		Assert.Same( b, WireMapInterfaceSaveState.Of( w ) );
	}
}
