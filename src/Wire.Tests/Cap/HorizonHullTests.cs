using System.Linq;
using Wire.Cap.Stargate;
using Wire.Cap.Universe;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The trigger of the event horizon is the convex piece of the .phy of its model (Gmod/ShimModelHulls.cs, tools/cap/phy-hulls.py).</summary>
public class HorizonHullTests
{
	static Vec3[] Box( Vec3 c, double h ) => new[]
	{
		new Vec3( c.X - h, c.Y - h, c.Z - h ), new Vec3( c.X + h, c.Y - h, c.Z - h ), new Vec3( c.X - h, c.Y + h, c.Z - h ), new Vec3( c.X + h, c.Y + h, c.Z - h ),
		new Vec3( c.X - h, c.Y - h, c.Z + h ), new Vec3( c.X + h, c.Y - h, c.Z + h ), new Vec3( c.X - h, c.Y + h, c.Z + h ), new Vec3( c.X + h, c.Y + h, c.Z + h ),
	};
	static readonly Vec3[] Axes = { new( 1, 0, 0 ), new( 0, 1, 0 ), new( 0, 0, 1 ) };

	[Fact]
	public void TheTableHoldsThePiecesOfTheHorizonModels()
	{
		var p = Assert.Single( ModelHulls.Table["models/zup/stargate/stargate_horizon.mdl"] );
		Assert.Equal( 64, p.Vertices.Length );
		Assert.InRange( p.Radius, 103.7, 103.8 ); // the phy is a disc of 103.709 and a thickness of 0.65, smaller than the render mesh (106.7)
		Assert.Equal( 32, ModelHulls.Table["models/sgorlin/stargate_horizon_orlin.mdl"].Single().Vertices.Length );
		Assert.Equal( 248, ModelHulls.Table["models/iziraider/supergate/eh.mdl"].Single().Vertices.Length );
	}

	[Theory]
	[InlineData( 0, 0, 0, 5, true )]      // in the middle
	[InlineData( 0, 100, 0, 1, true )]    // near the rim
	[InlineData( 0, 110, 0, 1, false )]   // outside the rim
	[InlineData( 2, 0, 0, 2, true )]      // the box reaches the plane
	[InlineData( 30, 0, 0, 5, false )]    // in front of the disc
	[InlineData( 0, 80, 80, 1, false )]   // in the plane, outside the circle (113 from the middle)
	[InlineData( 0, 70, 70, 1, true )]    // in the plane, inside the circle (99)
	public void TheBoxTouchesTheDiscOfTheHorizon( double x, double y, double z, double h, bool touches )
	{
		var piece = ModelHulls.Table["models/zup/stargate/stargate_horizon.mdl"].Single();
		Assert.Equal( touches, piece.Intersects( Box( new Vec3( x, y, z ), h ), Axes ) );
	}

	[Fact]
	public void TheFlatHorizonOfTheOrlinGateIsATriggerToo()
	{
		var piece = ModelHulls.Table["models/sgorlin/stargate_horizon_orlin.mdl"].Single();
		Assert.True( piece.Intersects( Box( new Vec3( 0, 10, 10 ), 5 ), Axes ) );
		Assert.False( piece.Intersects( Box( new Vec3( 20, 10, 10 ), 5 ), Axes ) );
		Assert.False( piece.Intersects( Box( new Vec3( 0, 60, 0 ), 5 ), Axes ) );
	}

	[Fact]
	public void TheOpenHorizonTouchesWhatItsShapeCoversAndNothingElse()
	{
		var game = new FakeWorld();
		var w = new WireWorld { Game = game, TickInterval = 0.05 };
		var gw = UniverseClasses.Register( w );
		GateHost.For( w );
		var a = UniverseHost.For( w ).Create( new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ) );
		var b = UniverseHost.For( w ).Create( new Vec3( 2000, 0, 0 ), new Ang( 0, 180, 0 ) );
		gw.Enter();
		a.SetGateAddress( "ABCDEF" ); b.SetGateAddress( "GHIJKL" );
		a.DialGate( "GHIJKL#", true );
		for ( int i = 0; i < 3000 && !a.IsOpen; i++ ) w.Tick();
		Assert.True( a.IsOpen );
		var eh = (Entity)a.EventHorizon!;
		FakeEntity Prop( int id, Vec3 pos ) { var e = new FakeEntity( id, "prop_physics" ) { Pos = pos, Phys = new FakePhysics(), ObbMin = new Vec3( -8, -8, -8 ), ObbMax = new Vec3( 8, 8, 8 ) }; game.All.Add( e ); return e; }
		var inside = Prop( 70, eh.GetPos() + new Vec3( 0, 60, 20 ) );
		var offset = Prop( 71, eh.GetPos() + new Vec3( 40, 0, 0 ) );
		var outside = Prop( 72, eh.GetPos() + new Vec3( 0, 120, 0 ) );
		gw.Enter();
		var touching = gw.TouchProbe!( eh ).Select( e => e.EntIndex() ).ToList();
		Assert.Contains( 70, touching );
		Assert.DoesNotContain( 71, touching );
		Assert.DoesNotContain( 72, touching );
	}
}
