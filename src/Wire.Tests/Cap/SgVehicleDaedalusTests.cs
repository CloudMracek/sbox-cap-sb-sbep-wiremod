using Wire.Cap.Ships;
using Wire.Cap.Weapons;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>sg_vehicle_daedalus (Cap/Ships/SgVehicleDaedalus*.cs), on the shim without the engine.</summary>
public class SgVehicleDaedalusTests
{
	sealed class Rig
	{
		public WireWorld W = new() { Game = new FakeWorld(), TickInterval = 0.05 };
		public GmodWorld Gw;
		public Rig() { Gw = WeaponClasses.Register( W ); Gw.Enter(); }
		public T Make<T>( string cls ) where T : Entity { var e = (T)Gw.Create( cls ); e.Spawn(); return e; }
	}

	[Fact]
	public void DaedalusSpawnsWithItsFlightTableAndNoDriver()
	{
		var d = new Rig().Make<SgVehicleDaedalus>( "sg_vehicle_daedalus" );
		Assert.Equal( "Daedalus", d.Vehicle );
		Assert.Equal( 20000, d.Hull );
		Assert.Equal( 10000000, d.FlightPhys.MaxAngular );
		Assert.Equal( 5000, d.FlightPhys.TeleportDistance );
		Assert.False( d.Active );
		Assert.Null( d.Driver );
		Assert.Equal( 0, d.GetNetworkedInt( "ViewMode" ) );
		Assert.Empty( d.Railgun ); // the S&box model has no TLF.. attachments: SpawnRailguns returns at the first one, as the Lua does
	}

	[Fact]
	public void ThinkWithoutADriverOnlySchedulesTheNextThink()
	{
		var d = new Rig().Make<SgVehicleDaedalus>( "sg_vehicle_daedalus" );
		Assert.True( d.Think() );
		Assert.Equal( 0, d.TargetMode );
	}

	[Fact]
	public void ExitWithoutADriverLeavesTheShipInactive()
	{
		var d = new Rig().Make<SgVehicleDaedalus>( "sg_vehicle_daedalus" );
		d.Active = true;
		d.Exit();
		Assert.False( d.Active );
	}
}
