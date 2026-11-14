using Wire.Space.Ent;
using Wire.Gmod;
using Wire.Entities;
using Wire.Space;
using Wire.Tests.Entities;
using System.Collections.Generic;
using SB = Wire.Space.SB;
using Xunit;

namespace Wire.Tests.Space;

[Collection( "space" )]
public class SbepSpaceTests
{
	static LivableModule Mk( out ResourceNode n, WireWorld? w = null, double energy = 100000, double size = 1024 )
	{
		w ??= Sp.W();
		n = Sp.Grid( w, ("energy", 100000, energy), ("oxygen", 100000, 100000), ("water", 10000, 10000), ("nitrogen", 10000, 10000), ("carbon dioxide", 10000, 0), ("hydrogen", 10000, 0) );
		var m = Sp.On( Sp.Make<LivableModule>( w, "livable_module" ), n );
		m.maxsize = size;
		m.currentsize = 100;
		return m;
	}

	[Fact]
	public void ModuleHasUpstreamPorts()
	{
		var m = Mk( out _ );
		Assert.Equal( "livable_module", Sp.Dv( m ).ClassName );
		Assert.Equal( new[] { "On", "Gravity", "Max O2 level" }, Sp.Dv( m ).Inputs!.Keys );
		Assert.Equal( new[] { "On", "Oxygen-Level", "Temperature", "Gravity", "Damaged" }, Sp.Dv( m ).Outputs!.Keys );
	}

	[Fact]
	public void TurningOnRaisesTheRoomAndTurningOffReleasesIt()
	{
		var m = Mk( out var n );
		var sounds = new List<string>();
		m.World.OnEmitSound += ( e, path, l, pt ) => sounds.Add( path );
		Sp.Dv( m ).TriggerInput( "On", 1.0, null );
		Assert.Equal( 1, Dev.N( Sp.Dv( m ), "On" ) );
		Assert.Equal( 100.0, m.sbenvironment["size"] );
		Assert.Equal( 1, m.GetNetworkedInt( "OOO" ) );
		Sp.Dv( m ).TriggerInput( "On", 0.0, null );
		Assert.Equal( 0.0, m.sbenvironment["size"] );
		Assert.Equal( 0.0, m.sbenvironment["temperature"] );
		Assert.Contains( "apc_engine_stop", sounds );
	}

	[Fact]
	public void TickPumpsOxygenAndPowerIsNotChargedForSize()
	{
		var m = Mk( out var n );
		Sp.Dv( m ).TriggerInput( "On", 1.0, null );
		m.Think();
		Assert.True( Air( m, "o2" ) > 0 );
		Assert.True( Dev.N( Sp.Dv( m ), "Oxygen-Level" ) > 0 );
		Assert.True( Sp.Net( n, "oxygen" ) < 100000 );
		Assert.True( Sp.Net( n, "energy" ) < 100000 );
	}

	[Fact]
	public void BuildsUpFromOtherGasesFirst()
	{
		var m = Mk( out var n );
		Sp.Dv( m ).TriggerInput( "On", 1.0, null );
		m.sbenvironment["air"] = Air0( 0, 1000 );
		m.Think();
		Assert.True( Air( m, "co2" ) < 1000 );
		Assert.True( Sp.Net( n, "carbon dioxide" ) > 0 );
	}

	[Fact]
	public void StopsWithoutEnoughEnergy()
	{
		var m = Mk( out var n, energy: 2 );
		Sp.Dv( m ).TriggerInput( "On", 1.0, null );
		m.Think();
		Assert.Equal( 0.0, m["Active"] );
	}

	[Fact]
	public void GravityAndOxygenLevelInputs()
	{
		var m = Mk( out _ );
		Sp.Dv( m ).TriggerInput( "Gravity", -3.0, null );
		Assert.Equal( 0.0, m.sbenvironment["gravity"] );
		Sp.Dv( m ).TriggerInput( "Gravity", 0.5, null );
		Assert.Equal( 0.5, m.sbenvironment["gravity"] );
		Sp.Dv( m ).TriggerInput( "Max O2 level", 250.0, null );
		Assert.Equal( 100, m.maxO2Level );
		Sp.Dv( m ).TriggerInput( "Max O2 level", 49.6, null );
		Assert.Equal( 50, m.maxO2Level );
	}

	[Fact]
	public void ColdRoomIsHeatedInSteps()
	{
		var m = Mk( out var n );
		Sp.Dv( m ).TriggerInput( "On", 1.0, null );
		m.sbenvironment["temperature"] = 200.0;
		m.Think();
		Assert.Equal( 258.0, m.sbenvironment["temperature"] );
		Assert.Equal( 258, Dev.N( Sp.Dv( m ), "Temperature" ) );
	}

	[Fact]
	public void HotRoomIsCooledWithNitrogenFirst()
	{
		var m = Mk( out var n );
		Sp.Dv( m ).TriggerInput( "On", 1.0, null );
		m.sbenvironment["temperature"] = 400.0;
		m.Think();
		Assert.True( (double)m.sbenvironment["temperature"]! < 400 );
		Assert.True( Sp.Net( n, "nitrogen" ) < 10000 );
	}

	[Fact]
	public void DamageMayShutItDownAndRepairMendsIt()
	{
		var m = Mk( out _ );
		Sp.Dv( m ).TriggerInput( "On", 1.0, null );
		math.randomseed( 1 );
		for ( int i = 0; i < 200 && Lua.RawEq( m["Active"], 1.0 ); i++ ) m.Damage(); // math.random(1, 10) <= 3 turns it off
		Assert.Equal( 0.0, m["Active"] );
		Assert.Equal( 1, m.damaged );
		m.Repair();
		Assert.Equal( 0, m.damaged );
	}

	[Fact]
	public void DupeKeepsActiveAndDamage()
	{
		var m = Mk( out var n );
		Sp.Dv( m ).TriggerInput( "On", 1.0, null );
		m.damaged = 1;
		m.PreEntityCopy(); // duplicator.StoreEntityModifier(self, "livable_module", {Active, damaged})
		var mod = (Dictionary<string, object?>)m.EntityMods["livable_module"]!;
		var m2 = Mk( out _ );
		Assert.Equal( 1.0, mod["Active"] );
		Assert.Equal( 1.0, mod["damaged"] );
		var data = new Dictionary<string, object?> { ["Class"] = "livable_module", ["EntityMods"] = new Dictionary<string, object?> { ["livable_module"] = mod } };
		var ent = (LivableModule)LivableModule.MakeLivableModule( m.World.Enter().Wrap( Dev.Player() ), data );
		Assert.Equal( 1, ent.damaged );
	}

	static Dictionary<string, object?> Air0( double o2, double co2 ) => new() { ["o2"] = o2, ["co2"] = co2, ["n"] = 0.0, ["h"] = 0.0, ["max"] = 1000000.0, ["o2per"] = 0.0, ["co2per"] = 0.0, ["nper"] = 0.0, ["hper"] = 0.0, ["emptyper"] = 100.0 };
	static double Air( BaseSbEnvironment e, string k ) => (double)((Dictionary<string, object?>)e.sbenvironment["air"]!)[k]!;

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
