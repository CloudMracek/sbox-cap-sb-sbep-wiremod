using Wire.Cap.Ents;
using Wire.Cap.GateExtras;
using Wire.Entities;
using Wire.Gmod;
using Xunit;
using static Wire.Gmod.Gmod;

namespace Wire.Tests.Cap;

public class HorizonTests
{
	[Fact]
	public void MissilesSitOnTheWarheadAttachmentsAndFireBecomesHorizonMissiles()
	{
		var w = new WireWorld();
		GateExtrasClasses.Register( w ).Enter();
		var h = (HorizonEntity)ents.Create( "horizon" );
		h.SetPos( new Vec3( 0, 0, 0 ) );
		h.Spawn();
		h.SpawnCovers();
		h.SpawnMissiles();
		for ( var i = 1; i <= 4; i++ ) Assert.NotNull( h.Covers[i] );
		for ( var i = 1; i <= 10; i++ ) Assert.NotNull( h.Missile[i] );
		var p1 = h.Missile[1]!.GetPos();
		Assert.Equal( 109.25, p1.X, 3 );
		Assert.Equal( 10.3594, p1.Y, 3 );
		Assert.Equal( 29.375, p1.Z, 3 );

		h.TriggerInput( "Release Covers", 1.0 );
		h.TriggerInput( "Fire", 1.0 );
		h.Think();
		Assert.True( h.RemovedCovers );
		Assert.True( h.Fired );
		Assert.Equal( 10, h.MissileCount );
		Assert.All( h.Missiles.Keys, m => Assert.Equal( "horizon_missile", m.GetClass() ) );
	}
}
