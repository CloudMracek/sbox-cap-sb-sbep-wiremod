using System.Linq;
using Wire.Gmod;
using Wire.Source;
using Xunit;

namespace Wire.Tests.Source;

/// <summary>fire.cpp / fire_smoke.cpp (server) and c_fire_smoke.cpp (client): env_fire.</summary>
[Xunit.Collection( "ParticleMgr" )]
public class FireTests
{
	static variant_t Zero() { var v = new variant_t(); v.SetFloat( 0.0f ); return v; }

	[Fact]
	public void EnvFireStartsOnActivateAndTheClientPicksTheParticleSystemBySize()
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.015 };
		var g = GmodWorld.For( w );
		g.Enter();
		CFireSmoke.OnNetworkCreated += ClientEffects.CreateFireSmoke;
		CFireSmoke.OnNetworkRemoved += ClientEffects.RemoveFireSmoke;
		try
		{
			var ents = MapEntitiesSrc.MapEntity_ParseAllEntities( MapEntities.Parse(
				"{\n\"classname\" \"env_fire\"\n\"targetname\" \"f1\"\n\"origin\" \"0 0 0\"\n\"spawnflags\" \"31\"\n\"ignitionpoint\" \"32\"\n\"health\" \"30\"\n\"firetype\" \"0\"\n\"firesize\" \"16\"\n\"fireattack\" \"4\"\n\"damagescale\" \"1.0\"\n}\n"
				+ "{\n\"classname\" \"env_fire\"\n\"targetname\" \"f2\"\n\"origin\" \"500 0 0\"\n\"spawnflags\" \"29\"\n\"firetype\" \"0\"\n\"firesize\" \"80\"\n\"fireattack\" \"4\"\n}\n" ), null, true );
			var f1 = ents.OfType<CFire>().Single( e => e.GetEntityName() == "f1" );
			var f2 = ents.OfType<CFire>().Single( e => e.GetEntityName() == "f2" );

			Assert.True( f1.IsBurning() );
			Assert.True( f2.IsBurning() );
			var clients = ClientEffects.Clients.OfType<C_FireSmoke>().ToList();
			Assert.Equal( 2, clients.Count );
			Assert.Equal( "env_fire_tiny", clients.Single( c => c.Server.GetParent() == f1 ).m_EffectName );			// smokeless, firesize 16 / 36 = 0
			Assert.Equal( "env_fire_medium_smoke", clients.Single( c => c.Server.GetParent() == f2 ).m_EffectName );	// firesize 80 / 36 = 2
			Assert.Contains( "Create( \"env_fire_tiny\", PATTACH_ABSORIGIN )", clients[0].ParticleProp().Calls.Concat( clients[1].ParticleProp().Calls ) );

			// Extinguish: GoOut after the delay removes the effect and fires OnExtinguished
			var smoke = clients.Single( c => c.Server.GetParent() == f1 ).Server;
			for ( var t = 0.0; t < 0.3; t += w.TickInterval ) w.Tick();	// a think at tick 0 never runs: curtime must have left 0
			f1.AcceptInput( "Extinguish", null, null, Zero(), 0 );
			for ( var t = 0.0; t < 0.5; t += w.TickInterval ) w.Tick();
			Assert.False( f1.IsBurning() );
			Assert.False( smoke.IsValid() );
			Assert.DoesNotContain( ClientEffects.Clients.OfType<C_FireSmoke>(), c => c.Server == smoke );
		}
		finally { CFireSmoke.OnNetworkCreated -= ClientEffects.CreateFireSmoke; CFireSmoke.OnNetworkRemoved -= ClientEffects.RemoveFireSmoke; ClientEffects.Shutdown( g ); }
	}
}
