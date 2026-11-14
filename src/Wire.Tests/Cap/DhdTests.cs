using System.Linq;
using Wire.Cap.Dhd;
using Wire.Cap.Universe;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The translated dhd_base and its variants (Cap/Dhd) run on the GMod shim against the fake game world.</summary>
public class DhdTests
{
	sealed class Rig
	{
		public FakeWorld Game = new();
		public WireWorld W = new();
		public GmodWorld Gw;
		public Rig()
		{
			W.Game = Game; W.TickInterval = 0.05;
			Gw = UniverseClasses.Register( W );
		}
		public T Make<T>( string cls ) where T : Entity
		{
			Gw.Enter();
			var e = (T)ents.Create( cls );
			e.SetPos( new Vec3( 200, 0, 0 ) );
			e.Spawn();
			e.Activate();
			return e;
		}
		public void Run( double seconds ) { for ( int i = 0; i < seconds / W.TickInterval; i++ ) W.Tick(); }
	}

	[Theory]
	[InlineData( "dhd_sg1" )]
	[InlineData( "dhd_atlantis" )]
	[InlineData( "dhd_city" )]
	[InlineData( "dhd_concept" )]
	[InlineData( "dhd_infinity" )]
	[InlineData( "dhd_universe" )]
	public void EveryVariantSpawnsWithItsButtons( string cls )
	{
		var r = new Rig();
		var d = r.Make<DhdBase>( cls );
		Assert.Equal( cls, d.GetClass() );
		Assert.True( d.IsDHD );
		Assert.Equal( d.ChevronModel.Length, d.Chevron.Length - 1 );
		r.Run( 4 );
		Assert.True( d.IsValid() );
	}

	[Fact]
	public void TheClientClassesAreRegistered()
	{
		var r = new Rig();
		r.Gw.Enter();
		foreach ( var c in new[] { "dhd_sg1", "dhd_atlantis", "dhd_city", "dhd_concept", "dhd_infinity", "dhd_universe" } )
			Assert.IsAssignableFrom<DhdBaseCl>( r.Gw.Create( c + "#cl" ) );
	}

	[Fact]
	public void VariantHeadersMatchTheLua()
	{
		var r = new Rig();
		var sg1 = r.Make<DhdBase>( "dhd_sg1" );
		Assert.Equal( "200 65 0", sg1.Color["chevron"] );
		Assert.True( sg1.IsDHDSg1 );
		Assert.Equal( 7, sg1.ChevSounds!.Length );
		var atl = r.Make<DhdBase>( "dhd_atlantis" );
		Assert.Equal( 2, atl.SkinNumber );
		Assert.Equal( 1, atl.SkinBase );
		var inf = r.Make<DhdBase>( "dhd_infinity" );
		Assert.Equal( 6, inf.SkinNumber );
		Assert.Equal( 3, inf.SkinBase );
		var city = r.Make<DhdBase>( "dhd_city" );
		Assert.True( city.IsCityDHD );
		Assert.Equal( 39, city.ChevronModel.Length );
		Assert.Equal( 0, city.ChevronNumber["#"] );
		Assert.Equal( 37, city.ChevronNumber["DIAL"] );
		var con = r.Make<DhdBase>( "dhd_concept" );
		Assert.Equal( 40, con.ChevronModel.Length );
		Assert.Equal( 40, con.ChevronNumber["DIAL"] );
		var uni = r.Make<DhdBase>( "dhd_universe" );
		Assert.Null( uni.LockSound );
	}

	[Fact]
	public void TheCitySpawnFunctionRaisesTheLuaNilAngleError()
	{
		var r = new Rig();
		r.Gw.Enter();
		var any = r.Make<DhdBase>( "dhd_sg1" ); // the city SpawnFunction never reads the player
		Assert.Throws<System.InvalidOperationException>( new System.Action( () => { DhdCity.SpawnFunction( any, new TraceRes { Hit = true } ); } ) );
	}

	[Fact]
	public void AButtonPressedOnALockedGateIsAddedToTheDialledAddress()
	{
		var r = new Rig();
		var g = UniverseHost.For( r.W ).Create( new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ) );
		var d = r.Make<DhdBase>( "dhd_sg1" );
		d.WireLockDHD( g );
		Assert.Same( g, d.LockedGate );
		d.AddChevron( "A", true, true );
		r.Run( 1 );
		Assert.Contains( "A", d.DialledAddress );
	}
}
