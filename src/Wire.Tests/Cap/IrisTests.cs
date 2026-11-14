using System.Linq;
using Wire.Cap.Iris;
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
		Wire.Cap.Stargate.IrisHost.For( W );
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
}
