using Wire.Cap.Ents;
using Wire.Cap.Weapons;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>gate_nuke (Cap/Ents/GateNuke.cs), on the shim without the engine.</summary>
public class GateNukeTests
{
	sealed class Rig
	{
		public WireWorld W = new() { Game = new FakeWorld(), TickInterval = 0.05 };
		public GmodWorld Gw;
		public Rig() { Gw = WeaponClasses.Register( W ); Gw.Enter(); Gw.Tracer = t => new TraceRes { Fraction = 1 }; }
		public GateNuke Nuke( Vec3 pos, double scale )
		{
			var n = (GateNuke)Gw.Create( "gate_nuke" );
			n.Setup( pos, scale );
			n.Spawn();
			return n;
		}
	}

	[Fact]
	public void SetupRaisesThePositionByFourAndInitializeDerivesTheBlastFromTheScale()
	{
		var n = new Rig().Nuke( new Vec3( 10, 20, 30 ), 50 );
		Assert.Equal( new Vec3( 10, 20, 34 ), n.SplodePos );
		Assert.Equal( 50, n.SplodeDist );
		Assert.Equal( 1.5e9 * 50, n.BaseDamage );
		Assert.Equal( 40 * 50, n.BlastSpeed );
		Assert.Equal( 120 * 50, n.MaxDist );
	}

	[Fact]
	public void WithoutSetupTheScaleIs100AndTheNukeStaysWhereItIs()
	{
		var r = new Rig();
		var n = (GateNuke)r.Gw.Create( "gate_nuke" );
		n.SetPos( new Vec3( 1, 2, 3 ) );
		n.Spawn();
		Assert.Equal( 100, n.Scale );
		Assert.Equal( new Vec3( 1, 2, 3 ), n.SplodePos );
	}

	[Fact]
	public void InitializeSpawnsTheRingsAndTheShake()
	{
		var r = new Rig();
		r.Nuke( Vec3.Zero, 100 );
		Assert.Single( ents.FindByClass( "gate_nuke_rings" ) );
		Assert.Single( ents.FindByClass( "env_shake" ) );
	}

	[Fact]
	public void TheBlastFrontGrowsWithTheTimeAndStopsAtTheMaximum()
	{
		var r = new Rig();
		var n = r.Nuke( Vec3.Zero, 10 );
		n.Init = CurTimeOf() - 1;
		n.Think();
		Assert.Equal( 400, n.SplodeDist, 0 );
		n.Init = CurTimeOf() - 10;
		n.Think();
		Assert.Equal( 1200, n.SplodeDist );
	}

	[Fact]
	public void ThePointsInsideAShieldAreNotInTheLineOfSight()
	{
		var r = new Rig();
		var n = r.Nuke( Vec3.Zero, 10 );
		var a = r.Gw.Create( "prop_physics" );
		var (hit, pos) = StarGate.LOS( n, new System.Collections.Generic.List<Entity> { a }, new System.Collections.Generic.List<Vec3> { new( 5, 0, 0 ) } );
		Assert.Same( a, hit[0] );
		Assert.Equal( new Vec3( 5, 0, 0 ), pos[0] );
		r.Gw.Tracer = t => new TraceRes { Fraction = 0.5 };
		(hit, pos) = StarGate.LOS( n, new System.Collections.Generic.List<Entity> { a }, new System.Collections.Generic.List<Vec3> { new( 5, 0, 0 ) } );
		Assert.Empty( hit );
	}

	[Fact]
	public void TheClientKeepsTheInfoOfTheUsermessage()
	{
		var r = new Rig();
		r.Gw.RunUserMessage( "NukeSunBeamsInfoXD", new Vec3( 1, 2, 3 ), 40.0 );
		Assert.Equal( (new Vec3( 1, 2, 3 ), 40.0), GateNukeCl.info );
	}

	[Fact]
	public void TheExplosionEffectEmitsTheSmokeAndTheBits()
	{
		var r = new Rig();
		var game = (FakeWorld)r.Gw.Wire.Game;
		var ply = new FakePlayer( 1, "ply" ) { Pos = new Vec3( 0, 0, 0 ), HealthValue = 100 };
		game.Players.Add( ply ); game.All.Add( ply );
		r.Gw.EnableClientEffects();
		r.Nuke( Vec3.Zero, 10 );
		Assert.Contains( r.Gw.ActiveEffects, e => e is GateNukeExplosion );
		Assert.Contains( r.Gw.ActiveEffects, e => e is GateNukeExplosionBits );
		// scale 10: 40 * 0.1 = 4 smoke puffs and 10 * 22 trail puffs, and 30 * 0.1 = 3 bits
		Assert.Equal( 4 + 220 + 3, r.Gw.Particles.Count );
	}

	static double CurTimeOf() => Wire.Gmod.Gmod.CurTime();
}
