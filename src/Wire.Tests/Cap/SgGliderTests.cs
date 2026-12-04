using Wire.Cap.Ships;
using Wire.Cap.Weapons;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>sg_vehicle_glider and sg_vehicle_gate_glider (Cap/Ships/SgVehicleGlider*.cs, SgVehicleGateGlider*.cs), on the shim without the engine.</summary>
public class SgGliderTests
{
	sealed class Rig
	{
		public WireWorld W = new() { Game = new FakeWorld(), TickInterval = 0.05 };
		public GmodWorld Gw;
		public Rig() { Gw = WeaponClasses.Register( W ); Gw.Enter(); }
		public T Make<T>( string cls ) where T : Entity { var e = (T)Gw.Create( cls ); e.Spawn(); return e; }
	}

	[Fact]
	public void DeathGliderSpawnsWithItsFlightVars()
	{
		var g = new Rig().Make<SgVehicleGlider>( "sg_vehicle_glider" );
		Assert.Equal( 300, g.GetNetworkedInt( "health" ) );
		Assert.Equal( "DeathGlider", g.Vehicle );
		Assert.Equal( 2750, g.MaxSpeed );
		Assert.False( g.Hover );
		Assert.Equal( 10, g.Delay );
	}

	[Fact]
	public void DeathGliderBlastIsAnEnergyPulseOwnedByTheGlider()
	{
		var g = new Rig().Make<SgVehicleGlider>( "sg_vehicle_glider" );
		g.FireBlast( new Vec3( 0, 130, 0 ) );
		var pulse = Assert.Single( ents.FindByClass( "energy_pulse" ) );
		Assert.Same( g, pulse.Owner );
	}

	[Fact]
	public void GateGliderSpawnsWithItsFlightVarsAndFiresOnlyWhenReady()
	{
		var g = new Rig().Make<SgVehicleGateGlider>( "sg_vehicle_gate_glider" );
		Assert.Equal( 300, g.GetNetworkedInt( "health" ) );
		Assert.Equal( "GateGlider", g.Vehicle );
		Assert.Equal( 1500, g.ForwardSpeed );
		Assert.True( g.Hover );
		g.Delay = 0;
		g.FireBlast( new Vec3( 0, 80, 0 ) );
		Assert.Empty( ents.FindByClass( "energy_pulse" ) );
		g.Delay = 10;
		g.FireBlast( new Vec3( 0, 80, 0 ) );
		Assert.Single( ents.FindByClass( "energy_pulse" ) );
	}
}
