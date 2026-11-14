using System.Linq;
using Wire.Cap.Iris;
using Wire.Cap.Stargate;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>entities/stargate_iris/init.lua and its modules, translated, on the GMod shim.</summary>
public class IrisTests
{
	static (WireWorld W, GmodWorld G, FakeWorld Game) Rig()
	{
		var W = new WireWorld(); var Game = new FakeWorld();
		W.Game = Game; W.TickInterval = 0.05;
		Wire.Cap.Stargate.GateHost.For( W );
		return (W, GmodWorld.For( W ), Game);
	}

	[Fact]
	public void TheModuleOfTheModelMakesTheIris()
	{
		var (W, G, _) = Rig();
		G.Enter();
		var e = ents.Create( "stargate_iris" ); e.SetModel( "models/zup/stargate/iris.mdl" ); e.Spawn();
		var iris = Assert.IsType<StargateIris>( e );
		Assert.IsType<IrisModuleIris>( iris.Action );
		Assert.Equal( "stargate/iris_close.mp3", iris.Sounds.Close );
		Assert.NotNull( iris.Iris ); // the prop_dynamic_override that carries the animation
		Assert.Equal( "models/zup/stargate/iris.mdl", iris.Iris!.GetModel() );
	}

	[Fact]
	public void AnUnknownModelRemovesTheIris()
	{
		var (W, G, _) = Rig();
		G.Enter();
		var e = ents.Create( "stargate_iris" ); e.SetModel( "models/props_c17/oildrum001.mdl" ); e.Spawn();
		Assert.False( e.IsValid() );
	}

	[Fact]
	public void ToggleClosesThenOpensAndKeepsBusy()
	{
		var (W, G, _) = Rig();
		G.Enter();
		var iris = (StargateIris)ents.Create( "stargate_iris" ); iris.SetModel( "models/zup/stargate/iris.mdl" ); iris.Spawn();
		Assert.False( iris.IsActivated );
		iris.Toggle();
		Assert.True( iris.IsActivated );
		Assert.True( iris.IsBusy() ); // SetBusy(3.8)
		iris.Toggle(); // busy: nothing happens
		Assert.True( iris.IsActivated );
		for ( int i = 0; i < 90; i++ ) W.Tick(); // 4.5 s
		Assert.False( iris.IsBusy() );
		iris.Toggle();
		Assert.False( iris.IsActivated );
	}

	[Fact]
	public void WireInputsToggle()
	{
		var (W, G, _) = Rig();
		G.Enter();
		var iris = (StargateIris)ents.Create( "stargate_iris" ); iris.SetModel( "models/zup/stargate/sga_shield.mdl" ); iris.Spawn();
		Assert.IsType<IrisModuleShield>( iris.Action );
		iris.TriggerInput( "Activate", 1.0 );
		Assert.True( iris.IsActivated );
		for ( int i = 0; i < 40; i++ ) W.Tick();
		iris.TriggerInput( "Activate", 0.0 );
		Assert.False( iris.IsActivated );
	}

	static (CapEntityDevice D, FakeEntity E, WireWorld W, FakeWorld Game) Device( string cls, string model )
	{
		var (W, G, Game) = Rig();
		var d = (CapEntityDevice)EntityRegistry.Create( W, cls )!;
		var e = (FakeEntity)Game.EntityOf( d )!; e.Model = model; e.Phys = new FakePhysics();
		Game.All.Add( e );
		for ( int i = 0; i < 2; i++ ) W.Tick();
		return (d, e, W, Game);
	}

	[Fact]
	public void TheIrisDeviceIsTheScriptedIrisAndTheWireGoesThroughIt()
	{
		var (d, e, W, _) = Device( "stargate_iris", "models/zup/stargate/iris.mdl" );
		var iris = Assert.IsType<StargateIris>( GateHost.For( W ).EntityOf( d ) );
		Assert.False( d.ActiveFlag );
		d.TriggerInput( "Activate", 1.0, null );
		Assert.True( iris.IsActivated );
		Assert.True( d.ActiveFlag );
		Assert.Equal( 1.0, d.Outputs!["Activated"].Value ); // self:SetWire("Activated", true)
		Assert.True( iris.IsBusy() );
		d.TriggerInput( "Toggle", 1.0, null ); // busy: the Lua ignores it
		Assert.True( d.ActiveFlag );
		for ( int i = 0; i < 90; i++ ) W.Tick();
		d.TriggerInput( "Toggle", 1.0, null );
		Assert.False( d.ActiveFlag );
		Assert.Equal( 0.0, d.Outputs!["Activated"].Value );
	}

	[Fact]
	public void ThePropOfTheIrisReachesTheClientsWithTheDevice()
	{
		var (d, _, W, _) = Device( "stargate_iris", "models/zup/stargate/iris.mdl" );
		var parts = GateHost.For( W ).PartsOf( d ).ToList();
		Assert.Contains( parts, p => p.GetClass() == "prop_dynamic_override" && p.GetModel() == "models/zup/stargate/iris.mdl" );
	}

	[Fact]
	public void TheIrisOfTheSgaShieldModelIsTheShieldModule()
	{
		var (d, _, W, _) = Device( "stargate_iris", "models/zup/stargate/sga_shield.mdl" );
		var iris = Assert.IsType<StargateIris>( GateHost.For( W ).EntityOf( d ) );
		Assert.IsType<IrisModuleShield>( iris.Action );
	}

	[Fact]
	public void GoauldIrisIsItsOwnEntityBusyForTheShieldTime()
	{
		var (d, _, W, Game) = Device( "goauld_iris", "models/madman07/shields/goauld_iris.mdl" );
		var iris = Assert.IsType<GoauldIris>( GateHost.For( W ).EntityOf( d ) );
		var fx = new System.Collections.Generic.List<string>();
		GmodWorld.For( W ).OnEffect += ( n, _ ) => fx.Add( n );
		d.TriggerInput( "Activate", 1.0, null );
		Assert.True( d.ActiveFlag );
		Assert.True( iris.IsBusy() );
		for ( int i = 0; i < 20; i++ ) W.Tick(); // 1 s: past SetBusy(0.7)
		Assert.False( iris.IsBusy() );
		Assert.Contains( "iris_buble", fx ); // DrawBuble, 0.1 s after the close
		d.TriggerInput( "Activate", 0.0, null );
		Assert.False( d.ActiveFlag );
	}

	[Fact]
	public void GoauldIrisRemoveOnlyStopsTheSoundsAsTheLuaDoes()
	{
		var (d, _, W, _) = Device( "goauld_iris", "models/madman07/shields/goauld_iris.mdl" );
		var iris = (GoauldIris)GateHost.For( W ).EntityOf( d )!;
		iris.Remove(); // function ENT:Remove() replaces Entity:Remove
		Assert.True( iris.IsValid() );
		iris.NativeRemove(); // the engine removing the entity
		Assert.False( iris.IsValid() );
	}
}
