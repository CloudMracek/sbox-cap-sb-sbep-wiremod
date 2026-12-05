using Wire.Entities;
using System.Linq;
using Wire.Cap.Horizon;
using Wire.Cap.Stargate;
using Wire.Cap.Universe;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>Two translated gates and a DHD in a fake world: dial, open, teleport an entity, close.</summary>
public class GateIntegrationTests
{
	sealed class Rig
	{
		public FakeWorld Game = new();
		public WireWorld W = new();
		public GmodWorld Gw;
		public StargateUniverse A, B;
		public Rig()
		{
			W.Game = Game; W.TickInterval = 0.05;
			Gw = UniverseClasses.Register( W );
			var h = UniverseHost.For( W );
			A = h.Create( new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ) );
			B = h.Create( new Vec3( 2000, 0, 0 ), new Ang( 0, 180, 0 ) );
		}
		public void Run( double seconds ) { for ( int i = 0; i < seconds / W.TickInterval; i++ ) W.Tick(); }
	}

	[Fact]
	public void DialOpenTeleportClose()
	{
		var r = new Rig();
		r.Gw.Enter();
		r.A.SetGateAddress( "ABCDEF" );
		r.B.SetGateAddress( "GHIJKL" );
		r.A.DialGate( "GHIJKL#", true );
		r.Run( 150 );
		Assert.True( r.A.IsOpen );
		Assert.True( r.B.IsOpen );
		r.A.AbortDialling();
		r.Run( 15 );
		Assert.False( r.A.IsOpen );
		Assert.False( r.B.IsOpen );
	}

	/// <summary>The spawn-menu path: devices created by the registry, the GateHost attaches the translated gates and the DHD.</summary>
	sealed class DeviceRig
	{
		public FakeWorld Game = new();
		public WireWorld W = new();
		public CapEntityDevice A, B, Dhd;
		public FakeEntity EA, EB, ED;
		public FakePlayer Ply = new( 1, "ply" ) { Pos = new Vec3( 100, 0, 0 ), Eye = new Vec3( 100, 0, 60 ), Aim = new Vec3( 1, 0, 0 ), HealthValue = 100, ObbMin = new Vec3( -16, -16, 0 ), ObbMax = new Vec3( 16, 16, 72 ) };
		public GateHost Host;
		public DeviceRig()
		{
			W.Game = Game; W.TickInterval = 0.05;
			Host = GateHost.For( W );
			A = (CapEntityDevice)Wire.Entities.EntityRegistry.Create( W, "stargate_sg1" )!;
			B = (CapEntityDevice)Wire.Entities.EntityRegistry.Create( W, "stargate_sg1" )!;
			Dhd = (CapEntityDevice)Wire.Entities.EntityRegistry.Create( W, "dhd_sg1" )!;
			EA = (FakeEntity)Game.EntityOf( A )!; EB = (FakeEntity)Game.EntityOf( B )!; ED = (FakeEntity)Game.EntityOf( Dhd )!;
			EA.Pos = new Vec3( 0, 0, 0 ); EB.Pos = new Vec3( 5000, 0, 0 ); EB.Yaw = 180; ED.Pos = new Vec3( 150, 0, 0 );
			A.GateAddr = "ABCDEF"; B.GateAddr = "GHIJKL"; A.GateGrp = B.GateGrp = "g";
			Game.All.Add( EA ); Game.All.Add( EB ); Game.All.Add( ED );
			Game.Players.Add( Ply ); Game.All.Add( Ply );
			Run( 1 );
		}
		public void Run( double seconds ) { for ( int i = 0; i < seconds / W.TickInterval; i++ ) W.Tick(); }
	}

	[Fact]
	public void SpawnedDevicesBecomeTranslatedEntities()
	{
		var r = new DeviceRig();
		Assert.IsType<Wire.Cap.Sg1.StargateSg1>( r.Host.GateOf( r.A ) );
		Assert.IsType<Wire.Cap.Sg1.StargateSg1>( r.Host.GateOf( r.B ) );
		Assert.NotNull( r.Host.DhdOf( r.Dhd ) );
	}

	/// <summary>
	/// The sounds of a DHD dial reach the gate device on the fx bus as "snd:" (CapFx plays them): chevrons, the lock, the open of the
	/// event horizon (stargate_sg1 Sounds.Open = stargate/sg1/open.mp3, emitted by the child event_horizon) and the close.
	/// </summary>
	[Fact]
	public void DialSoundsReachTheGateDevice()
	{
		var r = new DeviceRig();
		var heard = new System.Collections.Generic.List<(object Src, string Name)>();
		Wire.Cap.CapFxBus.For( r.W ).Raised += fx => { if ( fx.Name.StartsWith( "snd:" ) ) heard.Add( (fx.Source, fx.Name.Substring( 4 )) ); };
		Assert.True( r.Host.DialFromPanel( r.Dhd, r.Ply, "GHIJKL#", true ) );
		r.Run( 40 );
		Assert.True( r.A.OpenFlag );
		Assert.Contains( heard, h => h.Src == r.A && h.Name == "stargate/sg1/open.mp3" );
		Assert.Contains( heard, h => h.Src == r.B && h.Name == "stargate/sg1/open.mp3" );
		Assert.Contains( heard, h => h.Src == r.A && h.Name == "stargate/chevron_dhd.mp3" );
		Assert.Contains( heard, h => h.Src == r.A && h.Name == "stargate/chevron_lock.mp3" );
		Assert.True( r.Host.AbortFromDhd( r.Dhd, r.Ply ) );
		r.Run( 15 );
		Assert.Contains( heard, h => h.Src == r.A && h.Name == "stargate/gate_close.mp3" );
	}

	[Fact]
	public void DhdDialsOpensTeleportsAndCloses()
	{
		var r = new DeviceRig();
		var prop = new FakeEntity( 50, "prop_physics" ) { Pos = new Vec3( 0, 0, 0 ), Phys = new FakePhysics(), Radius = 16 };
		r.Game.All.Add( prop );
		Assert.True( r.Host.DialFromPanel( r.Dhd, r.Ply, "GHIJKL#", true ) );
		r.Run( 40 );
		Assert.True( r.A.OpenFlag );
		Assert.True( r.B.OpenFlag );
		r.Ply.Pos = new Vec3( 10, 0, 0 ); // steps into the horizon of A
		r.Run( 3 );
		Assert.True( r.Ply.Pos.X > 2500, $"player at {r.Ply.Pos}" ); // came out at B
		Assert.True( r.Host.AbortFromDhd( r.Dhd, r.Ply ) );
		r.Run( 15 );
		Assert.False( r.A.OpenFlag );
		Assert.False( r.B.OpenFlag );
	}

	[Fact]
	public void AnIrisAtTheTargetBlocksTheTeleport()
	{
		var r = new DeviceRig();
		Assert.True( r.Host.DialFromPanel( r.Dhd, r.Ply, "GHIJKL#", true ) );
		r.Run( 40 );
		Assert.True( r.B.OpenFlag );
		// a free iris is removed by StarGateIrisCheck after 10 s (no GateLink): it is made once the gate is open
		var iris = (CapEntityDevice)Wire.Entities.EntityRegistry.Create( r.W, "stargate_iris" )!;
		var ei = (FakeEntity)r.Game.EntityOf( iris )!; ei.Pos = r.EB.Pos + new Vec3( 0, 5, 0 ); ei.Model = "models/zup/stargate/iris.mdl"; ei.Phys = new FakePhysics(); // the model the engine spawns the class with (CapCatalog)
		r.Game.All.Add( ei ); r.Run( 1 );
		iris.TriggerInput( "Activate", 1.0, null ); r.Run( 3 ); // stargate_iris:IrisProtection would open it again after 15 s
		Assert.True( iris.ActiveFlag );
		Assert.True( r.Host.IrisActive( r.B ) );
		r.Ply.Pos = new Vec3( 10, 0, 0 );
		r.Run( 3 );
		Assert.False( r.Ply.Pos.X > 2500, "the iris of the target stops the traveller" );
	}

	[Fact]
	public void UseOfAGateSendsTheDialMenu()
	{
		var r = new DeviceRig();
		// stargate_base ENT:Use(p): net "StarGate.VGUI.Menu", menu type 0 (normal menu) to the pressing player
		Assert.Equal( 0, r.Host.UseGate( r.A, r.Ply ) );
		r.A.Use( r.Ply, null ); // the device's Use reaches the same ENT:Use
	}

	[Fact]
	public void SpawnedGateGetsRandomAddressAndName()
	{
		// cap.lua hook PlayerSpawnedSENT -> StarGate.RandomGateName (stargate_random_address is 1): "P1A-1BC" style name, 6 symbol address
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.05 };
		var host = GateHost.For( w );
		var d = (CapEntityDevice)Wire.Entities.EntityRegistry.Create( w, "stargate_sg1" )!;
		for ( int i = 0; i < 20; i++ ) w.Tick();
		var g = host.GateOf( d )!;
		Assert.Equal( 6, g.GetGateAddress().Length );
		Assert.Matches( "^P[0-9][A-Z]-[0-9][0-9A-Z]{2}$", g.GetGateName() );
		Assert.Equal( g.GetGateAddress(), d.GateAddr );
	}
}
