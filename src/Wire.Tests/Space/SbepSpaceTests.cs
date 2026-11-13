using Wire.Entities;
using Wire.Space;
using Wire.Tests.Entities;
using Xunit;

namespace Wire.Tests.Space;

[Collection( "space" )]
public class SbepSpaceTests
{
	static LivableModule Mk( out ResourceNode n, WireWorld? w = null, double energy = 100000, double size = 1024 )
	{
		w ??= Sp.W();
		n = Sp.Grid( w, ("energy", 100000, energy), ("oxygen", 100000, 100000), ("water", 10000, 10000), ("nitrogen", 10000, 10000), ("carbon dioxide", 10000, 0), ("hydrogen", 10000, 0) );
		var m = Sp.On( new LivableModule( w ), n );
		m.MaxSize = size;
		m.CurrentSize = 100;
		return m;
	}

	[Fact]
	public void ModuleHasUpstreamPorts()
	{
		var m = Mk( out _ );
		Assert.Equal( "livable_module", m.ClassName );
		Assert.Equal( new[] { "On", "Gravity", "Max O2 level" }, m.Inputs!.Keys );
		Assert.Equal( new[] { "On", "Oxygen-Level", "Temperature", "Gravity", "Damaged" }, m.Outputs!.Keys );
	}

	[Fact]
	public void TurningOnRaisesTheRoomAndTurningOffReleasesIt()
	{
		var m = Mk( out var n );
		m.TriggerInput( "On", 1.0, null );
		Assert.Equal( 1, Dev.N( m, "On" ) );
		Assert.Equal( 100, m.Env.Size );
		Assert.Equal( 1, m.OOO );
		m.TriggerInput( "On", 0.0, null );
		Assert.Equal( 0, m.Env.Size );
		Assert.Equal( 0, m.Env.Temperature );
		Assert.Contains( "apc_engine_stop", m.Sounds );
	}

	[Fact]
	public void TickPumpsOxygenAndPowerIsNotChargedForSize()
	{
		var m = Mk( out var n );
		m.TriggerInput( "On", 1.0, null );
		m.Think();
		Assert.True( m.Env.O2 > 0 );
		Assert.True( Dev.N( m, "Oxygen-Level" ) > 0 );
		Assert.True( Sp.Net( n, "oxygen" ) < 100000 );
		Assert.True( Sp.Net( n, "energy" ) < 100000 );
		Assert.Equal( 1, m.NextThinkTime - m.World.CurTime );
	}

	[Fact]
	public void BuildsUpFromOtherGasesFirst()
	{
		var m = Mk( out var n );
		m.TriggerInput( "On", 1.0, null );
		m.Env.UpdateEnvironment( null, null, null, null, 0, 50, 0, 0 );
		m.Env.Co2 = 1000;
		m.Env.O2 = 0;
		m.Think();
		Assert.True( m.Env.Co2 < 1000 );
		Assert.True( Sp.Net( n, "carbon dioxide" ) > 0 );
	}

	[Fact]
	public void StopsWithoutEnoughEnergy()
	{
		var m = Mk( out var n, energy: 2 );
		m.TriggerInput( "On", 1.0, null );
		m.Think();
		Assert.Equal( 0, m.Active );
	}

	[Fact]
	public void GravityAndOxygenLevelInputs()
	{
		var m = Mk( out _ );
		m.TriggerInput( "Gravity", -3.0, null );
		Assert.Equal( 0, m.Env.Gravity );
		m.TriggerInput( "Gravity", 0.5, null );
		Assert.Equal( 0.5, m.Env.Gravity );
		m.TriggerInput( "Max O2 level", 250.0, null );
		Assert.Equal( 100, m.MaxO2Level );
		m.TriggerInput( "Max O2 level", 49.6, null );
		Assert.Equal( 50, m.MaxO2Level );
	}

	[Fact]
	public void ColdRoomIsHeatedInSteps()
	{
		var m = Mk( out var n );
		m.TriggerInput( "On", 1.0, null );
		m.Env.Temperature = 200;
		m.Think();
		Assert.Equal( 258, m.Env.Temperature );
		Assert.Equal( 258, Dev.N( m, "Temperature" ) );
	}

	[Fact]
	public void HotRoomIsCooledWithNitrogenFirst()
	{
		var m = Mk( out var n );
		m.TriggerInput( "On", 1.0, null );
		m.Env.Temperature = 400;
		m.Think();
		Assert.True( m.Env.Temperature < 400 );
		Assert.True( Sp.Net( n, "nitrogen" ) < 10000 );
	}

	[Fact]
	public void DamageMayShutItDownAndRepairMendsIt()
	{
		var m = Mk( out _ );
		m.TriggerInput( "On", 1.0, null );
		RdDevice.Rand = ( lo, hi ) => 1;
		m.Damage();
		Assert.Equal( 0, m.Active );
		Assert.Equal( 1, m.Damaged );
		m.Repair();
		Assert.Equal( 0, m.Damaged );
	}

	[Fact]
	public void DupeKeepsActiveAndDamage()
	{
		var m = Mk( out var n );
		m.TriggerInput( "On", 1.0, null );
		m.Damaged = 1;
		var s = m.Settings;
		var m2 = Mk( out _ );
		m2.Restore( s );
		Assert.Equal( 1, m2.Active );
		Assert.Equal( 1, m2.Damaged );
	}

	[Fact]
	public void SpriteTypesAndRotation()
	{
		var s = new SbepSprite( Sp.W() );
		Assert.Equal( "sbep_base_sprite", s.ClassName );
		Assert.Equal( "SWSH", s.GetSpriteType() );
		Assert.True( s.SetSpriteType( "ELRG" ) );
		Assert.True( s.RotMode );
		Assert.False( s.SetSpriteType( "NOPE" ) );
		Assert.Equal( "ELRG", s.GetSpriteType() );
		Assert.True( s.SetSpriteType( "LRC3" ) );
		Assert.False( s.RotMode );
	}

	[Fact]
	public void SpriteFollowsItsOwnerAndDiesWithoutOne()
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var s = new SbepSprite( w );
		var me = (FakeEntity)f.EntityOf( s )!;
		var owner = new FakeEntity( 5, "prop_physics" ) { Pos = new Vec3( 10, 0, 0 ) };
		s.SEO = owner; s.Offset = new Vec3( 1, 2, 3 ); s.Dir = new Ang( 0, 0, 0 ); s.Following = true;
		Assert.True( s.Think() );
		Assert.Equal( new Vec3( 11, 2, 3 ), me.Pos );
		Assert.Equal( 0.02, s.NextThinkTime - w.CurTime, 9 );
		owner.IsValid = false;
		Assert.False( s.Think() );
		Dev.Tick( w, 300 );
		Assert.True( s.IsValid );
		Dev.Tick( w, 600 );
		Assert.False( s.IsValid );
	}

	[Fact]
	public void SpriteStopsFollowingWithoutAnOffset()
	{
		var f = new FakeWorld();
		var w = new WireWorld { Game = f };
		var s = new SbepSprite( w );
		var me = (FakeEntity)f.EntityOf( s )!;
		s.SEO = new FakeEntity( 5, "prop_physics" );
		s.Following = true;
		s.Think();
		Assert.False( s.Following );
		Assert.Equal( Vec3.Zero, me.Pos );
	}

	[Fact]
	public void CopyingASpriteRemovesIt()
	{
		var s = new SbepSprite( Sp.W() );
		s.PreEntityCopy();
		Assert.False( s.IsValid );
	}
}
