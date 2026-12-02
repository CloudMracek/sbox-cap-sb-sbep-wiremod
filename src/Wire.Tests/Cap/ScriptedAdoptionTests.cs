using System.Linq;
using Wire.Cap.Data;
using Wire.Cap.Ramps;
using Wire.Cap.Rings;
using Wire.Cap.Transport;
using Wire.Entities;
using Wire.Gmod;
using Xunit;
using static Wire.Gmod.Gmod;

namespace Wire.Tests.Cap;

/// <summary>The rings, ramps and transporters the gatespawner makes with ents.Create get an engine entity (ScriptedAdoption) and keep the Lua entity.</summary>
public class ScriptedAdoptionTests
{
	sealed class Rig
	{
		public WireWorld W = new();
		public FakeWorld Game = new();
		public GmodWorld G;
		public System.Collections.Generic.List<(string Cls, string Model)> Made = new();
		public Rig()
		{
			W.Game = Game; W.TickInterval = 0.05;
			W.SpawnDeviceModel = ( cls, pos, ang, model ) =>
			{
				var d = (CapEntityDevice)EntityRegistry.Create( W, cls )!;
				var fe = (FakeEntity)Game.EntityOf( d )!;
				fe.Pos = pos; fe.Yaw = ang.Y; Game.All.Add( fe );
				Made.Add( (cls, model) );
				return d;
			};
			RingsHost.For( W ); RampHost.For( W ); TransportHost.For( W );
			G = GmodWorld.For( W );
			G.Enter();
			GateSpawnerFiles.Load();
			GetConVar( "stargate_gatespawner_enabled" ).SetString( "1" );
		}
		public void Run( double seconds ) { for ( int i = 0; i < seconds / W.TickInterval; i++ ) W.Tick(); G.Enter(); }
	}

	[Fact]
	public void TheSpawnersRingsAndRampsGetAnEngineEntityWithTheirModel()
	{
		var r = new Rig();
		StarGate.GateSpawner.InitialSpawn();
		r.Run( 3 );
		var rings = ents.FindByClass( "ring_base_ancient" ).OfType<RingBase>().ToList();
		var ring = rings[0];
		Assert.NotEmpty( rings );
		Assert.All( rings, x => Assert.NotNull( x.Backing ) );
		Assert.NotNull( ring.Backing );
		Assert.Contains( r.Made, m => m.Cls == "ring_base_ancient" && m.Model.ToLower() == "models/madman07/ancient_rings/cover.mdl" );
		var d = RingsHost.For( r.W ).OwnerOf( ring )!;
		Assert.Same( ring, RingsHost.For( r.W ).BaseOf( d ) );
		Assert.Equal( ring.Address ?? "", d.RingAddr ); // adopting does not wipe the address the Lua set
		var ramps = ents.FindByClass( "ramp" ).ToList();
		Assert.NotEmpty( ramps );
		Assert.All( ramps, x => Assert.NotNull( x.Backing ) );
		Assert.Equal( rings.Count, r.Made.Count( m => m.Cls == "ring_base_ancient" ) );
	}

	[Fact]
	public void AnAtlantisTransporterTheScriptMadeKeepsItsStateOnTheDevice()
	{
		var r = new Rig();
		var t = (AtlantisTransporter)ents.Create( "atlantis_transporter" );
		t.SetPos( new Vec3( 10, 20, 30 ) );
		t.Spawn();
		r.Run( 1 );
		Assert.NotNull( t.Backing );
		var h = TransportHost.For( r.W );
		var d = r.Game.All.Select( f => r.Game.NodeOf( f ) ).OfType<CapEntityDevice>().Single( x => x.ClassName == "atlantis_transporter" );
		Assert.Equal( t.TName, d.AtlNameValue );
		Assert.Equal( 1, r.Made.Count( m => m.Cls == "atlantis_transporter" ) );
	}
}
