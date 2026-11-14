using System.Linq;
using Wire.Cap.Ramps;
using Wire.Entities;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The translated ramps and the bearing (Cap/Ramps) run on the GMod shim against the fake game world and the stargate simulation.</summary>
public class RampTests
{
	sealed class Rig
	{
		public FakeWorld Game = new();
		public WireWorld W = new();
		public GmodWorld Gw;
		public CapEntityDevice A, B;
		public FakeEntity EA, EB;
		public Rig()
		{
			W.Game = Game; W.TickInterval = 0.05;
			Gw = RampClasses.Register( W );
			RampHost.For( W );
			Wire.Cap.Stargate.GateHost.For( W );
			A = (CapEntityDevice)EntityRegistry.Create( W, "stargate_sg1" )!;
			B = (CapEntityDevice)EntityRegistry.Create( W, "stargate_sg1" )!;
			EA = (FakeEntity)Game.EntityOf( A )!; EB = (FakeEntity)Game.EntityOf( B )!;
			EA.Pos = new Vec3( 0, 0, 0 ); EB.Pos = new Vec3( 5000, 0, 0 ); EB.Yaw = 180;
			A.GateAddr = "ABCDEF"; B.GateAddr = "GHIJKL"; A.GateGrp = B.GateGrp = "g";
			Game.All.Add( EA ); Game.All.Add( EB );
		}
		public void Run( double seconds ) { for ( int i = 0; i < seconds / W.TickInterval; i++ ) W.Tick(); }
		/// <summary>A ramp welded to gate A (the constraint the stool makes).</summary>
		public (CapEntityDevice Dev, FakeEntity Ent, Entity Lua) Ramp( string cls )
		{
			var d = (CapEntityDevice)EntityRegistry.Create( W, cls )!;
			var e = (FakeEntity)Game.EntityOf( d )!;
			Game.All.Add( e );
			var c = new GameConstraint( "Weld", e, EA );
			e.Constraints.Add( c ); EA.Constraints.Add( c );
			Run( 0.2 );
			return (d, e, RampHost.For( W ).Of( d )!);
		}
	}

	[Fact]
	public void EveryRampClassIsATranslatedScriptedEntity()
	{
		var r = new Rig();
		foreach ( var (cls, type) in new[] { ("ramp", typeof( Ramp )), ("ramp_2", typeof( Ramp2 )), ("future_ramp", typeof( FutureRamp )), ("goauld_ramp", typeof( GoauldRamp )), ("icarus_ramp", typeof( IcarusRamp )), ("sgc_ramp", typeof( SgcRamp )), ("sgu_ramp", typeof( SguRamp )), ("bearing", typeof( BearingEntity )) } )
		{
			var d = (CapEntityDevice)EntityRegistry.Create( r.W, cls )!;
			Game_Add( r, d );
			Assert.IsType( type, RampHost.For( r.W ).Of( d ) );
		}
	}

	static void Game_Add( Rig r, CapEntityDevice d ) => r.Game.All.Add( (FakeEntity)r.Game.EntityOf( d )! );

	[Fact]
	public void FutureRampSkinFollowsTheGate()
	{
		var r = new Rig();
		var (_, e, _) = r.Ramp( "future_ramp" );
		r.Run( 2 );
		Assert.Equal( 0, e.Skin );
		r.Run( 1 ); r.A.DialGate( "GHIJKL#", true ); r.Run( 30 );
		Assert.True( r.A.OpenFlag );
		Assert.Equal( 3, e.Skin ); // NewActive and IsOpen and Outbound
	}

	[Fact]
	public void SgcRampSmokeInputSetsTheNetworkedBoolWhileAGateIsConstrained()
	{
		var r = new Rig();
		var (d, _, lua) = r.Ramp( "sgc_ramp" );
		r.Run( 0.5 );
		Assert.False( lua.GetNWBool( "sgc_smoke", false ) );
		d.TriggerInput( "Smoke", 1.0, null ); r.Run( 0.5 );
		Assert.True( lua.GetNWBool( "sgc_smoke", false ) );
	}

	[Fact]
	public void SgcRampAlarmStartsWithTheInputOverOne()
	{
		var r = new Rig();
		var (d, _, lua) = r.Ramp( "sgc_ramp" );
		var ramp = (SgcRamp)lua;
		d.TriggerInput( "Activation Alarm", 2.0, null ); r.Run( 0.5 );
		Assert.True( ramp.nalarm );
		d.TriggerInput( "Activation Alarm", 0.0, null ); r.Run( 0.5 );
		Assert.False( ramp.nalarm );
	}

	[Fact]
	public void IcarusRampMakeLightningRaisesTheZapEffectAndLightningModeLightsTheSkin()
	{
		var r = new Rig();
		var (d, e, _) = r.Ramp( "icarus_ramp" );
		var fx = new System.Collections.Generic.List<string>();
		r.Gw.OnEffect += ( n, _ ) => fx.Add( n );
		d.TriggerInput( "Make Lightning", 2.0, null );
		d.TriggerInput( "Make Lightning", 3.0, null );
		Assert.Equal( 2, fx.Count( n => n == "icarus_zap" ) );
		d.TriggerInput( "Lightning Mode", 2.0, null ); r.Run( 0.5 );
		Assert.Equal( 1, e.Skin ); // WireLight >= 2
	}

	[Fact]
	public void GoauldRampLightsTwoFiresAndBurnsBiggerWhileTheGateIsActive()
	{
		var r = new Rig();
		var (_, _, lua) = r.Ramp( "goauld_ramp" );
		var ramp = (GoauldRamp)lua;
		r.Run( 1 );
		Assert.Equal( "20", ramp.Act );
		r.Run( 1 ); r.A.DialGate( "GHIJKL#", true ); r.Run( 30 );
		Assert.Equal( "80", ramp.Act );
	}

	[Fact]
	public void BearingSetsSkinNetworkedBoolAndTheActivatedOutput()
	{
		var r = new Rig();
		var d = (CapEntityDevice)EntityRegistry.Create( r.W, "bearing" )!;
		var e = (FakeEntity)r.Game.EntityOf( d )!; r.Game.All.Add( e );
		var b = (BearingEntity)RampHost.For( r.W ).Of( d )!;
		b.Bearing( true );
		Assert.Equal( 1, e.Skin );
		Assert.True( b.GetNetworkedBool( "bearing", false ) );
		Assert.Equal( 1.0, d.Outputs["Activated"].Value );
		b.Bearing( false );
		Assert.Equal( 2, e.Skin );
		Assert.False( b.GetNetworkedBool( "bearing", true ) );
		Assert.Equal( 0.0, d.Outputs["Activated"].Value );
	}
}
